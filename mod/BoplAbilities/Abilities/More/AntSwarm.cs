using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// Flying ants that chase the nearest enemy. They're slower than somebody who runs, they don't last long, and any
    /// blast scatters them. A shot takes a third of them. Platforms are in their way like for everybody else.
    /// </summary>
    internal sealed class AntSwarm : HandAbility
    {
        internal const string Name = "Ant Swarm";

        protected override Fix WindUp => (Fix)0.12;
        protected override Fix Recover => (Fix)0.2;

        internal static GameObject CreateTemplate()
        {
            AntSwarm ants = CreateTemplate<AntSwarm>(Name, Tuning.AntSwarm.Cooldown);
            GloveView.AddTo(ants.gameObject, Artwork.Hands["ants"], new Vector2(1.3f, 0f));
            return ants.gameObject;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            Swarm.Release(Thrown.Hand(body.position, Aim, scale), Aim, scale, Haste, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class Swarm : Thrown
    {
        private static readonly Fix Radius = (Fix)0.7, Turning = (Fix)0.085;
        private static Swarm? template;

        public Fix haste = Fix.One, age;
        /// <summary>How many shots they can take.</summary>
        public int lives = 3;
        private Fix safe;
        private Strike? bite;

        internal float Age => (float)age;
        internal int Lives => lives;
        internal float Left => (float)(Tuning.AntSwarm.Lasts - age);

        internal static void Release(Vec2 at, Vec2 way, Fix scale, Fix haste, int owner)
        {
            if (template == null)
            {
                template = Template<Swarm>("Ant swarm", Fix.Zero);
                SwarmView.AddTo(template.gameObject);
            }
            Swarm swarm = Throw(template, at, way * Tuning.AntSwarm.Speed * haste, scale, Radius, owner);
            swarm.haste = haste;
        }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (hit.layer == LayerMask.NameToLayer("Explosion")) spent = true;
            else if (hit.layer == LayerMask.NameToLayer("Projectile") && safe <= 0L)
            {
                safe = (Fix)0.15;
                if (--lives <= 0) spent = true;
            }
        }

        public override void UpdateSim(Fix dt)
        {
            bool frozen = GameTime.IsTimeStopped();
            if (bite == null && !frozen) bite = Strike.Begin(this, AntSwarm.Name, owner, new Vec2(Tuning.AntSwarm.Size, Tuning.AntSwarm.Size), Scale, Fix.Zero);
            bite?.SetDeadly(!frozen);
            if (frozen) return;
            age += dt;
            safe -= dt;
            if (spent || age >= Tuning.AntSwarm.Lasts)
            {
                SwarmView.Scatter((Vector2)body.position, (float)Scale, lives, GetComponent<SpriteRenderer>());
                bite?.End();
                Gone();
                return;
            }
            bite!.Place(body.position, Vec2.up, Vec2.up);
            if (body.IsBeingHeld()) return;
            FixTransform? enemy = Crowd.Enemy(owner, body.position, Tuning.AntSwarm.Sight, inSight: false);
            Vec2 speed = body.velocity;
            Vec2 way = enemy != null ? Vec2.NormalizedSafe(enemy.position - body.position) : Vec2.NormalizedSafe(speed);
            body.velocity = speed + (way * Tuning.AntSwarm.Speed * haste - speed) * Turning;
        }
    }
}
