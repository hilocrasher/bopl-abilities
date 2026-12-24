using BoplAbilities.Core;
using HarmonyLib;
using UnityEngine.InputSystem;

namespace BoplAbilities.Stones
{
    /// <summary>
    /// The Snap needs a button of its own. The game sends one to everybody that it never uses during a round: Select.
    /// On a controller that's a real button. On a keyboard it's Escape, which also opens the menu, so during a round
    /// a key of our own takes its place.
    /// </summary>
    [HarmonyPatch(typeof(InputUpdater), "Update")]
    internal static class SnapKey
    {
        private static void Prefix(Player ___linkedPlayer, Player.InputProfile ___inputProfile)
        {
            Keyboard keys = Keyboard.current;
            if (___linkedPlayer == null || !___linkedPlayer.UsesKeyboardAndMouse || keys == null || TutorialGameHandler.isInTutorial) return;
            bool playing = !GameSession.inMenus && !GameSessionHandler.HasGameEnded();
            ___inputProfile.selectButton_IS_DOWN = playing
                ? Tuning.SnapKey != Key.None && keys[Tuning.SnapKey].isPressed
                : keys.escapeKey.isPressed || keys.backspaceKey.isPressed;
        }

        /// <summary>What to press, for the bar.</summary>
        internal static string Label(Player player) => player.UsesKeyboardAndMouse ? Tuning.SnapKey.ToString() : "Select";
    }
}
