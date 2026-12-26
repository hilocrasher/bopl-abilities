using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// A column of light comes down where you aim. It lifts everybody and everything in it, you too, and when it goes out
    /// it throws them back down hard and shakes the ground below. It sweeps slowly the way you aimed and carries them along;
    /// aimed straight up it stays. Platforms stay where they are.
    /// </summary>
    internal sealed class SkyBeam : HandAbility
    {
        internal const string Name = "Sky Beam";

        protected override Fix WindUp => (Fix)0.12;
        protected override Fix Recover => (Fix)0.15;

        internal static GameObject CreateTemplate()
        {
            SkyBeam beam = CreateTemplate<SkyBeam>(Name, Tuning.SkyBeam.Cooldown);
            GloveView.AddTo(beam.gameObject, Artwork.Hands["sky"], new Vector2(1.2f, 0f));
            return beam.gameObject;
        }

        protected override void Fire()
        {
            Fix range = Tuning.SkyBeam.Range * body.fixtrans.Scale;
            RaycastInformation wall = Ray.First(body.position, Aim, range, 1 << LayerMask.NameToLayer("wall"), 0);
            Column.Open(wall ? wall.nearPos : body.position + Aim * range, Tuning.SkyBeam.Width * body.fixtrans.Scale, PlayerId, Aim.x * Tuning.SkyBeam.Sweep);
            AudioManager.Get().Play("swapIndicator");
        }
    }

    internal sealed class Column : MonoUpdatable, IPlaced
    {
        private static readonly Fix Lift = (Fix)0.14;
        private static readonly List<BoplBody> Things = new List<BoplBody>();
        private static readonly List<Column> All = new List<Column>();
        private static Column? template;

        private FixTransform place = null!;
        private Fix age, half, level, sweep;
        private int owner;

        internal float Age => (float)age;
        internal float Half => (float)half;

        internal static void Open(Vec2 at, Fix half, int owner, Fix sweep = default)
        {
            if (template == null)
            {
                var thing = new GameObject("Sky beam");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                ColumnView.AddTo(thing);
                template = thing.AddComponent<Column>();
                template.HierarchyNumber = 2;
            }
            Column column = FixTransform.InstantiateFixed(template, new Vec2(at.x, (Fix)10L));
            column.level = at.y + Fix.One;
            column.half = half;
            column.sweep = sweep;
            column.owner = owner;
            All.RemoveAll(c => c == null || c.IsDestroyed); // from earlier rounds
            All.Add(column);
        }

        /// <summary>Is there light here that lifts things?</summary>
        internal static bool Lifts(Vec2 at)
        {
            foreach (Column column in All)
                if (column != null && !column.IsDestroyed && column.age >= Tuning.SkyBeam.Warning && column.Inside(at)) return true;
            return false;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStopped()) return;
            Fix before = age;
            age += dt;
            Fix on = Tuning.SkyBeam.Warning, off = on + Tuning.SkyBeam.Lasts;
            if (age < on) return;
            if (before < on) AudioManager.Get().Play("blackholeNoClap");
            bool last = age >= off;
            place.position += new Vec2(sweep * dt, Fix.Zero);
            if (!last) LiftOff();
            Fix speed = last ? -Tuning.SkyBeam.Slam : Tuning.SkyBeam.Rise, share = last ? Fix.One : Lift;

            foreach (BoplBody thing in Crowd.Loose(Things))
            {
                if (!Inside(thing.position)) continue;
                Vec2 now = thing.velocity;
                thing.velocity = new Vec2(sweep + (now.x - sweep) * (Fix)0.96, now.y + (speed - now.y) * share);
            }
            foreach (FixTransform body in Crowd.Players())
            {
                if (!Inside(body.position) || !body.TryGetComponent(out PlayerBody player)) continue;
                if (body.TryGetComponent(out PlayerPhysics legs) && legs.IsGrounded()) continue;
                Vec2 now = player.selfImposedVelocity;
                // Its owner can leave as they like. The others have to struggle, or everybody would just step aside.
                bool mine = body.TryGetComponent(out IPlayerIdHolder who) && who.GetPlayerId() == owner;
                player.selfImposedVelocity = new Vec2(mine ? now.x : sweep + (now.x - sweep) * (Fix)0.9, now.y + (speed - now.y) * share);
            }
            if (!last) return;
            ColumnView.Slam(this, (float)half, transform.GetChild(2).GetComponent<SpriteRenderer>());
            if (Ground(out Vec2 ground)) Effects.Shock(ground, Tuning.SkyBeam.ShockRange, Tuning.SkyBeam.ShockPush, Tuning.SkyBeam.ShockPush, half / Tuning.SkyBeam.Width, owner);
            Updater.DestroyFix(gameObject);
        }

        /// <summary>The ground at the height its owner aimed at, or the first below.</summary>
        internal bool Ground(out Vec2 at)
        {
            RaycastInformation hit = Ray.First(new Vec2(place.position.x, level), Vec2.down, (Fix)70L, 1 << LayerMask.NameToLayer("wall"), 0);
            at = hit ? hit.nearPos : new Vec2(place.position.x, SceneBounds.WaterHeight);
            return hit;
        }

        private bool Inside(Vec2 at) => Fix.Abs(at.x - place.position.x) < half;

        /// <summary>Whoever stands in it or walks into it loses the ground under their feet. Those who hang below a platform don't.</summary>
        private void LiftOff()
        {
            foreach (FixTransform body in Crowd.Players().ToArray())
            {
                if (!Inside(body.position) || !body.TryGetComponent(out PlayerPhysics legs) || !legs.IsGrounded()) continue;
                if (body.TryGetComponent(out Ability form) && !form.isPushable) continue;
                if (legs.getAttachedGround().currentNormal(body.position).y < (Fix)0.3) continue;
                Crowd.LetGo(body);
                PlayerBody player = body.GetComponent<PlayerBody>();
                player.selfImposedVelocity = new Vec2(player.selfImposedVelocity.x, (Fix)14L);
                player.position += Vec2.up * (Fix)0.2;
            }
        }
    }
}
