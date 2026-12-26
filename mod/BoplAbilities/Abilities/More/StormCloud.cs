using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.More
{
    /// <summary>Sends out a cloud with a bad temper. It drifts slowly towards the nearest enemy, and every second lightning comes straight down from it, onto the first platform below.</summary>
    internal sealed class StormCloud : HandAbility
    {
        internal const string Name = "Storm Cloud";

        protected override Fix WindUp => (Fix)0.1;
        protected override Fix Recover => (Fix)0.15;

        internal static GameObject CreateTemplate()
        {
            StormCloud storm = CreateTemplate<StormCloud>(Name, Tuning.StormCloud.Cooldown);
            GloveView.AddTo(storm.gameObject, Artwork.Hands["storm"], new Vector2(1.2f, 0f));
            return storm.gameObject;
        }

        protected override void Fire()
        {
            Cloud.Send(body.position, Aim, body.fixtrans.Scale, Haste, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class Cloud : MonoUpdatable, IWarns
    {
        private static readonly Fix FlySpeed = (Fix)34L, BoltTime = (Fix)0.14, BoltWidth = (Fix)0.65, Room = (Fix)1.6;
        private static Cloud? template;

        private FixTransform place = null!;
        private Strike? bolt;
        private Vec2 way;
        private Fix scale, toFly, untilStrike, sinceStrike, haste;
        private int owner, strikesLeft;

        internal float Size => (float)scale;
        /// <summary>0 to 1 while the next lightning builds up.</summary>
        internal float Charge => strikesLeft > 0 && toFly <= 0L ? Mathf.Clamp01(1f - (float)(untilStrike / Tuning.StormCloud.Warning)) : 0f;
        internal int StrikesLeft => strikesLeft;
        /// <summary>It has arrived.</summary>
        internal bool Waiting => toFly <= 0L && sinceStrike > 0L;
        internal Vec2 Below { get; private set; }

        internal static void Send(Vec2 at, Vec2 aim, Fix scale, Fix haste, int owner)
        {
            if (template == null)
            {
                var thing = new GameObject("Storm cloud");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                CloudView.AddTo(thing);
                template = thing.AddComponent<Cloud>();
                template.HierarchyNumber = 2;
            }
            Cloud cloud = FixTransform.InstantiateFixed(template, at);
            cloud.way = aim;
            cloud.scale = scale;
            cloud.haste = haste;
            cloud.owner = owner;
            Fix range = Tuning.StormCloud.Range * scale;
            RaycastInformation wall = Ray.First(at, aim, range + Room * scale, 1 << LayerMask.NameToLayer("wall"), 0);
            cloud.toFly = wall ? Fix.Max(wall.nearDist - Room * scale, (Fix)0.1) : range;
            cloud.strikesLeft = Tuning.StormCloud.Strikes;
            cloud.untilStrike = Tuning.StormCloud.Warning;
            cloud.sinceStrike = (Fix)9L;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            bool frozen = GameTime.IsTimeStopped();
            bolt?.SetDeadly(!frozen);
            if (frozen) return;

            if (toFly > 0L)
            {
                Fix step = Fix.Min(FlySpeed * haste * dt, toFly);
                toFly -= step;
                place.position += way * step;
                return;
            }
            FixTransform? enemy = Crowd.Enemy(owner, place.position, (Fix)200L, inSight: false);
            if (enemy != null && Fix.Abs(enemy.position.x - place.position.x) > (Fix)0.5) way = new Vec2(enemy.position.x < place.position.x ? -Fix.One : Fix.One, Fix.Zero);
            Fix side = way.x < 0L ? -Fix.One : Fix.One;
            Vec2 next = place.position + new Vec2(side * Tuning.StormCloud.Drift * haste * dt, Fix.Zero);
            // It turns around at platforms and at the edge of the screen.
            if (Ray.First(place.position, new Vec2(side, Fix.Zero), Room * scale, 1 << LayerMask.NameToLayer("wall"), 0) || next.x < SceneBounds.Camera_XMin * (Fix)0.55 || next.x > SceneBounds.Camera_XMax * (Fix)0.55) way = new Vec2(-way.x, way.y);
            else place.position = next;

            sinceStrike += dt;
            untilStrike -= dt;
            if (bolt != null && sinceStrike >= BoltTime) { bolt.End(); bolt = null; }
            Below = Ground();
            if (untilStrike > 0L) return;
            if (strikesLeft == 0) { Updater.DestroyFix(gameObject); return; }
            strikesLeft--;
            untilStrike = strikesLeft == 0 ? (Fix)0.4 : Tuning.StormCloud.Every;
            StrikeDown();
        }

        void IWarns.Warn(Signs signs)
        {
            if (strikesLeft == 0) return;
            // Where it will be by then: it finishes its flight first, then it drifts.
            float fly = (float)(toFly / (FlySpeed * haste)), wait = fly + (float)untilStrike;
            Vector2 at = (Vector2)place.position + (Vector2)way * (float)toFly;
            at.x += (way.x < 0L ? -1f : 1f) * (float)(Tuning.StormCloud.Drift * haste) * (wait - fly);
            float deep = toFly > 0L ? 30f : at.y - (float)Below.y;
            signs.Line(StormCloud.Name, -1, at, at + Vector2.down * deep, (float)(BoltWidth * scale) + 0.2f, Mathf.Max(0f, wait - 0.1f), wait + 0.2f);
        }

        /// <summary>Straight down to the first platform, or to the water.</summary>
        private Vec2 Ground()
        {
            Vec2 from = place.position;
            Fix deep = from.y - SceneBounds.WaterHeight;
            RaycastInformation wall = Ray.First(from, Vec2.down, Fix.Max(deep, Fix.One), 1 << LayerMask.NameToLayer("wall"), 0);
            return wall ? wall.nearPos : new Vec2(from.x, SceneBounds.WaterHeight);
        }

        private void StrikeDown()
        {
            Vec2 from = place.position, to = Below;
            Fix length = Fix.Max(from.y - to.y, Fix.One);
            bolt?.End();
            bolt = Strike.Begin(this, StormCloud.Name, owner, new Vec2(BoltWidth, length * (Fix)0.5 / scale), scale, (Fix)30L);
            bolt.HurtsOwnerToo();
            bolt.Place((from + to) * (Fix)0.5, Vec2.up, Vec2.down);
            sinceStrike = Fix.Zero;
            Effects.LightSmoke(from, to, BoltWidth * scale);
            Dome.Charge(from, to);
            if (!Constants.isSpaceLevel && to.y <= SceneBounds.WaterHeight) Effects.WaterRing(to);
            // It comes out of the bottom, not out of the face.
            LightningView.Along(new System.Collections.Generic.List<Vec2> { from + Vec2.down * Fix.Min((Fix)1.5 * scale, length * (Fix)0.5), to }, (float)scale * 1.2f, (float)BoltTime + 0.12f, owner, transform.GetChild(0).GetComponent<SpriteRenderer>());
            AudioManager.Get().Play("lightning");
        }
    }
}
