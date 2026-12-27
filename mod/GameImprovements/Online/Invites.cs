using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Core;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameImprovements.Online
{
    /// <summary>Who asks you to come, and into which lobby.</summary>
    internal readonly struct Asker
    {
        internal readonly ulong Id, Room;
        internal readonly string Name;
        internal Asker(ulong id, string name, ulong room) { Id = id; Name = name; Room = room; }
    }

    /// <summary>
    /// Invites inside the game. The game itself only opens Steam's overlay, which never shows up under Wine. Friends on
    /// your own list get them straight from game to game, and ordinary lobby invites show up here too.
    /// </summary>
    internal static class Invites
    {
        private const float KeepsFor = 180f, Patience = 10f;
        private const string Online = "ChSelect_online";

        // Everything that talks to Steam goes through these, so the lab can test the rest without writing to anybody.
        /// <summary>Opens the lobby's door for somebody. Friends of the lobby's owner need nothing, others have to be asked in.</summary>
        internal static Action<ulong> Ticket = id => { if (!new Friend(id).IsFriend) SteamManager.instance.currentLobby.InviteFriend(id); };
        internal static Action<ulong, ulong> Enter = (room, from) =>
            AccessTools.Method(typeof(SteamManager), "OnGameLobbyJoinRequestedCallback").Invoke(SteamManager.instance, new object[] { new Lobby(room), (SteamId)from });
        internal static Func<ulong> MyRoom = () => SteamManager.instance == null || !SteamClient.IsValid || SteamManager.instance.currentLobby.MemberCount < 1 ? 0 : SteamManager.instance.currentLobby.Id.Value;

        private static readonly Dictionary<ulong, float> sent = new Dictionary<ulong, float>();
        private static ulong wanted, joining, knocking;
        private static float wantedSince, joiningSince, knockedAt, cameAt = -100f;
        private static bool expecting;

        /// <summary>The newest invite that hasn't been answered.</summary>
        internal static Asker? Waiting { get; private set; }

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(MenuButton));
            harmony.PatchAll(typeof(CornerButton));
            harmony.PatchAll(typeof(FindButton));
            harmony.PatchAll(typeof(FindLook));
            FriendList.Install(harmony);
            Buddies.Install();
            SteamMatchmaking.OnLobbyInvite += (friend, lobby) => Came(friend.Id.Value, friend.Name, lobby.Id.Value);
            Stage.Every("invites", Tick);
        }

        internal static bool InMenus => GameSession.inMenus && SceneManager.GetActiveScene().name is "MainMenu" or "CharacterSelect" or Online;

        /// <summary>The lobby that friends may walk into right now, 0 while playing or when it's full.</summary>
        internal static ulong Joinable() => InMenus && (SteamManager.instance == null || SteamManager.instance.connectedPlayers.Count < 3) ? MyRoom() : 0;

        internal static bool IsHere(ulong id) => SteamManager.instance != null && SteamManager.instance.connectedPlayers.Any(c => c.id.Value == id);
        internal static bool JustSent(ulong id) => sent.TryGetValue(id, out float at) && Time.unscaledTime - at < 4f;

        internal static void Invite(ulong id)
        {
            if (JustSent(id)) return;
            sent[id] = Time.unscaledTime;
            wanted = id;
            wantedSince = Time.unscaledTime;
            // If Steam was away when the game started, there is no lobby to invite anyone to yet.
            if (MyRoom() == 0 && SteamClient.IsValid) AccessTools.Method(typeof(SteamManager), "createLobby").Invoke(SteamManager.instance, null);
            AudioManager.Get()?.Play("accept");
        }

        internal static void Join(ulong room, ulong from)
        {
            if (Waiting?.Id == from) Waiting = null;
            FriendList.Close();
            if (room == MyRoom()) { GoOnline(); return; }
            joining = room;
            joiningSince = Time.unscaledTime;
            AudioManager.Get()?.Play("accept");
            Enter(room, from);
        }

        /// <summary>Walks over to a friend who's waiting in a lobby. Their game has to open the door first.</summary>
        internal static void Knock(Buddy friend)
        {
            if (Buddies.Mine == null || knocking == friend.Id && Time.unscaledTime - knockedAt < 3f) return;
            knocking = friend.Id;
            knockedAt = Time.unscaledTime;
            AudioManager.Get()?.Play("accept");
            Buddies.Mine.AskIn(friend);
        }

        /// <summary>A friend knocked. Tells them where to go, 0 if they can't come in.</summary>
        internal static ulong Open(ulong id)
        {
            ulong room = Joinable();
            if (room == 0) return 0;
            Ticket(id);
            expecting = true;
            return room;
        }

        internal static void LetIn(ulong room, ulong from)
        {
            if (knocking != from) return; // nobody pulls me into a lobby
            knocking = 0;
            if (InMenus) Join(room, from);
        }

        internal static bool Knocking(ulong id) => knocking == id;

        internal static void Refuse() { Waiting = null; AudioManager.Get()?.Play("decline"); }

        internal static void Came(ulong id, string name, ulong room)
        {
            if (room == 0 || room == MyRoom()) return;
            // The same invite may come in two ways.
            bool again = Waiting is { } w && w.Id == id && w.Room == room;
            Waiting = new Asker(id, string.IsNullOrEmpty(name) ? "a friend" : name, room);
            cameAt = Time.unscaledTime;
            if (InMenus && !again) AudioManager.Get()?.Play("startGame");
        }

        private static void Tick()
        {
            float now = Time.unscaledTime;
            if (Waiting != null && now - cameAt > KeepsFor) Waiting = null;
            if (wanted != 0)
            {
                if (MyRoom() != 0)
                {
                    if (Buddies.Mine?.Find(wanted) is { } friend) { Ticket(wanted); Buddies.Mine.Invite(friend, MyRoom()); expecting = true; }
                    wanted = 0;
                }
                else if (now - wantedSince > Patience) { sent.Remove(wanted); wanted = 0; Note.Show("steam is offline", 3f); }
            }
            if (knocking != 0 && now - knockedAt > Patience * 0.6f) { knocking = 0; Note.Show("nobody opened, invite them instead", 3f); }
            if (joining != 0)
            {
                if (MyRoom() == joining) { joining = 0; GoOnline(); }
                else if (now - joiningSince > Patience) { joining = 0; Note.Show("couldn't join, ask for a new invite", 3f); }
            }
            // Somebody took the invite while I'm still in the main menu.
            if (expecting && SteamManager.instance != null && SteamManager.instance.connectedPlayers.Count > 0) { expecting = false; FriendList.Close(); GoOnline(); }
        }

        private static void GoOnline()
        {
            if (!InMenus || SceneManager.GetActiveScene().name == Online) return;
            PlayerHandler.Get().SetPlayerList(new List<Player>());
            AudioManager.Get()?.Play("menuWhoosh1");
            SceneManager.LoadScene(Online);
        }

        [HarmonyPatch(typeof(InviteFriendsButton), nameof(InviteFriendsButton.Click))]
        private static class MenuButton
        {
            private static bool Prefix(InviteFriendsButton __instance)
            {
                if (__instance.InputActive && __instance.isActiveAndEnabled) FriendList.Open();
                return false;
            }
        }

        [HarmonyPatch(typeof(SteamFrame), nameof(SteamFrame.ClickOpenOverlay))]
        private static class CornerButton
        {
            private static bool Prefix() { if (!InMenus) return true; FriendList.Open(); return false; }
        }

        /// <summary>Looking for strangers is always off with mods, so its button invites friends instead.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.ClickFindButton))]
        private static class FindButton
        {
            private static bool Prefix() { FriendList.Open(); return false; }
        }

        [HarmonyPatch(typeof(CharacterSelectHandler_online), "Update")]
        private static class FindLook
        {
            private static void Postfix(CharacterSelectHandler_online __instance, float ___timeSinceHoverFind)
            {
                TextMeshProUGUI words = __instance.findPlayersText;
                if (words.text != "invite\nfriends") words.text = "invite\nfriends";
                float over = ___timeSinceHoverFind * __instance.fadeSpeed;
                words.color = UnityEngine.Color.Lerp(__instance.darkBlue, UnityEngine.Color.white, over);
                __instance.findPlayersBorder.color = UnityEngine.Color.Lerp(__instance.blue, __instance.orange, over);
            }
        }
    }
}
