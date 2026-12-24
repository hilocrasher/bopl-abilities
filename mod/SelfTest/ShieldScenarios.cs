using System.Collections;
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
    internal static class ShieldScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), OverWater = At(33, 0);

        private static Shield? Now => Object.FindObjectsOfType<Shield>().FirstOrDefault(s => !s.IsDestroyed);
        private static Shield.Phase? Phase => Now == null ? (Shield.Phase?)null : Now.Now;
        private static Vec2 Place => Form(Me)!.position;
        private static float F(Fix x) => (float)x;

        internal static IEnumerator Looks()
        {
            MyAbility = Shield.Name;
            Time.captureDeltaTime = 1f / 60f;
            yield return Stage(Left, Away);
            Aim = Vec2.NormalizedSafe(At(1, 0.5)); Button = 1;
            yield return 2; yield return Photo("s10-enter");
            yield return 25; yield return Photo("s11-aim");
            Button = 0; yield return 6; yield return Photo("s12-fly");
            yield return WaitFor(() => Phase != Shield.Phase.Flying || Now!.BouncesLeft < Tuning.Shield.Bounces, 60); yield return 3; yield return Photo("s13-bounce");
            yield return WaitFor(() => Phase != Shield.Phase.Flying, 200); yield return 8; yield return Photo("s14-return");
            yield return WaitFor(() => IsSlime(Me), 200); yield return 2; yield return Photo("s15-back");
            yield return Stage(OverWater, Away, pin: OverWater);
            Pin = null; Aim = Vec2.NormalizedSafe(At(0.6, -1)); Button = 1; yield return 8; Button = 0;
            yield return WaitFor(() => Now == null || Form(Me)!.position.y < (Fix)(-9), 60); yield return 2; yield return Photo("s16-water");
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Table()
        {
            MyAbility = Shield.Name;
            Say("-- shield basics");
            yield return Stage(Left, Away);
            Vec2 from = Place;
            Button = 1; Aim = Vec2.right; yield return 30;
            Check(Phase == Shield.Phase.Aiming && Vec2.Magnitude(Place - from) < (Fix)3L, "holding turns me into the shield and keeps me in place");
            Button = 0; yield return 12;
            Check(Phase == Shield.Phase.Flying && Place.x > from.x + (Fix)6L, $"letting go launches me ({F(Place.x - from.x):0.0} after 0.2 s)");
            Fix far = Fix.Zero; int ticks = 12;
            while (!IsSlime(Me) && ticks < 400) { far = Fix.Max(far, Vec2.Magnitude(Place - from)); ticks++; yield return 1; }
            Check(IsSlime(Me) && Me.IsAlive && Vec2.Magnitude(Place - from) < (Fix)1.5, $"I fly back to where I launched (went {F(far):0} away, {ticks / 60f:0.0} s, ends {F(Vec2.Magnitude(Place - from)):0.0} off)");
            yield return 5;
            Check(Body(Me)!.GetComponent<PlayerPhysics>().IsGrounded(), "and stand on the platform again");

            yield return Stage(Left, Away);
            Button = 1; Aim = Vec2.right; yield return 100;
            Check(Phase != Shield.Phase.Aiming, "it launches by itself if I hold it too long"); Button = 0;
            yield return WaitFor(() => IsSlime(Me), 300);

            yield return Stage(Left, Middle);
            yield return Shoot(Vec2.right); yield return 20;
            Check(!Foe.IsAlive && Me.IsAlive, "touching an enemy kills them");
            yield return WaitFor(() => IsSlime(Me), 300); Check(IsSlime(Me), "and I still come back"); yield return 60;

            Say("-- shield bounces");
            int most = 0;
            foreach (double angle in new[] { 1.2, 1.35, 1.8, 2.0 })
            {
                yield return Stage(Left, Away + At(30, 0));
                Fix spot = Body(Me)!.GetComponent<PlayerPhysics>().LocalPlatformPos;
                yield return Shoot(new Vec2((Fix)angle)); int least = 4; bool inside = false;
                for (int i = 0; i < 500 && !IsSlime(Me) && Me.IsAlive; i++)
                {
                    if (Now != null) { least = System.Math.Min(least, Now.BouncesLeft); inside |= Now.Now == Shield.Phase.Returning && DetPhysics.Get().PointCheckAllRoundedRects(Place); }
                    yield return 1;
                }
                most = System.Math.Max(most, 4 - least);
                Say($"  angle {angle}: {4 - least} bounces, through terrain {inside}, alive {Me.IsAlive}");
                Check(Me.IsAlive && IsSlime(Me) && Fix.Abs(Body(Me)!.GetComponent<PlayerPhysics>().LocalPlatformPos - spot) < (Fix)0.01 && least >= 0, $"bounces ({4 - least}) and comes home");
            }
            Check(most >= 2, $"bounces off more than one thing (most {most})");

            yield return Stage(At(-13.9, 8), Away);
            StickyRoundedRectangle ground = Body(Me)!.GetComponent<PlayerPhysics>().getAttachedGround();
            yield return Shoot(At(-0.3, 1)); yield return 5;
            FixTransform rock = ground.GetComponent<FixTransform>(); ground.GetComponent<BoplBody>().position = rock.position + At(5, 1);
            yield return WaitFor(() => IsSlime(Me), 300); yield return 3;
            Check(Body(Me)!.GetComponent<PlayerPhysics>().getAttachedGround() == ground, "I return to a platform that moved");
            yield return Shoot(At(-0.3, 1)); yield return 5;
            TestArena.Do(() => ground.gameObject.SetActive(false));
            yield return WaitFor(() => IsSlime(Me), 300);
            Check(Me.IsAlive && !Body(Me)!.GetComponent<PlayerPhysics>().IsGrounded(), "platform gone: I turn back where the flight ends");
            TestArena.Do(() => ground.gameObject.SetActive(true)); yield return 30;

            yield return Stage(At(-0.4, 20), Away + At(30, 0), pin: At(-0.4, 20)); Pin = null;
            yield return Shoot(Vec2.up); yield return 10;
            FixTransform blocker = Object.FindObjectsOfType<StickyRoundedRectangle>().Select(g => g.GetComponent<FixTransform>()).OrderBy(g => F(Vec2.SqrMagnitude(g.position - Away))).First();
            for (int i = 0; i < 300 && !IsSlime(Me) && Me.IsAlive; i++) { blocker.GetComponent<BoplBody>().position = At(-0.4, 20); yield return 1; } // it wants to drift home
            yield return 5;
            Check(Me.IsAlive && Body(Me)!.GetComponent<PlayerPhysics>().IsGrounded(), "a platform moved into my way: I turn back standing on it");

            Say("-- shield table");
            yield return Stage(Left, Away);
            Button = 1; Aim = Vec2.right; yield return 8;
            Spawner.Place("Smoke", At(-9, -2)); Spawner.Place("Grenade", At(-8, 0)); yield return 5; Button = 0; yield return 90;
            Check(Me.IsAlive, "burning smoke and a grenade don't kill me"); yield return WaitFor(() => IsSlime(Me), 300);

            yield return Stage(Left, Middle, "Blink gun");
            Button = 1; Aim = Vec2.up; Dummy.UseAbility(); yield return 5;
            yield return WaitFor(() => Now == null, 80); bool vanished = Now == null && !IsSlime(Me); Button = 0;
            yield return WaitFor(() => IsSlime(Me), 200);
            Check(vanished && Me.IsAlive && Vec2.Magnitude(Place - Left) > (Fix)2L, $"Blink Gun: I'm teleported and turn back (vanished {vanished}, now at {Place})");

            yield return Stage(Left, Away);
            Spawner.Place("Black hole", At(8, 0)); yield return 2;
            yield return Shoot(Vec2.right); yield return 60;
            Check(!Me.IsAlive, "a black hole kills me on contact"); yield return 100;

            Fix straight = Fix.Zero;
            foreach (string hole in new[] { "", "Black hole", "White hole" })
            {
                yield return Stage(Left, Away);
                if (hole != "") { Spawner.Place(hole, At(3, 3)); yield return 2; }
                yield return Shoot(Vec2.right); Fix reached = Place.y;
                for (int i = 0; i < 26 && Phase == Shield.Phase.Flying; i++) { reached = Place.y; if (i % 6 == 0) Note($"{Place} v {Now!.GetComponent<BoplBody>().velocity}"); yield return 1; }
                if (hole == "") straight = reached;
                else Check(hole[0] == 'B' ? reached > straight + (Fix)0.3 : reached < straight - (Fix)0.3 || Now?.BouncesLeft < Tuning.Shield.Bounces, $"{hole} bends my path ({F(reached - straight):0.0})");
                yield return 100;
            }

            yield return Stage(Left, At(-2, -3), "Gust");
            Dummy.UseAbility(); Button = 1; Aim = Vec2.NormalizedSafe(At(-0.2, 1)); yield return 12; from = Place; Button = 0;
            Fix pushed = Fix.Zero;
            for (int i = 0; i < 40; i++) { if (Now != null) pushed = Fix.Max(pushed, Fix.Abs(Place.x - from.x)); yield return 1; }
            yield return WaitFor(() => IsSlime(Me), 300); yield return 8;
            Check(Me.IsAlive && IsSlime(Me) && Vec2.Magnitude(Place - from) < (Fix)6L, $"Gust pushes me ({F(pushed):0.0}) and I still return ({F(Vec2.Magnitude(Place - from)):0.0} off)");

            yield return Stage(Left, Middle);
            Dummy.Holding = true; yield return 15;
            yield return Shoot(Form(Foe)!.position - Place); yield return 15;
            Check(Me.IsAlive && Foe.IsAlive, "Shield and Rock bounce, nobody dies"); Dummy.Holding = false;
            yield return WaitFor(() => IsSlime(Me), 300);

            yield return Stage(Left, Middle, Shield.Name);
            Dummy.Holding = true; yield return 5;
            yield return Shoot(Form(Foe)!.position - Place); yield return 15;
            Check(Me.IsAlive && Foe.IsAlive, "two Shields bounce off each other"); Dummy.Holding = false;
            yield return WaitFor(() => IsSlime(Me) && IsSlime(Foe), 300);

            yield return Stage(Left, Away);
            Button = 2; yield return WaitFor(GameTime.IsTimeStopped, 800); Button = 0;
            yield return WaitFor(() => IsSlime(Me), 90); yield return 10; from = Place;
            yield return Shoot(Vec2.right); Vec2 frozen = Place; yield return 60;
            Check(GameTime.IsTimeStopped() && Phase == Shield.Phase.Flying && Vec2.Magnitude(Place - frozen) < (Fix)0.1, "Time Stop freezes me mid-flight");
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 10;
            Check(Place.x > frozen.x + (Fix)2L, "and I carry on after"); yield return WaitFor(() => IsSlime(Me), 300);

            foreach (string gun in new[] { "Growth ray", "Shrink ray" })
            {
                yield return Stage(Left, Middle, gun);
                Dummy.UseAbility(); yield return 90; Slimes.Respawn(Foe, Away); yield return 30;
                Button = 1; Aim = Vec2.right; yield return 10;
                Check(Now != null && Now.GetComponent<DPhysicsCircle>().Scale == Me.Scale && Me.Scale != Fix.One, $"{gun}: the shield scales with me ({F(Me.Scale):0.00})");
                Button = 0; yield return WaitFor(() => IsSlime(Me), 300); Check(IsSlime(Me), $"{gun}: and still comes home");
            }

            yield return Stage(Left, At(-6, -3), "Magnet gun");
            Button = 1; Aim = Vec2.right; yield return 5; Dummy.Holding = true;
            yield return WaitFor(() => Phase == Shield.Phase.Held, 90); bool held = Phase == Shield.Phase.Held;
            Button = 0; Dummy.Holding = false; yield return 20; Shield.Phase? then = Phase;
            yield return WaitFor(() => IsSlime(Me) || !Me.IsAlive, 300);
            Check(held && then == Shield.Phase.Thrown, $"Magnet Gun grabs me and throws me (held {held}, then {then}, alive {Me.IsAlive})"); yield return 100;

            foreach (string name in new[] { "Grenade", "Mine", "Missile" })
            {
                yield return Stage(Left, Away);
                Spawner.Place(name, At(0, name == "Missile" ? 0 : -3)); yield return name == "Mine" ? 200 : 8;
                FixTransform thing = name == "Grenade" ? Find<Grenade>().GetComponent<FixTransform>() : name == "Mine" ? Find<Mine>().GetComponent<FixTransform>() : Find<Missile>().GetComponent<FixTransform>();
                yield return Shoot(thing.position - Place, 9); yield return 45;
                Check(Me.IsAlive && (thing == null || thing.IsDestroyed || !thing.gameObject.activeInHierarchy), $"{name}: I set it off and survive (alive {Me.IsAlive})");
                yield return WaitFor(() => IsSlime(Me), 300);
            }

            yield return Stage(Left, Away);
            Spawner.Place("Tesla coil", At(0, -3)); Spawner.Place("Tesla coil", At(0.2, 6)); yield return 120;
            yield return Shoot(At(1, 0.12)); yield return 30;
            Check(Me.IsAlive, "I pass a Tesla line safely"); yield return WaitFor(() => IsSlime(Me), 300);

            yield return Stage(Left, Middle, "Bow");
            Button = 1; Aim = Vec2.up; Dummy.UseAbility(); yield return 60;
            Check(Me.IsAlive, "an arrow can't kill me"); Button = 0; yield return WaitFor(() => IsSlime(Me), 300); yield return 5;
            Check(Me.IsAlive && IsSlime(Me), "and I turn back fine after being hit");

            yield return Stage(Left, Middle, Repulsor.Name);
            Button = 1; Aim = Vec2.up; Dummy.UseAbility(); yield return 50;
            Check(Me.IsAlive && BeamPath.Count >= 3, $"a Repulsor blast bounces off me ({string.Join(" ", BeamPath)}, shooter alive {Foe.IsAlive})");
            Button = 0; yield return 120;

            Say("-- shield water");
            yield return Stage(OverWater, Away, pin: OverWater); Pin = null;
            Aim = Vec2.NormalizedSafe(At(0.6, -1)); Button = 1; yield return 8; Button = 0;
            Fix lowest = (Fix)99L; for (int i = 0; i < 25 && Now != null; i++) { lowest = Fix.Min(lowest, Place.y); yield return 1; }
            Check(Me.IsAlive && Now != null && Place.y > lowest + Fix.One, $"I skip off water once (lowest {F(lowest):0.0}, now {(Now == null ? 0 : F(Place.y)):0.0})");
            if (Now != null) { AccessTools.Field(typeof(Shield), "lastVelocity").SetValue(Now, At(0, -50)); Now.GetComponent<BoplBody>().velocity = At(0, -50); }
            yield return 40;
            Check(!Me.IsAlive, "the second touch kills me"); yield return 120;
        }
    }
}
