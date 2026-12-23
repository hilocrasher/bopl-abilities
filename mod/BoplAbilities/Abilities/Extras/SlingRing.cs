using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// Opens two linked portals: one right in front of you, one far away where you aim. For a few seconds, players
    /// and loose things that go in one come out of the other at the same speed.
    /// </summary>
    internal sealed class SlingRing : HandAbility
    {
        internal const string Name = "Sling Ring";

        /// <summary>From the middle of the slime to the edge of the near portal.</summary>
        private static readonly Fix Gap = (Fix)1.2;

        protected override Fix WindUp => (Fix)0.15;
        protected override Fix Recover => (Fix)0.2;

        internal static GameObject CreateTemplate()
        {
            SlingRing ring = CreateTemplate<SlingRing>(Name, Tuning.SlingRing.Cooldown);
            GloveView.AddTo(ring.gameObject, Artwork.RingHand, new Vector2(1.3f, 0f));
            return ring.gameObject;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale, size = Tuning.SlingRing.Size * scale;
            Fix near = Gap * scale + size, far = FarEnd(Tuning.SlingRing.Range * scale, size);
            if (far - near < size * (Fix)2L)
            {
                AudioManager.Get().Play("smallError"); // a wall is in the way, there's no room for two
                return;
            }
            Portals.Open(PlayerId, body.position + Aim * near, body.position + Aim * far, size);
            AudioManager.Get().Play("swapIndicator");
        }

        /// <summary>How far away the second portal fits: before the first platform, above the water and inside the screen.</summary>
        private Fix FarEnd(Fix range, Fix size)
        {
            RaycastInformation wall = Ray.First(body.position, Aim, range + size, 1 << LayerMask.NameToLayer("wall"), gameObject.GetInstanceID());
            Fix far = wall ? Fix.Min(range, wall.nearDist - size) : range;
            while (far > 0L && !Fits(body.position + Aim * far, size)) far -= (Fix)0.5;
            return far;
        }

        private static bool Fits(Vec2 at, Fix size) =>
            at.x > SceneBounds.Camera_XMin + size && at.x < SceneBounds.Camera_XMax - size && at.y < SceneBounds.Camera_YMax - size && at.y > SceneBounds.WaterHeight + size;
    }
}
