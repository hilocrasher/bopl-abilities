using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

namespace GameImprovements.BotLab
{
    /// <summary>Notices when the game stands still and writes down which methods it's stuck in. Only for the lab.</summary>
    internal sealed class Watchdog : MonoBehaviour
    {
        private const int Patience = 8000, Words = 6000;
        internal static volatile string Doing = "";
        internal static volatile int Tick;
        private static long beat;
        private static uint main;
        private static string file = "";

        [DllImport("kernel32")] private static extern uint GetCurrentThreadId();
        [DllImport("kernel32")] private static extern IntPtr OpenThread(uint access, bool inherit, uint id);
        [DllImport("kernel32")] private static extern uint SuspendThread(IntPtr thread);
        [DllImport("kernel32")] private static extern uint ResumeThread(IntPtr thread);
        [DllImport("kernel32")] private static extern bool GetThreadContext(IntPtr thread, IntPtr context);
        [DllImport("kernel32")] private static extern bool ReadProcessMemory(IntPtr process, IntPtr from, long[] to, IntPtr bytes, out IntPtr got);
        [DllImport("kernel32")] private static extern IntPtr GetCurrentProcess();
        [DllImport("mono-2.0-bdwgc")] private static extern IntPtr mono_pmip(IntPtr address);

        internal static void Install(string folder)
        {
            file = Path.Combine(folder, "frozen.txt");
            main = GetCurrentThreadId();
            Interlocked.Exchange(ref beat, Stopwatch.GetTimestamp());
            new Thread(Watch) { IsBackground = true, Name = "watchdog" }.Start();
        }

        private void Update() => Interlocked.Exchange(ref beat, Stopwatch.GetTimestamp());

        private static void Watch()
        {
            long told = 0;
            while (true)
            {
                Thread.Sleep(1000);
                long last = Interlocked.Read(ref beat);
                if (last == told || (Stopwatch.GetTimestamp() - last) * 1000 / Stopwatch.Frequency < Patience) continue;
                told = last;
                try { File.AppendAllText(file, Look()); } catch (Exception e) { File.AppendAllText(file, e + "\n"); }
            }
        }

        private static string Look()
        {
            var text = new StringBuilder($"FROZEN at {DateTime.Now:HH:mm:ss}, tick {Tick}, {Doing}\n");
            IntPtr thread = OpenThread(0x5A, false, main), raw = Marshal.AllocHGlobal(1300), context = (IntPtr)((raw.ToInt64() + 15) & ~15L);
            for (int look = 0; look < 6; look++)
            {
                var words = new long[Words];
                long ip = 0;
                SuspendThread(thread);
                try
                {
                    for (int i = 0; i < 1232; i += 8) Marshal.WriteInt64(context, i, 0);
                    Marshal.WriteInt32(context, 0x30, 0x10000B); // everything about this thread
                    if (GetThreadContext(thread, context))
                    {
                        ip = Marshal.ReadInt64(context, 0xF8);
                        ReadProcessMemory(GetCurrentProcess(), (IntPtr)Marshal.ReadInt64(context, 0x98), words, (IntPtr)(Words * 8), out _);
                    }
                }
                finally { ResumeThread(thread); }
                text.Append($"look {look}, at {ip:x}: {Name(ip)}\n");
                string before = "";
                foreach (string name in words.Where(w => w > 0x10000 && w < 0x7fffffffffff).Select(Name).Where(n => n != "").Take(70)) if (name != before) text.Append("    ").Append(before = name).Append('\n');
                Thread.Sleep(300);
            }
            return text.ToString();
        }

        private static readonly Dictionary<long, string> names = new Dictionary<long, string>();

        private static string Name(long at)
        {
            if (names.TryGetValue(at, out string known)) return known;
            IntPtr found = mono_pmip((IntPtr)at);
            return names[at] = found == IntPtr.Zero ? "" : (Marshal.PtrToStringAnsi(found) ?? "").Trim();
        }
    }
}
