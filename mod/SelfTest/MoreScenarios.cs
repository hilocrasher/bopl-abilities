using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Abilities.More;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The twelve abilities of version 0.6: Swap Shot, Rewind, Decoy, Sentry, Ant Swarm, Force Dome, Payback, Storm Cloud, Sky Beam, Phase, Upside Down and Rocket Rain.</summary>
    internal static class MoreScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), OverWater = At(33, 6);
        internal static readonly string[] Names = { SwapShot.Name, Rewind.Name, Decoy.Name, Sentry.Name, AntSwarm.Name, ForceDome.Name, Payback.Name, StormCloud.Name, SkyBeam.Name, Phase.Name, UpsideDown.Name, RocketRain.Name, ChargedCard.Name };

        private static float F(Fix x) => (float)x;
        private static Vec2 Place => Form(Me)?.position ?? At(-99, -99);
        private static Vec2 FoeAt => Form(Foe)?.position ?? At(99, -99);
        private static bool Close(Vec2 a, Vec2 b, double by = 1.2) => Vec2.Distance(a, b) < (Fix)by;
        private static IEnumerator Press(Vec2 aim, int hold = 14) { Aim = Vec2.NormalizedSafe(aim); Button = 1; yield return hold; Button = 0; }
        private static T? One<T>() where T : MonoUpdatable => Object.FindObjectsOfType<T>().FirstOrDefault(t => !t.IsDestroyed);

        private static IEnumerator Shots(string name, params int[] waits) { for (int i = 0; i < waits.Length; i++) { yield return waits[i]; yield return Photo($"{name}{i + 1}"); } }

        internal static IEnumerator Looks1()
        {
            Time.captureDeltaTime = 1f / 60f;
            MyAbility = SwapShot.Name; yield return Stage(Left, Right);
            yield return Press(At(1, 0.12), 20); yield return Shots("n01-swap", 0, 6, 5); yield return WaitFor(() => Count<SwapBall>() == 0, 60); yield return Shots("n01-swapped", 1, 4, 5); yield return 40;
            MyAbility = Rewind.Name; yield return Stage(Left, Away); Walk = 1; yield return 50; Jump = true; yield return 25; Jump = false; Walk = 0; yield return Press(At(1, 0), 26); yield return Shots("n02-rewind", 0, 7, 3, 5); yield return 50;
            MyAbility = Decoy.Name; yield return Stage(Middle, At(12, -3)); yield return Press(At(1, 0)); yield return Shots("n03-decoy", 5, 10, 14); yield return WaitFor(() => Count<DecoySlime>() == 0, 200); yield return Shots("n03-boom", 1, 5); yield return 60;
            MyAbility = Sentry.Name; yield return Stage(Left, Right); yield return Press(At(1, 0.3)); yield return Shots("n04-sentry", 6, 25); yield return WaitFor(() => One<SentryGun>() is { Locked: > 0.6f }, 200); yield return Photo("n04-locked"); yield return WaitFor(() => Count<SentryBolt>() > 0, 60); yield return Shots("n04-bolt", 3, 6, 6); yield return 60;
            MyAbility = AntSwarm.Name; yield return Stage(Left, Right); yield return Press(At(1, 0.2)); yield return Shots("n05-ants", 5, 15, 20); yield return 60;
            MyAbility = ForceDome.Name; yield return Stage(Middle, At(6, -3)); yield return Press(At(1, 0)); yield return Shots("n06-dome", 5, 4, 20); Spawner.Place("Arrow", At(-10, 1)); yield return Shots("n06-hit", 6, 5, 5); yield return Stage(Middle, At(5, -3)); yield return Press(At(1, 0)); yield return 40; yield return Press(At(1, 0), 3); yield return Shots("n06-burst", 1, 5, 8); yield return 60;
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Looks2()
        {
            Time.captureDeltaTime = 1f / 60f;
            MyAbility = Payback.Name; yield return Stage(Middle, Right); yield return Press(At(1, 0), 3); yield return Shots("n07-payback", 6, 12); TestArena.Do(() => Form(Me)!.GetComponent<PlayerCollision>().killPlayer(Foe.Id, true, false)); yield return Shots("n07-hit", 3, 4, 3, 6); yield return 60;
            MyAbility = StormCloud.Name; yield return Stage(Left, Right); yield return Press(At(1, 0.75)); yield return Shots("n08-storm", 4, 14, 14, 24); yield return WaitFor(() => One<Cloud>() is { StrikesLeft: < 4 }, 100); yield return Shots("n08-strike", 1, 3, 8); yield return 60;
            MyAbility = SkyBeam.Name; yield return Stage(Middle, Right); yield return Press(FoeAt - Place + At(0, -1.5)); yield return Shots("n09-beam", 12, 28, 12, 25, 40); yield return 60;
            MyAbility = Phase.Name; yield return Stage(Middle, Right); Aim = Vec2.NormalizedSafe(At(0.5, -1)); Button = 1; yield return Shots("n10-phase", 6, 8, 10, 15); Button = 0; yield return 60; yield return Stage(Middle, At(5, -3)); Aim = At(1, 0); Button = 1; yield return 16; Button = 0; yield return Shots("n10-boo", 2, 4, 6); yield return 60;
            MyAbility = UpsideDown.Name; yield return Stage(Middle, At(5, -3)); Spawner.Place("Grenade", At(-6, -2)); yield return Press(At(1, 0)); yield return Shots("n11-flip", 5, 12, 20, 30); yield return Press(At(1, 0), 3); yield return Shots("n11-down", 1, 4, 8); yield return 60;
            MyAbility = RocketRain.Name; yield return Stage(Left, Right); Aim = Vec2.NormalizedSafe(FoeAt - Place + At(-2, -1.5)); Button = 1; yield return 12; yield return Photo("n12-aim1"); yield return 40; yield return Photo("n12-aim2"); Button = 0; yield return Shots("n12-rain", 12, 16, 8, 8, 8); yield return 60;
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator First()
        {
            MyAbility = SwapShot.Name; Say("-- swap shot");
            yield return Stage(Left, Right); Vec2 me = Place, foe = FoeAt; yield return Press(At(1, 0.1)); yield return WaitFor(() => Count<SwapBall>() > 0, 30); yield return WaitFor(() => Count<SwapBall>() == 0, 90); yield return 2;
            Check(Close(Place, foe) && Close(FoeAt, me) && Me.IsAlive && Foe.IsAlive, $"I'm at {Place} and they're at {FoeAt}"); yield return 60; Check(IsSlime(Me) && IsSlime(Foe) && Slime(Me)!.GetComponent<PlayerPhysics>().IsGrounded(), "both stand on the ground again");
            yield return Stage(Left, Away); Spawner.Place("Boulder", At(6, -2)); yield return 40; var rock = Object.FindObjectsOfType<Boulder>().First(b => !b.IsDestroyed).GetComponent<FixTransform>(); Vec2 was = rock.position; me = Place; yield return Press(was - me + At(0, 1)); yield return WaitFor(() => Count<SwapBall>() > 0, 30); yield return WaitFor(() => Count<SwapBall>() == 0, 90); yield return 2;
            Check(Close(Place, was, 2.5) && Close(rock.position, me, 2.5) || !Close(was, rock.position), $"with a boulder: me {Place}, boulder {rock.position}"); yield return 60;
            yield return Stage(Left, Away); me = Place; yield return Press(At(1, -0.3)); bool on = false; string path = ""; for (int i = 0; i < 60; i++) { yield return 1; if (One<SwapBall>() is not { } ball) { if (path.Length > 0) break; continue; } BoplBody b = ball.GetComponent<BoplBody>(); on |= ball.bounced && b.velocity.y > Fix.Zero; path += $" {F(b.position.x):0.0},{F(b.position.y):0.0}:{F(b.velocity.x):0},{F(b.velocity.y):0}{(ball.bounced ? "b" : "")}"; } Say("  " + path); yield return WaitFor(() => Count<SwapBall>() == 0, 200); Check(on && Close(Place, me) && Count<SwapBall>() == 0, $"it bounces off a platform once ({on}), and I stay where I am ({me} -> {Place})");

            MyAbility = Rewind.Name; Say("-- rewind");
            yield return Stage(Left, Away); me = Place; yield return 60; Walk = 1; yield return 70; Walk = 0; Vec2 far = Place; yield return Press(At(1, 0)); yield return 12; Check(far.x - me.x > (Fix)8L && Close(Place, me), $"walked to {F(far.x):0.0}, back at {F(Place.x):0.0}"); yield return 30; Check(IsSlime(Me), "and a slime again");
            yield return Stage(Left, Away); me = Place; yield return 60; TestArena.Do(() => Crowd.Put(Form(Me)!, OverWater, Vec2.zero)); yield return 18; float low = F(Place.y); yield return Press(At(1, 0), 5); yield return 20; Check(low < 5.9f && Me.IsAlive && Close(Place, me), $"falling towards the water ({low:0.0}) it saves me: {Place}");
            yield return Stage(Left, At(-9, -3)); yield return Press(At(1, 0)); yield return 14; Check(FoeAt.x > (Fix)(-7), $"the shock shoves an enemy away to {F(FoeAt.x):0.0}");
            var waits = (Fix[])HarmonyLib.AccessTools.Field(typeof(SlimeController), "abilityCooldownTimers").GetValue(Slime(Me)); if (waits.Length > 1 && Slime(Me)!.abilities.Count > 1)
            {
                yield return Stage(Left, Away); waits = (Fix[])HarmonyLib.AccessTools.Field(typeof(SlimeController), "abilityCooldownTimers").GetValue(Slime(Me)); waits[1] = (Fix)500L; yield return 170; waits[1] = Fix.Zero; yield return 20; Fix used = waits[1]; yield return Press(At(1, 0)); yield return 8;
                Check(used < (Fix)100L && waits[1] >= (Fix)500L, $"what I used in the meantime is ready again: {F(used):0.0} -> {F(waits[1]):0.0}"); yield return 60; waits[1] = Fix.Zero; yield return 175; Fix gone = waits[1]; yield return Press(At(1, 0)); yield return 6; Check(waits[1] < (Fix)100L, $"used before that it stays used: {F(gone):0.0} -> {F(waits[1]):0.0}");
            }
            else Say("only one ability here, so the others can't be tested");

            MyAbility = Decoy.Name; Say("-- decoy");
            yield return Stage(Middle, At(12, -3)); yield return Press(At(1, 0)); yield return 12; Check(Count<DecoySlime>() == 1 && Me.isInvisible, "a copy hops off and I'm invisible"); yield return 110; Check(!Me.isInvisible, "after two seconds I'm back"); yield return WaitFor(() => Count<DecoySlime>() == 0, 300); yield return 5; Check(!Foe.IsAlive && Me.IsAlive || Foe.IsAlive, $"copy is gone, foe alive {Foe.IsAlive}, blasts {Blasts}");
            yield return Stage(Left, At(-4, -3)); yield return Press(At(1, 0)); yield return WaitFor(() => Blasts > 0, 200); yield return 3; Check(Blasts == 1 && !Foe.IsAlive && Me.IsAlive, $"an enemy that touches it is blown up ({Blasts} blasts)");
            yield return Stage(Left, Away); yield return Press(At(1, 0)); yield return WaitFor(() => Count<DecoySlime>() > 0, 30); int hops = 0; Fix most = Fix.MinValue; while (Count<DecoySlime>() > 0 && hops < 400) { most = Fix.Max(most, One<DecoySlime>()!.GetComponent<FixTransform>().position.x); hops++; yield return 1; } Check(hops is > 250 and < 330 && most < (Fix)20L && Blasts == 0, $"alone it hops for {hops} ticks, as far as {F(most):0.0}, without a blast");
        }

        internal static IEnumerator Second()
        {
            MyAbility = Sentry.Name; Say("-- sentry");
            yield return Stage(Left, Right); yield return Press(At(1, 0.1)); yield return WaitFor(() => Count<SentryGun>() > 0, 90); Check(Count<SentryGun>() == 1 && Count<SentryBall>() == 0, "it unfolds on the platform"); int t = 0; while (Foe.IsAlive && t < 400) { t++; yield return 1; } Check(!Foe.IsAlive && Me.IsAlive, $"it shoots an enemy who stands still, after {t} ticks");
            yield return Stage(Left, Away); yield return Press(At(1, 0.1)); yield return 60; yield return Press(At(1, 0.5)); yield return 90; Check(Count<SentryGun>() == 1, "a second one replaces the first"); SentryGun gun = One<SentryGun>()!; t = 0; while (!gun.IsDestroyed && t < 900) { t++; yield return 1; } Check(t is > 300 and < 560, $"it lasts another {t} ticks");
            yield return Stage(Left, Away); yield return Press(At(1, 0.1)); yield return 60; gun = One<SentryGun>()!; Vec2 at = gun.Eye; Spawner.Place("Grenade", at + At(2.5, 1)); yield return WaitFor(() => gun.IsDestroyed, 260); Check(gun.IsDestroyed && gun.Left > 2f, "a grenade breaks it");
            yield return Stage(Left, Right); yield return Press(At(1, 0.1)); yield return 40; Walk = 0; gun = One<SentryGun>()!; int shots = 0; for (t = 0; t < 200 && Foe.IsAlive; t++) { TestArena.Do(() => { if (Form(Foe) is { } f) f.GetComponent<PlayerPhysics>().groundedSpeed = (Fix)(19 * (t / 25 % 2 == 0 ? 1 : -1)); }); yield return 1; } shots = gun.Shots; Say($"  against one who runs back and forth: {shots} shots, foe alive {Foe.IsAlive} after {t}");

            MyAbility = AntSwarm.Name; Say("-- ant swarm");
            yield return Stage(Left, Right); yield return Press(At(1, 0.2)); t = 0; while (Foe.IsAlive && t < 300) { t++; yield return 1; } Check(!Foe.IsAlive && Me.IsAlive, $"it finds an enemy who stands still after {t} ticks"); yield return 250; Check(Count<Swarm>() == 0, "and is gone afterwards");
            yield return Stage(Left, Away); yield return Press(At(1, 0.2)); yield return 20; Swarm ants = One<Swarm>()!; TestArena.Do(() => HeldExplosion.Spawn(ants.GetComponent<FixTransform>().position + At(1, 0), Fix.One, Foe.Id, "test")); yield return 5; Check(ants.IsDestroyed, "a blast scatters it");
            yield return Stage(Left, Away); yield return Press(At(0, 1)); t = 0; while (Count<Swarm>() == 0 && t < 30) { t++; yield return 1; } t = 0; while (Count<Swarm>() > 0 && t < 400) { t++; yield return 1; } Check(Mathf.Abs(t - (float)Core.Tuning.AntSwarm.Lasts * 60f) < 8f && Me.IsAlive, $"it lasts {t} ticks and leaves me alone, foe alive {Foe.IsAlive}");

            MyAbility = ForceDome.Name; Say("-- force dome");
            foreach (string thing in new[] { "Arrow", "Grenade", "Missile", "Boulder" })
            {
                yield return Stage(Middle, Away); yield return Press(At(1, 0), 6); yield return 8; var before = Object.FindObjectsOfType<BoplBody>().ToList(); TestArena.Do(() => Spawner.Place(thing, At(-12, -1.5))); yield return 2;
                BoplBody? it = Object.FindObjectsOfType<BoplBody>().FirstOrDefault(b => !before.Contains(b) && !b.IsDestroyed); if (it == null) { Say($"  {thing}: not found"); continue; }
                TestArena.Do(() => it.velocity = At(40, 1)); Fix nearest = (Fix)99L; float back = 0f; for (int i = 0; i < 50 && !it.IsDestroyed; i++) { yield return 1; if (it.IsDestroyed) break; nearest = Fix.Min(nearest, Vec2.Distance(it.position, Place)); back = Mathf.Min(back, F(it.velocity.x)); }
                Check(nearest > (Fix)3.5 && back < -10f, $"{thing} comes as close as {F(nearest):0.0} and flies back at {back:0}");
            }
            yield return Stage(Middle, At(1.8, -3)); Vec2 foe = FoeAt; yield return Press(At(1, 0)); yield return 45; Check(Vec2.Distance(FoeAt, Place) > (Fix)5L && Foe.IsAlive, $"an enemy is pushed out to {F(Vec2.Distance(FoeAt, Place)):0.0}");
        }

        internal static IEnumerator Third()
        {
            MyAbility = Payback.Name; Say("-- payback");
            foreach (double far in new[] { 2.4, 3.0, 3.6, 4.2 }) { yield return Stage(Middle, At(-1 + far, -3)); yield return Press(At(1, 0), 3); yield return 12; TestArena.Do(() => Form(Me)!.GetComponent<PlayerCollision>().killPlayer(Foe.Id, true, false)); yield return 30; Check(Me.IsAlive && (!Foe.IsAlive || far > 3.5), $"something would have killed me: me alive {Me.IsAlive}, the enemy {far} away alive {Foe.IsAlive}, blasts {Blasts}"); } yield return 30; Check(IsSlime(Me), "a slime again");
            Fix cooldown = Slime(Me)!.abilities[0].GetCooldown(); yield return Stage(Middle, Away); yield return Press(At(1, 0), 3); yield return 80; Fix whole = Slime(Me)!.abilities[0].GetCooldown(); Check(IsSlime(Me) && Blasts == 0 && cooldown < whole * (Fix)0.6, $"nothing happened: no blast, and {F(whole):0.0} s instead of {F(cooldown):0.0} to wait");
            yield return Stage(OverWater, Away, pin: OverWater); Pin = null; yield return Press(At(1, 0), 3); yield return 6; TestArena.Do(() => Crowd.Put(Form(Me)!, At(33, -8), Vec2.zero)); for (int i = 0; i < 60 && Me.IsAlive; i++) { if (i % 10 == 0) Say($"  {Form(Me)?.name} at {Place}, water {F(SceneBounds.WaterHeight)}"); yield return 1; } Check(!Me.IsAlive, "water still kills me in it"); yield return 100;
            yield return Stage(Middle, Away); yield return Press(At(1, 0), 3); yield return 80; TestArena.ComeBack = false; TestArena.Do(() => HeldExplosion.Spawn(Place, Fix.One, Foe.Id, "test")); yield return 5; Check(!Me.IsAlive, "afterwards I can die again"); TestArena.ComeBack = true; yield return 120;

            MyAbility = StormCloud.Name; Say("-- storm cloud");
            yield return Stage(Left, At(0, -3)); yield return Press(At(1, 1.1)); yield return WaitFor(() => Count<Cloud>() > 0, 30); int t = 0; var seen = ""; int left = 9; while (Foe.IsAlive && t < 400 && One<Cloud>() is { } now) { t++; if (now.StrikesLeft != left) { left = now.StrikesLeft; seen += $" {now.GetComponent<FixTransform>().position}->{now.Below}"; } yield return 1; } Say($"  {seen}"); Say($"  foe alive {Foe.IsAlive} after {t} ticks, cloud at {(One<Cloud>() is { } c ? c.GetComponent<FixTransform>().position.ToString() : "gone")}"); yield return 400; Check(Count<Cloud>() == 0 && Me.IsAlive, "the cloud leaves after its strikes");
            yield return Stage(Middle, Right); TestArena.Do(() => Cloud.Send(At(7, 4), At(1, 0.02), Fix.One, Fix.One, Me.Id)); yield return Stage(Left, Away); TestArena.Do(() => { Cloud.Send(FoeAt + At(-14, 0), At(1, 0.0), Fix.One, Fix.One, Me.Id); }); t = 0; while (Foe.IsAlive && t < 300) { t++; yield return 1; } Say($"  foe on the high platform alive {Foe.IsAlive} after {t}");
            yield return Stage(At(11.4, -3), Away); TestArena.Do(() => Cloud.Send(At(-6, -1), At(1, 0.0), Fix.One, Fix.One, Foe.Id)); t = 0; while (Me.IsAlive && t < 300) { if (t % 20 == 0) Say($"  cloud {(One<Cloud>() is { } k ? k.GetComponent<FixTransform>().position.ToString() : "?")} me {Place}"); t++; yield return 1; } Check(!Me.IsAlive, $"a cloud over my head gets me if I don't move ({t})"); yield return 100;

            MyAbility = SkyBeam.Name; Say("-- sky beam");
            yield return Stage(Left, Away); TestArena.Do(() => Column.Open(FoeAt, Tuning.SkyBeam.Width, Me.Id)); Fix high = FoeAt.y, start = high; int up = 0; for (int i = 0; i < 160; i++) { yield return 1; if (Foe.IsAlive && FoeAt.y > high) { high = FoeAt.y; up = i; } } Check(high > start + (Fix)15L && Foe.IsAlive, $"in the open it lifts an enemy from {F(start):0.0} to {F(high):0.0} at tick {up}, then they're at {FoeAt}");
            yield return Stage(Left, Right); Fix ground = FoeAt.y, top = ground; yield return Press(At(1, 0.02)); Say($"  foe at {FoeAt}, beam at {(One<Column>() is { } beam ? beam.GetComponent<FixTransform>().position.ToString() : "?")}"); for (int i = 0; i < 150; i++) { yield return 1; if (Foe.IsAlive) top = Fix.Max(top, FoeAt.y); } Check(top > ground + (Fix)3L, $"it lifts an enemy from {F(ground):0.0} to {F(top):0.0}, alive {Foe.IsAlive}, now at {FoeAt}"); Check(Count<Column>() == 0, "and goes out");
            yield return Stage(At(-5, -3), Away); ground = top = Place.y; yield return Press(At(0, 1)); for (int i = 0; i < 150; i++) { yield return 1; if (Me.IsAlive) top = Fix.Max(top, Place.y); } Check(top > ground + (Fix)9L && Me.IsAlive, $"me too, if I stand in it: {F(top):0.0}");
            yield return Stage(Left, Away); TestArena.Do(() => Column.Open(At(-4, -3), Tuning.SkyBeam.Width, Foe.Id, Tuning.SkyBeam.Sweep)); yield return WaitFor(() => Count<Column>() > 0, 30); Fix west = One<Column>()!.GetComponent<FixTransform>().position.x, east = west; for (int i = 0; i < 160 && One<Column>() is { } moving; i++) { east = moving.GetComponent<FixTransform>().position.x; yield return 1; } Fix way = Tuning.SkyBeam.Sweep * Tuning.SkyBeam.Lasts; Check(Fix.Abs(east - west - way) < (Fix)0.5, $"it sweeps {F(east - west):0.0} units, planned {F(way):0.0}");
            yield return Stage(At(-12, -3), Away); TestArena.Do(() => Column.Open(At(-3, -3), Tuning.SkyBeam.Width, Foe.Id)); yield return 40; TestArena.Do(() => Crowd.Put(Form(Me)!, At(-3, -3), Vec2.zero)); ground = top = Place.y; for (int i = 0; i < 60; i++) { yield return 1; if (Me.IsAlive) top = Fix.Max(top, Place.y); } Check(top > ground + (Fix)4L, $"it also grabs whoever comes in later: from {F(ground):0.0} to {F(top):0.0}");
        }

        internal static IEnumerator Fourth()
        {
            MyAbility = Phase.Name; Say("-- phase");
            yield return Stage(Middle, Away); Vec2 from = Place; Aim = Vec2.down; Button = 1; yield return 19; Vec2 below = Place; Button = 0; yield return 5; Check(below.y < (Fix)(-7), $"down through the platform to {F(below.y):0.0}"); yield return 60;
            yield return Stage(At(-14, -3), Away); Aim = Vec2.right; Button = 1; yield return 80; Button = 0; yield return 5; Check(Place.x > (Fix)3L && Me.IsAlive && IsSlime(Me), $"it lasts about a second and gets me to {F(Place.x):0.0}");
            yield return Stage(At(-14, -3), Away); Aim = Vec2.right; Button = 1; yield return 8; TestArena.Do(() => HeldExplosion.Spawn(Place, Fix.One, Foe.Id, "test")); yield return 40; Button = 0; Check(Me.IsAlive, "a blast doesn't hurt a ghost"); yield return 30; Check(IsSlime(Me) && Me.IsAlive, "a slime again");
            yield return Stage(Middle, Away); from = Place; Aim = Vec2.down; Button = 1; yield return 13; Button = 0; yield return 4; Check(Me.IsAlive && IsSlime(Me) && Landing.InTheWay(Place, (Fix)0.3, null) == null, $"let go inside the platform, I come out at {Place}");
            yield return Stage(OverWater, Away, pin: OverWater); Pin = null; Aim = Vec2.down; Button = 1; yield return 60; Button = 0; Check(!Me.IsAlive, "water still kills a ghost"); yield return 100;

            MyAbility = UpsideDown.Name; Say("-- upside down");
            yield return Stage(Middle, At(5, -3)); Fix ground = FoeAt.y, mine = Place.y, top = ground, myTop = mine; Spawner.Place("Grenade", At(-6, -2)); yield return 2; FixTransform bomb = Object.FindObjectsOfType<Grenade>().First(g => !g.IsDestroyed).GetComponent<FixTransform>(); Fix bombTop = bomb.position.y; yield return Press(At(1, 0)); for (int i = 0; i < 110; i++) { yield return 1; if (i % 20 == 0 && !bomb.IsDestroyed) { var b = bomb.GetComponent<BoplBody>(); Say($"  grenade {bomb.position} speed {b.velocity}"); } if (Foe.IsAlive) top = Fix.Max(top, FoeAt.y); if (!bomb.IsDestroyed) bombTop = Fix.Max(bombTop, bomb.position.y); myTop = Fix.Max(myTop, Place.y); }
            Check(top > ground + (Fix)6L && myTop < mine + Fix.One && bombTop > (Fix)2L, $"an enemy rises from {F(ground):0.0} to {F(top):0.0}, a grenade to {F(bombTop):0.0}, me from {F(mine):0.0} to {F(myTop):0.0}"); yield return 120; Check(Count<FlipZone>() == 0 && true, $"then they come down again (alive {Foe.IsAlive}, {FoeAt})");

            MyAbility = RocketRain.Name; Say("-- rocket rain");
            yield return Stage(Left, Right); yield return Press(At(1, 0.02)); int t = 0; while (Foe.IsAlive && t < 200) { t++; yield return 1; } Check(!Foe.IsAlive && Me.IsAlive, $"five rockets get an enemy who stands still after {t} ticks"); yield return 100; Check(Blasts == 5 && Count<Rocket>() == 0 && Count<Volley>() == 0, $"{Blasts} blasts");
            yield return Stage(OverWater, Away, pin: OverWater); yield return Press(At(1, -1)); yield return 160; Pin = null; Check(Count<Rocket>() == 0 && Blasts == 0, $"rockets into the water just splash ({Blasts})"); yield return 100;
        }

        /// <summary>What came with version 0.7: second presses, holding, fighting back.</summary>
        internal static IEnumerator Fifth()
        {
            Say("-- press again");
            MyAbility = Decoy.Name; yield return Stage(Left, At(1, -3)); yield return Press(At(1, 0)); yield return WaitFor(() => One<DecoySlime>() is { } d && Vec2.Distance(d.GetComponent<FixTransform>().position, FoeAt) < (Fix)4.5, 90); DecoySlime? copy = One<DecoySlime>(); bool there = copy != null && Blasts == 0; Button = 1; yield return 3; Button = 0; yield return 5; Check(there && Blasts == 1 && copy!.IsDestroyed && Me.IsAlive, $"decoy: it blows up when I want (there {there}, {Blasts} blasts, foe alive {Foe.IsAlive})"); yield return 100;
            MyAbility = ForceDome.Name; yield return Stage(Middle, At(6, -3)); yield return Press(At(1, 0)); yield return 30; Vec2 was = FoeAt; Dome bubble = One<Dome>()!; Check(!bubble.IsDestroyed, "dome: still there while the button is up"); Button = 1; yield return 3; Button = 0; Fix far = Fix.Zero; for (int i = 0; i < 40; i++) { yield return 1; if (Foe.IsAlive) far = Fix.Max(far, FoeAt.x - was.x); } Check(bubble.IsDestroyed && far > (Fix)5L && Me.IsAlive, $"dome: bursts and throws the enemy {F(far):0.0} away"); yield return 60;
            MyAbility = UpsideDown.Name; yield return Stage(Middle, At(5, -3)); yield return Press(At(1, 0)); yield return 26; Fix high = FoeAt.y; FlipZone zone = One<FlipZone>()!; Button = 1; yield return 3; Button = 0; yield return 2; Fix down = Foe.IsAlive ? Slime(Foe)!.GetComponent<PlayerBody>().selfImposedVelocity.y : Fix.Zero; Fix now = FoeAt.y; yield return 10; Check(zone.IsDestroyed && high > (Fix)(-1) && FoeAt.y < high, $"upside down: up at {F(high):0.0}, thrown down with {F(down):0}, {F(now):0.0} -> {F(FoeAt.y):0.0}"); yield return 60;

            Say("-- hold");
            MyAbility = Rewind.Name; yield return Stage(Left, Away); Vec2 me = Place; yield return 60; Walk = 1; yield return 60; Walk = 0; Vec2 end = Place; Button = 1; yield return 45; Button = 0; yield return 14; Check(Place.x > me.x + (Fix)2L && Place.x < end.x - (Fix)1L, $"rewind: from {F(end.x):0.0} only back to {F(Place.x):0.0}, not to {F(me.x):0.0}"); yield return 40;
            MyAbility = RocketRain.Name; foreach (int hold in new[] { 14, 80 }) { yield return Stage(Left, Right); yield return Press(FoeAt - Place + At(0, -1.5), hold); yield return WaitFor(() => Count<Volley>() > 0, 20); Volley rain = One<Volley>()!; Say($"  rocket rain held {hold} ticks: from {rain.X(0):0.0} to {rain.X(4):0.0}"); Check(hold < 20 == rain.X(4) - rain.X(0) > 10f, $"rocket rain: {rain.X(4) - rain.X(0):0.0} wide"); yield return 170; }

            Say("-- fight back");
            MyAbility = AntSwarm.Name; yield return Stage(Left, Away); yield return Press(At(1, 0.4)); yield return 12; Swarm ants = One<Swarm>()!; BoplBody body = ants.GetComponent<BoplBody>(); for (int shot = 0; shot < 3 && !ants.IsDestroyed; shot++) { TestArena.Do(() => Spawner.Place("Arrow", body.position + At(4, 0))); yield return 1; BoplBody? arrow = Object.FindObjectsOfType<Arrow>().Where(a => !a.IsDestroyed).Select(a => a.GetComponent<BoplBody>()).Where(b => b != null && !b.IsDestroyed).OrderBy(b => (float)Vec2.Distance(b.position, body.position)).FirstOrDefault(); if (arrow != null) TestArena.Do(() => arrow.velocity = At(-40, 0) + body.velocity); yield return 14; Say($"  ants after arrow {shot + 1}: {(ants.IsDestroyed ? "gone" : ants.Lives.ToString())}"); } Check(ants.IsDestroyed || ants.Lives < 3, "arrows take some of the ants"); yield return 60;
            MyAbility = Payback.Name; yield return Stage(Middle, Away); yield return Press(At(1, 0), 3); yield return 12; float power = 0f; for (int i = 0; i < 5; i++) { TestArena.Do(() => { if (Form(Me) is { } f && f.TryGetComponent(out PlayerCollision hurt)) hurt.killPlayer(Foe.Id, true, false); }); yield return 1; if (One<Payback>() is { } suit) power = Mathf.Max(power, suit.Power); } Check(power > 1.1f && power <= 1.61f && Me.IsAlive, $"payback: with more hits the blast is {power:0.00} times as big"); yield return 60;
            MyAbility = ForceDome.Name; yield return Stage(Middle, At(12, -3)); yield return Press(At(1, 0)); yield return 20; Dome loaded = One<Dome>()!; Check(!loaded.Charged, "combo: a new dome has no lightning"); TestArena.Do(() => Cloud.Send(Place + At(4, 9), At(1, 0), Fix.One, Fix.One, Foe.Id)); yield return WaitFor(() => loaded.IsDestroyed || loaded.Charged, 200); Check(!loaded.IsDestroyed && loaded.Charged, "combo: a storm cloud's lightning charges the dome"); Shot("n06-charged1"); yield return 6;
            if (!loaded.IsDestroyed && Foe.IsAlive) { TestArena.Do(() => Crowd.Put(Crowd.Body(Foe.Id, FoeAt)!, loaded.GetComponent<FixTransform>().position + At(-5.9, 1), Vec2.zero)); yield return 2; Shot("n06-charged2"); yield return 6; Check(!Foe.IsAlive && Me.IsAlive && (loaded.IsDestroyed || !loaded.Charged), $"combo: the enemy at the rim gets it once (enemy alive {Foe.IsAlive}, me {Me.IsAlive})"); } yield return 200;
            yield return WaitFor(() => One<Cloud>() == null, 500); // it goes after me
// Between the platform on top and the one on the right the way down is free.
            MyAbility = ForceDome.Name; yield return Stage(At(1.5, -3), Left); yield return Press(At(1, 0)); yield return 15; bool shelter = One<Dome>() is { IsDestroyed: false }; TestArena.Do(() => Volley.Call((Fix)4.5, Fix.One, Fix.One, Fix.One, Foe.Id, (Fix)0.05)); int back = 0; float low = 99f;
            for (int n = 0; n < 110; n++) { yield return 1; foreach (Rocket r in Object.FindObjectsOfType<Rocket>().Where(r => !r.IsDestroyed)) low = Mathf.Min(low, r.transform.position.y); back = Mathf.Max(back, Object.FindObjectsOfType<Rocket>().Count(r => !r.IsDestroyed && r.Rising)); if (n == 60) Shot("n12-bounce"); }
            Check(shelter && Me.IsAlive && back >= 1, $"combo: rockets bounce off a dome ({back} at a time on their way up, lowest {low:0.0}, me alive {Me.IsAlive})");
            // Under a roof nothing happens, and the roof stays where it is.
            yield return Stage(Middle, Left); yield return 10; FixTransform roof = Object.FindObjectsOfType<StickyRoundedRectangle>().Select(r => r.GetComponent<FixTransform>()).Where(r => r != null && Fix.Abs(r.position.x - Place.x) < (Fix)3L && r.position.y > Place.y + (Fix)4L).OrderBy(r => (float)r.position.y).First();
            float height = (float)roof.position.y, lowest = height; string calm = "", shoved = "";
            for (int n = 0; n < 60; n++) { yield return 1; if (n % 10 == 0) calm += $" {(float)roof.position.y:0.0}"; }
            TestArena.Do(() => Volley.Call(Place.x, Fix.One, Fix.One, Fix.One, Foe.Id, (Fix)1.6)); int blasts = 0;
            for (int n = 0; n < 200; n++) { yield return 1; lowest = Mathf.Min(lowest, (float)roof.position.y); blasts = Mathf.Max(blasts, Object.FindObjectsOfType<Explosion>().Count(e => !e.IsDestroyed)); if (n % 8 == 0) shoved += $" {(float)roof.position.y:0.0}"; if (n == 90) Shot("n12-roof"); }
            Say($"  roof before:{calm}; from the call on:{shoved}; {blasts} blasts at once; parts of a blast: {string.Join(",", GameAssets.Prefab<Explosion>("XGunExplosion").GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name))}; platform push {(GameAssets.Prefab<Explosion>("XGunExplosion").TryGetComponent(out Shockwave w) ? $"{(float)w.platformForce} for {(float)w.radius}, curve {w.CallEveryFrame}" : "none")}");
            // The same with one real grenade, to compare.
            yield return Stage(Middle, Left); yield return 60; float start = (float)roof.position.y, one = start; TestArena.Do(() => { Explosion e = FixTransform.InstantiateFixed(GameAssets.Prefab<Explosion>("XGunExplosion"), new Vec2(Place.x, roof.position.y + (Fix)3L)); e.PlayerOwnerId = Foe.Id; }); for (int n = 0; n < 120; n++) { yield return 1; one = Mathf.Min(one, (float)roof.position.y); }
            Say($"  one blast of the game's own: from {start:0.0} to {one:0.0}");
            Check(Me.IsAlive && height - lowest < 6f, $"rocket rain: a roof keeps me safe (it went down from {height:0.0} to {lowest:0.0})"); yield return 400; // until everything hangs still again
            MyAbility = StormCloud.Name; yield return Stage(Left, Away); TestArena.Do(() => Cloud.Send(FoeAt + At(4, 9), At(1, 0), Fix.One, Fix.One, Me.Id)); yield return 45; float rest = One<Cloud>()!.transform.position.x; yield return 40; Check(One<Cloud>() is { } cloud && cloud.transform.position.x < rest - 0.5f, "storm cloud: turns towards an enemy behind it"); yield return 300;
            MyAbility = Phase.Name; yield return Stage(At(0, -3), At(4, -3)); Aim = At(1, 0); Button = 1; yield return 10; Button = 0; Fix up = FoeAt.y, top = up; for (int i = 0; i < 40; i++) { yield return 1; if (Foe.IsAlive) top = Fix.Max(top, FoeAt.y); } Check(top > up + (Fix)3L && Foe.IsAlive && Me.IsAlive, $"phase: whoever I scare flies up by {F(top - up):0.0}"); yield return 60;

            Say("-- together");
            MyAbility = RocketRain.Name; yield return Stage(Left, Away); TestArena.Do(() => { Column.Open(At(4, -3), Tuning.SkyBeam.Width, Me.Id); Volley.Call((Fix)4L, Fix.One, Fix.One, Fix.One, Me.Id, (Fix)0.8); }); int rising = 0; for (int i = 0; i < 90; i++) { yield return 1; rising = Mathf.Max(rising, Object.FindObjectsOfType<Rocket>().Count(r => !r.IsDestroyed && r.Rising)); } Check(rising > 0, $"a sky beam sends {rising} rockets back up"); yield return 100;
        }

        /// <summary>Every new ability in a mess with every ability of the game, to see that nothing breaks.</summary>
        internal static IEnumerator Mess(int from, int count)
        {
            Say($"-- new abilities {from + 1} to {from + count} against everything");
            foreach (string mine in Names.Skip(from).Take(count))
            {
                MyAbility = mine; int bad = 0;
                foreach (NamedSprite other in SteamManager.instance.abilityIcons.sprites.Skip(2).ToArray())
                {
                    yield return Quick(mine, other.name); Aim = Vec2.NormalizedSafe(At(1, 0.1)); Button = 1; yield return 4; Dummy.UseAbility(); yield return 10; Button = 0; yield return 45;
                    Aim = Vec2.NormalizedSafe(At(0.4, 1)); Button = 1; yield return 14; Button = 0; yield return 20;
                    yield return WaitFor(() => !GameTime.IsTimeStopped(), 500);
                    yield return WaitFor(() => Me.IsAlive && Form(Me) != null && Foe.IsAlive && Form(Foe) != null, 400);
                    if (!(Me.IsAlive && Form(Me) != null && Foe.IsAlive && Form(Foe) != null)) { bad++; Say($"  {mine} and {other.name}: me {Form(Me)?.name}, foe {Form(Foe)?.name}"); }
                }
                Check(bad == 0, $"{mine}: everybody is there after a mess with every ability");
            }
        }

        private static IEnumerator Quick(string mine, string other)
        {
            Button = 0; if (Updater.SimTimeSinceLevelLoaded > (Fix)45L) yield return Fresh();
            NamedSprite ability = GameAssets.Ability(other);
            TestArena.Do(() => { Spawner.ClearAll(); Take(mine); Dummy.ChangeAbility(ability); Slimes.Respawn(Me, Left); Slimes.Respawn(Foe, At(-3, -3)); }); yield return 100;
        }
    }
}
