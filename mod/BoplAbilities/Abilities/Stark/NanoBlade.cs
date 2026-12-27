using System.Collections.Generic;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>A blade that grows out of the hand. Press again in time for up to three slashes. Shots that come its way fly back.</summary>
    internal sealed class NanoBlade : CustomAbility
    {
        internal const string Name = "Nano Blade";
        internal const int Most = 3;
        /// <summary>Where a slash begins and ends, seen from where you aim. In radians.</summary>
        private static readonly Fix Swing = (Fix)1.35, HalfThick = (Fix)0.55, Hand = (Fix)0.7;

        private static readonly List<BoplBody> Things = new List<BoplBody>();
        private readonly List<BoplBody> returned = new List<BoplBody>();
        private Strike? blade;
        private Fix since;
        private bool wasHeld, again;
        private Fix side = Fix.One;
        private Transform look = null!;

        internal int Slashes { get; private set; }
        internal bool Slashing => since < SlashTime;
        /// <summary>For the picture and the tests: how many shots it has sent back.</summary>
        internal int Returned { get; private set; }

        private Fix SlashTime => Tuning.NanoBlade.SlashTime / Haste;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<NanoBlade>(Name, Tuning.NanoBlade.Cooldown).gameObject;
            Parts.Picture(template, "blade", Artwork.Gear("nano_blade"), template.GetComponent<SpriteRenderer>(), 2);
            Parts.Picture(template, "smear", Artwork.Gear("slash"), template.GetComponent<SpriteRenderer>(), 1);
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            look = transform.Find("blade");
        }

        protected override void Enter()
        {
            Slashes = 0;
            side = Aim.x < 0L ? -Fix.One : Fix.One;
            wasHeld = true;
            More.Pose.Stay(this);
            Slash();
        }

        private void Slash()
        {
            Slashes++;
            since = Fix.Zero;
            again = false;
            side = -side;
            returned.Clear();
            Crowd.LetGo(body.fixtrans);
            body.selfImposedVelocity = Aim * Tuning.NanoBlade.Lunge + Vec2.up * (Fix)2L;
            AudioManager.Get().Play("dash");
        }

        public override void ExitAbility(AbilityExitInfo exit)
        {
            Sheathe();
            body.rotation = Fix.Zero;
            base.ExitAbility(exit);
        }

        private void Sheathe()
        {
            if (blade != null) blade.End();
            blade = null;
        }

        /// <summary>Where the blade points right now.</summary>
        internal Vec2 Direction
        {
            get
            {
                Fix t = Fix.Clamp01(since / SlashTime);
                return Vec2.ComplexMul(Aim, new Vec2(Fix.Lerp(Swing, -Swing, t) * side));
            }
        }

        public override void UpdateSim(Fix dt)
        {
            bool frozen = GameTime.IsTimeStoppedFor(PlayerId);
            if (blade != null && !blade.IsDestroyed) blade.SetDeadly(!frozen);
            if (frozen) return;
            bool pressed = ButtonHeld && !wasHeld;
            wasHeld = ButtonHeld;
            if (pressed) again = true;
            since += dt;
            Fix scale = body.fixtrans.Scale;
            if (Slashing)
            {
                Vec2 along = Direction;
                if (blade == null || blade.IsDestroyed) blade = Strike.Begin(this, Name, PlayerId, new Vec2(HalfThick, (Tuning.NanoBlade.Reach - Hand) * (Fix)0.5), scale, (Fix)30L);
                blade.Place(body.position + along * ((Tuning.NanoBlade.Reach + Hand) * (Fix)0.5 * scale), along, Aim);
                SendBack(scale);
            }
            else
            {
                Sheathe();
                UpdateAim();
                if (again && Slashes < Most) { Slash(); return; }
                if (since > SlashTime + Tuning.NanoBlade.Window || Slashes >= Most && since > SlashTime + (Fix)0.12) { Exit(); return; }
                if (!physics.IsGrounded()) physics.AirealMovement(player.HorizontalAxis(), dt);
            }
            StandOrFall(dt, Slashing ? (Fix)0.2 : (Fix)0.8);
        }

        /// <summary>Everything loose in front of the blade flies where you aim, and can hurt whoever sent it.</summary>
        private void SendBack(Fix scale)
        {
            Fix reach = (Tuning.NanoBlade.Reach + (Fix)0.6) * scale;
            foreach (BoplBody thing in Crowd.Loose(Things))
            {
                Vec2 there = thing.position - body.position;
                Fix far = Vec2.Magnitude(there);
                if (far > reach || returned.Contains(thing) || far > (Fix)0.2 && Vec2.Dot(there / far, Aim) < (Fix)0.1) continue;
                if (thing.gameObject.layer == LayerMask.NameToLayer("Player")) continue; // the blade itself throws Rock and Shield
                returned.Add(thing);
                Returned++;
                thing.velocity = Aim * Tuning.NanoBlade.Return;
                if (thing.TryGetComponent(out Projectile shot)) shot.canHurtOwner = true;
                if (thing.TryGetComponent(out Thrown thrown)) thrown.owner = PlayerId;
                if (thing.TryGetComponent(out Shell shell) && shell.target >= 0) { shell.target = shell.target == PlayerId ? -1 : shell.target; shell.age = Fix.Zero; }
                Puffs.Splash("Sent back", (Vector2)thing.position, (float)scale, new Color32(0x9F, 0xF6, 0xFF, 255), 8, sprite);
                AudioManager.Get().Play("rockBounce");
            }
        }

        private void LateUpdate()
        {
            var way = (Vector2)Direction;
            var aim = (Vector2)Aim;
            float size = Mathf.Abs(transform.lossyScale.y), t = Mathf.Clamp01((float)(since / SlashTime));
            Vector3 mirrored = transform.localScale;
            mirrored.x = Mathf.Abs(mirrored.x) * (Vector2.Dot(aim, transform.right) >= 0f ? -1f : 1f);
            transform.localScale = mirrored;
            float flip = mirrored.x < 0f ? -1f : 1f;
            // The sprite is a child of a mirrored slime, so its turn has to be set in the world.
            look.position = (Vector2)transform.position + way * 0.75f * size;
            look.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            look.localScale = new Vector3(flip * (float)Tuning.NanoBlade.Reach / 4.1f, 1f, 1f) * (Slashing ? 1f : Mathf.Clamp01(1f - ((float)(since - SlashTime) - 0.18f) * 5f));
            if (flip < 0f) look.rotation *= Quaternion.Euler(0f, 0f, 180f);
            look.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, sprite.color.a);

            Transform smear = transform.Find("smear");
            smear.position = (Vector2)transform.position;
            smear.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            smear.localScale = new Vector3(flip, (side > 0L ? 1f : -1f) * flip, 1f) * (float)Tuning.NanoBlade.Reach / 4.1f;
            if (flip < 0f) smear.rotation *= Quaternion.Euler(0f, 0f, 180f);
            float fade = Slashing ? Mathf.Clamp01(t * 2f) : Mathf.Clamp01(1f - (float)(since - SlashTime) * 9f);
            smear.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.85f * fade * sprite.color.a);
        }
    }
}
