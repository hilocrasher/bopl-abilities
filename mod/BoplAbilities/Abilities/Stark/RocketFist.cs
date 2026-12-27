using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>The glove flies off as a giant fist. It takes whoever it hits along for a ride, and punches platforms.</summary>
    internal sealed class RocketFist : HandAbility
    {
        internal const string Name = "Rocket Fist";

        protected override Fix WindUp => (Fix)0.14;
        protected override Fix Recover => (Fix)0.22;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<RocketFist>(Name, Tuning.RocketFist.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_stark"), new Vector2(1.2f, 0f));
            return template;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            FlyingFist.Launch(Thrown.Hand(body.position, Aim, scale), Aim, scale, Haste, PlayerId);
            AudioManager.Get().Play("dash");
        }
    }

    internal sealed class FlyingFist : Thrown, IWarns
    {
        private static FlyingFist? template;

        public Vec2 way;
        public Fix speed;
        private Fix flown, held;
        private int prey = -1;

        internal bool Holds => prey >= 0;

        internal static void Launch(Vec2 at, Vec2 way, Fix scale, Fix haste, int owner)
        {
            if (template == null)
            {
                template = Template<FlyingFist>("Rocket fist", Fix.Zero);
                More.BallView.AddTo(template.gameObject, Artwork.Gear("rocket_fist"), More.BallView.Spin.Along, new Color32(0xFF, 0xB4, 0x3D, 255));
            }
            FlyingFist fist = Throw(template, at, way * Tuning.RocketFist.Speed * haste, scale, (Fix)0.62, owner);
            fist.way = way;
            fist.speed = Tuning.RocketFist.Speed * haste;
        }

        void IWarns.Warn(Signs signs) { if (!Holds) signs.Spot(RocketFist.Name, owner, (Vector2)place.position, (Vector2)Speed, 1.7f * (float)Scale, 0f, 0.7f, 0.8f); }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (Holds) { if (it.gameObject.Is(Tag.Platform)) LetGo(); return; }
            if (IsPlayer(hit))
            {
                if (Crowd.Friends(owner, Crowd.IdOf(it)) || it.TryGetComponent(out Ability form) && !form.isPushable || !it.TryGetComponent(out PlayerBody _)) { Bump(hit, it); return; }
                prey = Crowd.IdOf(it);
                way = Vec2.NormalizedSafe(way + Vec2.up * (Fix)0.28); // off the ground with them
                AudioManager.Get().Play("slimeLand");
                return;
            }
            Bump(hit, it);
        }

        /// <summary>It punches what it can't carry.</summary>
        private void Bump(CollisionInformation hit, FixTransform it)
        {
            RaycastInformation there = Ray.First(body.position - way * (Fix)0.5, way, (Fix)3L * Scale, Ray.SolidMask(water: false), gameObject.GetInstanceID());
            Effects.Shove(there, way, Tuning.RocketFist.Punch);
            End();
        }

        private void LetGo()
        {
            FixTransform? body = Crowd.Body(prey, this.body.position);
            if (body != null) Crowd.Knock(body, way * Tuning.RocketFist.CarrySpeed * (Fix)0.6);
            End();
        }

        private void End()
        {
            Puffs.Splash("Fist gone", (Vector2)body.position, (float)Scale, new Color32(0xFF, 0xC8, 0x46, 255), 9, GetComponent<SpriteRenderer>());
            AudioManager.Get().Play("rockBounce");
            Gone();
        }

        public override void UpdateSim(Fix dt)
        {
            if (spent || GameTime.IsTimeStopped() || body.IsBeingHeld()) return;
            if (!Holds)
            {
                if (Vec2.SqrMagnitude(body.velocity) > Fix.One) way = Vec2.NormalizedSafe(body.velocity); // gusts and domes may turn it around
                flown += Vec2.Magnitude(body.velocity) * dt;
                if (flown > Tuning.RocketFist.Range * Scale) End();
                return;
            }
            held += dt;
            FixTransform? it = Crowd.Body(prey, body.position);
            if (it == null || PlayerHandler.Get().GetPlayer(prey) is not { IsAlive: true }) { End(); return; }
            Vec2 speed = way * Tuning.RocketFist.CarrySpeed;
            body.velocity = speed;
            Vec2 to = body.position + way * ((Fix)1.3 * Scale);
            // Blinked, teleported or stuck behind something: then it lost them.
            if (held >= Tuning.RocketFist.Carry || Vec2.Distance(it.position, body.position) > (Fix)5L * Scale || Landing.InTheWay(to, (Fix)0.6 * Scale, null) != null) { LetGo(); return; }
            Crowd.Put(it, to, speed);
        }
    }
}
