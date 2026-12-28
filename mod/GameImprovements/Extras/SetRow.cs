using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameImprovements.Extras
{
    /// <summary>
    /// Your saved sets above your slime once you're out, and on the screen after the round. One press takes all three
    /// abilities for the next round. It works where the game's own list works, and tells the others with the same letter.
    /// </summary>
    internal sealed class SetRow : MonoBehaviour
    {
        private const float Size = 46f, Step = 50f;

        private static readonly AccessTools.FieldRef<AbilitySelectController, bool> open = AccessTools.FieldRefAccess<AbilitySelectController, bool>("isOpen");
        private static readonly AccessTools.FieldRef<AbilitySelectController, float> since = AccessTools.FieldRefAccess<AbilitySelectController, float>("timeSinceEnabled"), delay = AccessTools.FieldRefAccess<AbilitySelectController, float>("DelayBeforeInputIsTaken");
        private static readonly AccessTools.FieldRef<AbilitySelectController, Player> who = AccessTools.FieldRefAccess<AbilitySelectController, Player>("player");
        private static readonly AccessTools.FieldRef<AbilitySelectController, RectTransform> arrow = AccessTools.FieldRefAccess<AbilitySelectController, RectTransform>("arrow");
        private static readonly AccessTools.FieldRef<AbilitySelectController, MidGameAbilitySelect> circles = AccessTools.FieldRefAccess<AbilitySelectController, MidGameAbilitySelect>("abilityCirclesParent");
        private static readonly AccessTools.FieldRef<AbilitySelectController, TextMeshProUGUI> score = AccessTools.FieldRefAccess<AbilitySelectController, TextMeshProUGUI>("ScoreText");
        private static readonly AccessTools.FieldRef<bool> loading = AccessTools.StaticFieldRefAccess<bool>(AccessTools.Field(typeof(CharacterStatsList), "isLoading"));
        private static readonly AccessTools.FieldRef<bool> next = AccessTools.StaticFieldRefAccess<bool>(AccessTools.Field(typeof(CharacterStatsList), "hostRequestsNextLevelLoad")), away = AccessTools.StaticFieldRefAccess<bool>(AccessTools.Field(typeof(CharacterStatsList), "hostRequestsBackToAbilitySelect"));
        private static readonly System.Reflection.MethodInfo tell = AccessTools.Method(typeof(AbilitySelectController), "UpdateReadyAndAbilityChoices");
        private static bool left;

        private AbilitySelectController list = null!;
        private readonly Tap[] chips = new Tap[Sets.Places];
        private readonly Image[] peeks = new Image[3];
        private RectTransform row = null!;
        private GameObject peek = null!;
        private int looks = -1, padAt = -1;
        private float looksUntil;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Made));
            Stage.Every("set row", () => { if (!GameSessionHandler.HasGameEnded()) left = false; else if (Going()) left = true; });
        }

        /// <summary>From the moment the next round is decided, everybody plays with what the start message says. Nothing may change after that.</summary>
        private static bool Going() => next() || away() || loading() && WinnerTriangleCanvas.HasBeenSpawned && WinnerTriangleCanvas.instance.charStatsList is { isActiveAndEnabled: true };

        [HarmonyPatch(typeof(AbilitySelectController), nameof(AbilitySelectController.Init))]
        private static class Made
        {
            private static void Postfix(AbilitySelectController __instance)
            {
                try { if (__instance.GetComponent<SetRow>() == null) __instance.gameObject.AddComponent<SetRow>().Build(__instance); }
                catch (Exception e) { Plugin.Once("set row", e); }
            }
        }

        private void Build(AbilitySelectController home)
        {
            list = home;
            Sets.Shape(out Sprite dot, out Sprite dotEdge, out Sprite pill, out Sprite pillEdge);
            row = (RectTransform)Paper.Put(transform, "saved sets", Vector2.zero, Vector2.zero).transform;
            row.gameObject.layer = gameObject.layer;
            for (int i = 0; i < Sets.Places; i++)
            {
                int mine = i;
                chips[i] = Tap.Make(row, "set " + (i + 1), dot, dotEdge, Vector2.zero, Vector2.one * Size, score(home), 27f, () => { if (who(list).UsesKeyboardAndMouse) Take(mine); });
                chips[i].Text = (i + 1).ToString();
                chips[i].gameObject.AddComponent<Under>().Over = over => { if (over) Look(mine, 1000f); else if (looks == mine) looksUntil = 0f; };
                chips[i].Show(false);
            }
            var back = (RectTransform)Paper.Put(row, "set peek", new Vector2(0f, 60f), new Vector2(178f, 62f)).transform;
            peek = back.gameObject;
            peek.layer = gameObject.layer;
            Paper.Plate(back, "fill", Vector2.zero, back.sizeDelta, pill, new Color32(44, 124, 190, 255)).raycastTarget = false;
            Paper.Plate(back, "edge", Vector2.zero, back.sizeDelta, pillEdge, Paper.Pale).raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                peeks[i] = Paper.Plate(back, "ability", new Vector2((i - 1) * 51f, 0f), new Vector2(68f, 68f), null, Color.white);
                peeks[i].preserveAspect = true;
                peeks[i].raycastTarget = false;
            }
            peek.SetActive(false);
        }

        private Player? Person => who(list) is { } p && !GameLobby.isPlayingAReplay && (!GameLobby.isOnlineGame || p.IsLocalPlayer) && (GameLobby.isOnlineGame || BotMatch.Of(p) == null) ? p : null;

        /// <summary>Out of the round or after it, with the list in reach and nothing else in front.</summary>
        private bool Here => Options.Sets && list.isActiveAndEnabled && Person is { } p && (!p.IsAlive || GameSessionHandler.HasGameEnded()) && !left && !Going() && !FinalKill.Playing && !Board.Shopping() && !Front.Busy && !SettingsPage.ExitMenu;

        private NamedSpriteList Icons => SteamManager.instance.dlc.HasDLC() ? circles(list).AbilityIcons : circles(list).AbilityIcons_demo;

        private void Look(int place, float lasts)
        {
            looks = place;
            looksUntil = Time.unscaledTime + lasts;
            string[] names = Sets.Get(place) ?? Array.Empty<string>();
            for (int i = 0; i < 3; i++)
            {
                int at = i < names.Length ? Icons.IndexOf(names[i]) : -1;
                peeks[i].enabled = at > 0;
                if (at > 0) peeks[i].sprite = Icons.sprites[at].sprite;
            }
        }

        internal bool Take(int place)
        {
            if (!Here || !(Person is { } player) || !(Sets.Get(place) is { } names)) return false;
            int changed = 0;
            for (int i = 0; i < names.Length; i++)
            {
                int slot = Sets.Slot(i), at = Icons.IndexOf(names[i]); // a mod that's off may have taken its abilities along
                if (slot < 0 || slot >= player.Abilities.Count || at <= 0) continue;
                NamedSprite pick = Icons.sprites[at];
                if (player.Abilities[slot] != pick.associatedGameObject) changed++;
                player.Abilities[slot] = pick.associatedGameObject;
                if (slot < player.AbilityIcons.Count) player.AbilityIcons[slot] = pick.sprite;
            }
            padAt = place;
            Look(place, 1.8f);
            AudioManager.Get()?.Play("accept");
            if (changed == 0) return true;
            circles(list).SetPlayer(player.Id);
            if (!open(list)) tell.Invoke(list, null); // an open list tells it when it closes
            return true;
        }

        private bool Same(int place)
        {
            if (!(Sets.Get(place) is { } names) || !(Person is { } player)) return false;
            for (int i = 0; i < names.Length; i++)
                if (Sets.Slot(i) is var slot && slot >= 0 && slot < player.Abilities.Count && player.Abilities[slot].name != names[i]) return false;
            return true;
        }

        private void LateUpdate()
        {
            try { Tick(); }
            catch (Exception e) { Plugin.Once("set row", e); }
        }

        private void Tick()
        {
            bool here = Here;
            int full = Enumerable.Range(0, Sets.Places).Count(i => Sets.Get(i) != null);
            float x = -(full - 1) * Step / 2f;
            for (int i = 0; i < chips.Length; i++)
            {
                bool used = here && Sets.Get(i) != null;
                chips[i].Show(used);
                if (!used) continue;
                ((RectTransform)chips[i].transform).anchoredPosition = new Vector2(x, 0f);
                x += Step;
                bool mine = Same(i);
                chips[i].Marked = mine;
                chips[i].Color(mine ? Paper.Sun : Paper.Pale, Paper.Deep, mine ? Color.white : Paper.Deep);
            }
            bool peeking = here && Time.unscaledTime < looksUntil && looks >= 0 && Sets.Get(looks) != null;
            if (peek.activeSelf != peeking) peek.SetActive(peeking);
            if (!here || full == 0) return;
            row.localScale = Vector3.one * (full == Sets.Places ? 0.86f : 1f); // or four of them would touch the neighbor's
            row.position = arrow(list).position;
            row.anchoredPosition += new Vector2(0f, 52f); // rides on the arrow, which goes up with the list
            // The same moment in which the game starts to listen, so whoever still hammers a button doesn't change anything.
            if (since(list) <= delay(list) || !(Person is { } player)) return;
            if (player.UsesKeyboardAndMouse)
            {
                if (Keyboard.current is { } keys && !player.JumpButton_isDown_RAW())
                    for (int i = 0; i < Sets.Places; i++) if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { Take(i); return; }
            }
            else if (player.inputDevice is Gamepad { added: true } pad && !player.JumpButton_isDown_RAW() && !player.AbilityButton_2_IsDown_RAW())
            {
                int way = (pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
                if (way != 0) Go(way);
            }
        }

        private void Go(int way)
        {
            if (padAt < 0) padAt = Enumerable.Range(0, Sets.Places).Where(Same).DefaultIfEmpty(way > 0 ? -1 : 0).First();
            for (int i = 1; i <= Sets.Places; i++)
            {
                int to = (padAt + way * i + Sets.Places * 2) % Sets.Places;
                if (Sets.Get(to) != null) { Take(to); return; }
            }
        }

        private sealed class Under : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            internal Action<bool> Over = _ => { };
            public void OnPointerEnter(PointerEventData data) => Over(true);
            public void OnPointerExit(PointerEventData data) => Over(false);
        }
    }
}
