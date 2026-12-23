using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities
{
    /// <summary>
    /// Hold to aim, let go to fire one short, straight blast. It shoves the first thing it hits and
    /// ends in a real explosion, which is the part that kills.
    /// </summary>
    internal sealed class Repulsor : CustomAbility
    {
        internal const string Name = "Repulsor";

        /// <summary>The same slow drift the game's guns have while you aim in the air.</summary>
        private static readonly Fix AimingFall = (Fix)0.03;
        private static readonly Fix MaxAimingSpeed = (Fix)9L;
        /// <summary>Above this, the kick lifts you off the platform instead of sliding you along it.</summary>
        private static readonly Fix LiftOff = (Fix)0.5;

        private AnimationData poses = null!;
        private Fix aiming, sinceFired;
        private bool fired, letGo;

        internal bool Fired => fired;

        internal static GameObject CreateTemplate()
        {
            Repulsor repulsor = CreateTemplate<Repulsor>(Name, Tuning.Repulsor.Cooldown);
            GloveView.AddTo(repulsor.gameObject);
            return repulsor.gameObject;
        }

        protected override void Awake()
        {
            base.Awake();
            poses = GameAssets.Animations("throwGrenade2");
        }

        protected override void Enter()
        {
            fired = letGo = false;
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

            if (!fired)
            {
                aiming += dt;
                UpdateAim();
                if (!ButtonHeld) letGo = true;
                if (letGo && aiming >= Tuning.Repulsor.WindUp) Fire();
            }
            else
            {
                sinceFired += dt;
                if (!physics.IsGrounded()) physics.AirealMovement(player.HorizontalAxis(), dt);
            }

            if (!StandOrFall(dt, fired ? Fix.One : AimingFall)) return;
            if (!fired && !physics.IsGrounded()) LimitSpeed(MaxAimingSpeed);

            if (fired && sinceFired >= Tuning.Repulsor.Recover) Exit();
        }

        private void Fire()
        {
            fired = true;
            Fix scale = body.fixtrans.Scale;
            Ray ray = Ray.Cast(body.position, Aim, Tuning.Repulsor.Range * scale, gameObject.GetInstanceID());
            ray.BendAwayFromWhiteHoles(Tuning.Repulsor.WhiteHoleBend);
            Effects.LightSmoke(ray, Tuning.Repulsor.BlastWidth * scale);
            Effects.Shove(ray.Hit, ray.Direction, Tuning.Repulsor.PushSpeed * scale);
            HeldExplosion.Spawn(ray.End, Tuning.Repulsor.ExplosionSize * scale, PlayerId);
            KickBack();

            AudioManager.Get().Play("fireRaygun");
            BeamView.Show(GetComponentInChildren<GloveView>().Palm, ray.Points, (float)scale, sprite);
        }

        private void KickBack()
        {
            Vec2 kick = -Aim * Tuning.Repulsor.Recoil;
            if (!physics.IsGrounded())
            {
                body.selfImposedVelocity = kick;
            }
            else if (Vec2.Dot(-Aim, physics.getAttachedGround().currentNormal(body)) > LiftOff)
            {
                physics.UnGround(nullRotation: true, playSoundEffect: false);
                body.selfImposedVelocity = kick;
            }
            else
            {
                body.externalVelocity += kick;
            }
        }

        private void LimitSpeed(Fix most)
        {
            Fix speed = Vec2.Magnitude(body.selfImposedVelocity);
            if (speed > most) body.selfImposedVelocity *= most / speed;
        }
    }
}
