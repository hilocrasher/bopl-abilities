using BepInEx;
using HarmonyLib;
using UnityEngine;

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
        public const string Version = "0.1.1";

        private void Awake()
        {
            new Harmony(Id).PatchAll(typeof(MatchmakingBlock));
            Logger.LogInfo($"{Name} {Version} loaded (Unity {Application.unityVersion})");
        }
    }
}
