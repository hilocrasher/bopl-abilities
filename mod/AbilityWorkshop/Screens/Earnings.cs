using System;
using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Core;
using AbilityWorkshop.Shop;
using HarmonyLib;

namespace AbilityWorkshop.Screens
{
    /// <summary>Coins at the end of every round: three for winning, two for losing, two for everyone if nobody won.</summary>
    internal static class Earnings
    {
        /// <summary>What each player got for the last round.</summary>
        internal static readonly Dictionary<int, int> Last = new Dictionary<int, int>();

        private static void Pay(bool draw)
        {
            try
            {
                Last.Clear();
                if (TutorialGameHandler.isInTutorial || GameLobby.isPlayingAReplay) return;
                foreach (Player player in PlayerHandler.Get().PlayerList())
                {
                    int coins = !draw && player.IsMostRecentWinner ? Wallet.ForWinning : Wallet.ForLosing;
                    Last[player.Id] = coins;
                    if (Seats.IsHere(player)) Seats.Wallet(player).Earn(coins);
                    else if (Seats.IsGuest(player)) { if (player.IsLocalPlayer) Seats.GuestWallet.Earn(coins); }
                    else if (Seats.IsBot(player)) BotParts.Earn(player, coins);
                }
            }
            catch (Exception e) { Plugin.Once("coins", e); }
        }

        [HarmonyPatch(typeof(GameSessionHandler), "WinGame")]
        internal static class Won { private static void Postfix() => Pay(false); }

        [HarmonyPatch(typeof(GameSessionHandler), "DeclareGameUndecided")]
        internal static class Nobody { private static void Postfix() => Pay(true); }
    }

    /// <summary>
    /// Bots collect coins during a match and spend them on whatever fits the abilities they have. They start with as much
    /// as the best equipped person here has put on their own three.
    /// </summary>
    internal static class BotParts
    {
        private sealed class Purse
        {
            internal int Coins;
            internal readonly HashSet<Part> Owned = new HashSet<Part>();
            internal readonly Dictionary<string, Build> Builds = new Dictionary<string, Build>();
        }

        private static readonly Dictionary<Player, Purse> purses = new Dictionary<Player, Purse>();

        internal static void Earn(Player bot, int coins) => Of(bot).Coins += coins;

        private static Purse Of(Player bot)
        {
            if (purses.TryGetValue(bot, out Purse purse)) return purse;
            foreach (Player gone in purses.Keys.Where(p => !PlayerHandler.Get().PlayerList().Contains(p)).ToList()) purses.Remove(gone);
            int most = Seats.Here.Select(p => p.Abilities.SelectMany(a => Seats.Wallet(p).For(a.name).Parts).Distinct().Sum(part => PartInfo.Of(part).Price)).DefaultIfEmpty(0).Max();
            return purses[bot] = new Purse { Coins = most };
        }

        /// <summary>Before a round: buys what it can afford and puts it on.</summary>
        internal static IEnumerable<Build> Spend(Player bot)
        {
            if (!Options.Bots) return Array.Empty<Build>();
            Purse purse = Of(bot);
            string[] kit = bot.Abilities.Select(a => a.name).Distinct().ToArray();
            for (int tries = 0; tries < 6; tries++)
            {
                List<Part> wanted = kit.SelectMany(Fits.For).Distinct().Where(p => !purse.Owned.Contains(p) && PartInfo.Of(p).Price <= purse.Coins).ToList();
                if (wanted.Count == 0) break;
                Part pick = wanted[UnityEngine.Random.Range(0, wanted.Count)];
                purse.Owned.Add(pick);
                purse.Coins -= PartInfo.Of(pick).Price;
            }
            foreach (string ability in kit)
            {
                if (purse.Builds.TryGetValue(ability, out Build has) && has.Parts.Length == PartInfo.Most) continue;
                List<Part> put = (has?.Parts ?? Array.Empty<Part>()).ToList();
                foreach (Part more in purse.Owned.Where(p => Fits.Can(ability, p) && !put.Contains(p)).OrderBy(_ => UnityEngine.Random.value).Take(PartInfo.Most - put.Count)) put.Add(more);
                if (put.Count > 0) purse.Builds[ability] = new Build(ability, put);
            }
            return kit.Where(purse.Builds.ContainsKey).Select(a => purse.Builds[a]);
        }

        /// <summary>What it plays with, without buying anything new.</summary>
        internal static Build For(Player bot, string ability) => purses.TryGetValue(bot, out Purse purse) && purse.Builds.TryGetValue(ability, out Build build) ? build : new Build(ability, Array.Empty<Part>());
    }
}
