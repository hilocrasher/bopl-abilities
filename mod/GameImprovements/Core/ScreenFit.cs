using System;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Core
{
    /// <summary>
    /// The game keeps the size of the screen it was first started on forever. On another screen it then fills only a
    /// corner. So whenever the screen isn't the one from last time, the game takes the new one's size. A size somebody
    /// picked in the settings stays for as long as the screen is the same.
    /// </summary>
    internal static class ScreenFit
    {
        private const string Key = "GameImprovements screen";
        private const int Borderless = 1;
        private static float lookAt;
        internal static string Told = ""; // for tests

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Started));
            Stage.Every("screen", Tick);
        }

        [HarmonyPatch(typeof(Settings), nameof(Settings.Init))]
        private static class Started
        {
            private static void Postfix()
            {
                try { Fit(); }
                catch (Exception e) { Plugin.Once("screen", e); }
            }
        }

        private static void Tick()
        {
            // A new size takes a moment, so never in the middle of a round.
            if (Time.unscaledTime < lookAt || !GameSession.inMenus) return;
            lookAt = Time.unscaledTime + 1.5f;
            Fit();
        }

        private static void Fit()
        {
            Settings settings = Settings.Get();
            // A window can have any size, and the third kind of full screen changes the screen itself.
            if (settings == null || settings.FullScreen != Borderless) return;
            DisplayInfo screen = Screen.mainWindowDisplayInfo;
            int wide = screen.width, high = screen.height;
            if (wide < 640 || high < 480) return;
            string now = wide + "x" + high, before = PlayerPrefs.GetString(Key, "");
            if (now == before) return;
            bool same = settings.ResolutionWidth == wide && settings.ResolutionHeight == high;
            // The first time nobody knows which screen the size was for. The same shape may well be picked on purpose.
            bool keep = before == "" && settings.ResolutionWidth <= wide && Mathf.Abs((float)settings.ResolutionWidth / settings.ResolutionHeight - (float)wide / high) < 0.02f;
            Told = $"screen {now}, before {(before == "" ? "unknown" : before)}, size {settings.ResolutionWidth}x{settings.ResolutionHeight}: {(same ? "fits" : keep ? "kept" : "changed")}";
            Plugin.Log.LogInfo(Told);
            PlayerPrefs.SetString(Key, now);
            if (same || keep) return;
            settings.ResolutionWidth = wide;
            settings.ResolutionHeight = high;
            settings.Save();
            // The game's own check compares with the desktop and may think there is nothing to do.
            Screen.SetResolution(wide, high, FullScreenMode.FullScreenWindow);
            SettingsInitializer.UpdateQualityLevelBasedOnResolution(high);
        }
    }
}
