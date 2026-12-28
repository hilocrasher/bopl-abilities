using System.Collections.Generic;
using System.Linq;
using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Extras
{
    /// <summary>
    /// Maps somebody doesn't want to see again. Whoever owns the lobby picks the next map and tells the others, as the game
    /// always does, so only their list counts.
    /// </summary>
    internal static class Maps
    {
        internal static void Install(Harmony harmony) => harmony.PatchAll(typeof(Pick));

        internal static HashSet<int> Skipped => new HashSet<int>(Options.Maps.Value.Split(',').Select(s => int.TryParse(s, out int n) ? n : -1).Where(n => n >= 0));
        internal static bool Chooses => !GameSession.inMenus && (!GameLobby.isOnlineGame || SteamManager.LocalPlayerIsLobbyOwner);
        internal static bool SkipsThis => Skipped.Contains(Now);
        private static int Now => shown;
        private static int shown;

        internal static void Skip(bool skip)
        {
            HashSet<int> all = Skipped;
            if (skip) all.Add(Now); else all.Remove(Now);
            Options.Maps.Value = string.Join(",", all.OrderBy(n => n));
        }

        [HarmonyPatch(typeof(GameSession), nameof(GameSession.RandomBagLevel))]
        private static class Pick
        {
            private static bool Prefix(ref int __result, ref bool[] ___playedLevelsBag, ref byte ___currentLevel)
            {
                HashSet<int> skip = Skipped;
                if (skip.Count == 0) return true;
                bool[] played = ___playedLevelsBag;
                played[___currentLevel] = true;
                List<int> left = Enumerable.Range(0, played.Length).Where(i => !played[i] && !skip.Contains(i)).ToList();
                if (left.Count == 0)
                {
                    for (int i = 0; i < played.Length; i++) played[i] = false;
                    int before = ___currentLevel;
                    left = Enumerable.Range(0, played.Length).Where(i => i != before && !skip.Contains(i)).ToList();
                    if (left.Count == 0) return true; // every single one is skipped, so the game picks as usual
                }
                ___currentLevel = (byte)left[Random.Range(0, left.Count)];
                __result = ___currentLevel;
                return false;
            }
        }

        /// <summary>The next map is chosen while this one is still on the screen, so remember which one is really there.</summary>
        internal static void Look()
        {
            string name = UnityEngine.SceneManagement.SceneManager.GetSceneAt(0).name;
            if (name == scene) return;
            scene = name;
            if (!GameSession.inMenus) shown = GameSession.CurrentLevel();
        }
        private static string scene = "";
    }
}
