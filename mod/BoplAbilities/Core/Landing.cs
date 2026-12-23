using BoplFixedMath;

namespace BoplAbilities.Core
{
    /// <summary>Finds a safe place to put a slime down after something that flies through terrain.</summary>
    internal static class Landing
    {
        private const int SpotsPerPlatform = 24;

        /// <summary>
        /// Fills in where the slime ends up. It keeps the wanted place if that is free. If a platform is in the way,
        /// it stands on the nearest free spot of that platform instead of being squished.
        /// </summary>
        internal static void Place(ref AbilityExitInfo exit, StickyRoundedRectangle? ground, Fix spot)
        {
            Vec2 wanted = exit.position;
            if (ground != null)
            {
                wanted = ground.PositionFromLocalPlayerPos(spot, exit.radius);
                if (InTheWay(wanted, exit.radius * (Fix)0.5, ground) == null) { Stand(ref exit, ground, spot); return; }
            }
            StickyRoundedRectangle? blocker = InTheWay(wanted, exit.radius, ground);
            if (blocker == null) return; // in the open air

            Fix best = Fix.MaxValue, bestSpot = Fix.Zero;
            for (int i = 0; i < SpotsPerPlatform; i++)
            {
                Fix at = (Fix)(long)i / (Fix)(long)SpotsPerPlatform;
                Vec2 place = blocker.PositionFromLocalPlayerPos(at, exit.radius);
                Fix distance = Vec2.Distance(place, wanted);
                if (distance < best && InTheWay(place, exit.radius * (Fix)0.5, blocker) == null) { best = distance; bestSpot = at; }
            }
            if (ground == null && best < Fix.MaxValue)
            {
                // Nothing else around: slide straight out instead of to one of the marks.
                Fix straight = blocker.LocalPlayerPosFromPos(wanted, exit.radius);
                if (InTheWay(blocker.PositionFromLocalPlayerPos(straight, exit.radius), exit.radius * (Fix)0.5, blocker) == null) bestSpot = straight;
            }
            if (best < Fix.MaxValue) Stand(ref exit, blocker, bestSpot);
        }

        private static void Stand(ref AbilityExitInfo exit, StickyRoundedRectangle platform, Fix spot)
        {
            exit.isGrounded = true;
            exit.currentlyAttachedGround = platform;
            exit.groundedLocalPosition = spot;
            exit.position = platform.PositionFromLocalPlayerPos(spot, exit.radius);
        }

        /// <summary>The first platform that covers this place or comes closer to it than allowed.</summary>
        internal static StickyRoundedRectangle? InTheWay(Vec2 place, Fix room, StickyRoundedRectangle? except)
        {
            var platforms = DetPhysics.Get().roundedRects;
            for (int i = 0; i < platforms.Length; i++)
            {
                if (!DetPhysics.IsActive(platforms.physicsParents[i])) continue;
                var platform = platforms.physicsParents[i].fixTrans.GetComponent<StickyRoundedRectangle>();
                if (platform == null || platform == except) continue;
                if (platform.ContainsPoint(place) || Vec2.Distance(platform.GetClosestPoint(place), place) < room) return platform;
            }
            return null;
        }
    }
}
