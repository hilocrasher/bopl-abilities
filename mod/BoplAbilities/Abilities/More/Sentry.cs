using System.Linq;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.More
{
    /// <summary>Throws a little turret. It holds on to the platform it lands on and shoots slowly at enemies it can see, until something hits it.</summary>
    internal sealed class Sentry : HandAbility
    {
        internal const string Name = "Sentry";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.15;

        internal static GameObject CreateTemplate()
        {
            Sentry sentry = CreateTemplate<Sentry>(Name, Tuning.Sentry.Cooldown);
            GloveView.AddTo(sentry.gameObject, Artwork.Hands["sentry"], new Vector2(1.3f, 0.1f));
            return sentry.gameObject;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            SentryBall.Throw(Thrown.Hand(body.position, Aim, scale), Aim * Tuning.Sentry.ThrowSpeed * Haste, scale, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class SentryBall : Thrown
    {
        private static readonly Fix Radius = (Fix)0.6, Weight = (Fix)3L;
        private static SentryBall? template;

        internal static void Throw(Vec2 at, Vec2 velocity, Fix scale, int owner)
        {
            if (template == null)
            {
                template = Template<SentryBall>("Sentry ball", Weight);
                BallView.AddTo(template.gameObject, Artwork.SentryBall, BallView.Spin.Round, null);
            }
            Throw(template, at, velocity, scale, Radius, owner);
        }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (!it.gameObject.Is(Tag.Platform)) return;
            SentryGun.Build(hit.contactPoint, it, Scale, owner);
            Gone();
        }
    }

    internal sealed class SentryGun : MonoUpdatable, IWarns
    {
        private static readonly Fix Size = (Fix)0.95, Height = (Fix)1.1, Setup = (Fix)0.6;
        private static SentryGun? template;
        private static PhysicsParent[] near = new PhysicsParent[8];

        private FixTransform place = null!;
        private DPhysicsCircle circle = null!;
        private Anchor anchor;
        private int owner;
        private Fix age, untilShot;

        internal Vec2 Up { get; private set; }
        internal Vec2 Pointing { get; private set; } = Vec2.up;
        internal bool Hidden { get; private set; }
        internal int Shots { get; private set; }
        /// <summary>0 to 1 while it takes aim at somebody.</summary>
        internal float Locked { get; private set; }
        internal float Age => (float)age;
        internal float Left => (float)(Tuning.Sentry.Lasts - age);
        internal int Owner => owner;
        internal Vec2 Eye => place.position;
        /// <summary>How far it could shoot right now before a platform is in the way. For the picture.</summary>
        internal float Reach
        {
            get
            {
                Fix range = Tuning.Sentry.Range * circle.Scale;
                RaycastInformation wall = Ray.First(place.position + Pointing * (Fix)2.2, Pointing, range, 1 << LayerMask.NameToLayer("wall") | 1 << LayerMask.NameToLayer("Player"), 0);
                return wall ? (float)wall.nearDist : (float)range;
            }
        }

        internal static void Build(Vec2 at, FixTransform platform, Fix scale, int owner)
        {
            // Everybody has one at a time.
            foreach (SentryGun old in FindObjectsOfType<SentryGun>())
                if (old.owner == owner && !old.IsDestroyed) old.Break(quietly: true);
            if (template == null) template = CreateTemplate();
            Vec2 up = platform.GetComponent<StickyRoundedRectangle>().currentNormal(at), eye = at + up * (Height * scale);
            SentryGun gun = FixTransform.InstantiateFixed(template, eye);
            gun.anchor = new Anchor(platform, eye);
            gun.platform = platform;
            gun.localUp = Vec2.ComplexMul(up, new Vec2(platform.right.x, -platform.right.y));
            gun.owner = owner;
            gun.Up = gun.Pointing = up;
            gun.untilShot = Setup;
            gun.circle.ManualInit();
            gun.circle.Scale = scale;
            AudioManager.Get().Play("reload2");
        }

        private FixTransform platform = null!;
        private Vec2 localUp;

        private static SentryGun CreateTemplate()
        {
            var thing = new GameObject("Sentry") { layer = LayerMask.NameToLayer("NonLethalTerrain") };
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            SentryView.AddTo(thing);
            var circle = thing.AddComponent<DPhysicsCircle>();
            AccessTools.FieldRefAccess<DPhysicsCircle, Fix>("startRadius")(circle) = Size;
            circle.manuallyCallInit = true;
            circle.HierarchyNumber = 1;
            var gun = thing.AddComponent<SentryGun>();
            gun.HierarchyNumber = 2;
            return gun;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
            circle = GetComponent<DPhysicsCircle>();
        }

        public override void Init() { }

        void IWarns.Warn(Signs signs)
        {
            if (Hidden || Locked <= 0f) return;
            Vector2 at = (Vector2)place.position, way = (Vector2)Pointing;
            float wait = Mathf.Max(0f, (float)untilShot);
            signs.Line(Sentry.Name, owner, at, at + way * (float)(Tuning.Sentry.Range * circle.Scale), 0.6f, wait, wait + 0.9f, 0.7f);
        }

        internal void Break(bool quietly)
        {
            Puffs.Splash("Sentry gone", (Vector2)place.position, (float)circle.Scale, new Color32(0x8A, 0x93, 0xA6, 255), 9, transform.GetChild(0).GetComponent<SpriteRenderer>());
            if (!quietly) AudioManager.Get().Play("smallError");
            Updater.DestroyFix(gameObject);
        }

        public override void UpdateSim(Fix dt)
        {
            if (anchor.Gone) { Updater.DestroyFix(gameObject); return; }
            Hidden = anchor.Hidden;
            circle.enabled = !Hidden;
            if (Hidden) return;
            place.position = anchor.Place;
            Up = Vec2.ComplexMul(localUp, platform.right);
            circle.UpdatePhysicsPositions();
            if (GameTime.IsTimeStopped()) return;

            age += dt;
            if (age >= Tuning.Sentry.Lasts) { Break(quietly: true); return; }
            if (WasHit()) { Break(quietly: false); return; }

            untilShot -= dt;
            Vec2 muzzle = place.position;
            FixTransform? enemy = Crowd.Enemy(owner, muzzle, Tuning.Sentry.Range * circle.Scale, inSight: true);
            if (enemy == null)
            {
                Locked = 0f;
                untilShot = Fix.Max(untilShot, Tuning.Sentry.LockTime); // whoever comes out of cover gets a warning first
                return;
            }
            // The last moment before it shoots it doesn't follow anymore, so moving helps.
            if (untilShot > Tuning.Sentry.LockTime * (Fix)0.35) 
            {
                // It aims a bit ahead of whoever runs.
                Vec2 there = enemy.position - muzzle;
                Vec2 ahead = Vec2.NormalizedSafe(there + Crowd.Speed(enemy) * (Vec2.Magnitude(there) / Tuning.Sentry.BoltSpeed * Tuning.Sentry.Ahead));
                if (ahead != Vec2.zero) Pointing = ahead;
            }
            Locked = Mathf.Clamp01(1f - (float)(untilShot / Tuning.Sentry.LockTime));
            if (untilShot > 0L) return;
            untilShot = Tuning.Sentry.ShootEvery;
            Shots++;
            SentryBolt.Fire(muzzle + Pointing * (Size * circle.Scale), Pointing, circle.Scale, owner);
            AudioManager.Get().Play("throwSmallItem");
        }

        /// <summary>A blast, a strike or a shot breaks it, but not its own bolts.</summary>
        private bool WasHit()
        {
            int hits = DetPhysics.Get().CircleCastAll(place.position, circle.radius, LayerMask.GetMask("Explosion", "Projectile"), ref near);
            for (int i = 0; i < hits; i++)
            {
                FixTransform it = near[i].fixTrans;
                if (it == null || it.IsDestroyed) continue;
                if (it.TryGetComponent(out Strike strike) && strike.OwnerId == owner) continue;
                return true;
            }
            return false;
        }
    }

    /// <summary>A slow ball of light. It kills like the game's explosions do, but stops at platforms.</summary>
    internal sealed class SentryBolt : MonoUpdatable, IPlaced
    {
        private static readonly Fix HalfSize = (Fix)0.42, Longest = (Fix)2.5;
        private static SentryBolt? template;

        private FixTransform place = null!;
        private Strike? strike;
        private Vec2 way;
        private Fix age, scale;

        internal Vec2 Way => way;

        internal static void Fire(Vec2 at, Vec2 way, Fix scale, int owner)
        {
            if (template == null)
            {
                var thing = new GameObject("Sentry bolt");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                BoltView.AddTo(thing);
                template = thing.AddComponent<SentryBolt>();
                template.HierarchyNumber = 2;
            }
            SentryBolt bolt = FixTransform.InstantiateFixed(template, at);
            bolt.way = way;
            bolt.scale = scale;
            bolt.strike = Strike.Begin(bolt, Sentry.Name, owner, new Vec2(HalfSize, HalfSize), scale, Tuning.Sentry.BoltSpeed);
            bolt.strike.Place(at, way, way);
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            if (strike == null || strike.IsDestroyed) { Updater.DestroyFix(gameObject); return; }
            bool frozen = GameTime.IsTimeStopped();
            strike.SetDeadly(!frozen);
            if (frozen) return;
            age += dt;
            Fix step = Tuning.Sentry.BoltSpeed * dt;
            if (age >= Longest || Ray.First(place.position, way, step + HalfSize * scale, 1 << LayerMask.NameToLayer("wall"), 0))
            {
                Puffs.Splash("Bolt gone", (Vector2)place.position, (float)scale * 0.6f, new Color32(0xFF, 0xD0, 0x5A, 255), 6, transform.GetChild(0).GetComponent<SpriteRenderer>());
                strike.End();
                Updater.DestroyFix(gameObject);
                return;
            }
            place.position += way * step;
            strike.Place(place.position, way, way);
        }
    }
}
