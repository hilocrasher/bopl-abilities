using System.Collections.Generic;
using BoplAbilities.Abilities;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>What our abilities do to the world. All of it goes through the game's own systems.</summary>
    internal static class Effects
    {
        /// <summary>Heavier things than this many mass units get a weaker shove. A Rock is 8, a boulder 12.</summary>
        private static readonly Fix HeaviestFullShove = (Fix)12L;

        /// <summary>Platforms get a nudge, not a launch.</summary>
        private static readonly Fix PlatformShove = (Fix)0.35;
        /// <summary>A starting black hole has mass 15, so this moves it about 12 units.</summary>
        private static readonly Fix HoleShove = (Fix)4L;

        private static readonly List<Vec2> Path = new List<Vec2>();

        /// <summary>Lights every smoke cloud the ray passes through. The game then burns and spreads it as usual.</summary>
        internal static void LightSmoke(Ray ray, Fix width) => LightSmoke(ray.Points, width, 0);

        /// <param name="exceptShot">Leaves the trail of this Fire arrow alone.</param>
        internal static void LightSmoke(Vec2 from, Vec2 to, Fix width, int exceptShot = 0)
        {
            Path.Clear();
            Path.Add(from);
            Path.Add(to);
            LightSmoke(Path, width, exceptShot);
        }

        private static void LightSmoke(List<Vec2> points, Fix width, int exceptShot)
        {
            int smoke = LayerMask.NameToLayer("Smoke");
            var circles = DetPhysics.Get().circles;
            for (int i = 0; i < circles.Length; i++)
            {
                PhysicsParent parent = circles.physicsParents[i];
                if (circles.colliders[i].layer != smoke || !Colliders.Active(parent)) continue;
                if (!parent.fixTrans.gameObject.Is(Tag.Flammable)) continue;
                if (exceptShot != 0 && parent.fixTrans.TryGetComponent(out TrailMark mark) && mark.Shot == exceptShot) continue;
                Fix reach = circles.colliders[i].radius + width;
                for (int p = 1; p < points.Count; p++)
                {
                    if (DistanceToLineSquared(circles.colliders[i].center, points[p - 1], points[p]) > reach * reach) continue;
                    parent.fixTrans.GetComponent<FlammableSmoke>().Ignite();
                    break;
                }
            }
        }

        /// <summary>Shoves whatever the ray hit. Light things reach the full speed, heavy ones less.</summary>
        internal static void Shove(RaycastInformation hit, Vec2 direction, Fix speed)
        {
            if (!hit || hit.pp.fixTrans == null || hit.pp.fixTrans.IsDestroyed) return;
            GameObject thing = hit.pp.fixTrans.gameObject;
            var hole = thing.GetComponent<BlackHole>();
            if (hole != null)
            {
                hole.AddForce(direction * speed * HoleShove);
                return;
            }
            var player = thing.GetComponent<PlayerBody>();
            if (player != null)
            {
                player.externalVelocity += direction * speed;
                return;
            }
            IPhysicsCollider solid = hit.pp.monobehaviourCollider;
            if (solid == null || solid.inverseMass <= 0L) return;
            Fix mass = Fix.Min(Fix.One / solid.inverseMass, HeaviestFullShove);
            if (thing.Is(Tag.Platform)) speed *= PlatformShove;
            // "Force" adds exactly this much momentum. The game's "Impulse" would multiply it by 60.
            solid.AddForceAtPosition(direction * speed * mass, hit.nearPos, ForceMode2D.Force);
        }

        private static Shockwave? groundShock;

        /// <summary>The game's own shockwave, small and centred on the ground, so it shoves that platform straight down.</summary>
        internal static void GroundShock(Vec2 at, Fix scale, int owner) => Shock(at, Tuning.Hulk.PoundRange, Tuning.Hulk.PoundPush, Tuning.Hulk.PoundPlatform, scale, owner);

        internal static void Shock(Vec2 at, Fix range, Fix push, Fix platformPush, Fix scale, int owner)
        {
            if (groundShock == null)
            {
                Shockwave like = GameAssets.Prefab<Explosion>("XGunExplosion").GetComponentInChildren<Shockwave>(true);
                var thing = new GameObject("GroundShock");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                groundShock = thing.AddComponent<Shockwave>();
                groundShock.HierarchyNumber = like.HierarchyNumber;
                groundShock.forceCurve01 = like.forceCurve01;
                groundShock.collisionMask = LayerMask.GetMask("Player", "Projectile", "item", "wall", "LethalTerrain");
                groundShock.killAfterOnFrame = true;
            }
            Shockwave wave = FixTransform.InstantiateFixed(groundShock, at);
            wave.radius = range;
            wave.defaultForce = push;
            wave.platformForce = platformPush;
            wave.SetScale(scale);
            wave.SetPlayerId(owner);
        }

        internal static void WaterRing(Vec2 at)
        {
            GameObject ring = GameAssets.Ability("Growth ray").associatedGameObject.GetComponent<ShootScaleChange>().WaterRing;
            Vector3 home = ring.transform.position;
            Object.Instantiate(ring).transform.position = new Vector3(home.x + (float)at.x, home.y, home.z);
            AudioManager.Get().Play("waterExplosion");
        }

        internal static Fix DistanceToLineSquared(Vec2 point, Vec2 a, Vec2 b)
        {
            Vec2 line = b - a;
            Fix length = Vec2.SqrMagnitude(line);
            Fix along = length > 0L ? Fix.Clamp01(Vec2.Dot(point - a, line) / length) : Fix.Zero;
            return Vec2.SqrMagnitude(point - (a + line * along));
        }
    }
}
