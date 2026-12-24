using System.Collections;
using System.Linq;
using BoplAbilities.Abilities.Extras;
using BoplAbilities.Arena;
using BoplAbilities.Stones;
using BoplFixedMath;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The extra abilities: Web Shot and Sling Ring.</summary>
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
            Aim = Vec2.NormalizedSafe(At(1, 0.12)); Button = 1; yield return 10; yield return Photo("e10-web-aim"); Button = 0;
            yield return 5; yield return Photo("e11-web-out"); yield return 4; yield return Photo("e12-web-fly"); yield return WaitFor(() => Count<Wrapped>() > 0, 60); yield return 1; yield return Photo("e13-web-hit"); yield return 25; yield return Photo("e14-wrapped"); yield return 100;
            yield return Stage(Left, Right); yield return Press(At(1, -0.12)); yield return 13; yield return Photo("e15-web-floor"); yield return 40; yield return Photo("e16-web-lies");
            yield return Stage(High, Right); yield return Press(At(-0.5, -1)); yield return 40; yield return Photo("e17-web-round"); yield return Press(At(1, 0.9)); yield return 12; yield return Photo("e18-web-sky"); yield return 60;

            MyAbility = SlingRing.Name;
            yield return Stage(Left, Away);
            Aim = Vec2.NormalizedSafe(At(1, 0.02)); Button = 1; yield return 12; yield return Photo("e30-ring-aim"); Button = 0; yield return 8; yield return Photo("e31-opening"); yield return 14; yield return Photo("e32-open");
            Walk = 1; yield return 14; yield return Photo("e33-in"); yield return 6; yield return Photo("e34-out"); Walk = 0; yield return 100;
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Web()
        {
            MyAbility = WebShot.Name; Say("-- web shot");
            yield return Stage(Middle, Right); Vec2 me = Place, foe = FoeAt;
            yield return Press(At(1, 0.05)); yield return WaitFor(() => Count<Wrapped>() > 0, 60); int stuck = 0; while (Count<Wrapped>() > 0 && stuck < 300) { stuck++; yield return 1; }
            Check(stuck is > 85 and < 105 && Me.IsAlive && Foe.IsAlive, $"an enemy is wrapped up for {stuck} ticks, nobody dies");
            Check(Vec2.Distance(Place, me) < (Fix)1L && Vec2.Distance(FoeAt, foe) < (Fix)3L, $"it doesn't pull anybody ({F(Vec2.Distance(Place, me)):0.0}, {F(Vec2.Distance(FoeAt, foe)):0.0})");
            foreach (double lift in new[] { 0.0, 0.09 })
                foreach (double far in new[] { 3.5, 6.0, 9.0, 12.0, 16.0, 20.0 })
                {
                    yield return Stage(Left, At(-12 + far, -3)); yield return Press(At(1, lift)); Vec2 end = Place;
                    for (int i = 0; i < 90 && Count<Wrapped>() == 0 && Count<WebPatch>() == 0; i++) { if (Object.FindObjectsOfType<WebBall>().FirstOrDefault(b => !b.IsDestroyed) is { } ball) end = ball.GetComponent<FixTransform>().position; yield return 1; }
                    bool hit = Count<Wrapped>() > 0; string what = $"{(lift == 0.0 ? "level" : "a bit up")} from {far:0}: {(hit ? "wrapped" : "a web on the floor")}, last seen {F(end.x) + 12f:0.0} away";
                    if (lift == 0.0 && far < 13.0) Check(hit, what); else Say("  " + what);
                }
            for (int fight = 0; fight < 2; fight++)
            {
                yield return Stage(Left, Right, WebShot.Name); TestArena.Do(() => Wrapped.Up(Form(Me)!, Fix.One)); yield return 2; Vec2 at = Place; Walk = 1; int left = 0;
                while (Count<Wrapped>() > 0 && left < 300) { if (fight == 1) Jump = left % 8 < 4; if (Vec2.Distance(Place, at) > (Fix)0.3) break; left++; yield return 1; }
                Jump = false; Check(fight == 0 ? left > 90 : left is > 30 and < 75, $"wrapped up I can't move for {left} ticks{(fight == 0 ? "" : " when I struggle")}"); Vec2 freed = Place; yield return 25; Check(Place.x - freed.x > (Fix)2L, "and then I walk again"); Walk = 0;
            }
            yield return Stage(Left, Right); TestArena.Do(() => { Wrapped.Up(Form(Me)!, Fix.One); StoneRound.Current?.GiveAll(Me); }); Button = 1; Select = true; yield return 60; Check(IsSlime(Me) && (StoneRound.Current == null || StoneRound.Current.HandOf(Me.Id)!.Charge == 0L), "no abilities and no snap while wrapped"); Button = 0; Select = false; yield return 90;
            yield return Stage(Left, Right, Abilities.Hulk.Name); Dummy.UseAbility(); yield return 45; bool huge = !IsSlime(Foe); yield return Press(At(1, 0.12)); yield return WaitFor(() => Count<WebBall>() > 0, 30); yield return WaitFor(() => Count<WebBall>() == 0, 90); yield return 3;
            Check(huge && !IsSlime(Foe) && Foe.IsAlive && Count<Wrapped>() == 0 && Count<WebPatch>() == 0, "the Hulk tears it and stays the Hulk"); yield return 330;
        }

        internal static IEnumerator WebFloor()
        {
            MyAbility = WebShot.Name; Say("-- the web on a platform");
            var run = new Fix[3]; var jump = new Fix[3];
            for (int i = 0; i < 3; i++) // none, theirs, mine
            {
                yield return Stage(Left, Away); int owner = i == 2 ? Me.Id : Foe.Id; if (i > 0) TestArena.Do(() => WebPatch.Stick(At(-11, -4.26), Ground, Fix.One, owner)); yield return 2;
                Fix x = Place.x; Walk = 1; yield return 25; run[i] = Place.x - x; Walk = 0;
                yield return Stage(Left, Away); if (i > 0) TestArena.Do(() => WebPatch.Stick(At(-12, -4.26), Ground, Fix.One, owner)); yield return 2; Fix y = Place.y, top = y; Jump = true; for (int k = 0; k < 50; k++) { yield return 1; top = Fix.Max(top, Place.y); } Jump = false; jump[i] = top - y;
            }
            Check(run[1] < run[0] * (Fix)0.5 && run[2] > run[0] * (Fix)0.9, $"running: {F(run[0]):0.0} without, {F(run[1]):0.0} in theirs, {F(run[2]):0.0} in mine");
            Check(jump[1] < jump[0] * (Fix)0.6 && jump[2] > jump[0] * (Fix)0.9, $"jumping: {F(jump[0]):0.0} without, {F(jump[1]):0.0} in theirs, {F(jump[2]):0.0} in mine");
            yield return Stage(Left, Right); yield return Press(At(1, -0.15)); yield return WaitFor(() => Count<WebPatch>() > 0, 60); Check(Count<WebPatch>() == 1 && Count<WebBall>() == 0, "a ball on the floor leaves a web");
            WebPatch web = Find<WebPatch>(); FixTransform spot = web.GetComponent<FixTransform>(); var platform = Ground.GetComponent<BoplBody>(); Vec2 apart = spot.position - platform.position;
            TestArena.Do(() => platform.velocity = At(12, 4)); yield return 15; Check(Vec2.Distance(spot.position - platform.position, apart) < (Fix)0.8, "it moves along with the platform"); yield return 360; Check(web.IsDestroyed, "it's gone after 6 seconds"); yield return Fresh();
            yield return Stage(High, Left); TestArena.Do(() => WebPatch.Stick(At(2, -4.26), Ground, Fix.One, Me.Id)); yield return 5; web = Find<WebPatch>(); Spawner.Place("Grenade", At(2, -2)); yield return 5; Check(!web.IsDestroyed, "a grenade in it does nothing yet"); Vec2 webAt = spot.position; webAt = web.GetComponent<FixTransform>().position; Vec2 lay = Find<GrenadeExplode>().GetComponent<FixTransform>().position; string blast = "none";
            for (int i = 0; i < 300 && !web.IsDestroyed; i++) { if (Object.FindObjectsOfType<GrenadeExplode>().FirstOrDefault(g => !g.IsDestroyed) is { } g) lay = g.GetComponent<FixTransform>().position; if (blast == "none" && Object.FindObjectsOfType<Explosion>().FirstOrDefault(x => !x.IsDestroyed) is { } x) { var c = x.GetComponent<IPhysicsCollider>(); blast = $"tick {i} at {x.GetComponent<FixTransform>().position}, layer {LayerMask.LayerToName(x.gameObject.layer)}, {c.GetType().Name}, on {c.enabled}, scale {c.Scale}"; } yield return 1; }
            Check(web.IsDestroyed && web.Left > Fix.One, $"but its explosion burns the web (grenade at {lay}, web at {webAt}, explosion {blast}, {F(web.Left):0.0} s left)");
            yield return Stage(High, Left); TestArena.Do(() => WebPatch.Stick(At(2, -4.26), Ground, Fix.One, Me.Id)); yield return 3; web = Find<WebPatch>(); TestArena.Do(() => Updater.DestroyFix(Ground.gameObject)); yield return 5; Check(web.IsDestroyed, "without its platform it's gone too"); yield return Fresh();
            yield return Stage(High, Away); yield return Press(At(0.4, 1)); yield return 400; Check(Count<WebBall>() == 0, "a ball into the sky doesn't stay around"); yield return Stage(OverWater, Away, pin: OverWater); yield return Press(Vec2.down); yield return 90; Pin = null; Check(Count<WebBall>() == 0 && Count<WebPatch>() == 0 && Me.IsAlive, "one into the water is lost"); yield return 60;
            yield return Stage(Middle, Away); yield return Press(Vec2.down); yield return 20; Check(Count<WebPatch>() == 1 && Me.IsAlive, "straight down it sticks under me"); yield return 60;
        }

        private static PhysicsParent Pp(GameObject thing) { var c = DetPhysics.Get().circles; for (int i = 0; i < c.Length; i++) if (c.physicsParents[i].instanceId == thing.GetInstanceID()) return c.physicsParents[i]; var b = DetPhysics.Get().boxes; for (int i = 0; i < b.Length; i++) if (b.physicsParents[i].instanceId == thing.GetInstanceID()) return b.physicsParents[i]; throw new System.Exception("not found"); }

        private static FixTransform Ground => Object.FindObjectsOfType<StickyRoundedRectangle>().OrderBy(g => F(Vec2.Distance(g.GetClosestPoint(At(-1, -4.26)), At(-1, -4.26)))).First().GetComponent<FixTransform>();

        /// <summary>The ball against the game's own things.</summary>
        internal static IEnumerator WebTable()
        {
            MyAbility = WebShot.Name; Say("-- web shot table");
            foreach (string thing in new[] { "Grenade", "Mine", "Missile", "Arrow", "Boulder", "Tesla coil", "Smoke", "Spike", "Engine", "Black hole", "White hole" })
            {
                yield return Stage(Left, Away); var before = Object.FindObjectsOfType<FixTransform>().ToList(); Vec2 at = thing is "Black hole" or "White hole" ? At(4, 3) : At(0, -2.2);
                Spawner.Place(thing, at); yield return 2; FixTransform? it = Newest(before, at); BoplBody? body = it == null ? null : it.GetComponent<BoplBody>();
                yield return Press((it == null ? at : it.position) - Place + At(0, 0.6), 4); yield return 1; float fastest = 0f, slowest = 999f; int flew = 0; Vec2 last = Place;
                for (int i = 0; i < 40; i++) { yield return 1; if (body != null && !body.IsDestroyed) { float v = F(Vec2.Magnitude(body.velocity)); fastest = Mathf.Max(fastest, v); slowest = Mathf.Min(slowest, v); } var ball = Object.FindObjectsOfType<WebBall>().FirstOrDefault(b => !b.IsDestroyed); if (ball != null) { flew++; last = ball.GetComponent<FixTransform>().position; } }
                Say($"  {thing}: ball flew {flew} ticks to {last}, its speed {fastest:0}..{slowest:0}, webs {Count<WebPatch>()}, it is {(it == null || it.IsDestroyed ? "gone" : "there")}, me alive {Me.IsAlive}"); yield return 60;
            }
            Check(true, "web shot against every object, no errors");
            foreach (string foe in new[] { "Gust", "Duplicator", "Growth ray", "Shrink ray", "Blink gun", "Magnet gun", "Time stop" })
            {
                if (SteamManager.instance.abilityIcons.sprites.All(s => s.name != foe)) { Say($"  no ability called {foe}: {string.Join(", ", SteamManager.instance.abilityIcons.sprites.Select(s => s.name))}"); continue; }
                yield return Stage(Left, Right, foe); int most = 0; Fix size = Fix.One, slow = (Fix)99L, fast = Fix.Zero; Dummy.UseAbility(); yield return foe == "Time stop" ? 200 : foe == "Magnet gun" ? 10 : 22;
                for (int i = 0; i < 6; i++) { yield return Press(At(1, 0.12), 6); for (int k = 0; k < 14; k++) { yield return 1; foreach (var b in Object.FindObjectsOfType<WebBall>().Where(b => !b.IsDestroyed && b.GetComponent<BoplBody>().HasBeenInitialized)) { size = Fix.Abs(b.GetComponent<BoplBody>().Scale - Fix.One) > Fix.Abs(size - Fix.One) ? b.GetComponent<BoplBody>().Scale : size; Fix v = Vec2.Magnitude(b.GetComponent<BoplBody>().velocity); slow = Fix.Min(slow, v); fast = Fix.Max(fast, v); } most = Mathf.Max(most, Count<WebBall>()); } }
                Say($"  {foe}: most balls at once {most}, size {F(size):0.00}, speed {F(slow):0}..{F(fast):0}, wrapped {Count<Wrapped>()}, stopped {GameTime.IsTimeStopped()}"); yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 120;
                Check((!Foe.IsAlive || Form(Foe) != null) && (!Me.IsAlive || Form(Me) != null), $"{foe} and web balls: everybody is fine afterwards");
            }
        }

        /// <summary>Wraps up somebody who is in the middle of every ability in the game.</summary>
        internal static IEnumerator WebbedFirst() => Webbed(0, 20);
        internal static IEnumerator WebbedRest() => Webbed(20, 99);

        private static IEnumerator Webbed(int from, int count)
        {
            MyAbility = WebShot.Name; Say("-- wrapped up during every ability"); int bad = 0, wrapped = 0; var through = new System.Collections.Generic.List<string>();
            foreach (NamedSprite other in SteamManager.instance.abilityIcons.sprites.Skip(2).Skip(from).Take(count).ToArray())
            {
                yield return Stage(High, At(6, -3), other.name); Dummy.UseAbility(); yield return 14;
                bool form = !IsSlime(Foe), tried = Foe.IsAlive && Form(Foe) != null; if (tried) TestArena.Do(() => { HarmonyLib.AccessTools.Field(typeof(Dummy), "pressTicks").SetValue(null, 0); Wrapped.Up(Form(Foe)!, Fix.One); }); yield return 2;
                bool held = Count<Wrapped>() > 0; if (held) wrapped++; else if (tried) through.Add(other.name); yield return 150; yield return WaitFor(() => IsSlime(Foe) && Slime(Foe)!.HasSpawned, 700);
                SlimeController? s = Slime(Foe); bool fine = !Foe.IsAlive || s != null && s.gameObject.activeInHierarchy && !s.suppressInput && Fix.Abs(s.GetComponent<PlayerPhysics>().radius - (Fix)0.76 * s.GetComponent<FixTransform>().Scale) < (Fix)0.03 && Count<Wrapped>() == 0;
                if (!fine) { bad++; Say($"  {other.name}: form {form}, wrapped {held}, afterwards slime {IsSlime(Foe)}, stuck {s?.suppressInput}, webs {Count<Wrapped>()}"); }
            }
            Check(bad == 0, $"wrapped {wrapped} of them, all normal again (not wrapped: {string.Join(", ", through)})");
            if (from == 0) yield break;
            Say("-- wrapped up and then"); TestArena.ComeBack = false;
            yield return Stage(High, Left); Button = 3; yield return 5; Button = 0; yield return 90; TestArena.Do(() => Wrapped.Up(Form(Me)!, Fix.One)); yield return 10; TestArena.Do(() => Slime(Me)!.GetComponent<PlayerCollision>().killPlayer(Foe.Id, true, true)); yield return 220;
            Check(Me.IsAlive && IsSlime(Me) && !Slime(Me)!.suppressInput && Count<Wrapped>() == 0, "killed: Revival brings me back free"); TestArena.ComeBack = true; yield return 60;
            yield return Stage(High, Left); TestArena.Do(() => { Wrapped.Up(Form(Me)!, Fix.One); Core.Blinks.Vanish(Pp(Slime(Me)!.gameObject), Foe.Id); }); yield return 20; bool away = !IsSlime(Me); yield return 260;
            Check(away && Me.IsAlive && IsSlime(Me) && !Slime(Me)!.suppressInput, "blinked away: I come back free");
            TestArena.ComeBack = false; yield return Stage(High, Left); TestArena.Do(() => { Wrapped.Up(Form(Me)!, Fix.One); Slime(Foe)!.GetComponent<PlayerCollision>().killPlayer(Me.Id, true, true); }); yield return 200; TestArena.ComeBack = true; yield return Fresh(); yield return WaitFor(() => Slime(Me)!.HasSpawned, 240); yield return 5;
            Check(Me.IsAlive && IsSlime(Me) && !Slime(Me)!.suppressInput && Count<Wrapped>() == 0, $"the round ends: the next one starts normally (alive {Me.IsAlive}, form {Form(Me)?.name}, spawned {Slime(Me)?.HasSpawned}, stuck {Slime(Me)?.suppressInput}, wrapped {Count<Wrapped>()}, {F(Updater.SimTimeSinceLevelLoaded):0.0} s in)");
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
    }
}
