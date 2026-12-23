using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>
    /// Sits where a Gravity arrow landed and pulls slimes and loose things in for a moment. It never kills or eats.
    /// It is a thing of its own, so the Blink Gun can take it away (it comes back with its time left) and holes can eat it.
    /// </summary>
    internal sealed class GravityWell : MonoUpdatable
    {
        private static readonly Fix Size = (Fix)0.6;
        /// <summary>The pull fades close to the middle, so things settle there instead of shooting past.</summary>
        private static readonly Fix Calm = (Fix)1.5;
        private static GravityWell? template;

        private FixTransform place = null!;
        private DPhysicsCircle circle = null!;
        private FixTransform stuckTo = null!;
        private Vec2 offset;
        private Fix groundScale, age;

        /// <summary>0 to 1, for the picture.</summary>
        internal float Age => (float)(age / Tuning.Bow.PullTime);
        internal bool Hidden { get; private set; }

        internal static void Begin(Vec2 at, FixTransform stuckTo, Fix scale)
        {
            if (template == null) template = CreateTemplate();
            GravityWell well = FixTransform.InstantiateFixed(template, at);
            well.stuckTo = stuckTo;
            well.groundScale = stuckTo.Scale;
            well.offset = Unturn(at - stuckTo.position, stuckTo.right);
            well.circle.ManualInit();
            well.circle.Scale = scale;
            AudioManager.Get().Play("blackholeNoClap");
        }

        private static GravityWell CreateTemplate()
        {
            var thing = new GameObject("Gravity well") { layer = LayerMask.NameToLayer("NonLethalTerrain") };
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            WellView.AddTo(thing);
            var circle = thing.AddComponent<DPhysicsCircle>();
            AccessTools.FieldRefAccess<DPhysicsCircle, Fix>("startRadius")(circle) = Size;
            circle.manuallyCallInit = true;
            circle.HierarchyNumber = 1;
            var well = thing.AddComponent<GravityWell>();
            well.HierarchyNumber = 2;
            return well;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
            circle = GetComponent<DPhysicsCircle>();
        }

        public override void Init() { }

        private static Vec2 Unturn(Vec2 v, Vec2 right) => Vec2.ComplexMul(v, new Vec2(right.x, -right.y));

        public override void UpdateSim(Fix dt)
        {
            if (stuckTo == null || stuckTo.IsDestroyed) { Updater.DestroyFix(gameObject); return; }
            // The platform it's on was blinked away. It waits and comes back with it.
            Hidden = !stuckTo.gameObject.activeInHierarchy;
            circle.enabled = !Hidden;
            if (Hidden) return;

            place.position = stuckTo.position + Vec2.ComplexMul(offset, stuckTo.right) * (stuckTo.Scale / groundScale);
            circle.UpdatePhysicsPositions();
            if (GameTime.IsTimeStopped()) return;

            age += dt;
            if (age >= Tuning.Bow.PullTime || IsEaten()) { Updater.DestroyFix(gameObject); return; }
            PullEverything(dt);
        }

        private bool IsEaten()
        {
            var circles = DetPhysics.Get().circles;
            int holes = LayerMask.NameToLayer("RigidBodyAffector");
            for (int i = 0; i < circles.Length; i++)
            {
                if (circles.colliders[i].layer != holes || !DetPhysics.IsActive(circles.physicsParents[i])) continue;
                Fix reach = circles.colliders[i].radius + circle.radius;
                if (Vec2.SqrMagnitude(circles.colliders[i].center - place.position) >= reach * reach) continue;
                if (!circles.physicsParents[i].fixTrans.gameObject.Is(Tag.PushesAway)) return true;
            }
            return false;
        }

        private void PullEverything(Fix dt)
        {
            DetPhysics world = DetPhysics.Get();
            for (int i = 0; i < world.circles.Length; i++) Pull(world.circles.physicsParents[i], world.circles.colliders[i].center, dt);
            for (int i = 0; i < world.boxes.Length; i++) Pull(world.boxes.physicsParents[i], world.boxes.colliders[i].center, dt);
        }

        private void Pull(PhysicsParent thing, Vec2 centre, Fix dt)
        {
            if (!DetPhysics.IsActive(thing) || thing.fixTrans == null || thing.fixTrans == stuckTo || thing.fixTrans == place) return;
            Vec2 way = place.position - centre;
            Fix distance = Vec2.Magnitude(way), range = Tuning.Bow.PullRange * circle.Scale;
            if (distance >= range || distance < (Fix)0.05) return;
            Vec2 pull = way / distance * ((Fix.One - distance / range) * Fix.Min(distance / Calm, Fix.One) * dt);

            var loose = thing.fixTrans.GetComponent<BoplBody>();
            if (loose != null)
            {
                if (!loose.IsBeingHeld() && !loose.gameObject.Is(Tag.Platform)) loose.velocity += pull * Tuning.Bow.ObjectPull;
                return;
            }
            var player = thing.fixTrans.GetComponent<PlayerBody>();
            if (player != null) player.externalVelocity += pull * Tuning.Bow.PlayerPull;
        }
    }
}
