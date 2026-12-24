using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// Shoots a ball of web. A player it hits is wrapped up for a moment, and on a platform it leaves a sticky web.
    /// It never kills by itself: it holds somebody still for whatever comes next.
    /// </summary>
    internal sealed class WebShot : HandAbility
    {
        internal const string Name = "Web Shot";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.15;

        internal static GameObject CreateTemplate()
        {
            WebShot shot = CreateTemplate<WebShot>(Name, Tuning.WebShot.Cooldown);
            GloveView.AddTo(shot.gameObject, Artwork.WebGlove, new Vector2(1.35f, 0.05f));
            return shot.gameObject;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale;
            Vec2 hand = body.position + Aim * ((Fix)1.7 * scale);
            // With the hand inside a platform it starts from the slime, and lands on that platform.
            if (Landing.InTheWay(hand, Fix.Zero, null) != null) hand = body.position;
            WebBall.Throw(hand, Aim * Tuning.WebShot.Speed * Haste, scale, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }
}
