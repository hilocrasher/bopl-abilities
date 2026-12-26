using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.More
{
    /// <summary>A copy of you hops away while you can't be seen for a moment. Whoever touches or shoots the copy finds out what's in it, and so does everybody near it when you press again.</summary>
    internal sealed class Decoy : HandAbility
    {
        internal const string Name = "Decoy";
        /// <summary>The game ends invisibility after this many seconds.</summary>
        private static readonly Fix FullInvisibility = (Fix)5L;

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.1;

        internal static GameObject CreateTemplate()
        {
            Decoy decoy = CreateTemplate<Decoy>(Name, Tuning.Decoy.Cooldown);
            GloveView.AddTo(decoy.gameObject, Artwork.Hands["decoy"], new Vector2(1.2f, 0f));
            return decoy.gameObject;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            Fix way = Aim.x < 0L ? -Fix.One : Fix.One;
            DecoySlime.Send(body.position, new Vec2(way * Tuning.Decoy.Speed * Haste, Aim.y * (Fix)12L + (Fix)6L), way, scale, PlayerId, ability.GetSlimeController(), Button);
            if (Repeating) return;
            player.isInvisible = true;
            player.timeSpentInvisible = Fix.Max(FullInvisibility - Tuning.Decoy.Hidden, Fix.Zero);
            AudioManager.Get().Play("transform1");
        }
    }

    internal sealed class DecoySlime : Thrown, IWarns, IListens
    {
        private static readonly Fix Radius = (Fix)0.95, Weight = (Fix)6L, HopEvery = (Fix)0.12, HopSpeed = (Fix)17L;
        private static DecoySlime? template;

        /// <summary>Public, so copies from the Duplicator keep running the same way.</summary>
        public Fix way, age;
        public int button = -1;
        private Fix sinceHop;
        private bool standing, letGo;

        internal static void Send(Vec2 at, Vec2 velocity, Fix way, Fix scale, int owner, SlimeController like, int button)
        {
            if (template == null)
            {
                template = Template<DecoySlime>("Decoy", Weight);
                DecoyView.AddTo(template.gameObject);
            }
            DecoySlime decoy = Throw(template, at, velocity, scale, Radius, owner);
            decoy.way = way;
            decoy.button = button;
            decoy.GetComponent<DecoyView>().Wear(like);
        }

        // A slime that never shoots gives itself away sooner or later.
        void IWarns.Warn(Signs signs) => signs.Spot(Decoy.Name, owner, (Vector2)body.position, (Vector2)body.velocity, 1.2f + (float)age * 0.4f, 0f, 1f, Mathf.Clamp01(0.2f + (float)age * 0.4f));

        void IListens.Tell(Signs signs) => signs.Mine(Decoy.Name, owner, (Vector2)body.position, 6.4f * (float)(Tuning.Decoy.ExplosionSize * place.Scale), (float)(Tuning.Decoy.Lasts - age));

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (it.gameObject.Is(Tag.Platform)) { standing = true; return; }
            if (IsPlayer(hit) ? !Crowd.Friends(owner, Crowd.IdOf(it)) : IsDeadly(hit)) spent = true;
        }

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStopped()) return;
            // Its owner may set it off as well.
            if (Recall.Pressed(owner, button, ref letGo, body.position)) spent = true;
            if (spent)
            {
                Puffs.Splash("Decoy goo", (Vector2)body.position, 2.1f * (float)Scale, SentryView.TeamColor(owner), 26, GetComponent<SpriteRenderer>());
                HeldExplosion.Spawn(body.position, Tuning.Decoy.ExplosionSize * Scale, owner, Decoy.Name);
                Gone();
                return;
            }
            age += dt;
            if (age >= Tuning.Decoy.Lasts)
            {
                Puffs.Splash("Decoy gone", (Vector2)body.position, (float)Scale, Color.white, 9, GetComponent<SpriteRenderer>());
                Gone();
                return;
            }
            body.angularVelocity = Fix.Zero;
            place.rotation = Fix.Zero;
            sinceHop += dt;
            if (standing && sinceHop >= HopEvery && !body.IsBeingHeld())
            {
                // It turns around at the edge, like somebody who wants to stay alive.
                Vec2 ahead = body.position + new Vec2(way * (Fix)4L * Scale, Fix.Zero);
                if (!Ray.First(ahead, Vec2.down, (Fix)9L * Scale, 1 << LayerMask.NameToLayer("wall"), 0)) way = -way;
                body.velocity = new Vec2(way * Tuning.Decoy.Speed, HopSpeed);
                sinceHop = Fix.Zero;
            }
            standing = false;
        }
    }
}
