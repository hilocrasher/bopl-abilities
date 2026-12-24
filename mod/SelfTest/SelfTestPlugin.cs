using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BoplAbilities.Abilities;
using BoplAbilities.Arena;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoplAbilities.SelfTest
{
    /// <summary>
    /// Plays scripted local matches in the real game, checks what happens, saves screenshots and quits.
    /// Needs the test arena turned on. Results go to BepInEx/selftest/.
    /// </summary>
    [BepInPlugin("boplabilities.selftest", "BoplAbilities self-test", "0.0.1")]
    [BepInDependency(Plugin.Id)]
    public sealed class SelfTestPlugin : BaseUnityPlugin
    {
        internal static string Folder = "";
        private static StreamWriter log = null!;
        private static int passed, failed, errors;
        private static readonly HashSet<string> seen = new HashSet<string>();

        /// <summary>Extra game ticks per drawn frame, to get through the tests faster.</summary>
        internal static int Speed = 1;
        internal static bool ScriptRunning => script != null;
        private static IEnumerator? script;
        private static readonly Stack<IEnumerator> outer = new Stack<IEnumerator>();
        private static int wait;

        private void Awake()
        {
            AudioListener.volume = 0f; // silent, and not saved anywhere
            Folder = Path.Combine(Paths.BepInExRootPath, "selftest");
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
            Directory.CreateDirectory(Folder);
            log = new StreamWriter(Path.Combine(Folder, "results.txt")) { AutoFlush = true };
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type != LogType.Exception && type != LogType.Error) return;
                errors++;
                if (!seen.Add(text + stack)) return;
                Say($"  GAME {type}: {text}\n{string.Join("\n", stack.Split('\n').Take(6))}");
            };
            new Harmony("boplabilities.selftest").PatchAll(typeof(EveryTick));
            new Harmony("boplabilities.selftest").PatchAll(typeof(Script.NoteBlast));
            new Harmony("boplabilities.selftest").PatchAll(typeof(Script.NoteBeam));
            new Harmony("boplabilities.selftest").PatchAll(typeof(MjolnirScenarios.NoteBolt));
            new Harmony("boplabilities.selftest").PatchAll(typeof(HulkScenarios.NoteSquash));
            SceneManager.sceneLoaded += Begin;
            Say("self-test loaded");
        }

        internal static void Say(string text) => log.WriteLine(text);

        internal static void Check(bool ok, string what)
        {
            if (ok) passed++; else failed++;
            Say($"{(ok ? "PASS" : "FAIL")}  {what}");
            if (!ok) foreach (string line in Script.Diary) Say("      " + line);
        }

        internal static void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(Folder, name + ".png"));

        private static void Begin(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu") return;
            SceneManager.sceneLoaded -= Begin;
            var runner = new GameObject("self-test").AddComponent<Runner>();
            DontDestroyOnLoad(runner.gameObject);
            if (Scenarios.Wanted == "focus") { runner.gameObject.AddComponent<FocusWatch>(); return; }
            runner.StartCoroutine(Scenes.Menus(() => script = Scenarios.All()));
        }

        internal static void Finish()
        {
            Say($"DONE  passed {passed}, failed {failed}, game errors {errors}");
            Application.Quit();
        }

        private sealed class Runner : MonoBehaviour
        {
            private float started;

            private void Update()
            {
                AudioListener.volume = 0f;
                if (script == null) return;
                if (started == 0f) started = Time.realtimeSinceStartup;
                if (Time.realtimeSinceStartup - started > 170f) { Check(false, "ran out of time"); script = null; Finish(); return; }
                for (int i = 1; i < Speed && script != null; i++) Updater.TickSimulation(GameTime.FixedTimeStep);
            }
        }

        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
        private static class EveryTick
        {
            private static void Prefix() => Script.ApplyInputs();

            private static void Postfix()
            {
                if (script == null) return;
                if (wait > 0) { wait--; return; }
                try
                {
                    while (true)
                    {
                        if (!script.MoveNext())
                        {
                            if (outer.Count == 0) { script = null; Finish(); return; }
                            script = outer.Pop();
                        }
                        else if (script.Current is IEnumerator inner) { outer.Push(script); script = inner; }
                        else { wait = (script.Current is int ticks ? ticks : 1) - 1; return; }
                    }
                }
                catch (Exception e)
                {
                    Check(false, "test script crashed: " + e);
                    if (outer.Count == 0) { script = null; Finish(); return; }
                    while (outer.Count > 0) script = outer.Pop(); // carry on with the next part
                }
            }
        }
    }
}
