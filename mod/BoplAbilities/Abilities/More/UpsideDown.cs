using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// For a few seconds, everybody else around this place falls up instead of down, and so does everything loose. It
    /// tears enemies off the ground when it starts, and drops them when it's over. Press again to end it early: then they come down hard.
    /// </summary>
    internal sealed class UpsideDown : HandAbility
    {
        internal const string Name = "Upside Down";

        protected override Fix WindUp => (Fix)0.15;
        protected override Fix Recover => (Fix)0.15;

        internal static GameObject CreateTemplate()
        {
            UpsideDown flip = CreateTemplate<UpsideDown>(Name, Tuning.UpsideDown.Cooldown);
            GloveView.AddTo(flip.gameObject, Artwork.Hands["flip"], new Vector2(1.2f, 0f));
            return flip.gameObject;
        }

        protected override void Fire()
        {
            FlipZone.Open(body.position, Tuning.UpsideDown.Size * body.fixtrans.Scale, PlayerId, Button);
            AudioManager.Get().Play("blackholeNoClap");
        }
    }

    internal sealed class FlipZone : MonoUpdatable, IListens
    {
        private static readonly Fix LeastWeight = (Fix)1.5, Pop = (Fix)9L;
        private static readonly List<FlipZone> All = new List<FlipZone>();
        private static readonly List<BoplBody> Things = new List<BoplBody>();
        private static FlipZone? template;

        private FixTransform place = null!;
        private SpriteRenderer ring = null!;
        private Fix age, size;
        private int owner, button;
        private bool begun, letGo;

        internal float Age => (float)age;
        internal float Left => (float)(Tuning.UpsideDown.Lasts - age);
        internal float Size => (float)size;

        internal static void Open(Vec2 at, Fix size, int owner, int button)
        {
            if (template == null)
            {
                var thing = new GameObject("Upside down");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                FlipView.AddTo(thing);
                template = thing.AddComponent<FlipZone>();
                template.HierarchyNumber = 2;
            }
            FlipZone zone = FixTransform.InstantiateFixed(template, at);
            zone.size = size;
            zone.owner = owner;
            zone.button = button;
            All.RemoveAll(z => z == null || z.IsDestroyed); // from earlier rounds
            All.Add(zone);
        }

        /// <summary>Does this player fall up here?</summary>
        internal static bool Holds(int player, Vec2 at)
        {
            foreach (FlipZone zone in All)
                if (zone != null && !zone.IsDestroyed && zone.begun && !Crowd.Friends(zone.owner, player) && zone.Inside(at)) return true;
            return false;
        }

        void IListens.Tell(Signs signs) => signs.Mine(UpsideDown.Name, owner, (Vector2)place.position, (float)size, Left);

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
            ring = transform.GetChild(1).GetComponent<SpriteRenderer>();
        }

        public override void Init() { }

        private bool Inside(Vec2 at) => Vec2.SqrMagnitude(at - place.position) < size * size;

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStopped()) return;
            age += dt;
            if (age >= Tuning.UpsideDown.Lasts) { Updater.DestroyFix(gameObject); return; }
            if (Recall.Pressed(owner, button, ref letGo, place.position)) { ThrowDown(); Updater.DestroyFix(gameObject); return; }
            if (!begun) { begun = true; TearOff(); }
            Fix gravity = -DetPhysics.Get().gravityAccel;
            foreach (BoplBody thing in Crowd.Loose(Things))
            {
                if (!Inside(thing.position)) continue;
                Fix weight = thing.PhysicsBody().gravityScale;
                if (weight > 0L) thing.velocity += new Vec2(Fix.Zero, (weight + Fix.Max(weight, LeastWeight)) * gravity * dt);
            }
        }

        private void ThrowDown()
        {
            foreach (BoplBody thing in Crowd.Loose(Things))
                if (Inside(thing.position) && thing.PhysicsBody().gravityScale > 0L) thing.velocity = new Vec2(thing.velocity.x, -Tuning.UpsideDown.Slam);
            foreach (FixTransform body in Crowd.Players())
            {
                if (!Inside(body.position) || Crowd.Friends(owner, Crowd.IdOf(body)) || !body.TryGetComponent(out PlayerBody player)) continue;
                if (body.TryGetComponent(out PlayerPhysics legs) && legs.IsGrounded()) continue;
                player.selfImposedVelocity = new Vec2(player.selfImposedVelocity.x, -Tuning.UpsideDown.Slam);
                Puffs.Begin("Thrown down", 0.35f).Add(Artwork.Smoke, (Vector2)body.position + Vector2.up, Vector2.up * 8f, Color.white, 1.8f, 0.4f, ring, 6);
            }
            Puffs.Begin("Flip over", 0.25f).Add(Artwork.FlipRing, (Vector2)place.position, Vector2.zero, Color.white, (float)size, (float)size * 0.6f, ring, 1);
            AudioManager.Get().Play("swapIndicator");
        }

        private void TearOff()
        {
            foreach (FixTransform body in Crowd.Players().ToArray())
            {
                if (!Inside(body.position) || Crowd.Friends(owner, Crowd.IdOf(body))) continue;
                if (!body.TryGetComponent(out PlayerPhysics legs) || !legs.IsGrounded() || body.TryGetComponent(out Ability form) && !form.isPushable) continue;
                if (legs.getAttachedGround().currentNormal(body.position).y < (Fix)0.3) continue; // below a platform they already hang the right way
                Crowd.LetGo(body);
                PlayerBody player = body.GetComponent<PlayerBody>();
                player.selfImposedVelocity = new Vec2(player.selfImposedVelocity.x, Pop);
                player.position += Vec2.up * (Fix)0.2;
            }
        }
    }
}
