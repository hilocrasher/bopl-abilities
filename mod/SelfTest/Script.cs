using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Arena;
using BoplAbilities.Core;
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
        internal static Vec2? Pin;

        internal static int Blasts;
        internal static Vec2 BlastAt;
        internal static Fix BlastSize;
        internal static List<Vec2> BeamPath = new List<Vec2>();

        internal static Player Me => PlayerHandler.Get().GetPlayer(1);
        internal static Player Foe => Dummy.Player!;

        internal static void ApplyInputs()
        {
            if (!ScriptRunning || !TestArena.InMatch || Me == null) return;
            Me.ignoreAllInputs = true;
            Me.ForceSetInputProfile(false, false, false, Button == 1, Button == 2, Button == 3,
                Player.InputProfile.JoyStickAngleByteFromVector(Aim), false, false, false, false);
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

        /// <summary>A clean stage with both players standing where asked.</summary>
        internal static IEnumerator Stage(Vec2 me, Vec2 foe, string foeAbility = "Rock", Vec2? pin = null)
        {
            Button = 0;
            Pin = pin;
            Dummy.Holding = false;
            Spawner.ClearAll();
            NamedSprite ability = GameAssets.Ability(foeAbility);
            for (int i = 0; i < Foe.Abilities.Count; i++) { Foe.Abilities[i] = ability.associatedGameObject; Foe.AbilityIcons[i] = ability.sprite; }
            Slimes.Respawn(Foe, foe);
            Slimes.Respawn(Me, me);
            yield return 130;
            Blasts = 0;
        }

        internal static IEnumerator Shoot(Vec2 aim, int hold = 14)
        {
            Aim = Vec2.NormalizedSafe(aim);
            Button = 1;
            yield return hold;
            Button = 0;
            yield return 3;
        }

        internal static IEnumerator ShootAt(FixTransform thing) => Shoot(thing.position - Body(Me)!.position, 9);

        internal static T Find<T>() where T : MonoUpdatable => Object.FindObjectsOfType<T>().First(t => !t.IsDestroyed);
        internal static int Count<T>() where T : MonoUpdatable => Object.FindObjectsOfType<T>().Count(t => !t.IsDestroyed);

        internal static IEnumerator Photo(string name)
        {
            Vector3 at = Camera.main.WorldToScreenPoint((Vector2)(Body(Me)?.position ?? Me.Position));
            Say($"SHOT {name} {at.x:0} {at.y:0} {Screen.width} {Screen.height}");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Folder, name + ".png"), 2);
            yield return 1;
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
