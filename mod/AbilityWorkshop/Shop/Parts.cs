using System.Collections.Generic;
using System.Linq;
using BoplFixedMath;

namespace AbilityWorkshop.Shop
{
    /// <summary>The numbers are sent online and saved, so a part keeps its number forever.</summary>
    internal enum Part : byte { None, Quick, Big, Fast, Twin, Echo, Kick, Ghost, Float }

    /// <summary>What a part costs and does. Everyone in a match needs the same numbers, so they can't be changed in the settings.</summary>
    internal sealed class PartInfo
    {
        internal readonly Part Part;
        internal readonly int Price;
        internal readonly string Good, Bad;
        /// <summary>Times the usual.</summary>
        internal readonly Fix Cooldown, Size, Speed;

        internal string Name => Part.ToString();

        private PartInfo(Part part, int price, string good, string bad, double cooldown = 1, double size = 1, double speed = 1)
        {
            Part = part;
            Price = price;
            Good = good;
            Bad = bad;
            Cooldown = (Fix)cooldown;
            Size = (Fix)size;
            Speed = (Fix)speed;
        }

        internal const int Most = 2;

        internal static readonly PartInfo[] All =
        {
            new PartInfo(Part.Quick, 6, "Ready again sooner", "Smaller", cooldown: 0.65, size: 0.75),
            new PartInfo(Part.Big, 8, "Bigger shots and blasts", "Longer cooldown", cooldown: 1.4, size: 1.5),
            new PartInfo(Part.Fast, 6, "Flies faster", "Smaller", size: 0.8, speed: 1.5),
            new PartInfo(Part.Twin, 12, "Fires two at once", "Much longer cooldown", cooldown: 1.8),
            new PartInfo(Part.Echo, 10, "Goes off again a second later", "The second one can hit you too"),
            new PartInfo(Part.Kick, 8, "Throws you back, good for escapes", "Can throw you in the water"),
            new PartInfo(Part.Ghost, 10, "You're invisible for a moment", "Longer cooldown", cooldown: 1.3),
            new PartInfo(Part.Float, 6, "You fall slowly for two seconds", "Easier to hit in the air"),
        };

        internal static PartInfo Of(Part part) => All.First(p => p.Part == part);
    }

    /// <summary>Which parts do something useful on which ability. Anything that isn't listed takes none.</summary>
    internal static class Fits
    {
        private const string Letters = "QBFTEKGL"; // Quick Big Fast Twin Echo Kick Ghost fLoat

        private static readonly Dictionary<string, Part[]> Table = Read(new Dictionary<string, string>
        {
            ["Bow"] = "QBFTEKGL",
            ["Grenade"] = "QBFTEKGL",
            ["Smoke"] = "QBFTEKGL",
            ["Mine"] = "QBFTEKGL",
            ["Missile"] = "QBFTEKGL",
            ["Throw"] = "QBFKGL",
            ["Black hole"] = "QBKGL",
            ["Gust"] = "QBEGL",
            ["Growth ray"] = "TEKGL",
            ["Shrink ray"] = "TEKGL",
            ["Blink gun"] = "TEKGL",
            ["Duplicator"] = "TEKGL",
            ["Beam"] = "QBGL",
            ["Dash"] = "QBGL",
            ["Roll"] = "QBFGL",
            ["Rock"] = "QBFGL",
            ["Drill"] = "QBFGL",
            ["Meteor"] = "QBGL",
            ["Magnet gun"] = "QBGL",
            ["Platform"] = "QBGL",
            ["Spike"] = "QBGL",
            ["Engine"] = "QBGL",
            ["Tesla coil"] = "QBGL",
            ["Grappling hook"] = "GL",
            ["Teleport"] = "GL",
            ["Time stop"] = "GL",
            ["Push"] = "GL",
            ["Revival"] = "GL",
            ["Invisibility"] = "L",
            // From BoplAbilities.
            ["Repulsor"] = "QBTEKGL",
            ["Shield"] = "QBFGL",
            ["Batons"] = "QBFGL",
            ["Hawkeye's Bow"] = "QBFTEKGL",
            ["Mjolnir"] = "QBTEGL",
            ["Hulk Smash"] = "QBGL",
            ["Web Shot"] = "QBFTEKGL",
            ["Sling Ring"] = "QBGL",
        });

        private static Dictionary<string, Part[]> Read(Dictionary<string, string> rows) =>
            rows.ToDictionary(r => r.Key, r => r.Value.Select(c => (Part)(Letters.IndexOf(c) + 1)).ToArray());

        internal static IEnumerable<string> Abilities => Table.Keys;
        internal static Part[] For(string ability) => Table.TryGetValue(ability, out Part[] parts) ? parts : System.Array.Empty<Part>();
        internal static bool Can(string ability, Part part) => System.Array.IndexOf(For(ability), part) >= 0;
    }
}
