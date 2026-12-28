using System.Collections.Generic;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Military
{
    /// <summary>Takes long to aim, and everybody sees the laser. Then one shot straight across the map.</summary>
    internal sealed class Sniper : HandAbility, IWarns
    {
        internal const string Name = "Sniper";
        private LineRenderer line = null!;

        protected override Fix WindUp => Tuning.Sniper.WindUp;
        protected override Fix Recover => (Fix)0.35;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Sniper>(Name, Tuning.Sniper.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_sniper"), new Vector2(2.35f, 0.1f));
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            line = Parts.Line(gameObject, "laser", 2, AnimationCurve.Constant(0f, 1f, 1f), sprite, 1);
        }

        void IWarns.Warn(Signs signs)
        {
            if (Fired || !gameObject.activeInHierarchy) return;
            Vector2 at = (Vector2)body.position, way = (Vector2)Aim;
            float wait = Mathf.Max(0f, (float)(WindUp - Held));
            signs.Line(Name, PlayerId, at, at + way * Far(at, way), 0.9f, wait, wait + 0.5f, 0.75f);
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            Ray ray = Ray.Cast(body.position, Aim, Tuning.Sniper.Range, gameObject.GetInstanceID());
            SniperShot.Along(ray.Points, scale, PlayerId);
            Effects.LightSmoke(ray, (Fix)0.3);
            Effects.Shove(ray.Hit, ray.Direction, (Fix)30L);
            if (!Repeating) Crowd.Knock(body.fixtrans, Aim * -Tuning.Sniper.Recoil);
            AudioManager.Get().Play("explosion");
        }

        private float Far(Vector2 at, Vector2 way)
        {
            RaycastInformation wall = Ray.First(new Vec2((Fix)at.x, (Fix)at.y), Aim, Tuning.Sniper.Range, 1 << LayerMask.NameToLayer("wall") | 1 << LayerMask.NameToLayer("NonLethalTerrain"), 0);
            return wall ? (float)wall.nearDist : (float)Tuning.Sniper.Range;
        }

        private void LateUpdate()
        {
            line.enabled = !Fired && sprite.color.a > 0.3f;
            if (!line.enabled) return;
            Vector2 at = transform.position, way = (Vector2)Aim;
            float size = Mathf.Abs(transform.lossyScale.y);
            line.SetPosition(0, at + way * 2.8f * size);
            line.SetPosition(1, at + way * Mathf.Max(2.9f * size, Far((Vector2)body.position, way)));
            bool ready = Charge >= 1f;
            line.widthMultiplier = (ready ? 0.24f + 0.05f * Mathf.Sin(Time.time * 45f) : Mathf.Lerp(0.07f, 0.16f, Charge)) * size;
            var tone = ready ? new Color(1f, 0.22f, 0.2f, 0.95f) : new Color(1f, 0.3f, 0.26f, 0.3f + 0.4f * Charge);
            line.startColor = line.endColor = tone;
        }
    }

    /// <summary>The way of one bullet. Deadly for a blink, seen a little longer.</summary>
    internal sealed class SniperShot : Device
    {
        private static readonly Fix Deadly = (Fix)0.06, HalfWide = (Fix)0.3;
        private readonly List<Strike> strikes = new List<Strike>();
        private LineRenderer line = null!, glow = null!;
        private float seen;

        internal static void Along(List<Vec2> points, Fix scale, int owner)
        {
            SniperShot shot = Put<SniperShot>(points[0], owner, scale);
            shot.line.positionCount = shot.glow.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) { shot.line.SetPosition(i, (Vector2)points[i]); shot.glow.SetPosition(i, (Vector2)points[i]); }
            for (int i = 1; i < points.Count; i++)
            {
                Vec2 way = points[i] - points[i - 1];
                Fix far = Vec2.Magnitude(way);
                if (far < (Fix)0.2) continue;
                way /= far;
                // It ends a little inside whatever it hit, or it would stop right before them.
                Strike strike = Strike.Begin(shot, Sniper.Name, owner, new Vec2(HalfWide, (far + (Fix)0.8) * (Fix)0.5 / scale), scale, (Fix)46L);
                strike.Place(points[i - 1] + way * ((far + (Fix)0.8) * (Fix)0.5), way, way);
                if (i > 1) strike.HurtsOwnerToo();
                shot.strikes.Add(strike);
            }
            Vector2 end = (Vector2)points[points.Count - 1];
            float size = (float)scale;
            Vector2 from = (Vector2)points[0], ahead = points.Count > 1 ? ((Vector2)points[1] - from).normalized : Vector2.right, tip = from + ahead * 2.8f * size;
            Puffs.Begin("Muzzle", 0.18f).Add(Artwork.Bang, tip, ahead * 5f, Color.white, 0.3f * size, 0.75f * size, Like, 8);
            for (int i = 0; i < 6; i++) Puffs.Begin("Gun smoke", 0.5f).Add(Artwork.Smoke, tip, ahead * Random.Range(2f, 12f) + Random.insideUnitCircle * 2.5f, new Color(1f, 1f, 1f, 0.55f), 0.4f * size, 0.9f * size, Like, 5);
            Puffs.Begin("Bullet hit", 0.16f).Add(Artwork.Bang, end, Vector2.zero, Color.white, 0.2f * size, 0.55f * size, Like, 8);
            Puffs.Splash("Bullet hole", end, 0.8f * (float)scale, new Color32(0xFF, 0xD8, 0x70, 255), 8, Like);
        }

        protected override void Awake()
        {
            base.Awake();
            glow = Parts.Line(gameObject, "glow", 2, AnimationCurve.Linear(0f, 0.55f, 1f, 1f), Like, 5);
            line = Parts.Line(gameObject, "trail", 2, AnimationCurve.Linear(0f, 0.55f, 1f, 1f), Like, 6);
        }

        protected override void Tick(Fix dt)
        {
            if (age > Deadly) foreach (Strike strike in strikes) if (strike != null) strike.End();
            if (age > (Fix)0.3) Gone();
        }

        private void LateUpdate()
        {
            seen += Time.deltaTime;
            float left = Mathf.Clamp01(1f - seen / 0.26f);
            line.widthMultiplier = 0.62f * Size * left;
            line.startColor = new Color(1f, 0.93f, 0.7f, 0.25f * left);
            line.endColor = new Color(1f, 0.97f, 0.84f, left);
            glow.widthMultiplier = 1.35f * Size * Mathf.Sqrt(left);
            glow.startColor = new Color(1f, 0.55f, 0.16f, 0.1f * left);
            glow.endColor = new Color(1f, 0.55f, 0.16f, 0.6f * left);
        }
    }

    /// <summary>Two barrels. Deadly from close by, further away it only pushes. The kick throws you back, which can be a jump.</summary>
    internal sealed class Shotgun : HandAbility
    {
        internal const string Name = "Shotgun";
        private static readonly Fix Reload = (Fix)0.3;
        /// <summary>Half the cone, as a cosine: about 20 degrees.</summary>
        private static readonly Fix Cone = (Fix)0.94;

        private Fix usual;
        private int barrels = 2;

        internal int Barrels => barrels;
        protected override Fix WindUp => (Fix)0.08;
        protected override Fix Recover => (Fix)0.2;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Shotgun>(Name, Tuning.Shotgun.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_shotgun"), new Vector2(1.9f, 0.1f));
            return template;
        }

        protected override void Enter()
        {
            if (usual <= 0L) usual = ability.Cooldown;
            base.Enter();
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            if (!Repeating)
            {
                barrels--;
                ability.Cooldown = barrels > 0 ? Fix.Min(Reload, usual) : usual;
                if (barrels <= 0) barrels = 2;
                Crowd.Knock(body.fixtrans, Aim * -Tuning.Shotgun.Recoil);
            }
            Pellets.Spray(body.position, Aim, scale, PlayerId);
            Fix range = Tuning.Shotgun.Range * scale;
            foreach (FixTransform other in Crowd.Players().ToArray())
            {
                if (Crowd.Friends(PlayerId, Crowd.IdOf(other)) || !In(other.position, range, out Vec2 way, out Fix far)) continue;
                Crowd.Knock(other, way * (Tuning.Shotgun.Push * (Fix.One - (Fix)0.6 * far / range)));
            }
            foreach (BoplBody thing in Crowd.Loose(new List<BoplBody>()))
                if (thing.gameObject.layer != LayerMask.NameToLayer("Player") && In(thing.position, range, out Vec2 way, out _)) thing.velocity = way * Tuning.Shotgun.Push;
            RaycastInformation wall = Ray.First(body.position, Aim, range, 1 << LayerMask.NameToLayer("wall"), 0);
            Effects.Shove(wall, Aim, (Fix)22L);
            AudioManager.Get().Play("explosion");
        }

        private bool In(Vec2 at, Fix range, out Vec2 way, out Fix far)
        {
            way = at - body.position;
            far = Vec2.Magnitude(way);
            if (far < (Fix)0.1 || far > range) return false;
            way /= far;
            return Vec2.Dot(way, Aim) > Cone && Crowd.Sees(body.position, at);
        }
    }

    internal sealed class Pellets : Device
    {
        private Strike? outer;

        internal static void Spray(Vec2 at, Vec2 way, Fix scale, int owner)
        {
            Pellets pellets = Put<Pellets>(at, owner, scale);
            Fix deadly = Tuning.Shotgun.Deadly * scale, start = (Fix)0.8 * scale;
            RaycastInformation wall = Ray.First(at, way, deadly, 1 << LayerMask.NameToLayer("wall") | 1 << LayerMask.NameToLayer("NonLethalTerrain"), 0);
            if (wall) deadly = Fix.Max(wall.nearDist, start + (Fix)0.5);
            Fix middle = (start + deadly) * (Fix)0.5, half = (deadly - start) * (Fix)0.25 / scale;
            // A cone out of two boxes: a narrow one at the barrels and a wide one behind it.
            pellets.strike = Strike.Begin(pellets, Shotgun.Name, owner, new Vec2((Fix)0.5, half), scale, (Fix)36L);
            pellets.strike.Place(at + way * ((start + middle) * (Fix)0.5), way, way);
            pellets.outer = Strike.Begin(pellets, Shotgun.Name, owner, new Vec2((Fix)1.05, half), scale, (Fix)36L);
            pellets.outer.Place(at + way * ((middle + deadly) * (Fix)0.5), way, way);

            Vector2 from = (Vector2)at + (Vector2)way * 2.4f * (float)scale;
            float far = (float)Tuning.Shotgun.Range * (float)scale;
            Puffs.Begin("Muzzle", 0.16f).Add(Artwork.Bang, from, (Vector2)way * 6f, Color.white, 0.25f * (float)scale, 0.62f * (float)scale, Like, 7);
            Puffs shot = Puffs.Begin("Pellets", 0.2f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 to = Quaternion.Euler(0f, 0f, (i - 4) * 4.6f + Random.Range(-2f, 2f)) * (Vector2)way;
                shot.Add(Artwork.Dot, from, to * (far / 0.15f) * Random.Range(0.8f, 1.05f), new Color32(0xFF, 0xE0, 0x7A, 255), 0.42f * (float)scale, 0.2f, Like, 6);
            }
            for (int i = 0; i < 4; i++) Puffs.Begin("Gun smoke", 0.45f).Add(Artwork.Smoke, from, (Vector2)way * Random.Range(3f, 9f) + Random.insideUnitCircle * 2f, new Color(1f, 1f, 1f, 0.6f), 0.4f * (float)scale, 1.1f * (float)scale, Like, 5);
        }

        protected override void Tick(Fix dt)
        {
            if (age < (Fix)0.05) return;
            if (outer != null) outer.End();
            Gone();
        }
    }

    /// <summary>Hold to spray fire. In the air it keeps you up a little, and the ground it touches goes on burning.</summary>
    internal sealed class Flamethrower : HandAbility
    {
        internal const string Name = "Flamethrower";
        private static readonly Fix EmberEvery = (Fix)0.28;

        private Fix fuel, untilEmber;
        private bool done;
        private Strike? inner, outer;
        private float untilFlame;
        private float reach;

        protected override Fix WindUp => (Fix)0.12;
        protected override bool FiresByItself => true;
        protected override Fix Recover => done ? Fix.Zero : (Fix)99L;
        internal float Left => (float)(fuel / Tuning.Flamethrower.Fuel);

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Flamethrower>(Name, Tuning.Flamethrower.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_flamer"), new Vector2(2.0f, 0.1f));
            return template;
        }

        protected override void Enter()
        {
            done = false;
            fuel = Tuning.Flamethrower.Fuel;
            untilEmber = Fix.Zero;
            base.Enter();
        }

        protected override void Fire()
        {
            if (!Repeating) AudioManager.Get().Play("dash");
        }

        public override void ExitAbility(AbilityExitInfo exit)
        {
            Out();
            base.ExitAbility(exit);
        }

        private void Out()
        {
            if (inner != null) inner.End();
            if (outer != null) outer.End();
            inner = outer = null;
        }

        public override void UpdateSim(Fix dt)
        {
            bool frozen = GameTime.IsTimeStoppedFor(PlayerId);
            if (inner != null && !inner.IsDestroyed) inner.SetDeadly(!frozen);
            if (outer != null && !outer.IsDestroyed) outer.SetDeadly(!frozen);
            base.UpdateSim(dt);
        }

        protected override bool Carry(Fix dt)
        {
            if (done) return false;
            fuel -= dt;
            if (!ButtonHeld || fuel <= 0L) { done = true; Out(); return false; }
            Vec2 before = Aim;
            UpdateAim();
            Aim = Shell.Steer(before, Aim, Tuning.Flamethrower.Turn * dt);
            Fix scale = body.fixtrans.Scale, far = Tuning.Flamethrower.Range * Fix.Clamp01((Tuning.Flamethrower.Fuel - fuel) / (Fix)0.18), start = (Fix)1.1;
            RaycastInformation wall = Ray.First(body.position, Aim, Fix.Max(far, start) * scale, 1 << LayerMask.NameToLayer("wall") | 1 << LayerMask.NameToLayer("NonLethalTerrain"), 0);
            if (wall) far = wall.nearDist / scale;
            far = Fix.Max(far, start + (Fix)0.6);
            reach = (float)(far * scale);
            Fix half = (far - start) * (Fix)0.25;
            if (inner == null || inner.IsDestroyed) inner = Strike.Begin(this, Name, PlayerId, new Vec2((Fix)0.45, half), scale, (Fix)20L);
            if (outer == null || outer.IsDestroyed) outer = Strike.Begin(this, Name, PlayerId, new Vec2((Fix)0.95, half), scale, (Fix)20L);
            inner.Resize(new Vec2((Fix)0.45, half));
            outer.Resize(new Vec2((Fix)0.95, half));
            inner.Place(body.position + Aim * ((start + half) * scale), Aim, Aim);
            outer.Place(body.position + Aim * ((start + half * (Fix)3L) * scale), Aim, Aim);
            if (!physics.IsGrounded()) body.selfImposedVelocity -= Aim * ((Fix)30L * dt);

            untilEmber -= dt;
            if (wall && untilEmber <= 0L && wall.pp.fixTrans != null && wall.pp.fixTrans.gameObject.Is(Tag.Platform))
            {
                untilEmber = EmberEvery;
                Embers.Light(wall.nearPos, wall.pp.fixTrans, scale, PlayerId);
            }
            return false;
        }

        private void LateUpdate()
        {
            if (!Fired || done || GameTime.IsTimeStopped() || sprite.color.a < 0.3f) return;
            untilFlame -= Time.deltaTime;
            Vector2 way = (Vector2)Aim;
            float size = Mathf.Abs(transform.lossyScale.y);
            while (untilFlame <= 0f)
            {
                untilFlame += 0.011f;
                Vector2 to = Quaternion.Euler(0f, 0f, Random.Range(-9f, 9f)) * way;
                float life = 0.26f;
                Puffs.Begin("Fire", life).Add(Artwork.Gear(Random.value < 0.55f ? "fire_puff" : "fire_puff_hot"), (Vector2)transform.position + way * 2.3f * size, to * (reach * 1.35f / life) * Random.Range(0.75f, 1f), Color.white, 0.5f * size, Random.Range(1.5f, 2.1f) * size, sprite, 3);
            }
        }
    }

    /// <summary>A bit of ground that keeps burning. It burns whoever lit it, too.</summary>
    internal sealed class Embers : Device, IWarns
    {
        private Anchor anchor;
        private FixTransform platform = null!;
        private Vec2 localUp;

        internal static void Light(Vec2 at, FixTransform platform, Fix scale, int owner)
        {
            foreach (Embers old in Every<Embers>())
                if (old.anchor.Holds(platform) && Vec2.Distance(old.place.position, at) < (Fix)1.1 * scale) { old.age = Fix.Zero; return; }
            Vec2 up = platform.GetComponent<StickyRoundedRectangle>().currentNormal(at), middle = at + up * ((Fix)0.35 * scale);
            Embers embers = Put<Embers>(middle, owner, scale, ("embers", 5));
            embers.anchor = new Anchor(platform, middle);
            embers.platform = platform;
            embers.localUp = Vec2.ComplexMul(up, new Vec2(platform.right.x, -platform.right.y));
            embers.strike = Strike.Begin(embers, Flamethrower.Name, owner, new Vec2((Fix)0.75, (Fix)0.3), scale, (Fix)14L);
            embers.strike.HurtsOwnerToo();
            embers.strike.Place(middle, up, up);
        }

        void IWarns.Warn(Signs signs) => signs.Spot(Flamethrower.Name, -1, Spot, Vector2.zero, 1f * Size, 0f, (float)(Tuning.Flamethrower.Embers - age));

        protected override void Tick(Fix dt)
        {
            if (anchor.Gone || age >= Tuning.Flamethrower.Embers) { Gone(); return; }
            looks[0].enabled = !anchor.Hidden;
            if (strike != null && !strike.IsDestroyed) strike.SetDeadly(!anchor.Hidden);
            if (anchor.Hidden) return;
            place.position = anchor.Place;
            Vec2 up = Vec2.ComplexMul(localUp, platform.right);
            if (strike != null && !strike.IsDestroyed) strike.Place(place.position, up, up);
        }

        private void LateUpdate()
        {
            if (platform == null) return;
            Vector2 up = (Vector2)Vec2.ComplexMul(localUp, platform.right);
            float left = (float)(Tuning.Flamethrower.Embers - age), wave = Mathf.Sin(Time.time * 26f + Spot.x * 3f);
            looks[0].transform.position = Spot + up * 0.25f * Size;
            looks[0].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg - 90f);
            looks[0].transform.localScale = new Vector3(1f + 0.05f * wave, 1f + 0.16f * wave, 1f) * (Size * Mathf.Clamp01(Age / 0.1f) * Mathf.Clamp01(left / 0.3f));
        }
    }
}
