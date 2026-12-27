using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplAbilities.Stones;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The hands of the test: presses buttons, puts things in place and notes what the Repulsor did.</summary>
    internal static class Script
    {
        internal static int Button; // 0 none, 1 to 3 ability buttons
        internal static Vec2 Aim = Vec2.right;
        internal static bool Jump, Select;
        internal static bool RealKeys; // the real keyboard plays instead
        internal static int Walk; // -1 left, 1 right
        internal static Vec2? Pin;

        /// <summary>What my first button does from the next Stage on.</summary>
        internal static string MyAbility = Abilities.Repulsor.Name;

        internal static int Blasts;
        internal static Vec2 BlastAt;
        internal static Fix BlastSize;
        internal static List<Vec2> BeamPath = new List<Vec2>();

        internal static Player Me => PlayerHandler.Get().GetPlayer(1);
        internal static Player Foe => Dummy.Player!;

        internal static void ApplyInputs()
        {
            if (!ScriptRunning || !TestArena.InMatch || Me == null) return;
            if (RealKeys) { Me.ignoreAllInputs = false; return; }
            Me.ignoreAllInputs = true;
            Me.ForceSetInputProfile(false, Select, Jump, Button == 1, Button == 2, Button == 3,
                Player.InputProfile.JoyStickAngleByteFromVector(Aim), false, Walk < 0, false, Walk > 0);
            if (Pin is { } at && Body(Me) is { } body)
            {
                body.position = at;
                body.selfImposedVelocity = body.externalVelocity = Vec2.zero;
            }
        }

        internal static SlimeController? Slime(Player p) =>
            Object.FindObjectsOfType<SlimeController>(true).FirstOrDefault(s => s.playerNumber == p.Id && !s.IsDestroyed);

        /// <summary>The player's body right now: the slime, or the ability it has turned into.</summary>
        internal static PlayerBody? Body(Player p)
        {
            SlimeController? slime = Slime(p);
            if (slime == null) return null;
            if (slime.gameObject.activeInHierarchy) return slime.GetComponent<PlayerBody>();
            return slime.abilities.Where(a => a != null && a.gameObject.activeInHierarchy).Select(a => a.GetComponent<PlayerBody>()).FirstOrDefault();
        }

        /// <summary>Where the player is, whatever they have turned into.</summary>
        internal static FixTransform? Form(Player p)
        {
            SlimeController? slime = Slime(p);
            if (slime == null) return null;
            if (slime.gameObject.activeInHierarchy) return slime.GetComponent<FixTransform>();
            return slime.abilities.Where(a => a != null && a.gameObject.activeInHierarchy).Select(a => a.GetComponent<FixTransform>()).FirstOrDefault();
        }

        internal static IEnumerator WaitFor(System.Func<bool> done, int most)
        {
            for (int i = 0; i < most && !done(); i++) yield return 1;
        }

        internal static bool IsSlime(Player p) => Slime(p) is { } s && s.gameObject.activeInHierarchy;

        internal static Abilities.Repulsor? Active => Object.FindObjectsOfType<Abilities.Repulsor>().FirstOrDefault(r => !r.IsDestroyed);

        internal static Vec2 At(double x, double y) => new Vec2((Fix)x, (Fix)y);

        private static Vec2? home;

        /// <summary>The long platform most tests stand on.</summary>
        private static FixTransform? Floor => Object.FindObjectsOfType<StickyRoundedRectangle>().Select(g => g.GetComponent<FixTransform>())
            .OrderBy(g => (float)Vec2.SqrMagnitude(g.position - (home ?? At(-0.4, -7)))).FirstOrDefault();

        /// <summary>The level as it was, for when a test has moved the platforms.</summary>
        internal static IEnumerator Fresh()
        {
            Scenes.LoadLevel(7);
            yield return 1;
            yield return WaitFor(() => Updater.SimTimeSinceLevelLoaded > Fix.One && Updater.SimTimeSinceLevelLoaded < (Fix)10L && Slime(Me) != null && Slime(Foe) != null, 600);
            yield return 60;
        }

        /// <summary>A clean stage with both players standing where asked.</summary>
        internal static IEnumerator Stage(Vec2 me, Vec2 foe, string foeAbility = "Rock", Vec2? pin = null)
        {
            Button = 0; Jump = Select = false; Walk = 0;
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900);
            if (Updater.SimTimeSinceLevelLoaded > (Fix)45L || home != null && (Floor == null || Vec2.Magnitude(Floor.position - home.Value) > (Fix)0.6)) yield return Fresh();
            home ??= Floor!.position;
            Diary.Clear();
            Pin = pin;
            Dummy.Holding = false;
            Spawner.ClearAll();
            StoneRound.Quiet = true; TestArena.Do(() => StoneRound.Current?.Clear());
            NamedSprite ability = GameAssets.Ability(foeAbility);
            for (int i = 0; i < Foe.Abilities.Count; i++) { Foe.Abilities[i] = ability.associatedGameObject; Foe.AbilityIcons[i] = ability.sprite; }
            Take(MyAbility);
            Slimes.Respawn(Foe, foe);
            Slimes.Respawn(Me, me);
            yield return 130;
            Blasts = 0;
        }

        internal static void Take(string name)
        {
            NamedSprite mine = GameAssets.Ability(name);
            Me.Abilities[0] = mine.associatedGameObject;
            Me.AbilityIcons[0] = mine.sprite;
        }

        /// <summary>Ticks until a Repulsor can go off.</summary>
        internal static int Charged => (int)System.Math.Ceiling((float)Tuning.Repulsor.WindUp * 60f) + 1;

        internal static IEnumerator Shoot(Vec2 aim, int hold = 14)
        {
            Aim = Vec2.NormalizedSafe(aim);
            Button = 1;
            yield return MyAbility == Abilities.Repulsor.Name ? System.Math.Max(hold, Charged) : hold;
            Button = 0; Jump = false;
            yield return 3;
        }

        /// <summary>Follows it while the hand charges, like a player would.</summary>
        internal static IEnumerator ShootAt(FixTransform thing)
        {
            Button = 1;
            for (int i = 0; i < Charged; i++) { if (thing != null && !thing.IsDestroyed) Aim = Vec2.NormalizedSafe(thing.position - Body(Me)!.position); yield return 1; }
            Button = 0; Jump = false;
            yield return 3;
        }

        internal static T Find<T>() where T : MonoUpdatable => Object.FindObjectsOfType<T>().First(t => !t.IsDestroyed);
        internal static int Count<T>() where T : MonoUpdatable => Object.FindObjectsOfType<T>().Count(t => !t.IsDestroyed);

        internal static IEnumerator Photo(string name)
        {
            Vector3 at = Camera.main.WorldToScreenPoint((Vector2)(Body(Me)?.position ?? Me.Position));
            Say($"SHOT {name} {at.x:0} {at.y:0} {Screen.width} {Screen.height}");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Folder, name + ".png"), 2);
            yield return 1;
        }

        /// <summary>What happened to whom since the last Stage, printed when a check fails.</summary>
        internal static readonly List<string> Diary = new List<string>();
        internal static void Note(string what) => Diary.Add($"{Updater.SimTimeSinceLevelLoaded.ToString().Split('.')[0]}s {what}");

        internal static void Watch()
        {
            foreach (Player p in new[] { Me, Foe })
                p.playerDied += (id, cause) => Note($"{(p == Me ? "I" : "foe")} died ({cause}) at {p.Position}");
        }

        [HarmonyPatch(typeof(HeldExplosion), nameof(HeldExplosion.Spawn))]
        internal static class NoteBlast
        {
            private static void Prefix(Vec2 at, Fix size) { Blasts++; BlastAt = at; BlastSize = size; }
        }

        [HarmonyPatch(typeof(BeamView), nameof(BeamView.Show))]
        internal static class NoteBeam
        {
            private static void Prefix(List<Vec2> points) => BeamPath = points.ToList();
        }
    }
}
