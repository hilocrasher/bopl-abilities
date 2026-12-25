using System;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>What the things of BoplAbilities show about what they're going to do, if that mod is there too. Only looked up by name.</summary>
    internal static class Omens
    {
        private static bool looked;
        private static Action<Action<string, int, Vector2, Vector2, Vector2, float, float, float, float>>? read;
        private static View view = null!;
        private static int number;

        internal static void Look(View into)
        {
            if (!looked)
            {
                looked = true;
                if (!Chainloader.PluginInfos.TryGetValue("boplabilities", out var mod) || mod == null) return;
                MethodInfo? method = Type.GetType("BoplAbilities.Core.Signs, BoplAbilities")?.GetMethod("Read", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (method != null) read = (Action<Action<string, int, Vector2, Vector2, Vector2, float, float, float, float>>)method.CreateDelegate(typeof(Action<Action<string, int, Vector2, Vector2, Vector2, float, float, float, float>>));
            }
            if (read == null) return;
            view = into;
            number = 0;
            read(note);
        }

        private static readonly Action<string, int, Vector2, Vector2, Vector2, float, float, float, float> note = Note;

        private static void Note(string what, int owner, Vector2 from, Vector2 to, Vector2 speed, float size, float starts, float ends, float sure)
        {
            view.Threats.Add(new Threat
            {
                Id = 0x5160000 + number++, What = what, Owner = owner, SparesOwner = owner >= 0, At = from, To = to, Speed = speed, Size = size, From = starts, Until = ends, Weight = sure,
                Kind = from != to ? Danger.Line : starts > 0f ? Danger.Blast : Danger.Ball,
            });
        }
    }
}
