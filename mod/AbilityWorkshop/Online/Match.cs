using System;
using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Core;
using AbilityWorkshop.Shop;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

namespace AbilityWorkshop.Online
{
    /// <summary>The parts of an online match with friends: shares the builds and lets a round start only when everyone has them.</summary>
    internal static class Match
    {
        private const float Every = 0.15f, LongestWait = 15f;

        private enum Wish { None, NextRound, Match }

        private static readonly SteamRoom room = new SteamRoom();
        private static readonly Sharing sharing = new Sharing(room, Plugin.Version) { Bots = Bots };
        private static Wish wish;
        private static float next, wishedAt;

        /// <summary>What the player on this computer is doing. The shop sets it.</summary>
        internal static Doing Doing;

        internal static void Install(Harmony harmony)
        {
            Stage.Every("sharing parts", Tick);
            BoplShared.OneStart.Install(harmony);
            harmony.PatchAll(typeof(NextRound));
            harmony.PatchAll(typeof(Suggested));
            harmony.PatchAll(typeof(FirstRound));
        }

        internal static bool InLobby => SteamManager.instance != null && SteamClient.IsValid && SteamManager.instance.currentLobby.Id.Value != 0;
        /// <summary>The names of everyone who can't play with parts, so nobody can.</summary>
        internal static List<string> Without => InLobby ? sharing.Without.Select(room.Name).ToList() : new List<string>();
        internal static bool Hosting => InLobby && sharing.Hosting;

        /// <summary>The owner of the lobby also shops for the bots of the match.</summary>
        private static IEnumerable<(ulong, List<Build>)> Bots() => !GameLobby.isOnlineGame ? Enumerable.Empty<(ulong, List<Build>)>()
            : PlayerHandler.Get().PlayerList().Where(p => BoplShared.BotId.Is(p.steamId)).OrderBy(p => p.Id)
                .Select(p => (p.steamId.Value, Screens.Seats.IsGuest(p) ? Screens.Seats.GuestWallet.Active.Where(b => b.Parts.Length > 0 && p.Abilities.Any(a => a.name == b.Ability)).ToList() : p.Abilities.Select(a => a.name).Distinct().Select(a => Screens.BotParts.For(p, a)).Where(b => b.Parts.Length > 0).ToList()));

        internal static bool IsReady(ulong member) => InLobby && sharing.IsReady(member);
        internal static bool IsBusy(ulong member) => InLobby && sharing.Busy.Contains(member);

        /// <summary>What a player uses in the round that starts now. Everyone asks the same list.</summary>
        internal static IEnumerable<Build> Choices(Player player)
        {
            if (!InLobby) return Array.Empty<Build>();
            Dictionary<ulong, List<Build>> list = sharing.Read();
            // One player missing means somebody doesn't have the list, so better no parts at all.
            if (PlayerHandler.Get().PlayerList().Any(p => !BoplShared.BotId.Is(p.steamId) && !list.ContainsKey(p.steamId))) return Array.Empty<Build>();
            return list.TryGetValue(player.steamId, out List<Build> builds) ? builds : new List<Build>();
        }

        /// <summary>What another player has told everyone so far, also before the round starts.</summary>
        internal static IEnumerable<Build> Preview(Player player) => !InLobby ? Enumerable.Empty<Build>()
            : !BoplShared.BotId.Is(player.steamId) ? sharing.Told(player.steamId)
            : sharing.Read().TryGetValue(player.steamId, out List<Build> builds) ? builds : Enumerable.Empty<Build>();

        private static void Tick()
        {
            if (!InLobby) { wish = Wish.None; Doing = Doing.Looking; sharing.Unfreeze(); return; }
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Every;
            sharing.Look(Between);
            if (!Between || GameSession.inMenus) Doing = Doing.Looking; // nobody is in the workshop there
            // Whoever opens the game's own ability list after pressing the button isn't ready any more.
            if (Doing == Doing.Ready && ListOpen) Doing = Doing.Looking;
            sharing.Tell(Wallet.Of(0).Active, Doing);
            sharing.Tick();
            if (!sharing.Hosting) { wish = Wish.None; return; }
            if (wish == Wish.None && OnScoreScreen && !BoplShared.OneStart.TooLate && sharing.AllReady && GameAgrees) { wish = Wish.NextRound; wishedAt = Time.unscaledTime; }
            if (wish == Wish.None || !Fine) return;
            // The game checks once more whether everyone is ready, and then asks us again.
            Wish now = wish;
            wish = Wish.None;
            if (now == Wish.NextRound && OnScoreScreen) Screens.Pages.LetGo();
            if (now == Wish.NextRound && OnScoreScreen) WinnerTriangleCanvas.instance.charStatsList.OnClick_NextLevel();
            if (now == Wish.Match && GameSession.inMenus) CharacterSelectHandler_online.TryStartGame(false);
        }

        private static bool OnScoreScreen => WinnerTriangleCanvas.instance != null && WinnerTriangleCanvas.instance.charStatsList.isActiveAndEnabled;
        /// <summary>The game's own idea of ready, which travels by itself and can be a moment later.</summary>
        private static bool GameAgrees => SteamManager.instance.connectedPlayers.All(c => c.lobby_isReady || PlayerHandler.Get().PlayerList().Any(p => p.WonThisRound && p.steamId == c.id));
        private static bool ListOpen => PlayerHandler.Get().PlayerList().Any(p => p.IsLocalPlayer && p.HasAbilitySelectOpenend);
        /// <summary>The score screen is still there for the first seconds of the next round, but then it doesn't count any more.</summary>
        private static bool Between => GameSession.inMenus || OnScoreScreen && GameSessionHandler.GameIsPaused;
        private static bool Fine => sharing.Settled && !sharing.Busy.Any() || Time.unscaledTime - wishedAt > LongestWait;

        /// <summary>Asked right before the owner of the lobby starts a round.</summary>
        private static bool MayStart(Wish what)
        {
            if (!InLobby || !SteamManager.LocalPlayerIsLobbyOwner) return true;
            if (wish == Wish.None) wishedAt = Time.unscaledTime;
            if (Fine)
            {
                wish = Wish.None;
                if (!sharing.Settled) sharing.GiveUp();
                sharing.Freeze();
                return true;
            }
            // Whoever is still building isn't rushed. They say so themselves when they're done.
            if (sharing.Busy.Any()) { wish = Wish.None; return false; }
            wish = what;
            return false;
        }

        [HarmonyPatch(typeof(CharacterStatsList), "TryStartNextLevel_online")]
        private static class NextRound
        {
            private static bool Prefix(bool allReady)
            {
                if (BoplShared.OneStart.TooLate) return false;
                // A guest's button only reaches the owner while the owner looks at the score, not from inside the
                // workshop. So the guest also counts as ready, and the round starts as soon as the owner is too.
                if (InLobby && !SteamManager.LocalPlayerIsLobbyOwner && !ListOpen) Doing = Doing.Ready;
                return !allReady || MayStart(Wish.NextRound);
            }
        }

        [HarmonyPatch(typeof(CharacterStatsList), nameof(CharacterStatsList.OnNextLevelWasSuggested))]
        private static class Suggested
        {
            private static bool Prefix() => !BoplShared.OneStart.TooLate && (GameSessionHandler.GameIsPaused || MayStart(Wish.NextRound));
        }

        [HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.TryStartGame))]
        private static class FirstRound
        {
            private static readonly AccessTools.FieldRef<CharacterSelectHandler_online> Handler = AccessTools.StaticFieldRefAccess<CharacterSelectHandler_online>(AccessTools.Field(typeof(CharacterSelectHandler_online), "selfRef"));
            private static readonly AccessTools.FieldRef<CharacterSelectHandler_online, bool> Starting = AccessTools.FieldRefAccess<CharacterSelectHandler_online, bool>("isStartingAGame");

            private static bool Prefix(bool ___allReadyForMoreThanOneFrame) =>
                !CharacterSelectHandler_online.startButtonAvailable || !___allReadyForMoreThanOneFrame || Handler() == null || Starting(Handler()) || MayStart(Wish.Match);
        }

        private sealed class SteamRoom : IRoom
        {
            private static Lobby Lobby => SteamManager.instance.currentLobby;

            public ulong Me => SteamClient.SteamId;
            public ulong Owner => Lobby.Owner.Id;
            public IReadOnlyList<ulong> Members => Lobby.Members.Select(m => m.Id.Value).ToList();
            public string Theirs(ulong member, string key) => Lobby.GetMemberData(new Friend(member), key) ?? "";
            public void SetMine(string key, string value) => Lobby.SetMemberData(key, value);
            public string Shared(string key) => Lobby.GetData(key) ?? "";
            public void SetShared(string key, string value) => Lobby.SetData(key, value);
            internal string Name(ulong member) => new Friend(member).Name;
        }
    }
}
