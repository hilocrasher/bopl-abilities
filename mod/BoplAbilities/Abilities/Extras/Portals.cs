using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// Both ends of a Sling Ring. A player has to come in from outside, so nobody gets sent straight back and
    /// turning into an ability inside a portal does nothing. Something fired from inside a portal goes through too.
    /// </summary>
    internal sealed class Portals : MonoUpdatable
    {
        /// <summary>The middle of a thing has to be this deep inside the ring.</summary>
        private static readonly Fix Depth = (Fix)0.8;
        /// <summary>Seconds it takes to open. Nothing gets through before that.</summary>
        internal static readonly Fix Opening = (Fix)0.2;
        private static Portals? template;

        // Where everything was a tick ago. Only ever asked about one thing at a time, so their order never matters.
        private HashSet<int> outside = new HashSet<int>(), outsideNow = new HashSet<int>(), inside = new HashSet<int>(), insideNow = new HashSet<int>();
        private readonly List<(PhysicsParent thing, bool fromNear)> going = new List<(PhysicsParent, bool)>();
        private int owner;

        internal Vec2 Near { get; private set; }
        internal Vec2 Far { get; private set; }
        internal Fix Size { get; private set; }
        internal Fix Age { get; private set; }
        /// <summary>Counts every trip, so the drawing can flash.</summary>
        internal int Trips { get; private set; }

        internal static void Open(int owner, Vec2 near, Vec2 far, Fix size)
        {
            if (template == null) template = CreateTemplate();
            foreach (Portals old in FindObjectsOfType<Portals>())
                if (old.owner == owner && !old.IsDestroyed) old.Close();
            Portals portals = FixTransform.InstantiateFixed(template, near);
            portals.owner = owner;
            portals.Near = near;
            portals.Far = far;
            portals.Size = size;
        }

        private static Portals CreateTemplate()
        {
            var thing = new GameObject("Portals");
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            PortalView.AddTo(thing);
            var portals = thing.AddComponent<Portals>();
            portals.HierarchyNumber = 3;
            return portals;
        }

        private void Awake() => Updater.RegisterUpdatable(this);

        public override void Init() { }

        private void Close() => Updater.DestroyFix(gameObject);

        public override void UpdateSim(Fix dt)
        {
            if (!GameTime.IsTimeStopped()) Age += dt;
            if (Age >= Tuning.SlingRing.Lasts) { Close(); return; }

            outsideNow.Clear();
            insideNow.Clear();
            going.Clear();
            DetPhysics world = DetPhysics.Get();
            for (int i = 0; i < world.circles.Length; i++) Look(world.circles.physicsParents[i]);
            for (int i = 0; i < world.boxes.Length; i++) Look(world.boxes.physicsParents[i]);
            for (int i = 0; i < world.roundedRects.Length; i++) Look(world.roundedRects.physicsParents[i]);
            (outside, outsideNow) = (outsideNow, outside);
            (inside, insideNow) = (insideNow, inside);
            foreach (var (thing, fromNear) in going) Send(thing, fromNear);
        }

        private void Look(PhysicsParent thing)
        {
            if (!DetPhysics.IsActive(thing) || thing.fixTrans == null || thing.fixTrans.IsDestroyed || !Travels(thing.fixTrans.gameObject)) return;
            Fix reach = Size * Depth;
            reach *= reach;
            Vec2 at = thing.fixTrans.position;
            bool near = Vec2.SqrMagnitude(at - Near) < reach, far = !near && Vec2.SqrMagnitude(at - Far) < reach;
            if (!near && !far) { outsideNow.Add(thing.instanceId); return; }
            insideNow.Add(thing.instanceId);
            bool comesIn = outside.Contains(thing.instanceId);
            bool startsHere = !comesIn && !inside.Contains(thing.instanceId) && thing.fixTrans.gameObject.layer != LayerMask.NameToLayer("Player");
            if ((comesIn || startsHere) && Age >= Opening) going.Add((thing, near));
        }

        /// <summary>The same things the game's Teleport takes along, apart from holes, smoke and level parts.</summary>
        private static bool Travels(GameObject thing)
        {
            int layer = thing.layer;
            if (layer == LayerMask.NameToLayer("Player")) return true;
            if (layer == LayerMask.NameToLayer("wall")) return thing.CompareTag("boulder");
            if (layer != LayerMask.NameToLayer("Projectile") && layer != LayerMask.NameToLayer("item") && layer != LayerMask.NameToLayer("LethalTerrain")) return false;
            // Spikes, engines and coils sit on a platform. Arrows only once they've landed, and then they're switched off.
            if (thing.GetComponent<IPlatformAttachable>() is { } fixture && !(fixture is Arrow arrow && arrow.IsEnabled())) return false;
            var loose = thing.GetComponent<BoplBody>();
            return loose != null && !loose.IsBeingHeld();
        }

        private void Send(PhysicsParent thing, bool fromNear)
        {
            Vec2 shift = fromNear ? Far - Near : Near - Far, to = thing.fixTrans.position + shift;
            // A platform moved in front of the other end.
            if (Landing.InTheWay(to, Fix.Zero, null) != null) return;

            var player = thing.fixTrans.GetComponent<PlayerBody>();
            if (player != null)
            {
                if (player.ropeBody != null && player.ropeBody.enabled) player.AttachRope(null, player.topAttachment);
                var legs = thing.fixTrans.GetComponent<PlayerPhysics>();
                if (legs != null && legs.IsGrounded())
                {
                    // Walking in means walking on, off the ground.
                    Vec2 up = legs.getAttachedGround().currentNormal(player), walking = new Vec2(up.y, -up.x) * legs.groundedSpeed;
                    legs.UnGround(nullRotation: true, playSoundEffect: false);
                    player.selfImposedVelocity = walking;
                }
            }
            thing.fixTrans.position = to;
            thing.fixTrans.transform.position = (Vector3)to;
            thing.monobehaviourCollider?.UpdatePhysicsPositions();
            Trips++;
            AudioManager.Get().Play("teleport2");
        }
    }
}
