using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>A form that is a lot bigger than the slime it came from and walks by itself.</summary>
    internal abstract class BigForm : CustomAbility
    {
        private static readonly Fix SlimeHeight = (Fix)0.76;
        private static readonly AccessTools.FieldRef<PlayerPhysics, bool>
            Falls = AccessTools.FieldRefAccess<PlayerPhysics, bool>("ApplyGravity"),
            Tilts = AccessTools.FieldRefAccess<PlayerPhysics, bool>("SyncRotationToPlatform");

        protected override Sprite? ExitPose => null;

        /// <param name="height">How high its middle is above the ground.</param>
        /// <param name="pushedBy">How much of a push reaches it, compared with a slime.</param>
        protected static void Legs(GameObject template, Fix height, Fix speed, Fix jump, Fix pushedBy)
        {
            var legs = template.GetComponent<PlayerPhysics>();
            PlayerPhysics slime = GameAssets.Prefab<SlimeController>("Player").GetComponent<PlayerPhysics>();
            legs.radius = height;
            legs.Speed = speed;
            legs.jumpStrength = jump;
            legs.accel = slime.accel;
            legs.airAccel = slime.airAccel;
            legs.gravity_accel = slime.gravity_accel;
            legs.gravity_maxFallSpeed = slime.gravity_maxFallSpeed;
            legs.jumpKeptMomentum = slime.jumpKeptMomentum;
            Falls(legs) = Tilts(legs) = true;
            legs.inverseMass01 = slime.inverseMass01 * pushedBy;
        }

        public override void ExitAbility(AbilityExitInfo exit)
        {
            // Give the slime its own height back, or it would stand in the air.
            Fix height = physics.radius, slime = SlimeHeight * player.Scale;
            StickyRoundedRectangle ground = physics.getAttachedGround();
            if (!exit.isDead && physics.IsGrounded() && ground != null && !ground.IsDestroyed)
                SetSpot(physics, SameSpot(ground, physics.LocalPlatformPos, height, slime));
            physics.radius = slime;
            base.ExitAbility(exit);
            physics.radius = height;
        }

        /// <summary>It's a lot bigger than the slime it came from, so in the air it has to back out of platforms.</summary>
        protected void MakeRoom()
        {
            if (physics.IsGrounded()) return;
            Fix room = physics.radius * (Fix)0.85;
            StickyRoundedRectangle? wall = Landing.InTheWay(body.position, room, null);
            if (wall == null) return;
            Vec2 edge = wall.GetClosestPoint(body.position), away = wall.currentNormal(edge);
            body.position = edge + away * room;
            hurtbox.UpdatePhysicsPositions();
        }
    }
}
