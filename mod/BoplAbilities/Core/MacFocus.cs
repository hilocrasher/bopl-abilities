using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace BoplAbilities.Core
{
    /// <summary>
    /// On a Mac, a game that Steam opens inside Wine shows its window but macOS keeps sending the keyboard to Steam.
    /// Wine asks to come to the front with a call macOS now ignores. An older one still works, so this makes it once, at start-up.
    /// Does nothing on Windows and Linux.
    /// </summary>
    internal static class MacFocus
    {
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

        internal static void TakeKeyboard()
        {
            const string Osascript = @"Z:\usr\bin\osascript";
            try
            {
                if (!OnMac() || !File.Exists(Osascript)) return;
                string oneLine = string.Join(" ", Script.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
                Process.Start(new ProcessStartInfo(Osascript, $"-l JavaScript -e \"{oneLine}\"") { UseShellExecute = false, CreateNoWindow = true });
                Plugin.Log.LogInfo("Mac: asked for the keyboard");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Mac: couldn't bring the game to the front, use Cmd+Tab if the keyboard doesn't respond. " + e.Message); }
        }
    }
}
