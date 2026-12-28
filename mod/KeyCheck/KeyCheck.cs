using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using BepInEx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BoplKeyCheck
{
    /// <summary>
    /// Test-only, never part of a release. Needs none of the mods, so it can tell which of them leave the keyboard dead on a Mac.
    /// Its name marks it as a test, so the friends list stays quiet. Writes down every key the game really hears, and who has the front.
    /// </summary>
    [BepInPlugin("gameimprovements.keycheck", "Key check", "0.0.1")]
    public sealed class KeyCheck : BaseUnityPlugin
    {
        private void Awake()
        {
            AudioListener.volume = 0f; // silent, and not saved anywhere
            SceneManager.sceneLoaded += Begin;
        }

        private static void Begin(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu") return;
            SceneManager.sceneLoaded -= Begin;
            DontDestroyOnLoad(new GameObject("key check", typeof(Runner)));
        }

        private sealed class Runner : MonoBehaviour
        {
            [DllImport("user32")] private static extern IntPtr GetForegroundWindow();
            [DllImport("user32")] private static extern IntPtr GetActiveWindow();
            private string file = "";
            private string last = "";

            private void Awake()
            {
                string folder = Path.Combine(Paths.BepInExRootPath, "keycheck");
                Directory.CreateDirectory(folder);
                file = Path.Combine(folder, "results.txt");
                Say("READY");
            }

            /// <summary>Opened anew for every line, because the script that presses the keys writes into the same file.</summary>
            private void Say(string line) => File.AppendAllText(file, line + "\n");

            private void Update()
            {
                AudioListener.volume = 0f;
                IntPtr active = GetActiveWindow(), front = GetForegroundWindow();
                string now = $"unity focus {Application.isFocused}, own window active {active != IntPtr.Zero}, front in wine {(front == IntPtr.Zero ? "nothing" : front == active ? "the game" : "something else")}";
                if (now != last) Say($"{DateTime.Now:HH:mm:ss.f} {last = now}");
                if (Keyboard.current is { } keys)
                    foreach (var key in keys.allKeys.Where(k => k.wasPressedThisFrame)) Say($"{DateTime.Now:HH:mm:ss.f} KEY {key.keyCode}");
            }
        }
    }
}
