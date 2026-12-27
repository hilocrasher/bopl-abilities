using System;
using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Online;
using AbilityWorkshop.Shop;
using TMPro;
using UnityEngine;

namespace AbilityWorkshop.Screens
{
    /// <summary>Everybody sees what the others built. Online the round starts once everyone has pressed ready.</summary>
    internal static class VersusPage
    {
        private static string shown = "";

        private static string State() => string.Join("|", PlayerHandler.Get().PlayerList().Select(p => Status(p) + string.Join(",", p.Abilities.Select(a => Of(p, a.name).Text)))) + Match.Doing;

        private static string Status(Player player)
        {
            if (Seats.IsBot(player)) return "ready";
            if (!GameLobby.isOnlineGame) return "";
            if (player.IsLocalPlayer) return Match.Doing == Doing.Ready ? "ready" : "";
            return Match.IsReady(player.steamId) ? "ready" : Match.IsBusy(player.steamId) ? "building" : "looking at the score";
        }

        private static Build Of(Player player, string ability) =>
            Seats.IsHere(player) ? Seats.Wallet(player).For(ability)
            : Seats.IsBot(player) && !GameLobby.isOnlineGame ? BotParts.For(player, ability)
            : Match.Preview(player).FirstOrDefault(b => b.Ability == ability) ?? new Build(ability, Array.Empty<Part>());

        internal static void Tick() { if (State() != shown) Pages.Redraw(); }

        internal static void Paint(Board board)
        {
            shown = State();
            board.Clear();
            board.Backdrop(Draw.Deep);
            Draw.Words(board.Root, 60f, 40f, 1400f, 80f, "see what you're up against", 66f, Draw.White);
            Draw.Words(board.Root, 60f, 118f, 1700f, 40f, GameLobby.isOnlineGame ? "everyone sees what the others built. the round starts when everyone is ready." : "this is what everyone plays with next round.", 30f, Draw.Pale);

            List<Player> players = PlayerHandler.Get().PlayerList();
            float gap = 28f, wide = Mathf.Min(700f, (1800f - gap * (players.Count - 1)) / players.Count), x = 960f - (wide * players.Count + gap * (players.Count - 1)) / 2f;
            foreach (Player player in players)
            {
                Transform area = Draw.Framed(board.Root, x, 210f, wide, 610f, 40f, Draw.White, Draw.Ink, 6f).transform;
                Slimes.Show(area, 22f, 16f, 92f, player);
                string status = Status(player);
                // With three or four players there's no room next to the name.
                bool under = status != "" && wide < 620f;
                Draw.Words(area, 128f, under ? 10f : 16f, wide - 140f - (status == "" || under ? 20f : 220f), under ? 56f : 92f, Slimes.Name(player), 46f, Draw.Ink);
                if (status != "")
                {
                    float left = under ? 126f : wide - 242f, top = under ? 66f : 36f, high = under ? 42f : 54f;
                    Draw.Box(area, left, top, 206f, high, high / 2f, status == "ready" ? Draw.Better : Draw.Pale);
                    Draw.Words(area, left + 6f, top, 194f, high, status, under ? 24f : 28f, status == "ready" ? Draw.White : Draw.Ink, TextAlignmentOptions.Center);
                }
                foreach (int i in WorkshopPage.Order(player))
                {
                    float y = 128f + Array.IndexOf(WorkshopPage.Order(player), i) * 156f;
                    Build build = Of(player, player.Abilities[i].name);
                    Draw.Box(area, 22f, y, wide - 56f, 4f, 2f, Draw.Pale);
                    Slimes.Ability(area, 24f, y + 22f, 116f, Slimes.Icon(player, i));
                    if (!build.Plain) Draw.Box(area, 116f, y + 104f, 30f, 30f, 15f, Look.Colors[build.Color]);
                    Draw.Words(area, 162f, y + 24f, wide - 196f, 62f, build.Name, 40f, Draw.Ink);
                    Draw.Words(area, 162f, y + 84f, wide - 196f, 40f, WorkshopPage.PartsOf(build), 28f, Draw.Ink);
                }
                x += wide + gap;
            }

            bool waiting = GameLobby.isOnlineGame && Match.Doing == Doing.Ready;
            board.Add("ready", board.Root, 560f, 870f, 460f, 100f, waiting ? "waiting" : GameLobby.isOnlineGame ? "ready" : "start the round", 46f, Draw.Orange, () =>
            {
                AudioManager.Get()?.Play("accept");
                if (GameLobby.isOnlineGame) { Pages.Tell(Doing.Ready); Pages.Redraw(); }
                else Pages.NextRound();
            }, off: waiting);
            board.Add("change", board.Root, 1050f, 870f, 320f, 100f, "change something", 32f, Draw.White, () => Pages.Go(Page.Workshop));
            if (board.Focused == null) board.Focus = "ready";
        }
    }
}
