using BoplAbilities.Abilities.Gear;
using BoplAbilities.Abilities.More;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Military
{
    /// <summary>Throw a flare. Where it lands, a plane comes over and drops a line of bombs in the direction you threw.</summary>
    internal sealed class Airstrike : HandAbility
    {
        internal const string Name = "Airstrike";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.12;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Airstrike>(Name, Tuning.Airstrike.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_army"), new Vector2(1.2f, 0f));
            return template;
        }

        protected override void Fire()
        {
            Flare.Throw(Thrown.Hand(body.position, Aim, body.fixtrans.Scale), Aim * Tuning.Airstrike.ThrowSpeed * Haste, body.fixtrans.Scale, PlayerId, Aim.x < 0L ? -Fix.One : Fix.One);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class Flare : Thrown
    {
        private static Flare? template;
        public Fix side;

        internal static void Throw(Vec2 at, Vec2 velocity, Fix scale, int owner, Fix side)
        {
            if (template == null)
            {
                template = Template<Flare>("Flare", (Fix)0.9);
                BallView.AddTo(template.gameObject, Artwork.Gear("flare"), BallView.Spin.Round, new Color32(0xFF, 0x5A, 0x4A, 255));
            }
            Throw(template, at, velocity, scale, (Fix)0.45, owner).side = side;
        }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (!it.gameObject.Is(Tag.Platform)) return;
            AirRaid.Call(hit.contactPoint, it, Scale, owner, side);
            Gone();
        }
    }

    internal sealed class AirRaid : Device, IWarns, IListens
    {
        private Anchor anchor;
        private Fix side, middle;
        private int dropped;
        private float untilSmoke;

        internal int Dropped => dropped;
        private Fix First => Tuning.Airstrike.Delay;
        private Fix Reach => (Fix)5.4 * Tuning.Airstrike.ExplosionSize * scale;

        internal static void Call(Vec2 at, FixTransform platform, Fix scale, int owner, Fix side)
        {
            AirRaid raid = Put<AirRaid>(at, owner, scale, ("flare", 6), ("plane", 20));
            raid.anchor = new Anchor(platform, at);
            raid.side = side;
            raid.middle = at.x;
            AudioManager.Get().Play("swapIndicator");
        }

        /// <summary>Right under the top of what the camera shows. Only the picture, the bombs always come from the same height.</summary>
        private static float High()
        {
            float top = (float)SceneBounds.Camera_YMax;
            if (Camera.main is { orthographic: true } camera) top = Mathf.Min(top, camera.transform.position.y + camera.orthographicSize);
            return top - 3.2f;
        }

        private Fix Landing(int number) => middle + side * Tuning.Airstrike.Gap * scale * ((Fix)number - (Fix)(Tuning.Airstrike.Bombs - 1) * (Fix)0.5);

        void IListens.Tell(Signs signs) => signs.Mine(Airstrike.Name, owner, Spot, 9f, 1f);
        void IWarns.Warn(Signs signs)
        {
            Fix top = SceneBounds.Camera_YMax + (Fix)4L;
            for (int i = dropped; i < Tuning.Airstrike.Bombs; i++)
            {
                RaycastInformation hit = Ray.First(new Vec2(Landing(i), top), Vec2.down, top - SceneBounds.WaterHeight, 1 << LayerMask.NameToLayer("wall"), 0);
                if (!hit) continue;
                float lands = (float)(First + Tuning.Airstrike.Between * (Fix)i - age + hit.nearDist / Tuning.Airstrike.Speed);
                signs.Spot(Airstrike.Name, -1, (Vector2)hit.nearPos, Vector2.zero, (float)Reach, Mathf.Max(0f, lands - 0.15f), lands + 0.2f);
            }
        }

        protected override void Tick(Fix dt)
        {
            if (!anchor.Gone && !anchor.Hidden) place.position = anchor.Place;
            if (dropped < Tuning.Airstrike.Bombs && age >= First + Tuning.Airstrike.Between * (Fix)dropped)
            {
                // Bombs keep some of the plane's speed, so they start a bit before the place they fall on.
                Fix top = SceneBounds.Camera_YMax + (Fix)4L, drift = side * (Fix)7L;
                Fix fall = (top - place.position.y) / Tuning.Airstrike.Speed;
                Shell bomb = Shell.Fire(Airstrike.Name, "bomb", new Vec2(Landing(dropped) - drift * fall, top), new Vec2(drift, -Tuning.Airstrike.Speed), Fix.Zero, (Fix)0.5, scale, owner, Tuning.Airstrike.ExplosionSize, (Fix)0.3, null);
                bomb.life = (Fix)4L;
                dropped++;
                AudioManager.Get().Play("throwSmallItem");
            }
            if (age >= First + Tuning.Airstrike.Between * (Fix)Tuning.Airstrike.Bombs + (Fix)1.2) Gone();
        }

        private void LateUpdate()
        {
            bool waiting = dropped < Tuning.Airstrike.Bombs;
            looks[0].enabled = waiting && (anchor.Gone || !anchor.Hidden);
            looks[0].transform.position = Spot + new Vector2(0f, 0.35f) * Size;
            looks[0].transform.rotation = Quaternion.Euler(0f, 0f, 70f);
            // The plane is over the first place when the first bomb falls.
            float start = (float)Landing(0), end = (float)Landing(Tuning.Airstrike.Bombs - 1), way = (float)side;
            float t = (Age - (float)First) / (float)(Tuning.Airstrike.Between * (Fix)(Tuning.Airstrike.Bombs - 1)), fast = Mathf.Max(28f, Mathf.Abs(end - start) / (float)(Tuning.Airstrike.Between * (Fix)(Tuning.Airstrike.Bombs - 1)));
            float x = start + (Age - (float)First) * fast * way;
            looks[1].enabled = t > -4f;
            looks[1].transform.position = new Vector2(x, High() + 0.3f * Mathf.Sin(Age * 5f));
            looks[1].transform.localScale = new Vector3(way, 1f, 1f) * 1.7f;
            looks[1].transform.rotation = Quaternion.Euler(0f, 0f, 2.5f * Mathf.Sin(Age * 4f));
            untilSmoke -= Time.deltaTime;
            if (!waiting || untilSmoke > 0f || GameTime.IsTimeStopped() || !looks[0].enabled) return;
            untilSmoke = 0.05f;
            Puffs.Begin("Flare smoke", 0.9f).Add(Artwork.Smoke, Spot + new Vector2(0f, 0.8f) * Size, new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(6f, 9f)), new Color(1f, 0.36f, 0.3f, 0.8f), 0.45f * Size, 1.7f * Size, looks[0], 1);
        }
    }

    /// <summary>Hold to move the mark further away, let go and a big shell comes down on it. Roofs help.</summary>
    internal sealed class Mortar : HandAbility
    {
        internal const string Name = "Mortar";
        private SpriteRenderer mark = null!;

        protected override Fix WindUp => (Fix)0.1;
        protected override Fix Recover => (Fix)0.3;
        /// <summary>The tube always points up, a little to the side you aim at.</summary>
        internal override Vec2 Pointing => Vec2.NormalizedSafe(new Vec2(Side * (Fix)0.45, Fix.One));
        private Fix Side => Aim.x < 0L ? -Fix.One : Fix.One;

        internal Fix Target
        {
            get
            {
                Fix far = Fix.Lerp(Tuning.Mortar.Near, Tuning.Mortar.Far, Fix.Clamp01((Held - WindUp) * Haste / Tuning.Mortar.HoldTime));
                return body.position.x + Side * far;
            }
        }

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Mortar>(Name, Tuning.Mortar.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_mortar"), new Vector2(1.9f, 0.1f));
            Parts.Picture(template, "mark", Artwork.Target, template.GetComponent<SpriteRenderer>(), 15);
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            mark = transform.Find("mark").GetComponent<SpriteRenderer>();
        }

        protected override void Fire()
        {
            MortarFlight.Begin(body.position, Target, body.fixtrans.Scale, PlayerId, Haste);
            if (!Repeating && !physics.IsGrounded()) body.selfImposedVelocity += Vec2.down * (Fix)12L;
            Vector2 up = (Vector2)Pointing, from = (Vector2)body.position + up * 2.2f * (float)body.fixtrans.Scale;
            Puffs.Begin("Muzzle", 0.18f).Add(Artwork.Bang, from, up * 5f, Color.white, 0.25f, 0.65f, sprite, 7);
            Puffs.Begin("Shell up", 0.4f).Add(Artwork.Gear("bomb_up"), from, up * 85f, Color.white, 1f, 0.8f, sprite, 6);
            AudioManager.Get().Play("explosion");
        }

        private void LateUpdate()
        {
            mark.enabled = !Fired && sprite.color.a > 0.3f;
            if (!mark.enabled) return;
            Vector2 at = MortarFlight.Lands(Target);
            mark.transform.position = at;
            mark.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 80f);
            mark.transform.localScale = Vector3.one * (1.9f + 0.12f * Mathf.Sin(Time.time * 12f)) / Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));
            mark.color = new Color(1f, 0.85f, 0.3f, 0.9f);
        }
    }

    internal sealed class MortarFlight : Device, IWarns, IListens
    {
        private Fix haste = Fix.One;

        internal static void Begin(Vec2 from, Fix x, Fix scale, int owner, Fix haste)
        {
            MortarFlight flight = Put<MortarFlight>(new Vec2(x, from.y), owner, scale, ("mortar_mark", 15));
            flight.haste = haste;
        }

        /// <summary>Where something that falls from the sky there would hit.</summary>
        internal static Vector2 Lands(Fix x)
        {
            Fix top = SceneBounds.Camera_YMax + (Fix)3L;
            RaycastInformation hit = Ray.First(new Vec2(x, top), Vec2.down, top - SceneBounds.WaterHeight, 1 << LayerMask.NameToLayer("wall"), 0);
            return hit ? (Vector2)hit.nearPos : new Vector2((float)x, (float)SceneBounds.WaterHeight);
        }

        private float Reach => 5.4f * (float)(Tuning.Mortar.ExplosionSize * scale);

        void IListens.Tell(Signs signs) => signs.Mine(Mortar.Name, owner, Lands(place.position.x), 0f, 1f);
        void IWarns.Warn(Signs signs)
        {
            Vector2 at = Lands(place.position.x);
            float lands = (float)(Tuning.Mortar.Flight / haste - age) + ((float)SceneBounds.Camera_YMax + 3f - at.y) / (float)(Tuning.Mortar.Speed * haste);
            signs.Spot(Mortar.Name, -1, at, Vector2.zero, Reach, Mathf.Max(0f, lands - 0.15f), lands + 0.25f);
        }

        protected override void Tick(Fix dt)
        {
            if (age < Tuning.Mortar.Flight / haste) return;
            Shell shell = Shell.Fire(Mortar.Name, "bomb", new Vec2(place.position.x, SceneBounds.Camera_YMax + (Fix)3L), Vec2.down * Tuning.Mortar.Speed * haste, Fix.Zero, (Fix)0.6, scale, owner, Tuning.Mortar.ExplosionSize, (Fix)0.8, new Color32(0x8D, 0x93, 0x9C, 255));
            shell.life = (Fix)4L;
            Gone();
        }

        private void LateUpdate()
        {
            float all = (float)(Tuning.Mortar.Flight / haste), t = Mathf.Clamp01(Age / all);
            looks[0].transform.position = Lands(place.position.x);
            looks[0].transform.localScale = Vector3.one * Mathf.Lerp(2.6f, 1.5f, t) * Size;
            looks[0].transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 60f);
            looks[0].color = Seen(0.65f + 0.35f * Mathf.Sin(Time.time * Mathf.Lerp(10f, 40f, t)));
        }
    }
}
