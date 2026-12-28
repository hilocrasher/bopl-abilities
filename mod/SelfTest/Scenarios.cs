using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Abilities;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using UnityEngine.SceneManagement;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    internal static class Scenarios
    {
        // The long platform at the bottom of the first level is flat, with its top at -4.26.
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14);

        internal static IEnumerator All()
        {
            yield return 240;
            Watch();
            var parts = new (string name, System.Func<IEnumerator> run)[]
            {
                ("looks", Looks), ("basics", Basics), ("water", Water), ("smoke", Smoke), ("objects", Objects), ("holes", Holes), ("rock", Rock),
                ("time", TimeStop), ("sizes", Sizes), ("interrupted", Interrupted), ("everything", Everything), 
                ("shieldlooks", ShieldScenarios.Looks), ("shield", ShieldScenarios.Table),
                ("batonslooks", BatonScenarios.Looks), ("batons", BatonScenarios.Table),
                ("bowdrift", BowScenarios.Drift), ("bowlooks", BowScenarios.Looks), ("bow", BowScenarios.Table), ("bowcopied", () => BowScenarios.Copied(Tip.Fire)), ("bowcopied2", () => BowScenarios.Copied(Tip.Gravity)), ("bowcopied3", BowScenarios.CopiedBare), ("bowtable", BowScenarios.Table2),
                ("mjolnirlooks", MjolnirScenarios.Looks), ("mjolnir", MjolnirScenarios.Table), ("mjolnirtable", MjolnirScenarios.Table2),
                ("hulklooks", HulkScenarios.Looks), ("hulk", HulkScenarios.Basics), ("hulktable", HulkScenarios.Table),
                ("extralooks", ExtraScenarios.Looks), ("web", ExtraScenarios.Web), ("webfloor", ExtraScenarios.WebFloor), ("webtable", ExtraScenarios.WebTable), ("webbed1", ExtraScenarios.WebbedFirst), ("webbed2", ExtraScenarios.WebbedRest), ("stonelooks", StoneScenarios.Looks), ("stones", StoneScenarios.Finding), ("powers", StoneScenarios.Powers), ("snap", StoneScenarios.Snaps), ("ring", ExtraScenarios.Ring), ("ringtable", ExtraScenarios.RingTable),
                ("revival", LifeScenarios.Revival), ("friends", LifeScenarios.Friends), ("trail", LifeScenarios.Trail), ("platforms", LifeScenarios.Platforms), ("sudden", LifeScenarios.SuddenDeath), ("rounds", LifeScenarios.RoundEnds),
                ("clash1", () => LifeScenarios.Clash(0, 2)), ("clash2", () => LifeScenarios.Clash(2, 4)), ("clash3", () => LifeScenarios.Clash(4, 6)), ("clash4", () => LifeScenarios.Clash(6, 8)),
                ("new1looks", MoreScenarios.Looks1), ("new2looks", MoreScenarios.Looks2), ("new1", MoreScenarios.First), ("new2", MoreScenarios.Second), ("new3", MoreScenarios.Third), ("new4", MoreScenarios.Fourth), ("new5", MoreScenarios.Fifth),
                ("mess1", () => MoreScenarios.Mess(0, 3)), ("mess2", () => MoreScenarios.Mess(3, 3)), ("mess3", () => MoreScenarios.Mess(6, 3)), ("mess4", () => MoreScenarios.Mess(9, 3)), ("mess5", () => MoreScenarios.Mess(12, 1)),
                ("stark1", GearScenarios.Stark1), ("stark2", GearScenarios.Stark2), ("army1", GearScenarios.Army1), ("army2", GearScenarios.Army2), ("gearmess", GearScenarios.Mess), ("shoves", GearScenarios.Shoves),
                ("cardlooks", CardScenarios.Looks), ("card", CardScenarios.Table),
                ("online", OnlineScenarios.All), ("sync", Sync), ("end", RoundEnd), ("snapall", StoneScenarios.SnapAll), ("keys", StoneScenarios.Keys),
            };
            // An empty list means everything.
            string wanted = Wanted;
            foreach (var (name, run) in parts)
            {
                if (wanted != "" && !wanted.Split(',').Contains(name)) continue;
                if (wanted == "" && name is "snapall" or "keys") continue; // needs its own settings, or somebody typing
                Speed = name.EndsWith("looks") || name == "shoves" ? 1 : name.StartsWith("stark") || name.StartsWith("army") ? 2 : 8;
                MyAbility = Abilities.Repulsor.Name;
                TestArena.ComeBack = TestArena.NoCooldowns = true;
                float began = Time.realtimeSinceStartup;
                yield return run();
                Say($"  ({name}: {Time.realtimeSinceStartup - began:0} s)");
            }
        }

        internal static string Wanted => System.IO.File.Exists(PartsFile) ? System.IO.File.ReadAllText(PartsFile).Trim() : "";
        private static readonly string PartsFile = System.IO.Path.Combine(BepInEx.Paths.PluginPath, "SelfTest", "parts.txt");

        private static float F(Fix x) => (float)x;
        private static bool Near(Fix a, double b, double by = 0.6) => System.Math.Abs((double)(float)a - b) <= by;

        private static IEnumerator Looks()
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return Stage(Left, Away);
            yield return Photo("10-idle");
            Aim = Vec2.right; Button = 1;
            yield return 4; yield return Photo("11-raise");
            yield return 26; yield return Photo("12-aim-right");
            Button = 0;
            yield return 1; yield return Photo("13-fire-1");
            yield return 2; yield return Photo("14-fire-4");
            yield return 3; yield return Photo("15-fire-8");
            yield return 4; yield return Photo("16-fire-13");
            yield return 6; yield return Photo("17-fire-20");
            yield return Stage(Right, Away);
            Aim = Vec2.left; Button = 1; yield return 30; yield return Photo("20-aim-left");
            Aim = Vec2.NormalizedSafe(At(-1, 1)); yield return 5; yield return Photo("21-aim-up-left");
            Aim = Vec2.up; yield return 5; yield return Photo("22-aim-up");
            Aim = Vec2.NormalizedSafe(At(1, 1)); yield return 5; yield return Photo("23-aim-up-right");
            Aim = Vec2.NormalizedSafe(At(1, -0.4)); yield return 5; yield return Photo("24-aim-down-right");
            Button = 0; yield return 40;
            yield return Stage(At(33, 2), Away, pin: At(33, 2));
            Aim = Vec2.NormalizedSafe(At(0.4, -1)); Button = 1; yield return 30; yield return Photo("25-aim-air");
            Button = 0; yield return 1; yield return Photo("26-water-bounce"); yield return 3; yield return Photo("27-water-bounce-2");
            Pin = null;
            yield return Stage(At(-0.4, 14), Away + At(0, 8));
            ArenaOpen(true); yield return 3; yield return Photo("30-panel"); ArenaOpen(false);
            TestArena.NoCooldowns = false;
            yield return Stage(Left, Away); yield return 200;
            yield return Shoot(Vec2.right); yield return 60; yield return Photo("31-cooldown");
            TestArena.NoCooldowns = true;
            Time.captureDeltaTime = 0f;
        }

        private static void ArenaOpen(bool open) => HarmonyLib.AccessTools.Field(typeof(ArenaPanel), "open").SetValue(null, open);

        private static IEnumerator Basics()
        {
            Say("-- basics");
            yield return Stage(Left, Away);
            Vec2 from = Body(Me)!.position;
            Button = 1; Aim = Vec2.right; yield return 30;
            Check(Active != null && Blasts == 0, "holding the button aims without firing");
            Button = 0; yield return 3;
            Check(Blasts == 1 && Near(BlastAt.x - from.x, F(Tuning.Repulsor.Range)) && Near(BlastAt.y, F(from.y)), $"open shot ends in a blast at full range ({F(BlastAt.x - from.x):0.0})");
            yield return 40;
            Check(IsSlime(Me) && Me.IsAlive, "turns back into a slime after firing");
            Check(Body(Me)!.position.x < from.x - (Fix)0.3, $"recoil slides me back ({F(Body(Me)!.position.x - from.x):0.0})");

            yield return Stage(Left, Right);
            yield return Shoot(Vec2.right); yield return 6;
            Check(!Foe.IsAlive && Me.IsAlive, "the explosion kills an enemy and not me");
            yield return 110;
            Check(Foe.IsAlive, "arena brings the dummy back");

            yield return Stage(Left, Away);
            Button = 1; Aim = Vec2.right; yield return 1; Button = 0; yield return 3;
            Check(Blasts == 0, "a quick tap still winds up first"); yield return Charged - 10; Check(Blasts == 0, "and takes the whole charge"); yield return 10;
            Check(Blasts == 1, "a quick tap still fires");

            yield return Stage(Left, Away);
            from = Body(Me)!.position;
            yield return Shoot(At(0.1, -1)); yield return 8;
            Check(Body(Me) is { } b && b.position.y > from.y + (Fix)0.5 || !Me.IsAlive, $"firing at the floor launches me up (alive {Me.IsAlive})");

            TestArena.NoCooldowns = false;
            yield return Stage(Left, Away); yield return 200; Blasts = 0;
            yield return Shoot(Vec2.right); float shotAt = F(Updater.SimTimeSinceLevelLoaded); yield return 60;
            yield return Shoot(Vec2.right); yield return 20;
            Check(Blasts == 1, "can't fire again during the cooldown");
            float ready = -1f; for (int n = 0; n < 40 && ready < 0f; n++) { yield return Shoot(Vec2.right); yield return 2; if (Blasts > 1) ready = F(Updater.SimTimeSinceLevelLoaded); yield return 4; }
            float waited = ready - shotAt; Check(waited > F(Tuning.Repulsor.Cooldown) - 0.1f && waited < F(Tuning.Repulsor.Cooldown) + F(Tuning.Repulsor.WindUp) + 2.5f, $"can fire again after {F(Tuning.Repulsor.Cooldown):0.#} seconds (it took {waited:0.0})");
            TestArena.NoCooldowns = true;

            yield return Stage(Left, Right);
            TestArena.Do(Dummy.SwitchTeam); yield return 100;
            yield return Shoot(Vec2.right); yield return 6;
            Check(!Foe.IsAlive, "friendly fire works like a grenade (teammates die too)"); yield return 110;
            TestArena.Do(Dummy.SwitchTeam); yield return 60;
        }

        private static IEnumerator Water()
        {
            Say("-- water");
            yield return Stage(At(33, 0), Away, pin: At(33, 0));
            yield return Shoot(At(0.4, -1));
            Check(BeamPath.Count == 3 && Near(BeamPath[1].y, -11.6, 0.8) && BeamPath[2].y > BeamPath[1].y, $"bounces off water ({string.Join(" ", BeamPath)})");
            yield return 30;
            yield return Stage(At(33, -3), Away, pin: At(33, -3));
            yield return Shoot(At(0, -1)); yield return 10;
            Check(!Me.IsAlive, "a shot straight down at water comes back at me");
            Pin = null; yield return 110;
        }

        private static IEnumerator Smoke()
        {
            Say("-- smoke");
            yield return Stage(Left, Away);
            Spawner.Place("Smoke", At(-3, -2)); yield return 1;
            FlammableSmoke near = Find<FlammableSmoke>();
            Spawner.Place("Smoke", At(-24, 8)); yield return 20;
            Check(Count<FlammableSmoke>() == 2, "two smoke clouds placed");
            yield return Shoot(Vec2.right); yield return 150;
            Check(near == null || near.IsDestroyed || !near.gameObject.activeInHierarchy, "smoke in the path burns away");
            Check(Count<FlammableSmoke>() == 1, $"smoke far away stays ({Count<FlammableSmoke>()} left)");

            yield return Stage(Left, At(-3, -3));
            Spawner.Place("Smoke", At(-3, -3)); yield return 20;
            yield return Shoot(At(1, 1)); yield return 60;
            Check(Foe.IsAlive, "smoke next to the path but out of reach doesn't light");
        }

        private static IEnumerator Objects()
        {
            Say("-- objects");
            string grid = "", missed = "";
            foreach (float size in new[] { 0.3f, 0.42f, 0.6f, 1f })
                foreach (float off in new[] { 0.3f, 0.9f, 1.6f })
                {
                    yield return Stage(Left, Away); Spawner.Place("Grenade", At(0, -3)); yield return 30;
                    Grenade it = Find<Grenade>(); if (it == null) { missed += " no grenade"; continue; }
                    TestArena.Do(() => HeldExplosion.Spawn(it.GetComponent<FixTransform>().position + At(-off, 0), (Fix)size, Me.Id, "Test")); yield return 6;
                    bool went = it == null || it.IsDestroyed; grid += $" {size}@{off}:{(went ? "boom" : "kicked")}"; if (!went && off + 0.5f < 3.8f * size) missed += $" {size}@{off}";
                }
            Say($"  a blast next to a grenade:{grid}"); Check(missed == "", $"small blasts set off grenades too ({(missed == "" ? "all" : "not" + missed)})");
            foreach (string name in new[] { "Grenade", "Mine", "Missile", "Boulder" })
            {
                yield return Stage(Left, Away);
                Spawner.Place(name, At(0, name == "Missile" ? 0 : -3)); yield return name == "Mine" ? 150 : name == "Grenade" ? 30 : 8;
                FixTransform thing = name == "Grenade" ? Find<Grenade>().GetComponent<FixTransform>() : name == "Mine" ? Find<Mine>().GetComponent<FixTransform>()
                    : name == "Missile" ? Find<Missile>().GetComponent<FixTransform>() : Find<Boulder>().GetComponent<FixTransform>();
                Vec2 was = thing.position;
                string trace = ""; yield return ShootAt(thing); for (int n = 0; n < 25; n++) { yield return 1; if (name == "Grenade" && n < 8) trace += $" {(thing == null || thing.IsDestroyed ? "gone" : thing.position.ToString())}/{string.Join("+", Object.FindObjectsOfType<Explosion>().Where(e => !e.IsDestroyed).Select(e => $"{e.name} {e.transform.position.x:0.0},{e.transform.position.y:0.0} x{F(e.GetComponent<IPhysicsCollider>().Scale):0.00}"))}"; } if (trace != "") Say("  " + trace);
                bool gone = thing == null || thing.IsDestroyed || !thing.gameObject.activeInHierarchy;
                if (name == "Boulder") Check(!gone && thing!.position.x > was.x, $"boulder is shoved away ({(gone ? 0 : F(thing!.position.x - was.x)):0.0})");
                else Check(gone, $"{name} is set off (blast at {BlastAt}, it was at {was})");
            }

            yield return Stage(Left, Away);
            Button = 1; Aim = Vec2.right; yield return 12;
            Spawner.Place("Arrow", At(8, F(Body(Me)!.position.y))); yield return 2;
            Button = 0; yield return 20;
            Check(Me.IsAlive && Blasts == 1, $"an arrow flying at me is stopped by the blast (blast at {F(BlastAt.x):0.0})");

            yield return Stage(Left, Away);
            Spawner.Place("Tesla coil", At(-2, -3)); Spawner.Place("Tesla coil", At(6, -3)); yield return 30;
            int coils = Count<SimpleSparkNode>();
            yield return Shoot(At(1, 0.02)); yield return 40;
            Say($"  tesla: {coils} coils before, {Count<SimpleSparkNode>()} after, blast at {BlastAt}, me alive {Me.IsAlive}");
            Check(coils == 2, "two coils placed");

            // From the far left of the long platform, up at the small platform on the left.
            yield return Stage(At(-6, -3), Away);
            Spawner.Place("Tesla coil", At(-13.9, 6)); yield return 20;
            StickyRoundedRectangle ground = Object.FindObjectsOfType<StickyRoundedRectangle>().OrderBy(g => (float)Vec2.SqrMagnitude(g.GetComponent<FixTransform>().position - At(-13.9, 3))).First();
            Vec2 home = ground.GetComponent<FixTransform>().position;
            yield return Shoot(home - Body(Me)!.position); Fix moved = Fix.Zero;
            for (int i = 0; i < 30; i++) { yield return 1; moved = Fix.Max(moved, Vec2.Magnitude(ground.GetComponent<FixTransform>().position - home)); }
            Check(ground.gameObject.activeInHierarchy && moved > (Fix)0.3 && moved < (Fix)15L, $"the platform a coil stands on is nudged ({F(moved):0.0})");
        }

        private static IEnumerator Holes()
        {
            Say("-- holes");
            yield return Stage(Left, At(-13.9, 8));
            Spawner.Place("Black hole", At(2, 3)); yield return 2;
            BlackHole hole = Find<BlackHole>();
            Vec2 was = hole.dCircle.position; Fix mass = hole.GetMass();
            yield return ShootAt(hole.GetComponent<FixTransform>()); yield return 25;
            Check(!hole.IsDestroyed && hole.dCircle.position.x > was.x + Fix.One, $"black hole is pushed away ({F(hole.dCircle.position.x - was.x):0.0})");
            Say($"  black hole mass {mass} -> {hole.GetMass()}");

            yield return Stage(Left, Away);
            Vec2 from = Body(Me)!.position;
            Spawner.Place("White hole", At(F(from.x) + 22, F(from.y) - 3)); yield return 2;
            yield return Shoot(Vec2.right, 9);
            Say($"  white hole beam {string.Join(" ", BeamPath)}");
            Check(BeamPath.Count == 3 && BeamPath[2].y > BeamPath[1].y, "white hole pushes the end of the blast away");
        }

        private static IEnumerator Rock()
        {
            Say("-- rock");
            yield return Stage(Left, Middle);
            Dummy.Holding = true; yield return 20;
            Fix was = Form(Foe)!.position.x;
            yield return ShootAt(Form(Foe)!); yield return 15;
            FixTransform? rock = Form(Foe);
            Check(Foe.IsAlive && !IsSlime(Foe) && rock != null, "Rock survives");
            Check(rock != null && rock.position.x > was + Fix.One, $"Rock is shoved ({(rock == null ? 0 : F(rock.position.x - was)):0.0})");
            Dummy.Holding = false;
        }

        private static IEnumerator TimeStop()
        {
            Say("-- time stop");
            yield return Stage(Left, Middle);
            Button = 2; yield return WaitFor(GameTime.IsTimeStopped, 800); Button = 0;
            Check(GameTime.IsTimeStopped(), "I stopped time");
            yield return WaitFor(() => IsSlime(Me), 90); yield return 10;
            Blasts = 0;
            yield return ShootAt(Form(Foe)!); yield return 20;
            Check(GameTime.IsTimeStopped() && Blasts == 1 && Foe.IsAlive && Count<HeldExplosion>() == 1, "the explosion hangs in the air while time is stopped");
            Time.captureDeltaTime = 1f / 60f; int speed = Speed; Speed = 1; yield return 2; yield return Photo("40-held"); Speed = speed; Time.captureDeltaTime = 0f;
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 8;
            Check(!Foe.IsAlive && Count<HeldExplosion>() == 0, "it goes off when time resumes");

            yield return Stage(Left, Middle, "Time stop");
            Dummy.UseAbility(); yield return 480;
            Blasts = 0; Button = 1; Aim = Vec2.right;
            yield return WaitFor(GameTime.IsTimeStopped, 400);
            Button = 0; yield return 60;
            Check(GameTime.IsTimeStopped() && Blasts == 0 && Active != null, "I can't fire while frozen");
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 10;
            Check(Blasts == 1, "it fires once I can move again");
        }

        private static IEnumerator Sizes()
        {
            Say("-- sizes");
            foreach (string gun in new[] { "Growth ray", "Shrink ray" })
            {
                yield return Stage(Left, Middle, gun);
                Dummy.UseAbility(); yield return 90;
                Slimes.Respawn(Foe, Away); yield return 30;
                Fix scale = Body(Me)!.fixtrans.Scale;
                Vec2 from = Body(Me)!.position; Blasts = 0;
                yield return Shoot(At(1, 0.02));
                Fix length = Vec2.Magnitude(BlastAt - from);
                Check(scale != Fix.One && Near(length, F(Tuning.Repulsor.Range) * F(scale), 1) && Near(BlastSize, F(Tuning.Repulsor.ExplosionSize) * F(scale), 0.02), $"{gun}: size {F(scale):0.00}, range {F(length):0.0}, explosion {F(BlastSize):0.00}");
                yield return 30;
            }
        }

        private static IEnumerator Interrupted()
        {
            Say("-- interrupted while aiming");
            foreach (string gun in new[] { "Blink gun", "Magnet gun", "Gust", "Bow" })
            {
                yield return Stage(Left, gun == "Gust" ? At(-8, -3) : Middle, gun);
                Button = 1; Aim = At(0, 1); yield return 15;
                if (gun == "Magnet gun") Dummy.Holding = true; else Dummy.UseAbility();
                yield return 60; Dummy.Holding = false; yield return 30;
                Say($"  {gun}: alive {Me.IsAlive}, at {Body(Me)?.position}, still aiming {Active != null}");
                Button = 0;
                for (int i = 0; i < 10; i++)
                {
                    yield return 20;
                }
                yield return WaitFor(() => Me.IsAlive && IsSlime(Me), 300);
                Check(Me.IsAlive && IsSlime(Me), $"{gun}: I end up as a normal slime"); yield return 130;
                Blasts = 0; yield return Shoot(At(0, 1)); yield return 10;
                Check(Blasts == 1, $"{gun}: and can fire again");
            }

            yield return Stage(At(-0.4, 14), At(-0.4, -3), "Blink gun");
            Button = 1; Aim = At(0, 1); yield return 15;
            StickyRoundedRectangle ground = Active!.GetComponent<PlayerPhysics>().getAttachedGround();
            Dummy.UseAbility(); yield return WaitFor(() => !ground.gameObject.activeInHierarchy, 200); yield return 5;
            Say($"  platform blinked away: at {Body(Me)?.position}, aiming {Active != null}, grounded {Active?.GetComponent<PlayerPhysics>().IsGrounded()}");
            Check(Active != null && !Active.GetComponent<PlayerPhysics>().IsGrounded(), "platform vanishes: I keep aiming in the air");
            Button = 0; yield return 60;

            TestArena.ComeBack = false;
            yield return Stage(Left, Away);
            int deaths = 0; void Died(int id, CauseOfDeath cause) => deaths++;
            Me.playerDied += Died;
            Button = 3; yield return 5; Button = 0; yield return 90;
            Say($"  revival cast: slime {IsSlime(Me)}, revive {Me.ExtraLife}");
            Button = 1; yield return 15;
            Spawner.Place("Arrow", At(-6, -3)); yield return 30; Button = 0;
            Say($"  after the arrow: alive {Me.IsAlive}, body {Body(Me) != null}, revive {Me.ExtraLife}, deaths {deaths}");
            yield return 200;
            Me.playerDied -= Died;
            Check(Me.IsAlive && IsSlime(Me) && Me.ExtraLife != ReviveStatus.willReviveOnDeath, "killed while aiming, Revival brings me back as a slime");
            TestArena.ComeBack = true;
        }

        private static IEnumerator Everything()
        {
            Say("-- arena objects");
            yield return Stage(Left, Away);
            foreach (var (name, _) in Spawner.Things)
            {
                Spawner.Place(name, name.Contains("hole") ? At(name[0] == 'B' ? 30 : -30, 15) : At(4, 0)); yield return 12;
            }
            yield return 60;
            Spawner.ClearAll(); yield return 5;
            int left = Count<BlackHole>() + Count<Mine>() + Count<Grenade>() + Count<Missile>() + Count<SimpleSparkNode>() + Count<RocketEngine>();
            Check(left == 0, "clear everything removes them all");
            foreach (NamedSprite ability in SteamManager.instance.abilityIcons.sprites.Skip(2))
            {
                yield return Stage(Left, Middle, ability.name);
                Dummy.UseAbility(); Button = 1; Aim = Vec2.up; yield return 45; Button = 0; yield return 45;
            }
            Check(true, "dummy used every ability on me while I aimed");
        }

        private static IEnumerator Sync()
        {
            Say("-- sync");
            var runs = new List<ulong>[2];
            var states = new List<string>[2];
            for (int run = 0; run < 2; run++)
            {
                Speed = 1; yield return 2;
                PlayerHandler.Get().PlayerList().ForEach(p => p.Scale = Fix.One);
                // Local matches catch up after a slow picture. Ticks left over from that would count for the next level before it's there.
                foreach (Updater clock in UnityEngine.Object.FindObjectsOfType<Updater>()) HarmonyLib.Traverse.Create(clock).Field("autoUpdateAccum").SetValue(0f);
                Updater.HitStop(0); // and the short pause after somebody dies would go on there
                Scenes.LoadLevel(99);
                yield return 1;
                for (int i = 0; i < 600 && Updater.SimTimeSinceLevelLoaded > (Fix)3L; i++) yield return 1; // still the level before
                for (int i = 0; i < 600 && Updater.SimTimeSinceLevelLoaded < (Fix)4L; i++) yield return 1;
                Say($"  run {run + 1} starts {Updater.SimTimeSinceLevelLoaded} s after the level, tick {Updater.SimulationTicks}, pickup timer {PickupTimer()}");
                Speed = run == 0 ? 5 : 11; // different frame rates must not matter
                Updater.InitSeed(1234);
                var sums = runs[run] = new List<ulong>(); var text = states[run] = new List<string>();
                IEnumerator play = SyncPlay();
                int pause = 0;
                while (true)
                {
                    if (pause-- <= 0) { if (!play.MoveNext()) break; pause = (int)play.Current - 1; }
                    yield return 1;
                    sums.Add(Updater.ComputeChecksum());
                    if (sums.Count % 60 == 0) text.Add(Updater.SerializeState());
                }
                Say($"  run {run + 1}: {sums.Count} ticks, {Blasts} blasts");
            }
            int same = runs[0].Zip(runs[1], (a, b) => a == b).TakeWhile(x => x).Count();
            Check(runs[0].Count == runs[1].Count && same == runs[0].Count, $"two runs with the same inputs match on every tick ({same} of {runs[0].Count})");
            Check(runs[0].Distinct().Count() > runs[0].Count / 2, "the match state really changes during the sync test");
            if (same < runs[0].Count)
                for (int r = 0; r < 2; r++) System.IO.File.WriteAllText(System.IO.Path.Combine(Folder, $"sync{r}.txt"), states[r][System.Math.Min(states[r].Count - 1, same / 60)]);
        }

        /// <summary>The game drops an ability 40 seconds after a level starts, so both runs have to begin at the same moment.</summary>
        private static string PickupTimer() => string.Join(",", UnityEngine.Object.FindObjectsOfType<AbilitySpawner>().Select(a => HarmonyLib.Traverse.Create(a).Field("time").GetValue()));

        private static IEnumerator SyncPlay()
        {
            Blasts = 0; Pin = null; Stones.StoneRound.Quiet = false; Stones.StoneRound.Current!.Clear();
            foreach (string mine in SteamManager.instance.abilityIcons.sprites.Skip(31).Select(a => a.name).ToArray())
            foreach (string foe in new[] { "Grenade", "Rock", "Smoke", "Growth ray" })
            {
                NamedSprite ability = GameAssets.Ability(foe);
                TestArena.Do(() => { Take(mine); Dummy.ChangeAbility(ability); Slimes.Respawn(Me, Left); }); yield return 90;
                TestArena.Do(() => Spawner.Place("Grenade", At(0, 0))); TestArena.Do(() => Spawner.Place("Smoke", At(3, -2)));
                Dummy.UseAbility(); yield return 15;
                for (int i = 0; i < 4; i++)
                {
                    Aim = new Vec2(Updater.RandomFix(Fix.Zero, Fix.Pi)); Button = 1; yield return mine == Abilities.Mjolnir.Name || mine == Abilities.More.ChargedCard.Name ? 50 : 12; Button = 0; yield return 30;
                }
                TestArena.Do(() => { Stones.StoneRound.Current?.GiveAll(Me); Spawner.Place("White hole", At(10, 5)); }); Select = true; yield return 60; Select = false;
                Aim = Vec2.right; Button = 1; yield return 12; Button = 0; yield return 60;
            }
        }

        private static IEnumerator RoundEnd()
        {
            Say("-- round end");
            Speed = 1; TestArena.ComeBack = false;
            yield return Stage(Left, Right);
            int scene = SceneManager.GetActiveScene().buildIndex;
            Button = 1; Aim = Vec2.up; yield return 20;
            Slime(Foe)!.GetComponent<PlayerCollision>().killPlayer(Me.Id, spawnEffect: true, ignoreInvulnerability: true, CauseOfDeath.Other); yield return 40;
            Check(!Foe.IsAlive && Active != null, "still aiming as the round ends");
            yield return Photo("50-round-end");
            yield return 240;
            Button = 0;
            Say($"  scene {scene} -> {SceneManager.GetActiveScene().buildIndex} {SceneManager.GetActiveScene().name}, my wins {Me.GamesWon}");
            yield return Photo("51-after-round");
            Check(Me.GamesWon == 1, "the round is won normally");
            TestArena.ComeBack = true;
        }
    }
}
