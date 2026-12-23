using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// Raise a glove, snap your fingers, and half of everything vanishes: platforms, players and loose things,
    /// picked by the game's synced dice. It's the game's own blinking, so everything comes back.
    /// You and the platform you stand on are safe.
    /// </summary>
    internal sealed class Snap : HandAbility
    {
        internal const string Name = "Snap";

        private static readonly string[] Layers = { "Player", "Projectile", "item", "wall", "LethalTerrain", "NonLethalTerrain", "RigidBodyAffector" };
        private static readonly List<PhysicsParent> Everything = new List<PhysicsParent>();

        protected override Fix WindUp => Tuning.Snap.WindUp;
        protected override Fix Recover => (Fix)0.35;
        protected override bool FiresByItself => true;
        internal override Vec2 Pointing => Vec2.up;

        internal static GameObject CreateTemplate()
        {
            Snap snap = CreateTemplate<Snap>(Name, Tuning.Snap.Cooldown);
            GloveView.AddTo(snap.gameObject, Artwork.SnapGlove, new Vector2(1.25f, 0.42f));
            SnapView.AddTo(snap.gameObject);
            return snap.gameObject;
        }

        protected override void Fire()
        {
            Collect();
            int half = (int)(long)Fix.Ceiling((Fix)(long)Everything.Count * Tuning.Snap.Share);
            for (int i = 0; i < half; i++)
            {
                // Swap a random one to the front, so nothing gets picked twice.
                int pick = Updater.RandomInt(i, Everything.Count);
                (Everything[i], Everything[pick]) = (Everything[pick], Everything[i]);
                PhysicsParent thing = Everything[i];
                SnapView.Dust(thing.fixTrans, sprite);
                Blinks.Vanish(thing, PlayerId);
            }
            Everything.Clear();
            AudioManager.Get().Play("blackholeNoClap");
            SnapView.Flash(GetComponentInChildren<GloveView>().Palm.position, (float)body.fixtrans.Scale, sprite);
        }

        /// <summary>In the order of the game's own lists, which is the same on every computer.</summary>
        private void Collect()
        {
            Everything.Clear();
            DetPhysics world = DetPhysics.Get();
            LayerMask layers = LayerMask.GetMask(Layers);
            for (int i = 0; i < world.circles.Length; i++) Consider(world.circles.physicsParents[i], layers);
            for (int i = 0; i < world.boxes.Length; i++) Consider(world.boxes.physicsParents[i], layers);
            for (int i = 0; i < world.roundedRects.Length; i++) Consider(world.roundedRects.physicsParents[i], layers);
        }

        private void Consider(PhysicsParent thing, LayerMask layers)
        {
            if (!DetPhysics.IsActive(thing) || thing.fixTrans == null || thing.fixTrans.IsDestroyed) return;
            GameObject it = thing.fixTrans.gameObject;
            if ((layers.value & 1 << it.layer) == 0 || it == gameObject || !SceneBounds.IsInSceneBounds(thing.fixTrans.position)) return;
            if (physics.IsGrounded() && it == physics.getAttachedGround().gameObject) return;
            foreach (PhysicsParent other in Everything) if (other.instanceId == thing.instanceId) return;
            Everything.Add(thing);
        }
    }
}
