using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AbilityWorkshop.Shop;
using HarmonyLib;

namespace AbilityWorkshop.Screens
{
    /// <summary>Who plays on this computer, and which wallet is theirs.</summary>
    internal static class Seats
    {
        private static Func<Player, bool>? bot;

        /// <summary>Bots come from the Game Improvements mod, if it's there.</summary>
        internal static bool IsBot(Player player)
        {
            if (GameLobby.isOnlineGame) return BoplShared.BotId.Is(player.steamId);
            if (bot == null)
            {
                MethodInfo? of = AccessTools.Method(AccessTools.TypeByName("GameImprovements.Bots.BotMatch"), "Of", new[] { typeof(Player) });
                bot = of == null ? _ => false : one => of.Invoke(null, new object[] { one }) != null;
            }
            return bot(player);
        }

        /// <summary>A second person on the computer of the lobby's owner. They play with what "player 2" built in local games.</summary>
        internal static bool IsGuest(Player player) => GameLobby.isOnlineGame && BoplShared.BotId.IsPerson(player.steamId);
        internal static Wallet GuestWallet => Shop.Wallet.Of(1);

        /// <summary>What the button at the top is called on this player's controller.</summary>
        internal static string North(Player player) => player.inputDevice is UnityEngine.InputSystem.DualShock.DualShockGamepad || player.inputDevice?.name.StartsWith("PlayStation") == true ? "triangle" : "y";

        internal static bool IsHere(Player player) => GameLobby.isOnlineGame ? player.IsLocalPlayer && !IsGuest(player) : !IsBot(player);

        /// <summary>The people on this computer, in the order they sit.</summary>
        internal static List<Player> Here => PlayerHandler.Get().PlayerList().Where(IsHere).OrderBy(p => p.Id).ToList();

        internal static Wallet Wallet(Player player) => Shop.Wallet.Of(Math.Max(0, Here.FindIndex(p => p.Id == player.Id)));
    }
}
