using System;
using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Shop;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>What other mods may ask this one. They look it up by name, so names and parameters stay as they are. The bots of Game Improvements use it.</summary>
    internal static class Told
    {
        /// <summary>The parts on a player's ability in this round, separated by commas.</summary>
        internal static string Parts(int player, string ability) => Round.Of(player, ability) is { } build ? string.Join(",", build.Parts.Select(p => p.ToString())) : "";

        /// <summary>How much faster than usual its shots fly.</summary>
        internal static float Speed(int player, string ability) => Round.Of(player, ability) is { } build ? build.Parts.Aggregate(1f, (all, part) => all * (float)PartInfo.Of(part).Speed) : 1f;

        /// <summary>Everything that is about to go off, for everyone to see: name, owner, place, radius and in how many seconds.</summary>
        internal static void Blasts(Action<string, int, Vector2, float, float> each) => Play.Blasts.Read(each);
    }
}
