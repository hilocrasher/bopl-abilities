using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// A bubble around the place where you stand. What flies at it is thrown back and can then hurt whoever sent it, and
    /// enemies are pushed out. Press again and it bursts, which throws everybody near it away. Beams, blasts and lightning still go through, so it's no place to fall asleep.
    /// </summary>
    internal sealed class ForceDome : HandAbility
    {
        internal const string Name = "Force Dome";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.1;

        internal static GameObject CreateTemplate()
        {
            ForceDome dome = CreateTemplate<ForceDome>(Name, Tuning.ForceDome.Cooldown);
            GloveView.AddTo(dome.gameObject, Artwork.Hands["dome"], new Vector2(1.2f, 0f));
            return dome.gameObject;
        }

        protected override void Fire()
        {
            FixTransform? ground = physics.IsGrounded() ? physics.getAttachedGround().GetComponent<FixTransform>() : null;
            Dome.Open(body.position, ground, Tuning.ForceDome.Size * body.fixtrans.Scale, PlayerId, Button);
            AudioManager.Get().Play("swapIndicator");
        }
    }

    internal sealed class Dome : MonoUpdatable, IListens
    {
        private static readonly Fix Slowest = (Fix)22L, Opening = (Fix)0.12;
        private static readonly List<BoplBody> Things = new List<BoplBody>();
        private static Dome? template;

        private FixTransform place = null!;
        private Anchor anchor;
        private bool anchored;
        private Fix age, size;
        private int owner, button;
        private bool letGo;

        internal float Age => (float)age;
        internal float Left => (float)(Tuning.ForceDome.Lasts - age);
        internal float Size => (float)size;
        internal int Owner => owner;
        /// <summary>Where something bounced off last, and how often that has happened. For the picture.</summary>
        internal Vector2 HitAt { get; private set; }
        internal int Hits { get; private set; }

        internal static void Open(Vec2 at, FixTransform? ground, Fix size, int owner, int button)
        {
            if (template == null)
            {
                var thing = new GameObject("Force dome");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                DomeView.AddTo(thing);
                template = thing.AddComponent<Dome>();
                template.HierarchyNumber = 2;
            }
            Dome dome = FixTransform.InstantiateFixed(template, at);
            dome.size = size;
            dome.owner = owner;
            dome.button = button;
            dome.anchored = ground != null;
            if (ground != null) dome.anchor = new Anchor(ground, at);
        }

        void IListens.Tell(Signs signs) => signs.Mine(ForceDome.Name, owner, (Vector2)place.position, (float)(size + Tuning.ForceDome.BurstRange * (size / Tuning.ForceDome.Size)), Left);

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            if (anchored && !anchor.Gone) place.position = anchor.Place;
            if (GameTime.IsTimeStopped()) return;
            age += dt;
            bool burst = Recall.Pressed(owner, button, ref letGo, place.position);
            if (burst) Burst();
            if (burst || age >= Tuning.ForceDome.Lasts)
            {
                DomeView.Pop((Vector2)place.position, (float)size, owner, transform.GetChild(1).GetComponent<SpriteRenderer>());
                Updater.DestroyFix(gameObject);
                return;
            }
            Fix reach = size * Fix.Min(age / Opening, Fix.One);

            foreach (BoplBody thing in Crowd.Loose(Things))
            {
                Vec2 out_ = thing.position - place.position;
                Fix distance = Vec2.Magnitude(out_);
                if (distance >= reach || distance < (Fix)0.3) continue;
                // Rock and Shield are players. Your own side may come in.
                if (thing.gameObject.layer == LayerMask.NameToLayer("Player") && Crowd.Friends(owner, Crowd.IdOf(thing.GetFixTransform()))) continue;
                out_ /= distance;
                Vec2 speed = thing.velocity;
                Fix inwards = -Vec2.Dot(speed, out_);
                if (inwards <= 0L) continue;
                speed += out_ * (inwards * (Fix)2L);
                Fix fast = Vec2.Magnitude(speed);
                if (fast < Slowest) speed = out_ * Slowest;
                thing.velocity = speed;
                if (thing.TryGetComponent(out Projectile shot)) shot.canHurtOwner = true;
                Hits++;
                HitAt = (Vector2)(place.position + out_ * size);
                AudioManager.Get().Play("rockBounce");
            }

            foreach (FixTransform body in Crowd.Players())
            {
                if (!body.TryGetComponent(out PlayerBody player) || Crowd.Friends(owner, Crowd.IdOf(body))) continue;
                if (body.TryGetComponent(out Ability form) && !form.isPushable) continue;
                Vec2 out_ = body.position - place.position;
                Fix distance = Vec2.Magnitude(out_), edge = reach + (Fix)0.8;
                if (distance >= edge || distance < (Fix)0.1) continue;
                out_ /= distance;
                Fix inwards = -Vec2.Dot(player.selfImposedVelocity, out_);
                if (inwards > 0L) player.selfImposedVelocity += out_ * inwards;
                player.externalVelocity += out_ * (Tuning.ForceDome.Push * dt);
            }
        }

        /// <summary>Everybody and everything loose near the rim flies off, and what flies can hurt whoever sent it.</summary>
        private void Burst()
        {
            Fix reach = size + Tuning.ForceDome.BurstRange * (size / Tuning.ForceDome.Size);
            foreach (BoplBody thing in Crowd.Loose(Things))
            {
                Vec2 out_ = thing.position - place.position;
                Fix distance = Vec2.Magnitude(out_);
                if (distance >= reach || distance < (Fix)0.3 || thing.gameObject.layer == LayerMask.NameToLayer("Player")) continue;
                thing.velocity = out_ / distance * Tuning.ForceDome.Burst;
                if (thing.TryGetComponent(out Projectile shot)) shot.canHurtOwner = true;
            }
            foreach (FixTransform body in Crowd.Players().ToArray())
            {
                if (Crowd.Friends(owner, Crowd.IdOf(body))) continue;
                Vec2 out_ = body.position - place.position;
                Fix distance = Vec2.Magnitude(out_);
                if (distance >= reach || distance < (Fix)0.1) continue;
                Crowd.Knock(body, out_ / distance * Tuning.ForceDome.Burst);
            }
            AudioManager.Get().Play("swapIndicator");
        }
    }
}
