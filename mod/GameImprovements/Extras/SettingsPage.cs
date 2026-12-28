using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using GameImprovements.Mouse;
using GameImprovements.Online;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static GameImprovements.Core.Paper;

namespace GameImprovements.Extras
{
    /// <summary>
    /// The mod's switches inside the game: behind the gear in the menus, and in the exit menu during a match. Everything
    /// here is only about this computer, so friends can have it their own way.
    /// </summary>
    internal static class SettingsPage
    {
        private const int Rows = 7;

        /// <summary>One line: a switch, or something that goes up and down.</summary>
        internal sealed class Item
        {
            internal string Name = "", About = "";
            internal Func<string> Value = () => "";
            internal Func<bool> On = () => true, Here = () => true;
            internal Action<int> Step = _ => { };
            internal bool Range;
        }

        private sealed class Row { internal GameObject Whole = null!; internal TextMeshProUGUI Name = null!, Value = null!; internal Image Back = null!; internal Tap Switch = null!, Less = null!, More = null!; }

        private static readonly List<(string name, List<Item> items)> tabs = new List<(string, List<Item>)>();
        private static readonly List<Row> rows = new List<Row>();
        private static readonly List<Tap> heads = new List<Tap>();
        private static GameObject? canvas, gears;
        private static Tap close = null!, gear = null!, inMatch = null!;
        private static TextMeshProUGUI title = null!, about = null!;
        private static ExitGameMenu? menu;
        private static int tab, at, openedAt, closedAt = -10;
        private static bool keys;
        private static string scene = "";

        internal static bool IsOpen { get; private set; }
        internal static bool Busy => IsOpen || Time.frameCount <= closedAt + 1;

        internal static Item Switch(string name, Func<bool> read, Action<bool> write, string about, Func<bool>? here = null) => new Item
        {
            Name = name, About = about, Value = () => read() ? "on" : "off", On = read, Step = _ => write(!read()), Here = here ?? (() => true),
        };

        internal static Item Range(string name, Func<float> read, Action<float> write, float most, float step, string about) => new Item
        {
            Name = name, About = about, Range = true, Value = () => read() <= 0.001f ? "off" : Mathf.RoundToInt(read() * 100f) + "%", On = () => read() > 0.001f,
            Step = way => write(Mathf.Clamp(Mathf.Round(read() / step + way) * step, 0f, most)),
        };

        internal static void Add(string to, Item item)
        {
            if (tabs.FindIndex(t => t.name == to) is var i && i < 0) { i = tabs.Count; tabs.Add((to, new List<Item>())); }
            tabs[i].items.Add(item);
        }

        internal static void Install(Harmony harmony)
        {
            Options.List();
            harmony.PatchAll(typeof(MenuOpened));
            Stage.Every("settings page", Tick);
        }

        [HarmonyPatch(typeof(ExitGameMenu), "Open")]
        private static class MenuOpened { private static void Postfix(ExitGameMenu __instance) => menu = __instance; }

        internal static bool ExitMenu => menu != null && menu.canvas != null && menu.canvas.activeInHierarchy;
        private static bool Allowed => Invites.InMenus || ExitMenu;

        internal static void Open()
        {
            if (Front.Busy || !Allowed) return;
            Build();
            IsOpen = true;
            openedAt = Time.frameCount;
            scene = SceneManager.GetActiveScene().name;
            at = 0;
            keys = false;
            AudioManager.Get()?.Play("navigateMenu2");
        }

        internal static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closedAt = Time.frameCount;
            AudioManager.Get()?.Play("return");
        }

        internal static void Turn(int to)
        {
            tab = (to + tabs.Count) % tabs.Count;
            at = 0;
            AudioManager.Get()?.Play("navigateMenu");
        }

        private static List<Item> Now => tabs[tab].items.Where(i => i.Here()).ToList();

        private static void Tick()
        {
            if (IsOpen && (!Allowed || SceneManager.GetActiveScene().name != scene)) Close();
            bool menus = Invites.InMenus && !Front.Busy && !GameLobby.isPlayingAReplay, match = ExitMenu && !Front.Busy;
            if (menus || match)
            {
                if (gears == null) BuildGears();
                if (menus ? Press.Pad(p => p.leftStickButton) : Press.Pad(p => p.buttonNorth)) { Open(); return; }
            }
            if (gears != null)
            {
                gears.SetActive(menus || match);
                gear.Show(menus);
                ((RectTransform)gear.transform.parent).anchoredPosition = new Vector2(84f, SceneManager.GetActiveScene().name == "MainMenu" ? 196f : 84f); // the game has a button of its own down there
                inMatch.Show(match);
                gear.Color(Sky, Deep, Deep);
                inMatch.Color(Pale, Deep, Deep);
            }
            if (canvas == null) return;
            canvas.SetActive(IsOpen);
            if (!IsOpen) return;
            if (Time.frameCount > openedAt + 1) Keys();
            if (IsOpen) Draw();
        }

        private static void Keys()
        {
            if (Press.Back) { Close(); return; }
            if (Press.Next || Press.Before) { Turn(tab + (Press.Next ? 1 : -1)); return; }
            List<Item> items = Now;
            if (items.Count == 0) return;
            int step = (Press.Down ? 1 : 0) - (Press.Up ? 1 : 0), side = (Press.Right ? 1 : 0) - (Press.Left ? 1 : 0);
            bool ok = Press.Ok;
            if (step == 0 && side == 0 && !ok) return;
            if (!keys) { keys = true; if (!ok && side == 0) return; }
            at = Mathf.Clamp(at, 0, items.Count - 1);
            if (step != 0) { at = (at + step + items.Count) % items.Count; AudioManager.Get()?.Play("navigateMenu"); }
            else Change(items[at], side == 0 ? 1 : side);
        }

        internal static void Change(Item item, int way)
        {
            item.Step(way);
            AudioManager.Get()?.Play("navigateMenu");
        }

        private static void Draw()
        {
            close.Color(Pale, Deep, Deep);
            for (int i = 0; i < heads.Count; i++) heads[i].Color(i == tab ? Sun : Pale, Deep, i == tab ? Color.white : Deep);
            List<Item> items = Now;
            at = Mathf.Clamp(at, 0, Mathf.Max(0, items.Count - 1));
            for (int i = 0; i < Rows; i++)
            {
                Row row = rows[i];
                bool used = i < items.Count;
                if (row.Whole.activeSelf != used) row.Whole.SetActive(used);
                if (!used) continue;
                Item item = items[i];
                bool mine = i == at;
                row.Name.text = item.Name;
                row.Back.color = mine ? new Color(1f, 1f, 1f, 0.42f) : new Color(1f, 1f, 1f, 0f);
                row.Switch.Show(!item.Range);
                row.Less.Show(item.Range);
                row.More.Show(item.Range);
                row.Value.text = item.Range ? item.Value() : "";
                bool on = item.On();
                row.Switch.Text = item.Value();
                row.Switch.Color(on ? Sun : Pale, Deep, on ? Color.white : Deep);
                row.Switch.Marked = mine && keys;
                row.Less.Color(Pale, Deep, Deep);
                row.More.Color(Pale, Deep, Deep);
            }
            about.text = items.Count == 0 ? "" : items[at].About;
        }

        private static Item? Of(int row) => Now is var items && row < items.Count ? items[row] : null;

        private static void BuildGears()
        {
            gears = Page("bopl gears", 30000);
            UnityEngine.Object.DontDestroyOnLoad(gears);
            Shapes.Capsule(384, 128, 15f, out Sprite pill, out Sprite pillEdge);
            Shapes.Capsule(128, 128, 15f, out Sprite dot, out Sprite dotEdge);
            TextMeshProUGUI like = Words(gears.transform, "", Vector2.zero, Vector2.zero, 40f, TextAlignmentOptions.Center);
            var corner = (RectTransform)Put(gears.transform, "corner", Vector2.zero, Vector2.zero).transform;
            corner.anchorMin = corner.anchorMax = new Vector2(0f, 0f);
            corner.anchoredPosition = new Vector2(84f, 84f);
            gear = Tap.Make(corner, "settings", dot, dotEdge, Vector2.zero, new Vector2(92f, 92f), null, 0f, Open);
            Image wheel = Plate(gear.transform, "wheel", Vector2.zero, new Vector2(60f, 60f), Shapes.Gear(128), Deep);
            wheel.type = Image.Type.Simple;
            wheel.raycastTarget = false;
            var low = (RectTransform)Put(gears.transform, "low", Vector2.zero, Vector2.zero).transform;
            low.anchorMin = low.anchorMax = new Vector2(0.5f, 0f);
            low.anchoredPosition = new Vector2(0f, 150f);
            inMatch = Tap.Make(low, "match settings", pill, pillEdge, Vector2.zero, new Vector2(270f, 88f), like, 42f, Open);
            inMatch.Text = "settings";
        }

        private static void Build()
        {
            if (canvas != null) return;
            canvas = Page("bopl settings", 31000);
            UnityEngine.Object.DontDestroyOnLoad(canvas);
            Shapes.Capsule(384, 128, 15f, out Sprite pill, out Sprite pillEdge);
            Shapes.Capsule(128, 128, 15f, out Sprite dot, out Sprite dotEdge);
            Shapes.Card(160, 10f, out Sprite panel, out Sprite panelEdge);
            Shapes.Card(86, 7f, out Sprite box, out _);
            Transform top = canvas.transform;
            Plate(top, "shade", Vector2.zero, new Vector2(6000f, 3000f), null, new Color(0f, 0.08f, 0.2f, 0.5f)).gameObject.AddComponent<Outside>();
            Plate(top, "panel", Vector2.zero, new Vector2(1000f, 940f), panel, Sky);
            Plate(top, "edge", Vector2.zero, new Vector2(1000f, 940f), panelEdge, Deep).raycastTarget = false;
            title = Words(top, "settings", new Vector2(0f, 400f), new Vector2(560f, 90f), 62f, TextAlignmentOptions.Center);
            close = Tap.Make(top, "close", dot, dotEdge, new Vector2(425f, 400f), new Vector2(76f, 76f), title, 46f, Close);
            close.Text = "x";
            float wide = 900f / tabs.Count;
            for (int i = 0; i < tabs.Count; i++)
            {
                int mine = i;
                heads.Add(Tap.Make(top, "tab " + tabs[i].name, pill, pillEdge, new Vector2(-450f + wide * (i + 0.5f), 308f), new Vector2(wide - 14f, 72f), title, 34f, () => Turn(mine)));
                heads[i].Text = tabs[i].name;
            }
            for (int i = 0; i < Rows; i++)
            {
                int mine = i;
                var row = new Row { Whole = Put(top, "row " + i, new Vector2(0f, 218f - i * 86f), Vector2.zero) };
                row.Back = Plate(row.Whole.transform, "mark", Vector2.zero, new Vector2(916f, 82f), box, Color.clear);
                row.Back.gameObject.AddComponent<Over>().Act = () => { if (!keys || Input.GetAxisRaw("Mouse X") != 0f) { at = mine; keys = false; } };
                row.Name = Words(row.Whole.transform, "", new Vector2(-155f, 0f), new Vector2(560f, 60f), 42f, TextAlignmentOptions.Left);
                row.Value = Words(row.Whole.transform, "", new Vector2(330f, 0f), new Vector2(130f, 60f), 38f, TextAlignmentOptions.Center);
                row.Switch = Tap.Make(row.Whole.transform, "switch", pill, pillEdge, new Vector2(330f, 0f), new Vector2(196f, 70f), title, 38f, () => { at = mine; if (Of(mine) is { } item) Change(item, 1); });
                row.Less = Tap.Make(row.Whole.transform, "less", dot, dotEdge, new Vector2(230f, 0f), new Vector2(62f, 62f), title, 44f, () => { at = mine; if (Of(mine) is { } item) Change(item, -1); });
                row.Less.Text = "-";
                row.More = Tap.Make(row.Whole.transform, "more", dot, dotEdge, new Vector2(428f, 0f), new Vector2(62f, 62f), title, 44f, () => { at = mine; if (Of(mine) is { } item) Change(item, 1); });
                row.More.Text = "+";
                rows.Add(row);
            }
            about = Words(top, "", new Vector2(0f, -410f), new Vector2(900f, 60f), 29f, TextAlignmentOptions.Center);
        }

        private sealed class Outside : MonoBehaviour, IPointerClickHandler { public void OnPointerClick(PointerEventData eventData) => Close(); }
        private sealed class Over : MonoBehaviour, IPointerEnterHandler { internal Action Act = () => { }; public void OnPointerEnter(PointerEventData eventData) => Act(); }
    }
}
