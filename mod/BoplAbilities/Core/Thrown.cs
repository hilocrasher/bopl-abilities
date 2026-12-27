using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// Something round that was thrown. It's the body of the game's grenade without the bomb, so Gust, holes, Time Stop,
    /// the Magnet Gun, portals and the rest treat it like anything else in the air. Copies keep the public fields.
    /// </summary>
    internal abstract class Thrown : MonoUpdatable, ICollisionCallback
    {
        public int owner;

        protected BoplBody body = null!;
        protected DPhysicsCircle circle = null!;
        protected FixTransform place = null!;
        protected bool spent;

        internal Fix Scale => body.Scale;
        internal Vec2 Speed => body.HasBeenInitialized ? body.velocity : body.StartVelocity;
        internal int Owner => owner;

        protected static T Template<T>(string name, Fix weight) where T : Thrown
        {
            GameObject thing = Instantiate(GameAssets.Prefab<Grenade>("Grenade").gameObject, AbilityRegistry.Shelf);
            thing.name = name;
            DestroyImmediate(thing.GetComponent<GrenadeExplode>());
            DestroyImmediate(thing.GetComponent<Grenade>());
            thing.GetComponent<BoplBody>().gravityScale = weight;
            // Grenades come back down from the sky much later. Our things shouldn't rain on anybody.
            var limits = thing.GetComponent<DestroyIfOutsideSceneBounds>();
            limits.DoNotDestroyUp = false;
            limits.UpEffect = null;
            var thrown = thing.AddComponent<T>();
            thrown.HierarchyNumber = 1;
            return thrown;
        }

        protected static T Throw<T>(T template, Vec2 at, Vec2 velocity, Fix scale, Fix radius, int owner) where T : Thrown
        {
            T thrown = FixTransform.InstantiateFixed(template, at);
            thrown.owner = owner;
            thrown.GetComponent<Item>().OwnerId = owner;
            thrown.body.StartVelocity = velocity;
            thrown.circle.radius = radius;
            thrown.circle.ManualInit();
            thrown.circle.Scale = scale;
            return thrown;
        }

        /// <summary>From the hand, or from the slime itself if the hand is inside a platform.</summary>
        internal static Vec2 Hand(Vec2 from, Vec2 aim, Fix scale)
        {
            Vec2 hand = from + aim * ((Fix)1.7 * scale);
            return Landing.InTheWay(hand, Fix.Zero, null) != null ? from : hand;
        }

        protected virtual void Awake()
        {
            Updater.RegisterUpdatable(this);
            body = GetComponent<BoplBody>();
            place = GetComponent<FixTransform>();
            circle = GetComponent<DPhysicsCircle>();
            circle.RegisterCollisionCallback(this);
        }

        /// <summary>A copy from the Duplicator still needs its place in the physics, or it would hang in the air.</summary>
        public override void Init() { if (!spent && !circle.initHasBeenCalled) circle.ManualInit(); }

        public override void UpdateSim(Fix dt) { }

        public void OnCollide(CollisionInformation hit)
        {
            FixTransform it = hit.colliderPP.fixTrans;
            if (spent || body.IsBeingHeld() || it == null || it.IsDestroyed) return;
            // Not on whoever threw it, and not on what belongs to it.
            if (hit.layer == LayerMask.NameToLayer("Player") && Crowd.IdOf(it) == owner) return;
            if (it.TryGetComponent(out Strike strike) && strike.BelongsTo(this)) return;
            Touch(hit, it);
        }

        protected abstract void Touch(CollisionInformation hit, FixTransform it);

        protected static bool IsPlayer(CollisionInformation hit) => hit.layer == LayerMask.NameToLayer("Player");
        /// <summary>A blast, a beam, a shot or a spike.</summary>
        protected static bool IsDeadly(CollisionInformation hit) =>
            hit.layer == LayerMask.NameToLayer("Explosion") || hit.layer == LayerMask.NameToLayer("Projectile") || hit.layer == LayerMask.NameToLayer("LethalTerrain");

        protected void Gone()
        {
            spent = true;
            if (!IsDestroyed) Updater.DestroyFix(gameObject);
        }
    }
}
