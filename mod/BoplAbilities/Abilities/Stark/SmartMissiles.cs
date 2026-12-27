using System.Collections.Generic;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>Aim at somebody to mark them, up to three times. Let go, and every mark gets a missile that finds its own way.</summary>
    internal sealed class SmartMissiles : HandAbility
    {
        internal const string Name = "Smart Missiles";
        internal const int Missiles = 3;
        /// <summary>Half of the cone in which it notices somebody, as a cosine. About 16 degrees.</summary>
        private static readonly Fix Cone = (Fix)0.96, Fan = (Fix)0.3;

        private readonly List<int> marks = new List<int>();
        private Fix looking;
        private readonly SpriteRenderer[] rings = new SpriteRenderer[Missiles];

        internal IReadOnlyList<int> Marks => marks;
        protected override Fix WindUp => (Fix)0.12;
        protected override Fix Recover => (Fix)0.25;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<SmartMissiles>(Name, Tuning.SmartMissiles.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_pod"), new Vector2(1.25f, 0.3f));
            for (int i = 0; i < Missiles; i++) Parts.Picture(template, "mark" + i, Artwork.Target, template.GetComponent<SpriteRenderer>(), 14);
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < Missiles; i++) rings[i] = transform.Find("mark" + i).GetComponent<SpriteRenderer>();
        }

        protected override void Enter()
        {
            marks.Clear();
            looking = Fix.Zero;
            base.Enter();
        }

        public override void UpdateSim(Fix dt)
        {
            base.UpdateSim(dt);
            if (Fired || marks.Count >= Missiles || !gameObject.activeInHierarchy || GameTime.IsTimeStoppedFor(PlayerId)) return;
            FixTransform? best = null;
            Fix straightest = Cone;
            foreach (FixTransform other in Crowd.Players())
            {
                int id = Crowd.IdOf(other);
                if (Crowd.Friends(PlayerId, id) || PlayerHandler.Get().GetPlayer(id) is not { IsAlive: true, isInvisible: false }) continue;
                Vec2 there = other.position - body.position;
                Fix far = Vec2.Magnitude(there);
                if (far < (Fix)0.5 || far > Tuning.SmartMissiles.Range) continue;
                Fix straight = Vec2.Dot(there / far, Aim);
                if (straight <= straightest || !Crowd.Sees(body.position, other.position)) continue;
                straightest = straight;
                best = other;
            }
            if (best == null) { looking = Fix.Zero; return; }
            looking += dt * Haste;
            if (looking < Tuning.SmartMissiles.MarkTime) return;
            looking = Fix.Zero;
            marks.Add(Crowd.IdOf(best));
            AudioManager.Get().Play("swapIndicator");
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            // They go up a bit first, so none of them ends in the ground next to you.
            Vec2 way = Vec2.NormalizedSafe(Aim + Vec2.up * (Fix)0.5), from = Thrown.Hand(body.position + Vec2.up * ((Fix)0.4 * scale), way, scale);
            for (int i = 0; i < Missiles; i++) Launch(from, Turned(way, Fan * (Fix)(i - 1)), scale, Haste, PlayerId, i < marks.Count ? marks[i] : -1, Name);
            AudioManager.Get().Play("throwSmallItem");
        }

        internal static Vec2 Turned(Vec2 way, Fix by) => Vec2.ComplexMul(way, new Vec2(by));

        internal static void Launch(Vec2 at, Vec2 way, Fix scale, Fix haste, int owner, int target, string from)
        {
            Shell missile = Shell.Fire(from, "smart_missile", at, way * Tuning.SmartMissiles.Speed * haste, Fix.Zero, (Fix)0.42, scale, owner, Tuning.SmartMissiles.ExplosionSize, (Fix)0.35, new Color32(0xE8, 0xEE, 0xF5, 255));
            missile.target = target;
            missile.turn = Tuning.SmartMissiles.Turn;
            missile.life = (Fix)2.6;
        }

        private void LateUpdate()
        {
            for (int i = 0; i < Missiles; i++)
            {
                FixTransform? on = i < marks.Count && !Fired ? Crowd.Body(marks[i], body.position) : null;
                rings[i].enabled = on != null;
                if (on == null) continue;
                rings[i].transform.position = on.transform.position;
                rings[i].transform.rotation = Quaternion.Euler(0f, 0f, Time.time * (i % 2 == 0 ? 130f : -130f) + i * 30f);
                float big = (1.25f + 0.5f * i) / Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));
                rings[i].transform.localScale = Vector3.one * big;
            }
        }
    }
}
