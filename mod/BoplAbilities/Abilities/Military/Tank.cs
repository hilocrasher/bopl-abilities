using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Military
{
    /// <summary>Drive a little tank, run people over and fire one big shell. Its armor takes one hit, then it falls apart.</summary>
    internal sealed class Tank : BigForm, IUntouchable
    {
        internal const string Name = "Tank";
        private static readonly Vec2 HalfBody = new Vec2((Fix)2.0, (Fix)1.15);
        private static readonly Fix Height = (Fix)1.2, Muzzle = (Fix)2.7, AfterShot = (Fix)0.55, AfterHit = (Fix)0.3;

        private bool wasHeld, onGround;
        private Fix since;
        private Transform hull = null!, gun = null!;
        private float kick, rolled, untilSmoke;

        internal Fix TimeLeft { get; private set; }
        internal bool Shot { get; private set; }
        internal bool Hit { get; private set; }

        internal static GameObject CreateTemplate()
        {
            Tank tank = CreateTemplate<Tank>(Name, Tuning.Tank.Cooldown);
            GameObject template = tank.gameObject;
            template.GetComponent<SpriteAnimator>().enabled = false;
            template.GetComponent<Ability>().KillPlayersOnContact = true;
            SetBody(template, HalfBody);
            Legs(template, Height, Tuning.Tank.Speed, Fix.One, (Fix)0.45);
            var look = template.GetComponent<SpriteRenderer>();
            SpriteRenderer hull = Parts.Picture(template, "hull", Artwork.Gear("tank_hull"), look, 3);
            Parts.Picture(template, "gun", Artwork.Gear("tank_gun"), look, 2);
            Parts.Picture(hull.gameObject, "wheels", Artwork.Gear("tank_track"), look, 4);
            look.enabled = false;
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            hull = transform.Find("hull");
            gun = transform.Find("gun");
        }

        protected override void Enter()
        {
            TimeLeft = Tuning.Tank.Lasts;
            Shot = Hit = false;
            since = Fix.Zero;
            wasHeld = true;
            kick = rolled = 0f;
            StandWhereSlimeStood();
            MakeRoom();
            onGround = physics.IsGrounded();
            AudioManager.Get().Play("transform3");
        }

        public bool Shrugs(int killer)
        {
            if (!gameObject.activeInHierarchy) return false;
            if (!Hit)
            {
                Hit = true;
                since = Fix.Zero;
                AudioManager.Get().Play("debris");
            }
            return true;
        }

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStoppedFor(PlayerId)) return;
            TimeLeft -= dt;
            if (Shot || Hit) since += dt;
            UpdateAim();
            if (TimeLeft <= 0L || Hit && since >= AfterHit || Shot && !Hit && since >= AfterShot) { FallApart(); return; }

            bool pressed = ButtonHeld && !wasHeld;
            wasHeld = ButtonHeld;
            if (pressed && !Shot && !Hit) Fire();
            physics.Speed = Tuning.Tank.Speed * Haste;
            physics.Move(Hit ? Vec2.zero : player.InputVector(), dt);
            if (!gameObject.activeInHierarchy) return;
            if (!physics.IsGrounded()) MakeRoom();
            if (physics.IsGrounded() && !onGround) AudioManager.Get().Play("slimeLand");
            onGround = physics.IsGrounded();
        }

        private void Fire()
        {
            Shot = true;
            since = Fix.Zero;
            Fix scale = body.fixtrans.Scale;
            Vec2 mouth = body.position + Turret * scale + Aim * (Muzzle * scale);
            if (Landing.InTheWay(mouth, Fix.Zero, null) != null) mouth = body.position + Turret * scale;
            Shell.Fire(Name, "tank_shell", mouth, Aim * Tuning.Tank.ShellSpeed * Haste, (Fix)0.7, (Fix)0.55, scale, PlayerId, Tuning.Tank.ExplosionSize, Fix.One, new Color32(0x8D, 0x93, 0x9C, 255));
            body.externalVelocity -= Aim * Tuning.Tank.Recoil;
            kick = 1f;
            Puffs flash = Puffs.Begin("Muzzle", 0.22f);
            flash.Add(Artwork.Bang, (Vector2)mouth, (Vector2)Aim * 4f, Color.white, 0.35f * (float)scale, 0.8f * (float)scale, sprite, 6);
            Encore.WentOff?.Invoke(this, body.position, Aim);
            AudioManager.Get().Play("explosion");
        }

        /// <summary>Where the turret sits.</summary>
        private Vec2 Turret => body.up * (Fix)0.75;

        private void FallApart()
        {
            for (int i = 0; i < 8; i++)
                Puffs.Begin("Tank bit", 0.6f).Add(Artwork.Gear("tank_bit"), (Vector2)body.position + Random.insideUnitCircle * 1.2f, (Random.insideUnitCircle + Vector2.up * 0.6f) * 15f, Color.white, Random.Range(0.6f, 1.1f) * (float)body.fixtrans.Scale, 0.3f, sprite, 6);
            if (Hit) body.externalVelocity += Vec2.up * (Fix)16L;
            Exit();
        }

        private void LateUpdate()
        {
            float pace = physics.IsGrounded() ? (float)physics.groundedSpeed : 0f;
            kick = Mathf.Max(0f, kick - Time.deltaTime * 5f);
            rolled += pace * Time.deltaTime;
            Vector3 mirrored = transform.localScale;
            mirrored.x = Mathf.Abs(mirrored.x);
            transform.localScale = mirrored;
            float shake = Hit ? 0.09f * Mathf.Sin(Time.time * 90f) : 0.025f * Mathf.Sin(Time.time * 38f) * Mathf.Clamp01(0.4f + Mathf.Abs(pace) / 12f);
            hull.localPosition = new Vector3(0f, shake, 0f);
            hull.localRotation = Quaternion.Euler(0f, 0f, 4f * kick * ((float)Aim.x < 0f ? -1f : 1f));
            Transform wheels = hull.GetChild(0);
            // Six bumps a round: moving on by one looks like rolling.
            wheels.localPosition = new Vector3(Mathf.Repeat(rolled, 0.52f) - 0.26f, -0.72f, 0f);
            Vector2 aim = (Vector2)Aim;
            gun.position = (Vector2)transform.position + (Vector2)transform.up * (0.62f * transform.lossyScale.y) - aim * 0.55f * kick * transform.lossyScale.y;
            gun.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            gun.localScale = new Vector3(1f, aim.x < 0f ? -1f : 1f, 1f);
            Color tint = Hit ? new Color(1f, 0.62f, 0.55f) : Color.white;
            tint.a = sprite.color.a;
            foreach (SpriteRenderer look in GetComponentsInChildren<SpriteRenderer>()) if (look != sprite) look.color = tint;
            untilSmoke -= Time.deltaTime;
            if (untilSmoke > 0f || GameTime.IsTimeStopped() || !Hit && Mathf.Abs(pace) < 4f && (float)TimeLeft > 1f) return;
            untilSmoke = Hit ? 0.03f : 0.12f;
            Puffs.Begin("Exhaust", 0.5f).Add(Artwork.Smoke, (Vector2)transform.position + new Vector2(-Mathf.Sign(aim.x) * 1.7f, 0.1f), new Vector2(-Mathf.Sign(aim.x) * 2f, 3f), new Color(0.6f, 0.6f, 0.62f, 0.7f), 0.35f, 0.95f, sprite, 1);
        }
    }
}
