using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.More
{
    /// <summary>Marks a stretch where you aim. A moment later rockets come down on it from the sky, one after the other. A roof helps. The longer you hold, the closer together they fall.</summary>
    internal sealed class RocketRain : HandAbility
    {
        internal const string Name = "Rocket Rain";

        protected override Fix WindUp => (Fix)0.12;
        protected override Fix Recover => (Fix)0.2;

        internal static GameObject CreateTemplate()
        {
            RocketRain rain = CreateTemplate<RocketRain>(Name, Tuning.RocketRain.Cooldown);
            GloveView.AddTo(rain.gameObject, Artwork.Hands["rain"], new Vector2(1.35f, 0.1f));
            SpotsView.AddTo(rain.gameObject);
            return rain.gameObject;
        }

        protected override void Fire()
        {
            Volley.Call(Middle, Aim.x < 0L ? -Fix.One : Fix.One, body.fixtrans.Scale, Haste, PlayerId, Gap);
            AudioManager.Get().Play("reload2");
        }

        /// <summary>Where the middle rocket would come down.</summary>
        internal Fix Middle
        {
            get
            {
                Fix range = Tuning.RocketRain.Range * body.fixtrans.Scale;
                RaycastInformation wall = Ray.First(body.position, Aim, range, 1 << LayerMask.NameToLayer("wall"), 0);
                return wall ? wall.nearPos.x : body.position.x + Aim.x * range;
            }
        }

        /// <summary>From one rocket to the next. It shrinks to half while the button is held.</summary>
        internal Fix Gap => Tuning.RocketRain.Gap * body.fixtrans.Scale * (Fix.One - (Fix)0.5 * Fix.Clamp01((Held - (Fix)0.2) / (Fix)0.6));
    }

    /// <summary>The rockets of one call that are still to come.</summary>
    internal sealed class Volley : MonoUpdatable, IWarns
    {
        private static Volley? template;

        private Fix first, side, scale, haste, age, gap;
        private int owner, sent;

        internal int Sent => sent;
        internal float Age => (float)age;
        internal float X(int number) => (float)Spot(number);
        /// <summary>Half the width of a mark.</summary>
        internal float Half => Mathf.Min(1.6f * (float)scale, (float)gap * 0.55f);

        internal static void Call(Fix x, Fix side, Fix scale, Fix haste, int owner, Fix gap)
        {
            if (template == null)
            {
                var thing = new GameObject("Rocket rain");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                MarksView.AddTo(thing);
                template = thing.AddComponent<Volley>();
                template.HierarchyNumber = 2;
            }
            Volley volley = FixTransform.InstantiateFixed(template, new Vec2(x, Fix.Zero));
            volley.side = side;
            volley.scale = scale;
            volley.haste = haste;
            volley.owner = owner;
            volley.gap = gap;
            volley.first = x - side * gap * (Fix)(Tuning.RocketRain.Rockets - 1) * (Fix)0.5;
        }

        void IWarns.Warn(Signs signs)
        {
            Fix top = SceneBounds.Camera_YMax + (Fix)3L;
            for (int i = sent; i < Tuning.RocketRain.Rockets; i++)
            {
                Fix deep = top - SceneBounds.WaterHeight;
                RaycastInformation hit = Ray.First(new Vec2(Spot(i), top), Vec2.down, deep, 1 << LayerMask.NameToLayer("wall"), 0);
                if (!hit) continue;
                float lands = (float)(Tuning.RocketRain.Delay + Tuning.RocketRain.Between * (Fix)i - age + hit.nearDist / (Tuning.RocketRain.Speed * haste));
                signs.Spot(RocketRain.Name, -1, (Vector2)hit.nearPos, Vector2.zero, Rocket.Reach((float)scale), Mathf.Max(0f, lands - 0.12f), lands + 0.2f);
            }
        }

        private Fix Spot(int number) => first + side * gap * (Fix)number;

        private void Awake() => Updater.RegisterUpdatable(this);

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStopped()) return;
            age += dt;
            if (age < Tuning.RocketRain.Delay + Tuning.RocketRain.Between * (Fix)sent) return;
            Rocket.Drop(new Vec2(Spot(sent), SceneBounds.Camera_YMax + (Fix)3L), scale, haste, owner);
            if (++sent >= Tuning.RocketRain.Rockets) Updater.DestroyFix(gameObject);
        }
    }

    internal sealed class Rocket : MonoUpdatable, IWarns
    {
        private static Rocket? template;
        /// <summary>Five full pushes on one platform would slam it down on whoever hides below.</summary>
        private static readonly Fix RoofShove = (Fix)0.2;

        private FixTransform place = null!;
        private Fix scale, haste;
        private int owner;
        private bool turned;

        internal float Size => (float)scale;
        /// <summary>A Sky Beam has caught it, or it bounced off a Force Dome: it flies back up.</summary>
        internal bool Rising { get; private set; }
        /// <summary>How far its blast reaches. A grenade's reaches about 5.4.</summary>
        internal static float Reach(float scale) => 5.4f * (float)Tuning.RocketRain.ExplosionSize * scale;

        void IWarns.Warn(Signs signs) => signs.Spot(RocketRain.Name, -1, (Vector2)place.position, new Vector2(0f, -(float)(Tuning.RocketRain.Speed * haste)), Reach((float)scale), 0f, 1.5f);

        internal static void Drop(Vec2 at, Fix scale, Fix haste, int owner)
        {
            if (template == null)
            {
                var thing = new GameObject("Rocket");
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                RocketView.AddTo(thing);
                template = thing.AddComponent<Rocket>();
                template.HierarchyNumber = 2;
            }
            Rocket rocket = FixTransform.InstantiateFixed(template, at);
            rocket.scale = scale;
            rocket.haste = haste;
            rocket.owner = owner;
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
            Fix step = Tuning.RocketRain.Speed * haste * dt;
            if (!turned && Dome.Stops(place.position)) turned = true; // back to where it came from
            Rising = turned || Column.Lifts(place.position);
            Vec2 way = Rising ? Vec2.up : Vec2.down;
            RaycastInformation hit = Ray.First(place.position, way, step, Ray.SolidMask(water: false), 0);
            if (hit)
            {
                HeldExplosion.Spawn(hit.nearPos, Tuning.RocketRain.ExplosionSize * scale, owner, RocketRain.Name, RoofShove);
                Updater.DestroyFix(gameObject);
                return;
            }
            place.position += way * step;
            if (place.position.y > SceneBounds.Camera_YMax + (Fix)12L) { Updater.DestroyFix(gameObject); return; }
            if (place.position.y > SceneBounds.WaterHeight) return;
            if (!Constants.isSpaceLevel) Effects.WaterRing(new Vec2(place.position.x, SceneBounds.WaterHeight));
            Updater.DestroyFix(gameObject);
        }
    }
}
