using BepInEx;
using BepInEx.Logging;
using BoplAbilities.Abilities;
using BoplAbilities.Abilities.More;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplAbilities.Online;
using BoplAbilities.Stones;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoplAbilities
{
    /// <summary>
    /// Entry point. This object is destroyed before the main menu, so never rely on its
    /// Update, coroutines or OnDestroy. Harmony patches and static event handlers survive.
    /// </summary>
    [BepInPlugin(Id, Name, Version)]
    [BepInProcess("BoplBattle.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "boplabilities";
        public const string Name = "BoplAbilities";
        public const string Version = "0.7.0";

        internal static ManualLogSource Log = null!;

        private void Awake()
        {
            Log = Logger;
            Tuning.Load(Config);
            Fingerprint.ReadSettings(Config);

            var harmony = new Harmony(Id);
            harmony.PatchAll(typeof(MatchmakingBlock));
            harmony.PatchAll(typeof(AbilityRegistry));
            harmony.PatchAll(typeof(AbilityNames));
            harmony.PatchAll(typeof(Picker.Instead));
            harmony.PatchAll(typeof(Picker.Arrows));
            harmony.PatchAll(typeof(Blinks));
            harmony.PatchAll(typeof(NextIcon.KeepShowing));
            harmony.PatchAll(typeof(HawkeyeBow.Shots));
            harmony.PatchAll(typeof(Hulk.Touch));
            harmony.PatchAll(typeof(Hulk.NotFood));
            harmony.PatchAll(typeof(Hulk.TooHeavy));
            harmony.PatchAll(typeof(Legs));
            harmony.PatchAll(typeof(Untouched));
            if (Tuning.IsOn(Rewind.Name)) harmony.PatchAll(typeof(Memory.RoundStart));
            if (Tuning.IsOn(StoneRound.Name))
            {
                harmony.PatchAll(typeof(StoneRound.RoundStart));
                harmony.PatchAll(typeof(StoneRound.FasterCooldowns));
                harmony.PatchAll(typeof(SnapKey));
                StoneBar.Install();
            }
            harmony.PatchAll(typeof(SameKits));
            harmony.PatchAll(typeof(SyncCheck.Begin));
            harmony.PatchAll(typeof(SyncCheck.Send));
            harmony.PatchAll(typeof(SyncCheck.Check));
            ModMatch.Install();
            if (Tuning.ArenaEnabled) TestArena.Install(harmony);
            if (Tuning.MacFocusEnabled) SceneManager.sceneLoaded += WindowIsUp;

            Logger.LogInfo($"{Name} {Version} loaded (Unity {Application.unityVersion}, test arena {(Tuning.ArenaEnabled ? "on" : "off")})");
        }

        private static void WindowIsUp(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= WindowIsUp;
            MacFocus.Install();
        }
    }
}
