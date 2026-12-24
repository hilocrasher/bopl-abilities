using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>Which abilities a bot brings along: mostly things its personality likes, plus a surprise.</summary>
    internal static class Kits
    {
        private static readonly Dictionary<string, string[]> likes = new Dictionary<string, string[]>
        {
            ["Rusher"] = new[] { "Dash", "Roll", "Drill", "Batons", "Hulk Smash", "Rock", "Mjolnir", "Grenade", "Web Shot", "Shrink ray" },
            ["Sniper"] = new[] { "Bow", "Hawkeye's Bow", "Beam", "Missile", "Repulsor", "Blink gun", "Shield", "Shrink ray", "Growth ray", "Invisibility" },
            ["Trickster"] = new[] { "Duplicator", "Teleport", "Sling Ring", "Magnet gun", "Push", "Black hole", "Smoke", "Invisibility", "Mine", "Time stop", "Web Shot" },
            ["Jumper"] = new[] { "Meteor", "Grappling hook", "Dash", "Gust", "Mjolnir", "Grenade", "Rock", "Hulk Smash", "Blink gun" },
            ["Careful"] = new[] { "Mine", "Tesla coil", "Platform", "Revival", "Spike", "Engine", "Shield", "Grenade", "Bow", "Smoke" },
            ["All-rounder"] = new[] { "Bow", "Grenade", "Missile", "Shield", "Dash", "Gust", "Repulsor", "Throw", "Spike", "Roll" },
        };

        /// <summary>Numbers in the game's ability list. Only what this player may choose too.</summary>
        internal static List<int> Pick(Persona persona, NamedSpriteList all, int allowed, int count, ICollection<int>? not = null)
        {
            var choices = Enumerable.Range(1, all.sprites.Count - 1).Where(i => i < allowed && all.sprites[i].associatedGameObject != null && all.sprites[i].name != "Random" && all.sprites[i].name != "NullAbility" && (not == null || !not.Contains(i))).ToList();
            string[] liked = likes[persona.Name];
            var kit = new List<int>();
            for (int i = 0; i < count && choices.Count > 0; i++)
            {
                List<int> from = i < 2 || Random.value < 0.4f ? choices.Where(c => liked.Contains(all.sprites[c].name)).ToList() : choices;
                if (from.Count == 0) from = choices;
                int pick = from[Random.Range(0, from.Count)];
                choices.Remove(pick);
                kit.Add(pick);
            }
            return kit.OrderBy(_ => Random.value).ToList();
        }
    }
}
