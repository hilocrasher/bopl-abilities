using BepInEx;
using UnityEngine;

namespace BoplAbilities
{
    /// <summary>Entry point. Phase 2 only proves the loader works: it logs and changes nothing.</summary>
    [BepInPlugin(Id, Name, Version)]
    [BepInProcess("BoplBattle.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "boplabilities";
        public const string Name = "BoplAbilities";
        public const string Version = "0.1.0";

        private void Awake()
        {
            Logger.LogInfo($"{Name} {Version} loaded (Unity {Application.unityVersion})");
        }
    }
}
