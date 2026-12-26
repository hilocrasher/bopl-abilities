using System.Linq;
using BepInEx.Configuration;

namespace BoplAbilities.Online
{
    /// <summary>
    /// A short text that is the same for two players only if their matches would play out the same:
    /// "mod version|settings|ability list". Each player shares theirs in the Steam lobby.
    /// </summary>
    internal static class Fingerprint
    {
        private static readonly string[] OnlyHere = { "Mac", "Controls", "Test arena" };
        private static string settings = "";

        internal static void ReadSettings(ConfigFile file) =>
            settings = Hash(string.Join("\n", file.Where(e => !OnlyHere.Contains(e.Key.Section))
                .Select(e => $"{e.Key.Section}/{e.Key.Key}={e.Value.GetSerializedValue()}").OrderBy(line => line, System.StringComparer.Ordinal)));

        /// <summary>The ability list is part of it because abilities travel online as a position in that list.</summary>
        internal static string Mine
        {
            get
            {
                string abilities = SteamManager.instance == null ? "" : string.Join("\n", SteamManager.instance.abilityIcons.sprites.Select(a => a.name));
                return $"{Plugin.Version}|{settings}|{Hash(abilities)}";
            }
        }

        /// <summary>What helps against these differences. The launcher only updates itself when it's opened.</summary>
        internal static string Advice(System.Collections.Generic.IEnumerable<string> differences) => differences.Any(d => d.Contains(" has version "))
            ? "Close the launcher and open it again, both of you." : "Share your friend code in the launcher to fix it.";

        /// <summary>What to tell the player about somebody else's text, or null if it matches.</summary>
        internal static string? Difference(string name, string mine, string? theirs)
        {
            if (string.IsNullOrEmpty(theirs)) return $"{name} doesn't have BoplAbilities";
            if (theirs == mine) return null;
            string[] a = mine.Split('|'), b = theirs!.Split('|');
            if (b.Length != a.Length || a[0] != b[0]) return $"{name} has version {b[0]}, you have {a[0]}";
            return a[1] != b[1] ? $"{name} has different ability settings" : $"{name} has different ability mods";
        }

        /// <summary>FNV-1a. Unlike string.GetHashCode it is the same on every computer.</summary>
        private static string Hash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619);
            return hash.ToString("x8");
        }
    }
}
