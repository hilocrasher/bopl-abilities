using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Online;
using TMPro;
using UnityEngine;

namespace AbilityWorkshop.Screens
{
    /// <summary>On the score screen: what the round was worth, and the way into the workshop.</summary>
    internal static class CardPage
    {
        private const float Wide = 470f, Right = 40f, Top = 124f;
        private static string shown = "";

        /// <summary>What there is to say about the others. Only online.</summary>
        private static List<(string text, bool bad)> News()
        {
            var news = new List<(string, bool)>();
            if (!GameLobby.isOnlineGame) return news;
            List<string> without = Match.Without;
            if (without.Count > 0) { news.Add(($"parts are off. {string.Join(" and ", without)} needs the same ability workshop.", true)); return news; }
            foreach (Player player in PlayerHandler.Get().PlayerList().Where(p => !p.IsLocalPlayer))
                if (Match.IsBusy(player.steamId)) news.Add((Slimes.Name(player) + " is in the workshop.", false));
                else if (Match.IsReady(player.steamId)) news.Add((Slimes.Name(player) + " is ready.", false));
            return news;
        }

        internal static void Tick() { if (string.Join("|", News()) != shown) Pages.Redraw(); }

        internal static void Paint(Board board)
        {
            board.Clear();
            List<Player> here = Seats.Here;
            var news = News();
            shown = string.Join("|", news);
            float high = 28f + here.Count * 178f + news.Count * 62f;
            var area = Draw.Framed(board.Root, 1920f - Wide - Right, Top, Wide, high, 36f, Draw.White, Draw.Ink, 6f).transform;
            float y = 14f;
            foreach (Player player in here)
            {
                int got = Earnings.Last.TryGetValue(player.Id, out int coins) ? coins : 0;
                Slimes.Show(area, 18f, y, 64f, player, player.IsMostRecentWinner);
                Draw.Words(area, 96f, y, 190f, 64f, $"+{got} coins", 40f, Draw.Ink);
                Draw.Coins(area, 300f, y + 10f, 44f, Seats.Wallet(player).Coins, Draw.Ink);
                board.Add("open" + player.Id, area, 18f, y + 74f, Wide - 48f, 74f, "open the workshop", 36f, Draw.Orange, () => Pages.Open(player));
                Draw.Words(area, 18f, y + 148f, Wide - 48f, 28f, player.UsesKeyboardAndMouse ? "or press tab" : "or press " + Seats.North(player), 22f, Draw.Ink, TextAlignmentOptions.Center);
                y += 178f;
            }
            foreach (var (text, bad) in news)
            {
                Draw.Words(area, 24f, y, Wide - 60f, 56f, text, 24f, bad ? Draw.Warn : Draw.Ink, TextAlignmentOptions.Left, wrap: true);
                y += 62f;
            }
        }
    }
}
