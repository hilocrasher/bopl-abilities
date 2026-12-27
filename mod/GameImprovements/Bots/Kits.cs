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
            ["Rusher"] = new[] { "Dash", "Roll", "Drill", "Batons", "Hulk Smash", "Rock", "Mjolnir", "Grenade", "Web Shot", "Shrink ray", "Payback", "Ant Swarm", "Upside Down", "Rocket Boots", "Nano Blade", "Wrist Laser", "Shotgun", "Flamethrower", "Tank", "Rocket Fist" },
            ["Sniper"] = new[] { "Bow", "Hawkeye's Bow", "Beam", "Missile", "Repulsor", "Blink gun", "Shield", "Shrink ray", "Growth ray", "Invisibility", "Rocket Rain", "Sentry", "Swap Shot", "Charged Card", "Sniper", "Unibeam", "Smart Missiles", "Mortar", "Airstrike" },
            ["Trickster"] = new[] { "Duplicator", "Teleport", "Sling Ring", "Magnet gun", "Push", "Black hole", "Smoke", "Invisibility", "Mine", "Time stop", "Web Shot", "Swap Shot", "Charged Card", "Decoy", "Upside Down", "Sky Beam", "EMP", "Flashbang", "Tripwire", "Sticky Charge", "Nano Wall", "Rocket Fist", "Supply Drop" },
            ["Jumper"] = new[] { "Meteor", "Grappling hook", "Dash", "Gust", "Mjolnir", "Grenade", "Rock", "Hulk Smash", "Blink gun", "Phase", "Storm Cloud", "Sky Beam", "Rewind", "Rocket Boots", "Shotgun", "Mortar", "Rocket Fist", "Nano Blade" },
            ["Careful"] = new[] { "Mine", "Tesla coil", "Platform", "Revival", "Spike", "Engine", "Shield", "Grenade", "Bow", "Smoke", "Sentry", "Force Dome", "Rewind", "Payback", "Storm Cloud", "Suit Up", "Nano Wall", "Arc Reactor", "Tripwire", "Tank", "Mortar", "Supply Drop" },
            ["All-rounder"] = new[] { "Bow", "Grenade", "Missile", "Shield", "Dash", "Gust", "Repulsor", "Throw", "Spike", "Roll", "Ant Swarm", "Rocket Rain", "Storm Cloud", "Force Dome", "Charged Card", "Smart Missiles", "Suit Up", "Sticky Charge", "Airstrike", "Unibeam", "Shotgun", "Tank", "Flashbang" },
        };

        private static NamedSpriteList? icons;
        private static int allowed;

        internal static void Know(NamedSpriteList all, int count) { icons = all; allowed = count; }

        /// <summary>After losing for a while, people try something else.</summary>
        internal static void Swap(Player player, Persona persona)
        {
            if (icons == null || player.Abilities.Count == 0 || player.AbilityIcons.Count != player.Abilities.Count) return;
            var has = player.Abilities.Select(a => icons.sprites.FindIndex(s => s.associatedGameObject == a)).ToList();
            List<int> pick = Pick(persona, icons, allowed, 1, has);
            if (pick.Count == 0) return;
            int slot = Random.Range(0, player.Abilities.Count);
            player.Abilities[slot] = icons.sprites[pick[0]].associatedGameObject;
            player.AbilityIcons[slot] = icons.sprites[pick[0]].sprite;
        }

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
