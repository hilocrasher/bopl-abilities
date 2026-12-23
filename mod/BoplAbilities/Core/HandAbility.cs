using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>Hold to aim with an outstretched hand, let go and it happens. The slime stands still or drifts down slowly meanwhile.</summary>
    internal abstract class HandAbility : CustomAbility
    {
        /// <summary>The same slow drift the game's guns have while you aim in the air.</summary>
        private static readonly Fix AimingFall = (Fix)0.03;
        private static readonly Fix MaxAimingSpeed = (Fix)9L;

        private AnimationData poses = null!;
        private Fix aiming, sinceFired;
        private bool letGo;

        internal bool Fired { get; private set; }

        /// <summary>Shortest time between pressing the button and firing.</summary>
        protected abstract Fix WindUp { get; }
        /// <summary>Time after firing before the player is a normal slime again.</summary>
        protected abstract Fix Recover { get; }
        /// <summary>Goes off by itself once it's wound up. Letting go before that cancels it.</summary>
        protected virtual bool FiresByItself => false;
        /// <summary>Where the hand points. Only for show.</summary>
        internal virtual Vec2 Pointing => Aim;
        /// <summary>From 0 to 1 while it winds up.</summary>
        internal float Charge => Mathf.Clamp01((float)(aiming / Fix.Max(WindUp, (Fix)0.01)));

        protected abstract void Fire();

        /// <summary>Runs every tick after firing. True means it moved the player itself.</summary>
        protected virtual bool Carry(Fix dt) => false;

        protected override void Awake()
        {
            base.Awake();
            poses = GameAssets.Animations("throwGrenade2");
        }

        protected override void Enter()
        {
            Fired = letGo = false;
            aiming = sinceFired = Fix.Zero;
            bool grounded = physics.IsGrounded();
            if (!grounded)
            {
                body.selfImposedVelocity *= (Fix)0.1;
                body.externalVelocity *= (Fix)0.1;
            }
            animator.beginAnimThenPlayAnim(poses.GetAnimation(grounded ? "gEnter" : "aEnter"), poses.GetAnimation(grounded ? "gLoop" : "aLoop"));
            AudioManager.Get().Play("reload2");
        }

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStoppedFor(PlayerId)) return;

            if (!Fired)
            {
                aiming += dt;
                UpdateAim();
                if (!ButtonHeld) letGo = true;
                bool ready = aiming >= WindUp;
                if (FiresByItself && letGo && !ready) { Exit(); return; }
                if (ready && (letGo || FiresByItself)) { Fired = true; Fire(); }
            }
            else
            {
                sinceFired += dt;
                if (Carry(dt)) return;
                if (!physics.IsGrounded()) physics.AirealMovement(player.HorizontalAxis(), dt);
            }

            if (!StandOrFall(dt, Fired ? Fix.One : AimingFall)) return;
            if (!Fired && !physics.IsGrounded()) LimitSpeed(MaxAimingSpeed);

            if (Fired && sinceFired >= Recover) Exit();
        }

        private void LimitSpeed(Fix most)
        {
            Fix speed = Vec2.Magnitude(body.selfImposedVelocity);
            if (speed > most) body.selfImposedVelocity *= most / speed;
        }
    }
}
