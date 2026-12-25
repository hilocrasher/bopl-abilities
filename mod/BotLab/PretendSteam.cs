using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;

namespace GameImprovements.BotLab
{
    /// <summary>
    /// A lobby for two copies of the game on this computer. Nothing reaches Steam: what the game sends goes to the
    /// other copy, late, out of order or not at all, the way the internet does it.
    /// </summary>
    internal static class PretendSteam
    {
        private const ulong Room = 109775240000000001UL, First = 76561190000000001UL;
        private enum Mail : byte { Loose, Sure, Text, State }

        internal static int Lag = 40, Jitter = 15, LossPercent = 3;
        internal static bool Host { get; private set; }
        internal static ulong Me { get; private set; }
        internal static ulong Other { get; private set; }
        internal static bool Together; // both in the same lobby
        internal static int Sent, Lost, Got;
        internal static readonly Queue<string> Heard = new Queue<string>(); // what the other lab says
        internal static readonly Queue<byte[]> States = new Queue<byte[]>();

        private static readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        private static readonly object gate = new object();
        private static readonly System.Random random = new System.Random();
        private static readonly Stopwatch clock = Stopwatch.StartNew();
        private static readonly List<(double due, int order, byte[] mail)> waiting = new List<(double, int, byte[])>();
        private static UdpClient wire = null!;
        private static IPEndPoint friend = null!;
        private static double sureDue;
        private static int order;
        private static Connection line;
        private static readonly AccessTools.FieldRef<SteamManager, SteamSocket> Socket = AccessTools.FieldRefAccess<SteamManager, SteamSocket>("socket");
        private static readonly IntPtr memory = Marshal.AllocHGlobal(4096);

        internal static void Install(Harmony harmony, int run)
        {
            Host = run % 2 == 1;
            int pair = (run - 1) / 2;
            Me = First + (ulong)run; Other = First + (ulong)(Host ? run + 1 : run - 1);
            wire = new UdpClient(new IPEndPoint(IPAddress.Loopback, 47310 + run));
            wire.Client.ReceiveBufferSize = wire.Client.SendBufferSize = 1 << 20;
            friend = new IPEndPoint(IPAddress.Loopback, 47310 + (Host ? run + 1 : run - 1));
            line = new Connection { Id = 7 };

            void Put(Type type, string name, string with, Type[]? args = null) =>
                harmony.Patch(args == null ? AccessTools.Method(type, name) : AccessTools.Method(type, name, args), new HarmonyMethod(typeof(PretendSteam), with));
            void Read(Type type, string name, string with) => harmony.Patch(AccessTools.PropertyGetter(type, name), new HarmonyMethod(typeof(PretendSteam), with));

            Put(typeof(Connection), nameof(Connection.SendMessage), nameof(SendBytes), new[] { typeof(byte[]), typeof(SendType) });
            Read(typeof(Connection), nameof(Connection.ConnectionName), nameof(AName));
            Put(typeof(Connection), nameof(Connection.Close), nameof(Yes));
            Read(typeof(SteamClient), nameof(SteamClient.SteamId), nameof(MyId));
            Put(typeof(Friend), nameof(Friend.IsIn), nameof(IsHere));
            Read(typeof(Friend), nameof(Friend.IsMe), nameof(IsMe));
            Read(typeof(Friend), nameof(Friend.Name), nameof(NameOf));
            Read(typeof(Lobby), nameof(Lobby.Owner), nameof(OwnerOf));
            Read(typeof(Lobby), nameof(Lobby.Members), nameof(MembersOf));
            Read(typeof(Lobby), nameof(Lobby.MemberCount), nameof(CountOf));
            Put(typeof(Lobby), nameof(Lobby.IsOwnedBy), nameof(Owns));
            Put(typeof(Lobby), nameof(Lobby.GetData), nameof(ReadShared));
            Put(typeof(Lobby), nameof(Lobby.SetData), nameof(WriteShared));
            Put(typeof(Lobby), nameof(Lobby.GetMemberData), nameof(ReadTheirs));
            Put(typeof(Lobby), nameof(Lobby.SetMemberData), nameof(WriteMine));
            Put(typeof(Lobby), nameof(Lobby.Leave), nameof(Nothing));
            foreach (string name in new[] { "SetPublic", "SetPrivate", "SetInvisible", "SetFriendsOnly", "SetJoinable", "SendChatString" }) Put(typeof(Lobby), name, nameof(Yes));
            Put(typeof(SteamManager), "createLobby", nameof(Nothing));
            Put(typeof(SteamManager), nameof(SteamManager.CreateFriendLobby), nameof(NoLobby));
            Put(typeof(SteamManager), "Update", nameof(Deliver));
            harmony.Patch(AccessTools.Method(typeof(AchievementHandler), nameof(AchievementHandler.TryAwardAchievement)), new HarmonyMethod(typeof(PretendSteam), nameof(Nothing)));
        }

        /// <summary>Both players sit in the same lobby, as after an accepted invitation.</summary>
        internal static void Join()
        {
            Together = true;
            SteamManager steam = SteamManager.instance;
            steam.currentLobby = new Lobby(Room);
            steam.connectedPlayers.Clear();
            steam.connectedPlayers.Add(new SteamConnection { id = Other, steamName = "Friend", Connection = line, Connected = true, Connecting = false });
        }

        internal static void Say(string text) => Post(Mail.Text, Encoding.UTF8.GetBytes("say\n" + text));
        internal static void SendState(byte[] state) => Post(Mail.State, state);

        private static void Post(Mail kind, byte[] body)
        {
            var mail = new byte[body.Length + 1];
            mail[0] = (byte)kind;
            Buffer.BlockCopy(body, 0, mail, 1, body.Length);
            lock (gate) { try { wire.Send(mail, mail.Length, friend); } catch (SocketException) { } } // the other copy may not be there yet
        }

        /// <summary>Called by the game every frame, right where it would ask Steam for messages.</summary>
        private static void Deliver()
        {
            double now = clock.Elapsed.TotalMilliseconds;
            lock (gate)
            {
                try
                {
                    while (wire.Available > 0)
                    {
                        var from = new IPEndPoint(IPAddress.Any, 0);
                        byte[] mail = wire.Receive(ref from);
                        var kind = (Mail)mail[0];
                        double due = now + Lag * 0.5 + random.NextDouble() * Jitter;
                        bool lost = random.Next(100) < LossPercent;
                        if (kind == Mail.State) due = now;
                        else if (kind == Mail.Loose) { Sent++; if (lost) { Lost++; continue; } }
                        else
                        {
                            // Never lost and never out of order, but a lost one has to be sent again.
                            if (lost) due += Lag * 1.5 + 20;
                            sureDue = due = Math.Max(due, sureDue + 0.001);
                        }
                        waiting.Add((due, order++, mail));
                    }
                }
                catch (SocketException) { }
            }
            foreach (var one in waiting.Where(w => w.due <= now).OrderBy(w => w.due).ThenBy(w => w.order).ToList())
            {
                waiting.Remove(one);
                byte[] mail = one.mail;
                switch ((Mail)mail[0])
                {
                    case Mail.State: States.Enqueue(mail); break;
                    case Mail.Text:
                        string[] said = Encoding.UTF8.GetString(mail, 1, mail.Length - 1).Split(new[] { '\n' }, 2);
                        if (said[0] == "say") Heard.Enqueue(said[1]); else texts[said[0]] = said[1];
                        break;
                    default:
                        if (!Together || SteamManager.instance == null || SteamManager.instance.connectedPlayers.Count == 0) break;
                        Got++;
                        Marshal.Copy(mail, 1, memory, mail.Length - 1);
                        Socket(SteamManager.instance).OnMessage(line, (SteamId)Other, memory, mail.Length - 1, 0, 0, 0);
                        break;
                }
            }
        }

        private static bool SendBytes(byte[] data, SendType sendType, ref Result __result)
        {
            __result = Result.OK;
            if (Together) Post((sendType & SendType.Reliable) != 0 ? Mail.Sure : Mail.Loose, data);
            return false;
        }

        private static ulong Owner => Math.Min(Me, Other);
        private static ulong Boss => Together ? Owner : Me;
        private static bool AName(ref string __result) { __result = "friend"; return false; }
        private static bool Yes(ref bool __result) { __result = true; return false; }
        private static bool Nothing() => false;
        private static bool NoLobby(ref Task<bool> __result) { __result = Task.FromResult(true); return false; }
        private static bool MyId(ref SteamId __result) { __result = Me; return false; }
        private static bool IsHere(ref Friend __instance, ref bool __result) { __result = __instance.Id.Value == Me || Together && __instance.Id.Value == Other; return false; }
        private static bool IsMe(ref Friend __instance, ref bool __result) { __result = __instance.Id.Value == Me; return false; }
        private static bool NameOf(ref Friend __instance, ref string __result) { __result = __instance.Id.Value == Me ? "Me" : "Friend"; return false; }
        private static bool OwnerOf(ref Friend __result) { __result = new Friend(Boss); return false; }
        private static bool MembersOf(ref IEnumerable<Friend> __result) { __result = Together ? new[] { new Friend(Me), new Friend(Other) } : new[] { new Friend(Me) }; return false; }
        private static bool CountOf(ref int __result) { __result = Together ? 2 : 1; return false; }
        private static bool Owns(SteamId k, ref bool __result) { __result = k.Value == Boss; return false; }
        private static bool ReadShared(string key, ref string __result) { __result = key == "version" ? Constants.version : texts.TryGetValue("lobby" + key, out string value) ? value : ""; return false; }
        private static bool WriteShared(string key, string value, ref bool __result) { __result = Boss == Me; if (__result) Tell("lobby" + key, value); return false; }
        private static bool ReadTheirs(Friend member, string key, ref string __result) { __result = texts.TryGetValue(member.Id.Value + key, out string value) ? value : ""; return false; }
        private static bool WriteMine(string key, string value) { Tell(Me + key, value); return false; }
        private static void Tell(string key, string value) { texts[key] = value; if (Together) Post(Mail.Text, Encoding.UTF8.GetBytes(key + "\n" + value)); }

        /// <summary>Whoever comes back into a lobby hears everything again.</summary>
        internal static void TellAgain() { foreach (var one in texts.Where(t => t.Key.StartsWith(Me.ToString()) || Boss == Me && t.Key.StartsWith("lobby")).ToList()) Tell(one.Key, one.Value); }
        internal static void Leave() { Together = false; foreach (string key in texts.Keys.Where(k => !k.StartsWith(Me.ToString())).ToList()) texts.Remove(key); }
    }
}
