using System;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// Some abilities of BoplAbilities do more when you press their button again while the thing is still there. This is
    /// where a bot decides to do that. Like the omens, it only knows that mod by name.
    /// </summary>
    internal static class Recalls
    {
        private static bool looked;
        private static Action<Action<string, int, Vector2, float, float>>? read;
        private static Brain me = null!;
        private static string wanted = "";

        /// <summary>The ability whose button is worth pressing again right now, or nothing.</summary>
        internal static string Now(Brain brain)
        {
            if (!looked)
            {
                looked = true;
                if (!Chainloader.PluginInfos.TryGetValue("boplabilities", out var mod) || mod == null) return "";
                MethodInfo? method = Type.GetType("BoplAbilities.Core.Signs, BoplAbilities")?.GetMethod("Listening", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (method != null) read = (Action<Action<string, int, Vector2, float, float>>)method.CreateDelegate(typeof(Action<Action<string, int, Vector2, float, float>>));
            }
            if (read == null || !brain.HasFoe) return "";
            me = brain;
            wanted = "";
            read(judge);
            return wanted;
        }

        private static readonly Action<string, int, Vector2, float, float> judge = Judge;

        private static void Judge(string what, int owner, Vector2 at, float reach, float left)
        {
            if (owner != me.Player.Id) return;
            Vector2 foe = me.Ahead(0.05f);
            float there = (foe - at).magnitude;
            bool good = false;
            switch (what)
            {
                case "Decoy":
                    // Never when it would take the bot along.
                    good = there < reach * 0.85f && (me.Me.At - at).magnitude > reach + 1.2f;
                    break;
                case "Force Dome":
                    // It's worth more than the shelter when nothing is coming, or when they are about to walk off anyway.
                    good = there < reach - 1.2f && me.Fear < 0.5f && !me.Foe.Transformed;
                    break;
                case "Sticky Charge":
                case "Arc Reactor":
                    // The reactor is worth more than one blast as long as nobody stands next to it.
                    good = there < reach * 0.88f && (me.Me.At - at).magnitude > reach + 0.8f && !(me.Foe.Doing is "Phase" or "Payback");
                    break;
                case "Nano Wall":
                    // Only forward, and only if they are right in front of it.
                    good = there < 10f && Vector2.Dot(foe - at, at - me.Me.At) > 0f && Mathf.Abs(Vector2.Dot(foe - at, Vector2.Perpendicular((at - me.Me.At).normalized))) < reach + 0.6f && me.Fear < 0.6f;
                    break;
                case "Upside Down":
                {
                    if (there > reach * 0.95f || me.Foe.Ground) break;
                    bool water = me.View.Free(foe, Vector2.down, 60f) > 45f;
                    // Over the water right away. Otherwise only just before they would get away or it ends by itself.
                    good = water || left < 0.3f || foe.y - at.y > reach * 0.72f;
                    break;
                }
            }
            if (good) wanted = what;
        }
    }
}
