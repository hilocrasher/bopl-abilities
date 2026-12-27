using System.Collections.Generic;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>Who and what is on the map right now, whatever a player has turned into.</summary>
    internal static class Crowd
    {
        private static readonly List<FixTransform> Bodies = new List<FixTransform>();

        /// <summary>Everything loose that a push can move: what was thrown, shot or torn off. No platforms.</summary>
        internal static List<BoplBody> Loose(List<BoplBody> into)
        {
            into.Clear();
            DetPhysics world = DetPhysics.Get();
            for (int i = 0; i < world.circles.Length; i++) AddLoose(world.circles.physicsParents[i], into);
            for (int i = 0; i < world.boxes.Length; i++) AddLoose(world.boxes.physicsParents[i], into);
            for (int i = 0; i < world.roundedRects.Length; i++) AddLoose(world.roundedRects.physicsParents[i], into);
            return into;
        }

        private static void AddLoose(PhysicsParent thing, List<BoplBody> into)
        {
            if (!Colliders.Active(thing) || thing.fixTrans == null || thing.fixTrans.IsDestroyed) return;
            var body = thing.fixTrans.GetComponent<BoplBody>();
            if (body == null || !body.HasBeenInitialized || body.IsBeingHeld() || body.InverseMass <= 0L || body.gameObject.Is(Tag.Platform) || into.Contains(body)) return;
            // Spikes, engines and coils sit on a platform. So do arrows that have landed.
            if (body.GetComponent<IPlatformAttachable>() is { } fixture && !(fixture is Arrow arrow && arrow.IsEnabled())) return;
            into.Add(body);
        }

        /// <summary>Every slime on the map, or the ability it has turned into.</summary>
        internal static List<FixTransform> Players()
        {
            Bodies.Clear();
            DetPhysics world = DetPhysics.Get();
            for (int i = 0; i < world.circles.Length; i++) AddPlayer(world.circles.physicsParents[i]);
            for (int i = 0; i < world.boxes.Length; i++) AddPlayer(world.boxes.physicsParents[i]);
            for (int i = 0; i < world.roundedRects.Length; i++) AddPlayer(world.roundedRects.physicsParents[i]);
            return Bodies;
        }

        private static void AddPlayer(PhysicsParent thing)
        {
            if (!Colliders.Active(thing) || thing.fixTrans == null || thing.fixTrans.IsDestroyed) return;
            if (thing.fixTrans.gameObject.layer != LayerMask.NameToLayer("Player") || Bodies.Contains(thing.fixTrans)) return;
            if (thing.fixTrans.GetComponent<PlayerCollision>() != null) Bodies.Add(thing.fixTrans);
        }

        internal static int IdOf(FixTransform player) => player.GetComponent<IPlayerIdHolder>()?.GetPlayerId() ?? -1;

        internal static SlimeController? SlimeOf(FixTransform player) =>
            player.TryGetComponent(out SlimeController slime) ? slime : player.TryGetComponent(out Ability form) ? form.GetSlimeController() : null;

        internal static bool Friends(int one, int other)
        {
            if (one == other) return true;
            Player? a = PlayerHandler.Get().GetPlayer(one), b = PlayerHandler.Get().GetPlayer(other);
            return a != null && b != null && a.Team == b.Team;
        }

        /// <summary>The body of this player that's closest, in case the Duplicator has made more of them.</summary>
        internal static FixTransform? Body(int player, Vec2 near) => Nearest(near, Fix.MaxValue, false, body => IdOf(body) == player);

        /// <summary>The closest enemy somebody could see from here. Nobody sees invisible players.</summary>
        internal static FixTransform? Enemy(int of, Vec2 from, Fix range, bool inSight) => Nearest(from, range, inSight, body =>
        {
            int id = IdOf(body);
            Player? player = PlayerHandler.Get().GetPlayer(id);
            return player != null && player.IsAlive && !player.isInvisible && !Friends(of, id);
        });

        private static FixTransform? Nearest(Vec2 from, Fix range, bool inSight, System.Func<FixTransform, bool> wanted)
        {
            FixTransform? best = null;
            Fix closest = range;
            foreach (FixTransform body in Players())
            {
                if (!wanted(body)) continue;
                Fix distance = Vec2.Distance(body.position, from);
                if (distance >= closest || inSight && !Sees(from, body.position)) continue;
                closest = distance;
                best = body;
            }
            return best;
        }

        /// <summary>No platform in between.</summary>
        internal static bool Sees(Vec2 from, Vec2 to)
        {
            Vec2 way = to - from;
            Fix far = Vec2.Magnitude(way);
            return far < (Fix)0.1 || !Ray.First(from, way / far, far, 1 << LayerMask.NameToLayer("wall"), shooter: 0);
        }

        internal static Vec2 Speed(FixTransform thing)
        {
            if (thing.TryGetComponent(out BoplBody loose)) return loose.velocity;
            if (!thing.TryGetComponent(out PlayerBody body)) return Vec2.zero;
            if (thing.TryGetComponent(out PlayerPhysics legs) && legs.IsGrounded())
            {
                Vec2 up = legs.getAttachedGround().currentNormal(body);
                return new Vec2(up.y, -up.x) * legs.groundedSpeed;
            }
            return body.Velocity;
        }

        /// <summary>Throws a player off their feet and away. Forms that nothing can push stay where they are.</summary>
        internal static void Knock(FixTransform player, Vec2 speed)
        {
            if (!player.TryGetComponent(out PlayerBody body) || player.TryGetComponent(out Ability form) && !form.isPushable) return;
            if (player.TryGetComponent(out PlayerPhysics legs) && legs.IsGrounded())
            {
                Vec2 up = legs.getAttachedGround().currentNormal(body.position);
                LetGo(player);
                body.position += up * (Fix)0.2;
                body.selfImposedVelocity = up * (Fix)8L;
            }
            body.externalVelocity += speed;
        }

        /// <summary>Takes a player off whatever they stand on. They keep their speed.</summary>
        internal static void LetGo(FixTransform player)
        {
            if (!player.TryGetComponent(out PlayerPhysics legs) || !legs.IsGrounded()) return;
            Vec2 speed = Speed(player);
            legs.UnGround(nullRotation: true, playSoundEffect: false);
            player.GetComponent<PlayerBody>().selfImposedVelocity = speed;
        }

        /// <summary>Puts a player or a loose thing somewhere else, at a speed.</summary>
        internal static void Put(FixTransform thing, Vec2 to, Vec2 speed)
        {
            if (thing.TryGetComponent(out PlayerBody body))
            {
                if (body.ropeBody != null && body.ropeBody.enabled) body.AttachRope(null, body.topAttachment);
                LetGo(thing);
                body.selfImposedVelocity = speed;
                body.externalVelocity = Vec2.zero;
            }
            else if (thing.TryGetComponent(out BoplBody loose)) loose.velocity = speed;
            thing.position = to;
            thing.transform.position = (Vector3)to;
            thing.GetComponent<IPhysicsCollider>()?.UpdatePhysicsPositions();
        }
    }

    /// <summary>Something an ability has left on the map. The test arena clears it away.</summary>
    internal interface IPlaced { }

    /// <summary>A form that can shrug off what would kill it. Water and holes still get everybody.</summary>
    internal interface IUntouchable
    {
        bool Shrugs(int killer);
    }

    [HarmonyLib.HarmonyPatch(typeof(PlayerCollision), nameof(PlayerCollision.killPlayer))]
    internal static class Untouched
    {
        private static bool Prefix(PlayerCollision __instance, int killerId, bool ignoreInvulnerability, ref bool __result)
        {
            if (!ignoreInvulnerability && Abilities.Stark.Armor.Takes(__instance)) { __result = false; return false; }
            if (ignoreInvulnerability || !__instance.TryGetComponent(out IUntouchable form) || !form.Shrugs(killerId)) return true;
            __result = false;
            return false;
        }
    }
}
