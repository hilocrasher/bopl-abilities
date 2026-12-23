using System.Collections;
using System.Linq;
using BoplAbilities.Abilities;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    internal static class BatonScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), OverWater = At(33, 0);

        private static Batons? Now => Object.FindObjectsOfType<Batons>().FirstOrDefault(s => !s.IsDestroyed);
        private static Vec2 Place => Form(Me)!.position;
        private static float F(Fix x) => (float)x;

        /// <summary>One press of the button: the dash goes by itself.</summary>
        private static IEnumerator Dash(Vec2 aim)
        {
            Aim = Vec2.NormalizedSafe(aim); Button = 1; yield return 2; Button = 0;
        }

        internal static IEnumerator Looks()
        {
            MyAbility = Batons.Name;
            Time.captureDeltaTime = 1f / 60f;
            yield return Stage(Left, Away);
            Aim = Vec2.right; Button = 1; yield return 3; yield return Photo("b10-windup");
            yield return 4; yield return Photo("b11-dash");
            for (int i = 0; i < 6; i++) { yield return 2; yield return Photo($"b12-swing{i}"); }
            Button = 0; yield return 3; yield return Photo("b13-after"); yield return 30; yield return Photo("b14-slime");
            yield return Stage(Right, Away);
            Aim = Vec2.NormalizedSafe(At(-1, 0.5)); Button = 1; yield return 14; yield return Photo("b15-left-up"); Button = 0; yield return 60;
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Table()
        {
            MyAbility = Batons.Name;
            Say("-- batons basics");
            yield return Stage(Left, Away);
            Vec2 from = Place;
            yield return Dash(Vec2.right); Fix far = Fix.Zero; int ticks = 2; int strikes = 0;
            while ((Now != null || ticks < 4) && ticks < 200) { far = Fix.Max(far, Place.x - from.x); strikes = Mathf.Max(strikes, Count<Strike>()); ticks++; yield return 1; }
            Check(IsSlime(Me) && Me.IsAlive && far > (Fix)9L && far < (Fix)16L, $"dashes forward along the platform ({F(far):0.0} in {ticks / 60f:0.00} s)");
            Check(strikes == 3 && Count<Strike>() == 0, "one swing, and nothing deadly stays behind");

            yield return Stage(Left, At(-3, -3));
            yield return Dash(Vec2.right); yield return 30;
            Check(!Foe.IsAlive && Me.IsAlive, "the swing kills an enemy in front");
            foreach (double gap in new[] { 3.0, 4.5, 6.0, 7.5 })
            {
                yield return Stage(Left, At(-12 + gap, -3)); yield return Dash(Vec2.right); yield return 30;
                Check(!Foe.IsAlive, $"it also kills at {gap} away");
            }
            yield return Stage(Left, At(-15.5, -3));
            yield return Dash(Vec2.right); yield return 30;
            Check(Foe.IsAlive, "an enemy behind me is safe");
            yield return Stage(Left, At(8, -3));
            yield return Dash(Vec2.right); yield return 30;
            Check(Foe.IsAlive, $"an enemy out of reach is safe (I'm at {F(Place.x):0.0})");

            yield return Stage(Left, Away);
            from = Place;
            yield return Dash(Vec2.up); yield return 16;
            Check(Place.y > from.y + (Fix)2L, $"dashing up works ({F(Place.y - from.y):0.0})");
            yield return 80;
            yield return Stage(Left, Away); from = Place;
            yield return Dash(At(1, -1)); yield return 16;
            Check(Me.IsAlive && Place.x > from.x + (Fix)6L, $"aiming into the floor slides along it ({F(Place.x - from.x):0.0})");
            yield return Stage(Left, Away); from = Place;
            yield return Dash(Vec2.down); yield return 40;
            Check(Me.IsAlive && IsSlime(Me), "aiming straight down does no harm");

            TestArena.NoCooldowns = false;
            yield return Stage(Left, Away); yield return 200;
            yield return Dash(Vec2.right); yield return 60;
            yield return Dash(Vec2.right); yield return 5;
            Check(Now == null, "can't dash again during the cooldown"); yield return 150;
            yield return Dash(Vec2.left); yield return 5; Check(Now != null, "can dash again after 3 seconds");
            TestArena.NoCooldowns = true; yield return 60;

            Say("-- batons table");
            yield return Stage(Left, Away);
            Spawner.Place("Smoke", At(2, -1)); yield return 20;
            yield return Dash(Vec2.right); yield return 14; bool lit = Me.IsAlive; yield return 90;
            Check(Count<FlammableSmoke>() == 0, $"the swing lights smoke (alive at first {lit}, after {Me.IsAlive})");

            yield return Stage(Left, Middle, "Blink gun");
            Dummy.UseAbility();
            yield return WaitFor(() => { return Form(Foe) != null && !IsSlime(Foe); }, 60); yield return 24;
            Aim = Vec2.up; Button = 1; yield return WaitFor(() => Now == null && !IsSlime(Me), 60); bool vanished = Now == null && !IsSlime(Me); Button = 0;
            yield return WaitFor(() => IsSlime(Me), 200);
            Say($"  vanished mid-dash {vanished}, alive {Me.IsAlive}, strikes {Count<Strike>()}");
            Check(Me.IsAlive && IsSlime(Me) && Count<Strike>() == 0, "Blink Gun: I'm a normal slime afterwards");
            yield return Stage(Left, Away);
            yield return Dash(Vec2.right); yield return 9; Batons used = Now!;
            var tunnel = FixTransform.InstantiateFixed(Resources.FindObjectsOfTypeAll<QuantumTunnel>().First(q => !q.gameObject.scene.IsValid()), Place);
            tunnel.Init(used.gameObject, (Fix)0.5, null, true); yield return 2;
            Check(Count<Strike>() == 0 && !IsSlime(Me), "blinked mid-swing: the swing stops at once");
            yield return WaitFor(() => IsSlime(Me), 200); Check(IsSlime(Me) && Me.IsAlive, "and I come back as a slime");

            yield return Stage(Left, Away);
            Spawner.Place("Black hole", At(-1, -1)); yield return 2;
            yield return Dash(Vec2.right); yield return 40;
            Check(!Me.IsAlive, "a black hole kills me on contact"); yield return 100;

            Fix straight = Fix.Zero;
            foreach (string what in new[] { "", "White hole", "Gust" })
            {
                yield return Stage(At(-0.4, 24), what == "Gust" ? At(5, 14) : Left, "Gust", pin: At(-0.4, 24));
                if (what == "White hole") { Spawner.Place(what, At(5, 21)); yield return 2; }
                if (what == "Gust") Dummy.UseAbility();
                yield return WaitFor(() => what != "Gust" || Object.FindObjectsOfType<Shockwave>().Any(), 60);
                Pin = null; yield return Dash(Vec2.right); yield return 20;
                Fix up = Place.y - (Fix)24L;
                if (what == "") straight = up; else Check(Me.IsAlive && Fix.Abs(up - straight) > (Fix)0.4, $"{what} knocks me off course ({F(up - straight):0.0})");
                yield return 60;
            }

            yield return Stage(Left, At(-2, -3));
            Dummy.Holding = true; yield return 20; Fix was = Form(Foe)!.position.x;
            yield return Dash(Vec2.right); yield return 14;
            Check(Me.IsAlive && Foe.IsAlive && Form(Foe) != null && Form(Foe)!.position.x > was + (Fix)2L, $"Rock is knocked away, not killed ({(Form(Foe) == null ? 0 : F(Form(Foe)!.position.x - was)):0.0}, me alive {Me.IsAlive})"); Dummy.Holding = false;
            yield return 60;

            yield return Stage(Left, At(-2, -3), Shield.Name);
            Dummy.Holding = true; yield return 10; was = Form(Foe)!.position.x;
            yield return Dash(Vec2.right); yield return 14;
            Check(Me.IsAlive && Foe.IsAlive && Form(Foe)!.position.x > was + (Fix)2L, $"a Shield is knocked away, not killed ({F(Form(Foe)!.position.x - was):0.0}, me alive {Me.IsAlive})"); Dummy.Holding = false;
            yield return 90;

            yield return Stage(Left, At(-3, -3));
            Button = 2; yield return WaitFor(GameTime.IsTimeStopped, 800); Button = 0;
            yield return WaitFor(() => IsSlime(Me), 90); yield return 10; from = Place;
            yield return Dash(Vec2.right); yield return 30;
            Check(GameTime.IsTimeStopped() && Place.x > from.x + (Fix)5L && !Foe.IsAlive, $"I can dash and kill while I'm the one who stopped time ({F(Place.x - from.x):0.0}, foe alive {Foe.IsAlive})");
            yield return Stage(Left, Away, "Time stop");
            Dummy.UseAbility(); yield return 480;
            yield return WaitFor(GameTime.IsTimeStopped, 700); yield return 5; from = Place;
            yield return Dash(Vec2.right); yield return 30;
            Check(GameTime.IsTimeStopped() && Vec2.Magnitude(Place - from) < (Fix)0.5, $"frozen, I can't dash (stopped {GameTime.IsTimeStopped()}, moved {F(Vec2.Magnitude(Place - from)):0.0}, dashing {Now != null})");
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 30;

            foreach (string gun in new[] { "Growth ray", "Shrink ray" })
            {
                yield return Stage(Left, Middle, gun);
                Dummy.UseAbility(); yield return 90; Slimes.Respawn(Foe, Away); yield return 30; from = Place;
                yield return Dash(Vec2.right); yield return 10; Strike? s = Object.FindObjectsOfType<Strike>().FirstOrDefault();
                Fix size = s == null ? Fix.Zero : s.GetComponent<DPhysicsBox>().Scale; yield return 8;
                Check(size == Me.Scale && Me.Scale != Fix.One, $"{gun}: dash and swing scale with me ({F(size):0.00}, went {F(Place.x - from.x):0.0})"); yield return 40;
            }

            yield return Stage(Left, At(-4, -3), "Magnet gun");
            Dummy.Holding = true; yield return 40; Vec2 before = Place;
            yield return Dash(Vec2.up); yield return 60;
            Say($"  magnet: slime {IsSlime(Me)}, alive {Me.IsAlive}, strikes {Count<Strike>()}, held {Object.FindObjectsOfType<MagnetGun>().Any()}");
            Check(Now == null && Count<Strike>() == 0, "Magnet Gun ends the dash"); Dummy.Holding = false; yield return 90;

            foreach (string name in new[] { "Grenade", "Mine", "Missile" })
            {
                yield return Stage(Left, Away);
                Spawner.Place(name, At(-1, name == "Missile" ? -1 : -3)); yield return name == "Mine" ? 125 : 8;
                FixTransform thing = name == "Grenade" ? Find<Grenade>().GetComponent<FixTransform>() : name == "Mine" ? Find<Mine>().GetComponent<FixTransform>() : Find<Missile>().GetComponent<FixTransform>();
                yield return Dash(thing.position - Place); yield return 45;
                Check(thing == null || thing.IsDestroyed || !thing.gameObject.activeInHierarchy, $"{name}: the swing sets it off (me alive {Me.IsAlive})"); yield return 60;
            }

            yield return Stage(Left, Away);
            Spawner.Place("Tesla coil", At(-2, -3)); Spawner.Place("Tesla coil", At(-2, 6)); yield return 120;
            yield return Dash(At(1, 0.1)); yield return 30;
            Check(!Me.IsAlive, "a Tesla line kills me"); yield return 120;

            yield return Stage(OverWater, Away, pin: OverWater); Pin = null;
            yield return Dash(Vec2.down); yield return 40; Check(!Me.IsAlive, "water kills me"); yield return 120;

            Say("-- batons more");
            yield return Stage(Left, At(-3, -3), Repulsor.Name);
            Dummy.UseAbility(); yield return 12; Aim = Vec2.up; Button = 1; yield return 40; Button = 0;
            Check(!Me.IsAlive, "a blast kills me during the dash or before"); yield return 110;
            yield return Stage(Left, Away);
            StickyRoundedRectangle ground = Body(Me)!.GetComponent<PlayerPhysics>().getAttachedGround();
            Aim = Vec2.right; Button = 1; yield return 3; TestArena.Do(() => ground.gameObject.SetActive(false)); yield return 8; Button = 0;
            Check(Me.IsAlive, "the platform vanishing during the wind-up is fine"); TestArena.Do(() => ground.gameObject.SetActive(true)); yield return 60;
        }
    }
}
