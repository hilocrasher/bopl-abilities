using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using GameImprovements.Bots;
using GameImprovements.Core;
using GameImprovements.Extras;
using GameImprovements.Looks;
using GameImprovements.Mouse;
using GameImprovements.Online;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements
{
    /// <summary>
    /// Entry point. The game destroys this object before the main menu, so nothing here may count on Update or OnDestroy.
    /// </summary>
    [BepInPlugin(Id, Name, Version)]
    [BepInProcess("BoplBattle.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "gameimprovements";
        public const string Name = "GameImprovements";
        public const string Version = "0.1.12";

        internal static ManualLogSource Log = null!;
        private static readonly HashSet<string> said = new HashSet<string>();

        private void Awake()
        {
            Log = Logger;
            Options.Load(Config);
            var harmony = new Harmony(Id);
            harmony.PatchAll(typeof(FriendsOnly));
            BoplShared.OneStart.Install(harmony);
            if (Options.Bots) { BotMatch.Install(harmony); Seats.Install(harmony); Guests.Install(harmony); }
            ScreenFit.Install(harmony);
            Pads.Install();
            Note.Install();
            if (Options.Invites) Invites.Install(harmony);
            if (Options.Remember) Memory.Install(harmony);
            if (Options.Feed || Options.Again) Feed.Install(harmony);
            if (Options.Again) FinalKill.Install(harmony);
            if (Options.Hurry && Options.Bots) Hurry.Install();
            if (Options.Graphics || Options.Again) Picture.Install(harmony);
            if (Options.Mouse)
            {
                Pointer.Install(harmony);
                if (Options.Guide) Guide.Install();
                if (Options.Crosshair) Crosshair.Install(harmony);
            }
            Logger.LogInfo($"{Name} {Version} loaded");
        }

        /// <summary>Logs a problem the first time only, for code that runs every tick.</summary>
        internal static void Once(string where, Exception problem)
        {
            if (said.Add(where + problem.GetType().Name)) Log.LogError($"{where}: {problem}");
        }
    }
}
