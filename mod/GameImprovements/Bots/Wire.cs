using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace GameImprovements.Bots
{
    /// <summary>
    /// How online bots press buttons. Only the owner's game thinks for them. Each of its input messages carries the
    /// buttons of the last 32 ticks, so a lost one doesn't matter, and the bots' buttons for the same ticks ride along
    /// at the end. A tick can only run once the owner's buttons for it are there, and then the bots' are there too.
    /// </summary>
    internal static class Wire
    {
        private const int Span = 32, PerBot = 1 + Span * 2 + 4, Remember = 1024;

        private static readonly InputPacket[,] pressed = new InputPacket[5, Remember]; // by player and tick
        private static byte[] number = new byte[4];
        private static readonly List<byte> seats = new List<byte>();
        private static int missing;
        private static readonly TimedInputPacket[] second = new TimedInputPacket[Span]; // what the second person here pressed, the newest first

        /// <summary>How many ticks pass between a bot's decision and the moment it counts.</summary>
        internal static int Late { get; private set; }

        internal static void Install(Harmony harmony)
        {
            foreach (Type part in new[] { typeof(Fresh), typeof(Think), typeof(Send), typeof(Receive), typeof(Fill) }) harmony.PatchAll(part);
        }

        /// <summary>Every round counts its ticks from the start.</summary>
        [HarmonyPatch(typeof(Host), nameof(Host.Init))]
        private static class Fresh
        {
            private static void Prefix() { Array.Clear(pressed, 0, pressed.Length); Array.Clear(second, 0, Span); seats.Clear(); Late = missing = 0; }
        }

        /// <summary>The owner's own buttons are read once for every tick. That's when the bots decide as well.</summary>
        [HarmonyPatch(typeof(Host), "UpdateLocalInputHistory")]
        private static class Think
        {
            private static void Postfix(Host __instance, int ___localPlayerId, InputPacketQuad ___previousInputQuad)
            {
                if (___localPlayerId != 1 || !GameLobby.isOnlineGame || GameLobby.isPlayingAReplay) return;
                if (Couch.Player is { } person) Second(person, __instance.inputPacketsSent);
                if (!BotMatch.Any) return;
                uint tick = __instance.inputPacketsSent;
                Late = (int)Math.Max(0L, Math.Min(24L, (long)tick - ___previousInputQuad.p1.seqNumber - 1));
                BotMatch.Think(Late);
                foreach (Brain brain in BotMatch.Brains)
                {
                    InputPacket now = brain.Hands.Pressed;
                    now.seqNumber = tick;
                    pressed[brain.Player.Id, tick % Remember] = now;
                    if (!seats.Contains((byte)brain.Player.Id)) seats.Add((byte)brain.Player.Id);
                }
            }
        }

        /// <summary>The second person's buttons are read exactly like the owner's, in the same moment.</summary>
        private static void Second(Player person, uint tick)
        {
            InputPacket now = Host.CurrentInputAsPacket(person.Id, tick, second);
            now.start = false; // only for menus, and it isn't sent
            now.targetDelayBufferSize = 0;
            Array.Copy(second, 0, second, 1, Span - 1);
            second[0] = new TimedInputPacket { input = now };
            pressed[person.Id, tick % Remember] = now;
            if (!seats.Contains((byte)person.Id)) seats.Add((byte)person.Id);
        }

        [HarmonyPatch(typeof(Client), nameof(Client.SendPacket))]
        private static class Send
        {
            private static void Prefix(ref byte[] data)
            {
                if (seats.Count == 0 || data == null || data.Length != 67 && data.Length != 83 || data[0] != 1) return;
                uint last = NetworkTools.ReadInputPacketUpdateSeqNum(data, ref number);
                if (last == 0) return;
                var more = new byte[data.Length + 1 + seats.Count * PerBot];
                Buffer.BlockCopy(data, 0, more, 0, data.Length);
                int at = data.Length;
                more[at++] = (byte)seats.Count;
                foreach (byte seat in seats)
                {
                    more[at++] = seat;
                    uint snaps = 0;
                    for (uint back = 0; back < Span; back++)
                    {
                        InputPacket one = back < last ? pressed[seat, (last - back) % Remember] : default;
                        if (one.seqNumber != last - back) one = default;
                        more[at++] = one.joystickAngle;
                        more[at++] = (byte)((one.jump ? 1 : 0) | (one.ab1 ? 2 : 0) | (one.ab2 ? 4 : 0) | (one.ab3 ? 8 : 0) | (one.w ? 16 : 0) | (one.a ? 32 : 0) | (one.s ? 64 : 0) | (one.d ? 128 : 0));
                        if (one.select) snaps |= 1u << (int)back;
                    }
                    for (int i = 0; i < 4; i++) more[at++] = (byte)(snaps >> i * 8);
                }
                data = more;
            }
        }

        [HarmonyPatch(typeof(Host), nameof(Host.ReadPacket))]
        private static class Receive
        {
            private static void Prefix(byte[] bytes, ref int size)
            {
                if (bytes == null || size <= 83 || size > bytes.Length || bytes[0] != 1) return;
                int own = (size - 68) % PerBot == 0 ? 67 : (size - 84) % PerBot == 0 ? 83 : 0;
                if (own == 0 || bytes[own] == 0 || bytes[own] > 3 || size != own + 1 + bytes[own] * PerBot) return;
                int at = own + 1, count = bytes[own];
                size = own; // for the game it's one of its own messages
                if (NetworkTools.ReadInputPacketUpdateLevel(bytes) != Host.level) return;
                uint last = NetworkTools.ReadInputPacketUpdateSeqNum(bytes, ref number);
                for (int bot = 0; bot < count; bot++, at += PerBot)
                {
                    byte seat = bytes[at];
                    if (seat < 2 || seat > 4) continue;
                    if (!seats.Contains(seat)) seats.Add(seat);
                    int from = at + 1;
                    uint snaps = BitConverter.ToUInt32(bytes, from + Span * 2);
                    for (uint back = 0; back < Span && back < last; back++)
                    {
                        int here = from + (int)back * 2, keys = bytes[here + 1];
                        pressed[seat, (last - back) % Remember] = new InputPacket
                        {
                            seqNumber = last - back, joystickAngle = bytes[here], select = (snaps >> (int)back & 1) != 0,
                            jump = (keys & 1) != 0, ab1 = (keys & 2) != 0, ab2 = (keys & 4) != 0, ab3 = (keys & 8) != 0,
                            w = (keys & 16) != 0, a = (keys & 32) != 0, s = (keys & 64) != 0, d = (keys & 128) != 0,
                        };
                    }
                }
            }
        }

        /// <summary>The game puts the buttons of all people for one tick together. Here the bots' join them.</summary>
        [HarmonyPatch(typeof(Host), "ProcessNetworkPackets")]
        private static class Fill
        {
            private static void Prefix(int ___UpdatesPlacedInDelayBuffer, out int __state) => __state = ___UpdatesPlacedInDelayBuffer;

            private static void Postfix(Queue<InputPacketQuad> ___InputBuffer, int ___UpdatesPlacedInDelayBuffer, int __state)
            {
                int fresh = ___UpdatesPlacedInDelayBuffer - __state;
                if (fresh <= 0 || !GameLobby.isOnlineGame || !PlayerHandler.Get().PlayerList().Any(Guests.Is)) return;
                InputPacketQuad[] waiting = ___InputBuffer.ToArray();
                ___InputBuffer.Clear();
                for (int i = 0; i < waiting.Length; i++)
                {
                    InputPacketQuad quad = waiting[i];
                    if (i >= waiting.Length - fresh)
                    {
                        uint tick = (uint)(___UpdatesPlacedInDelayBuffer - (waiting.Length - 1 - i));
                        foreach (Player bot in PlayerHandler.Get().PlayerList())
                        {
                            if (!Guests.Is(bot)) continue;
                            InputPacket one = pressed[bot.Id, tick % Remember];
                            if (one.seqNumber != tick)
                            {
                                if (missing++ == 0) Plugin.Log.LogWarning($"No buttons for bot {bot.Id} in tick {tick}.");
                                one = default;
                            }
                            if (bot.Id == 2) quad.p2 = one;
                            if (bot.Id == 3) quad.p3 = one;
                            if (bot.Id == 4) quad.p4 = one;
                        }
                    }
                    ___InputBuffer.Enqueue(quad);
                }
            }
        }
    }
}
