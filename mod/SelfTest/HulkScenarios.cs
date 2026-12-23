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
    internal static class HulkScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), OverWater = At(33, 0);

        private static Hulk? Now => Object.FindObjectsOfType<Hulk>().FirstOrDefault(s => !s.IsDestroyed);
        private static Vec2 Place => Form(Me)!.position;
        private static float F(Fix x) => (float)x;
        private static int squashes;

        [HarmonyPatch(typeof(SquashView), nameof(SquashView.Show))]
        internal static class NoteSquash { private static void Prefix() => squashes++; }

        /// <summary>Turns into the Hulk and lets go of the button.</summary>
        private static IEnumerator Change(int wait = 8)
        {
            Walk = 0; Button = 1; yield return wait; Button = 0; yield return 2;
        }

        private static IEnumerator Smash() { Button = 1; yield return 3; Button = 0; }

        private static void Push(Player who, Vec2 speed) => TestArena.Do(() => { if (Body(who) is { } b) b.externalVelocity += speed; });
        private static Fix PlatformHeight(Vec2 near) => Object.FindObjectsOfType<StickyRoundedRectangle>().Select(g => g.GetComponent<FixTransform>()).OrderBy(g => F(Vec2.SqrMagnitude(g.position - near))).First().position.y;

        internal static IEnumerator Looks()
        {
            MyAbility = Hulk.Name;
            Time.captureDeltaTime = 1f / 60f;
            yield return Stage(Middle, Right);
            Walk = 0; Button = 1; yield return 5; yield return Photo("h10-appear"); Button = 0; yield return 30; yield return Photo("h11-idle");
            Walk = 1; yield return 14; yield return Photo("h12-walk"); yield return 8; yield return Photo("h13-walk2"); yield return WaitFor(() => !Foe.IsAlive, 60); yield return 3; yield return Photo("h14-squash"); yield return 8; yield return Photo("h15-squash2");
            Walk = -1; yield return 20; Walk = 0; Button = 1; yield return 9; yield return Photo("h16-windup"); yield return 5; yield return Photo("h17-pound"); Button = 0; yield return 5; yield return Photo("h18-pound2"); yield return 25;
            Jump = true; yield return 12; Jump = false; yield return Photo("h19-jump"); Button = 1; yield return 4; yield return Photo("h20-dive"); Button = 0; yield return 60;
            yield return WaitFor(() => Now != null && Now.TimeLeft < (Fix)0.62, 300); yield return 7; yield return Photo("h21-ending"); yield return 60; yield return Photo("h22-slime");
            yield return Stage(Left, Away); yield return Change(20); yield return 10; yield return Photo("h23-lowroof");
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Basics()
        {
            MyAbility = Hulk.Name;
            Say("-- hulk basics");
            yield return Stage(Middle, Away);
            Vec2 from = Place; yield return Change();
            Check(Now != null && Mathf.Abs(F(Place.y - from.y) - 1.34f) < 0.15f && Fix.Abs(Place.x - from.x) < (Fix)0.05, $"I turn into the Hulk, standing on the platform ({F(Place.y - from.y):0.00} higher, {F(Place.x - from.x):0.00} sideways)");
            Fix x = Place.x; Walk = -1; yield return 40; Fix went = x - Place.x; Check(went > (Fix)5L && went < (Fix)9L, $"walks slowly ({F(went):0.0} in 40 ticks, a slime does about 12)"); Walk = 1; yield return 25; Walk = 0; yield return 10;
            Fix y = Place.y, top = y; Jump = true; for (int i = 0; i < 60; i++) { yield return 1; if (Place.y > top) top = Place.y; } Jump = false;
            Check(top - y > (Fix)1.5 && top - y < (Fix)7L && Now!.OnGround, $"low jump ({F(top - y):0.0} high)");
            Button = 2; yield return 10; Check(Now != null, "no other abilities while I'm the Hulk"); Button = 0;
            yield return WaitFor(() => Now!.TimeLeft < (Fix)0.04, 260); Fix lastX = Place.x; yield return WaitFor(() => Now == null, 20); yield return 1; Fix slip = Place.x - lastX; bool grounded = Body(Me)!.GetComponent<PlayerPhysics>().IsGrounded(); yield return 10;
            Check(IsSlime(Me) && Me.IsAlive && grounded && Fix.Abs(slip) < (Fix)0.05 && Mathf.Abs(F(Place.y - from.y)) < 0.1f, $"then I'm a slime on the platform again ({F(slip):0.00} sideways, {F(Place.y - from.y):0.00} up, grounded {grounded})");
            yield return Stage(Middle, Away); Walk = 0; Button = 1; yield return 1; int ticks = 0; while (Now != null && ticks < 400) { yield return 1; ticks++; } Button = 0;
            Check(ticks > 294 && ticks < 304, $"it lasts 5 seconds ({ticks} ticks)");
            yield return Stage(Middle, Away); yield return Change(); for (int i = 0; i < 20; i++) yield return 1; Slime(Me); yield return WaitFor(() => Now!.TimeLeft < (Fix)0.15, 300); Jump = true; yield return 14; Jump = false; bool air = IsSlime(Me); yield return 70;
            Check(air && Me.IsAlive && IsSlime(Me) && Mathf.Abs(F(Place.y - from.y)) < 0.1f, "turning back in the air works too");

            squashes = 0;
            yield return Stage(Middle, At(5, -3)); yield return Change(); Walk = 1; yield return WaitFor(() => !Foe.IsAlive, 60); Check(!Foe.IsAlive && Me.IsAlive && Now != null && squashes == 1, $"walking into an enemy smashes them ({squashes} squash)"); Walk = 0; yield return 60;
            yield return Stage(Middle, At(6, -3)); yield return Change(); Push(Foe, At(-60, 0)); yield return 40; Check(!Foe.IsAlive && Me.IsAlive, "an enemy who slides into me is smashed"); yield return 60;
            yield return Stage(Middle, At(6, -3)); yield return Change(); TestArena.Do(() => Slimes.Respawn(Foe, Place + At(0.5, 5))); yield return 160; Check(!Foe.IsAlive && Me.IsAlive, "an enemy who lands on me is smashed"); yield return 60;

            yield return Stage(Middle, At(4.5, -3)); yield return Change(20); Fix platform = PlatformHeight(At(-0.4, -7)), foeX = Form(Foe)!.position.x, myX = Place.x, low = platform;
            yield return Smash(); for (int i = 0; i < 45; i++) { yield return 1; low = Fix.Min(low, PlatformHeight(At(-0.4, -7))); }
            Fix pushed = Form(Foe) is { } f ? f.position.x - foeX : Fix.Zero;
            Check(Foe.IsAlive && pushed > (Fix)3L && Fix.Abs(Place.x - myX) < (Fix)0.5, $"pounding pushes enemies ({F(pushed):0.0}), not me ({F(Place.x - myX):0.0})");
            Check(platform - low > (Fix)0.25, $"and shoves the platform down ({F(platform - low):0.0})"); yield return 60;
            yield return Stage(Middle, At(5, -3)); yield return Change(); Jump = true; yield return 14; Jump = false; int pounds = Now!.Pounds; yield return Smash(); yield return 25;
            Check(Now != null && Now.Pounds == pounds + 1 && Now.OnGround, "in the air it dives and pounds when it lands"); yield return 60;

            yield return Stage(Middle, Away); yield return Change(); Loose(Place + At(-7, 0.3), At(60, 5)); yield return 15; Check(!Me.IsAlive, "an arrow kills me, no extra life"); yield return 130;
            Check(Me.IsAlive && IsSlime(Me) && Body(Me)!.GetComponent<PlayerPhysics>().radius < (Fix)0.8, "and I come back as a normal slime");
            TestArena.NoCooldowns = false;
            yield return Stage(Middle, Away); yield return 620; yield return Change(); yield return WaitFor(() => Now == null, 400); yield return 500; Button = 1; yield return 8; Check(IsSlime(Me), "can't use it again during the cooldown"); Button = 0; yield return 105;
            Button = 1; yield return 8; Check(!IsSlime(Me), "can use it again after 10 seconds"); Button = 0; TestArena.NoCooldowns = true; yield return 60;
            yield return Stage(Left, Away); yield return Change(); yield return 40; Check(Me.IsAlive && Now != null, "changing under a low roof doesn't kill me");
            Walk = 1; yield return 60; Walk = 0; Check(Me.IsAlive, "and I can walk out from under it"); yield return 200;
        }

        private static void Loose(Vec2 at, Vec2 speed) => TestArena.Do(() =>
        {
            BoplBody arrow = AccessTools.FieldRefAccess<BowTransform, BoplBody>("Arrow")(GameAssets.Ability("Bow").associatedGameObject.GetComponent<BowTransform>());
            BoplBody made = FixTransform.InstantiateFixed(arrow, at);
            made.StartVelocity = speed;
            made.GetComponent<IPlayerIdHolder>().SetPlayerId(Foe.Id);
        });

        internal static IEnumerator Table()
        {
            MyAbility = Hulk.Name;
            Say("-- hulk table");
            yield return Stage(Middle, Away); Spawner.Place("Smoke", At(-1, -2)); yield return 20; yield return Change(); Check(Me.IsAlive, "smoke alone does nothing");
            TestArena.Do(() => Find<FlammableSmoke>().Ignite()); yield return 40; Check(!Me.IsAlive, "burning smoke kills me"); yield return 120;

            yield return Stage(Middle, Away); yield return Change(); Vec2 was = Place;
            QuantumTunnel tunnel = FixTransform.InstantiateFixed(Resources.FindObjectsOfTypeAll<QuantumTunnel>().First(q => !q.gameObject.scene.IsValid()), Place);
            tunnel.Init(Now!.gameObject, (Fix)0.5, null, true); yield return 5; yield return WaitFor(() => Now != null, 200); yield return 20;
            Check(Me.IsAlive && Now != null, $"Blink Gun: teleported ({F(Vec2.Magnitude(Place - was)):0.0} away), still the Hulk"); yield return 300; Check(Me.IsAlive && IsSlime(Me), "and I turn back normally");

            yield return Stage(Middle, Away); yield return Change(); Spawner.Place("Black hole", Place + At(5, 1)); yield return 60; Check(!Me.IsAlive, "a black hole kills me"); yield return 120;
            Fix[] moved = new Fix[4];
            for (int i = 0; i < 4; i++)
            {
                bool hulk = i % 2 == 0, gust = i < 2;
                yield return Stage(Middle, gust ? At(6.5, -3) : Away, "Gust"); if (hulk) yield return Change(); Walk = 0; Fix x = Place.x;
                if (gust) { Dummy.UseAbility(); yield return WaitFor(() => Object.FindObjectsOfType<Shockwave>().Any(), 60); } else Spawner.Place("White hole", At(4.2, -2.8));
                for (int k = 0; k < 24; k++) { yield return 1; if (Form(Me) != null) { moved[i] = Fix.Abs(Place.x - x); } } yield return 20;
            }
            Check(moved[0] > (Fix)0.3 && moved[0] < moved[1] * (Fix)0.75, $"Gust pushes me about half as far ({F(moved[0]):0.0}, a slime {F(moved[1]):0.0})");
            Check(moved[2] > (Fix)0.1 && moved[2] < moved[3] * (Fix)0.8, $"a white hole pushes me a little ({F(moved[2]):0.0}, a slime {F(moved[3]):0.0})");

            foreach (string round in new[] { "Rock", Shield.Name })
            {
                yield return Stage(At(-3, -3), At(5, -3), round); yield return Change(); if (round == "Rock") { Dummy.Holding = true; yield return 25; Walk = 1; } else Dummy.UseAbility();
                Fix closest = (Fix)99L, after = Fix.Zero; for (int i = 0; i < 60; i++) { yield return 1; if (Form(Foe) == null || Form(Me) == null) break; Fix d = Vec2.Distance(Form(Foe)!.position, Place); closest = Fix.Min(closest, d); after = d; }
                Check(Me.IsAlive && Foe.IsAlive && closest < (Fix)5.6 && after > closest + (Fix)1.5, $"{round}: we both bounce, nobody dies (closest {F(closest):0.0}, then {F(after):0.0})"); Dummy.Holding = false; Walk = 0; yield return 60;
            }

            yield return Stage(Middle, Away, "Time stop"); Dummy.UseAbility(); yield return 480; yield return Change(); yield return WaitFor(GameTime.IsTimeStopped, 280); yield return 10;
            Fix left = Now!.TimeLeft; Walk = 1; was = Place; yield return 120; Check(GameTime.IsTimeStopped() && Now != null && Now.TimeLeft == left && Place == was, $"frozen: my timer pauses ({F(left):0.0} s left)"); Walk = 0;
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 10; Check(Now != null && Now.TimeLeft < left, "and goes on afterwards"); yield return 300;

            foreach (string gun in new[] { "Growth ray", "Shrink ray" })
            {
                bool grow = gun[0] == 'G';
                yield return Stage(Middle, At(6, -3), gun); yield return Change(); Dummy.UseAbility(); yield return 60; Fix size = Now == null ? Fix.Zero : Now.GetComponent<FixTransform>().Scale, time = Now == null ? Fix.Zero : Now.TimeLeft;
                Check(Now != null && Me.IsAlive && (grow ? size > (Fix)1.2 && size <= (Fix)1.7 && time > (Fix)3L : size < (Fix)0.8 && time < (Fix)2.8), $"{gun}: size {F(size):0.00}, {F(time):0.0} s left");
                if (grow) { TestArena.Do(() => Me.Scale = (Fix)3L); yield return 10; size = Now!.GetComponent<FixTransform>().Scale; Check(size == (Fix)1.7 || Mathf.Abs(F(size) - 1.7f) < 0.01f, $"growing stops at the cap ({F(size):0.00})"); TestArena.Do(() => Me.Scale = (Fix)1.5); }
                yield return WaitFor(() => Now == null, 400); yield return 20; Check(IsSlime(Me) && Me.IsAlive && Fix.Abs(Body(Me)!.GetComponent<PlayerPhysics>().radius - (Fix)0.76 * Body(Me)!.fixtrans.Scale) < (Fix)0.03, "and I stand normally afterwards");
            }
            TestArena.Do(() => Me.Scale = Foe.Scale = Fix.One); yield return 2;

            yield return Stage(Middle, At(9, -3), "Magnet gun"); yield return Change(); Dummy.Holding = true; yield return 40; Fix x0 = Place.x; Walk = -1; yield return 30; Fix walked = x0 - Place.x; Walk = 0;
            Check(Now != null && Me.IsAlive && walked > (Fix)0.5 && walked < (Fix)4.5, $"Magnet Gun only slows me ({F(walked):0.0} in 30 ticks, normally about 6)");
            Walk = 1; yield return WaitFor(() => !Foe.IsAlive, 150); Check(!Foe.IsAlive && Me.IsAlive, "and I can walk right into it"); Dummy.Holding = false; Walk = 0; yield return 60;

            foreach (string name in new[] { "Grenade", "Mine", "Missile" })
            {
                yield return Stage(Middle, Away); Spawner.Place(name, At(6, name == "Missile" ? -1 : -3)); yield return name == "Mine" ? 125 : 5; yield return Change(); Walk = 1; yield return WaitFor(() => !Me.IsAlive, 100); Check(!Me.IsAlive, $"{name} kills me"); Walk = 0; yield return 120;
            }
            yield return Stage(Middle, Away); Spawner.Place("Tesla coil", At(3, -3)); Spawner.Place("Tesla coil", At(9, -3)); yield return 60; yield return Change(); Walk = 1; yield return WaitFor(() => !Me.IsAlive, 100); Check(!Me.IsAlive, "a Tesla line kills me"); Walk = 0; yield return 120;
            yield return Stage(OverWater, Away, pin: OverWater); yield return Change(); Pin = null; yield return WaitFor(() => !Me.IsAlive, 120); Check(!Me.IsAlive, "water kills me"); yield return 120;

            Say("-- hulk and my other abilities");
            foreach (string mine in new[] { Repulsor.Name, Batons.Name, HawkeyeBow.Name, Mjolnir.Name })
            {
                bool dead = false;
                for (int i = 0; i < 3 && !dead; i++)
                {
                    yield return mine == Mjolnir.Name ? Stage(At(-4, 14), At(2.8, 14), mine) : Stage(Middle, At(mine == Batons.Name ? 7.5 : 8, -3), mine); yield return Change(20);
                    if (mine == Mjolnir.Name) { Dummy.Holding = true; yield return 55; Dummy.Holding = false; } else Dummy.UseAbility();
                    for (int k = 0; k < 90 && !dead; k++) { yield return 1; dead = !Me.IsAlive; }
                    if (dead) Say($"  {mine}: foe alive {Foe.IsAlive}"); yield return 60;
                }
                Check(dead, $"{mine} kills the Hulk"); yield return 60;
            }
            yield return Stage(Middle, At(6, -3)); TestArena.Do(() => Foe.Scale = (Fix)2.5); yield return 20; yield return Change(); Walk = 1; yield return WaitFor(() => !Foe.IsAlive || !Me.IsAlive, 60); Check(!Foe.IsAlive && Me.IsAlive, "a giant slime is smashed too, instead of eating me"); Walk = 0; TestArena.Do(() => Foe.Scale = Fix.One); yield return 80;
            yield return Stage(At(-3, -3), At(5, -3), Hulk.Name); Dummy.UseAbility(); yield return Change(); Walk = 1; yield return WaitFor(() => !Foe.IsAlive || !Me.IsAlive, 90); yield return 3; Check(!Foe.IsAlive && !Me.IsAlive, "two Hulks smash each other"); Walk = 0; yield return 120;
        }
    }
}
