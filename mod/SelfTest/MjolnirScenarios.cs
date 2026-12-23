using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Abilities;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    internal static class MjolnirScenarios
    {
        // Most of the long platform has other platforms above it. The top one only has sky.
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), Top = At(-0.4, 14), OverWater = At(33, 0), High = At(-4, 14), Near = At(2.5, 14);

        private static Mjolnir? Now => Object.FindObjectsOfType<Mjolnir>().FirstOrDefault(s => !s.IsDestroyed);
        private static Vec2 Place => Form(Me)!.position;
        private static float F(Fix x) => (float)x;

        internal static readonly List<List<Vec2>> Paths = new List<List<Vec2>>();

        [HarmonyPatch(typeof(LightningView), nameof(LightningView.Along))]
        internal static class NoteBolt
        {
            private static void Prefix(List<Vec2> points) => Paths.Add(points.ToList());
        }

        /// <summary>Charges until the lightning has struck, then fires.</summary>
        private static IEnumerator Throw(Vec2 aim, int hold = 60)
        {
            Paths.Clear();
            Aim = Vec2.NormalizedSafe(aim); Button = 1; yield return hold; Button = 0; yield return 2;
        }

        internal static IEnumerator Looks()
        {
            MyAbility = Mjolnir.Name;
            Time.captureDeltaTime = 1f / 60f;
            yield return Stage(Top, Left);
            Aim = Vec2.right; Button = 1; yield return 6; yield return Photo("m10-appear"); yield return 16; yield return Photo("m11-charging"); yield return 14; yield return Photo("m12-almost");
            yield return 8; yield return Photo("m13-strike"); yield return 5; yield return Photo("m14-strike2"); yield return 25; yield return Photo("m15-charged");
            Button = 0; yield return 2; yield return Photo("m16-bolt"); yield return 5; yield return Photo("m17-bolt2"); yield return 8; yield return Photo("m18-after"); yield return 30; yield return Photo("m19-slime");
            yield return Stage(Top, Left);
            yield return Throw(At(-1, 0.4), 70); yield return Photo("m20-left-up"); yield return 60;
            yield return Stage(OverWater, Away, pin: OverWater);
            yield return Throw(At(0.3, -1), 60); yield return Photo("m21-water"); yield return 12; yield return Photo("m22-water2"); yield return 60;
            yield return Stage(High, Left); Spawner.Place("Tesla coil", At(-1, 14)); yield return 3; Lonely(); Spawner.Place("Tesla coil", At(4.4, 14)); yield return 3; Lonely(); yield return 20;
            yield return Throw(Vec2.right, 50); yield return 5; yield return Photo("m24-coils"); yield return 14; yield return Photo("m24-coils2"); yield return 60;
            yield return Stage(High, Left, "Time stop"); Dummy.UseAbility(); yield return 507; Button = 1; Aim = Vec2.right; yield return WaitFor(GameTime.IsTimeStopped, 700); Button = 0; yield return 5; yield return Photo("m25-frozen"); yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 60;
            yield return Stage(Left, Away); Aim = Vec2.right; Button = 1; yield return 45; yield return Photo("m23-roof"); yield return 40; Button = 0;
            Time.captureDeltaTime = 0f;
        }

        /// <summary>Cuts the coils loose from each other, as if each had been placed by a different player.</summary>
        private static void Lonely() => TestArena.Do(() =>
        {
            foreach (SimpleSparkNode coil in Object.FindObjectsOfType<SimpleSparkNode>()) coil.childNode = null!;
        });

        internal static IEnumerator Table()
        {
            MyAbility = Mjolnir.Name;
            Say("-- mjolnir basics");
            yield return Stage(Top, Left);
            Vec2 from = Place; Aim = Vec2.right; Button = 1; yield return 20;
            Check(Now is { } h && h.Now == Mjolnir.Phase.Charging && Place.y > from.y + (Fix)0.6 && Fix.Abs(Place.x - from.x) < (Fix)0.05, $"I turn into the hammer and hover ({F(Place.y - from.y):0.0} up, {F(Place.x - from.x):0.00} sideways)");
            Vec2 hover = Place; yield return 40; Check(Now is { } h2 && h2.Now == Mjolnir.Phase.Charged && Vec2.Magnitude(Place - hover) < (Fix)0.3, "lightning strikes after 0.7 s and I stay in place");
            Paths.Clear(); Button = 0; yield return 3; Check(Paths.Count == 1 && Paths[0].Count > 5, $"letting go fires a jagged bolt ({Paths.FirstOrDefault()?.Count} points)");
            yield return 40; Check(IsSlime(Me) && Me.IsAlive && Count<Strike>() == 0 && Vec2.Magnitude(Place - from) < Fix.One, $"then I'm a slime on the platform again ({F(Vec2.Magnitude(Place - from)):0.0} off)");

            yield return Stage(Top, Left); Paths.Clear();
            Button = 1; yield return 25; Button = 0; yield return 40;
            Check(IsSlime(Me) && Paths.Count == 0 && Me.IsAlive, "letting go before the strike cancels it");
            yield return Stage(Top, Left); Paths.Clear();
            Button = 1; yield return 45 + 185; Check(Paths.Count == 1, "it fires by itself after 3 seconds"); Button = 0; yield return 40;

            yield return Stage(Left, Away); Paths.Clear();
            Button = 1; bool fizzled = false, struck = false;
            for (int i = 0; i < 60; i++) { yield return 1; struck |= Now != null && Now.Now != Mjolnir.Phase.Charging; fizzled |= i > 30 && IsSlime(Me); }
            Button = 0; yield return 30;
            Check(fizzled && !struck && Paths.Count == 0 && Me.IsAlive, "a platform overhead: it fizzles");

            var angles = new List<float>();
            for (int i = 0; i < 12; i++)
            {
                yield return Stage(At(-0.4, 24), Left, pin: At(-0.4, 24));
                yield return Throw(Vec2.right, 50); List<Vec2> p = Paths[0]; Vec2 way = p[p.Count - 1] - p[0];
                angles.Add(Mathf.Atan2(F(way.y), F(way.x)) * Mathf.Rad2Deg); yield return 20;
            }
            Pin = null;
            Check(angles.All(a => Mathf.Abs(a) < 32f) && angles.Max() - angles.Min() > 12f, $"the end lands within about 25 degrees of my aim, and it varies ({string.Join(" ", angles.Select(a => a.ToString("0")))})");

            yield return Stage(High, Near);
            yield return Throw(Vec2.right, 50); yield return 12; bool any = !Foe.IsAlive;
            for (int i = 0; i < 4 && !any; i++) { yield return Stage(High, Near); yield return Throw(Vec2.right, 50); yield return 12; any = !Foe.IsAlive; }
            Check(any && Me.IsAlive, "the bolt kills an enemy it touches");
            yield return Stage(High, At(-1.6, 14)); Button = 1; Aim = Vec2.up; yield return 38; bool before = Foe.IsAlive; yield return 12;
            Check(before && !Foe.IsAlive && Me.IsAlive, "the sky strike kills an enemy touching me"); Button = 0; yield return 60;
            yield return Stage(High, Near); Button = 1; Aim = Vec2.up; yield return 50; Check(Foe.IsAlive, "but not one further away"); Button = 0; yield return 60;

            yield return Stage(High, Left); Button = 1; Aim = Vec2.up; yield return 20; Loose(Place + At(-6, 0.3), At(60, 5)); yield return 15; Button = 0;
            Check(!Me.IsAlive, "I can be killed normally while I'm the hammer"); yield return 120;
            Check(Me.IsAlive && IsSlime(Me) && Body(Me)!.GetComponent<PlayerPhysics>().radius < (Fix)0.8, "and come back as a normal slime");

            TestArena.NoCooldowns = false;
            yield return Stage(High, Left); yield return 380;
            yield return Throw(Vec2.right, 50); yield return 120; Button = 1; yield return 10; Check(IsSlime(Me), "can't use it again during the cooldown"); Button = 0; yield return 265;
            Button = 1; yield return 10; Check(!IsSlime(Me), "can use it again after 6 seconds"); Button = 0; TestArena.NoCooldowns = true; yield return 60;
        }

        private static void Loose(Vec2 at, Vec2 speed) => TestArena.Do(() =>
        {
            BoplBody arrow = AccessTools.FieldRefAccess<BowTransform, BoplBody>("Arrow")(GameAssets.Ability("Bow").associatedGameObject.GetComponent<BowTransform>());
            BoplBody made = FixTransform.InstantiateFixed(arrow, at);
            made.StartVelocity = speed;
            made.GetComponent<IPlayerIdHolder>().SetPlayerId(Foe.Id);
        });

        internal static IEnumerator Table2()
        {
            MyAbility = Mjolnir.Name;
            Say("-- mjolnir table");
            yield return Stage(High, Left);
            Spawner.Place("Smoke", At(2, 14.5)); yield return 20; yield return Throw(Vec2.right, 50); yield return 90;
            Check(Count<FlammableSmoke>() == 0, "the bolt lights smoke");
            yield return Stage(High, Left);
            Spawner.Place("Smoke", At(-4, 15)); yield return 20; Button = 1; Aim = Vec2.up; yield return 100; Button = 0;
            Check(!Me.IsAlive && Count<FlammableSmoke>() == 0, "burning smoke kills me"); yield return 120;

            yield return Stage(High, Left); Button = 1; Aim = Vec2.up; yield return 20; Paths.Clear();
            QuantumTunnel tunnel = FixTransform.InstantiateFixed(Resources.FindObjectsOfTypeAll<QuantumTunnel>().First(q => !q.gameObject.scene.IsValid()), Place);
            tunnel.Init(Now!.gameObject, (Fix)0.5, null, true); yield return 5; yield return WaitFor(() => IsSlime(Me), 200); Button = 0; yield return 60;
            Check(Me.IsAlive && IsSlime(Me) && Paths.Count == 0, "Blink Gun: I'm teleported and the charge is cancelled");

            yield return Stage(High, Left); Button = 1; Aim = Vec2.up; yield return 10;
            Spawner.Place("Black hole", Place + At(3, 1)); yield return 30; Button = 0; Check(!Me.IsAlive, "a black hole kills me on contact"); yield return 120;
            foreach (string what in new[] { "Black hole", "White hole" })
            {
                Fix sum = Fix.Zero;
                for (int i = 0; i < 6; i++)
                {
                    yield return Stage(At(-0.4, 24), Left, pin: At(-0.4, 24)); Button = 1; Aim = Vec2.right; yield return 48; Spawner.Place(what, At(9, 30)); yield return 2;
                    Paths.Clear(); Button = 0; yield return 3; List<Vec2> p = Paths[0]; sum += p[p.Count - 1].y - (Fix)24L; yield return 10;
                }
                Pin = null; Fix average = sum / (Fix)6L;
                Check(what == "Black hole" ? average > (Fix)1L : average < (Fix)(-1L), $"{what} bends the bolt (ends {F(average):0.0} higher on average)");
            }

            yield return Stage(At(-0.4, 24), Away, "Gust", pin: At(-0.4, 24)); Button = 1; Aim = Vec2.up; yield return 20; Pin = null;
            yield return Stage(High, At(0, 14), "Gust"); Button = 1; Aim = Vec2.up; yield return 15; Vec2 was = Place;
            Dummy.UseAbility(); yield return WaitFor(() => Object.FindObjectsOfType<Shockwave>().Any(), 60); yield return 15;
            Check(Me.IsAlive && Vec2.Magnitude(Place - was) > (Fix)1L, $"Gust pushes me ({F(Vec2.Magnitude(Place - was)):0.0})"); Button = 0; yield return 60;

            bool pushed = false, lived = true;
            for (int i = 0; i < 4 && !pushed; i++)
            {
                yield return Stage(High, Near); Dummy.Holding = true; yield return 20; Fix at = Form(Foe)!.position.x;
                yield return Throw(Vec2.right, 50); yield return 14; lived &= Foe.IsAlive; pushed = Foe.IsAlive && Form(Foe) != null && Form(Foe)!.position.x > at + (Fix)2L;
            }
            Dummy.Holding = false; Check(pushed && lived, "Rock is pushed, not killed"); yield return 60;

            yield return Stage(High, Left, "Time stop"); Dummy.UseAbility(); yield return 510; Button = 1; Aim = Vec2.right; yield return WaitFor(GameTime.IsTimeStopped, 700); yield return 20; Paths.Clear();
            var phase = Now?.Now; Button = 0; yield return 60; Check(GameTime.IsTimeStopped() && Paths.Count == 0 && Now != null && Now.Now == phase, $"frozen, my hammer waits ({phase})");
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 60; Check(IsSlime(Me) && Me.IsAlive, "and I'm fine afterwards");
            yield return Stage(High, Near); Button = 2; yield return WaitFor(GameTime.IsTimeStopped, 800); Button = 0; yield return WaitFor(() => IsSlime(Me), 90); yield return 10;
            for (int i = 0; i < 4 && Foe.IsAlive; i++) { yield return Throw(Vec2.right, 50); yield return 30; }
            Check(GameTime.IsTimeStopped() && !Foe.IsAlive, "I can strike and kill while I'm the one who stopped time"); yield return WaitFor(() => !GameTime.IsTimeStopped(), 900);

            foreach (string gun in new[] { "Growth ray", "Shrink ray" })
            {
                yield return Stage(High, At(3, 14), gun); Dummy.UseAbility(); yield return 90; Slimes.Respawn(Foe, Left); yield return 30;
                Vec2 at = Place; yield return Throw(At(1, 1), 50); List<Vec2> p = Paths[0]; Fix far = Vec2.Magnitude(p[p.Count - 1] - p[0]); yield return 40;
                Check(IsSlime(Me) && Me.IsAlive && (gun[0] == 'G' ? far > (Fix)30L : far < (Fix)17L), $"{gun}: size {F(Me.Scale):0.00}, bolt reaches {F(far):0.0}");
                yield return 30; Check(Vec2.Magnitude(Place - at) < Fix.One && Fix.Abs(Body(Me)!.GetComponent<PlayerPhysics>().radius - (Fix)0.76 * Me.Scale) < (Fix)0.05, "and I stand normally afterwards");
            }

            yield return Stage(High, At(3, 14), "Magnet gun"); Paths.Clear(); Dummy.Holding = true; yield return 40; Button = 1; Aim = Vec2.up; yield return 20; bool was2 = Now != null; yield return WaitFor(() => Now == null, 300); yield return 10; Button = 0;
            Check(Now == null && Paths.Count == 0, $"Magnet Gun cancels the charge (hammer first {was2})"); Dummy.Holding = false; yield return 90;

            foreach (string name in new[] { "Grenade", "Mine", "Missile" })
            {
                bool off = false;
                for (int i = 0; i < 4 && !off; i++)
                {
                    yield return Stage(High, Left); Spawner.Place(name, At(2, name == "Missile" ? 15 : 14)); yield return name == "Mine" ? 125 : 8;
                    FixTransform thing = name == "Grenade" ? Find<Grenade>().GetComponent<FixTransform>() : name == "Mine" ? Find<Mine>().GetComponent<FixTransform>() : Find<Missile>().GetComponent<FixTransform>();
                    yield return Throw(thing.position - Place, 50); yield return 25; off = thing == null || thing.IsDestroyed || !thing.gameObject.activeInHierarchy;
                }
                Check(off, $"the bolt sets off a {name}");
            }
            yield return Stage(High, Left); Button = 1; Aim = Vec2.up; yield return 10; Spawner.Place("Grenade", Place + At(2, 1)); yield return 30; Button = 0; Check(!Me.IsAlive, "explosions kill me"); yield return 120;

            yield return Stage(High, Left); Button = 1; Aim = Vec2.up; yield return 5;
            Spawner.Place("Tesla coil", At(-6.5, 14)); Spawner.Place("Tesla coil", At(-0.5, 14)); yield return 30; bool still = Now != null && Now.Now == Mjolnir.Phase.Charging; yield return 60; Button = 0;
            Check(!Me.IsAlive, $"a Tesla line kills me (still charging before {still})"); yield return 120;

            bool linked = false, killed = false;
            for (int i = 0; i < 5 && !linked; i++)
            {
                yield return Stage(High, At(1.6, 14));
                Spawner.Place("Tesla coil", At(-1, 14)); yield return 3; Lonely(); Spawner.Place("Tesla coil", At(4.4, 14)); yield return 3; Lonely(); yield return 10;
                yield return Throw(At(1, -0.1), 50); linked = Paths.Count >= 2; yield return 20; killed = !Foe.IsAlive;
            }
            Say($"  coils: {Count<SimpleSparkNode>()}, linked {linked}, foe between them dead {killed}");
            Check(linked && killed, "the bolt links lone coils for a moment, and that line kills"); yield return 60;

            yield return Stage(OverWater, Away, pin: OverWater); yield return Throw(At(0, -1), 50); bool wet = Paths.Count == 2 && Mathf.Abs(F(Paths[1][0].y) + 11.3f) < 1.2f; int boxes = Count<Strike>(); yield return 15;
            Check(wet && Count<Strike>() == 1, $"the bolt spreads along water for a moment ({boxes} boxes, then {Count<Strike>()})"); yield return 40; Check(Count<Strike>() == 0, "and stops"); Pin = null; yield return 60;
            yield return Stage(OverWater, Away, pin: OverWater); Button = 1; Aim = Vec2.up; yield return 20; Pin = At(33, -13); yield return 6; Pin = null; yield return 5; Button = 0; Check(!Me.IsAlive, "water kills me"); yield return 120;

            Say("-- mjolnir and my other abilities");
            bool back = false;
            for (int i = 0; i < 6 && !back; i++)
            {
                yield return Stage(High, Near, Shield.Name); Button = 1; Aim = Vec2.right; yield return 40; Dummy.Holding = true; yield return 12; Paths.Clear(); Button = 0; yield return 3;
                List<Vec2> p = Paths[0]; int turn = p.FindIndex(1, x => x.x < p[p.IndexOf(x) - 1].x); back = turn > 0 && Foe.IsAlive;
                if (back) Say($"  bounced at {p[turn - 1]}, ended at {p[p.Count - 1]}, me alive {Me.IsAlive}"); yield return 20; Dummy.Holding = false; yield return 60;
            }
            Check(back, "the bolt bounces off a Shield, which survives");
            yield return Stage(High, Near, Shield.Name); Dummy.UseAbility(); yield return 22; Button = 1; Aim = Vec2.up; yield return 40; Button = 0; Check(!Me.IsAlive, "a Shield hitting me while I charge kills me"); yield return 120;
            yield return Stage(High, Left); Button = 1; Aim = Vec2.up; yield return 20; Slime(Foe)!.GetComponent<PlayerCollision>(); yield return 60; Button = 0; yield return 60; Check(IsSlime(Me) && Me.IsAlive, "straight up works too");
        }
    }
}
