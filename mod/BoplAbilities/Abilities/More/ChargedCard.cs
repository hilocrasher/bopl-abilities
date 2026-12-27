using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// Hold a playing card to charge it, let go to throw it. It bursts on the first player or platform it touches and
    /// knocks them away. The longer it was held, the harder. It never kills by itself: the water does.
    /// </summary>
    internal sealed class ChargedCard : HandAbility
    {
        internal const string Name = "Charged Card";

        private Fix power;

        protected override Fix WindUp => (Fix)0.08;
        protected override Fix Recover => (Fix)0.14;

        /// <summary>From 0 to 1 while the button is held.</summary>
        internal Fix Power => Fix.Min(Held / Fix.Max(Tuning.ChargedCard.FullCharge, (Fix)0.05), Fix.One);
        internal override float Charge => (float)Power;

        internal static GameObject CreateTemplate()
        {
            ChargedCard card = CreateTemplate<ChargedCard>(Name, Tuning.ChargedCard.Cooldown);
            GloveView.AddTo(card.gameObject, Artwork.Hands["card"], Vector2.zero);
            CardInHand.AddTo(card.gameObject);
            return card.gameObject;
        }

        protected override void Fire()
        {
            if (!Repeating) power = Power; // thrown again by the Workshop, it's as strong as the first one
            Fix scale = body.fixtrans.Scale;
            FlyingCard.Throw(Thrown.Hand(body.position, Aim, scale), Aim * Tuning.ChargedCard.Speed * Haste, scale, power, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class FlyingCard : Thrown
    {
        private static readonly Fix Radius = (Fix)0.55, Weight = (Fix)0.2;
        /// <summary>Whoever stands on something is lifted off at least this steeply. Otherwise they'd just stay on it.</summary>
        private static readonly Fix Lift = (Fix)0.35;
        /// <summary>A middle-sized platform. Bigger ones move less.</summary>
        private static readonly Fix UsualPlatform = (Fix)60L;
        /// <summary>A boulder still gets the full speed, anything heavier less.</summary>
        private static readonly Fix HeaviestThing = (Fix)12L;
        private static FlyingCard? template;

        /// <summary>Public, so copies from the Duplicator keep them.</summary>
        public Fix power;
        public Vec2 flying;
        private FixTransform? found;
        internal static string LastHit = ""; // for tests
        private Vec2 at;

        internal static void Throw(Vec2 from, Vec2 velocity, Fix scale, Fix power, int owner)
        {
            if (template == null)
            {
                template = Template<FlyingCard>("Charged card", Weight);
                CardView.AddTo(template.gameObject);
            }
            FlyingCard card = Throw(template, from, velocity, scale, Radius, owner);
            card.power = power;
            card.flying = velocity; // it may touch something before its first tick
        }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (it.GetComponent<Thrown>() is FlyingCard) return;
            // Nothing may be shoved while the physics is still busy with it, so the burst is in the next tick.
            spent = true;
            found = it;
            at = hit.contactPoint;
        }

        public override void UpdateSim(Fix dt)
        {
            // A copy has no place in the physics yet in its first tick.
            if (!spent) { if (body.HasBeenInitialized) flying = body.velocity; return; }
            Burst();
            Gone();
        }

        private static Fix Between(Fix weakest, Fix strongest, Fix power) => weakest + (strongest - weakest) * power;

        private void Burst()
        {
            Fix push = Between(Tuning.ChargedCard.PushMin, Tuning.ChargedCard.PushMax, power) * Scale;
            Fix reach = Between(Tuning.ChargedCard.ReachMin, Tuning.ChargedCard.ReachMax, power) * Scale;
            Vec2 way = Vec2.NormalizedSafe(flying);
            FixTransform? hit = found != null && !found.IsDestroyed && found.gameObject.activeInHierarchy ? found : null;
            LastHit = hit == null ? "nothing" : hit.name;
            if (hit != null)
            {
                if (way == Vec2.zero) way = Vec2.NormalizedSafe(hit.position - body.position);
                if (hit.gameObject.Is(Tag.Platform)) Shove(hit, way, Between(Tuning.ChargedCard.PlatformMin, Tuning.ChargedCard.PlatformMax, power) * Scale);
                else Knock(hit, way, push);
            }

            // Whoever is close gets some of it too, less the further away they are.
            foreach (FixTransform player in Crowd.Players().ToArray())
                if (player != hit && Crowd.IdOf(player) != owner) Splash(player, way, push, reach);
            foreach (BoplBody thing in Crowd.Loose(Things))
            {
                FixTransform it = thing.GetFixTransform();
                if (thing != body && it != hit && it.gameObject.layer != LayerMask.NameToLayer("Player") && !it.TryGetComponent(out FlyingCard _)) Splash(it, way, push, reach);
            }
            Effects.LightSmoke(at - way * (reach * (Fix)0.5), at + way * (reach * (Fix)0.5), reach * (Fix)0.5);

            CardBurst.Show((Vector2)at, (Vector2)way, (float)Scale, (float)power, (float)reach, GetComponent<SpriteRenderer>());
            AudioManager.Get().Play(power > (Fix)0.55 ? "swapIndicator" : "rockBounce");
            if (power > (Fix)0.55) AudioManager.Get().Play("debris");
        }

        private static readonly System.Collections.Generic.List<BoplBody> Things = new System.Collections.Generic.List<BoplBody>();

        private void Splash(FixTransform it, Vec2 way, Fix push, Fix reach)
        {
            Vec2 off = it.position - at;
            Fix distance = Fix.Max(Vec2.Magnitude(off) - it.Scale * (Fix)1.2, Fix.Zero); // from the edge of a slime
            if (distance >= reach) return;
            Knock(it, Vec2.NormalizedSafe(Vec2.NormalizedSafe(off) + way), push * (Fix.One - distance / reach * (Fix)0.6));
        }

        /// <summary>Brings a player or a loose thing up to this speed. Two cards at once don't add up.</summary>
        private static void Knock(FixTransform it, Vec2 way, Fix speed)
        {
            if (way == Vec2.zero) return;
            if (it.TryGetComponent(out PlayerBody player))
            {
                if (it.TryGetComponent(out Hulk _)) speed *= Tuning.Hulk.PushedBy;
                if (it.TryGetComponent(out PlayerPhysics legs) && legs.IsGrounded())
                {
                    Vec2 up = legs.getAttachedGround().currentNormal(player);
                    Fix steep = Vec2.Dot(way, up);
                    if (steep < Lift) way = Vec2.NormalizedSafe(way + up * (Lift - steep));
                }
                Fix has = Vec2.Dot(player.externalVelocity, way);
                if (has < speed) Crowd.Knock(it, way * (speed - has));
                return;
            }
            // What is fixed to a platform stays there.
            if (!it.TryGetComponent(out BoplBody thing) || thing.InverseMass <= 0L || thing.GetComponent<IPlatformAttachable>() is { } fixture && !(fixture is Arrow)) return;
            speed *= Fix.Min(Fix.One, HeaviestThing * thing.InverseMass);
            Fix already = Vec2.Dot(thing.velocity, way);
            if (already < speed) thing.velocity += way * (speed - already);
        }

        private void Shove(FixTransform platform, Vec2 way, Fix speed)
        {
            var solid = platform.GetComponent<IPhysicsCollider>();
            if (solid == null || solid.inverseMass <= 0L || !platform.TryGetComponent(out BoplBody it)) return;
            speed *= Fix.Min(Fix.One, UsualPlatform * solid.inverseMass);
            Fix has = Vec2.Dot(it.velocity, way);
            // "Force" adds exactly this much momentum. The game's "Impulse" would multiply it by 60.
            if (has < speed) solid.AddForceAtPosition(way * ((speed - has) / solid.inverseMass), at, ForceMode2D.Force);
        }
    }
}
