using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// The Infinity Stones of BoplAbilities, if that mod is there too: where they lie, and who holds how many.
    /// Only looked up by name, so neither mod needs the other.
    /// </summary>
    internal static class Stones
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static bool looked;
        private static PropertyInfo? current, loose;
        private static MethodInfo? handOf;
        private static FieldInfo? held;
        private static readonly List<Vector2> lying = new List<Vector2>();
        private static readonly Dictionary<int, int> counts = new Dictionary<int, int>();
        private static int nextLook;

        internal static IReadOnlyList<Vector2> Lying => lying;
        internal static int Of(int player) => counts.TryGetValue(player, out int n) ? n : 0;

        internal static void Forget() { lying.Clear(); counts.Clear(); nextLook = 0; }

        internal static void Look(int tick, Pile<Body> bodies)
        {
            if (tick < nextLook && nextLook - tick < 60) return;
            nextLook = tick + 6;
            lying.Clear();
            counts.Clear();
            if (!looked)
            {
                looked = true;
                if (!Chainloader.PluginInfos.TryGetValue("boplabilities", out var mod) || mod == null) return;
                Type? round = Type.GetType("BoplAbilities.Stones.StoneRound, BoplAbilities");
                current = round?.GetProperty("Current", Any);
                loose = round?.GetProperty("Loose", Any);
                handOf = round?.GetMethod("HandOf", Any);
                held = handOf?.ReturnType.GetField("Stones", Any);
            }
            if (current == null || loose == null || handOf == null || held == null) return;
            object? now = current.GetValue(null);
            if (now == null || now is UnityEngine.Object thing && thing == null) return;
            foreach (object stone in (IEnumerable)loose.GetValue(now)) if (stone is Component lies && lies != null) lying.Add(lies.transform.position);
            foreach (Body body in bodies)
            {
                if (counts.ContainsKey(body.Player) || !(handOf.Invoke(now, new object[] { body.Player }) is { } hand)) continue;
                int bits = (int)held.GetValue(hand), n = 0;
                for (int i = 0; i < 6; i++) if ((bits & 1 << i) != 0) n++;
                counts[body.Player] = n;
            }
        }
    }
}
