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
    internal sealed class Repulsor : HandAbility
    {
        internal const string Name = "Repulsor";

        /// <summary>Above this, the kick lifts you off the platform instead of sliding you along it.</summary>
        private static readonly Fix LiftOff = (Fix)0.5;

        protected override Fix WindUp => Tuning.Repulsor.WindUp;
        protected override Fix Recover => Tuning.Repulsor.Recover;

        internal static GameObject CreateTemplate()
        {
            Repulsor repulsor = CreateTemplate<Repulsor>(Name, Tuning.Repulsor.Cooldown);
            GloveView.AddTo(repulsor.gameObject, Artwork.Glove, new Vector2(1.1f, 0.23f), Artwork.Orb);
            return repulsor.gameObject;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            Ray ray = Ray.Cast(body.position, Aim, Tuning.Repulsor.Range * scale, gameObject.GetInstanceID());
            ray.BendAwayFromWhiteHoles(Tuning.Repulsor.WhiteHoleBend);
            Effects.LightSmoke(ray, Tuning.Repulsor.BlastWidth * scale);
            // The blast comes one tick later. A grenade that gets shoved would already be out of its reach.
            bool goesOff = ray.Hit && ray.Hit.pp.fixTrans != null && ray.Hit.pp.fixTrans.GetComponent<GrenadeExplode>() != null;
            if (!goesOff) Effects.Shove(ray.Hit, ray.Direction, Tuning.Repulsor.PushSpeed * scale);
            HeldExplosion.Spawn(ray.End, Tuning.Repulsor.ExplosionSize * scale, PlayerId, Name);
            if (!Repeating) KickBack();

            AudioManager.Get().Play("fireRaygun");
            BeamView.Show(GetComponentInChildren<GloveView>(true).Palm, ray.Points, (float)scale, sprite);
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
    }
}
