using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>Fly wherever you hold the stick. The flame under the boots burns whoever is below. Press again to stop.</summary>
    internal sealed class RocketBoots : CustomAbility
    {
        internal const string Name = "Rocket Boots";
        private static readonly Fix HalfWide = (Fix)0.85, LiftOff = (Fix)0.2;

        private Fix fuel, since;
        private bool wasHeld;
        private Strike? fire;
        private Transform boots = null!;
        private SpriteRenderer look = null!;
        private readonly SpriteRenderer[] jets = new SpriteRenderer[2];
        private float untilPuff;

        /// <summary>Where the flame points.</summary>
        internal Vec2 Flame { get; private set; } = Vec2.down;
        internal float Left => (float)(fuel / Tuning.RocketBoots.Fuel);

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<RocketBoots>(Name, Tuning.RocketBoots.Cooldown).gameObject;
            SpriteRenderer look = Parts.Picture(template, "boots", Artwork.Gear("boots"), template.GetComponent<SpriteRenderer>(), 2);
            for (int i = 0; i < 2; i++) Parts.Picture(look.gameObject, "jet" + i, Artwork.Gear("fire_jet"), template.GetComponent<SpriteRenderer>(), 1);
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            boots = transform.Find("boots");
            look = boots.GetComponent<SpriteRenderer>();
            for (int i = 0; i < 2; i++) jets[i] = boots.Find("jet" + i).GetComponent<SpriteRenderer>();
        }

        protected override void Enter()
        {
            fuel = Tuning.RocketBoots.Fuel;
            since = Fix.Zero;
            wasHeld = true;
            More.Pose.Stay(this);
            Flame = Vec2.down;
            Vec2 up = Vec2.up;
            if (physics.IsGrounded())
            {
                up = physics.getAttachedGround().currentNormal(body);
                physics.UnGround(nullRotation: true, playSoundEffect: false);
            }
            body.rotation = Fix.Zero;
            body.externalVelocity *= (Fix)0.3;
            body.selfImposedVelocity = up * Speed;
            AudioManager.Get().Play("dash");
        }

        private Fix Speed => Tuning.RocketBoots.Speed * Haste;

        public override void UpdateSim(Fix dt)
        {
            bool frozen = GameTime.IsTimeStoppedFor(PlayerId);
            if (fire != null && !fire.IsDestroyed) fire.SetDeadly(!frozen);
            if (frozen) return;
            fuel -= dt;
            since += dt;
            UpdateAim();
            bool pressed = ButtonHeld && !wasHeld;
            wasHeld = ButtonHeld;
            if (pressed || fuel <= 0L || since > LiftOff && physics.IsGrounded()) { Exit(); return; }

            Vec2 stick = player.InputVector();
            if (since > LiftOff)
            {
                Vec2 want = Vec2.SqrMagnitude(stick) > (Fix)0.02 ? stick * Speed : Vec2.up * (Fix)1.5;
                body.selfImposedVelocity += (want - body.selfImposedVelocity) * Fix.Clamp01(dt * (Fix)8L);
            }
            Vec2 down = -Vec2.NormalizedSafe(body.selfImposedVelocity + Vec2.up * (Speed * (Fix)0.55));
            if (down != Vec2.zero) Flame = Gear.Shell.Steer(Flame, down, dt * (Fix)12L);
            physics.VelocityBasedRaycasts(attachToGroundIfHit: since > LiftOff, dt);
            if (!gameObject.activeInHierarchy) return;

            Fix scale = body.fixtrans.Scale;
            if (fire == null || fire.IsDestroyed) fire = Strike.Begin(this, Name, PlayerId, new Vec2(HalfWide, Tuning.RocketBoots.Flame), scale, (Fix)22L);
            fire.Place(body.position + Flame * ((Tuning.RocketBoots.Flame + (Fix)1.1) * scale), Flame, Flame);
        }

        public override void ExitAbility(AbilityExitInfo exit)
        {
            if (fire != null) fire.End();
            fire = null;
            body.rotation = Fix.Zero;
            base.ExitAbility(exit);
        }

        private void LateUpdate()
        {
            var flame = (Vector2)Flame;
            float size = Mathf.Abs(transform.lossyScale.y), low = Left < 0.25f ? (Mathf.Sin(Time.time * 45f) > 0f ? 0.45f : 0.9f) : 1f;
            boots.position = (Vector2)transform.position + flame * 0.85f * size;
            boots.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(flame.y, flame.x) * Mathf.Rad2Deg + 90f);
            boots.localScale = new Vector3(transform.localScale.x < 0f ? -1f : 1f, 1f, 1f);
            look.color = new Color(1f, 1f, 1f, sprite.color.a);
            for (int i = 0; i < 2; i++)
            {
                jets[i].transform.position = boots.position + boots.rotation * new Vector3((i - 0.5f) * 1.05f, -0.42f) * size;
                jets[i].transform.rotation = boots.rotation * Quaternion.Euler(0f, 0f, -90f);
                float wave = Mathf.Sin(Time.time * 60f + i * 2f);
                jets[i].transform.localScale = new Vector3((1.05f + 0.16f * wave) * low * (float)Tuning.RocketBoots.Flame / 1.6f, 0.9f - 0.1f * wave, 1f);
                jets[i].color = look.color;
            }
            untilPuff -= Time.deltaTime;
            if (untilPuff > 0f || GameTime.IsTimeStopped() || sprite.color.a < 0.5f) return;
            untilPuff = 0.045f;
            Puffs.Begin("Boot smoke", 0.45f).Add(Artwork.Smoke, (Vector2)boots.position + flame * 3f * size + Random.insideUnitCircle * 0.4f * size, flame * 6f, new Color(1f, 1f, 1f, 0.55f), 0.5f * size, 1.25f * size, sprite, -2);
        }
    }
}
