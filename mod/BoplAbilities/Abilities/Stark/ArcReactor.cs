using System.Collections.Generic;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>Throw it onto a platform. Close to it your abilities get ready faster, and enemies get zapped. Press again and it blows up.</summary>
    internal sealed class ArcReactor : HandAbility
    {
        internal const string Name = "Arc Reactor";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.12;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<ArcReactor>(Name, Tuning.ArcReactor.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_stark"), new Vector2(1.2f, 0f));
            return template;
        }

        protected override void Fire()
        {
            ReactorBall.Throw(Thrown.Hand(body.position, Aim, body.fixtrans.Scale), Aim * (Fix)36L * Haste, body.fixtrans.Scale, PlayerId, Button);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class ReactorBall : Thrown
    {
        private static ReactorBall? template;
        public int button;

        internal static void Throw(Vec2 at, Vec2 velocity, Fix scale, int owner, int button)
        {
            if (template == null)
            {
                template = Template<ReactorBall>("Reactor ball", Fix.One);
                More.BallView.AddTo(template.gameObject, Artwork.Gear("reactor_core"), More.BallView.Spin.Round, null);
            }
            Throw(template, at, velocity, scale, (Fix)0.6, owner).button = button;
        }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (!it.gameObject.Is(Tag.Platform)) return;
            Reactor.Build(hit.contactPoint, it, Scale, owner, button);
            Gone();
        }
    }

    internal sealed class Reactor : Device, IListens, IWarns, IWired
    {
        private static readonly Fix Height = (Fix)0.85;
        private Anchor anchor;
        private FixTransform platform = null!;
        private Vec2 localUp;
        private Fix untilZap, fuse;
        private bool lit;

        internal bool Powers { get; private set; }
        internal bool Lit => lit;

        internal static void Build(Vec2 at, FixTransform platform, Fix scale, int owner, int button)
        {
            foreach (Reactor old in Every<Reactor>()) if (old.owner == owner) old.Fizzle();
            Vec2 up = platform.GetComponent<StickyRoundedRectangle>().currentNormal(at), middle = at + up * (Height * scale);
            Reactor reactor = Put<Reactor>(middle, owner, scale, ("reactor_ring", -3), ("reactor", 4), ("reactor_core", 5));
            reactor.anchor = new Anchor(platform, middle);
            reactor.platform = platform;
            reactor.localUp = Vec2.ComplexMul(up, new Vec2(platform.right.x, -platform.right.y));
            reactor.button = button;
            reactor.untilZap = (Fix)0.6;
            AudioManager.Get().Play("loadLightning");
        }

        void IListens.Tell(Signs signs) => signs.Mine(ArcReactor.Name, owner, Spot, 5.4f * (float)Tuning.ArcReactor.ExplosionSize * Size, (float)(Tuning.ArcReactor.Lasts - age));
        void IWarns.Warn(Signs signs)
        {
            if (lit) signs.Spot(ArcReactor.Name, owner, Spot, Vector2.zero, 5.4f * (float)Tuning.ArcReactor.ExplosionSize * Size, Mathf.Max(0f, (float)(Tuning.ArcReactor.Fuse - fuse) - 0.1f), (float)(Tuning.ArcReactor.Fuse - fuse) + 0.2f);
            else signs.Spot(ArcReactor.Name, owner, Spot, Vector2.zero, (float)Tuning.ArcReactor.ZapRange * Size, Mathf.Max(0f, (float)untilZap), (float)untilZap + 1f, 0.5f);
        }

        public void Fry() => Fizzle();

        private void Fizzle()
        {
            Puffs.Splash("Reactor gone", Spot, Size, new Color32(0x9F, 0xF6, 0xFF, 255), 9, looks[1]);
            Gone();
        }

        protected override void Tick(Fix dt)
        {
            if (anchor.Gone) { Gone(); return; }
            foreach (SpriteRenderer look in looks) look.enabled = !anchor.Hidden;
            if (anchor.Hidden) return;
            place.position = anchor.Place;
            if (lit)
            {
                fuse += dt;
                if (fuse < Tuning.ArcReactor.Fuse) return;
                HeldExplosion.Spawn(place.position, Tuning.ArcReactor.ExplosionSize * scale, owner, ArcReactor.Name);
                Gone();
                return;
            }
            if (Recall.Pressed(owner, button, ref letGo, place.position) || WasHit((Fix)0.85 * scale))
            {
                lit = true;
                AudioManager.Get().Play("loadLightning");
                return;
            }
            if (age >= Tuning.ArcReactor.Lasts) { Fizzle(); return; }

            Powers = false;
            FixTransform? mine = Crowd.Body(owner, place.position);
            if (mine != null && Vec2.Distance(mine.position, place.position) < Tuning.ArcReactor.Range * scale && Crowd.SlimeOf(mine) is { } slime)
            {
                Powers = true;
                Fix[] ready = Recall.Timers(slime);
                for (int i = 0; i < ready.Length; i++) ready[i] += Tuning.ArcReactor.Power * dt;
            }

            untilZap -= dt;
            if (untilZap > 0L) return;
            FixTransform? enemy = Crowd.Enemy(owner, place.position, Tuning.ArcReactor.ZapRange * scale, inSight: true);
            if (enemy == null) return;
            untilZap = Tuning.ArcReactor.ZapEvery;
            Vec2 away = Vec2.NormalizedSafe(enemy.position - place.position);
            LightningView.Along(new List<Vec2> { place.position, enemy.position }, 0.8f * Size, 0.2f, owner, looks[1]);
            Crowd.Knock(enemy, away * (Fix)24L + Vec2.up * (Fix)6L);
            Dazed.Hit(enemy, (Fix)0.35);
            AudioManager.Get().Play("lightning");
        }

        private void LateUpdate()
        {
            Vector2 up = (Vector2)Vec2.ComplexMul(localUp, platform != null ? platform.right : Vec2.right);
            float angle = Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg - 90f, born = Mathf.SmoothStep(0f, 1f, Age / 0.18f);
            float hurry = lit ? Mathf.Clamp01((float)(fuse / Tuning.ArcReactor.Fuse)) : 0f, beat = 0.5f + 0.5f * Mathf.Sin(Time.time * (lit ? 42f : Powers ? 12f : 5f));
            looks[0].transform.localScale = Vector3.one * (float)Tuning.ArcReactor.Range * Size * born * (1f + 0.012f * beat);
            looks[0].transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 14f);
            looks[0].color = Seen((Powers ? 0.5f + 0.2f * beat : 0.28f) * (1f - hurry));
            looks[1].transform.rotation = looks[2].transform.rotation = Quaternion.Euler(0f, 0f, angle);
            looks[1].transform.localScale = Vector3.one * Size * born * (1f + 0.25f * hurry);
            looks[2].transform.localScale = Vector3.one * Size * born * (0.92f + 0.1f * beat + 0.55f * hurry);
            looks[2].color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.45f), hurry * beat);
        }
    }
}
