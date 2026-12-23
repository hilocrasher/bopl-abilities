using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// Shoots a web. If it sticks to a platform it pulls you there. Players and loose things get pulled to you
    /// instead. It never kills by itself, but what you pull might: a mine is still a mine.
    /// </summary>
    internal sealed class WebShot : HandAbility
    {
        internal const string Name = "Web Shot";

        /// <summary>Closer than this many slime radiuses there's nothing to zip across.</summary>
        private static readonly Fix ShortestZip = (Fix)2L;
        /// <summary>Things nearby need less of a pull, or they'd fly right past. Things far away need more.</summary>
        private static readonly Fix NormalPullDistance = (Fix)14L, WeakestPull = (Fix)0.35, StrongestPull = (Fix)2L;

        private static readonly Fix Lift = (Fix)20L;

        private Vec2 way;
        private Fix zipLeft;

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.12;

        internal bool Zipping => zipLeft > 0L;

        internal static GameObject CreateTemplate()
        {
            WebShot shot = CreateTemplate<WebShot>(Name, Tuning.WebShot.Cooldown);
            GloveView.AddTo(shot.gameObject, Artwork.WebGlove, new Vector2(1.35f, 0.05f));
            return shot.gameObject;
        }

        protected override void Enter()
        {
            base.Enter();
            zipLeft = Fix.Zero;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale, range = Tuning.WebShot.Range * scale;
            RaycastInformation hit = Ray.First(body.position, Aim, range, Ray.SolidMask(water: !Constants.isSpaceLevel), gameObject.GetInstanceID());
            Vec2 end = hit ? hit.nearPos : body.position + Aim * range;
            FixTransform? caught = null;
            bool sticks = hit && hit.layer != LayerMask.NameToLayer("Water");
            if (sticks)
            {
                caught = hit.pp.fixTrans;
                if (!Pull(hit)) Zip(hit.nearDist);
            }
            else if (hit) Effects.WaterRing(end);

            AudioManager.Get().Play("hookshotFire");
            if (sticks) AudioManager.Get().Play("hookshotOnHit");
            WebView.Show(GetComponentInChildren<GloveView>().Palm, (Vector2)end, sticks ? caught : null, sticks, (float)scale, sprite);
        }

        /// <summary>False if it's something that doesn't come loose, like a platform or a spike.</summary>
        private bool Pull(RaycastInformation hit)
        {
            GameObject thing = hit.pp.fixTrans.gameObject;
            Fix speed = Tuning.WebShot.PullSpeed * Fix.Clamp(hit.nearDist / (NormalPullDistance * body.fixtrans.Scale), WeakestPull, StrongestPull);
            if (thing.GetComponent<PlayerBody>() != null)
            {
                var form = thing.GetComponent<Ability>();
                if (form != null && !form.isPushable) return true;
                var legs = thing.GetComponent<PlayerPhysics>();
                if (legs != null && legs.IsGrounded())
                {
                    // Slimes stick to the ground again at once, so lift them off it.
                    Vec2 up = legs.getAttachedGround().currentNormal(legs.GetPlayerBody());
                    legs.UnGround(nullRotation: true, playSoundEffect: false);
                    legs.GetPlayerBody().selfImposedVelocity = up * Lift;
                }
            }
            else if (thing.GetComponent<BlackHole>() == null)
            {
                IPhysicsCollider solid = hit.pp.monobehaviourCollider;
                if (solid == null || solid.inverseMass <= 0L || thing.Is(Tag.Platform)) return false;
            }
            Effects.Shove(hit, -Aim, speed);
            return true;
        }

        private void Zip(Fix distance)
        {
            if (distance < physics.radius * ShortestZip) return;
            way = Aim;
            zipLeft = distance / Tuning.WebShot.ZipSpeed + (Fix)0.05;
            if (physics.IsGrounded()) physics.UnGround(nullRotation: true, playSoundEffect: false);
            body.externalVelocity = Vec2.zero;
        }

        /// <summary>Flies along the web and sticks to whatever platform is at the end.</summary>
        protected override bool Carry(Fix dt)
        {
            if (!Zipping) return false;
            zipLeft -= dt;
            body.selfImposedVelocity = way * Tuning.WebShot.ZipSpeed;
            physics.VelocityBasedRaycasts(attachToGroundIfHit: true, dt);
            if (physics.IsGrounded()) { Exit(); return true; }
            if (zipLeft > 0L) return true;
            body.selfImposedVelocity = way * Tuning.WebShot.EndSpeed;
            Exit();
            return true;
        }
    }
}
