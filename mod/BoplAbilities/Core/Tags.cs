using System;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>What something does to the world, or what the world can do to it.</summary>
    [Flags]
    internal enum Tag
    {
        None = 0,
        /// <summary>Burns when something hot touches it.</summary>
        Flammable = 1,
        /// <summary>Holes with negative mass, which push instead of pull.</summary>
        PushesAway = 2,
        /// <summary>Shoved as a whole, but too important to the level to be thrown around.</summary>
        Platform = 4,
    }

    /// <summary>One place that answers "what is this thing?", for the game's objects and ours.</summary>
    internal static class Tags
    {
        internal static Tag Of(GameObject thing)
        {
            var tags = Tag.None;
            if (thing.GetComponent<FlammableSmoke>() != null) tags |= Tag.Flammable;
            var hole = thing.GetComponent<BlackHole>();
            if (hole != null && hole.GetMass() < 0L) tags |= Tag.PushesAway;
            if (thing.GetComponent<StickyRoundedRectangle>() != null && thing.GetComponent<Boulder>() == null) tags |= Tag.Platform;
            return tags;
        }

        internal static bool Is(this GameObject thing, Tag tag) => (Of(thing) & tag) != 0;
    }
}
