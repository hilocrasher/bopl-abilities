using System;
using System.Collections.Generic;
using AbilityWorkshop.Core;
using AbilityWorkshop.Online;
using AbilityWorkshop.Play;
using AbilityWorkshop.Screens;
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
        public const string Version = "0.5.2";

        internal static ManualLogSource Log = null!;
        private static readonly HashSet<string> said = new HashSet<string>();

        private void Awake()
        {
            Log = Logger;
            Options.Load(Config);
            BoplShared.MacFocus.Install(Id, Logger);
            var harmony = new Harmony(Id);
            harmony.PatchAll(typeof(FriendsOnly));
            if (!Options.Enabled) { Logger.LogInfo($"{Name} {Version} is switched off"); return; }
            Round.Choices = player => GameLobby.isOnlineGame ? Match.Choices(player) : Seats.IsBot(player) ? BotParts.Spend(player) : Seats.Wallet(player).Active;
            Round.Install(harmony);
            Match.Install(harmony);
            Pages.Install(harmony);
            Screens.PickerFilm.Offer();
            Logger.LogInfo($"{Name} {Version} loaded");
        }

        /// <summary>Logs a problem the first time only, for code that runs every tick.</summary>
        internal static void Once(string where, Exception problem)
        {
            if (said.Add(where + problem.GetType().Name)) Log.LogError($"{where}: {problem}");
        }
    }
}
