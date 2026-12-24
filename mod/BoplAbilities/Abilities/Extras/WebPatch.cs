using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// A sticky web on a platform. Everybody but the one who shot it wades through it and can hardly jump, and loose
    /// things that fly in get stuck. An explosion burns it away.
    /// </summary>
    internal sealed class WebPatch : MonoUpdatable
    {
        /// <summary>What's left of the speed of things in it after every tick.</summary>
        private static readonly Fix DragOnThings = (Fix)0.72, DragInAir = (Fix)0.86;
        private static readonly List<WebPatch> All = new List<WebPatch>();
        private static WebPatch? template;

        private FixTransform place = null!;
        private Anchor anchor;
        private int owner;

        internal Fix Left { get; private set; }
        internal Fix Size { get; private set; }
        internal bool Hidden { get; private set; }
        /// <summary>Away from the platform, for the drawing.</summary>
        internal Vec2 Up { get; private set; }

        internal static void Stick(Vec2 at, FixTransform platform, Fix scale, int owner)
        {
            if (template == null) template = CreateTemplate();
            WebPatch patch = FixTransform.InstantiateFixed(template, at);
            patch.anchor = new Anchor(platform, at);
            patch.owner = owner;
            patch.Size = Tuning.WebShot.PatchSize * scale;
            patch.Left = Tuning.WebShot.PatchTime;
            patch.Up = platform.GetComponent<StickyRoundedRectangle>().currentNormal(at);
            All.RemoveAll(p => p == null || p.IsDestroyed); // from earlier rounds
            All.Add(patch);
        }

        private static WebPatch CreateTemplate()
        {
            var thing = new GameObject("Web");
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            WebPatchView.AddTo(thing);
            var patch = thing.AddComponent<WebPatch>();
            patch.HierarchyNumber = 2;
            return patch;
        }

        /// <summary>Is this player stuck in somebody else's web here?</summary>
        internal static bool Holds(int player, Vec2 at)
        {
            foreach (WebPatch patch in All)
                if (patch != null && !patch.IsDestroyed && !patch.Hidden && patch.owner != player && patch.Reaches(at, Fix.Zero)) return true;
            return false;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
        }

        public override void Init() { }

        private bool Reaches(Vec2 at, Fix extra)
        {
            Fix reach = Size + extra;
            return Vec2.SqrMagnitude(at - place.position) < reach * reach;
        }

        public override void UpdateSim(Fix dt)
        {
            if (anchor.Gone) { Updater.DestroyFix(gameObject); return; }
            Hidden = anchor.Hidden;
            if (Hidden) return;
            place.position = anchor.Place;
            if (GameTime.IsTimeStopped()) return;
            Left -= dt;
            if (Left <= 0L || !HoldEverything()) Updater.DestroyFix(gameObject);
        }

        /// <summary>False if an explosion got it.</summary>
        private bool HoldEverything()
        {
            DetPhysics world = DetPhysics.Get();
            int explosions = LayerMask.NameToLayer("Explosion");
            for (int i = 0; i < world.circles.Length; i++)
            {
                if (world.circles.colliders[i].layer == explosions && DetPhysics.IsActive(world.circles.physicsParents[i]) && Reaches(world.circles.colliders[i].center, world.circles.colliders[i].radius)) return false;
                Hold(world.circles.physicsParents[i]);
            }
            for (int i = 0; i < world.boxes.Length; i++) Hold(world.boxes.physicsParents[i]);
            for (int i = 0; i < world.roundedRects.Length; i++) Hold(world.roundedRects.physicsParents[i]); // boulders
            return true;
        }

        private void Hold(PhysicsParent thing)
        {
            if (!DetPhysics.IsActive(thing) || thing.fixTrans == null || thing.fixTrans.IsDestroyed || !Reaches(thing.fixTrans.position, Fix.Zero)) return;
            if (thing.fixTrans.TryGetComponent(out IPlayerIdHolder holder) && holder.GetPlayerId() == owner && thing.fixTrans.gameObject.layer == LayerMask.NameToLayer("Player")) return;
            if (thing.fixTrans.TryGetComponent(out BoplBody loose))
            {
                if (loose.HasBeenInitialized && !loose.IsBeingHeld() && !loose.gameObject.Is(Tag.Platform) && loose.GetComponent<WebBall>() == null) loose.velocity *= DragOnThings;
            }
            else if (thing.fixTrans.TryGetComponent(out PlayerBody player) && player.TryGetComponent(out PlayerPhysics legs) && !legs.IsGrounded())
            {
                player.selfImposedVelocity *= DragInAir;
                player.externalVelocity *= DragInAir;
            }
        }
    }
}
