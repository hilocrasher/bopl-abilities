using System;
using System.Collections.Generic;
using System.Linq;
using BoplShared;
using HarmonyLib;

namespace GameImprovements.Bots
{
    /// <summary>
    /// Runs the bots of a match. They only press buttons, so the match itself is the game's own.
    /// </summary>
    internal static class BotMatch
    {
        private static readonly Dictionary<Player, Brain> brains = new Dictionary<Player, Brain>();
        private static int round;

        internal static readonly System.Diagnostics.Stopwatch Cost = new System.Diagnostics.Stopwatch();
        internal static int Ticks;
        internal static double Worst, LastTick;
        internal static int Landed; // bots that landed or took off in this tick

        internal static bool Any => brains.Count > 0;
        internal static IEnumerable<Brain> Brains => brains.Values;
        internal static Brain? Of(Player player) => player != null && brains.TryGetValue(player, out Brain brain) ? brain : null;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(EveryTick));
            harmony.PatchAll(typeof(RoundStart));
            harmony.PatchAll(typeof(NobodyHome));
            harmony.PatchAll(typeof(NoTrophies));
        }

        internal static void Clear() => brains.Clear();

        internal static void Add(Player player, Level level, Persona persona)
        {
            player.IsLocalPlayer = false; // nobody holds its keyboard
            player.UsesKeyboardAndMouse = true;
            brains[player] = new Brain(player, level, persona);
        }

        internal static int CheerFor = 108; // ticks; the lab changes it

        private static int overFor;

        /// <summary>One tick of thinking for all bots. The hands then hold what they want to press.</summary>
        internal static void Think(int late)
        {
            double start = Cost.Elapsed.TotalMilliseconds;
            Cost.Start();
            Ticks++;
            Landed = 0;
            try
            {
                Eyes.Look();
                // The winner may hop for joy, but not into the score screen: there a jump means "next round".
                overFor = GameSessionHandler.HasGameEnded() ? overFor + 1 : 0;
                foreach (Brain brain in brains.Values)
                {
                    brain.Late = late;
                    if (overFor > CheerFor || overFor > 0 && !brain.Player.IsAlive || GameSession.inMenus) { brain.Hands.LetGo(); brain.Hands.Apply(); }
                    else brain.Tick();
                }
            }
            catch (Exception e) { Plugin.Once("bots", e); }
            Cost.Stop();
            LastTick = Cost.Elapsed.TotalMilliseconds - start;
            Worst = Math.Max(Worst, LastTick);
        }

        internal static bool Reckons = true; // the lab changes it

        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
        private static class EveryTick
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix() { if (brains.Count > 0 && !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay) Think(Hands.Slow); }
        }

        [HarmonyPatch(typeof(GameSessionHandler), nameof(GameSessionHandler.Init))]
        private static class RoundStart
        {
            private static void Prefix()
            {
                List<Player> all = PlayerHandler.Get().PlayerList();
                foreach (Player gone in new List<Player>(brains.Keys)) if (!all.Contains(gone) || GameLobby.isOnlineGame && !Guests.Is(gone)) brains.Remove(gone);
                // Online only the owner of the lobby thinks for the bots. Everyone else just gets their buttons.
                if (GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay && all.Any(p => p.Id == 1 && p.IsLocalPlayer))
                    foreach (Player bot in all.Where(p => Guests.Is(p) && !BotId.IsPerson(p.steamId) && !brains.ContainsKey(p)))
                        Add(bot, Level.All[Math.Min(BotId.Level(bot.steamId), Level.All.Length - 1)], Persona.All[Math.Min(BotId.Persona(bot.steamId), Persona.All.Length - 1)]);
                try { ArenaRules.Fit(brains.Count > 0); } catch (Exception e) { Plugin.Once("arena", e); }
                if (brains.Count == 0) return;
                Eyes.Forget();
                Roads.Forget();
                foreach (Brain brain in brains.Values)
                {
                    if (!GameLobby.isOnlineGame && brain.Loses()) try { Kits.Swap(brain.Player, brain.Persona); } catch (Exception e) { Plugin.Once("swap", e); }
                    brain.NewRound();
                }
                round++;
            }
        }

        /// <summary>The keyboard and controllers must never move a bot.</summary>
        [HarmonyPatch(typeof(InputUpdater), "Update")]
        private static class NobodyHome
        {
            private static bool Prefix(Player ___linkedPlayer) => ___linkedPlayer == null || Couch.Is(___linkedPlayer) || !brains.ContainsKey(___linkedPlayer) && !Guests.Is(___linkedPlayer);
        }

        /// <summary>Beating bots shouldn't hand out Steam achievements.</summary>
        [HarmonyPatch(typeof(AchievementHandler), nameof(AchievementHandler.TryAwardAchievement))]
        private static class NoTrophies
        {
            private static bool Prefix() => brains.Count == 0 && !PlayerHandler.Get().PlayerList().Any(Guests.Is);
        }
    }
}
