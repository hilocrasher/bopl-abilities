using System;
using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Core;
using AbilityWorkshop.Online;
using AbilityWorkshop.Shop;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AbilityWorkshop.Screens
{
    internal enum Page { None, Card, Workshop, Versus }

    /// <summary>
    /// Between two rounds: a card with the coins on the score screen, the workshop, and what everyone built. While one
    /// of the big pages is open, the game's own score screen waits.
    /// </summary>
    internal static class Pages
    {
        private const float CardAfter = 1.1f;

        private static Board? card, big;
        private static float shownAt, quietUntil;
        private static bool held, stale;

        internal static Page Page { get; private set; }
        /// <summary>Who is in the workshop right now.</summary>
        internal static Player? Who { get; private set; }

        internal static void Install(Harmony harmony)
        {
            Stage.Every("shop", Tick);
            foreach (Type patch in new[] { typeof(Score), typeof(Waiting), typeof(NoList), typeof(NoMenu), typeof(Earnings.Won), typeof(Earnings.Nobody) }) harmony.PatchAll(patch);
        }

        private static CharacterStatsList? List => WinnerTriangleCanvas.instance == null ? null : WinnerTriangleCanvas.instance.charStatsList;
        private static bool OnScoreScreen => List != null && List.isActiveAndEnabled && !Loading() && PlayerHandler.Get().PlayerList().Count > 1;
        private static readonly AccessTools.FieldRef<bool> Loading = AccessTools.StaticFieldRefAccess<bool>(AccessTools.Field(typeof(CharacterStatsList), "isLoading"));
        private static readonly AccessTools.FieldRef<CharacterStatsList, float> Since = AccessTools.FieldRefAccess<CharacterStatsList, float>("timeSinceDisabled");

        /// <summary>One of the big pages is open, so the game shouldn't listen to the same buttons.</summary>
        internal static bool Busy => Page == Page.Workshop || Page == Page.Versus;
        private static bool Quiet => Busy || Time.unscaledTime < quietUntil;

        private static Func<bool>? replaying;

        /// <summary>The Game Improvements mod shows the last kill again before the score.</summary>
        private static bool Replaying()
        {
            if (replaying == null)
            {
                var playing = AccessTools.PropertyGetter(AccessTools.TypeByName("GameImprovements.Extras.FinalKill"), "Playing");
                replaying = playing == null ? () => false : (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), playing);
            }
            return replaying();
        }

        /// <summary>Draws the open page again before the next frame.</summary>
        internal static void Redraw() => stale = true;

        private static void Tick()
        {
            // Without saving, every match starts with empty pockets.
            if (GameSession.inMenus) Wallet.StartOver();
            if (!OnScoreScreen || GameLobby.isPlayingAReplay || TutorialGameHandler.isInTutorial)
            {
                if (Page != Page.None) Go(Page.None);
                return;
            }
            if (Replaying())
            {
                shownAt = Time.unscaledTime - CardAfter + 0.4f;
                if (Page != Page.None) Go(Page.None);
                return;
            }
            if (Page == Page.None && Time.unscaledTime - shownAt > CardAfter) Go(Page.Card);
            if (Page == Page.None) return;

            if (Page == Page.Card)
            {
                card!.Listen(false);
                if (Page != Page.Card) return;
                CardPage.Tick();
                Keyboard keys = Keyboard.current;
                foreach (Player player in Seats.Here)
                    if (player.UsesKeyboardAndMouse ? keys != null && keys.tabKey.wasPressedThisFrame : player.inputDevice is Gamepad pad && pad.added && pad.buttonNorth.wasPressedThisFrame) { Open(player); return; }
            }
            else
            {
                bool typing = WorkshopPage.Typing;
                bool back = big!.Listen(typing);
                if (Page == Page.Workshop && !typing && Shortcut()) return;
                if (Page == Page.Workshop) WorkshopPage.Tick(big);
                if (Page == Page.Versus) VersusPage.Tick();
                if (back && Busy) { AudioManager.Get()?.Play("return3"); if (Page == Page.Versus) Go(Page.Workshop); else Go(Page.Card); return; }
            }
            if (stale) Paint();
        }

        /// <summary>The quick ways around the workshop, so nobody has to walk through it with the stick.</summary>
        private static bool Shortcut()
        {
            Gamepad? pad = big!.Pad is { added: true } mine ? mine : null;
            Keyboard? keys = big.Keys ? Keyboard.current : null;
            int turn = (pad?.rightShoulder.wasPressedThisFrame == true || keys?.eKey.wasPressedThisFrame == true ? 1 : 0) - (pad?.leftShoulder.wasPressedThisFrame == true || keys?.qKey.wasPressedThisFrame == true ? 1 : 0);
            int flip = (pad?.rightTrigger.wasPressedThisFrame == true ? 1 : 0) - (pad?.leftTrigger.wasPressedThisFrame == true ? 1 : 0);
            if (turn != 0) WorkshopPage.Turn(turn);
            if (flip != 0) WorkshopPage.Flip(flip);
            if (pad?.buttonWest.wasPressedThisFrame == true) big.Press("sort");
            if (pad?.buttonNorth.wasPressedThisFrame == true) { big.Press("next"); return true; }
            return false;
        }

        internal static void Open(Player player)
        {
            Who = player;
            CloseList(player);
            WorkshopPage.Begin(player);
            AudioManager.Get()?.Play("menuWhoosh1");
            Go(Page.Workshop);
        }

        internal static void Go(Page page)
        {
            Page was = Page;
            Page = page;
            WorkshopPage.StopTyping();
            if (card == null || big == null)
            {
                card = new Board("Workshop card", 900); big = new Board("Workshop", 950);
                // Space and Enter belong to the game while the score is up. The card only listens to the mouse.
                card.Keys = false;
                // Whatever gets pressed, a name that's being typed goes to the ability it was typed for.
                big.Before = button => { if (button != "name") WorkshopPage.StopTyping(); };
            }
            card.Shown = page == Page.Card;
            big.Shown = page == Page.Workshop || page == Page.Versus;
            // The button that closed a big page shouldn't also start the next round. The small card closes nothing, so from then on the game listens.
            if ((was == Page.Workshop || was == Page.Versus) && !big.Shown) quietUntil = Time.unscaledTime + 0.25f;
            else if (was == Page.None && page == Page.Card) held = true;
            if (Who != null && big.Shown)
            {
                big.Pad = Who.UsesKeyboardAndMouse ? null : Who.inputDevice as Gamepad;
                big.Keys = Who.UsesKeyboardAndMouse;
            }
            // Online, everyone else sees who is still building.
            Doing doing = page == Page.Workshop ? Doing.Busy : page == Page.Versus ? Match.Doing == Doing.Ready ? Doing.Ready : Doing.Busy : Doing.Looking;
            if (page == Page.Workshop) doing = Doing.Busy;
            Tell(doing);
            if (page != Page.None) Paint();
        }

        /// <summary>Tells the game and the mod what the player here is doing.</summary>
        internal static void Tell(Doing doing)
        {
            if (Match.Doing == doing) return;
            Match.Doing = doing;
            if (!GameLobby.isOnlineGame || !OnScoreScreen) return;
            if (doing == Doing.Busy) SteamManager.instance.BroadcastNoLongerReady();
            else SteamManager.instance.BroadcastLocalPlayerIsLobbyReady(); // carries the three abilities with it
        }

        /// <summary>On to the next round, the same way as the game's own button.</summary>
        internal static void NextRound()
        {
            Go(Page.None);
            shownAt = Time.unscaledTime;
            LetGo();
            List!.OnClick_NextLevel();
        }

        /// <summary>The game's score screen listens again.</summary>
        internal static void LetGo()
        {
            held = false;
            quietUntil = 0f;
            if (List != null) Since(List) = 100f;
        }

        private static void Paint()
        {
            stale = false;
            if (Page == Page.Card) CardPage.Paint(card!);
            if (Page == Page.Workshop) WorkshopPage.Paint(big!);
            if (Page == Page.Versus) VersusPage.Paint(big!);
        }

        /// <summary>The game's own ability list can't stay open underneath.</summary>
        private static void CloseList(Player player)
        {
            foreach (AbilitySelectController list in UnityEngine.Object.FindObjectsOfType<AbilitySelectController>())
                if (list.isActiveAndEnabled && list.GetPlayerId() == player.Id && IsOpen(list)) AccessTools.Method(typeof(AbilitySelectController), "openCloseMenu").Invoke(list, null);
        }

        private static readonly AccessTools.FieldRef<AbilitySelectController, bool> IsOpen = AccessTools.FieldRefAccess<AbilitySelectController, bool>("isOpen");

        /// <summary>The game's list shows what was picked in the workshop.</summary>
        internal static void Swap(Player player, int slot, NamedSprite ability)
        {
            player.Abilities[slot] = ability.associatedGameObject;
            player.AbilityIcons[slot] = ability.sprite;
            foreach (AbilitySelectController list in UnityEngine.Object.FindObjectsOfType<AbilitySelectController>())
                if (list.GetPlayerId() == player.Id) list.GetComponentInChildren<MidGameAbilitySelect>(true)?.SetPlayer(player.Id);
        }

        [HarmonyPatch(typeof(CharacterStatsList), "OnEnable")]
        private static class Score
        {
            private static void Postfix()
            {
                shownAt = Time.unscaledTime;
                foreach (Player player in PlayerHandler.Get().PlayerList()) if (Seats.IsBot(player) && !Seats.IsGuest(player) && (!GameLobby.isOnlineGame || Match.Hosting)) BotParts.Spend(player);
            }
        }

        /// <summary>The game takes no buttons for a while after the score screen comes up. This keeps it that way while a page is open.</summary>
        [HarmonyPatch(typeof(CharacterStatsList), "LateUpdate")]
        private static class Waiting
        {
            private static void Prefix(ref float ___timeSinceDisabled)
            {
                if (Quiet) { held = true; ___timeSinceDisabled = 0f; }
                else if (held) { held = false; ___timeSinceDisabled = 100f; }
            }
        }

        [HarmonyPatch(typeof(AbilitySelectController), "Update")]
        private static class NoList
        {
            private static bool Prefix(Player ___player) => !Quiet || !Seats.IsHere(___player) && !Seats.IsGuest(___player);
        }

        [HarmonyPatch(typeof(ExitGameMenu), "Update")]
        private static class NoMenu
        {
            private static bool Prefix() => !Quiet;
        }
    }
}
