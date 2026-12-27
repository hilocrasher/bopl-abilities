using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BoplAbilities.Core
{
    /// <summary>
    /// The game's ability picker, split into sections. One section shows at a time, with bigger pictures and a line about
    /// what the ability does. Random comes first in every one of them. The game's own list keeps its order.
    /// </summary>
    internal sealed class Picker : MonoBehaviour
    {
        private const int Columns = 3;
        private const float Across = 212f, Down = 206f, FirstRow = 452f, IconSize = 178f;

        private static readonly AccessTools.FieldRef<AbilityGrid, AbilityGridEntry[]> Entries = AccessTools.FieldRefAccess<AbilityGrid, AbilityGridEntry[]>("grid");
        private static readonly AccessTools.FieldRef<AbilityGrid, bool> ByKeys = AccessTools.FieldRefAccess<AbilityGrid, bool>("usesKeyboardAndMouse");
        private static readonly AccessTools.FieldRef<AbilityGrid, Gamepad?> Pad = AccessTools.FieldRefAccess<AbilityGrid, Gamepad?>("gamepad");

        /// <summary>
        /// The Ability Workshop fills this in, if it's there: it draws a small moving picture of an ability in a place of
        /// 772 by 356 and gives back what to call every frame.
        /// </summary>
        internal static Func<RectTransform, AbilityGrid, string, Action?>? Film;

        private RectTransform screen = null!;
        private Action? playing;
        private float marked;
        private bool filmed;
        private AbilityGrid grid = null!;
        private AbilityGridEntry[] entries = null!;
        /// <summary>Places in the grid, section by section. Random leads each of them.</summary>
        private List<int>[] pages = null!;
        private readonly List<(RectTransform place, Image disc, Image sign)> tabs = new List<(RectTransform, Image, Image)>();
        private TextMeshProUGUI title = null!, about = null!, hint = null!;
        private float[] grown = null!;
        private int page, shown = -1;
        private float turned;

        internal int Page => page;

        /// <summary>The one that's marked, which is the same number the game uses.</summary>
        private int Marked { get => grid.SelectedIcon; set => grid.SelectedIcon = value; }

        private void Build(AbilityGrid of)
        {
            grid = of;
            entries = Entries(of);
            grown = new float[entries.Length];
            pages = Enum.GetValues(typeof(Section)).Cast<Section>().Select(section => Enumerable.Range(0, entries.Length)
                .Where(i => NameOf(i) == "Random" || Sections.Of(NameOf(i)) == section).OrderBy(i => NameOf(i) == "Random" ? 0 : 1).ToList()).ToArray();

            for (int i = 0; i < pages.Length; i++) AddTab(i);
            title = Words("section", 0f, 612f, 640f, 90f, 66f, TextAlignmentOptions.Center);
            about = Words("about", 0f, -505f, 600f, 250f, 54f, TextAlignmentOptions.Top);
            hint = Words("keys", 0f, -830f, 560f, 60f, 40f, TextAlignmentOptions.Center);
            screen = (RectTransform)new GameObject("film", typeof(RectTransform)) { layer = gameObject.layer }.transform;
            screen.SetParent(transform, worldPositionStays: false);
            screen.sizeDelta = new Vector2(772f, 356f);
            screen.localScale = Vector3.one * 0.86f;
            screen.anchoredPosition = new Vector2(0f, -462f);
            grid.selectionCircle.SetAsLastSibling();
            Arrange(); // closed pickers wait right above the screen, and all abilities in one long list would hang down into it
        }

        private string NameOf(int entry) => grid.abilityIcons.sprites[entry + 1].name;

        private void AddTab(int number)
        {
            var thing = new GameObject("section " + (Section)number, typeof(RectTransform), typeof(Image), typeof(Tab)) { layer = gameObject.layer };
            var place = (RectTransform)thing.transform;
            place.SetParent(transform, worldPositionStays: false);
            place.sizeDelta = new Vector2(92f, 92f);
            place.anchoredPosition = new Vector2((number - (pages.Length - 1) * 0.5f) * 98f, 762f);
            var disc = thing.GetComponent<Image>();
            disc.sprite = Artwork.Dot;
            Tab tab = thing.GetComponent<Tab>();
            tab.Pressed = () => { if (ByKeys(grid)) Turn(number - page, keepRow: false); };
            var sign = new GameObject("sign", typeof(RectTransform), typeof(Image)) { layer = gameObject.layer }.GetComponent<Image>();
            sign.rectTransform.SetParent(place, worldPositionStays: false);
            sign.rectTransform.sizeDelta = new Vector2(66f, 66f);
            sign.sprite = Artwork.SectionSigns[number];
            sign.raycastTarget = false;
            tabs.Add((place, disc, sign));
        }

        private TextMeshProUGUI Words(string name, float x, float y, float wide, float high, float size, TextAlignmentOptions align)
        {
            var words = new GameObject(name, typeof(RectTransform)) { layer = gameObject.layer }.AddComponent<TextMeshProUGUI>();
            words.rectTransform.SetParent(transform, worldPositionStays: false);
            words.rectTransform.anchoredPosition = new Vector2(x, y);
            words.rectTransform.sizeDelta = new Vector2(wide, high);
            words.font = grid.text.font;
            words.color = grid.text.color;
            words.fontSizeMax = size;
            words.fontSizeMin = size * 0.6f;
            words.enableAutoSizing = true;
            words.alignment = align;
            words.raycastTarget = false;
            return words;
        }

        /// <summary>When the picker opens: straight to the section of what the player has now.</summary>
        private void Open()
        {
            int at = Marked < 0 || Marked >= entries.Length ? 0 : Marked;
            Marked = at;
            if (!pages[page].Contains(at)) page = Array.FindIndex(pages, p => p.Contains(at));
            for (int i = 0; i < grown.Length; i++) grown[i] = 0f;
            shown = -1;
            turned = 0f;
            Clear();
            Arrange();
        }

        private void Turn(int by, bool keepRow)
        {
            if (by == 0) return;
            List<int> old = pages[page];
            int row = Mathf.Max(0, old.IndexOf(Marked)) / Columns;
            page = ((page + by) % pages.Length + pages.Length) % pages.Length;
            List<int> now = pages[page];
            // Walking over the edge goes on in the same row. A press on a section starts at its first own ability.
            Marked = keepRow ? now[Mathf.Clamp(row * Columns + (by > 0 ? 0 : Columns - 1), 0, now.Count - 1)] : now[Mathf.Min(1, now.Count - 1)];
            turned = 0f;
            AudioManager.Get().Play("navigateMenu2");
            Arrange();
        }

        /// <summary>Puts the pictures of this section in their places and hides all the others.</summary>
        private void Arrange()
        {
            List<int> now = pages[page];
            for (int i = 0; i < entries.Length; i++)
            {
                int spot = now.IndexOf(i);
                entries[i].gameObject.SetActive(spot >= 0);
                if (spot < 0) continue;
                entries[i].rectTrans.anchoredPosition = new Vector2((spot % Columns - (Columns - 1) / 2f) * Across, FirstRow - spot / Columns * Down);
                if (grown[i] <= 0f) grown[i] = 0.72f;
            }
        }

        private void Walk(int right, int down)
        {
            List<int> now = pages[page];
            int at = Mathf.Max(0, now.IndexOf(Marked)), column = at % Columns, row = at / Columns, rows = (now.Count + Columns - 1) / Columns;
            if (right != 0)
            {
                int to = column + right;
                if (to < 0 || to >= Columns || row * Columns + to >= now.Count) { Turn(right, keepRow: true); return; }
                Marked = now[row * Columns + to];
            }
            else
            {
                row = (row + down + rows) % rows;
                if (row * Columns + column >= now.Count) row = down > 0 ? 0 : row - 1;
                Marked = now[row * Columns + column];
            }
            AudioManager.Get().Play("navigateMenu");
        }

        private void Tick()
        {
            Gamepad? pad = Pad(grid);
            bool keys = ByKeys(grid);
            if (keys && Keyboard.current is { } board)
            {
                if (board.qKey.wasPressedThisFrame) Turn(-1, false);
                else if (board.eKey.wasPressedThisFrame || board.tabKey.wasPressedThisFrame) Turn(1, false);
                else if (board.dKey.wasPressedThisFrame || board.rightArrowKey.wasPressedThisFrame) Walk(1, 0);
                else if (board.aKey.wasPressedThisFrame || board.leftArrowKey.wasPressedThisFrame) Walk(-1, 0);
                else if (board.wKey.wasPressedThisFrame || board.upArrowKey.wasPressedThisFrame) Walk(0, -1);
                else if (board.sKey.wasPressedThisFrame || board.downArrowKey.wasPressedThisFrame) Walk(0, 1);
                else if (Mouse.current is { } mouse && Mathf.Abs(mouse.scroll.ReadValue().y) > 1f && turned > 0.18f) Turn(mouse.scroll.ReadValue().y > 0f ? -1 : 1, false);
            }
            else if (!keys && pad != null)
            {
                if (pad.leftShoulder.wasPressedThisFrame) Turn(-1, false);
                else if (pad.rightShoulder.wasPressedThisFrame) Turn(1, false);
                else if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) Walk(1, 0);
                else if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) Walk(-1, 0);
                else if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) Walk(0, -1);
                else if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) Walk(0, 1);
            }
            Show(keys);
        }

        private void Clear()
        {
            playing = null;
            filmed = false;
            marked = 0f;
            for (int i = screen.childCount - 1; i >= 0; i--) Destroy(screen.GetChild(i).gameObject);
        }

        /// <summary>The film starts when somebody stays on an ability for a moment.</summary>
        private void Play(string ability)
        {
            marked += Time.deltaTime;
            bool room = Film != null && ability != "Random";
            about.rectTransform.anchoredPosition = new Vector2(0f, room ? -724f : -505f);
            about.rectTransform.sizeDelta = new Vector2(600f, room ? 180f : 250f);
            hint.rectTransform.anchoredPosition = new Vector2(hint.rectTransform.anchoredPosition.x, room ? -876f : -830f);
            if (!room) return;
            try
            {
                if (!filmed && marked > 0.12f)
                {
                    filmed = true;
                    playing = Film!(screen, grid, ability);
                }
                playing?.Invoke();
            }
            catch (Exception e)
            {
                Film = null;
                Clear();
                Plugin.Log.LogWarning($"No moving pictures in the ability picker: {e}");
            }
        }

        private void Show(bool keys)
        {
            turned += Time.deltaTime;
            int at = Marked;
            Color tint = grid.borderImage.color, line = grid.text.color;
            if (shown != at || title.text == "")
            {
                shown = at;
                Clear();
                string name = NameOf(at);
                grid.text.text = LocalizedText.localizationTable.GetText(name.ToLower(), Settings.Get().Language);
                about.text = Sections.About(name).ToLower();
                title.text = Sections.NameOf((Section)page).ToLower();
            }
            title.text = Sections.NameOf((Section)page).ToLower();
            Play(NameOf(at));
            hint.text = keys ? "q and e change the section" : "lb and rb change the section";
            title.color = about.color = grid.text.color;
            hint.color = new Color(grid.text.color.r, grid.text.color.g, grid.text.color.b, 0.7f);

            for (int i = 0; i < tabs.Count; i++)
            {
                bool on = i == page;
                tabs[i].place.localScale = Vector3.one * Mathf.Lerp(tabs[i].place.localScale.x, on ? 1.14f : 0.86f, 1f - Mathf.Exp(-16f * Time.deltaTime));
                tabs[i].disc.color = on ? Sections.Colors[i] : new Color(line.r, line.g, line.b, 1f);
                tabs[i].sign.color = on ? Color.white : Sections.Colors[i];
            }
            foreach (int i in pages[page])
            {
                entries[i].SetColor(tint);
                grown[i] = Mathf.Lerp(grown[i], i == at ? 1.22f : 1f, 1f - Mathf.Exp(-18f * Time.deltaTime));
                RectTransform place = entries[i].rectTrans;
                place.localScale = new Vector3(IconSize / place.rect.width, IconSize / place.rect.height, 1f) * grown[i];
            }
            grid.selectionCircle.anchoredPosition = entries[at].rectTrans.anchoredPosition;
            grid.notAvailableInDemo.enabled = at > grid.abilityIcons_demo.sprites.Count - 2 && !SteamManager.instance.dlc.HasDLC();
        }

        /// <summary>A round button that the mouse can press.</summary>
        private sealed class Tab : MonoBehaviour, IPointerClickHandler
        {
            internal Action Pressed = () => { };
            public void OnPointerClick(PointerEventData eventData) => Pressed();
        }

        /// <summary>Left and right without opening the picker go through the abilities in the same order.</summary>
        [HarmonyPatch(typeof(SelectAbility), nameof(SelectAbility.Move))]
        internal static class Arrows
        {
            private static readonly AccessTools.FieldRef<SelectAbility, AnimateTransformUI> Circle = AccessTools.FieldRefAccess<SelectAbility, AnimateTransformUI>("animateCircle");

            private static bool Prefix(SelectAbility __instance, bool moveRight)
            {
                if (__instance.Skip || __instance.csb.menuState == CharSelectMenu.abilityGrid) return false;
                Circle(__instance).Animate();
                __instance.Select(Sections.Step(__instance.abilityIcons, __instance.SelectedIndex, moveRight ? 1 : -1));
                AudioManager.Get().Play("navigateMenu2");
                return false;
            }
        }

        /// <summary>If anything here goes wrong, the game's own picker carries on.</summary>
        [HarmonyPatch(typeof(AbilityGrid))]
        internal static class Instead
        {
            private static bool broken;

            private static bool Try(Action act)
            {
                if (broken) return false;
                try { act(); return true; }
                catch (Exception e) { broken = true; Plugin.Log.LogError($"The sections of the ability picker don't work: {e}"); return false; }
            }

            [HarmonyPatch("Awake"), HarmonyPostfix]
            private static void Made(AbilityGrid __instance) => Try(() => __instance.gameObject.AddComponent<Picker>().Build(__instance));

            [HarmonyPatch(nameof(AbilityGrid.Init)), HarmonyPostfix]
            private static void Opened(AbilityGrid __instance) { if (__instance.TryGetComponent(out Picker picker)) Try(picker.Open); }

            [HarmonyPatch("Update"), HarmonyPrefix]
            private static bool Runs(AbilityGrid __instance) => !(__instance.TryGetComponent(out Picker picker) && Try(picker.Tick));
        }
    }
}
