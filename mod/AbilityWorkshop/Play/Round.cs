using System;
using System.Collections.Generic;
using AbilityWorkshop.Shop;
using HarmonyLib;

namespace AbilityWorkshop.Play
{
    /// <summary>
    /// Puts everyone's parts on their abilities when a round starts, and runs whatever the parts do on every tick.
    /// Everything here is part of the match, so it has to come out the same on every computer.
    /// </summary>
    internal static class Round
    {
        /// <summary>What everyone plays with this round: player number, then ability.</summary>
        private static Dictionary<int, Dictionary<string, Build>> table = new Dictionary<int, Dictionary<string, Build>>();

        /// <summary>Asked once per player at the start of a round.</summary>
        internal static Func<Player, IEnumerable<Build>> Choices = _ => Array.Empty<Build>();

        internal static void Install(Harmony harmony)
        {
            Ours.Install();
            foreach (Type patch in new[]
            {
                typeof(Between), typeof(Start), typeof(Copies), typeof(EveryTick), typeof(Entering), typeof(Leaving), typeof(AtOnce), typeof(After.OnlyTheRealOne), typeof(After.Saved),
                typeof(Shots.Bows), typeof(Shots.Guns), typeof(Shots.Throws), typeof(Shots.Mines), typeof(Shots.Missiles), typeof(Shots.Holes), typeof(Shots.Gusts), typeof(Shots.Boulders),
            }) harmony.PatchAll(patch);
        }

        internal static Build? Of(int player, string ability) =>
            table.TryGetValue(player, out var builds) && builds.TryGetValue(ability, out Build build) ? build : null;

        private static void Show(SlimeController slime)
        {
            try { PartRing.Around(slime); }
            catch (Exception e) { Plugin.Once("rings", e); }
        }

        private static void Forget()
        {
            Sizes.Clear();
            After.Clear();
            Echoes.Clear();
            Blasts.Clear();
            Seekers.Clear();
        }

        /// <summary>The game gives everyone their own size back before a new level. Whoever was tiny then must not grow a second time.</summary>
        [HarmonyPatch(typeof(Updater), nameof(Updater.PreLevelLoad))]
        internal static class Between
        {
            private static void Prefix() => Forget();
        }

        [HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
        internal static class Start
        {
            private static void Prefix()
            {
                Forget();
                table = new Dictionary<int, Dictionary<string, Build>>();
                if (TutorialGameHandler.isInTutorial || GameLobby.isPlayingAReplay) return;
                try
                {
                    foreach (Player player in PlayerHandler.Get().PlayerList())
                    {
                        var builds = new Dictionary<string, Build>();
                        foreach (Build build in Choices(player)) builds[build.Ability] = build;
                        table[player.Id] = builds;
                    }
                }
                catch (Exception e) { table.Clear(); Plugin.Once("choosing parts", e); }
            }

            private static void Postfix(SlimeController[] ___slimeControllers)
            {
                foreach (SlimeController slime in ___slimeControllers)
                {
                    Player player = PlayerHandler.Get().GetPlayer(slime.playerNumber);
                    for (int i = 0; i < slime.abilities.Count && i < player.Abilities.Count; i++) Fitted.Put(slime.abilities[i], Of(player.Id, player.Abilities[i].name));
                    Show(slime);
                }
            }
        }

        /// <summary>Revival makes a new slime with new copies of the same abilities.</summary>
        [HarmonyPatch(typeof(PlayerCollision), nameof(PlayerCollision.SpawnClone))]
        internal static class Copies
        {
            private static void Postfix(SlimeController __result, SlimeController slimeContToRevive)
            {
                if (__result == null) return;
                for (int i = 0; i < __result.abilities.Count && i < slimeContToRevive.abilities.Count; i++)
                    if (slimeContToRevive.abilities[i] != null && slimeContToRevive.abilities[i].TryGetComponent(out Fitted fitted)) Fitted.Put(__result.abilities[i], fitted.Build);
                Show(__result);
            }
        }

        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
        internal static class EveryTick
        {
            private static void Prefix()
            {
                try
                {
                    Sizes.Tick();
                    After.Tick();
                    Echoes.Tick();
                    Blasts.Tick();
                    Seekers.Tick();
                }
                catch (Exception e) { Plugin.Once("tick", e); }
            }
        }

        [HarmonyPatch(typeof(Ability), nameof(Ability.EnterAbility))]
        internal static class Entering
        {
            private static void Prefix(Ability __instance, ref PlayerInfo playerInfo)
            {
                if (playerInfo.slimeController.TryGetComponent(out After after)) after.Form = __instance.transform;
                if (!__instance.TryGetComponent(out Fitted fitted)) return;
                fitted.Slime = playerInfo.slimeController;
                After.Of(playerInfo.slimeController).Using = fitted;
                Sizes.Enter(fitted, PlayerHandler.Get().GetPlayer(playerInfo.playerId), playerInfo.slimeController);
                // A Rock has no speed of its own. It keeps the one you had.
                if (fitted.Speed == BoplFixedMath.Fix.One || !(__instance.GetComponent<BounceBall>() is { } rock) || rock.GetType() != typeof(BounceBall)) return;
                playerInfo.selfImposedVelocity *= fitted.Speed;
                playerInfo.externalVelocity *= fitted.Speed;
            }
        }

        [HarmonyPatch(typeof(SlimeController), "onExitAbility")]
        internal static class Leaving
        {
            private static void Prefix(SlimeController __instance) => Sizes.Leave(PlayerHandler.Get().GetPlayer(__instance.playerNumber), __instance);

            private static void Postfix(SlimeController __instance, AbilityExitInfo exitInfo)
            {
                if (exitInfo.isDead || __instance == null || !__instance.TryGetComponent(out After after) || after.Using == null) return;
                after.Used(after.Using, PlayerHandler.Get().GetPlayer(__instance.playerNumber));
                after.Using = null;
            }
        }

        /// <summary>Teleport, Invisibility and the Grappling hook happen at once, so there is no way out to wait for.</summary>
        [HarmonyPatch(typeof(InstantAbility), nameof(InstantAbility.EnterAbility))]
        internal static class AtOnce
        {
            private static void Postfix(InstantAbility __instance, PlayerInfo playerInfo)
            {
                if (__instance.TryGetComponent(out Fitted fitted)) After.Of(playerInfo.slimeController).Used(fitted, PlayerHandler.Get().GetPlayer(playerInfo.playerId));
            }
        }
    }
}
