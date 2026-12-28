using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using UnityEngine;

namespace GameImprovements.Extras
{
    /// <summary>When every person is out and only bots fight on, the rest of the round plays faster. Local matches only.</summary>
    internal static class Hurry
    {
        private const float Speed = 3f, Wait = 1.5f;
        private static float outSince = -1f;

        internal static bool On { get; private set; }
        internal static int Times { get; private set; }

        internal static void Install() => Stage.Every("fast forward", Tick);

        private static bool OnlyBotsLeft()
        {
            if (!BotMatch.Any || GameLobby.isOnlineGame || GameLobby.isPlayingAReplay || GameSession.inMenus || GameSessionHandler.HasGameEnded() || GameSessionHandler.GameIsPaused) return false;
            Player[] people = PlayerHandler.Get().PlayerList().Where(p => BotMatch.Of(p) == null).ToArray();
            return people.Length > 0 && people.All(p => !p.IsAlive && !p.ignoreAllInputs); // with the exit menu open, nothing runs away
        }

        private static void Tick()
        {
            if (!OnlyBotsLeft()) outSince = -1f;
            else if (outSince < 0f) outSince = Time.unscaledTime;
            bool now = Options.Hurry && outSince >= 0f && Time.unscaledTime - outSince > Wait; // somebody who comes back gets their moment
            if (now == On) return;
            On = now;
            if (!LostPad.Waiting) Time.timeScale = now ? Speed : 1f;
            if (!now) return;
            Times++;
            Note.Show("fast forward");
        }
    }
}
