using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Play;
using AbilityWorkshop.Shop;
using UnityEngine;

namespace GameImprovements.BotLab
{
    /// <summary>Bots with random parts from the Ability Workshop, to see what every part is worth.</summary>
    internal static class Worn
    {
        private static readonly Dictionary<int, List<Build>> now = new Dictionary<int, List<Build>>();

        /// <summary>Somebody who has to wear these parts in this duel.</summary>
        internal static (int player, string ability, string[] parts)? Sure;

        internal static void NewMatch(IEnumerable<Player> players)
        {
            now.Clear();
            foreach (Player player in players)
                now[player.Id] = player.Abilities.Select(a =>
                {
                    float luck = Random.value;
                    if (Sure is { } sure && sure.player == player.Id && sure.ability == a.name) return new Build(a.name, sure.parts.Select(p => (Part)System.Enum.Parse(typeof(Part), p)));
                    return new Build(a.name, Fits.For(a.name).OrderBy(_ => Random.value).Take(luck < 0.25f ? 0 : luck < 0.65f ? 1 : 2));
                }).ToList();
            Round.Choices = player => now[player.Id];
        }

        internal static string Told => string.Join(" / ", now.OrderBy(n => n.Key).Select(n => string.Join(",", n.Value.Select(b => b.Ability + "=" + string.Join("+", b.Parts)))));
    }
}
