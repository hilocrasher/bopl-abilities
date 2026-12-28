using System;
using System.Collections;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using GameImprovements.Online;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameImprovements.FriendCheck
{
    /// <summary>
    /// Test-only, never part of a release. Starts the game just as players do, with the real Steam, and opens the friends
    /// page on every screen. Its name doesn't look like a test on purpose, so the friends list connects as it does for
    /// players. Nothing it wants to say leaves this computer.
    /// </summary>
    [BepInPlugin("zz.friendcheck", "Friend check", "0.0.1")]
    [BepInDependency(Plugin.Id)]
    public sealed class FriendCheck : BaseUnityPlugin
    {
        private static StreamWriter log = null!;
        private static string folder = "";
        private static int held, bad;

        private void Awake()
        {
            AudioListener.volume = 0f; // silent, and not saved anywhere
            Application.runInBackground = true;
            folder = Path.Combine(Paths.BepInExRootPath, "friendcheck");
            Directory.CreateDirectory(folder);
            log = new StreamWriter(Path.Combine(folder, "results.txt")) { AutoFlush = true };
            Application.logMessageReceived += (text, stack, type) => { if (type is LogType.Exception or LogType.Error) log.WriteLine($"GAME {type}: {text} {stack.Split('\n')[0]}"); };
            new Harmony("zz.friendcheck").Patch(AccessTools.Method(typeof(Crew), "Say"), prefix: new HarmonyMethod(typeof(FriendCheck), nameof(Hold)));
            SceneManager.sceneLoaded += Begin;
        }

        private static bool Hold() { held++; return false; }

        private static void Begin(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu") return;
            SceneManager.sceneLoaded -= Begin;
            var runner = new GameObject("friend check").AddComponent<Runner>();
            DontDestroyOnLoad(runner.gameObject);
        }

        private static void Check(bool ok, string what) { if (!ok) bad++; log.WriteLine((ok ? "ok    " : "WRONG ") + what); }

        private sealed class Runner : MonoBehaviour
        {
            private static string Shown()
            {
                GameObject page = GameObject.Find("friends in bopl");
                return page == null ? "no page" : string.Join(" | ", page.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text.Replace('\n', ' ')).Where(t => t != ""));
            }

            private void Update() => AudioListener.volume = 0f;

            private IEnumerator Start()
            {
                log.WriteLine("mods: " + string.Join(", ", Chainloader.PluginInfos.Select(p => p.Key + " " + p.Value.Metadata.Version)));
                float since = Time.realtimeSinceStartup;
                while (Buddies.Mine == null && Time.realtimeSinceStartup - since < 15f) yield return null;
                Check(Buddies.Mine != null, $"the friends list is connected ({Time.realtimeSinceStartup - since:0.0} s after the menu came up)");
                yield return new WaitForSecondsRealtime(2f);
                foreach (string scene in new[] { "MainMenu", "CharacterSelect", "ChSelect_online" })
                {
                    if (scene != "MainMenu") { SceneManager.LoadScene(scene); yield return new WaitForSecondsRealtime(3f); }
                    if (scene == "MainMenu")
                    {
                        InviteFriendsButton? button = FindObjectOfType<InviteFriendsButton>();
                        if (button == null) FriendList.Open(); else { button.InputActive = true; button.Click(); } // as if the pointer were on it
                        log.WriteLine("opened with " + (button == null ? "no button" : "the menu's own button"));
                    }
                    else FriendList.Open();
                    yield return new WaitForSecondsRealtime(1.2f);
                    string shown = Shown();
                    Check(FriendList.IsOpen && shown.Contains("sam") && !shown.Contains("connecting"), $"{scene}: {shown}");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, scene + ".png"));
                    yield return new WaitForSecondsRealtime(0.6f);
                    AccessTools.Method(typeof(FriendList), "Turn").Invoke(null, new object[] { true });
                    yield return new WaitForSecondsRealtime(0.6f);
                    shown = Shown();
                    Check(shown.Contains("copy") && !shown.Contains("connecting"), $"{scene}, add a friend: {(shown.Contains("connecting") ? shown : "has a code")}");
                    FriendList.Close();
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(!FriendList.IsOpen, $"{scene}: closes again");
                }
                foreach (string mod in new[] { "boplabilities", "gameimprovements", "abilityworkshop", "com.somebody.slab" }) Check(!Buddies.IsTest(mod), mod + " is not a test");
                foreach (string lab in new[] { "boplabilities.selftest", "gameimprovements.botlab", "abilityworkshop.partlab" }) Check(Buddies.IsTest(lab), lab + " is a test");
                log.WriteLine($"DONE, {bad} wrong, {held} letters held back");
                Application.Quit();
            }
        }
    }
}
