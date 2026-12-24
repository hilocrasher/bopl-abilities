using System;
using System.Collections.Generic;
using AbilityWorkshop.Core;
using AbilityWorkshop.Play;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace AbilityWorkshop
{
    /// <summary>
    /// Entry point. The game destroys this object before the main menu, so nothing here may count on Update or OnDestroy.
    /// </summary>
    [BepInPlugin(Id, Name, Version)]
    [BepInProcess("BoplBattle.exe")]
    [BepInDependency("boplabilities", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("gameimprovements", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "abilityworkshop";
        public const string Name = "AbilityWorkshop";
        public const string Version = "0.1.0";

        internal static ManualLogSource Log = null!;
        private static readonly HashSet<string> said = new HashSet<string>();

        private void Awake()
        {
            Log = Logger;
            Options.Load(Config);
            var harmony = new Harmony(Id);
            harmony.PatchAll(typeof(FriendsOnly));
            Round.Install(harmony);
            Logger.LogInfo($"{Name} {Version} loaded");
        }

        /// <summary>Logs a problem the first time only, for code that runs every tick.</summary>
        internal static void Once(string where, Exception problem)
        {
            if (said.Add(where + problem.GetType().Name)) Log.LogError($"{where}: {problem}");
        }
    }
}
