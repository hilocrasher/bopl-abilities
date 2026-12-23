using HarmonyLib;

namespace BoplAbilities
{
    /// <summary>
    /// Keeps public matchmaking blocked while this mod is loaded, so modded play stays with friends.
    /// The game looks for the "BepInEx_Manager" object to decide this, but that object is gone by the
    /// main menu, so without this patch the game would think no mods are loaded.
    /// </summary>
    [HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.CheckForMods))]
    internal static class MatchmakingBlock
    {
        private static void Postfix() => CharacterSelectHandler_online.hasMods = true;
    }
}
