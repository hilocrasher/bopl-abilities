using HarmonyLib;

namespace BoplShared
{
    /// <summary>
    /// Online the owner of the lobby starts the next round, and a guest's button only asks for it. If the guest pressed
    /// just before the owner did, the game takes that late wish for a new one and starts the running round again. Then
    /// both wait for each other forever. So the owner decides once per score screen, and what comes later is ignored.
    /// </summary>
    internal static class OneStart
    {
        private static readonly AccessTools.FieldRef<GameSessionHandler> Current = AccessTools.StaticFieldRefAccess<GameSessionHandler>(AccessTools.Field(typeof(GameSessionHandler), "selfRef"));
        private static readonly AccessTools.FieldRef<GameSessionHandler, bool> Over = AccessTools.FieldRefAccess<GameSessionHandler, bool>("gameOver");
        /// <summary>The round after which the owner has already decided how it goes on. Compared as an object, because the level is gone by then.</summary>
        private static object? decided;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Next));
            harmony.PatchAll(typeof(Back));
            harmony.PatchAll(typeof(Wished));
            harmony.PatchAll(typeof(Started));
            harmony.PatchAll(typeof(WentBack));
        }

        /// <summary>For the owner of the lobby: the round is still going, or it's already decided what comes after it.</summary>
        internal static bool TooLate
        {
            get
            {
                if (!GameLobby.isOnlineGame || GameSession.inMenus || SteamManager.instance == null || !SteamManager.LocalPlayerIsLobbyOwner) return false;
                GameSessionHandler round = Current();
                return !(round is null) && (ReferenceEquals(decided, round) || !Over(round));
            }
        }

        [HarmonyPatch(typeof(CharacterStatsList), "TryStartNextLevel_online"), HarmonyPriority(Priority.First)]
        private static class Next { private static bool Prefix() => !TooLate; }

        [HarmonyPatch(typeof(CharacterStatsList), "TryReturnToAbilitySelect_online"), HarmonyPriority(Priority.First)]
        private static class Back { private static bool Prefix() => !TooLate; }

        [HarmonyPatch(typeof(CharacterStatsList), nameof(CharacterStatsList.OnNextLevelWasSuggested)), HarmonyPriority(Priority.First)]
        private static class Wished { private static bool Prefix() => !TooLate; }

        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.HostNextLevel))]
        private static class Started { private static void Postfix() => decided = Current(); }

        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.BroadcastBacktoAbilityCommand))]
        private static class WentBack { private static void Postfix() => decided = Current(); }
    }
}
