using System;
using System.Linq;
using System.Reflection;

namespace GameImprovements.Bots
{
    /// <summary>
    /// BoplAbilities has a test arena for practicing alone: everyone comes back, no cooldowns, no timer. A match with
    /// bots is a real match, so it starts without those rules. Its panel (T) can still switch them on.
    /// </summary>
    internal static class ArenaRules
    {
        private static readonly string[] names = { "ComeBack", "NoCooldowns", "FreezeTimer" };
        private static FieldInfo[]? rules;
        private static bool off;

        internal static void Fit(bool bots)
        {
            if (bots == off) return; // only when it changes, so what somebody switched on stays on
            rules ??= Type.GetType("BoplAbilities.Arena.TestArena, BoplAbilities") is { } arena
                ? names.Select(n => arena.GetField(n, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)).Where(f => f != null).ToArray()
                : Array.Empty<FieldInfo>();
            foreach (FieldInfo rule in rules) rule.SetValue(null, !bots);
            off = bots;
        }
    }
}
