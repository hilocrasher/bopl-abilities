using System;
using System.Collections.Generic;
using System.Linq;

namespace AbilityWorkshop.Shop
{
    /// <summary>One changed ability: which one, its parts, and what its owner calls it. It never changes once made, so it's safe to share.</summary>
    internal sealed class Build
    {
        internal const int LongestName = 24, Colors = 5;

        internal readonly string Ability;
        internal readonly Part[] Parts;
        /// <summary>Empty as long as its owner hasn't given it a name.</summary>
        internal readonly string Named;
        internal readonly int Color;

        internal Build(string ability, IEnumerable<Part> parts, string named = "", int color = 0)
        {
            Ability = ability;
            Parts = parts.Where(p => Fits.Can(ability, p)).Distinct().Take(PartInfo.Most).OrderBy(p => p).ToArray();
            Named = Clean(named);
            Color = color >= 0 && color < Colors ? color : 0;
        }

        internal bool Has(Part part) => Array.IndexOf(Parts, part) >= 0;
        internal bool Plain => Parts.Length == 0;

        internal string Name => Named.Length > 0 ? Named : Usual;
        /// <summary>For example "Twin Quick Bow".</summary>
        internal string Usual => string.Join(" ", Enumerable.Reverse(Parts).Select(p => p.ToString()).Append(Ability));

        internal Build With(IEnumerable<Part>? parts = null, string? named = null, int? color = null) =>
            new Build(Ability, parts ?? Parts, named ?? Named, color ?? Color);

        /// <summary>Letters, digits, spaces and a few signs. Keeps the separators of the saved text out of it.</summary>
        internal static string Clean(string text)
        {
            string kept = new string(text.Where(c => char.IsLetterOrDigit(c) || " '-!?.".IndexOf(c) >= 0).ToArray()).Trim();
            return kept.Length > LongestName ? kept.Substring(0, LongestName).Trim() : kept;
        }

        /// <summary>"Bow:4,1:2:My bow"</summary>
        internal string Text => $"{Ability}:{string.Join(",", Parts.Select(p => (int)p))}:{Color}:{Named}";

        internal static Build? Read(string text)
        {
            string[] bits = text.Split(':');
            if (bits.Length != 4 || Fits.For(bits[0]).Length == 0) return null;
            var parts = new List<Part>();
            foreach (string number in bits[1].Split(',')) if (byte.TryParse(number, out byte part)) parts.Add((Part)part);
            return new Build(bits[0], parts, bits[3], int.TryParse(bits[2], out int color) ? color : 0);
        }

        internal static string Write(IEnumerable<Build> builds) => string.Join(";", builds.Select(b => b.Text));
        internal static List<Build> ReadAll(string text) => text.Split(';').Select(Read).Where(b => b != null).Select(b => b!).ToList();
    }
}
