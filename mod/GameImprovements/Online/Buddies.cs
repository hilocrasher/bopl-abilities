using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using GameImprovements.Core;
using Steamworks;
using UnityEngine;

namespace GameImprovements.Online
{
    /// <summary>Connects the list of friends to the real game: carries its letters and tells it what you're doing.</summary>
    internal static class Buddies
    {
        private const int Channel = 47;
        private static readonly string file = Path.Combine(Paths.ConfigPath, "gameimprovements-friends.txt");
        private static readonly Dictionary<int, int> won = new Dictionary<int, int>();
        private static float looked = -10f, lookedAround = -100f;
        private static bool listens;

        /// <summary>Null until Steam is there.</summary>
        internal static Crew? Mine;

        /// <summary>Test games are full of made-up things, so they never write to a real person.</summary>
        internal static bool Quiet => Chainloader.PluginInfos.Keys.Any(IsTest);

        /// <summary>Test plugins are called "one of our mods, dot, something". The whole start of the name counts: "boplabilities" itself has "lab" in it.</summary>
        internal static bool IsTest(string plugin) => new[] { "boplabilities.", "gameimprovements.", "abilityworkshop." }.Any(ours => plugin.StartsWith(ours, StringComparison.OrdinalIgnoreCase));

        internal static void Install()
        {
            Stage.Every("friends", Tick);
            Application.quitting += () => { try { Mine?.Bye(); } catch (Exception) { } };
        }

        internal static Crew Connect(Crew crew)
        {
            crew.Version = Plugin.Version;
            crew.Added = b => { Note.Show((b.Name == "" ? "a friend" : b.Name) + " is on your list now!", 3f); if (Invites.InMenus) AudioManager.Get()?.Play("accept"); };
            crew.Waved = b => { Note.Show(b.Name + " waves at you!", 3f); if (Invites.InMenus) AudioManager.Get()?.Play("navigateMenu2"); };
            crew.Invited = (b, room) => Invites.Came(b.Id, b.Name, room);
            crew.LetIn = (b, room) => Invites.LetIn(room, b.Id);
            crew.Welcome = id => Invites.Open(id);
            return Mine = crew;
        }

        private static void Tick()
        {
            if (Mine == null)
            {
                if (Quiet || !SteamClient.IsValid || !SteamClient.IsLoggedOn || SteamManager.instance == null) return;
                Connect(new Crew(SteamClient.SteamId.Value, SteamClient.Name, file, (id, letter) => SteamNetworking.SendP2PPacket(id, letter, letter.Length, Channel, P2PSend.Reliable)) { Known = Knows });
                SteamNetworking.OnP2PSessionRequest += who => { if (Mine != null && Mine.Opens(who.Value)) SteamNetworking.AcceptP2PSessionWithUser(who); };
                listens = true;
            }
            Crew mine = Mine!;
            double now = Time.realtimeSinceStartupAsDouble;
            if (listens)
                for (int i = 0; i < 20 && SteamNetworking.IsP2PPacketAvailable(Channel); i++)
                    if (SteamNetworking.ReadP2PPacket(Channel) is { } got)
                    {
                        mine.Hear(got.SteamId.Value, got.Data, now);
                        if (!mine.Opens(got.SteamId.Value)) SteamNetworking.CloseP2PSessionWithUser(got.SteamId);
                    }
            if (Time.unscaledTime - looked < 0.5f) return;
            looked = Time.unscaledTime;
            Doing doing = !GameSession.inMenus ? Doing.Playing : Invites.InMenus && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu" ? Doing.Menu : Doing.Picking;
            ulong room = Invites.Joinable();
            bool news = doing != mine.Doing || room != mine.Room;
            mine.Doing = doing;
            mine.Room = room;
            Player? me = PlayerHandler.Get()?.PlayerList().FirstOrDefault(p => p.IsLocalPlayer);
            if (me?.Color != null && me.Color.HasProperty("_ShadowColor")) mine.Paint(ToNumber(me.Color.GetColor("_ShadowColor")));
            if (news) mine.Tell();
            mine.Tick(now);
            Count(mine);
            if (!listens) return;
            foreach (SteamConnection c in SteamManager.instance.connectedPlayers) if (!BoplShared.BotId.Is(c.id.Value)) mine.Meet(c.id.Value, new Friend(c.id).Name);
            // Whoever is already a friend elsewhere and in Bopl right now gets a hello. With the same mod they answer.
            if (doing == Doing.Playing || Time.unscaledTime - lookedAround < 20f) return;
            lookedAround = Time.unscaledTime;
            foreach (Friend f in SteamFriends.GetFriends()) if (f.IsPlayingThisGame) mine.Greet(f.Id.Value);
        }

        private static bool Knows(ulong id) => SteamManager.instance.connectedPlayers.Any(c => c.id.Value == id) || new Friend(id).IsFriend;

        /// <summary>Who won how often against whom, only for rounds between real people online.</summary>
        private static void Count(Crew mine)
        {
            if (GameSession.inMenus || !GameLobby.isOnlineGame || GameLobby.isPlayingAReplay) { won.Clear(); return; }
            List<Player> all = PlayerHandler.Get().PlayerList();
            Player? me = all.FirstOrDefault(p => p.IsLocalPlayer);
            foreach (Player p in all)
            {
                bool more = won.TryGetValue(p.Id, out int before) && p.GamesWon > before;
                won[p.Id] = p.GamesWon;
                if (!more || me == null) continue;
                if (p == me) { foreach (Player other in all) if (other.Team != me.Team) mine.Score(other.steamId.Value, true); }
                else if (p.Team != me.Team) mine.Score(p.steamId.Value, false);
            }
        }

        internal static int ToNumber(Color c) { Color32 b = c; return b.r << 16 | b.g << 8 | b.b; }
        internal static Color ToColor(int n) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255);

        /// <summary>What a friend is up to, in a few words.</summary>
        internal static string About(Crew crew, Buddy b)
        {
            if (Invites.IsHere(b.Id)) return "with you";
            string score = b.Won + b.Lost > 0 ? $"   you {b.Won} : {b.Lost} {Short(b.Name)}" : "";
            if (crew.Here(b))
            {
                if (b.Version != "" && b.Version != crew.Version) return "has another version, update both";
                return (b.Doing == Doing.Playing ? "in a match" : b.Doing == Doing.Picking ? "getting ready" : "in the menu") + score;
            }
            if (b.Asking) return "waiting until they're in bopl";
            return Ago(b.Seen) + score;
        }

        private static string Short(string name) => name.Length > 10 ? "them" : name;

        internal static string Ago(long seen)
        {
            if (seen <= 0) return "not here";
            double minutes = (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - seen) / 60.0;
            if (minutes < 2) return "just left";
            if (minutes < 60) return $"here {(int)minutes} minutes ago";
            if (minutes < 60 * 24) return (int)(minutes / 60) is var h && h == 1 ? "here an hour ago" : $"here {h} hours ago";
            return (int)(minutes / 60 / 24) is var d && d == 1 ? "here yesterday" : d < 60 ? $"here {d} days ago" : "not here for long";
        }
    }
}
