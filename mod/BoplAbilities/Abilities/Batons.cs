using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>
    /// Dash forward and swing an electric baton through an arc in front. Only the swing kills.
    /// The slime itself stays as fragile as ever, so it's open from behind and right after.
    /// </summary>
    internal sealed class Batons : CustomAbility, IBlinkable
    {
        internal const string Name = "Batons";

        internal enum Phase { WindUp, Dash, Recover }

        // The swing starts above the slime, passes its front and ends below it.
        internal static readonly Fix SwingFrom = (Fix)1.3, SwingTo = (Fix)(-1.0);
        /// <summary>Where the baton starts, measured from the middle of the slime.</summary>
        internal static readonly Fix Hand = (Fix)0.9;
        private static readonly Fix HalfThick = (Fix)0.65;
        /// <summary>The stroke behind the baton is deadly too. These boxes follow it at this distance, as parts of the swing.</summary>
        private static readonly Fix StrokeGap = (Fix)0.2;
        private const int StrokeParts = 3;
        private static readonly Fix WindUpFall = (Fix)0.1, AirBrake = (Fix)0.2;
        /// <summary>Aim lower than this along a platform and the dash follows the platform instead of ending in it.</summary>
        private static readonly Fix SkimAngle = (Fix)0.12;

        private SpriteFrame[] squint = null!, fly = null!;
        private readonly Strike?[] strokes = new Strike?[StrokeParts];
        private Fix timer, sinceLaunch;
        private bool blinked;

        internal Phase Now { get; private set; }
        /// <summary>The direction of this dash. The swing is centred on it.</summary>
        internal Vec2 Heading { get; private set; }
        /// <summary>0 before the swing, 1 once it's done.</summary>
        internal Fix Swing { get; private set; }
        /// <summary>1 swings clockwise, -1 the other way, so it always comes from above.</summary>
        internal Fix Side => Heading.x >= 0L ? Fix.One : -Fix.One;

        internal static GameObject CreateTemplate()
        {
            Batons batons = CreateTemplate<Batons>(Name, Tuning.Batons.Cooldown);
            BatonView.AddTo(batons.gameObject);
            return batons.gameObject;
        }

        protected override void Awake()
        {
            base.Awake();
            Dash dash = GameAssets.Ability("Dash").associatedGameObject.GetComponent<Dash>();
            squint = Still(dash.anticipationSprite);
            fly = Still(dash.dashSprite);
        }

        private static SpriteFrame[] Still(Sprite picture) => new[] { new SpriteFrame(picture, 10) };

        protected override void Enter()
        {
            Now = Phase.WindUp;
            timer = sinceLaunch = Swing = Fix.Zero;
            blinked = false;
            Heading = Aim;
            if (!physics.IsGrounded())
            {
                body.selfImposedVelocity *= AirBrake;
                body.externalVelocity *= AirBrake;
            }
            animator.beginAnimThenPlayAnim(squint, squint);
        }

        public void OnBlinked()
        {
            blinked = true;
            EndSwing();
        }

        public override void ExitAbility(AbilityExitInfo exit)
        {
            EndSwing();
            body.rotation = Fix.Zero;
            base.ExitAbility(exit);
        }

        public override void UpdateSim(Fix dt)
        {
            if (blinked) { Exit(); return; }
            bool frozen = GameTime.IsTimeStoppedFor(PlayerId);
            foreach (Strike? stroke in strokes) stroke?.SetDeadly(!frozen);
            if (frozen) return;

            timer += dt;
            if (Now == Phase.WindUp)
            {
                UpdateAim();
                Heading = Aim;
                if (!StandOrFall(dt, WindUpFall)) return;
                if (timer >= Tuning.Batons.WindUp) Launch();
                return;
            }

            sinceLaunch += dt;
            if (Now == Phase.Dash && !Dashing(dt)) return;
            if (Now == Phase.Recover)
            {
                if (!physics.IsGrounded()) physics.AirealMovement(player.HorizontalAxis(), dt);
                if (!StandOrFall(dt, Fix.One)) return;
            }
            MoveSwing();
            if (Now == Phase.Recover && timer >= Tuning.Batons.Recover && Swing >= Fix.One) Exit();
        }

        private void Launch()
        {
            Now = Phase.Dash;
            timer = Fix.Zero;
            if (physics.IsGrounded())
            {
                Vec2 up = physics.getAttachedGround().currentNormal(body);
                if (Vec2.Dot(Heading, up) < SkimAngle)
                {
                    Vec2 along = new Vec2(up.y, -up.x);
                    Fix way = Vec2.Dot(Heading, along);
                    if (way == Fix.Zero) way = info.isFacingRight ? Fix.One : -Fix.One;
                    Heading = Vec2.NormalizedSafe(along * (way > 0L ? Fix.One : -Fix.One) + up * SkimAngle);
                }
                physics.UnGround(nullRotation: true, playSoundEffect: false);
            }
            body.externalVelocity = Vec2.zero;
            body.selfImposedVelocity = Heading * DashSpeed;
            body.up = Heading;
            animator.beginAnimThenPlayAnim(fly, fly);
            AudioManager.Get().Play("dash");
        }

        private Fix DashSpeed => Tuning.Batons.DashSpeed * body.fixtrans.Scale * Haste;

        /// <summary>Flies at a steady speed. Gusts and holes still push it off course. Returns false if the ability ended.</summary>
        private bool Dashing(Fix dt)
        {
            if (physics.IsGrounded())
            {
                if (!StandOrFall(dt, Fix.One)) return false; // it hit a platform and sticks to it
            }
            else
            {
                body.selfImposedVelocity = Heading * DashSpeed;
                if (physics.VelocityBasedRaycasts(attachToGroundIfHit: true, dt)) animator.beginAnimThenPlayAnim(squint, squint);
            }
            if (timer < Tuning.Batons.DashTime) return true;

            Now = Phase.Recover;
            timer = Fix.Zero;
            if (!physics.IsGrounded())
            {
                body.selfImposedVelocity = Heading * Tuning.Batons.EndSpeed;
                body.rotation = Fix.Zero;
            }
            animator.beginAnimThenPlayAnim(squint, squint);
            return true;
        }

        private void MoveSwing()
        {
            if (Swing >= Fix.One) return;
            if (strokes[0] == null) AudioManager.Get().Play("lightning");
            Fix scale = body.fixtrans.Scale;
            Swing = Fix.Clamp01(sinceLaunch / Tuning.Batons.SwingTime);
            for (int i = 0; i < StrokeParts; i++)
            {
                Fix moment = Swing - StrokeGap * (Fix)(long)i;
                if (moment < 0L) break;
                Strike stroke = strokes[i] ??= Strike.Begin(this, Name, PlayerId, new Vec2(HalfThick, (Tuning.Batons.Reach - Hand) * (Fix)0.5), scale, Tuning.Batons.PushSpeed);
                Vec2 along = Direction(moment);
                stroke.Place(body.position + along * ((Tuning.Batons.Reach + Hand) * (Fix)0.5 * scale), along, Heading);
            }
            if (Swing >= Fix.One) EndSwing();
        }

        /// <summary>Where the baton points at a moment of the swing.</summary>
        internal Vec2 Direction(Fix swing) => Vec2.ComplexMul(Heading, new Vec2(Fix.Lerp(SwingFrom, SwingTo, swing) * Side));

        private void EndSwing()
        {
            for (int i = 0; i < StrokeParts; i++)
            {
                strokes[i]?.End();
                strokes[i] = null;
            }
        }
    }
}
