using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>Only for the eyes: how much of an invisible player is left to see. It follows the game's own fading, so nothing around a slime gives it away.</summary>
    internal static class Unseen
    {
        private const float Lasts = Invisibility.duration, Online = 0.2f;

        /// <summary>1 is all of them, 0 nothing.</summary>
        internal static float Shown(int id)
        {
            Player player = PlayerHandler.Get().GetPlayer(id);
            if (player == null || !player.isInvisible) return 1f;
            float left = Lasts - (float)player.timeSpentInvisible;
            float shown = 1f - Mathf.SmoothStep(0f, 1f, left <= 1f ? left : (float)player.timeSinceEnteredAbility);
            // Online the game keeps a hint of you on your own screen.
            return GameLobby.isOnlineGame && player.IsLocalPlayer ? Mathf.Max(Online, shown) : shown;
        }
    }
}
