using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace GameImprovements.Core
{
    /// <summary>
    /// What the launcher hears from the controllers. It's a real Mac app, so the wrapper around the game can't lose
    /// anything on that way. Only listens to this computer.
    /// </summary>
    internal static class MacPads
    {
        internal const int Port = 47810;
        private const float Silence = 0.6f;

        private static readonly Pads.Hands?[] now = new Pads.Hands?[4];
        private static readonly float[] heard = { -10f, -10f, -10f, -10f };
        private static readonly byte[] letter = new byte[64];
        private static Socket? ear;
        private static bool deaf;
        private static float spoke = -10f;
        private static int count = -1;
        private static EndPoint from = new IPEndPoint(IPAddress.Any, 0);
        private static readonly System.Collections.Generic.HashSet<int> voices = new System.Collections.Generic.HashSet<int>();
        private static int voice;

        /// <summary>How many controllers the launcher has right now.</summary>
        internal static int Count { get { int n = 0; for (int i = 0; i < 4; i++) if (now[i] != null && Time.realtimeSinceStartup - heard[i] < Silence) n++; return n; } }

        internal static Pads.Hands? Read(int slot)
        {
            if (slot == 0) Listen();
            return Time.realtimeSinceStartup - heard[slot] < Silence ? now[slot] : null;
        }

        /// <summary>
        /// The way back, for vibration: "BFEL", which controller, the two motors, how both triggers resist, and the color of
        /// its light. The launcher stops everything by itself when it hears nothing for a moment.
        /// </summary>
        internal static void Touch(int slot, Feel.Touch touch)
        {
            if (deaf || ear == null || voice == 0 || Time.realtimeSinceStartup - heard[slot] > Silence) return;
            byte Part(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 255f);
            answer[4] = (byte)slot;
            answer[5] = Part(touch.Low); answer[6] = Part(touch.High);
            answer[7] = (byte)touch.Left; answer[8] = Part(touch.LeftForce); answer[9] = (byte)touch.Right; answer[10] = Part(touch.RightForce);
            answer[11] = Part(touch.Light.r); answer[12] = Part(touch.Light.g); answer[13] = Part(touch.Light.b);
            try { ear.SendTo(answer, new IPEndPoint(IPAddress.Loopback, voice)); }
            catch (SocketException) { } // it just left
        }

        private static readonly byte[] answer = { (byte)'B', (byte)'F', (byte)'E', (byte)'L', 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        private static void Listen()
        {
            if (deaf) return;
            try
            {
                if (ear == null)
                {
                    ear = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
                    ear.Bind(new IPEndPoint(IPAddress.Loopback, Port));
                }
                for (int i = 0; i < 200 && ear.Available > 0; i++)
                {
                    int size = ear.ReceiveFrom(letter, ref from);
                    // An older helper may still be there and count the controllers in another order. Only the newest one is right.
                    int port = ((IPEndPoint)from).Port;
                    if (voices.Add(port)) voice = port;
                    if (port != voice && Time.realtimeSinceStartup - spoke < Silence) continue;
                    voice = port;
                    spoke = Time.realtimeSinceStartup;
                    if (size < 18 || letter[0] != 'B' || letter[1] != 'P' || letter[2] != 'A' || letter[3] != 'D' || letter[4] > 3) continue;
                    float Side(int at) => Mathf.Max((short)(letter[at] | letter[at + 1] << 8) / 32767f, -1f);
                    heard[letter[4]] = Time.realtimeSinceStartup;
                    now[letter[4]] = letter[5] == 0 ? (Pads.Hands?)null : new Pads.Hands
                    {
                        Sony = letter[5] == 2,
                        Buttons = (ushort)(letter[6] | letter[7] << 8), LeftTrigger = letter[8] / 255f, RightTrigger = letter[9] / 255f,
                        Left = new Vector2(Side(10), Side(12)), Right = new Vector2(Side(14), Side(16)),
                    };
                }
                if (Count is var n && n != count) { count = n; if (n > 0) Plugin.Log.LogInfo($"The launcher hears {n} controller{(n == 1 ? "" : "s")}, the game itself {UnityEngine.InputSystem.Gamepad.all.Count}."); }
            }
            catch (Exception e)
            {
                // Another copy of the game already listens, or there is no launcher. The game's own way still works.
                deaf = true;
                Plugin.Log.LogInfo("Not listening for the launcher's controllers: " + e.Message);
            }
        }
    }
}
