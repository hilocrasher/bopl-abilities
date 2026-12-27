using System.Collections.Generic;
using System.Linq;
using BoplFixedMath;

namespace AbilityWorkshop.Shop
{
    /// <summary>The numbers are sent online and saved, so a part keeps its number forever.</summary>
    internal enum Part : byte { None, Quick, Big, Fast, Twin, Echo, Kick, Ghost, Float, Combo, Seeker, Boom, Hop, Rush, Guard, Shock, Tiny }

    /// <summary>What a part is good for. Only for the shop.</summary>
    internal enum Shelf { Tuning, Attack, Move, Protect }

    /// <summary>What a part costs and does. Everyone in a match needs the same numbers, so they can't be changed in the settings.</summary>
    internal sealed class PartInfo
    {
        internal readonly Part Part;
        internal readonly Shelf Shelf;
        internal readonly int Price;
        internal readonly string Good, Bad;
        /// <summary>Times the usual.</summary>
        internal readonly Fix Cooldown, Size, Speed;

        internal string Name => Part.ToString();

        private PartInfo(Part part, Shelf shelf, int price, string good, string bad, double cooldown = 1, double size = 1, double speed = 1)
        {
            Part = part;
            Shelf = shelf;
            Price = price;
            Good = good;
            Bad = bad;
            Cooldown = (Fix)cooldown;
            Size = (Fix)size;
            Speed = (Fix)speed;
        }

        internal const int Most = 2;

        /// <summary>In the order of the shop: shelf by shelf.</summary>
        internal static readonly PartInfo[] All =
        {
            new PartInfo(Part.Quick, Shelf.Tuning, 6, "Ready again sooner", "Smaller", cooldown: 0.65, size: 0.75),
            new PartInfo(Part.Big, Shelf.Tuning, 8, "Bigger shots and blasts", "Longer cooldown", cooldown: 1.4, size: 1.5),
            new PartInfo(Part.Fast, Shelf.Tuning, 6, "Flies faster", "Smaller", size: 0.8, speed: 1.5),
            new PartInfo(Part.Combo, Shelf.Tuning, 8, "Your other two are ready sooner", "This one takes longer", cooldown: 1.25),

            new PartInfo(Part.Twin, Shelf.Attack, 12, "Fires two at once", "Much longer cooldown", cooldown: 1.8),
            new PartInfo(Part.Echo, Shelf.Attack, 10, "Goes off again a second later", "The second one can hit you too"),
            new PartInfo(Part.Seeker, Shelf.Attack, 12, "Bends towards the enemy", "Slower, and a longer cooldown", cooldown: 1.2, speed: 0.8),
            new PartInfo(Part.Boom, Shelf.Attack, 10, "Leaves a small blast where you were", "Get away, it can hit you too", cooldown: 1.15),

            new PartInfo(Part.Kick, Shelf.Move, 8, "Throws you back, good for escapes", "Can throw you in the water"),
            new PartInfo(Part.Float, Shelf.Move, 6, "You fall slowly for two seconds", "Easier to hit in the air"),
            new PartInfo(Part.Hop, Shelf.Move, 8, "Shoots you up, even out of a fall", "Everybody sees you up there"),
            new PartInfo(Part.Rush, Shelf.Move, 6, "You run faster for two seconds", "Harder to stop at the edge"),

            new PartInfo(Part.Ghost, Shelf.Protect, 10, "You're invisible for a moment", "Longer cooldown", cooldown: 1.3),
            new PartInfo(Part.Guard, Shelf.Protect, 12, "Nothing can kill you for a moment", "Longer cooldown, and water still can", cooldown: 1.4),
            new PartInfo(Part.Shock, Shelf.Protect, 10, "A gust blows everyone near you away", "Longer cooldown", cooldown: 1.2),
            new PartInfo(Part.Tiny, Shelf.Protect, 6, "You're tiny for two seconds", "So is what you shoot meanwhile"),
        };

        internal static PartInfo Of(Part part) => All.First(p => p.Part == part);
    }

    /// <summary>Which parts do something useful on which ability. Anything that isn't listed takes none.</summary>
    internal static class Fits
    {
        // Quick Big Fast Twin Echo Kick Ghost fLoat Combo Seeker bOom Hop Rush guard(W) shock(Y) tIny
        private const string Letters = "QBFTEKGLCSOHRWYI";
        /// <summary>These only do something to the slime, so they fit everything that can be used again and again.</summary>
        private const string Always = "GLCOHRWYI";

        private static readonly Dictionary<string, Part[]> Table = Read(new Dictionary<string, string>
        {
            ["Bow"] = "QBFTKS", // no Echo: 68 % of its duels
            ["Grenade"] = "QBTEKS", // no Fast: 66 % of its duels
            ["Smoke"] = "QBFTEKS",
            ["Mine"] = "QBFTEKS",
            ["Missile"] = "QBFTEK",
            ["Throw"] = "QBFK",
            ["Black hole"] = "QBK",
            ["Gust"] = "QBE",
            ["Growth ray"] = "TEK",
            ["Shrink ray"] = "TEK",
            ["Blink gun"] = "TEK",
            ["Duplicator"] = "TEK",
            ["Beam"] = "QB",
            ["Dash"] = "QB",
            ["Roll"] = "QBF",
            ["Rock"] = "QBF",
            ["Drill"] = "QBF",
            ["Meteor"] = "QB",
            ["Magnet gun"] = "QB",
            ["Platform"] = "QB",
            ["Spike"] = "QB",
            ["Engine"] = "QB",
            ["Tesla coil"] = "QB",
            ["Teleport"] = "",
            ["Time stop"] = "",
            ["Push"] = "",
            ["Revival"] = "",
            // From BoplAbilities.
            ["Repulsor"] = "QBTEK",
            ["Shield"] = "BF", // no Quick: 75 % of its duels
            ["Batons"] = "QBF",
            ["Hawkeye's Bow"] = "QBFTEKS",
            ["Mjolnir"] = "QBTE",
            ["Hulk Smash"] = "QB",
            ["Web Shot"] = "QBFTEKS",
            ["Sling Ring"] = "QB",
            ["Swap Shot"] = "QBFTEKS",
            ["Rewind"] = "Q",
            ["Sentry"] = "QBFTEK",
            ["Ant Swarm"] = "BFTEK", // no Quick: 67 %
            ["Force Dome"] = "QBEK",
            ["Payback"] = "QB",
            ["Storm Cloud"] = "QBFTEK",
            ["Sky Beam"] = "QBEK",
            ["Phase"] = "QF",
            ["Upside Down"] = "QBEK",
            ["Charged Card"] = "QBFTEKS",
            ["Suit Up"] = "Q",
            ["Rocket Boots"] = "BF", // no Quick: 66 % of its duels
            ["Smart Missiles"] = "QBFTEK",
            ["Rocket Fist"] = "QBFTEK",
            ["Unibeam"] = "QEK", // no Big: 65 %, even before it got stronger
            ["Wrist Laser"] = "QBE",
            ["Nano Blade"] = "QF", // no Big: 68 %
            ["Nano Wall"] = "QBK",
            ["Arc Reactor"] = "QBF",
            ["EMP"] = "QBEK",
            ["Tank"] = "BF", // no Quick: 68 %
            ["Sticky Charge"] = "QBFTEKS",
            ["Sniper"] = "QBTK", // no Echo: 71 %
            ["Airstrike"] = "QBFK",
            ["Shotgun"] = "QBTEK-C", // no Combo: 69 %
            ["Flamethrower"] = "B", // no Quick: 66 %
            ["Mortar"] = "QBFEK",
            ["Tripwire"] = "QB",
            ["Supply Drop"] = "QT",
            ["Flashbang"] = "QBFTEKS",
            ["Rocket Rain"] = "QBFK", // no Echo: ten rockets with one press left no way out
        });

        /// <summary>Letters after a minus are parts every other ability can have, but not this one.</summary>
        private static string Without(string row)
        {
            string[] sides = row.Split('-');
            return sides.Length == 1 ? row + Always : sides[0] + string.Concat(Always.Where(c => sides[1].IndexOf(c) < 0));
        }

        private static Dictionary<string, Part[]> Read(Dictionary<string, string> rows) =>
            rows.Select(r => (r.Key, Without(r.Value)))
                .Append(("Invisibility", "LHRWI")) // it can't get more invisible, and it counts its cooldown in its own way
                .Append(("Decoy", "QBFTEKLCOHRWYI")) // hides you already
                .Append(("Grappling hook", "GLHRWI")) // every pull on the rope counts as using it again
                .ToDictionary(r => r.Item1, r => r.Item2.Select(c => (Part)(Letters.IndexOf(c) + 1)).ToArray());

        internal static IEnumerable<string> Abilities => Table.Keys;
        internal static Part[] For(string ability) => Table.TryGetValue(ability, out Part[] parts) ? parts : System.Array.Empty<Part>();
        internal static bool Can(string ability, Part part) => System.Array.IndexOf(For(ability), part) >= 0;
    }
}
