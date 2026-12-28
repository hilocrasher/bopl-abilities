using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameImprovements.Bots
{
    /// <summary>Bots on the local character select: a button above every free seat, and a small panel above every bot.</summary>
    internal static class Seats
    {
        private static readonly Dictionary<CharacterSelectBox, Seat> seats = new Dictionary<CharacterSelectBox, Seat>();
        internal static Level Favorite = Level.All[1];

        internal static bool IsBot(CharacterSelectBox box) => seats.TryGetValue(box, out Seat seat) && seat != null && seat.IsBot;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Open));
            harmony.PatchAll(typeof(Begin));
            harmony.PatchAll(typeof(Sit));
            harmony.PatchAll(typeof(Return));
            harmony.PatchAll(typeof(NoList));
            harmony.PatchAll(typeof(NoArrow));
            harmony.PatchAll(typeof(NoArrowAgain));
            harmony.PatchAll(typeof(OnlyBots));
        }

        internal static Seat? Of(CharacterSelectBox box) => seats.TryGetValue(box, out Seat seat) ? seat : null;
        internal static IEnumerable<Seat> All => seats.Values;

        [HarmonyPatch(typeof(CharacterSelectHandler), "Start")]
        private static class Open
        {
            private static void Prefix(CharacterSelectHandler __instance)
            {
                seats.Clear();
                foreach (CharacterSelectBox box in __instance.characterSelectBoxes)
                    try
                    {
                        Seat seat = box.gameObject.AddComponent<Seat>();
                        seat.Build(box);
                        seats[box] = seat;
                    }
                    catch (Exception e) { Plugin.Once("bot seats", e); }
                __instance.gameObject.AddComponent<SeatButtons>().Boxes = __instance.characterSelectBoxes;
            }
        }

        /// <summary>The match gets one player per ready seat, in the same order.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler), "TryStartGame_inner")]
        private static class Begin
        {
            private static void Prefix(CharacterSelectHandler __instance, bool ___allReadyForMoreThanOneFrame, out List<CharacterSelectBox>? __state) =>
                __state = CharacterSelectHandler.startButtonAvailable && ___allReadyForMoreThanOneFrame ? __instance.characterSelectBoxes.Where(b => b.menuState == CharSelectMenu.ready).ToList() : null;

            private static void Postfix(List<CharacterSelectBox>? __state)
            {
                if (__state == null) return;
                List<Player> players = PlayerHandler.Get().PlayerList();
                BotMatch.Clear();
                for (int i = 0; i < __state.Count && i < players.Count; i++)
                    if (Of(__state[i]) is { IsBot: true } seat) BotMatch.Add(players[i], seat.Level, seat.Persona);
            }
        }

        /// <summary>After a match everybody gets their seat back. A bot must not take the keyboard with it.</summary>
        [HarmonyPatch(typeof(CharSelectClickToJoin), nameof(CharSelectClickToJoin.LoadPlayerChoice))]
        private static class Sit
        {
            private static bool Prefix(CharSelectClickToJoin __instance, Player player)
            {
                if (BotMatch.Of(player) == null) return true;
                __instance.csb.UseskeyboardMouse = false;
                __instance.csb.currentGamePad = null;
                return false;
            }
        }

        [HarmonyPatch(typeof(CharacterSelectBox), "SetToPlayerChoices")]
        private static class Return
        {
            private static bool Prefix(CharacterSelectBox __instance, Player player)
            {
                if (!(BotMatch.Of(player) is { } brain) || !(Of(__instance) is { } seat)) return true;
                seat.Return(player, brain.Level, brain.Persona);
                return false;
            }
        }

        /// <summary>Between rounds the keyboard would open the ability list of every bot as well.</summary>
        [HarmonyPatch(typeof(AbilitySelectController), "Update")]
        private static class NoList
        {
            private static bool Prefix(Player ___player, TextMeshProUGUI ___ScoreText)
            {
                if (GameLobby.isOnlineGame || BotMatch.Of(___player) == null) return true;
                ___ScoreText.text = ___player.GamesWon.ToString();
                return false;
            }
        }

        [HarmonyPatch(typeof(AbilitySelectController), nameof(AbilitySelectController.Init))]
        private static class NoArrow
        {
            private static void Postfix(Player ___player, RectTransform ___arrow) { if (!GameLobby.isOnlineGame && BotMatch.Of(___player) != null) ___arrow.gameObject.SetActive(false); }
        }

        [HarmonyPatch(typeof(AbilitySelectController), nameof(AbilitySelectController.SetPlayer))]
        private static class NoArrowAgain
        {
            private static void Postfix(Player ___player, RectTransform ___arrow) { if (!GameLobby.isOnlineGame && BotMatch.Of(___player) != null) ___arrow.gameObject.SetActive(false); }
        }
    }

    /// <summary>When only bots play, nobody presses "next level", so the match goes on by itself.</summary>
    [HarmonyPatch(typeof(CharacterStatsList), "OfflineUpdate")]
    internal static class OnlyBots
    {
        private const float Pause = 3.5f;

        private static void Prefix(CharacterStatsList __instance, bool ___isLoading, float ___timeSinceDisabled)
        {
            if (___isLoading || ___timeSinceDisabled < Pause || !BotMatch.Any || GameLobby.isOnlineGame) return;
            foreach (Player player in PlayerHandler.Get().PlayerList()) if (BotMatch.Of(player) == null) return;
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.escapeKey.isPressed) __instance.OnClick_AbilitySelect();
            else __instance.OnClick_NextLevel();
        }
    }

    /// <summary>Controllers can't click, so a player who is ready adds bots with Y, removes them with X and changes their level with RB.</summary>
    internal sealed class SeatButtons : MonoBehaviour
    {
        internal CharacterSelectBox[] Boxes = Array.Empty<CharacterSelectBox>();

        private void Update()
        {
            if (Front.Busy || !Options.Bots) return;
            foreach (CharacterSelectBox box in Boxes)
            {
                if (box.menuState != CharSelectMenu.ready || !(box.currentGamePad is { } pad)) continue;
                if (pad.buttonNorth.wasPressedThisFrame) Seats.All.FirstOrDefault(s => s.Free)?.Add();
                if (pad.buttonWest.wasPressedThisFrame) Seats.All.LastOrDefault(s => s.IsBot)?.Remove();
                if (pad.rightShoulder.wasPressedThisFrame && Seats.All.FirstOrDefault(s => s.IsBot) is { } first)
                {
                    first.NextLevel();
                    foreach (Seat seat in Seats.All) seat.Level = first.Level;
                }
            }
        }
    }

    /// <summary>One seat's part of the screen.</summary>
    internal sealed class Seat : MonoBehaviour
    {
        private static Sprite? pill, pillEdge, dot, dotEdge;

        private CharacterSelectBox box = null!;
        private TeamSelector team = null!;
        private SelectColor color = null!;
        private readonly List<SelectAbility> abilities = new List<SelectAbility>();
        private CharSelectClickToJoin join = null!;
        private Image readyFill = null!, readyEdge = null!;
        private TextMeshProUGUI readyText = null!;
        private Tap add = null!, level = null!, remove = null!, next = null!;
        private readonly List<Tap> kit = new List<Tap>();

        internal Level Level = Level.All[1];
        internal Persona Persona = Persona.All[0];
        internal bool IsBot { get; private set; }
        internal bool Free => box.menuState == CharSelectMenu.join && !CharacterSelectBox.occupiedRectangles[box.RectangleIndex];

        internal void Build(CharacterSelectBox seat)
        {
            box = seat;
            team = seat.selectables.OfType<TeamSelector>().First();
            color = seat.selectables.OfType<SelectColor>().First();
            abilities.AddRange(seat.selectables.OfType<SelectAbility>().Reverse()); // top to bottom
            join = seat.joinColor.GetComponent<CharSelectClickToJoin>();
            readyFill = seat.readyColor.GetComponent<Image>();
            readyEdge = seat.readyBorder.GetComponent<Image>();
            readyText = seat.readyColor.GetComponentInChildren<TextMeshProUGUI>(true);
            if (pill == null || pillEdge == null) Shapes.Capsule(384, 128, 17f, out pill, out pillEdge);
            NamedSpriteList icons = abilities[0].abilityIcons;
            Kits.Know(icons, Allowed(box, icons));
            if (dot == null || dotEdge == null) Shapes.Capsule(128, 128, 17f, out dot, out dotEdge);

            add = Tap.Make(transform, "add bot", pill, pillEdge, new Vector2(-6f, -160f), new Vector2(420f, 140f), join.textComponent, 76f, Add);
            next = Tap.Make(transform, "next team", null, null, new Vector2(-6f, -586f), new Vector2(520f, 560f), null, 0f, NextTeam);
            level = Tap.Make(transform, "bot level", pill, pillEdge, new Vector2(-6f, 36f), new Vector2(420f, 140f), join.textComponent, 76f, NextLevel);
            for (int i = 0; i < abilities.Count; i++)
            {
                int slot = i;
                Tap one = Tap.Make(transform, "bot ability", dot, dotEdge, new Vector2(-6f + (i - 1) * 190f, -142f), new Vector2(172f, 172f), null, 0f, () => Swap(slot));
                one.Picture(abilities[i].abilityIconRenderer);
                kit.Add(one);
            }
            remove = Tap.Make(transform, "remove bot", dot, dotEdge, new Vector2(262f, -300f), new Vector2(118f, 118f), join.textComponent, 74f, Remove);
            remove.Text = "x";
            LateUpdate();
        }

        private static int Allowed(CharacterSelectBox box, NamedSpriteList icons) => SteamManager.instance.dlc.HasDLC() ? icons.sprites.Count : box.abilityGrid.abilityIcons_demo.sprites.Count;
        private static int Slots => Settings.Get() == null ? 3 : Settings.Get().NumberOfAbilities;

        internal void Add()
        {
            if (!Free) return;
            List<CharacterSelectBox> others = Seats.All.Where(s => s != this && s.box.menuState != CharSelectMenu.join).Select(s => s.box).ToList();
            // A color and a team nobody has yet.
            List<int> colors = Enumerable.Range(0, color.playerColors.Length).Where(c => others.All(o => o.playerInit.color != color.playerColors[c].colorIndex)).ToList();
            List<int> teams = Enumerable.Range(0, team.teams.teamColors.Length).Where(t => others.All(o => o.playerInit.team != t)).ToList();
            List<Persona> characters = Persona.All.Where(p => Seats.All.All(s => !s.IsBot || s.Persona != p)).ToList();
            Persona = characters[UnityEngine.Random.Range(0, characters.Count)];
            Level = Seats.Favorite;
            NamedSpriteList icons = abilities[0].abilityIcons;
            List<int> chosen = Kits.Pick(Persona, icons, Allowed(box, icons), 3);
            for (int i = 0; i < abilities.Count && i < chosen.Count; i++) abilities[i].Select(chosen[i]);
            if (colors.Count > 0) color.Select(colors[UnityEngine.Random.Range(0, colors.Count)]);
            team.Select(teams.Count == 0 ? box.RectangleIndex : teams.Contains(box.RectangleIndex) ? box.RectangleIndex : teams[0]);
            SitDown();
            AudioManager.Get()?.Play("accept");
        }

        internal void Return(Player player, Level theirLevel, Persona persona)
        {
            Persona = persona;
            Level = theirLevel;
            for (int j = 0; j < box.selectables.Count; j++) box.selectables[j].SetToPlayerChoices(player, j - 2);
            SitDown();
        }

        /// <summary>Straight from free to ready: nobody has to choose anything here.</summary>
        private void SitDown()
        {
            IsBot = true;
            box.UseskeyboardMouse = false;
            box.currentGamePad = null;
            CharacterSelectBox.deviceIds[box.RectangleIndex] = 0;
            CharacterSelectBox.occupiedRectangles[box.RectangleIndex] = true;
            box.animateJoin.AnimateOut();
            box.animateReady.AnimateIn();
            foreach (AnimateInOutUI part in box.animateReadyBox) part.AnimateIn();
            box.menuState = CharSelectMenu.ready;
            box.UpdatePlayerInit();
        }

        internal void Remove()
        {
            if (!IsBot) return;
            IsBot = false;
            CharacterSelectBox.occupiedRectangles[box.RectangleIndex] = false;
            box.animateReady.AnimateIn_reverse();
            box.animateJoin.AnimateOut_reverse();
            box.menuState = CharSelectMenu.join;
            box.UpdatePlayerInit();
            AudioManager.Get()?.Play("decline");
        }

        internal void NextLevel()
        {
            Level = Level.All[(Array.IndexOf(Level.All, Level) + 1) % Level.All.Length];
            Seats.Favorite = Level;
            AudioManager.Get()?.Play("navigateMenu2");
        }

        private void NextTeam()
        {
            if (!IsBot) return;
            team.Select((team.selectedIndex + 1) % team.teams.teamColors.Length);
            box.UpdatePlayerInit();
            AudioManager.Get()?.Play("navigateMenu2");
        }

        private void Swap(int slot)
        {
            if (!IsBot) return;
            NamedSpriteList icons = abilities[slot].abilityIcons;
            abilities[slot].Select(Kits.Pick(Persona, icons, Allowed(box, icons), 1, abilities.Select(a => a.SelectedIndex).ToList())[0]);
            box.UpdatePlayerInit();
            AudioManager.Get()?.Play("navigateMenu2");
        }

        private void LateUpdate()
        {
            if (IsBot && box.menuState != CharSelectMenu.ready) IsBot = false; // somebody else took the seat over
            bool free = Free;
            // Everything that belongs to the box pops up once the box has slid into place.
            if (!IsBot) here = false;
            else if (Mathf.Abs(transform.InverseTransformVector(readyFill.transform.position - next.transform.position).y) < 60f) here = true;
            add.Show(free && Options.Bots);
            level.Show(here);
            remove.Show(here);
            next.Show(here);
            for (int i = 0; i < kit.Count; i++) kit[i].Show(here && i < Slots);
            if (free)
            {
                add.Text = Gamepad.all.Count > 0 && CharacterSelectBox.deviceIds.Any(d => d != 0) ? "bot (" + Pads.North(Gamepad.all[0]) + ")" : "add bot";
                add.Color(join.baseColor, join.borderBaseColor, join.textBaseColor);
            }
            if (!IsBot) { Named(false); return; }
            Named(true);
            level.Text = Level.Name.ToLower();
            Color fill = readyFill.color, edge = readyEdge.color;
            level.Color(fill, edge, edge);
            remove.Color(fill, edge, edge);
            for (int i = 0; i < kit.Count; i++) { kit[i].Color(fill, edge, edge); kit[i].Icon = abilities[i].abilityIconRenderer.sprite; }
        }

        private bool here;
        private bool named;
        private string wasText = "";
        private float wasSize;

        /// <summary>The seat says who is sitting there instead of "ready!".</summary>
        private void Named(bool bot)
        {
            if (bot && !named) { wasText = readyText.text; wasSize = readyText.fontSize; readyText.enableWordWrapping = false; }
            if (bot)
            {
                string name = Persona.Name.ToLower() + "!";
                if (readyText.text != name) readyText.text = name;
                readyText.fontSize = wasSize * Mathf.Min(1f, 7.5f / name.Length);
            }
            else if (named) { readyText.text = wasText; readyText.fontSize = wasSize; }
            named = bot;
        }
    }

    /// <summary>A round button in the select screen's own look: grows a little under the mouse, hops when clicked.</summary>
    internal sealed class Tap : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private Image? fill, edge, icon;
        private TextMeshProUGUI? words;
        private Action act = () => { };
        private bool over;
        private float size = 1f, hop;
        internal bool Marked; // chosen with keys or a controller

        internal string Text { set { if (words != null && words.text != value) words.text = value; } }
        internal Sprite Icon { set { if (icon != null) icon.sprite = value; } }

        internal static Tap Make(Transform parent, string name, Sprite? middle, Sprite? outline, Vector2 at, Vector2 size, TextMeshProUGUI? like, float fontSize, Action act)
        {
            RectTransform root = Box(parent, name, at, size);
            Tap tap = root.gameObject.AddComponent<Tap>();
            tap.act = act;
            tap.fill = root.gameObject.AddComponent<Image>();
            tap.fill.sprite = middle;
            if (middle == null) tap.fill.color = UnityEngine.Color.clear;
            if (outline != null)
            {
                tap.edge = Box(root, "outline", Vector2.zero, size).gameObject.AddComponent<Image>();
                tap.edge.sprite = outline;
                tap.edge.raycastTarget = false;
            }
            if (like != null)
            {
                RectTransform spot = Box(root, "text", new Vector2(0f, size.y * 0.02f), size);
                tap.words = spot.gameObject.AddComponent<TextMeshProUGUI>();
                tap.words.font = like.font;
                tap.words.fontSharedMaterial = like.fontSharedMaterial;
                tap.words.fontStyle = like.fontStyle;
                tap.words.characterSpacing = like.characterSpacing;
                tap.words.fontSize = fontSize;
                tap.words.alignment = TextAlignmentOptions.Center;
                tap.words.enableWordWrapping = false;
                tap.words.raycastTarget = false;
            }
            return tap;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var made = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)made.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return rect;
        }

        internal void Picture(Image like)
        {
            icon = Box(transform, "picture", new Vector2(0f, -3f), ((RectTransform)like.transform).rect.size * (((RectTransform)transform).sizeDelta.x / 264f)).gameObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.material = like.material;
        }

        internal void Show(bool shown)
        {
            if (gameObject.activeSelf == shown) return;
            gameObject.SetActive(shown);
            over = false;
            size = 0.6f; // pops in
            transform.localScale = Vector3.one * size;
        }

        internal void Color(Color middle, Color outline, Color text)
        {
            if (fill != null && fill.sprite != null) fill.color = UnityEngine.Color.Lerp(middle, UnityEngine.Color.white, over ? 0.3f : 0f);
            if (edge != null) edge.color = outline;
            if (words != null) words.color = text;
        }

        private void Update()
        {
            hop = Mathf.MoveTowards(hop, 0f, Time.unscaledDeltaTime * 5f);
            size = Mathf.Lerp(size, over || Marked ? 1.08f : 1f, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * (size + Mathf.Sin(hop * Mathf.PI) * 0.12f);
        }

        public void OnPointerClick(PointerEventData eventData) { hop = 1f; act(); }
        public void OnPointerEnter(PointerEventData eventData) => over = true;
        public void OnPointerExit(PointerEventData eventData) => over = false;
    }
}
