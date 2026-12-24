using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Stones
{
    /// <summary>
    /// Half of everything vanishes: platforms, players and loose things, picked by the game's synced dice.
    /// It's the game's own blinking, so everything comes back. You and the platform you stand on are safe.
    /// </summary>
    internal static class Snap
    {
        private static readonly string[] Layers = { "Player", "Projectile", "item", "wall", "LethalTerrain", "NonLethalTerrain", "RigidBodyAffector" };
        private static readonly List<PhysicsParent> Everything = new List<PhysicsParent>();

        internal static void Fire(int playerId, PhysicsParent slime)
        {
            var look = slime.fixTrans.GetComponent<SlimeController>().GetPlayerSprite();
            Collect(playerId, slime.fixTrans);
            int half = (int)(long)Fix.Ceiling((Fix)(long)Everything.Count * Tuning.Snap.Share);
            for (int i = 0; i < half; i++)
            {
                // Swap a random one to the front, so nothing gets picked twice.
                int pick = Updater.RandomInt(i, Everything.Count);
                (Everything[i], Everything[pick]) = (Everything[pick], Everything[i]);
                PhysicsParent thing = Everything[i];
                SnapView.Dust(thing.fixTrans, look);
                Blinks.Vanish(thing, playerId);
            }
            Everything.Clear();
            AudioManager.Get().Play("blackholeNoClap");
            SnapView.Flash((Vector2)slime.fixTrans.position + SnapView.HandAt * (float)slime.fixTrans.Scale, (float)slime.fixTrans.Scale, look);
        }

        /// <summary>In the order of the game's own lists, which is the same on every computer.</summary>
        private static void Collect(int playerId, FixTransform me)
        {
            Everything.Clear();
            DetPhysics world = DetPhysics.Get();
            LayerMask layers = LayerMask.GetMask(Layers);
            var legs = me.GetComponent<PlayerPhysics>();
            GameObject? floor = legs.IsGrounded() ? legs.getAttachedGround().gameObject : null;
            for (int i = 0; i < world.circles.Length; i++) Consider(world.circles.physicsParents[i]);
            for (int i = 0; i < world.boxes.Length; i++) Consider(world.boxes.physicsParents[i]);
            for (int i = 0; i < world.roundedRects.Length; i++) Consider(world.roundedRects.physicsParents[i]);

            void Consider(PhysicsParent thing)
            {
                if (!DetPhysics.IsActive(thing) || thing.fixTrans == null || thing.fixTrans.IsDestroyed) return;
                GameObject it = thing.fixTrans.gameObject;
                if ((layers.value & 1 << it.layer) == 0 || it == floor || !SceneBounds.IsInSceneBounds(thing.fixTrans.position)) return;
                if (it.layer == LayerMask.NameToLayer("Player") && it.GetComponent<IPlayerIdHolder>()?.GetPlayerId() == playerId) return;
                foreach (PhysicsParent other in Everything) if (other.instanceId == thing.instanceId) return;
                Everything.Add(thing);
            }
        }
    }
}
