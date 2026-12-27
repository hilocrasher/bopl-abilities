using System;
using System.Collections.Generic;
using System.Linq;
using BoplShared;
using GameImprovements.Core;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>A bot that waits in an online lobby, or a second person on the owner's computer.</summary>
    internal sealed class Guest
    {
        internal int Level, Persona, Color, Team;
        internal int[] Kit = { 1, 2, 3 };
        internal bool Person, Ready = true, Mouse = true;

        internal string Name => Person ? "guest" : Bots.Persona.All[Persona].Name.ToLower();
        /// <summary>There is only one of each in a lobby.</summary>
        internal int Who => Person ? 1000 : Persona;
        internal ulong Id(int seat) => Person ? BotId.MakePerson(seat, Mouse) : BotId.Make(seat, Level, Persona);
        private string Write() => string.Join(",", new[] { Level, Persona, Color, Team }.Concat(Kit).Append((Person ? 1 : 0) | (Ready ? 2 : 0) | (Mouse ? 4 : 0)));
        internal static string Write(IEnumerable<Guest> all) => string.Join(";", all.Select(g => g.Write()));

        internal static List<Guest> Read(string text)
        {
            var all = new List<Guest>();
            foreach (string one in text.Split(';'))
            {
                int[] n = one.Split(',').Select(s => int.TryParse(s, out int number) ? number : -1).ToArray();
                if (n.Length != 8 || n.Any(i => i < 0) || n[0] >= Bots.Level.All.Length || n[1] >= Bots.Persona.All.Length) continue;
                all.Add(new Guest { Level = n[0], Persona = n[1], Color = n[2], Team = n[3], Kit = new[] { n[4], n[5], n[6] }, Person = (n[7] & 1) != 0, Ready = (n[7] & 2) != 0, Mouse = (n[7] & 4) != 0 });
            }
            return all;
        }
    }

    /// <summary>
    /// Bots in a match with friends. The owner of the lobby seats them, everyone sees them, and the start message makes
    /// them ordinary players of the match. What they press comes from the owner's game, see <see cref="Wire"/>.
    /// </summary>
    internal static class Guests
    {
        private const string BotsKey = "gameimprovements_bots", HaveKey = "gameimprovements";
        private const int Most = 3; // besides the owner
        private const float Patience = 8f;

        private static List<Guest> all = new List<Guest>();
        private static string heard = "";
        private static ulong room;
        private static float next, lackingSince = -1f;

        internal static IReadOnlyList<Guest> All => all;
        internal static List<Guest> Bots => all.Where(g => !g.Person).ToList();
        internal static bool InLobby => SteamManager.instance != null && SteamClient.IsValid && SteamManager.instance.currentLobby.Id.Value != 0;
        internal static bool Mine => InLobby && SteamManager.LocalPlayerIsLobbyOwner;
        internal static bool Room => Mine && all.Count + SteamManager.instance.connectedPlayers.Count < Most;
        private static Lobby Lobby => SteamManager.instance.currentLobby;

        /// <summary>For the match itself, on every computer: is this player a bot, no matter whose?</summary>
        internal static bool Is(Player player) => GameLobby.isOnlineGame && player != null && BotId.Is(player.steamId);

        internal static void Install(Harmony harmony)
        {
            Stage.Every("lobby bots", Tick);
            foreach (Type part in new[] { typeof(NewMatch), typeof(NextRound), typeof(Written), typeof(ForReplay), typeof(Started), typeof(Stay), typeof(Running), typeof(OneTeam) }) harmony.PatchAll(part);
            Wire.Install(harmony);
            GuestSeats.Install(harmony);
            Couch.Install(harmony);
        }

        // ---- the lobby

        /// <summary>Somebody here can't play with bots, because their mod is missing or another version.</summary>
        internal static SteamConnection? Lacking() => SteamManager.instance.connectedPlayers.FirstOrDefault(c => Lobby.GetMemberData(new Friend(c.id), HaveKey) != Plugin.Version);

        private static void Tick()
        {
            if (!InLobby) { all.Clear(); heard = ""; room = 0; return; }
            if (room != Lobby.Id.Value) { room = Lobby.Id.Value; all.Clear(); heard = ""; next = 0f; }
            if (Mine && GameSession.inMenus) Fit();
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.2f;
            if (Lobby.GetMemberData(new Friend(SteamClient.SteamId), HaveKey) != Plugin.Version) Lobby.SetMemberData(HaveKey, Plugin.Version);
            string told = Lobby.GetData(BotsKey) ?? "";
            if (Mine)
            {
                string now = Guest.Write(all);
                if (now != told) Lobby.SetData(BotsKey, now);
                heard = now;
            }
            else if (told != heard) { heard = told; all = Guest.Read(told); }
        }

        /// <summary>People come first: bots make room for them and give up their color.</summary>
        private static void Fit()
        {
            List<SteamConnection> people = SteamManager.instance.connectedPlayers;
            while (all.Count > 0 && all.Count + people.Count > Most) all.RemoveAt(all.Count - 1);
            if (all.Count == 0) { lackingSince = -1f; return; }
            SteamConnection? lacking = Lacking();
            if (lacking == null) lackingSince = -1f;
            else if (lackingSince < 0f) lackingSince = Time.unscaledTime;
            else if (Time.unscaledTime - lackingSince > Patience) { all.Clear(); Excuse(lacking); return; }
            for (int i = 0; i < all.Count; i++)
                if (!all[i].Person && Taken(all[i], i).Contains(all[i].Color) && FreeColor(all[i]) is var free && free >= 0) all[i].Color = free;
        }

        internal static void Excuse(SteamConnection who) => Note.Show(who.steamName + " needs the same mods for that", 4f);

        /// <summary>Colors of the people, and of the bots that came before this one.</summary>
        private static HashSet<int> Taken(Guest guest, int before)
        {
            var taken = new HashSet<int>(SteamManager.instance.connectedPlayers.Select(c => c.lobby_color).Concat(all.Take(before).Select(g => g.Color)));
            if (GuestSeats.Screen is { } screen) taken.Add(screen.characterSelectBox.playerInit.color);
            return taken;
        }

        private static int FreeColor(Guest guest)
        {
            if (!(GuestSeats.Screen is { } screen)) return -1;
            HashSet<int> taken = Taken(guest, all.Count);
            List<int> free = Enumerable.Range(0, screen.playerColors.Length).Where(c => !taken.Contains(c)).ToList();
            return free.Count == 0 ? -1 : free[UnityEngine.Random.Range(0, free.Count)];
        }

        internal static bool Add()
        {
            if (!Room || !(GuestSeats.Screen is { } screen)) return false;
            if (Lacking() is { } lacking) { Excuse(lacking); return false; }
            NamedSpriteList icons = SteamManager.instance.abilityIcons;
            int allowed = SteamManager.instance.dlc.HasDLC() ? icons.sprites.Count : screen.characterSelectBox.abilityGrid.abilityIcons_demo.sprites.Count;
            Kits.Know(icons, allowed);
            List<int> characters = Enumerable.Range(0, Persona.All.Length).Where(p => all.All(g => g.Person || g.Persona != p)).ToList();
            var guest = new Guest { Level = Array.IndexOf(Level.All, Seats.Favorite), Persona = characters[UnityEngine.Random.Range(0, characters.Count)], Team = FreeTeam(null) };
            guest.Kit = Kits.Pick(Persona.All[guest.Persona], icons, allowed, 3).ToArray();
            guest.Color = Mathf.Max(0, FreeColor(guest));
            all.Add(guest);
            next = 0f;
            return true;
        }

        /// <summary>The first team nobody is on.</summary>
        internal static int FreeTeam(Guest? but)
        {
            var teams = new HashSet<int>(SteamManager.instance.connectedPlayers.Select(c => (int)c.lobby_team).Concat(all.Where(g => g != but).Select(g => g.Team)));
            if (GuestSeats.Screen is { } screen) teams.Add(screen.characterSelectBox.playerInit.team);
            return Enumerable.Range(0, 4).FirstOrDefault(t => !teams.Contains(t));
        }

        /// <summary>A second person sits down. They come before the bots, so a bot leaves first when a friend needs the place.</summary>
        internal static Guest? Seat()
        {
            if (!Mine || all.Any(g => g.Person) || all.Count(g => !g.Person) == 0 && !Room) return null;
            var guest = new Guest { Person = true, Ready = false };
            all.Insert(0, guest);
            next = 0f;
            return guest;
        }

        /// <summary>Back from a match, the second seat is a new one. Whoever sat there sits down again by themselves.</summary>
        internal static void ClearSeat() { all.RemoveAll(g => g.Person); next = 0f; }

        internal static void Remove(Guest guest) { all.Remove(guest); next = 0f; }

        internal static void NextLevel(Guest guest)
        {
            guest.Level = (guest.Level + 1) % Level.All.Length;
            Seats.Favorite = Level.All[guest.Level];
            next = 0f;
        }

        internal static void NextTeam(Guest guest) { guest.Team = (guest.Team + 1) % 4; next = 0f; }

        // ---- the start of a match and of every round

        private static bool newMatch, nextRound;
        private static StartRequestPacket? replayOf;

        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.HostGame))]
        private static class NewMatch
        {
            private static void Prefix() { CouchSeat.Current?.Sync(); if (all.Count > 0 && Lacking() is { } lacking) { all.Clear(); Excuse(lacking); } newMatch = true; }
            private static void Finalizer() => newMatch = false;
        }

        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.HostNextLevel))]
        private static class NextRound
        {
            private static void Prefix() => nextRound = true;
            private static void Finalizer() => nextRound = false;
        }

        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.EncodeCurrentStartParameters_forReplay))]
        private static class ForReplay
        {
            private static void Prefix(StartRequestPacket p) => replayOf = p;
            private static void Finalizer() => replayOf = null;
        }

        /// <summary>The game counts only people. Right before the start message is written, the bots are added to it.</summary>
        [HarmonyPatch(typeof(NetworkTools), nameof(NetworkTools.EncodeStartRequest))]
        private static class Written
        {
            private static void Prefix(ref StartRequestPacket p)
            {
                if (replayOf is { } original)
                {
                    // In a recording these numbers only say who used a mouse, and a missing ability says who wasn't there.
                    if (BotId.Is(original.p2_id)) { p.p2_id = BotId.HasMouse(original.p2_id) ? 1ul : 0ul; p.p2_ability2 = original.p2_ability2; }
                    if (BotId.Is(original.p3_id)) { p.p3_id = BotId.HasMouse(original.p3_id) ? 1ul : 0ul; p.p3_ability2 = original.p3_ability2; }
                    if (BotId.Is(original.p4_id)) { p.p4_id = BotId.HasMouse(original.p4_id) ? 1ul : 0ul; p.p4_ability2 = original.p4_ability2; }
                    return;
                }
                if (newMatch)
                {
                    int seat = p.nrOfPlayers;
                    foreach (Guest guest in all)
                        if (++seat <= 4) Seat(ref p, seat, guest.Id(seat), guest.Color, guest.Team, guest.Kit);
                    p.nrOfPlayers = (byte)Mathf.Min(4, p.nrOfPlayers + all.Count);
                    SteamManager.startParameters = p;
                }
                else if (nextRound)
                {
                    foreach (Player bot in PlayerHandler.Get().PlayerList().Where(Is))
                    {
                        if (BotMatch.Of(bot) is { } brain && brain.Loses()) try { Kits.Swap(bot, brain.Persona); } catch (Exception e) { Plugin.Once("swap", e); }
                        int[] kit = bot.Abilities.Select(a => SteamManager.instance.abilityIcons.IndexOf(a.name)).ToArray();
                        if (kit.All(k => k > 0)) Kit(ref p, bot.Id, kit);
                        p.nrOfPlayers++;
                    }
                    SteamManager.startParameters = p;
                }
            }

            private static void Seat(ref StartRequestPacket p, int seat, ulong id, int color, int team, int[] kit)
            {
                if (seat == 2) { p.p2_id = id; p.p2_color = (byte)color; p.p2_team = (byte)team; }
                if (seat == 3) { p.p3_id = id; p.p3_color = (byte)color; p.p3_team = (byte)team; }
                if (seat == 4) { p.p4_id = id; p.p4_color = (byte)color; p.p4_team = (byte)team; }
                Kit(ref p, seat, kit);
            }

            private static void Kit(ref StartRequestPacket p, int seat, int[] kit)
            {
                byte At(int slot, byte before) => slot < kit.Length ? (byte)kit[slot] : before;
                if (seat == 2) { p.p2_ability1 = At(0, p.p2_ability1); p.p2_ability2 = At(1, p.p2_ability2); p.p2_ability3 = At(2, p.p2_ability3); }
                if (seat == 3) { p.p3_ability1 = At(0, p.p3_ability1); p.p3_ability2 = At(1, p.p3_ability2); p.p3_ability3 = At(2, p.p3_ability3); }
                if (seat == 4) { p.p4_ability1 = At(0, p.p4_ability1); p.p4_ability2 = At(1, p.p4_ability2); p.p4_ability3 = At(2, p.p4_ability3); }
            }
        }

        /// <summary>The match has to know on every computer who aims with a mouse. Bots do.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.ForceStartGame))]
        private static class Started
        {
            private static void Postfix()
            {
                List<Player> players = PlayerHandler.Get().PlayerList();
                foreach (Player guest in players.Where(Is)) guest.UsesKeyboardAndMouse = BotId.HasMouse(guest.steamId);
                Couch.Sit(players);
            }
        }

        /// <summary>Between two rounds the game drops everyone who has no connection. Bots never have one.</summary>
        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.ForceLoadNextLevel))]
        private static class Stay
        {
            private static bool Stays(Player player) => player.IsLocalPlayer || Is(player);

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
            {
                var asked = AccessTools.PropertyGetter(typeof(Player), nameof(Player.IsLocalPlayer));
                foreach (CodeInstruction one in code)
                    yield return one.Calls(asked) ? new CodeInstruction(System.Reflection.Emit.OpCodes.Call, AccessTools.Method(typeof(Stay), nameof(Stays))) { labels = one.labels, blocks = one.blocks } : one;
            }
        }

        private static bool running;

        [HarmonyPatch(typeof(Host), "Update")]
        private static class Running
        {
            private static void Prefix() => running = true;
            private static void Finalizer() => running = false;
        }

        /// <summary>When all people are on one team the game goes back to the menu. Together against bots is fine.</summary>
        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.ForceBacktoAbilitySelect))]
        private static class OneTeam
        {
            private static bool Prefix()
            {
                if (!running) return true;
                List<Player> players = PlayerHandler.Get().PlayerList();
                return !players.Any(Is) || players.All(p => p.Team == players[0].Team);
            }
        }
    }
}
