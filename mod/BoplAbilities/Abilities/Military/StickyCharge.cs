using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Military
{
    /// <summary>Sticks to whatever it hits, players too. Press again to set it off.</summary>
    internal sealed class StickyCharge : HandAbility
    {
        internal const string Name = "Sticky Charge";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.12;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<StickyCharge>(Name, Tuning.StickyCharge.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_army"), new Vector2(1.2f, 0f));
            return template;
        }

        protected override void Fire()
        {
            ChargeBall.Throw(Thrown.Hand(body.position, Aim, body.fixtrans.Scale), Aim * Tuning.StickyCharge.Speed * Haste, body.fixtrans.Scale, PlayerId, Button);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class ChargeBall : Thrown
    {
        private static ChargeBall? template;
        public int button;

        internal static void Throw(Vec2 at, Vec2 velocity, Fix scale, int owner, int button)
        {
            if (template == null)
            {
                template = Template<ChargeBall>("Sticky charge ball", (Fix)0.8);
                More.BallView.AddTo(template.gameObject, Artwork.Gear("charge"), More.BallView.Spin.Round, null);
            }
            Throw(template, at, velocity, scale, (Fix)0.55, owner).button = button;
        }

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (IsDeadly(hit)) { HeldExplosion.Spawn(body.position, Tuning.StickyCharge.ExplosionSize * Scale, owner, StickyCharge.Name); Gone(); return; }
            bool person = IsPlayer(hit) && Crowd.IdOf(it) >= 0;
            if (!person && !it.gameObject.Is(Tag.Platform)) return;
            StuckCharge.Stick(person ? body.position : hit.contactPoint, it, person ? Crowd.IdOf(it) : -1, Scale, owner, button);
            Gone();
        }
    }

    internal sealed class StuckCharge : Device, IListens, IWarns, IWired
    {
        private Anchor anchor;
        private Vec2 offset;
        private int carrier = -1;
        private float beep, blink;

        internal int Carrier => carrier;

        internal static void Stick(Vec2 at, FixTransform to, int carrier, Fix scale, int owner, int button)
        {
            StuckCharge charge = Put<StuckCharge>(at, owner, scale, ("charge", 6), ("charge_light", 7));
            charge.button = button;
            charge.carrier = carrier;
            charge.offset = (at - to.position) * (Fix)0.6;
            if (carrier < 0) charge.anchor = new Anchor(to, at);
            AudioManager.Get().Play("slimeLand");
        }

        private float Reach => 5.4f * (float)(Tuning.StickyCharge.ExplosionSize * scale);

        void IListens.Tell(Signs signs) => signs.Mine(StickyCharge.Name, owner, Spot, age >= Tuning.StickyCharge.Arms ? Reach : 0f, (float)(Tuning.StickyCharge.Fuse - age));
        void IWarns.Warn(Signs signs) => signs.Spot(StickyCharge.Name, owner, Spot, Vector2.zero, Reach, Mathf.Max(0f, (float)(Tuning.StickyCharge.Arms - age)), (float)(Tuning.StickyCharge.Fuse - age) + 0.2f, 0.7f);

        public void Fry()
        {
            Puffs.Splash("Charge gone", Spot, Size, new Color32(0x8A, 0x93, 0xA6, 255), 7, looks[0]);
            Gone();
        }

        protected override void Tick(Fix dt)
        {
            if (carrier >= 0)
            {
                FixTransform? body = Crowd.Body(carrier, place.position);
                if (body == null || PlayerHandler.Get().GetPlayer(carrier) is not { IsAlive: true }) { Boom(); return; }
                place.position = body.position + offset;
            }
            else
            {
                if (anchor.Gone) { Boom(); return; }
                foreach (SpriteRenderer look in looks) look.enabled = !anchor.Hidden;
                if (anchor.Hidden) return;
                place.position = anchor.Place;
            }
            bool pressed = Recall.Pressed(owner, button, ref letGo, place.position);
            if (pressed && age >= Tuning.StickyCharge.Arms || age >= Tuning.StickyCharge.Fuse || carrier < 0 && age > (Fix)0.2 && WasHit((Fix)0.6 * scale)) Boom();
        }

        private void Boom()
        {
            HeldExplosion.Spawn(place.position, Tuning.StickyCharge.ExplosionSize * scale, owner, StickyCharge.Name);
            Gone();
        }

        private void LateUpdate()
        {
            if (GameTime.IsTimeStopped()) return;
            float left = (float)(Tuning.StickyCharge.Fuse - age);
            beep += Time.deltaTime * (left < 1.5f ? 9f : age >= Tuning.StickyCharge.Arms ? 3f : 0f);
            blink = Mathf.Max(0f, blink - Time.deltaTime * 6f);
            if (beep >= 1f) { beep = 0f; blink = 1f; }
            float squash = Mathf.Clamp01(Age / 0.12f);
            if (carrier >= 0) looks[0].transform.position = looks[1].transform.position = Crowd.Body(carrier, place.position) is { } body ? (Vector2)body.transform.position + (Vector2)offset : Spot;
            looks[0].transform.localScale = new Vector3(1.35f - 0.35f * squash, 0.7f + 0.3f * squash, 1f) * Size;
            looks[1].transform.localScale = Vector3.one * Size * (1f + 0.5f * blink);
            looks[1].color = age >= Tuning.StickyCharge.Arms ? Seen(0.25f + 0.75f * blink) : new Color(0.6f, 0.6f, 0.6f, 0.5f);
        }
    }
}
