using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using GameImprovements.Core;
using GameImprovements.Extras;
using GameImprovements.Online;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.BotLab
{
    /// <summary>
    /// Order nightnet=1 next to net=1: only one of the two copies keeps switching settings during the match, one hangs for
    /// a while (hang=seconds), and the owner starts the score over. Both have to stay in the same match and count the same.
    /// </summary>
    internal sealed class NightNet : MonoBehaviour
    {
        internal bool Host;
        private static readonly string[] flips = { "Mouse", "Guide", "Through", "Crosshair", "Corners", "Feed", "Again", "Hurry", "Cooldowns", "Stats", "Signal", "Graphics", "Sharp", "Smooth", "Depth", "Triggers", "Lights", "Bots", "Sets" };
        private float next = 6f, told, hungAt = -1f;
        private int flipped, shot, shown;
        private bool over, hung;
        private readonly HashSet<string> said = new HashSet<string>();

        private void Update()
        {
            if (GameSession.inMenus || !GameLobby.isOnlineGame) return;
            float now = Time.realtimeSinceStartup;
            if (!Host && now > next)
            {
                next = now + 0.7f;
                ConfigEntry<bool> one = NightLab.Entry<bool>(flips[Random.Range(0, flips.Length)]);
                one.Value = !one.Value; flipped++;
                if (flipped % 5 == 0) { ConfigEntry<float> much = NightLab.Entry<float>(new[] { "Glow", "Colors", "Haptics", "StickSpeed" }[flipped / 5 % 4]); much.Value = Random.Range(0.3f, 2f); }
            }
            float hang = float.Parse(BotLab.Order("hang", "0"));
            if (!Host && hang > 0f && !hung && now > 45f) { hung = true; hungAt = now; BotLab.Say($"NET night: this copy hangs for {hang} s"); System.Threading.Thread.Sleep((int)(hang * 1000)); }
            if (Host && Signal.Says != "" && said.Add(Signal.Says)) { BotLab.Say("NET night: " + Signal.Says); if (shot++ < 1) ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, "waiting.png")); }
            if (Host && Signal.Visible && shown < 2 && now > 25f + shown * 15f) { shown++; ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"signal{shown}.png")); }
            if (Host && !over && now > 40f && !GameSessionHandler.HasGameEnded()) { over = true; BotLab.Say("NET night: the owner starts the score over at " + Score()); Board.StartOver(); Options.Maps.Value = "1,2,3"; }
            if (now - told > 15f && GameSessionHandler.HasGameEnded()) { told = now; BotLab.Say($"NET night: score {Score()}, switched {flipped} times"); }
        }

        private static string Score() => string.Join(" : ", PlayerHandler.Get().PlayerList().OrderBy(p => p.Id).Select(p => $"P{p.Id} {p.GamesWon} (kills {Board.Of(p.Id).Kills}, deaths {Board.Of(p.Id).Deaths}, {Board.Of(p.Id).Favorite})"));
    }
}
