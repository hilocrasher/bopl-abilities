using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BoplShared
{
    /// <summary>
    /// On a Mac, a game that Steam opens inside Wine shows its window but macOS keeps sending the keyboard to Steam.
    /// Wine asks to come to the front with a call macOS now ignores. An older one still works, so this makes it once, at start-up.
    /// Two more ways the keys got lost, both repaired by <see cref="Watch"/>:
    /// macOS has the game in front from the very start but inside Wine no window counts as the front one, so Wine drops every key;
    /// and after coming back from another app Unity ignores that its window is active again, so Unity drops every key.
    /// Does nothing on Windows and Linux.
    /// Every mod brings it along, because any of them can be the only one switched on. Only one of them does the work.
    /// </summary>
    internal static class MacFocus
    {
        [DllImport("user32")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] private static extern IntPtr GetActiveWindow();
        [DllImport("user32")] private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string kind, string? title);
        [DllImport("user32")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("kernel32")] private static extern uint GetCurrentProcessId();
        [DllImport("user32")] private static extern IntPtr SetWindowLongPtrW(IntPtr window, int what, IntPtr value);
        [DllImport("user32")] private static extern IntPtr CallWindowProcW(IntPtr handler, IntPtr window, uint message, IntPtr a, IntPtr b);
        private delegate IntPtr Handler(IntPtr window, uint message, IntPtr a, IntPtr b);

        [DllImport("kernel32", CharSet = CharSet.Ansi)] private static extern IntPtr GetModuleHandleA(string name);
        [DllImport("kernel32", CharSet = CharSet.Ansi)] private static extern IntPtr GetProcAddress(IntPtr module, string name);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void HostVersion(out IntPtr system, out IntPtr release);

        // No double quotes or // comments in here: it travels through a Windows command line, as one line.
        // For a few seconds it also takes the front back from Steam, but never from an app you switched to yourself.
        private const string Script = @"
            ObjC.import('ApplicationServices');
            ObjC.bindFunction('GetProcessForPID', ['int', ['int', 'void *']]);
            ObjC.bindFunction('GetProcessPID', ['int', ['void *', 'int *']]);
            ObjC.bindFunction('GetFrontProcess', ['int', ['void *']]);
            ObjC.bindFunction('SetFrontProcess', ['int', ['void *']]);
            const me = Application.currentApplication(); me.includeStandardAdditions = true;
            const shell = command => { try { return me.doShellScript(command); } catch (e) { return ''; } };
            const game = $.NSMutableData.dataWithLength(8), front = $.NSMutableData.dataWithLength(8), id = Ref();
            const found = () => shell('/usr/bin/pgrep -f Bopl[B]attle.exe').split(/\s+/).some(p => p && $.GetProcessForPID(parseInt(p), game.mutableBytes) === 0);
            for (let i = 0; i < 12; i++) {
                if (found()) {
                    $.GetFrontProcess(front.mutableBytes);
                    $.GetProcessPID(front.mutableBytes, id);
                    if (!front.isEqualToData(game) && (i === 0 || shell('/bin/ps -o command= -p ' + id[0]).includes('.exe'))) $.SetFrontProcess(game.mutableBytes);
                }
                delay(0.5);
            }";

        internal static bool OnMac()
        {
            try
            {
                IntPtr ask = GetProcAddress(GetModuleHandleA("ntdll.dll"), "wine_get_host_version");
                if (ask == IntPtr.Zero) return false; // real Windows
                Marshal.GetDelegateForFunctionPointer<HostVersion>(ask)(out IntPtr system, out _);
                return Marshal.PtrToStringAnsi(system) == "Darwin";
            }
            catch (Exception) { return false; }
        }

        /// <summary>
        /// Lives as long as the game. Goes by what Wine says about the game's own window, so it never takes the keys from another app.
        /// Reads real time, which is fine: nothing here touches the match.
        /// </summary>
        private sealed class Watch : MonoBehaviour
        {
            private const uint Activate = 6;
            private const int HandlerSlot = -4;
            private const float Every = 0.25f;

            private readonly Action<bool>? tellInput = FindTellInput();
            private readonly IntPtr own = OwnWindow();
            private static Handler? handler; // kept here so it is never cleaned up while the window still uses it
            private static IntPtr unitys;
            private static bool away;
            private bool toldAway, lost;
            private float next;

            private void Awake()
            {
                if (own == IntPtr.Zero || tellInput == null) return;
                handler = Handle;
                unitys = SetWindowLongPtrW(own, HandlerSlot, Marshal.GetFunctionPointerForDelegate(handler));
                Application.quitting += () => SetWindowLongPtrW(own, HandlerSlot, unitys);
            }

            /// <summary>Everything goes on to Unity, except "you are no longer active", because it never recovers from that one.</summary>
            private static IntPtr Handle(IntPtr window, uint message, IntPtr a, IntPtr b)
            {
                if (message == Activate)
                {
                    away = (a.ToInt64() & 0xFFFF) == 0;
                    if (away) return IntPtr.Zero;
                }
                return CallWindowProcW(unitys, window, message, a, b);
            }

            private void Update()
            {
                // The input system does need to know, or a key you hold while leaving stays down.
                if (away != toldAway) tellInput!(!(toldAway = away));

                float now = Time.realtimeSinceStartup;
                if (now < next) return;
                next = now + Every;
                bool nowLost = own != IntPtr.Zero && GetActiveWindow() == own && GetForegroundWindow() != own;
                // Twice in a row, because switching between apps passes through this for a moment.
                if (nowLost && lost) log.LogInfo($"Mac: the keys were getting lost, gave them to the game ({SetForegroundWindow(own)})");
                lost = nowLost;
            }

            private static IntPtr OwnWindow()
            {
                IntPtr window = IntPtr.Zero;
                while ((window = FindWindowExW(IntPtr.Zero, window, "UnityWndClass", null)) != IntPtr.Zero)
                {
                    GetWindowThreadProcessId(window, out uint process);
                    if (process == GetCurrentProcessId()) break;
                }
                return window;
            }

            /// <summary>What Unity itself calls when the game goes in and out of use. If a game update changes it, only this repair goes missing.</summary>
            private static Action<bool>? FindTellInput()
            {
                try
                {
                    object? manager = AccessTools.Field(typeof(InputSystem), "s_Manager")?.GetValue(null);
                    var method = manager == null ? null : AccessTools.Method(manager.GetType(), "OnFocusChanged", new[] { typeof(bool) });
                    return method == null ? null : (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), manager, method);
                }
                catch (Exception) { return null; }
            }
        }

        private static ManualLogSource log = null!;
        private static string mine = "";

        /// <summary>Call this while the mod loads. It waits for the first screen, because by then the window is up and every mod is known.</summary>
        internal static void Install(string mod, ManualLogSource says)
        {
            mine = mod;
            log = says;
            SceneManager.sceneLoaded += WindowIsUp;
        }

        private static void WindowIsUp(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= WindowIsUp;
            if (!MyJob() || !Wanted() || !OnMac()) return;
            var watch = new GameObject("Bopl Mac keyboard") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(watch);
            watch.AddComponent<Watch>();
            TakeKeyboard();
        }

        /// <summary>The first of these that is on and can do it. Two at once would both take over the window.</summary>
        private static bool MyJob()
        {
            foreach (var (mod, since) in new[] { ("boplabilities", "0.5.1"), ("gameimprovements", "0.3.2"), ("abilityworkshop", "0.5.2") })
                if (Chainloader.PluginInfos.TryGetValue(mod, out PluginInfo there) && there.Metadata.Version >= new Version(since)) return mod == mine;
            return false;
        }

        /// <summary>One switch for all of them. It stays where it always was, in the settings of BoplAbilities, also while that mod is off.</summary>
        private static bool Wanted()
        {
            try
            {
                string file = Path.Combine(Paths.ConfigPath, "boplabilities.cfg");
                return !File.Exists(file) || !Array.Exists(File.ReadAllLines(file), line => line.Replace(" ", "").Equals("Takethekeyboardatstart-up=false", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { return true; }
        }

        private static void TakeKeyboard()
        {
            const string Osascript = @"Z:\usr\bin\osascript";
            try
            {
                if (!File.Exists(Osascript)) return;
                string oneLine = string.Join(" ", Script.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
                Process.Start(new ProcessStartInfo(Osascript, $"-l JavaScript -e \"{oneLine}\"") { UseShellExecute = false, CreateNoWindow = true });
                log.LogInfo("Mac: asked for the keyboard");
            }
            catch (Exception e) { log.LogWarning("Mac: couldn't bring the game to the front, use Cmd+Tab if the keyboard doesn't respond. " + e.Message); }
        }
    }
}
