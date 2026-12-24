using System;
using System.Runtime.InteropServices;

namespace GameImprovements.Core
{
    /// <summary>Is this a Windows game on a Mac?</summary>
    internal static class Wine
    {
        internal static readonly bool Here = Look();

        [DllImport("kernel32", CharSet = CharSet.Ansi)] private static extern IntPtr GetModuleHandleA(string name);
        [DllImport("kernel32", CharSet = CharSet.Ansi)] private static extern IntPtr GetProcAddress(IntPtr module, string name);

        private static bool Look()
        {
            try { return GetProcAddress(GetModuleHandleA("ntdll.dll"), "wine_get_version") != IntPtr.Zero; }
            catch (Exception) { return false; }
        }
    }
}
