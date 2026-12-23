using System.Collections;
using System.Linq;
using BoplAbilities.Abilities.Extras;
using BoplAbilities.Arena;
using BoplFixedMath;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The extra abilities: Web Shot, Snap and Sling Ring.</summary>
    internal static class ExtraScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), High = At(-4, 14), OverWater = At(33, 0);
        private static float F(Fix x) => (float)x;
        private static Vec2 Place => Form(Me)!.position;
        private static Vec2 FoeAt => Form(Foe)!.position;
        private static Portals? Open => Object.FindObjectsOfType<Portals>().FirstOrDefault(p => !p.IsDestroyed);

        private static IEnumerator Press(Vec2 aim, int hold = 12) { Aim = Vec2.NormalizedSafe(aim); Button = 1; yield return hold; Button = 0; }

        internal static IEnumerator Looks()
        {
            Time.captureDeltaTime = 1f / 60f;
            MyAbility = WebShot.Name;
            yield return Stage(Middle, Right);
            Aim = Vec2.right; Button = 1; yield return 10; yield return Photo("e10-web-aim"); Button = 0;
            yield return 3; yield return Photo("e11-web-out"); yield return 3; yield return Photo("e12-web-pull"); yield return 6; yield return Photo("e13-web-near"); yield return 60;
            yield return Stage(Middle, Away);
            Aim = Vec2.NormalizedSafe(At(-0.3, 1)); Button = 1; yield return 10; Button = 0; yield return 4; yield return Photo("e14-zip"); yield return 5; yield return Photo("e15-zip-far"); yield return 25; yield return Photo("e16-there"); yield return 30;

            MyAbility = Snap.Name;
            yield return Stage(High, Right); Spawner.Place("Grenade", At(3, -3)); Spawner.Place("Mine", At(-8, -3)); yield return 20;
            Aim = Vec2.right; Button = 1; yield return 25; yield return Photo("e20-snap-charge"); yield return 22; yield return Photo("e21-snap-ready");
            yield return 4; yield return Photo("e22-snap"); yield return 6; yield return Photo("e23-dust"); yield return 40; Button = 0; yield return Photo("e24-shake"); yield return 40; yield return Photo("e25-gone"); yield return 200; yield return Photo("e26-back");

            MyAbility = SlingRing.Name;
            yield return Stage(Left, Away);
            Aim = Vec2.NormalizedSafe(At(1, 0.02)); Button = 1; yield return 12; yield return Photo("e30-ring-aim"); Button = 0; yield return 8; yield return Photo("e31-opening"); yield return 14; yield return Photo("e32-open");
            Walk = 1; yield return 14; yield return Photo("e33-in"); yield return 6; yield return Photo("e34-out"); Walk = 0; yield return 100;
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Web()
        {
            MyAbility = WebShot.Name; Say("-- web shot");
            yield return Stage(Middle, Right); Fix gap = Vec2.Distance(Place, FoeAt), closest = gap;
            yield return Press(Vec2.right); for (int i = 0; i < 60; i++) { yield return 1; if (Foe.IsAlive) closest = Fix.Min(closest, Vec2.Distance(Place, FoeAt)); }
            Check(Me.IsAlive && Foe.IsAlive && closest < gap * (Fix)0.5, $"pulls an enemy to me, nobody dies ({F(gap):0.0} apart, then {F(closest):0.0})");
            Vec2 from;
            foreach (double far in new[] { 4.0, 14.0, 20.0 })
            {
                yield return Stage(Left, At(-12 + far, -3)); gap = closest = Vec2.Distance(Place, FoeAt); Fix passed = Fix.Zero;
                yield return Press(Vec2.right); for (int i = 0; i < 80; i++) { yield return 1; if (Foe.IsAlive) { closest = Fix.Min(closest, Vec2.Distance(Place, FoeAt)); passed = Fix.Max(passed, Place.x - FoeAt.x); } }
                Say($"  from {F(gap):0.0}: as close as {F(closest):0.0}, past me by {F(passed):0.0}, alive {Me.IsAlive} {Foe.IsAlive}, ends {F(Vec2.Distance(Place, FoeAt)):0.0} away");
            }

            yield return Stage(Middle, Away); from = Place;
            yield return Press(At(-0.3, 1)); yield return 40;
            Check(Me.IsAlive && IsSlime(Me) && Place.y > from.y + (Fix)8L && Slime(Me)!.GetComponent<PlayerPhysics>().IsGrounded(), $"zips up to a platform and sticks to it (from {from} to {Place})");
            yield return Stage(Middle, Away); from = Place;
            yield return Press(Vec2.down); yield return 20;
            Check(IsSlime(Me) && Vec2.Distance(from, Place) < (Fix)0.5, "aiming at the ground under me does nothing");
            yield return Stage(High, Left); from = Place;
            yield return Press(Vec2.up); yield return 20;
            Check(IsSlime(Me) && Vec2.Distance(from, Place) < (Fix)0.5, "a web into the empty sky does nothing");
            yield return Stage(OverWater, Away, pin: OverWater);
            yield return Press(Vec2.down); yield return 20; Pin = null;
            Check(Me.IsAlive, "a web into the water is lost"); yield return 60;

            foreach (string thing in new[] { "Grenade", "Boulder", "Mine", "Black hole", "Tesla coil", "Smoke" })
            {
                yield return Stage(Middle, Away); int things = Object.FindObjectsOfType<FixTransform>().Length;
                var before = Object.FindObjectsOfType<FixTransform>().ToList();
                Spawner.Place(thing, At(9, 1)); yield return 3;
                FixTransform? it = Object.FindObjectsOfType<FixTransform>().Where(f => !before.Contains(f)).OrderBy(f => F(Vec2.Distance(f.position, At(9, 1)))).FirstOrDefault();
                if (it == null) { Say($"  {thing}: not found"); continue; }
                yield return Press((it.position + Vec2.down * (Fix)0.3) - Place, 5); Fix start = it.IsDestroyed ? Fix.Zero : it.position.x; from = Place; yield return 14;
                Say($"  {thing}: it moved {(it.IsDestroyed ? "(gone)" : F(it.position.x - start).ToString("0.0"))}, I moved {(Me.IsAlive ? F(Vec2.Distance(from, Place)).ToString("0.0") : "(dead)")}");
                yield return 60;
            }

            yield return Stage(Middle, Away);
            yield return Press(At(-0.3, 1), 6); yield return 2; bool zipping = !IsSlime(Me);
            TestArena.Do(() => { foreach (var g in Object.FindObjectsOfType<StickyRoundedRectangle>().Where(g => g.GetComponent<FixTransform>().position.y > (Fix)5L)) Updater.DestroyFix(g.gameObject); });
            yield return 60;
            Check(zipping && IsSlime(Me), $"the platform disappears while I fly there: I turn back (alive {Me.IsAlive})"); yield return Fresh();
        }

        private static int Vanishing => Object.FindObjectsOfType<QuantumTunnel>().Count(t => !t.IsDestroyed && t.Victim != null);

        internal static IEnumerator Snaps()
        {
            MyAbility = Snap.Name; Say("-- snap");
            yield return Stage(High, Left);
            yield return Press(Vec2.right, 30); yield return 5;
            Check(Vanishing == 0 && IsSlime(Me), "letting go early cancels it");
            var picks = new System.Collections.Generic.HashSet<string>();
            for (int round = 0; round < 6; round++)
            {
                yield return Stage(High, Left);
                uint seed = (uint)round + 5; TestArena.Do(() => Updater.InitSeed(seed)); // a reloaded level always starts with the same dice
                Spawner.Place("Grenade", At(3, -3)); Spawner.Place("Mine", At(-8, -3)); Spawner.Place("Boulder", At(8, 0)); yield return 30;
                StickyRoundedRectangle mine = Slime(Me)!.GetComponent<PlayerPhysics>().getAttachedGround();
                int platforms = Object.FindObjectsOfType<StickyRoundedRectangle>().Length;
                Button = 1; Aim = Vec2.right; yield return WaitFor(() => Vanishing > 0, 90); int picked = Vanishing; string who = string.Join(", ", Object.FindObjectsOfType<QuantumTunnel>().Where(t => !t.IsDestroyed && t.Victim != null).Select(t => $"{t.Victim.name.Replace("(Clone)", "")} {t.Victim.GetComponent<FixTransform>().position.x.ToString().Split('.')[0]}").OrderBy(n => n)); Button = 0; bool safe = true;
                int fewest = platforms;
                for (int i = 0; i < 110; i++) { yield return 1; safe &= mine.gameObject.activeInHierarchy && Me.IsAlive; fewest = Mathf.Min(fewest, Object.FindObjectsOfType<StickyRoundedRectangle>().Length); }
                yield return 260; int later = Object.FindObjectsOfType<StickyRoundedRectangle>().Length;
                Check(picked > 0 && safe && later >= platforms - 1 && Vanishing == 0, $"snap {round + 1}: {picked} things vanish, my platform and I stay, everything returns ({platforms} platforms, then {fewest}, then {later}; foe alive {Foe.IsAlive})"); Say("    " + who); picks.Add(who);
                yield return 60;
            }
            Check(picks.Count >= 4, $"it's a different half every time ({picks.Count} of 6)");
        }

        internal static IEnumerator Ring()
        {
            MyAbility = SlingRing.Name; Say("-- sling ring");
            yield return Stage(Left, Away);
            yield return Press(Vec2.right); yield return 20; Portals p = Open!;
            Check(p != null && Count<Portals>() == 1 && IsSlime(Me), "two portals open"); if (p == null) yield break;
            Say($"  near {p.Near}, far {p.Far}, size {p.Size}");
            Walk = 1; Fix jump = Fix.Zero; Vec2 last = Place; for (int i = 0; i < 60 && Me.IsAlive && p.Trips == 0; i++) { last = Place; yield return 1; jump = Place.x - last.x; }
            Check(jump > (Fix)10L, $"walking in brings me out of the other ({F(jump):0.0} in one tick)");
            last = Place; yield return 4; Fix speed = (Place.x - last.x) * (Fix)15L; Walk = 0; yield return 15;
            Check(p.Trips == 1 && speed > (Fix)3L, $"I keep my speed ({F(speed):0.0}) and don't get sent back ({p.Trips} trip)"); yield return 60;

            yield return Stage(Left, Away); yield return Press(Vec2.right); yield return 20; p = Open!;
            Spawner.Place("Grenade", p.Near + Vec2.up * (Fix)4L); yield return 2;
            var grenade = Object.FindObjectsOfType<GrenadeExplode>().OrderBy(g => F(Vec2.Distance(g.GetComponent<FixTransform>().position, p.Near))).First().GetComponent<FixTransform>();
            yield return WaitFor(() => p.Trips > 0 || grenade.IsDestroyed, 120);
            Check(p.Trips == 1 && !grenade.IsDestroyed && Vec2.Distance(grenade.position, p.Far) < (Fix)4L, "a grenade falls through"); yield return 60;

            yield return Stage(Left, Right); yield return Press(At(1, 0.03)); yield return 20; p = Open!; Fix foeX = FoeAt.x;
            TestArena.Do(() => { Slime(Foe)!.GetComponent<PlayerPhysics>().UnGround(); Form(Foe)!.position = p.Near + Vec2.up * (Fix)3L; }); yield return WaitFor(() => p.Trips > 0, 150);
            Check(p.Trips > 0 && Vec2.Distance(FoeAt, p.Far) < (Fix)5L, "enemies fall through too"); yield return 60;

            yield return Stage(Left, Away); yield return Press(Vec2.right); yield return 30; p = Open!; Vec2 old = p.Far;
            yield return Press(At(1, 0.3)); yield return 20;
            Check(Count<Portals>() == 1 && Open!.Far != old, "a new pair closes the old one");
            yield return 330; Check(Count<Portals>() == 0, "they close after 5 seconds");
            yield return Stage(Middle, Away); yield return Press(Vec2.down); yield return 20;
            Check(Count<Portals>() == 0 && IsSlime(Me), "no room: nothing opens");
            yield return Stage(Middle, Away); yield return Press(Vec2.up); yield return 20; p = Open!;
            bool roof = p != null; if (roof) { Say($"  upwards: near {p!.Near}, far {p.Far}"); Jump = true; yield return WaitFor(() => p.Trips > 0, 60); Jump = false; roof = p.Trips > 0; yield return 5; }
            Check(roof && Me.IsAlive, $"jumping into one above me takes me up (now at {Place})"); yield return 60;
        }

        private static FixTransform? Newest(System.Collections.Generic.List<FixTransform> before, Vec2 at) =>
            Object.FindObjectsOfType<FixTransform>().Where(f => !before.Contains(f) && !f.IsDestroyed && (f.GetComponent<BoplBody>() != null || f.GetComponent<BlackHole>() != null)).OrderBy(f => F(Vec2.Distance(f.position, at))).FirstOrDefault();

        /// <summary>What goes through a portal.</summary>
        internal static IEnumerator RingTable()
        {
            MyAbility = SlingRing.Name; Say("-- sling ring table");
            foreach (string thing in new[] { "Grenade", "Mine", "Missile", "Arrow", "Boulder", "Black hole" })
            {
                yield return Stage(High, Left); yield return Press(At(1, 0.05)); yield return 20; Portals p = Open!; p.gameObject.name = "watched";
                var before = Object.FindObjectsOfType<FixTransform>().ToList(); Vec2 from = p.Near + At(0, 5);
                Spawner.Place(thing, from); yield return 1; FixTransform? it = Newest(before, from);
                if (it == null) { Check(false, $"{thing}: not found"); continue; }
                bool hole = it.GetComponent<BlackHole>() != null;
                for (int i = 0; i < 60 && p.Trips == 0 && !it.IsDestroyed; i++)
                {
                    TestArena.Do(() => { var b = it.GetComponent<BoplBody>(); if (hole) it.position += Vec2.NormalizedSafe(p.Near - it.position) * (Fix)0.2; else if (b.HasBeenInitialized) b.velocity = Vec2.NormalizedSafe(p.Near - it.position) * (Fix)30L; }); yield return 1;
                }
                bool there = !it.IsDestroyed && Vec2.Distance(it.position, p.Far) < (Fix)3L; Fix speed = it.IsDestroyed || hole ? Fix.Zero : Vec2.Magnitude(it.GetComponent<BoplBody>().velocity);
                Check(hole ? p.Trips == 0 : p.Trips == 1 && there && speed > (Fix)15L, $"{thing}: {(hole ? "doesn't go through" : "goes through and keeps its speed")} ({p.Trips} trips, speed {F(speed):0})");
                yield return 30;
            }
            yield return Stage(High, Left, Abilities.HawkeyeBow.Name); yield return Press(At(1, 0.05)); yield return 25; Portals through = Open!;
            int shots = 0;
            TestArena.Do(() => { Take(Abilities.HawkeyeBow.Name); Slimes.Respawn(Me, High); }); yield return 125;
            yield return BowScenarios.Fire(Abilities.Tip.Explosive, Vec2.right, 60); for (int i = 0; i < 20; i++) { yield return 1; shots = through.Trips; }
            Check(shots >= 1, $"Hawkeye's arrows go through ({shots})"); yield return 60;
            foreach (string mine in new[] { "Rock", "Shield", "Mjolnir", "Hulk Smash", "Dash" })
            {
                if (SteamManager.instance.abilityIcons.sprites.All(s => s.name != mine)) { Say($"  no ability called {mine}"); continue; }
                yield return Stage(High, Left); yield return Press(At(1, 0.05)); yield return 25; Portals p = Open!;
                TestArena.Do(() => { Take(mine); Slimes.Respawn(Me, High); }); yield return 130;
                Aim = Vec2.right; Button = 1; yield return 20; if (mine != "Mjolnir") Button = 0; yield return 2;
                TestArena.Do(() => { if (Form(Me) is { } f) { if (f.GetComponent<PlayerPhysics>() is { } legs && legs.IsGrounded()) legs.UnGround(); f.position = p.Near + At(0, 4); } }); yield return 2;
                int trips = p.Trips; bool turned = !IsSlime(Me);
                TestArena.Do(() => { if (Form(Me) is { } f) f.position = p.Near + At(0, 0.2); }); yield return 2;
                bool went = p.Trips > trips; Vec2 at = Me.IsAlive ? Place : Vec2.zero; Button = 0; yield return 200;
                Check(went && at != Vec2.zero && (Me.IsAlive || mine == "Rock"), $"as {mine} ({(turned ? "mid-ability" : "slime")}): I go through and come out alive (at {at}, alive later {Me.IsAlive}, slime {IsSlime(Me)})");
                if (Me.IsAlive) continue;
                Say("    " + string.Join("; ", Diary));
                // The same without a portal, to see whether it's the portal or the fall afterwards.
                yield return Stage(High, Left); yield return 35; TestArena.Do(() => { Take(mine); Slimes.Respawn(Me, High); }); yield return 130;
                Button = 1; yield return 20; Button = 0; yield return 2; TestArena.Do(() => { if (Form(Me) is { } f) f.position = at; });
                for (int i = 0; i < 200 && Me.IsAlive; i++) { if (i % 20 == 0) Say($"    without a portal, tick {i}: at {Place}"); yield return 1; }
                Say($"    without a portal: alive {Me.IsAlive}; " + string.Join("; ", Diary));
            }
            Say("-- sling ring and Time Stop");
            yield return Stage(High, Left, "Time stop"); Dummy.UseAbility(); yield return 470; yield return Press(At(1, 0.05)); yield return 5; Portals held = Open!; Fix age = held.Age;
            yield return WaitFor(() => GameTime.IsTimeStopped(), 200); Say($"  time stopped {GameTime.IsTimeStopped()}, portals gone {held.IsDestroyed}"); age = held.IsDestroyed ? Fix.Zero : held.Age; yield return 40;
            Check(GameTime.IsTimeStopped() && !held.IsDestroyed && held.Age == age, "portals wait while time stands still"); yield return WaitFor(() => !GameTime.IsTimeStopped(), 900);
        }

        /// <summary>Run with Share = 1, so everything goes.</summary>
        internal static IEnumerator SnapAll()
        {
            MyAbility = Snap.Name; Say("-- snap takes everything");
            foreach (string thing in new[] { "Smoke", "Grenade", "Mine", "Missile", "Arrow", "Black hole", "Tesla coil", "Boulder", "Spike", "Engine" })
            {
                yield return Stage(High, Left); Vec2 at = thing == "Black hole" ? At(30, 20) : At(4, -3);
                Button = 1; yield return 38; Spawner.Place(thing, at); yield return 2;
                yield return WaitFor(() => Vanishing > 0, 60); var gone = Object.FindObjectsOfType<QuantumTunnel>().Where(t => !t.IsDestroyed && t.Victim != null).Select(t => t.Victim).ToArray(); Button = 0;
                string what = string.Join(", ", gone.Where(g => g.GetComponent<StickyRoundedRectangle>() == null || g.GetComponent<Boulder>() != null).Select(g => g.name.Replace("(Clone)", "")));
                yield return 100; int hidden = gone.Count(g => g != null && !g.activeSelf); yield return 260; int back = gone.Count(g => g != null && g.activeSelf);
                Say($"  {thing}: vanished [{what}], {hidden} hidden, {back} of {gone.Length} back, foe alive {Foe.IsAlive}, me {Me.IsAlive}");
                Check(Vanishing == 0 && Me.IsAlive, $"{thing}: nothing stays gone");
            }
            foreach (string foe in new[] { "Rock", "Shield", "Mjolnir", "Hulk Smash", "Hawkeye's Bow" })
            {
                yield return Stage(High, Left, foe); Button = 1; yield return 25; Dummy.UseAbility(); Dummy.Holding = foe is "Mjolnir" or "Shield" or "Hawkeye's Bow";
                yield return WaitFor(() => Vanishing > 0, 60); Button = 0; bool hit = Object.FindObjectsOfType<QuantumTunnel>().Any(t => !t.IsDestroyed && t.Victim != null && t.Victim.GetComponent<IPlayerIdHolder>() != null && t.Victim.GetComponent<IPlayerIdHolder>().GetPlayerId() == Foe.Id);
                Dummy.Holding = false; yield return 200; Check(hit && (!Foe.IsAlive || Form(Foe) != null), $"an enemy as {foe} vanishes and comes back (alive {Foe.IsAlive}, slime {IsSlime(Foe)})"); yield return 260;
            }
        }
    }
}
