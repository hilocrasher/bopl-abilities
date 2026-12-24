using HarmonyLib;

namespace GameImprovements.Core
{
    /// <summary>
    /// Keeps public matchmaking off while this mod is loaded, so modded play stays with friends. The game looks for
    /// an object of the mod loader that is already gone by the main menu, so on its own it would think there are no mods.
    /// </summary>
    [HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.CheckForMods))]
    internal static class FriendsOnly
    {
        private static void Postfix() => CharacterSelectHandler_online.hasMods = true;
    }
}
