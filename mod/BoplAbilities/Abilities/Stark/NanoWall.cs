using System.Collections.Generic;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>A wall in front of your hand. Shots bounce off, enemies can't get through. Press again and it flies off and takes them along.</summary>
    internal sealed class NanoWall : HandAbility
    {
        internal const string Name = "Nano Wall";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.12;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<NanoWall>(Name, Tuning.NanoWall.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_stark"), new Vector2(1.2f, 0f));
            return template;
        }

        protected override void Fire()
        {
            FixTransform? ground = physics.IsGrounded() ? physics.getAttachedGround().GetComponent<FixTransform>() : null;
            Wall.Build(body.position + Aim * ((Fix)2.7 * body.fixtrans.Scale), Aim, ground, body.fixtrans.Scale, PlayerId, Button);
            AudioManager.Get().Play("transform3");
        }
    }

    internal sealed class Wall : Device, IListens, IWired
    {
        private static readonly List<BoplBody> Things = new List<BoplBody>();
        private static readonly Fix Slowest = (Fix)24L, Thick = (Fix)0.8, Grow = (Fix)0.12;
        /// <summary>Honeycomb: seven in front, six behind them in the gaps.</summary>
        private const int Front = 7, Cells = 13;

        private Anchor anchor;
        private bool anchored;
        private Vec2 way;
        private float bump;

        internal bool Flying { get; private set; }
        internal Fix FlyingFor { get; private set; }
        internal int Hits { get; private set; }

        internal static void Build(Vec2 at, Vec2 way, FixTransform? ground, Fix scale, int owner, int button)
        {
            foreach (Wall old in Every<Wall>()) if (old.owner == owner) old.Crumble();
            var cells = new (string, int)[Cells];
            for (int i = 0; i < Cells; i++) cells[i] = ("nano_cell", i < Front ? 7 : 6);
            Wall wall = Put<Wall>(at, owner, scale, cells);
            wall.way = way;
            wall.button = button;
            wall.anchored = ground != null;
            if (ground != null) wall.anchor = new Anchor(ground, at);
        }

        private Fix Half => Tuning.NanoWall.Height * scale * Fix.Min(age / Grow, Fix.One);

        void IListens.Tell(Signs signs) => signs.Mine(NanoWall.Name, owner, Spot, (float)Tuning.NanoWall.Height * Size, (float)(Tuning.NanoWall.Lasts - age));

        /// <summary>How far in front of the wall something is, and whether it's in its way at all.</summary>
        private bool Before(Vec2 at, Fix room, out Fix front)
        {
            Vec2 there = at - place.position;
            front = Vec2.Dot(there, way);
            return Fix.Abs(there.x * -way.y + there.y * way.x) < Half + room;
        }

        /// <summary>Does it stop a flash or a shot that isn't a body of the game?</summary>
        internal static bool Between(Vec2 a, Vec2 b)
        {
            foreach (Wall wall in Every<Wall>())
                if (wall.Before((a + b) * (Fix)0.5, Fix.Zero, out _) && wall.Before(a, (Fix)3L, out Fix one) && wall.Before(b, (Fix)3L, out Fix other) && (one > 0L) != (other > 0L)) return true;
            return false;
        }

        public void Fry() => Crumble();

        protected override void Tick(Fix dt)
        {
            if (anchored && anchor.Gone) anchored = false;
            if (anchored && !Flying) place.position = anchor.Place;
            if (!Flying && Recall.Pressed(owner, button, ref letGo, place.position))
            {
                Flying = true;
                AudioManager.Get().Play("dash");
            }
            Vec2 speed = Vec2.zero;
            if (Flying)
            {
                FlyingFor += dt;
                speed = way * Tuning.NanoWall.Ram;
                place.position += speed * dt;
                if (FlyingFor >= Tuning.NanoWall.RamTime || Landing.InTheWay(place.position, (Fix)0.2, null) != null && FlyingFor > (Fix)0.15) { Crumble(); return; }
            }
            else if (age >= Tuning.NanoWall.Lasts) { Crumble(); return; }

            foreach (BoplBody thing in Crowd.Loose(Things))
            {
                if (!Before(thing.position, (Fix)0.3 * scale, out Fix front)) continue;
                if (thing.gameObject.layer == LayerMask.NameToLayer("Player") && Crowd.Friends(owner, Crowd.IdOf(thing.GetFixTransform()))) continue;
                Vec2 towards = thing.velocity - speed;
                Fix along = Vec2.Dot(towards, way), next = front + along * dt;
                // Your own shots go through from behind.
                bool mine = along > 0L && front < Thick && Owns(thing);
                bool comes = Fix.Abs(front) < Thick * scale || front > 0L != next > 0L;
                if (!comes || mine || along == Fix.Zero || along > 0L == front > 0L) continue;
                Vec2 back = front > 0L ? way : -way;
                thing.velocity = speed + towards - way * (along * (Fix)2L);
                if (Vec2.SqrMagnitude(thing.velocity) < Slowest * Slowest) thing.velocity = back * Slowest + speed;
                if (thing.TryGetComponent(out Projectile shot)) shot.canHurtOwner = true;
                Hit();
            }

            foreach (FixTransform body in Crowd.Players())
            {
                if (!body.TryGetComponent(out PlayerBody person) || Crowd.Friends(owner, Crowd.IdOf(body))) continue;
                if (body.TryGetComponent(out Ability form) && !form.isPushable || !Before(body.position, (Fix)0.7 * scale, out Fix front)) continue;
                Fix room = Thick * scale + (Fix)0.9;
                if (Fix.Abs(front) > room) continue;
                if (Flying)
                {
                    if (front < -(Fix)0.4) continue;
                    if (person.externalVelocity.x * way.x + person.externalVelocity.y * way.y > Tuning.NanoWall.Ram * (Fix)0.8) continue;
                    Crowd.Knock(body, way * Tuning.NanoWall.Ram + Vec2.up * (Fix)5L);
                    Hit();
                    continue;
                }
                Vec2 away = front >= 0L ? way : -way;
                Fix inwards = -Vec2.Dot(person.selfImposedVelocity, away);
                if (inwards > 0L) person.selfImposedVelocity += away * inwards;
                person.externalVelocity += away * ((Fix)120L * dt);
            }
        }

        private bool Owns(BoplBody thing)
        {
            if (thing.TryGetComponent(out Thrown thrown)) return Crowd.Friends(owner, thrown.owner);
            return thing.TryGetComponent(out Item item) && item.OwnerId > 0 && Crowd.Friends(owner, item.OwnerId);
        }

        private void Hit()
        {
            Hits++;
            bump = 1f;
            AudioManager.Get().Play("rockBounce");
        }

        private void Crumble()
        {
            var across = new Vector2(-(float)way.y, (float)way.x);
            for (int i = 0; i < 9; i++)
                Puffs.Begin("Wall bit", 0.45f).Add(Artwork.Gear("nano_cell"), Spot + across * ((i - 4) / 4f * (float)Half), (Vector2)way * (Flying ? 14f : 3f) + Random.insideUnitCircle * 9f, Color.white, 0.42f * Size, 0f, Like, 6);
            AudioManager.Get().Play("debris");
            Gone();
        }

        private void LateUpdate()
        {
            bump = Mathf.Max(0f, bump - Time.deltaTime * 5f);
            var front = (Vector2)way;
            var across = new Vector2(-front.y, front.x);
            float half = (float)Half, left = (float)(Tuning.NanoWall.Lasts - age), angle = Mathf.Atan2(front.y, front.x) * Mathf.Rad2Deg;
            float seen = left < 0.8f && !Flying ? 0.6f + 0.4f * Mathf.Sin(Time.time * 30f) : 1f;
            for (int i = 0; i < looks.Length; i++)
            {
                bool behind = i >= Front;
                float t = behind ? (i - Front + 0.5f) / (Front - 1f) * 2f - 1f : i / (Front - 1f) * 2f - 1f, cell = half * 0.92f / (Front - 1f) * 2f;
                // Bent a little, like a shield, with the ends towards its owner. The cells lie edge to edge.
                looks[i].transform.position = Spot + across * (t * half * 0.92f) - front * ((t * t * 0.55f - bump * 0.22f * Mathf.Cos(t * 1.5f)) * Size + (behind ? cell * 0.866f : 0f));
                looks[i].transform.rotation = Quaternion.Euler(0f, 0f, angle + 30f + t * 10f);
                looks[i].transform.localScale = Vector3.one * (cell / 0.93f * Mathf.Clamp01((Age - 0.014f * Mathf.Abs(t) * 6f - (behind ? 0.05f : 0f)) / 0.1f) * (1f + 0.1f * bump));
                // A shine that keeps running up the wall, brighter for a moment when something hits it.
                float shine = Mathf.Clamp01(Mathf.Sin(Time.time * 5f - t * 3f) * 1.6f - 0.6f) + bump;
                Color tint = Seen(seen);
                float dim = Mathf.Lerp(behind ? 0.66f : 0.84f, 1f, shine);
                looks[i].color = new Color(tint.r * dim, tint.g * Mathf.Lerp(dim, 1f, 0.35f), tint.b * Mathf.Lerp(dim, 1f, 0.6f), tint.a);
            }
        }
    }
}
