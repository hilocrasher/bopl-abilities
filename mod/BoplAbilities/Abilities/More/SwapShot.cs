using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// Throws a ball that makes you change places with whatever it hits: a player, a grenade, a rock. You take over each
    /// other's speed too, so swapping while you fall towards the water is a nasty present. The ball bounces off a platform once.
    /// </summary>
    internal sealed class SwapShot : HandAbility
    {
        internal const string Name = "Swap Shot";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.12;

        internal static GameObject CreateTemplate()
        {
            SwapShot shot = CreateTemplate<SwapShot>(Name, Tuning.SwapShot.Cooldown);
            GloveView.AddTo(shot.gameObject, Artwork.Hands["swap"], new Vector2(1.35f, 0f));
            return shot.gameObject;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            SwapBall.Throw(Thrown.Hand(body.position, Aim, scale), Aim * Tuning.SwapShot.Speed * Haste, scale, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class SwapBall : Thrown
    {
        private static readonly Fix Radius = (Fix)0.6, Weight = (Fix)0.35;
        private static SwapBall? template;

        private static readonly Fix Again = (Fix)0.1;
        /// <summary>Public, so copies from the Duplicator keep them.</summary>
        public bool bounced;
        public Fix sinceBounce;
        private FixTransform? found;
        /// <summary>Public, so copies from the Duplicator know it as well.</summary>
        public Vec2 flying;
        private Vec2 wall;
        private bool turning;

        internal static void Throw(Vec2 at, Vec2 velocity, Fix scale, int owner)
        {
            if (template == null)
            {
                template = Template<SwapBall>("Swap ball", Weight);
                BallView.AddTo(template.gameObject, Artwork.SwapBall, BallView.Spin.Round, new Color32(0xC9, 0x8C, 0xFF, 255));
            }
            Throw(template, at, velocity, scale, Radius, owner).flying = velocity; // it may touch a platform before its first tick
        }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (it.gameObject.Is(Tag.Platform))
            {
                if (turning || bounced && sinceBounce < Again) return;
                if (bounced) { Fizzle(); return; }
                // The bounce itself is in the next tick, when the physics has let go of it.
                turning = true;
                wall = it.TryGetComponent(out StickyRoundedRectangle edge) ? edge.currentNormal(hit.contactPoint) : Vec2.NormalizedSafe(body.position - hit.contactPoint);
                return;
            }
            if (it.GetComponent<Thrown>() is SwapBall) return;
            bool loose = it.TryGetComponent(out BoplBody thing) && !thing.IsBeingHeld() && thing.GetComponent<IPlatformAttachable>() == null;
            if (!IsPlayer(hit) && !loose) return;
            // Nothing may jump around while the physics is still busy with it, so the swap is in the next tick.
            spent = true;
            found = it;
        }

        public override void UpdateSim(Fix dt)
        {
            if (!spent)
            {
                sinceBounce += dt;
                if (turning)
                {
                    turning = false;
                    bounced = true;
                    sinceBounce = Fix.Zero;
                    Fix into = Vec2.Dot(flying, wall);
                    if (into < 0L) flying -= wall * (into * (Fix)2L);
                    body.velocity = flying;
                    Puffs.Begin("Swap bounce", 0.25f).Add(Artwork.Ripple, (Vector2)body.position, Vector2.zero, new Color32(0xC9, 0x8C, 0xFF, 255), 0.7f, 2.4f, GetComponent<SpriteRenderer>(), 3);
                    AudioManager.Get().Play("rockBounce");
                }
                flying = body.velocity;
                return;
            }
            FixTransform? me = Crowd.Body(owner, body.position);
            if (found == null || found.IsDestroyed || !found.gameObject.activeInHierarchy || me == null) { Fizzle(); return; }
            Vec2 here = me.position, there = found.position, mine = Crowd.Speed(me), theirs = Crowd.Speed(found);
            Crowd.Put(me, there, theirs);
            Crowd.Put(found, here, mine);
            SwapFlash.Show((Vector2)here, (Vector2)there, (float)Scale, GetComponent<SpriteRenderer>());
            AudioManager.Get().Play("teleport2");
            Gone();
        }

        private void Fizzle()
        {
            Puffs.Splash("Swap fizzle", (Vector2)body.position, (float)Scale, new Color32(0xC9, 0x8C, 0xFF, 255), 7, GetComponent<SpriteRenderer>());
            AudioManager.Get().Play("smallError");
            Gone();
        }
    }
}
