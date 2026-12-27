using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BoplShared;
using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// A second person on the computer of the lobby's owner. For everyone else they are a <see cref="Guest"/> like a bot,
    /// and their buttons travel the same way. On the owner's computer they hold a controller or the keyboard themselves.
    /// </summary>
    internal static class Couch
    {
        /// <summary>What they had picked when the match started, with the device in their hands.</summary>
        internal static PlayerInit Picked;

        /// <summary>Is this the second person, and are they on this computer?</summary>
        internal static bool Is(Player? player) => player != null && player.IsLocalPlayer && GameLobby.isOnlineGame && BotId.IsPerson(player.steamId);

        internal static Player? Player => GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay ? PlayerHandler.Get().PlayerList().FirstOrDefault(Is) : null;

        /// <summary>The person whose Steam account it is. The game expects only this one here.</summary>
        internal static bool IsOwner(Player player) => player.IsLocalPlayer && !Is(player);

        internal static void Install(Harmony harmony)
        {
            foreach (Type part in new[] { typeof(OneOwner), typeof(OpenList), typeof(OwnList), typeof(Asking), typeof(Taken) }) harmony.PatchAll(part);
        }

        /// <summary>Right after the players of a match were made, on the owner's computer.</summary>
        internal static void Sit(IEnumerable<Player> players)
        {
            if (GameLobby.isPlayingAReplay || !players.Any(p => p.Id == 1 && p.IsLocalPlayer)) return;
            foreach (Player player in players.Where(p => BotId.IsPerson(p.steamId)))
            {
                player.IsLocalPlayer = true;
                player.inputDevice = Picked.inputDevice;
                player.CustomKeyBinding = Picked.keybindOverride;
            }
        }

        /// <summary>
        /// Between two rounds, in the exit menu and when it says "ready", the game takes the last player of this computer
        /// for the only one. That has to stay the owner, because it's their abilities that get sent.
        /// </summary>
        [HarmonyPatch]
        private static class OneOwner
        {
            private static readonly MethodInfo asked = AccessTools.PropertyGetter(typeof(Player), nameof(global::Player.IsLocalPlayer));

            private static IEnumerable<MethodBase> TargetMethods() =>
                AccessTools.GetDeclaredMethods(typeof(CharacterStatsList)).Concat(AccessTools.GetDeclaredMethods(typeof(ExitGameMenu)))
                    .Where(m => m.GetMethodBody() != null && PatchProcessor.GetOriginalInstructions(m).Any(i => i.Calls(asked)))
                    .Append(AccessTools.Method(typeof(SteamManager), nameof(SteamManager.BroadcastLocalPlayerIsLobbyReady)));

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
            {
                foreach (CodeInstruction one in code)
                    yield return one.Calls(asked) ? new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Couch), nameof(IsOwner))) { labels = one.labels, blocks = one.blocks } : one;
            }
        }

        /// <summary>No new round while the second person still has their list of abilities open.</summary>
        [HarmonyPatch(typeof(CharacterStatsList), "TryStartNextLevel_online")]
        private static class OpenList
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(ref bool allReady) { if (Player is { HasAbilitySelectOpenend: true }) allReady = false; }
        }

        /// <summary>Their list would tell everyone that the owner picked these abilities. The start of the next round tells it right.</summary>
        [HarmonyPatch(typeof(AbilitySelectController), "UpdateReadyAndAbilityChoices")]
        private static class OwnList { private static bool Prefix(Player ___player) => !Is(___player); }

        // ---- colors in the lobby

        private static CharacterSelectBox? asking;

        [HarmonyPatch]
        private static class Asking
        {
            private static IEnumerable<MethodBase> TargetMethods() => new MethodBase[] { AccessTools.Method(typeof(SelectColor), nameof(SelectColor.Move)), AccessTools.Method(typeof(SelectColor), nameof(SelectColor.UpdatePlayerInit)) };
            private static void Prefix(SelectColor __instance) => asking = __instance.csb;
            private static void Finalizer() => asking = null;
        }

        /// <summary>The game only knows the colors of people with a connection. The second person makes room for the owner, and once they're ready their color is theirs.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.IsColorTaken))]
        private static class Taken
        {
            private static void Postfix(int playerColor, ref bool __result)
            {
                if (__result || !Guests.InLobby) return;
                if (asking != null && CouchSeat.Current is { } seat && asking == seat.Box) __result = seat.Owner.menuState != CharSelectMenu.join && seat.Owner.playerInit.color == playerColor;
                else __result = Guests.All.Any(g => g.Person && g.Ready && g.Color == playerColor);
            }
        }
    }

    /// <summary>
    /// The second seat on the online screen: a copy of the owner's own box, so joining, picking and getting ready work
    /// just like on the local screen. <see cref="GuestSeats"/> decides where it stands.
    /// </summary>
    internal sealed class CouchSeat : MonoBehaviour
    {
        internal static CouchSeat? Current { get; private set; }

        internal CharacterSelectBox Owner = null!, Box = null!;
        private Guest? guest;
        private int frames;
        private bool sat;

        internal bool Taken => Box.menuState != CharSelectMenu.join;
        internal bool Ready => Box.menuState == CharSelectMenu.ready;

        /// <summary>Has to happen before the owner's box starts to move, and it still remembers where everything belongs.</summary>
        internal static void Make(CharacterSelectHandler_online screen)
        {
            CharacterSelectBox owner = screen.characterSelectBox;
            var shelf = new GameObject("shelf");
            shelf.SetActive(false); // nothing in the copy may wake up before it's ready
            CharacterSelectBox box = Instantiate(owner, shelf.transform);
            box.name = "second player";
            box.RectangleIndex = 1;
            box.UseskeyboardMouse = false;
            box.currentGamePad = null;
            box.menuState = CharSelectMenu.join;
            box.playerInit = default;
            FieldInfo home = AccessTools.Field(typeof(AnimateInOutUI), "originalHeights");
            AnimateInOutUI[] theirs = owner.GetComponentsInChildren<AnimateInOutUI>(true), ours = box.GetComponentsInChildren<AnimateInOutUI>(true);
            for (int i = 0; i < theirs.Length && i < ours.Length; i++)
            {
                if (!(home.GetValue(theirs[i]) is float[] heights)) continue; // it hasn't moved anything yet
                for (int t = 0; t < heights.Length; t++)
                {
                    RectTransform part = ours[i].animatedTransforms[t];
                    part.anchoredPosition = ours[i].horizontalInstead ? new Vector2(heights[t], part.anchoredPosition.y) : new Vector2(part.anchoredPosition.x, heights[t]);
                }
            }
            box.transform.SetParent(owner.transform.parent, false);
            box.transform.SetSiblingIndex(owner.transform.GetSiblingIndex() + 1);
            Destroy(shelf);
            CouchSeat seat = screen.gameObject.AddComponent<CouchSeat>();
            seat.Owner = owner;
            seat.Box = box;
            Current = seat;
            if (Guests.Mine) Guests.ClearSeat();
        }

        private void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>Where the middle of the "join" button is once it has stopped moving.</summary>
        internal void Show(bool on, Vector3 middle)
        {
            if (Box.gameObject.activeSelf != on) Box.gameObject.SetActive(on);
            if (!on) return;
            Box.transform.position += middle - Box.joinBorder.position - GuestSeats.Away(Box.animateJoin, Box.joinBorder);
        }

        private void LateUpdate()
        {
            if (++frames < 3) return; // the boxes slide in first
            try
            {
                if (!sat)
                {
                    sat = true;
                    if (Guests.Mine && PlayerHandler.Get().PlayerList().FirstOrDefault(Couch.Is) is { } before && (before.UsesKeyboardAndMouse || before.PlayerHasValidGamepad()))
                    {
                        AccessTools.Method(typeof(CharacterSelectBox), "SetToPlayerChoices").Invoke(Box, new object[] { before });
                        guest = Guests.Seat();
                    }
                }
                Sync();
            }
            catch (Exception e) { Plugin.Once("second player", e); }
        }

        /// <summary>Tells the lobby what the second person has picked so far.</summary>
        internal void Sync()
        {
            if (!Guests.Mine || !Taken) { if (guest != null) Guests.Remove(guest); guest = null; if (Taken) Leave(); return; }
            if (guest == null)
            {
                if (Guests.Lacking() is { } lacking) { Guests.Excuse(lacking); Leave(); return; }
                guest = Guests.Seat();
                if (guest == null) { Leave(); return; }
                Box.selectables[1].Select(Guests.FreeTeam(guest));
            }
            if (!Guests.All.Contains(guest)) { guest = null; Leave(); return; } // the place was needed for a friend
            Box.UpdatePlayerInit();
            PlayerInit now = Box.playerInit;
            guest.Color = now.color;
            guest.Team = now.team;
            guest.Kit = new[] { now.ability0, now.ability1, now.ability2 };
            guest.Mouse = now.usesKeyboardMouse;
            guest.Ready = Ready;
            Couch.Picked = now;
        }

        private void Leave()
        {
            if (Box.menuState == CharSelectMenu.abilityGrid) { Box.abilityGrid.DeInit(); Box.menuState = CharSelectMenu.select; }
            if (Box.menuState == CharSelectMenu.ready) Box.OnEnterSelect();
            if (Taken) Box.OnEnterJoin();
        }
    }
}
