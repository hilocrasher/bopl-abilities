using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>Part "focus": writes down whether the game has the keyboard, and how many key events really arrive.</summary>
    internal sealed class FocusWatch : MonoBehaviour
    {
        [DllImport("user32")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] private static extern IntPtr GetActiveWindow();
        [DllImport("user32")] private static extern IntPtr GetFocus();
        [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetWindowTextW(IntPtr window, System.Text.StringBuilder text, int most);

        private const float Lasts = 28f;
        private float next, began;
        private int events, presses, frames;
        private readonly System.Collections.Generic.SortedDictionary<string, int> seen = new();

        private void Awake()
        {
            began = Time.realtimeSinceStartup;
            InputSystem.onEvent += Count;
        }

        private void OnDestroy() => InputSystem.onEvent -= Count;

        private void Count(InputEventPtr what, InputDevice device) { if (device is Keyboard) events++; }

        private void Update()
        {
            AudioListener.volume = 0f;
            frames++;
            Keyboard? keys = Keyboard.current;
            if (keys != null && keys.anyKey.wasPressedThisFrame)
            {
                presses++;
                foreach (var key in keys.allKeys)
                    if (key.wasPressedThisFrame) seen[key.keyCode.ToString()] = (seen.TryGetValue(key.keyCode.ToString(), out int n) ? n : 0) + 1;
            }
            float now = Time.realtimeSinceStartup;
            if (now < next) return;
            next = now + 1f;
            IntPtr front = GetForegroundWindow();
            var name = new System.Text.StringBuilder(80);
            GetWindowTextW(front, name, 80);
            string state = $"unity focus {Application.isFocused}, windows front '{name}', active {GetActiveWindow() != IntPtr.Zero}, focus {GetFocus() != IntPtr.Zero}, keyboard {(keys == null ? "none" : keys.enabled ? "on" : "off")}, down {(keys != null && keys.wKey.isPressed ? "W" : "-")}, events {events}, presses {presses}, frames {frames}";
            Say($"{DateTime.Now:HH:mm:ss.f} {state}");
            if (now - began > Lasts) { enabled = false; Say("keys seen: " + string.Join(", ", System.Linq.Enumerable.Select(seen, k => $"{k.Key} {k.Value}x"))); Finish(); }
        }
    }
}
