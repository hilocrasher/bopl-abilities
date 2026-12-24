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
    internal static class BowScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14), OverWater = At(33, 0);
        private static readonly Tip[] Tips = { Tip.Explosive, Tip.Fire, Tip.Gravity };

        private static HawkeyeBow Bow => Slime(Me)!.abilities[0].GetComponent<HawkeyeBow>();
        private static BoplBody? Flying => Object.FindObjectsOfType<TrickArrow>().Select(a => a.GetComponent<BoplBody>()).FirstOrDefault(b => b != null && !b.IsDestroyed);
        private static int FlyingCount => Object.FindObjectsOfType<TrickArrow>().Count(a => a.GetComponent<BoplBody>() is { } b && b != null && !b.IsDestroyed);
        private static GravityWell? Well => Object.FindObjectsOfType<GravityWell>().FirstOrDefault(w => !w.IsDestroyed);
        private static float F(Fix x) => (float)x;

        private static void Load(Tip tip) => AccessTools.Property(typeof(HawkeyeBow), "Next").SetValue(Bow, tip);

        /// <summary>One fully drawn shot. Returns right after the arrow left.</summary>
        internal static IEnumerator Fire(Tip tip, Vec2 aim, int hold = 75)
        {
            Load(tip);
            Aim = Vec2.NormalizedSafe(aim); Button = 1; yield return hold; Button = 0; yield return 2;
        }

        /// <summary>Puts a flying arrow somewhere without the bow.</summary>
        internal static BoplBody Loose(Tip tip, Vec2 at, Vec2 speed)
        {
            BoplBody made = null!;
            var arrows = (BoplBody[])AccessTools.Field(typeof(HawkeyeBow), "Arrows").GetValue(null);
            made = FixTransform.InstantiateFixed(arrows[(int)tip], at);
            made.StartVelocity = speed;
            made.GetComponent<IPlayerIdHolder>().SetPlayerId(Me.Id);
            made.GetComponent<SpriteRenderer>().material = Slime(Me)!.GetPlayerMaterial();
            return made;
        }

        private static void TrailState()
        {
            var circles = DetPhysics.Get().circles;
            Say("  " + string.Join(" ", Object.FindObjectsOfType<FlammableSmoke>().Where(s => !s.IsDestroyed).OrderBy(s => s.transform.position.y).Take(12).Select(s =>
            {
                var c = s.GetComponent<DPhysicsCircle>();
                return $"[{s.transform.position.x:0.0},{s.transform.position.y:0.0} r{F(c.radius):0.0} shot{s.GetComponent<TrailMark>()?.Shot} on{c.enabled} act{DetPhysics.IsActive(c.pp)}]";
            })));
        }

        /// <summary>A platform with an arrow stuck in it gets duplicated: the arrow in the copy is only a leftover too.</summary>
        internal static IEnumerator Copied(Tip kind)
        {
            // One kind of arrow for each run: "bowcopied" for fire, "bowcopied2" for gravity, "bowcopied3" without any arrow, twice.
            foreach (Tip tip in new[] { kind })
            {
                yield return Stage(Left, Away, "Duplicator");
                int wrong = 0; string first = "";
                void Listen(string text, string stack, LogType kind) { if (kind == LogType.Exception) { wrong++; if (first == "") first = text + " " + stack.Split('\n')[0]; } }
                Application.logMessageReceived += Listen;
                Dummy.UseAbility(); yield return 90;
                BoplBody arrow = Loose(tip, At(0, 6), At(0, -30)); yield return WaitFor(() => arrow == null || arrow.IsDestroyed, 90); yield return 5;
                TrickArrow stuck = Object.FindObjectsOfType<TrickArrow>().FirstOrDefault(a => a.transform.parent != null);
                Check(stuck != null, $"{tip} arrow is stuck in {(stuck == null ? "nothing" : stuck.transform.parent.name)}");
                if (stuck == null) { Application.logMessageReceived -= Listen; continue; }
                ShootDuplicator.DuplicateObject(At(0, 20), stuck.transform.parent.gameObject);
                yield return 5; int before = wrong; Vec2 was = Form(Me)!.position; Walk = 1; yield return 60; Walk = 0;
                Check(wrong == 0, $"{tip}: {wrong} errors after duplicating the platform ({wrong - before} in the second after) {first}");
                Check(Vec2.Distance(was, Form(Me)!.position) > (Fix)2L, $"{tip}: the game goes on, I walked {F(Vec2.Distance(was, Form(Me)!.position)):0.0}");
                Application.logMessageReceived -= Listen;
            }
        }

        internal static IEnumerator CopiedBare()
        {
            int wrong = 0;
            void Listen(string text, string stack, LogType kind) { if (kind == LogType.Exception) wrong++; }
            Application.logMessageReceived += Listen;
            for (int i = 1; i <= 2; i++)
            {
                yield return Stage(Left, Away, "Duplicator"); wrong = 0;
                ShootDuplicator.DuplicateObject(At(0, 20), Slime(Me)!.GetComponent<PlayerPhysics>().getAttachedGround().gameObject); yield return 30;
                Say($"  no arrow at all, copy {i}: {wrong} errors");
            }
            Application.logMessageReceived -= Listen;
        }

        internal static IEnumerator Drift()
        {
            MyAbility = HawkeyeBow.Name;
            foreach (bool pinned in new[] { true, false })
            {
                yield return Stage(pinned ? OverWater : Right, Away, pin: pinned ? OverWater : (Vec2?)null);
                yield return Fire(Tip.Fire, At(0.2, 1));
                for (int i = 0; i < 9; i++)
                {
                    yield return i < 3 ? 6 : 20;
                    Say($"  t{i} me {Me.Position} arrow {Flying?.position} | " + string.Join(" ", Object.FindObjectsOfType<FlammableSmoke>().Where(s => !s.IsDestroyed && s.GetComponent<DPhysicsCircle>().initHasBeenCalled).OrderBy(s => s.GetInstanceID()).Take(5).Select(s =>
                        $"[{s.transform.position.x:0.0},{s.transform.position.y:0.0} v{F(s.GetComponent<BoplBody>().velocity.x):0},{F(s.GetComponent<BoplBody>().velocity.y):0}]")));
                }
            }
        }

        private static void Layers()
        {
            foreach (var (name, look) in new (string, SpriteRenderer?)[]
            {
                ("slime", Slime(Me)!.GetPlayerSprite()), ("ground", Object.FindObjectsOfType<StickyRoundedRectangle>().First().GetComponent<SpriteRenderer>()),
                ("arrow", ((BoplBody[])AccessTools.Field(typeof(HawkeyeBow), "Arrows").GetValue(null))[0].GetComponent<SpriteRenderer>()),
                ("hole", GameAssets.Prefab<BlackHole>("BlackHole2").GetComponent<SpriteRenderer>()), ("smoke", GameAssets.Prefab<FlammableSmoke>("SmokeCircle").GetComponent<SpriteRenderer>()),
                ("boom", GameAssets.Prefab<Explosion>("XGunExplosion").GetComponent<SpriteRenderer>()),
            }) Say($"  layer {name}: {look?.sortingLayerName} {SortingLayer.GetLayerValueFromID(look?.sortingLayerID ?? 0)} order {look?.sortingOrder}");
        }

        internal static IEnumerator Looks()
        {
            MyAbility = HawkeyeBow.Name;
            Time.captureDeltaTime = 1f / 60f;
            foreach (Tip tip in Tips)
            {
                yield return Stage(Left, Away);
                Load(tip); Aim = Vec2.NormalizedSafe(At(1, 0.25)); Button = 1; yield return 36; yield return Photo($"w1{(int)tip}-half-{tip}");
                yield return 40; yield return Photo($"w1{(int)tip}-full-{tip}");
                Button = 0; yield return 6; yield return Photo($"w2{(int)tip}-flying-{tip}");
                yield return 14; yield return Photo($"w2{(int)tip}-later-{tip}"); yield return 60;
            }
            yield return Stage(Left, Away);
            Loose(Tip.Explosive, At(-3, 0), At(4, -40)); yield return WaitFor(() => Blasts > 0, 60); yield return 3; yield return Photo("w30-boom"); yield return 60;
            yield return Stage(Left, Away);
            Loose(Tip.Gravity, At(-2, 0), At(4, -40)); yield return WaitFor(() => Well != null, 60);
            for (int i = 0; i < 3; i++) { yield return 12; yield return Photo($"w31-well{i}"); }
            yield return 200; yield return Photo("w32-icon");
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Table()
        {
            MyAbility = HawkeyeBow.Name;
            Say("-- bow basics");
            yield return Stage(OverWater, Away, pin: OverWater);
            foreach (Tip tip in new[] { Tip.Explosive, Tip.Fire, Tip.Gravity, Tip.Explosive })
            {
                yield return WaitFor(() => IsSlime(Me), 120); yield return 3;
                Sprite shown = Slime(Me)!.AbilityReadyIndicators[0].GetSpriteRen().sprite, wanted = HawkeyeBow.IconFor(tip) ?? Artwork.Icon(HawkeyeBow.Name);
                Check(Bow.Next == tip && shown == wanted, $"next arrow is {Bow.Next}, icon shows {shown.name}");
                Aim = Vec2.up; Button = 1; yield return 75; Button = 0; yield return 3;
                Check(Flying != null && Flying.GetComponent<TrickArrow>().tip == tip, $"the {tip} arrow flies");
            }
            yield return Stage(Left, Away);
            Layers();
            Check(Bow.Next == Tip.Explosive, "a new life starts with the first arrow again");

            yield return Fire(Tip.Explosive, At(1, 1.5), 12); yield return 5;
            Check(Me.IsAlive && FlyingCount == 1, "a quick tap shoots a weak arrow and does me no harm"); yield return 60;

            yield return Stage(Left, Right);
            yield return Fire(Tip.Explosive, At(1, 0.08)); yield return WaitFor(() => Blasts > 0, 60); yield return 5;
            Check(Blasts == 1 && !Foe.IsAlive && Me.IsAlive && FlyingCount == 0, $"Explosive goes off on an enemy ({BlastAt})");
            yield return Stage(Left, Away);
            Loose(Tip.Explosive, At(4, 0), At(0, -40)); yield return WaitFor(() => Blasts > 0, 60); yield return 40;
            Check(Blasts == 1, $"Explosive goes off on a platform ({BlastAt})");

            foreach (Tip tip in new[] { Tip.Fire, Tip.Gravity })
            {
                yield return Stage(Left, Right);
                yield return Fire(tip, At(1, 0.08)); yield return 40;
                Check(!Foe.IsAlive, $"{tip} kills an enemy it hits like a normal arrow");
            }

            yield return Stage(OverWater, Away, pin: OverWater);
            yield return Fire(Tip.Fire, At(0.2, 1)); yield return 30; int trail = Count<FlammableSmoke>();
            Check(trail >= 6, $"Fire leaves a trail ({trail} clouds)"); yield return 60;
            Check(Count<FlammableSmoke>() >= trail, "and doesn't light its own trail");
            yield return WaitFor(() => IsSlime(Me), 60);
            yield return Fire(Tip.Fire, At(0.2, 1));
            int OldClouds() => Object.FindObjectsOfType<FlammableSmoke>().Count(s => !s.IsDestroyed && s.GetComponent<TrailMark>().Shot == Bow.ShotNumber - 2);
            yield return 60; yield return WaitFor(() => OldClouds() == 0, 400); int left = OldClouds();
            TrailState();
            Check(left == 0, $"the next Fire arrow lights the old trail ({left} old clouds left)");
            yield return Stage(OverWater, Away, pin: OverWater);
            yield return Fire(Tip.Fire, At(0.2, 1)); yield return 40;
            HeldExplosion.Spawn(Object.FindObjectsOfType<FlammableSmoke>().First().GetComponent<FixTransform>().position, (Fix)0.6, Me.Id, "Hawkeye's Bow"); yield return 300;
            TrailState();
            Check(Count<FlammableSmoke>() == 0, $"one explosion burns the whole trail ({Count<FlammableSmoke>()} left)");

            yield return Stage(Left, At(-6, -3)); Pin = null; Vec2 from = Form(Foe)!.position;
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return WaitFor(() => Well != null, 30); Vec2 middle = Well!.GetComponent<FixTransform>().position;
            Spawner.Place("Smoke", At(4, 0)); yield return 2;
            FixTransform cloud = Find<FlammableSmoke>().GetComponent<FixTransform>(); Vec2 cloudWas = cloud.position;
            yield return 60;
            Fix foePulled = Form(Foe) == null ? Fix.Zero : Form(Foe)!.position.x - from.x;
            Check(foePulled > Fix.One && Foe.IsAlive, $"Gravity pulls slimes ({F(foePulled):0.0}) without hurting them");
            Check(!cloud.IsDestroyed && Vec2.Magnitude(cloud.position - middle) < Vec2.Magnitude(cloudWas - middle), "and smoke");
            yield return 75; Check(Well != null, "it still pulls after 2.3 seconds"); yield return 25; Check(Well == null, "and stops after 2.5");
            yield return Stage(Left, Away);
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return WaitFor(() => Well != null, 30);
            Spawner.Place("Grenade", At(7, -3)); yield return 2; FixTransform ball = Find<Grenade>().GetComponent<FixTransform>(); Vec2 ballWas = ball.position; yield return 60;
            Check(!ball.IsDestroyed && ball.position.x < ballWas.x - Fix.One, $"it pulls loose things ({F(ballWas.x - ball.position.x):0.0}) and doesn't eat them"); yield return 100;

            TestArena.NoCooldowns = false;
            yield return Stage(Left, Away); yield return 200;
            yield return Fire(Tip.Explosive, Vec2.up); yield return 60;
            Button = 1; yield return 10; Check(IsSlime(Me), "can't shoot again during the cooldown"); Button = 0; yield return 110;
            Button = 1; yield return 10; Check(!IsSlime(Me), "can shoot again after 2.5 seconds"); Button = 0;
            TestArena.NoCooldowns = true; yield return 60;
        }

        internal static IEnumerator Table2()
        {
            MyAbility = HawkeyeBow.Name;
            Say("-- bow table");
            foreach (Tip tip in Tips)
            {
                yield return Stage(Left, Away);
                Spawner.Place("Smoke", At(2, -1)); yield return 20; FlammableSmoke cloud = Find<FlammableSmoke>(); Vec2 was = cloud.GetComponent<FixTransform>().position;
                if (tip == Tip.Explosive) Loose(tip, At(3, 5), At(0, -40)); else yield return Fire(tip, At(1, 0.08));
                yield return tip == Tip.Gravity ? 40 : 90;
                bool burnt = cloud == null || cloud.IsDestroyed;
                if (tip != Tip.Gravity) Check(burnt, $"{tip} lights smoke");
                else Check(!burnt && cloud!.GetComponent<FixTransform>().position.x > was.x, $"Gravity pulls smoke in ({(burnt ? 0 : F(cloud!.GetComponent<FixTransform>().position.x - was.x)):0.0})");
            }

            yield return Stage(Left, Away);
            BoplBody arrow = Loose(Tip.Explosive, At(-5, 5), At(30, 10)); yield return 3; Vec2 speed = arrow.velocity;
            QuantumTunnel tunnel = FixTransform.InstantiateFixed(Resources.FindObjectsOfTypeAll<QuantumTunnel>().First(q => !q.gameObject.scene.IsValid()), arrow.position);
            tunnel.Init(arrow.gameObject, (Fix)1L, null, false); yield return 10; bool gone = !arrow.gameObject.activeInHierarchy;
            yield return WaitFor(() => arrow.gameObject.activeInHierarchy, 200); yield return 2;
            Check(gone && !arrow.IsDestroyed && arrow.velocity.x > (Fix)20L, $"Blink Gun: the arrow vanishes and carries on (speed {F(speed.x):0} then {F(arrow.velocity.x):0})");

            yield return Stage(Left, Away);
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return WaitFor(() => Well != null, 30); yield return 30; GravityWell well = Well!; float age = well.Age;
            tunnel = FixTransform.InstantiateFixed(Resources.FindObjectsOfTypeAll<QuantumTunnel>().First(q => !q.gameObject.scene.IsValid()), well.GetComponent<FixTransform>().position);
            tunnel.Init(well.gameObject, (Fix)2L, null, false); yield return 100; bool hidden = !well.gameObject.activeInHierarchy;
            yield return WaitFor(() => well == null || well.gameObject.activeInHierarchy, 300); yield return 2;
            Check(hidden && well != null && !well.IsDestroyed && Mathf.Abs(well.Age - age) < 0.05f, $"a blinked Gravity arrow comes back with its time left ({age:0.00} then {(well == null ? -1 : well.Age):0.00})");
            yield return 120; Check(well == null || well.IsDestroyed, "and then finishes");
            StickyRoundedRectangle ground = Object.FindObjectsOfType<StickyRoundedRectangle>().OrderBy(g => (float)Vec2.SqrMagnitude(g.GetComponent<FixTransform>().position - At(-0.4, -7))).First();
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return WaitFor(() => Well != null, 30); yield return 30; well = Well!; age = well.Age;
            TestArena.Do(() => ground.gameObject.SetActive(false)); yield return 60; bool hid = well.Hidden; TestArena.Do(() => ground.gameObject.SetActive(true)); yield return 5;
            Check(hid && !well.Hidden && Mathf.Abs(well.Age - age) < 0.07f, "its platform is blinked away: it waits and comes back with it"); yield return 60;

            yield return Stage(Left, Away);
            Spawner.Place("Black hole", At(6, 27)); yield return 2;
            arrow = Loose(Tip.Explosive, At(-4, 29), At(35, 0)); yield return 12; Fix bent = arrow.IsDestroyed ? Fix.Zero : arrow.velocity.y; yield return 60;
            Check(arrow.IsDestroyed && Blasts == 0, $"a black hole bends and eats arrows (speed down {F(bent):0.0}, blasts {Blasts})");
            yield return Stage(Left, Away);
            Spawner.Place("White hole", At(6, 25)); yield return 2;
            arrow = Loose(Tip.Fire, At(-4, 28), At(35, 0)); yield return 20;
            Check(!arrow.IsDestroyed && arrow.velocity.y > (Fix)2L, $"a white hole deflects them (speed up {(arrow.IsDestroyed ? 0 : F(arrow.velocity.y)):0.0})");
            yield return Stage(Left, Away);
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return WaitFor(() => Well != null, 30); yield return 5;
            Spawner.Place("Black hole", At(1, -3.5)); yield return 4;
            Check(Well == null, "a black hole eats a stuck Gravity arrow");

            yield return Stage(Left, Away, "Gust");
            arrow = Loose(Tip.Gravity, At(-7, 15.5), At(30, 0)); yield return 2;
            Dummy.UseAbility(); yield return WaitFor(() => { arrow.position = At(-7, 15.5); arrow.velocity = At(30, 0); return Object.FindObjectsOfType<Shockwave>().Any(); }, 60); yield return 8;
            Check(arrow.IsDestroyed || arrow.velocity.x < (Fix)20L, $"Gust deflects arrows (speed {(arrow.IsDestroyed ? 0 : F(arrow.velocity.x)):0} from 30)");

            foreach (Tip tip in Tips)
            {
                yield return Stage(Left, At(2, -3)); Dummy.Holding = true; yield return 20;
                yield return Fire(tip, At(1, 0)); yield return 20;
                bool did = tip == Tip.Explosive ? Blasts == 1 : tip == Tip.Gravity ? Well != null : Count<FlammableSmoke>() > 0;
                Check(did && Foe.IsAlive, $"Rock lives, {tip} still works on it (blasts {Blasts}, well {Well != null}, smoke {Count<FlammableSmoke>()}, foe {Foe.IsAlive})");
                Dummy.Holding = false; yield return 60;
            }

            yield return Stage(Left, Middle);
            Button = 2; yield return WaitFor(GameTime.IsTimeStopped, 800); Button = 0;
            yield return WaitFor(() => IsSlime(Me), 90); yield return 10;
            yield return Fire(Tip.Explosive, At(1, 0.05)); yield return 15; arrow = Flying!; Vec2 held = arrow == null ? Vec2.zero : arrow.position; yield return 20;
            Check(GameTime.IsTimeStopped() && arrow != null && Vec2.Magnitude(arrow.position - held) < (Fix)0.2 && Blasts == 0, "time stop: my arrow hangs in the air");
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 30;
            Check(Blasts == 1 && !Foe.IsAlive, "and launches afterwards");
            yield return Stage(Left, Away, "Time stop");
            Dummy.UseAbility(); yield return 500; yield return WaitFor(GameTime.IsTimeStopped, 700);
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return 30; Check(Well == null, "arrows wait while time is stopped");
            yield return WaitFor(() => !GameTime.IsTimeStopped(), 900); yield return 30; Check(Well != null, "and land afterwards"); yield return 60;

            foreach (string gun in new[] { "Growth ray", "Shrink ray" })
            {
                yield return Stage(Left, Middle, gun);
                Dummy.UseAbility(); yield return 90; Slimes.Respawn(Foe, Away); yield return 30;
                yield return Fire(Tip.Explosive, At(1, 0.004)); Fix size = Flying == null ? Fix.Zero : Flying.Scale; yield return WaitFor(() => Blasts > 0, 90);
                Check(size == Me.Scale && Me.Scale != Fix.One && Fix.Abs(BlastSize - (Fix)0.6 * size) < (Fix)0.03, $"{gun}: arrow {F(size):0.00}, explosion {F(BlastSize):0.00}"); yield return 60;
                yield return Fire(Tip.Gravity, At(1, 0.004)); yield return WaitFor(() => Well != null, 90);
                Check(Well != null && Well.GetComponent<DPhysicsCircle>().Scale == size, $"{gun}: the pull scales too"); yield return 60;
            }

            yield return Stage(At(-12, 9), Middle, "Magnet gun", pin: At(-12, 9));
            Dummy.Holding = true; Vec2 near = Form(Foe)!.position; yield return 40;
            arrow = Loose(Tip.Explosive, near + (Form(Me)!.position - near) * (Fix)0.35, Vec2.zero); bool grabbed = false;
            for (int i = 0; i < 80 && !grabbed; i++) { yield return 1; grabbed = !arrow.IsDestroyed && arrow.IsBeingHeld(); }
            Check(grabbed && Blasts == 0, "Magnet Gun can grab an arrow"); Pin = null; Dummy.Holding = false; yield return 60; Say($"  let go: blasts {Blasts}");

            foreach (Tip tip in Tips)
            {
                yield return Stage(Left, Away, "Duplicator");
                Dummy.UseAbility(); yield return 90;
                arrow = Loose(tip, At(25, 20), At(10, 25)); yield return 3; int before = FlyingCount;
                var copier = Object.FindObjectsOfType<ShootDuplicator>(true).First(c => c.transform.root.name != AbilityRegistry.Shelf.root.name); bool fired = false;
                var target = new RaycastInformation(); target.pp = arrow.GetComponent<DPhysicsCircle>().pp;
                try { copier.ApplyDuplicationEffect(target, arrow.position, arrow.position, arrow.gameObject, Vec2.right, arrow.position, arrow.gameObject.layer, Foe.Id, ref fired); }
                catch (System.Exception e) { Say("  " + e.GetType().Name + " " + e.Message); }
                yield return 3;
                TrickArrow[] all = Object.FindObjectsOfType<TrickArrow>();
                Check(FlyingCount > before && all.All(a => a.tip == tip), $"Duplicator: {FlyingCount} {tip} arrows from {before}"); yield return 20;
            }

            foreach (Tip tip in Tips)
            foreach (string name in new[] { "Grenade", "Mine", "Missile" })
            {
                yield return Stage(Left, Away);
                Spawner.Place(name, At(2, name == "Missile" ? 0 : -3)); yield return name == "Mine" ? 125 : 8;
                FixTransform thing = name == "Grenade" ? Find<Grenade>().GetComponent<FixTransform>() : name == "Mine" ? Find<Mine>().GetComponent<FixTransform>() : Find<Missile>().GetComponent<FixTransform>();
                Loose(tip, thing.position + At(-6, 0.3), At(60, 0)); yield return 25;
                Check(thing == null || thing.IsDestroyed || !thing.gameObject.activeInHierarchy, $"{tip} sets off a {name}");
            }

            yield return Stage(Left, Away);
            Spawner.Place("Tesla coil", At(-2, -3)); Spawner.Place("Tesla coil", At(-2, 6)); yield return 120;
            arrow = Loose(Tip.Gravity, At(-8, 1), At(60, 5)); yield return 12;
            Check(!arrow.IsDestroyed && arrow.position.x > (Fix)1L, "arrows pass through a Tesla line");

            yield return Stage(Left, Away);
            foreach (Tip tip in Tips) Loose(tip, At(33, 0), At(tip == Tip.Fire ? 2 : 0, -30)); yield return 60;
            Check(FlyingCount == 0 && Blasts == 0 && Well == null, $"water swallows arrows (flying {FlyingCount}, blasts {Blasts})");

            Say("-- bow and my other abilities");
            yield return Stage(Left, At(8, -3), Shield.Name);
            Dummy.Holding = true; yield return 30; Vec2 was2 = Form(Foe)!.position;
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return 60;
            Check(Form(Foe) != null && Form(Foe)!.position.x < was2.x - (Fix)0.5, $"Gravity pulls a Shield player ({(Form(Foe) == null ? 0 : F(was2.x - Form(Foe)!.position.x)):0.0})"); Dummy.Holding = false; yield return 60;
            yield return Stage(Left, Away);
            Loose(Tip.Gravity, At(1, 0), At(0, -40)); yield return WaitFor(() => Well != null, 30);
            arrow = Loose(Tip.Gravity, At(-5, 3), At(40, 0)); yield return 16;
            Check(!arrow.IsDestroyed && arrow.velocity.y < (Fix)(-6L), $"Gravity bends other arrows (speed down {(arrow.IsDestroyed ? 0 : F(arrow.velocity.y)):0})"); yield return 60;

            yield return Stage(Left, At(-6, -3)); Button = 1; Load(Tip.Gravity); Aim = Vec2.right; yield return 40;
            Spawner.Place("Arrow", At(-6, -3)); yield return 30; Button = 0; Say($"  killed while drawing: alive {Me.IsAlive}, arrows {FlyingCount}"); yield return 120;
            Check(Me.IsAlive && IsSlime(Me) && Bow.Next == Tip.Explosive, "dying while drawing the bow: I come back as a normal slime");
        }
    }
}
