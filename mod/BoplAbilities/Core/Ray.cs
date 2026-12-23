using System.Collections.Generic;
using BoplAbilities.Abilities;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>A straight, instant ray that follows the game's rules: it stops at the first thing it hits and bounces off water and shields.</summary>
    internal sealed class Ray
    {
        private static readonly string[] SolidLayers =
            { "Player", "Projectile", "item", "wall", "LethalTerrain", "NonLethalTerrain", "RigidBodyAffector", "orb" };
        private const int MostReflections = 3;
        private static readonly List<RaycastInformation> Buffer = new List<RaycastInformation>();

        /// <summary>Start, any bounces, end.</summary>
        internal readonly List<Vec2> Points = new List<Vec2>();
        internal RaycastInformation Hit = RaycastInformation.Empty();
        internal Vec2 Direction;

        internal Vec2 End
        {
            get => Points[Points.Count - 1];
            private set => Points[Points.Count - 1] = value;
        }

        /// <param name="shooter">Instance id of the shooter's object. The ray ignores it until it has bounced.</param>
        internal static Ray Cast(Vec2 from, Vec2 direction, Fix range, int shooter)
        {
            var ray = new Ray { Direction = direction };
            ray.Points.Add(from);

            RaycastInformation hit = First(from, direction, range, SolidMask(water: !Constants.isSpaceLevel), shooter);
            if (hit && hit.layer == LayerMask.NameToLayer("Water"))
            {
                ray.Points.Add(hit.nearPos);
                Effects.WaterRing(hit.nearPos);
                direction = ray.Direction = new Vec2(direction.x, -direction.y);
                from = hit.nearPos;
                range -= hit.nearDist;
                hit = First(from, direction, range, SolidMask(water: false), shooter: 0);
            }
            // Shields throw rays back, and the ray can then hit whoever fired it.
            for (int i = 0; i < MostReflections && hit && hit.pp.fixTrans.GetComponent<Shield>() != null; i++)
            {
                Vec2 normal = Vec2.NormalizedSafe(hit.nearPos - hit.pp.fixTrans.position);
                ray.Points.Add(hit.nearPos);
                direction = ray.Direction = direction - normal * (Vec2.Dot(direction, normal) * (Fix)2L);
                from = hit.nearPos;
                range -= hit.nearDist;
                hit = First(from, direction, range, SolidMask(water: false), hit.pp.instanceId);
            }
            ray.Hit = hit;
            ray.Points.Add(hit ? hit.nearPos : from + direction * range);
            return ray;
        }

        /// <summary>White holes push the end of the ray away from themselves, but never through a wall.</summary>
        internal void BendAwayFromWhiteHoles(Fix strength)
        {
            var circles = DetPhysics.Get().circles;
            for (int i = 0; i < circles.Length; i++)
            {
                PhysicsParent parent = circles.physicsParents[i];
                if (!DetPhysics.IsActive(parent) || circles.colliders[i].layer != LayerMask.NameToLayer("RigidBodyAffector")) continue;
                var hole = parent.fixTrans.GetComponent<BlackHole>();
                if (hole == null || !hole.gameObject.Is(Tag.PushesAway)) continue;

                Vec2 away = End - circles.colliders[i].center;
                Fix distance = Vec2.Magnitude(away);
                Fix reach = circles.colliders[i].radius * hole.influenceRadiusMultiplier;
                if (distance >= reach) continue;
                Vec2 direction = distance > (Fix)0.01 ? away / distance : -Direction;
                Fix push = (reach - distance) * strength;
                RaycastInformation wall = First(End, direction, push, 1 << LayerMask.NameToLayer("wall"), shooter: 0);
                Points.Add(wall ? wall.nearPos : End + direction * push);
            }
        }

        internal static LayerMask SolidMask(bool water)
        {
            int mask = LayerMask.GetMask(SolidLayers);
            return water ? mask | 1 << LayerMask.NameToLayer("Water") : mask;
        }

        /// <summary>Everything along a line, nearest first.</summary>
        internal static List<RaycastInformation> All(Vec2 from, Vec2 direction, Fix range, LayerMask mask, int shooter)
        {
            Buffer.Clear();
            DetPhysics.Get().RaycastAll(from, direction, range, mask, Buffer, shooter);
            return Buffer;
        }

        internal static RaycastInformation First(Vec2 from, Vec2 direction, Fix range, LayerMask mask, int shooter)
        {
            Buffer.Clear();
            DetPhysics.Get().RaycastAll(from, direction, range, mask, Buffer, shooter);
            return Buffer.Count > 0 ? Buffer[0] : RaycastInformation.Empty();
        }
    }
}
