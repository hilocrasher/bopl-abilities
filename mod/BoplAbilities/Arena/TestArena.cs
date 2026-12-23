using System;
using System.Collections.Generic;
using System.Linq;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoplAbilities.Arena
{
    /// <summary>
    /// Testing tools for local matches: a dummy opponent, spawnable objects, no timer and no cooldowns.
    /// Off by default. Its patches aren't even installed unless it's turned on in the config, and it
    /// does nothing in online matches, replays or the tutorial.
    /// </summary>
    internal static class TestArena
    {
        /// <summary>Time to wait before a dead slime comes back.</summary>
        private static readonly Fix ComeBackAfter = (Fix)1.5;
        private static readonly Queue<Action> Waiting = new Queue<Action>();
        private static readonly Dictionary<int, Fix> DeadFor = new Dictionary<int, Fix>();
        private static Fix normalSuddenDeath = (Fix)120L;

        internal static bool FreezeTimer = true, NoCooldowns = true, ComeBack = true;

        internal static bool Active => !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay && !TutorialGameHandler.isInTutorial;

        internal static bool InMatch => Active && Session != null && !GameSessionHandler.HasGameEnded() && SceneManager.GetActiveScene().buildIndex >= Constants.FirstLevelSceneIndex;

        internal static GameSessionHandler? Session { get; private set; }

        /// <summary>The person testing: the first player who isn't the dummy.</summary>
        internal static Player? Me => PlayerHandler.Get().PlayerList().FirstOrDefault(p => !Dummy.Is(p));

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(MatchHooks));
            harmony.PatchAll(typeof(NoReplays));
            harmony.PatchAll(typeof(NoWinner));
            harmony.PatchAll(typeof(Cooldowns));
            harmony.PatchAll(typeof(PanelClicks));
            harmony.PatchAll(typeof(NoAchievements));
            harmony.PatchAll(typeof(LeaveDummyBehind));
            SceneManager.sceneLoaded += OpenPanelOnce;
        }

        /// <summary>Runs an action inside the next game tick, where changing the match is safe.</summary>
        internal static void Do(Action action) => Waiting.Enqueue(action);

        private static void OpenPanelOnce(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OpenPanelOnce;
            var panel = new GameObject("BoplAbilities test arena", typeof(ArenaPanel));
            UnityEngine.Object.DontDestroyOnLoad(panel);
        }

        private static void Tick(Fix dt)
        {
            while (Waiting.Count > 0)
            {
                try { Waiting.Dequeue()(); }
                catch (Exception e) { Plugin.Log.LogError($"Test arena action failed.\n{e}"); }
            }
            Dummy.Tick();
            if (!ComeBack) return;
            foreach (Player player in PlayerHandler.Get().PlayerList())
            {
                if (player.IsAlive) { DeadFor[player.Id] = Fix.Zero; continue; }
                DeadFor.TryGetValue(player.Id, out Fix time);
                DeadFor[player.Id] = time += dt;
                if (time >= ComeBackAfter) Slimes.Respawn(player, Slimes.StartingPlace(player));
            }
        }

        [HarmonyPatch(typeof(GameSessionHandler))]
        private static class MatchHooks
        {
            [HarmonyPatch(nameof(GameSessionHandler.Init)), HarmonyPrefix]
            private static void Starting(GameSessionHandler __instance)
            {
                if (!Active) return;
                Session = __instance;
                normalSuddenDeath = __instance.TimeBeforeSuddenDeath;
                Waiting.Clear();
                DeadFor.Clear();
                Dummy.JoinIfAlone();
            }

            [HarmonyPatch(nameof(GameSessionHandler.UpdateSim)), HarmonyPrefix]
            private static void Ticking(GameSessionHandler __instance, Fix SimDeltaTime, bool ___gameInProgress)
            {
                if (!Active) return;
                __instance.TimeBeforeSuddenDeath = FreezeTimer ? (Fix)1000000L : normalSuddenDeath;
                if (___gameInProgress) Tick(SimDeltaTime);
            }
        }

        /// <summary>Arena actions aren't inputs, so a replay of the match would play back wrong. Online matches still record.</summary>
        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
        private static class NoReplays
        {
            private static bool turnedOff;

            private static void Prefix()
            {
                if (Active == turnedOff) return;
                if (Active && !Host.recordReplay) return;
                Host.recordReplay = !Active;
                turnedOff = Active;
                // The game picks its random seed when it starts recording, so pick one here instead.
                if (Active) Updater.InitSeed((uint)Environment.TickCount);
            }
        }

        /// <summary>Keeps the round going when somebody dies, because they are about to come back.</summary>
        [HarmonyPatch(typeof(PlayerHandler), nameof(PlayerHandler.TeamsLeft))]
        private static class NoWinner
        {
            private static void Postfix(ref int __result)
            {
                if (Active && ComeBack) __result = Math.Max(2, __result);
            }
        }

        [HarmonyPatch(typeof(SlimeController), nameof(SlimeController.UpdateSim))]
        private static class Cooldowns
        {
            private static void Prefix(SlimeController __instance, Fix[] ___abilityCooldownTimers)
            {
                if (!Active || !NoCooldowns || ___abilityCooldownTimers == null) return;
                for (int i = 0; i < __instance.abilities.Count && i < ___abilityCooldownTimers.Length; i++)
                {
                    if (__instance.abilities[i] == null || __instance.abilities[i].IsDestroyed) continue;
                    Fix needed = __instance.abilities[i].GetCooldown();
                    if (needed > 0L && ___abilityCooldownTimers[i] < needed) ___abilityCooldownTimers[i] = needed;
                }
            }
        }

        /// <summary>Clicking the panel or placing something must not also fire an ability.</summary>
        [HarmonyPatch(typeof(InputUpdater), "Update")]
        private static class PanelClicks
        {
            private static void Postfix(Player ___linkedPlayer)
            {
                if (___linkedPlayer == null || !Active || !ArenaPanel.TakesClicks || !___linkedPlayer.UsesKeyboardAndMouse) return;
                Player.InputProfile inputs = ___linkedPlayer.GetLocalInputs();
                inputs.firstAbilityButton_IS_DOWN = inputs.secondAbilityButton_IS_DOWN = inputs.thirdAbilityButton_IS_DOWN = false;
            }
        }

        [HarmonyPatch(typeof(AchievementHandler))]
        private static class NoAchievements
        {
            [HarmonyPatch(nameof(AchievementHandler.TryAwardAchievement)), HarmonyPrefix]
            private static bool Award() => !Active;

            /// <summary>It also keeps lists sized for the people who joined, and the dummy isn't one of them.</summary>
            [HarmonyPatch("Update"), HarmonyPrefix]
            private static bool Track() => !Active;
        }

        /// <summary>The dummy must not show up as a person on the character select screen.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler), "Start")]
        private static class LeaveDummyBehind
        {
            private static void Prefix()
            {
                Session = null;
                Dummy.Leave();
            }
        }
    }
}
