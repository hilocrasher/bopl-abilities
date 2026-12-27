using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>Charges in the chest, then a beam as thick as a slime. You can still turn it a little, and it pushes you back.</summary>
    internal sealed class Unibeam : HandAbility
    {
        internal const string Name = "Unibeam";

        private Transform core = null!;
        private float charged;

        protected override Fix WindUp => Tuning.Unibeam.WindUp;
        protected override Fix Recover => Tuning.Unibeam.Lasts + (Fix)0.12;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Unibeam>(Name, Tuning.Unibeam.Cooldown).gameObject;
            Parts.Picture(template, "core", Artwork.Gear("suit_core"), template.GetComponent<SpriteRenderer>(), 3);
            Parts.Picture(template.transform.Find("core").gameObject, "light", Artwork.Orb, template.GetComponent<SpriteRenderer>(), 4);
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            core = transform.Find("core");
        }

        protected override void Fire()
        {
            Beam.Shine(Name, Repeating ? null : this, body.position, Aim, body.fixtrans.Scale, PlayerId, Tuning.Unibeam.Lasts, Tuning.Unibeam.Width, Tuning.Unibeam.Range, Fix.Zero);
            AudioManager.Get().Play("laserShoot");
        }

        protected override bool Carry(Fix dt)
        {
            Vec2 before = Aim;
            UpdateAim();
            Aim = Shell.Steer(before, Aim, Tuning.Unibeam.Turn * dt);
            if (!physics.IsGrounded()) body.selfImposedVelocity -= Aim * (Tuning.Unibeam.Recoil * dt);
            return false;
        }

        private void LateUpdate()
        {
            Vector2 aim = (Vector2)Aim;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (Vector2.Dot(aim, transform.right) >= 0f ? -1f : 1f);
            transform.localScale = scale;
            core.localPosition = new Vector3(0f, -0.35f);
            charged = Fired ? Mathf.Max(0f, charged - Time.deltaTime * 1.6f) : Charge;
            core.localScale = Vector3.one * (0.9f + 0.2f * charged);
            Transform light = core.GetChild(0);
            light.localScale = Vector3.one * (0.25f + 1.05f * charged) * (0.92f + 0.08f * Mathf.Sin(Time.time * 50f));
            var tint = new Color(1f, 1f, 1f, sprite.color.a);
            core.GetComponent<SpriteRenderer>().color = light.GetComponent<SpriteRenderer>().color = tint;
        }
    }

    /// <summary>A thin beam from the wrist that cuts once around you. Platforms stop it.</summary>
    internal sealed class WristLaser : HandAbility
    {
        internal const string Name = "Wrist Laser";

        protected override Fix WindUp => (Fix)0.2;
        protected override Fix Recover => Tuning.WristLaser.Around / Haste + (Fix)0.08;
        /// <summary>The hand goes around with the beam.</summary>
        internal override Vec2 Pointing => Fired && beam != null && !beam.IsDestroyed ? beam.Way : Aim;
        private Beam? beam;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<WristLaser>(Name, Tuning.WristLaser.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_wrist"), new Vector2(1.15f, 0.3f), Artwork.Orb);
            return template;
        }

        protected override void Enter() { beam = null; base.Enter(); }

        protected override void Fire()
        {
            Fix around = Fix.PiTimes2 / (Tuning.WristLaser.Around / Haste) * (Aim.x < 0L ? Fix.One : -Fix.One);
            Beam shot = Beam.Shine(Name, Repeating ? null : this, body.position, Aim, body.fixtrans.Scale, PlayerId, Tuning.WristLaser.Around / Haste, (Fix)0.3, Tuning.WristLaser.Range, around);
            if (!Repeating) beam = shot;
            AudioManager.Get().Play("laserShoot");
        }
    }

    /// <summary>A beam that stays for a moment and kills like the game's explosions do. It follows whoever shoots it, and can go around them.</summary>
    internal sealed class Beam : Device, IWarns
    {
        private CustomAbility? shooter;
        private string from = "";
        private Fix lasts, width, range, around;
        private LineRenderer line = null!;
        private float shown;

        internal Vec2 Way { get; private set; }
        internal float Length { get; private set; }

        internal static Beam Shine(string from, CustomAbility? shooter, Vec2 at, Vec2 way, Fix scale, int owner, Fix lasts, Fix width, Fix range, Fix around)
        {
            Beam beam = Put<Beam>(at, owner, scale);
            beam.from = from;
            beam.shooter = shooter;
            beam.Way = way;
            beam.lasts = lasts;
            beam.width = width;
            beam.range = range;
            beam.around = around;
            beam.strike = Strike.Begin(beam, from, owner, new Vec2(width, Fix.One), scale, (Fix)34L);
            beam.Reach();
            return beam;
        }

        void IWarns.Warn(Signs signs)
        {
            Vector2 way = (Vector2)Way;
            if (around == Fix.Zero) signs.Line(from, owner, Spot, Spot + way * Length, (float)width * Size + 0.7f, 0f, (float)(lasts - age));
            else signs.Spot(from, owner, Spot, Vector2.zero, (float)range * Size, 0f, (float)(lasts - age));
        }

        protected override void Awake()
        {
            base.Awake();
            line = LightningView.Line(gameObject, "Beam", Like, AnimationCurve.Linear(0f, 0.75f, 0.12f, 1f), 7);
            line.numCapVertices = 8;
        }

        protected override void Tick(Fix dt)
        {
            if (age >= lasts || shooter != null && !shooter.gameObject.activeInHierarchy) { Gone(); return; }
            if (shooter != null)
            {
                place.position = shooter.GetComponent<FixTransform>().position;
                if (around == Fix.Zero) Way = shooter.Aim;
            }
            if (around != Fix.Zero) Way = Vec2.NormalizedSafe(Vec2.ComplexMul(Way, new Vec2(around * dt)));
            RaycastInformation wall = Reach();
            if (around == Fix.Zero) Effects.Shove(wall, Way, Tuning.Unibeam.Push * dt);
        }

        private RaycastInformation Reach()
        {
            Fix far = range * scale, start = (Fix)0.9 * scale;
            RaycastInformation wall = Ray.First(place.position, Way, far, 1 << LayerMask.NameToLayer("wall") | 1 << LayerMask.NameToLayer("NonLethalTerrain"), 0);
            if (wall) far = Fix.Max(wall.nearDist, start + (Fix)0.4);
            Length = (float)far;
            strike!.Resize(new Vec2(width, (far - start) * (Fix)0.5 / scale));
            strike.Place(place.position + Way * ((far + start) * (Fix)0.5), Way, Way);
            return wall;
        }

        private void LateUpdate()
        {
            shown += Time.deltaTime;
            Vector2 at = shooter != null ? (Vector2)shooter.transform.position : Spot, way = (Vector2)Way;
            float left = Mathf.Clamp01((float)(lasts - age) / 0.12f), grow = Mathf.Clamp01(shown / 0.07f);
            line.SetPosition(0, at + way * 0.9f * Size);
            line.SetPosition(1, at + way * Length);
            line.widthMultiplier = (float)width * 2.5f * Size * Mathf.Min(left, grow) * (1f + 0.07f * Mathf.Sin(Time.time * 70f));
            line.sharedMaterial = GameTime.IsTimeStopped() ? BeamView.Grey : BeamView.Light;
            if (GameTime.IsTimeStopped() || Random.value > 0.5f) return;
            Puffs.Begin("Beam spark", 0.28f).Add(Artwork.Dot, at + way * Length, (Random.insideUnitCircle - way * 0.6f) * 13f, new Color32(0xBF, 0xFA, 0xFF, 255), Random.Range(0.3f, 0.75f) * Size * Mathf.Sqrt((float)width + 0.3f), 0f, Like, 8);
        }
    }
}
