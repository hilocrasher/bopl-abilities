using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Abilities;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplAbilities.Stones;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The six stones, what they give you, and the Snap.</summary>
    internal static class StoneScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), High = At(-4, 14);
        private static float F(Fix x) => (float)x;
        private static Vec2 Place => Form(Me)!.position;
        private static StoneRound Round => StoneRound.Current!;
        private static StoneRound.Hand Mine => Round.HandOf(Me.Id)!;
        private static StoneRound.Hand Theirs => Round.HandOf(Foe.Id)!;
        private static int Vanishing => Object.FindObjectsOfType<QuantumTunnel>().Count(t => !t.IsDestroyed && t.Victim != null);

        private static void Put(Stone kind, Vec2 at) => TestArena.Do(() => Round.Put(kind, at));
        private static void Hold(params Stone[] stones) => TestArena.Do(() => { Mine.Stones = 0; foreach (Stone s in stones) Mine.Stones |= s.Bit(); });
        private static void Kill(Player p) => TestArena.Do(() => Slime(p)!.GetComponent<PlayerCollision>().killPlayer(p == Me ? Foe.Id : Me.Id, true, true));

        internal static IEnumerator Looks()
        {
            Time.captureDeltaTime = 1f / 60f;
            MyAbility = Repulsor.Name;
            yield return Stage(Left, Right);
            for (int i = 0; i < 6; i++) Put((Stone)i, At(-8 + i * 3.0, -1.9));
            yield return 6; yield return Photo("s01-appearing"); yield return 40; yield return Photo("s02-six");
            Walk = 1; yield return 26; yield return Photo("s03-taking"); yield return 12; yield return Photo("s04-took"); yield return 40; Walk = 0; yield return Photo("s05-some");
            TestArena.Do(() => { Round.GiveAll(Me); Theirs.Stones = 0b010110; }); yield return 20; yield return Photo("s06-full");
            Select = true; yield return 12; yield return Photo("s07-raise"); yield return 24; yield return Photo("s08-nearly"); yield return 11; yield return Photo("s09-almost");
            yield return 3; yield return Photo("s10-snap"); yield return 5; yield return Photo("s11-dust"); yield return 14; yield return Photo("s12-after"); Select = false; yield return 40; yield return Photo("s13-gone"); yield return 260;

            yield return Stage(High, Right); Hold(Stone.Mind, Stone.Space, Stone.Soul);
            StoneRound.Quiet = false; yield return WaitFor(() => Round.Next != null, 600); yield return 20; yield return Photo("s20-next"); StoneRound.Quiet = true;
            yield return Stage(Left, Right); TestArena.Do(() => Round.GiveAll(Me)); yield return 10; Kill(Me); yield return 12; yield return Photo("s21-spill"); yield return 40; yield return Photo("s22-spilled"); yield return 60;

            // Four players at once, borrowing the two there are.
            yield return Stage(Left, Right);
            var hands = (List<StoneRound.Hand>)AccessTools.Field(typeof(StoneRound), "hands").GetValue(Round);
            TestArena.Do(() => { hands.Add(new StoneRound.Hand(Foe, new Color(0.5f, 0.8f, 0.3f)) { Stones = 0b000101 }); hands.Add(new StoneRound.Hand(Foe, new Color(0.6f, 0.4f, 0.9f)) { Stones = Six.All }); Mine.Stones = 0b110011; });
            yield return 5; yield return Photo("s30-four"); TestArena.Do(() => hands.RemoveRange(2, 2)); yield return 5;
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Finding()
        {
            MyAbility = Repulsor.Name; Say("-- stones appear");
            yield return Fresh(); yield return Stage(High, Right);
            StoneRound.Quiet = false; TestArena.Do(() => Round.Clear());
            var kinds = new HashSet<Stone>(); var spots = new List<Vec2>(); int most = 0, blocked = 0, ticks = 0; var seen = new HashSet<LooseStone>();
            while (seen.Count < 14 && ticks++ < 5400)
            {
                yield return 1;
                most = Mathf.Max(most, Round.Loose.Count);
                foreach (LooseStone s in Round.Loose) if (seen.Add(s)) { kinds.Add(s.Kind); spots.Add(s.Place); if (Landing.InTheWay(s.Place, Fix.One, null) != null || !SceneBounds.IsInSceneBounds(s.Place) || s.Place.y < SceneBounds.WaterHeight) blocked++; }
                if (!Me.IsAlive || Updater.SimTimeSinceLevelLoaded > (Fix)80L) break;
            }
            Check(seen.Count >= 10 && kinds.Count == 6 && most <= 3 && blocked == 0, $"{seen.Count} stones in {ticks / 60} s, all six kinds {kinds.Count == 6}, at most {most} at once, {blocked} in a wall or outside");
            Say("    " + string.Join(" ", spots.Select(p => $"({F(p.x):0},{F(p.y):0})")));

            yield return Fresh(); yield return Stage(High, Right); StoneRound.Quiet = false; TestArena.Do(() => Round.Clear()); ticks = 0;
            while (!Mine.Full && ticks++ < 5400 && Me.IsAlive)
            {
                yield return 1;
                LooseStone? want = Round.Loose.FirstOrDefault(s => !Mine.Has(s.Kind));
                if (want != null && IsSlime(Me)) TestArena.Do(() => { Slime(Me)!.GetComponent<PlayerPhysics>().UnGround(); Body(Me)!.position = want.Place; Body(Me)!.selfImposedVelocity = Vec2.zero; });
            }
            Check(Mine.Full, $"somebody quick has all six after {ticks / 60} s"); StoneRound.Quiet = true;

            Say("-- picking up");
            yield return Stage(Left, Right); Put(Stone.Power, At(-9, -2.8)); yield return 20; Check(!Mine.Has(Stone.Power) && Round.Loose.Count == 1, "too far away: nothing");
            Walk = 1; yield return WaitFor(() => Mine.Has(Stone.Power), 60); Walk = 0; Check(Mine.Has(Stone.Power) && Round.Loose.Count == 0 && Mine.Stones == Stone.Power.Bit(), "walking into a stone takes it");
            Put(Stone.Power, Place); yield return 10; Check(Round.Loose.Count == 1, "one I already have stays for others");
            TestArena.Do(() => { Slime(Foe)!.GetComponent<PlayerPhysics>().UnGround(); Form(Foe)!.position = Place + At(1, 1); }); yield return 5; Check(Theirs.Has(Stone.Power) && Round.Loose.Count == 0, "and they can take it, everybody has their own set");
            yield return Stage(Left, Right); Put(Stone.Time, At(-0.4, -1)); yield return 690; bool there = Round.Loose.Count == 1; yield return 60; Check(there && Round.Loose.Count == 0, "a stone nobody takes is gone after 12 seconds");
            foreach (string form in new[] { "Rock", Shield.Name, Mjolnir.Name, Hulk.Name })
            {
                MyAbility = form; yield return Stage(High, Right); Aim = Vec2.up; Button = 1; yield return 14; if (form != Mjolnir.Name && form != Shield.Name) Button = 0; yield return 12;
                bool turned = !IsSlime(Me); TestArena.Do(() => Round.Put(Stone.Soul, Place)); yield return 3; Check(turned && Mine.Has(Stone.Soul), $"I can take one as {form}"); Button = 0; yield return 60;
            }
            MyAbility = Repulsor.Name;

            Say("-- losing them");
            yield return Stage(High, Right); TestArena.Do(() => Round.GiveAll(Me)); yield return 5; Kill(Me); yield return 3;
            Check(Mine.Stones == 0 && Round.Loose.Count == 6 && Round.Loose.All(s => !s.Ready), $"dying drops all six ({Round.Loose.Count})"); yield return 50;
            Check(Round.Loose.Count > 0 && Round.Loose.All(s => s.Ready && Landing.InTheWay(s.Place, Fix.One, null) == null), "they land in the open, near where I was"); yield return 60;
            TestArena.ComeBack = false; MyAbility = Repulsor.Name;
            yield return Stage(High, Right); Button = 3; yield return 5; Button = 0; yield return 90; TestArena.Do(() => Round.GiveAll(Me)); yield return 3; Kill(Me); yield return 200;
            Check(Me.IsAlive && !Mine.Full, $"Revival brings me back without them ({Mine.Stones})"); TestArena.ComeBack = true; yield return 60;
            yield return Fresh(); StoneRound.Quiet = true; Check(Mine.Stones == 0 && Theirs.Stones == 0 && Round.Loose.Count == 0, "a new round starts empty");
            yield return Stage(Left, Right); StickyRoundedRectangle ground = Slime(Me)!.GetComponent<PlayerPhysics>().getAttachedGround(); var platform = ground.GetComponent<BoplBody>();
            Put(Stone.Mind, At(-5, -1.5)); yield return 5; LooseStone rider = Round.Loose[0]; Vec2 apart = rider.Place - platform.position;
            TestArena.Do(() => platform.velocity = At(10, 6)); yield return 15; Fix off = Vec2.Distance(rider.Place - platform.position, apart); Check(off < (Fix)0.8, $"a stone rides along with its platform ({F(off):0.00} off)");
            TestArena.Do(() => Updater.DestroyFix(ground.gameObject)); yield return 30; Check(Round.Loose.Count == 1, "and stays in the air when the platform is destroyed"); yield return Fresh();
        }

        internal static IEnumerator Powers()
        {
            MyAbility = Repulsor.Name; Say("-- what the stones do");
            var run = new Fix[2]; var jump = new Fix[2]; var fall = new int[2]; var cool = new int[2]; var reach = new bool[2];
            for (int with = 0; with < 2; with++)
            {
                void Only(Stone s) { if (with == 1) Hold(s); else Hold(); }
                yield return Stage(Left, Away); Only(Stone.Space); yield return 2; Fix x = Place.x; Walk = 1; yield return 40; run[with] = Place.x - x; Walk = 0;
                yield return Stage(High, Left); Only(Stone.Power); yield return 2; Fix y = Place.y, top = y; Jump = true; for (int i = 0; i < 60; i++) { yield return 1; top = Fix.Max(top, Place.y); } Jump = false; jump[with] = top - y;
                yield return Stage(Left, Away); Only(Stone.Reality); yield return 2; TestArena.Do(() => { Slime(Me)!.GetComponent<PlayerPhysics>().UnGround(); Body(Me)!.position = At(-12, 8); Body(Me)!.selfImposedVelocity = Vec2.zero; });
                yield return 1; while (fall[with] < 300 && !Slime(Me)!.GetComponent<PlayerPhysics>().IsGrounded()) { fall[with]++; yield return 1; }
                yield return Stage(Left, Away); Only(Stone.Soul); Put(Stone.Mind, At(-12 + 3.6, -2.8)); yield return 5; reach[with] = Mine.Has(Stone.Mind);
                TestArena.NoCooldowns = false;
                yield return Stage(High, Right); yield return 60; yield return Shoot(Vec2.up); yield return WaitFor(() => IsSlime(Me), 60); Only(Stone.Time);
                var timers = (Fix[])AccessTools.Field(typeof(SlimeController), "abilityCooldownTimers").GetValue(Slime(Me)); Fix need = Slime(Me)!.abilities[0].GetCooldown();
                while (cool[with] < 600 && timers[0] < need) { cool[with]++; yield return 1; }
                TestArena.NoCooldowns = true;
            }
            Check(F(run[1] / run[0]) is > 1.12f and < 1.28f, $"Space: {F(run[0]):0.0} becomes {F(run[1]):0.0} far");
            Check(F(jump[1] / jump[0]) is > 1.15f and < 1.7f, $"Power: {F(jump[0]):0.0} becomes {F(jump[1]):0.0} high");
            Check(fall[1] > fall[0] * 1.08f, $"Reality: falling takes {fall[0]}, then {fall[1]} ticks");
            Check(!reach[0] && reach[1], "Soul: I reach further");
            Check(cool[1] < cool[0] * 0.85f && cool[1] > cool[0] * 0.65f, $"Time: a cooldown of {cool[0]} ticks takes {cool[1]}");
            yield return Stage(High, Right); StoneRound.Quiet = false; TestArena.Do(() => Round.Clear()); bool known = false; Vec2 said = Vec2.zero; Stone what = default;
            for (int i = 0; i < 400 && Round.Loose.Count == 0; i++) { if (Round.Next is { } next) { known = true; said = next.at; what = next.kind; } yield return 1; }
            Check(known && Round.Loose.Count == 1 && Round.Loose[0].Kind == what && Vec2.Distance(said, Round.Loose[0].Place) < (Fix)0.3, "Mind: the place is known before the stone is there"); StoneRound.Quiet = true;
        }

        internal static IEnumerator Snaps()
        {
            MyAbility = Repulsor.Name; Say("-- the snap");
            yield return Stage(High, Left); Hold(Stone.Space, Stone.Mind, Stone.Reality, Stone.Power, Stone.Time);
            Select = true; yield return 90; Check(Vanishing == 0 && Mine.Snaps == 0 && Mine.Charge == 0L, "five stones aren't enough");
            TestArena.Do(() => Round.GiveAll(Me)); yield return 90; Check(Mine.Snaps == 1 && Vanishing > 0 && Mine.Stones == 0, $"the sixth stone while already holding the button works ({Mine.Snaps})"); Select = false; yield return 300;
            yield return Stage(High, Left); int before = Mine.Snaps; TestArena.Do(() => Round.GiveAll(Me)); yield return 3;
            Select = true; yield return 30; Select = false; yield return 30; Check(Vanishing == 0 && Mine.Full && Mine.Snaps == before && Mine.Charge == 0L, "letting go early cancels it and I keep the stones");
            Select = true; yield return 25; Button = 1; yield return 40; Check(Mine.Snaps == before && !IsSlime(Me) && Mine.Charge == 0L, "going into an ability cancels it"); Button = 0; Select = false; yield return 60;
            Select = true; Walk = 1; yield return 45; Fix moved = Place.x - High.x; Walk = 0; yield return 8; Check(Mine.Snaps == before + 1 && moved > (Fix)3L, $"I can keep walking while I hold it ({F(moved):0.0})");
            TestArena.Do(() => Round.GiveAll(Me)); yield return 90; Check(Mine.Snaps == before + 1 && Mine.Full, "holding on doesn't snap twice"); Select = false; yield return 260;
            yield return Stage(High, Left, "Time stop"); TestArena.Do(() => Round.GiveAll(Me)); before = Mine.Snaps; Dummy.UseAbility(); yield return WaitFor(() => GameTime.IsTimeStopped(), 700); Select = true; yield return 70;
            Check(GameTime.IsTimeStopped() && Mine.Snaps == before && Mine.Charge == 0L, "no snapping while I'm frozen"); Select = false; yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 30;
            yield return Stage(High, Left); TestArena.Do(() => Round.GiveAll(Me)); yield return 3; before = Mine.Snaps; Select = true; yield return 30; Kill(Me); yield return 40; Check(Mine.Snaps == before && Mine.Stones == 0, $"killing me in time stops it (snaps {before} -> {Mine.Snaps}, stones {Mine.Stones}, charge {(float)Mine.Charge:0.00}, alive {Me.IsAlive}, a slime {IsSlime(Me)})"); Select = false; yield return 90;

            var picks = new HashSet<string>();
            for (int round = 0; round < 6; round++)
            {
                yield return Stage(High, Left);
                uint seed = (uint)round + 5; TestArena.Do(() => { Updater.InitSeed(seed); Round.GiveAll(Me); }); // a reloaded level always starts with the same dice
                Spawner.Place("Grenade", At(3, -3)); Spawner.Place("Mine", At(-8, -3)); Spawner.Place("Boulder", At(8, 0)); yield return 30;
                StickyRoundedRectangle mine = Slime(Me)!.GetComponent<PlayerPhysics>().getAttachedGround();
                int platforms = Object.FindObjectsOfType<StickyRoundedRectangle>().Length;
                Select = true; yield return WaitFor(() => Vanishing > 0, 90); int picked = Vanishing; Select = false; bool safe = true;
                string who = string.Join(", ", Object.FindObjectsOfType<QuantumTunnel>().Where(t => !t.IsDestroyed && t.Victim != null).Select(t => $"{t.Victim.name.Replace("(Clone)", "")} {t.Victim.GetComponent<FixTransform>().position.x.ToString().Split('.')[0]}").OrderBy(n => n));
                int fewest = platforms;
                for (int i = 0; i < 110; i++) { yield return 1; safe &= mine.gameObject.activeInHierarchy && Me.IsAlive; fewest = Mathf.Min(fewest, Object.FindObjectsOfType<StickyRoundedRectangle>().Length); }
                yield return 260; int later = Object.FindObjectsOfType<StickyRoundedRectangle>().Length;
                Check(picked > 0 && safe && later >= platforms - 1 && Vanishing == 0, $"snap {round + 1}: {picked} things vanish, my platform and I stay, everything returns ({platforms} platforms, then {fewest}, then {later}; foe alive {Foe.IsAlive})"); Say("    " + who); picks.Add(who);
                yield return 60;
            }
            Check(picks.Count >= 4, $"it's a different half every time ({picks.Count} of 6)");

            Say("-- the round ends, Sudden Death");
            TestArena.ComeBack = false; yield return Stage(High, Left); TestArena.Do(() => Round.GiveAll(Me)); yield return 3; before = Mine.Snaps; StoneRound held = Round; Select = true; yield return 30; Kill(Foe); yield return 60;
            Check(held.HandOf(Me.Id)!.Snaps == before && Vanishing == 0, "no snap after I've won"); Select = false; yield return 150; TestArena.ComeBack = true; yield return Fresh();
            yield return Stage(Middle, Away); StoneRound.Quiet = false; TestArena.Do(() => AccessTools.Method(typeof(GameSessionHandler), "ActivateSuddenDeath").Invoke(TestArena.Session, new object[] { true }));
            int bad = 0; for (int i = 0; i < 1500; i++) { yield return 1; bad += Round.Loose.Count(s => s.Place.y < SceneBounds.WaterHeight); if (!Me.IsAlive) break; }
            Check(bad == 0, "no stones under water while the platforms sink"); StoneRound.Quiet = true;
            TestArena.Do(() => AccessTools.Method(typeof(GameSessionHandler), "ActivateSuddenDeath").Invoke(TestArena.Session, new object[] { false })); yield return 2; yield return Fresh();
        }

        private static IEnumerator BeginSnap() { TestArena.Do(() => Round.GiveAll(Me)); yield return 1; Select = true; }

        /// <summary>Something outside the game has to press D, A, Space and E once it says "REAL KEYS".</summary>
        internal static IEnumerator Keys()
        {
            Speed = 1; MyAbility = Repulsor.Name;
            yield return Stage(High, Left);
            TestArena.Do(() => Round.GiveAll(Me)); yield return 30;
            float right = 0f, left = 0f, up = 0f, lastX = (float)Form(Me)!.position.x, lastY = (float)Form(Me)!.position.y; bool snapped = false;
            RealKeys = true; Say("REAL KEYS");
            for (int i = 0; i < 900 && !snapped; i++)
            {
                yield return 1;
                var keys = UnityEngine.InputSystem.Keyboard.current; var form = Form(Me);
                if (form == null || keys == null) continue;
                float x = (float)form.position.x, y = (float)form.position.y;
                if (keys.dKey.isPressed) right += Mathf.Max(0f, x - lastX);
                if (keys.aKey.isPressed) left += Mathf.Max(0f, lastX - x);
                if (keys.spaceKey.isPressed) up += Mathf.Max(0f, y - lastY);
                lastX = x; lastY = y;
                snapped = keys.eKey.isPressed && Vanishing > 0;
            }
            RealKeys = false;
            Check(right > 1f, $"holding D walks right ({right:0.0})");
            Check(left > 1f, $"holding A walks left ({left:0.0})");
            Check(up > 0.5f, $"Space jumps ({up:0.0})");
            Check(snapped, "holding E snaps with six stones");
            yield return 200;
        }

        /// <summary>Run with Share = 1, so everything goes.</summary>
        internal static IEnumerator SnapAll()
        {
            MyAbility = Repulsor.Name; Say("-- the snap takes everything");
            foreach (string thing in new[] { "Smoke", "Grenade", "Mine", "Missile", "Arrow", "Black hole", "Tesla coil", "Boulder", "Spike", "Engine" })
            {
                yield return Stage(High, Left); Vec2 at = thing == "Black hole" ? At(30, 20) : At(4, -3);
                yield return BeginSnap(); yield return 38; Spawner.Place(thing, at); yield return 2;
                yield return WaitFor(() => Vanishing > 0, 60); var gone = Object.FindObjectsOfType<QuantumTunnel>().Where(t => !t.IsDestroyed && t.Victim != null).Select(t => t.Victim).ToArray(); Select = false;
                string what = string.Join(", ", gone.Where(g => g.GetComponent<StickyRoundedRectangle>() == null || g.GetComponent<Boulder>() != null).Select(g => g.name.Replace("(Clone)", "")));
                yield return 100; int hidden = gone.Count(g => g != null && !g.activeSelf); yield return 260; int back = gone.Count(g => g != null && g.activeSelf);
                Say($"  {thing}: vanished [{what}], {hidden} hidden, {back} of {gone.Length} back, foe alive {Foe.IsAlive}, me {Me.IsAlive}");
                Check(Vanishing == 0 && Me.IsAlive, $"{thing}: nothing stays gone");
            }
            foreach (string foe in new[] { "Rock", "Shield", "Mjolnir", "Hulk Smash", "Hawkeye's Bow" })
            {
                yield return Stage(High, Left, foe); yield return BeginSnap(); yield return 25; Dummy.UseAbility(); Dummy.Holding = foe is "Mjolnir" or "Shield" or "Hawkeye's Bow";
                yield return WaitFor(() => Vanishing > 0, 60); Select = false; bool hit = Object.FindObjectsOfType<QuantumTunnel>().Any(t => !t.IsDestroyed && t.Victim != null && t.Victim.GetComponent<IPlayerIdHolder>() != null && t.Victim.GetComponent<IPlayerIdHolder>().GetPlayerId() == Foe.Id);
                Dummy.Holding = false; yield return 200; Check(hit && (!Foe.IsAlive || Form(Foe) != null), $"an enemy as {foe} vanishes and comes back (alive {Foe.IsAlive}, slime {IsSlime(Foe)})"); yield return 260;
            }
        }
    }
}
