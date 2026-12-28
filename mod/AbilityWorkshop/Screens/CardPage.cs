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
            // With several people on one computer there's only one line for each, or the card would cover the game's own ability lists.
            bool tight = here.Count * 178f + news.Count * 62f > 370f;
            float each = tight ? 84f : 178f, high = 28f + here.Count * each + news.Count * 62f;
            var area = Draw.Framed(board.Root, 1920f - Wide - Right, Top, Wide, high, 36f, Draw.White, Draw.Ink, 6f).transform;
            float y = 14f;
            foreach (Player player in here)
            {
                int got = Earnings.Last.TryGetValue(player.Id, out int coins) ? coins : 0;
                string key = player.UsesKeyboardAndMouse ? "or press tab" : "or press " + Seats.North(player);
                if (tight)
                {
                    Slimes.Show(area, 18f, y + 4f, 60f, player, player.IsMostRecentWinner);
                    Draw.Words(area, 90f, y + 4f, 56f, 60f, $"+{got}", 34f, Draw.Ink);
                    Draw.Coins(area, 146f, y + 14f, 40f, Seats.Wallet(player).Coins, Draw.Ink);
                    board.Add("open" + player.Id, area, 246f, y + 2f, Wide - 276f, 52f, "workshop", 28f, Draw.Orange, () => Pages.Open(player));
                    Draw.Words(area, 246f, y + 54f, Wide - 276f, 24f, key, 19f, Draw.Ink, TextAlignmentOptions.Center);
                    y += each;
                    continue;
                }
                Slimes.Show(area, 18f, y, 64f, player, player.IsMostRecentWinner);
                Draw.Words(area, 96f, y, 190f, 64f, $"+{got} coins", 40f, Draw.Ink);
                Draw.Coins(area, 300f, y + 10f, 44f, Seats.Wallet(player).Coins, Draw.Ink);
                board.Add("open" + player.Id, area, 18f, y + 74f, Wide - 48f, 74f, "open the workshop", 36f, Draw.Orange, () => Pages.Open(player));
                Draw.Words(area, 18f, y + 148f, Wide - 48f, 28f, key, 22f, Draw.Ink, TextAlignmentOptions.Center);
                y += each;
            }
            foreach (var (text, bad) in news)
            {
                Draw.Words(area, 24f, y, Wide - 60f, 56f, text, 24f, bad ? Draw.Warn : Draw.Ink, TextAlignmentOptions.Left, wrap: true);
                y += 62f;
            }
        }
    }
}
