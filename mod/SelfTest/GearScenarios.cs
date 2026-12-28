using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Abilities;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Abilities.Military;
using BoplAbilities.Abilities.Stark;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The Stark and Military weapons: each one does what its line in the menu says, and leaves nothing behind.</summary>
    internal static class GearScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Near = At(3, -3), Away = At(-0.4, 14);
        private static float F(Fix x) => (float)x;
        private static Vec2 Place => Form(Me)?.position ?? At(-99, -99);
        private static Vec2 FoeAt => Form(Foe)?.position ?? At(99, -99);
        private static float Apart(Vec2 a, Vec2 b) => F(Vec2.Distance(a, b));
        private static T? One<T>() where T : Component => Object.FindObjectsOfType<T>().FirstOrDefault();

        private static IEnumerator Press(Vec2 aim, int hold = 10) { Aim = Vec2.NormalizedSafe(aim); Button = 1; yield return hold; Button = 0; }
        private static IEnumerator Tap(int up = 6) { Button = 0; yield return up; Button = 1; yield return 4; Button = 0; }
        private static IEnumerator Begin(string name, Vec2 me, Vec2 foe, string foeAbility = "Rock") { MyAbility = name; yield return Stage(me, foe, foeAbility); }
        private static bool Free(Player p) => Slime(p) is { } s && s.gameObject.activeInHierarchy && !s.suppressInput;
        private static void Kill(Player p) => TestArena.Do(() => Form(p)!.GetComponent<PlayerCollision>().killPlayer(p == Me ? Foe.Id : Me.Id, true, false));

        internal static IEnumerator Stark1()
        {
            yield return Begin(SuitUp.Name, Middle, Near);
            yield return Press(At(1, 0)); yield return 12; yield return Photo("s01-suit-coming"); yield return 22; yield return Photo("s02-suit-on");
            Check(Armor.Wears(Me.Id) && IsSlime(Me), "the armor is on and I'm a slime again");
            Vec2 was = FoeAt; Kill(Me); yield return 2; yield return Photo("s03-suit-breaks"); yield return 25;
            Check(Me.IsAlive && !Armor.Wears(Me.Id), "it takes one hit"); Check(F(FoeAt.x - was.x) > 2f, $"and throws whoever stands close away ({F(FoeAt.x - was.x):0.0})");
            yield return 40; Kill(Me); yield return 5; Check(!Me.IsAlive, "the second hit counts"); yield return 120;

            yield return Begin(RocketBoots.Name, Middle, Right);
            Vec2 from = Place; Aim = Vec2.up; Button = 1; yield return 5; Button = 0; float high = 0f;
            for (int i = 0; i < 40; i++) { yield return 1; high = Mathf.Max(high, F(Place.y - from.y)); if (i == 14) yield return Photo("s04-boots"); }
            Check(high > 5f, $"boots fly ({high:0.0} up)"); yield return WaitFor(() => IsSlime(Me), 200); Check(IsSlime(Me) && Me.IsAlive, "and end by themselves");
            yield return Begin(RocketBoots.Name, Middle, Right); Aim = Vec2.up; Button = 1; yield return 5; Button = 0; yield return 16; TestArena.Do(() => Crowd.Put(Form(Foe)!, Place + At(0, -2.9), Vec2.zero)); yield return 10; Check(!Foe.IsAlive, "the flame burns whoever is below"); yield return 100;

            yield return Begin(SmartMissiles.Name, Left, Right);
            Aim = Vec2.NormalizedSafe(FoeAt - Place); Button = 1; yield return 62; var aiming = One<SmartMissiles>(); int marks = aiming != null ? aiming.Marks.Count : -1; yield return Photo("s05-marks"); Button = 0; yield return 12; yield return Photo("s06-missiles");
            Check(marks == 3, $"three marks after a second ({marks})"); yield return 60; Check(!Foe.IsAlive, "the missiles find their way"); yield return 100;
            yield return Begin(SmartMissiles.Name, Left, Away); yield return Press(At(-1, 0.3), 12); yield return 200; Check(Count<Shell>() == 0 && Foe.IsAlive, "without a mark they just fly off");

            yield return Begin(RocketFist.Name, Left, Middle);
            was = FoeAt; yield return Press(FoeAt - Place + At(0, 0.6), 12); yield return WaitFor(() => One<FlyingFist>() is { Holds: true }, 60); yield return 4; yield return Photo("s07-fist"); yield return 60;
            Check(!Foe.IsAlive || F(FoeAt.x - was.x) > 6f, $"the fist takes them along ({F(FoeAt.x - was.x):0.0})"); Check(Count<FlyingFist>() == 0, "and is gone afterwards"); yield return 60;
        }

        internal static IEnumerator Stark2()
        {
            yield return Begin(Unibeam.Name, Left, Right);
            Aim = Vec2.NormalizedSafe(FoeAt - Place); Button = 1; yield return 40; yield return Photo("s08-unibeam-charge"); yield return 20; Button = 0; yield return 6; yield return Photo("s09-unibeam"); yield return 20;
            Check(!Foe.IsAlive, "the beam burns them"); yield return 60; Check(Count<Beam>() == 0 && IsSlime(Me), "and goes out"); yield return 60;
            yield return Begin(Unibeam.Name, Left, Away); yield return Press(FoeAt - Place, 70); yield return 40; Check(Foe.IsAlive, "a platform stops it"); yield return 60;

            yield return Begin(WristLaser.Name, Middle, Middle + At(-5, 0));
            yield return Press(At(1, 0.2), 14); yield return 10; yield return Photo("s10-laser1"); yield return 8; yield return Photo("s11-laser2"); yield return 25; Check(!Foe.IsAlive, "the laser cuts behind me, too"); yield return 60; Check(IsSlime(Me) && Count<Beam>() == 0, "one time around, then it's over"); yield return 60;

            yield return Begin(NanoBlade.Name, Middle, Middle + At(4.2, 0));
            yield return Press(At(1, 0), 4); yield return 1; yield return Photo("s12-blade"); yield return 20; Check(!Foe.IsAlive, "a slash cuts"); yield return 100;
            yield return Begin(NanoBlade.Name, Middle, Away); Spawner.Place("Grenade", Middle + At(3, 0.6)); yield return 5; Aim = Vec2.right; Button = 1; yield return 4; NanoBlade? blade = One<NanoBlade>(); int back = 0, slashes = 0; for (int i = 0; i < 60; i++) { Button = i / 5 % 2; yield return 1; if (blade != null && blade.gameObject.activeInHierarchy) { back = blade.Returned; slashes = Mathf.Max(slashes, blade.Slashes); } } Button = 0;
            Check(back > 0, $"it sends things back ({back})"); Check(slashes == 3, $"three slashes at most ({slashes})"); yield return 100;

            yield return Begin(NanoWall.Name, Middle, Right);
            yield return Press(At(1, 0), 6); yield return 14; yield return Photo("s13-wall"); Wall? wall = One<Wall>(); Check(wall != null, "there's a wall");
            Vec2 middle = Middle + At(2.7, 0); TestArena.Do(() => Shell.Fire("Test", "bomb", middle + At(7, 0.4), At(-40, 0), Fix.Zero, (Fix)0.4, Fix.One, Foe.Id, Fix.One, Fix.One, null)); yield return 40; Check(wall != null && wall.Hits > 0 && Me.IsAlive, "it sends a shot back");
            yield return Begin(NanoWall.Name, Middle, Near + At(2, 0)); Vec2 was = FoeAt; TestArena.NoCooldowns = false; yield return Press(At(1, 0), 6); yield return 20; yield return Tap(); yield return 6; yield return Photo("s14-wall-flies"); yield return 30; TestArena.NoCooldowns = true; Check(F(FoeAt.x - was.x) > 3f || !Foe.IsAlive, $"press again and it rams them ({F(FoeAt.x - was.x):0.0})"); yield return 40; Check(Count<Wall>() == 0, "and falls apart");

            yield return Begin(ArcReactor.Name, Middle, Near + At(1, 0));
            TestArena.NoCooldowns = false; yield return Press(At(1, -0.6), 5); yield return WaitFor(() => Count<Reactor>() > 0, 60); yield return 25; yield return Photo("s15-reactor"); Check(One<Reactor>() is { Powers: true }, "close to it I get power"); bool dazed = false; for (int i = 0; i < 60; i++) { yield return 1; dazed |= Count<Dazed>() > 0; if (Count<Dazed>() > 0 && i % 9 == 0) yield return Photo("s16-zapped"); } Check(dazed && Foe.IsAlive, "it zaps them without killing");
            yield return Tap(); yield return 18; yield return Photo("s17-reactor-boom"); yield return 30; Check(Count<Reactor>() == 0, "press again and it blows up"); TestArena.NoCooldowns = true; yield return 100;

            yield return Begin(EMP.Name, Middle, Right, "Hulk Smash");
            Dummy.UseAbility(); yield return 30; bool before = IsSlime(Foe); TestArena.Do(() => StuckOn(Foe.Id)); TestArena.NoCooldowns = false; Button = 1; yield return 24; yield return Photo("s18-emp"); Button = 0; yield return 16;
            Check(IsSlime(Foe), $"the EMP throws them out of their ability (before: slime {before})"); Fix[] ready = Recall.Timers(Slime(Foe)!); Check(ready.Take(3).Select((t, i) => Slime(Foe)!.abilities[i].GetCooldown() - t).All(left => left > (Fix)1.5), "and nothing is ready for a while"); Check(Count<StuckCharge>() == 0, "their machines die"); TestArena.NoCooldowns = true; yield return 60;
        }

        private static void StuckOn(int owner)
        {
            var ground = Object.FindObjectsOfType<StickyRoundedRectangle>().OrderBy(g => F(Vec2.Distance(g.GetClosestPoint(Middle), Middle))).First();
            StuckCharge.Stick(ground.GetClosestPoint(Middle + At(-4, 0)), ground.GetComponent<FixTransform>(), -1, Fix.One, owner, 0);
        }

        internal static IEnumerator Army1()
        {
            yield return Begin(Tank.Name, Left, Right);
            yield return Press(At(1, 0.05), 5); yield return 20; yield return Photo("m01-tank"); Vec2 was = Place; Walk = 1; yield return 30; yield return Photo("m02-tank-drives"); Walk = 0; Check(F(Place.x - was.x) > 3f, $"it drives ({F(Place.x - was.x):0.0})");
            Aim = Vec2.NormalizedSafe(FoeAt - Place + At(0, 0.4)); yield return 3; Button = 1; yield return 3; Button = 0; yield return Photo("m03-tank-shoots"); yield return 40; Check(!Foe.IsAlive, "the shell gets them"); yield return WaitFor(() => IsSlime(Me), 200); Check(Me.IsAlive && IsSlime(Me), "then I'm a slime again"); yield return 60;
            yield return Begin(Tank.Name, Left, Middle); yield return Press(At(1, 0), 5); yield return 15; Walk = 1; yield return 70; Walk = 0; Check(!Foe.IsAlive, "it runs people over"); yield return 60;
            yield return Begin(Tank.Name, Left, Right); yield return Press(At(1, 0), 5); yield return 15; Kill(Me); yield return 3; yield return Photo("m04-tank-hit"); yield return 40; Check(Me.IsAlive && IsSlime(Me), "its armor takes one hit"); yield return 40;

            yield return Begin(StickyCharge.Name, Left, Right);
            yield return Press(At(1, 0.35), 5); yield return WaitFor(() => Count<StuckCharge>() > 0, 100); yield return 48; yield return Photo("m05-charge"); Check(Count<StuckCharge>() == 1, "it sticks"); yield return Tap(); yield return 4; yield return Photo("m06-charge-boom"); yield return 10; Check(Count<StuckCharge>() == 0, "press again and it goes off"); yield return 60;
            yield return Begin(StickyCharge.Name, Middle, Right); yield return Press(FoeAt - Place + At(0, 1.2), 5); yield return WaitFor(() => Count<StuckCharge>() > 0, 100); yield return 32; int on = One<StuckCharge>() is { } c ? c.Carrier : -9; Check(on == Foe.Id, $"it sticks to people ({on})"); yield return Tap(); yield return 20; Check(!Foe.IsAlive, "and takes them with it"); yield return 100;

            yield return Begin(Sniper.Name, Left, Right);
            Aim = Vec2.NormalizedSafe(FoeAt - Place); Button = 1; yield return 45; yield return Photo("m07-sniper-aims"); yield return 20; Button = 0; yield return 3; yield return Photo("m08-sniper"); yield return 10; Check(!Foe.IsAlive, "one shot"); yield return 60; Check(Count<SniperShot>() == 0 && IsSlime(Me), "and it's over"); yield return 60;

            yield return Begin(Airstrike.Name, Middle, At(10.9, -3));
            yield return Press(At(1, 0.12), 5); yield return WaitFor(() => Count<AirRaid>() > 0, 100); yield return 40; yield return Photo("m09-flare"); yield return 36; yield return Photo("m10-plane"); yield return 16; yield return Photo("m11-bombs"); yield return 50; Check(!Foe.IsAlive, "the bombs get them"); yield return 150; Check(Count<AirRaid>() == 0 && Count<Shell>() == 0, "nothing stays behind"); yield return 60;
        }

        private static List<string> Told => (List<string>)HarmonyLib.AccessTools.Field(HarmonyLib.AccessTools.TypeByName("GameImprovements.Extras.Feed"), "Told").GetValue(null);

        /// <summary>Shoving somebody into the water is a kill, falling in by yourself isn't anybody's.</summary>
        internal static IEnumerator Shoves()
        {
            foreach (string name in new[] { "Gust", RocketFist.Name, "Charged Card" })
            {
                yield return Begin(name, At(name == "Gust" ? 10.5 : 6, -3), At(13, -3)); Told.Clear();
                yield return Press(FoeAt - Place + At(0, name == "Gust" ? 0 : 0.2), name == "Charged Card" ? 90 : 8);
                yield return 12; yield return Photo("p-" + name.Replace(" ", ""));
                yield return WaitFor(() => !Foe.IsAlive, 260); yield return 4; yield return Photo("p-" + name.Replace(" ", "") + "-told"); string last = Told.LastOrDefault() ?? "nothing";
                Check(!Foe.IsAlive && last.StartsWith($"P{Me.Id} [") && last.Contains($"P{Foe.Id}"), $"{name}: {last}"); yield return 100;
            }
            // By their own doing, while I only use something harmless.
            yield return Begin("Smoke", Middle, At(11, -3)); Told.Clear(); yield return Press(At(-1, 0.4), 6);
            yield return 60; TestArena.Do(() => Crowd.Put(Form(Foe)!, At(33, 6), Vec2.zero)); yield return WaitFor(() => !Foe.IsAlive, 400); yield return 4;
            Check(!Foe.IsAlive && Told.LastOrDefault()?.StartsWith("[water]") == true, "falling in alone: " + (Told.LastOrDefault() ?? "nothing")); yield return 100;
        }

        internal static IEnumerator Army2()
        {
            yield return Begin(Shotgun.Name, Middle, Middle + At(4.4, 0));
            yield return Press(At(1, 0), 6); yield return 1; yield return Photo("m12-shotgun"); yield return 12; Check(!Foe.IsAlive, "deadly from close by"); yield return 100;
            yield return Begin(Shotgun.Name, Middle, Right); Vec2 was = FoeAt, me = Place; yield return Press(FoeAt - Place, 6); yield return 40; Check(Foe.IsAlive && F(FoeAt.x - was.x) > 1.5f, $"further away it pushes ({F(FoeAt.x - was.x):0.0})"); Check(F(me.x - Place.x) > 1.5f, $"and it kicks ({F(me.x - Place.x):0.0})");

            yield return Begin(Flamethrower.Name, Middle, Middle + At(6, 0));
            Aim = Vec2.NormalizedSafe(At(1, -0.12)); Button = 1; yield return 30; yield return Photo("m13-flames"); yield return 30; int fires = Count<Embers>(); yield return Photo("m14-embers"); Button = 0; Check(!Foe.IsAlive, "fire burns them"); Check(fires > 0, $"the ground burns ({fires})"); yield return 160; Check(Count<Embers>() == 0 && IsSlime(Me) && Me.IsAlive, "and goes out"); yield return 40;

            yield return Begin(Mortar.Name, Left, At(9.5, 4)); // on the roof, open sky above
            Aim = Vec2.right; Button = 1; yield return 24; yield return Photo("m15-mortar-aims"); Button = 1; for (int i = 0; i < 80; i++) { if (One<Mortar>() is { } tube && F(tube.Target) >= F(FoeAt.x) + 0.5f) break; yield return 1; } Button = 0; yield return 5; yield return Photo("m16-mortar"); yield return 58; yield return Photo("m17-mortar-lands"); yield return 30; Check(!Foe.IsAlive, "the shell lands where the mark was"); yield return 100;

            yield return Begin(Tripwire.Name, Middle, Right);
            yield return Press(At(1, -0.16), 5); yield return 55; Wire? wire = One<Wire>(); yield return Photo("m18-wire"); Check(wire is { Armed: true }, "the wire is up"); Vec2 step = wire != null ? wire.A * (Fix)0.05 + wire.B * (Fix)0.95 : Middle; TestArena.Do(() => Crowd.Put(Form(Me)!, Left, Vec2.zero)); yield return 12; TestArena.Do(() => Crowd.Put(Form(Foe)!, step + At(0, 0.8), Vec2.zero)); yield return 12; Check(!Foe.IsAlive && Count<Wire>() == 0, "whoever touches it blows up"); Check(Me.IsAlive, "but not me"); yield return 100;

            foreach (Supply _ in new[] { Supply.Armor, Supply.Ready, Supply.Missiles })
            {
                yield return Begin(SupplyDrop.Name, Middle, Right); yield return Press(At(-1, 0.1), 12); yield return 30; if (_ == Supply.Armor) yield return Photo("m19-crate"); yield return WaitFor(() => One<Crate>() is { Landed: true }, 300); yield return 6; if (_ == Supply.Armor) yield return Photo("m20-crate-lands");
                Crate? crate = One<Crate>(); if (crate == null) { Check(false, "a crate comes down"); continue; } Vec2 at = crate.GetComponent<FixTransform>().position; TestArena.Do(() => Crowd.Put(Form(Me)!, at + At(0.5, 0.6), Vec2.zero)); yield return 8; yield return Photo("m21-found-" + Crate.LastInside); Say($"  inside: {Crate.LastInside}"); Check(Count<Crate>() == 0 && Crate.LastInside != null, "touch it and it opens"); yield return 90;
            }

            yield return Begin(Flashbang.Name, Middle, Right, "Hulk Smash");
            Dummy.UseAbility(); yield return 30; yield return Press(FoeAt - Place + At(-3, 2.5), 5); yield return 30; bool seen = false; for (int i = 0; i < 40; i++) { yield return 1; if (seen || Count<Dazed>() == 0) continue; seen = true; yield return Photo("m22-flash"); yield return 12; yield return Photo("m23-dazed"); }
            Check(seen, "the flash gets whoever sees it"); Check(IsSlime(Foe) && Foe.IsAlive, "they drop out of their ability"); yield return 100; Check(Free(Foe) && Free(Me), "and can move again afterwards"); yield return 40;
        }

        /// <summary>Every new weapon with Time Stop, a black hole, a dying owner and the Duplicator around it. Only errors count.</summary>
        internal static IEnumerator Mess()
        {
            string[] all = { SuitUp.Name, RocketBoots.Name, SmartMissiles.Name, RocketFist.Name, Unibeam.Name, WristLaser.Name, NanoBlade.Name, NanoWall.Name, ArcReactor.Name, EMP.Name, Tank.Name, StickyCharge.Name, Sniper.Name, Airstrike.Name, Shotgun.Name, Flamethrower.Name, Mortar.Name, Tripwire.Name, SupplyDrop.Name, Flashbang.Name };
            foreach (string name in all)
            {
                yield return Begin(name, Middle, Near, "Time stop"); Aim = Vec2.NormalizedSafe(At(1, 0.2)); Button = 1; yield return 20; Dummy.UseAbility(); yield return 45; Button = 0; yield return 60;
                yield return Begin(name, Middle, Near, "Black hole"); Spawner.Place("Grenade", Middle + At(4, 2)); Aim = Vec2.NormalizedSafe(At(1, 0.4)); Button = 1; yield return 75; Button = 0; Dummy.UseAbility(); yield return 10; yield return Tap(); yield return 30;
                yield return Begin(name, Middle, Near); Button = 1; yield return 14; Kill(Me); yield return 2; Kill(Me); yield return 30; Button = 0; yield return 30;
                Say($"  {name}: alive {Me.IsAlive}, foe free {Slime(Foe) == null || !Foe.IsAlive || Free(Foe) || !IsSlime(Foe)}");
            }
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 600;
            Say($"  left over: {string.Join(", ", Object.FindObjectsOfType<Device>().Where(d => !d.IsDestroyed).Select(d => d.GetType().Name))}");
        }
    }
}
