using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameImprovements.Online
{
    /// <summary>The list of friends and the card for an invite that came in. Works with mouse, keys and controller.</summary>
    internal static class FriendList
    {
        private const int Rows = 5;
        private static readonly Color Sky = new Color32(92, 184, 255, 255), Deep = new Color32(16, 74, 120, 255), Sun = new Color32(255, 146, 43, 255), Pale = new Color32(222, 243, 255, 255);

        private sealed class Row { internal GameObject Whole = null!; internal TextMeshProUGUI Name = null!, State = null!; internal Image Dot = null!; internal Tap Join = null!, Invite = null!; }

        private static GameObject? canvas;
        private static GameObject list = null!, card = null!;
        private static TextMeshProUGUI empty = null!, asks = null!;
        private static Tap close = null!, more = null!, yes = null!, no = null!;
        private static readonly List<Row> rows = new List<Row>();
        private static List<Mate> mates = new List<Mate>();
        private static float looked;
        private static int page, at, openedAt, closedAt = -10;
        private static bool keys, onJoin, menuOff;
        private static string scene = "";

        internal static bool IsOpen { get; private set; }
        /// <summary>The screen behind doesn't get keys while the list is open, nor the key that closes it.</summary>
        private static bool Busy => IsOpen || Time.frameCount <= closedAt + 1;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(NoSelecting));
            harmony.PatchAll(typeof(NoJoining));
            harmony.PatchAll(typeof(NoLeaving));
            Stage.Every("friend list", Tick);
        }

        internal static void Open()
        {
            if (Busy || !Invites.InMenus) return;
            Build();
            IsOpen = true;
            openedAt = Time.frameCount;
            scene = SceneManager.GetActiveScene().name;
            page = at = 0;
            keys = onJoin = false;
            looked = -100f;
            AudioManager.Get()?.Play("navigateMenu2");
        }

        internal static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closedAt = Time.frameCount;
        }

        private static Mate? At(int row) => page * Rows + row is var which && which < mates.Count ? mates[which] : (Mate?)null;

        private static void Tick()
        {
            if (IsOpen && (!Invites.InMenus || SceneManager.GetActiveScene().name != scene)) Close();
            if (Busy != menuOff)
            {
                menuOff = Busy;
                if (menuOff) MenuInputHandler.Disable(); else MenuInputHandler.Enable();
            }
            bool asked = Invites.Waiting != null && Invites.InMenus && !IsOpen;
            if (asked) Build();
            if (canvas == null) return;
            canvas.SetActive(IsOpen || asked);
            list.SetActive(IsOpen);
            card.SetActive(asked);
            if (asked)
            {
                asks.text = Invites.Waiting!.Value.Name + " wants to play!";
                yes.Color(Sun, Deep, Color.white);
                no.Color(Pale, Deep, Deep);
            }
            if (!IsOpen) return;
            if (Time.unscaledTime - looked > 1.5f)
            {
                looked = Time.unscaledTime;
                ulong asking = Invites.Waiting?.Id ?? 0;
                mates = Invites.Friends().OrderByDescending(m => m.Id == asking).ThenByDescending(m => m.Playing).ThenBy(m => m.Name, System.StringComparer.OrdinalIgnoreCase).ToList();
            }
            if (Time.frameCount > openedAt + 1) Keys();
            if (IsOpen) Draw();
        }

        private static int Pages => Mathf.Max(1, (mates.Count + Rows - 1) / Rows);
        private static bool CanJoin(Mate m) => m.Room != 0 && m.Room != Invites.MyRoom() && !Invites.IsHere(m.Id);

        private static void Keys()
        {
            Keyboard k = Keyboard.current;
            bool Pad(System.Func<Gamepad, bool> what) => Gamepad.all.Any(what);
            if (k != null && k.escapeKey.wasPressedThisFrame || Pad(p => p.buttonEast.wasPressedThisFrame)) { AudioManager.Get()?.Play("return"); Close(); return; }
            int step = (k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) || Pad(p => p.dpad.down.wasPressedThisFrame || p.leftStick.down.wasPressedThisFrame) ? 1 : 0)
                - (k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) || Pad(p => p.dpad.up.wasPressedThisFrame || p.leftStick.up.wasPressedThisFrame) ? 1 : 0);
            bool side = k != null && (k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)
                || Pad(p => p.dpad.left.wasPressedThisFrame || p.dpad.right.wasPressedThisFrame || p.leftStick.left.wasPressedThisFrame || p.leftStick.right.wasPressedThisFrame);
            bool press = k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || Pad(p => p.buttonSouth.wasPressedThisFrame);
            if (mates.Count == 0 || step == 0 && !side && !press) return;
            if (!keys) { keys = true; at = page * Rows; if (!press) return; }
            else if (step != 0) { at = (at + step + mates.Count) % mates.Count; onJoin = false; }
            else if (side) onJoin = !onJoin;
            AudioManager.Get()?.Play("navigateMenu");
            at = Mathf.Min(at, mates.Count - 1);
            page = at / Rows;
            if (press) Do(mates[at], onJoin && CanJoin(mates[at]));
        }

        private static void Do(Mate mate, bool join)
        {
            if (Invites.IsHere(mate.Id)) return;
            if (join) Invites.Join(mate.Room, mate.Id); else Invites.Invite(mate.Id);
        }

        private static void Draw()
        {
            page = Mathf.Min(page, Pages - 1);
            for (int i = 0; i < Rows; i++)
            {
                Row row = rows[i];
                int which = page * Rows + i;
                row.Whole.SetActive(which < mates.Count);
                if (which >= mates.Count) continue;
                Mate mate = mates[which];
                bool here = Invites.IsHere(mate.Id), sent = Invites.JustSent(mate.Id), join = CanJoin(mate), marked = keys && at == which;
                row.Name.text = mate.Name;
                row.State.text = here ? "with you" : mate.Playing ? "in bopl" : "online";
                row.Dot.enabled = mate.Playing && !here;
                row.State.rectTransform.anchoredPosition = new Vector2(row.Dot.enabled ? -194f : -220f, -28f);
                row.Join.Show(join);
                row.Invite.Show(!here);
                row.Join.Marked = marked && onJoin && join;
                row.Invite.Marked = marked && !(onJoin && join);
                row.Invite.Text = sent ? "sent!" : "invite";
                row.Join.Color(row.Join.Marked ? Sun : Pale, Deep, row.Join.Marked ? Color.white : Deep);
                row.Invite.Color(row.Invite.Marked ? Sun : sent ? Sky : Pale, Deep, row.Invite.Marked ? Color.white : Deep);
            }
            empty.gameObject.SetActive(mates.Count == 0);
            more.Show(Pages > 1);
            more.Text = $"{page + 1}/{Pages}";
            more.Color(Pale, Deep, Deep);
            close.Color(Pale, Deep, Deep);
        }

        private static void Build()
        {
            if (canvas != null) return;
            rows.Clear();
            canvas = new GameObject("friends in bopl", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.SetActive(false); // until the first time it's filled in
            Object.DontDestroyOnLoad(canvas);
            Canvas surface = canvas.GetComponent<Canvas>();
            surface.renderMode = RenderMode.ScreenSpaceOverlay;
            surface.sortingOrder = 31000;
            surface.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            Shapes.Capsule(384, 128, 15f, out Sprite pill, out Sprite pillEdge);
            Sprite spot = Shapes.Disc(64, 0f, 0.24f);
            Shapes.Capsule(128, 128, 15f, out Sprite dot, out Sprite dotEdge);
            Shapes.Card(160, 10f, out Sprite panel, out Sprite panelEdge);

            list = new GameObject("list", typeof(RectTransform));
            list.transform.SetParent(canvas.transform, false);
            Image shade = Plate(list.transform, "shade", Vector2.zero, new Vector2(6000f, 3000f), null, new Color(0f, 0.08f, 0.2f, 0.5f));
            shade.gameObject.AddComponent<Outside>();
            Plate(list.transform, "panel", Vector2.zero, new Vector2(980f, 800f), panel, Sky);
            Plate(list.transform, "edge", Vector2.zero, new Vector2(980f, 800f), panelEdge, Deep).raycastTarget = false;
            TextMeshProUGUI title = Words(list.transform, "friends", new Vector2(0f, 325f), new Vector2(600f, 90f), 62f, TextAlignmentOptions.Center);
            close = Tap.Make(list.transform, "close", dot, dotEdge, new Vector2(415f, 325f), new Vector2(76f, 76f), title, 46f, () => { AudioManager.Get()?.Play("return"); Close(); });
            close.Text = "x";
            more = Tap.Make(list.transform, "more", pill, pillEdge, new Vector2(-385f, 325f), new Vector2(150f, 66f), title, 34f, () => { page = (page + 1) % Pages; at = page * Rows; AudioManager.Get()?.Play("navigateMenu"); });
            empty = Words(list.transform, "no friends online", new Vector2(0f, -30f), new Vector2(800f, 100f), 46f, TextAlignmentOptions.Center);
            for (int i = 0; i < Rows; i++)
            {
                int mine = i;
                var row = new Row { Whole = new GameObject("friend " + i, typeof(RectTransform)) };
                row.Whole.transform.SetParent(list.transform, false);
                ((RectTransform)row.Whole.transform).anchoredPosition = new Vector2(0f, 212f - i * 118f);
                row.Name = Words(row.Whole.transform, "", new Vector2(-220f, 16f), new Vector2(440f, 60f), 42f, TextAlignmentOptions.Left);
                row.State = Words(row.Whole.transform, "", new Vector2(-220f, -28f), new Vector2(440f, 40f), 27f, TextAlignmentOptions.Left);
                row.Dot = Plate(row.Whole.transform, "in bopl", new Vector2(-430f, -28f), new Vector2(20f, 20f), spot, Sun);
                row.Dot.type = Image.Type.Simple;
                row.Dot.raycastTarget = false;
                row.Join = Tap.Make(row.Whole.transform, "join", pill, pillEdge, new Vector2(110f, 0f), new Vector2(190f, 80f), title, 40f, () => { if (At(mine) is { } m) Do(m, true); });
                row.Join.Text = "join";
                row.Invite = Tap.Make(row.Whole.transform, "invite", pill, pillEdge, new Vector2(330f, 0f), new Vector2(220f, 80f), title, 40f, () => { if (At(mine) is { } m) Do(m, false); });
                rows.Add(row);
            }

            card = new GameObject("invite", typeof(RectTransform));
            card.transform.SetParent(canvas.transform, false);
            RectTransform place = (RectTransform)card.transform;
            place.anchorMin = place.anchorMax = new Vector2(0.5f, 0f);
            place.anchoredPosition = new Vector2(0f, 170f);
            Plate(card.transform, "panel", Vector2.zero, new Vector2(860f, 230f), panel, Sky);
            Plate(card.transform, "edge", Vector2.zero, new Vector2(860f, 230f), panelEdge, Deep).raycastTarget = false;
            asks = Words(card.transform, "", new Vector2(0f, 48f), new Vector2(780f, 70f), 44f, TextAlignmentOptions.Center);
            yes = Tap.Make(card.transform, "yes", pill, pillEdge, new Vector2(-130f, -42f), new Vector2(230f, 84f), title, 44f, () => { if (Invites.Waiting is { } w) Invites.Join(w.Room, w.Id); });
            yes.Text = "join";
            no = Tap.Make(card.transform, "no", pill, pillEdge, new Vector2(130f, -42f), new Vector2(230f, 84f), title, 44f, Invites.Refuse);
            no.Text = "no";
        }

        private static Image Plate(Transform parent, string name, Vector2 at, Vector2 size, Sprite? look, Color color)
        {
            Image made = Put(parent, name, at, size).AddComponent<Image>();
            made.sprite = look;
            if (look != null) made.type = Image.Type.Sliced;
            made.color = color;
            return made;
        }

        private static TextMeshProUGUI Words(Transform parent, string text, Vector2 at, Vector2 size, float big, TextAlignmentOptions side)
        {
            TextMeshProUGUI made = Put(parent, "words", at, size).AddComponent<TextMeshProUGUI>();
            if (Note.Plain() is { } font) made.font = font;
            made.text = text;
            made.richText = false; // names may hold anything
            made.enableWordWrapping = false;
            made.enableAutoSizing = true;
            made.fontSizeMin = big * 0.6f;
            made.fontSizeMax = made.fontSize = big;
            made.overflowMode = TextOverflowModes.Ellipsis;
            made.alignment = side;
            made.color = Deep;
            made.raycastTarget = false;
            return made;
        }

        private static GameObject Put(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var made = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)made.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return made;
        }

        /// <summary>A click next to the list closes it.</summary>
        private sealed class Outside : MonoBehaviour, IPointerClickHandler { public void OnPointerClick(PointerEventData eventData) => Close(); }

        [HarmonyPatch(typeof(CharacterSelectBox), "Update")]
        private static class NoSelecting { private static bool Prefix() => !Busy; }

        [HarmonyPatch(typeof(CharSelectClickToJoin), "LateUpdate")]
        private static class NoJoining { private static bool Prefix() => !Busy; }

        /// <summary>That screen has to keep running for the others in the lobby, it just mustn't hear Escape. It only listens while nobody uses the keyboard.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), "Update")]
        private static class NoLeaving
        {
            private static void Prefix(out bool? __state)
            {
                __state = Busy ? CharacterSelectBox.keyboardMouseIsOccupied : (bool?)null;
                if (Busy) CharacterSelectBox.keyboardMouseIsOccupied = true;
            }
            private static void Finalizer(bool? __state) { if (__state is { } before) CharacterSelectBox.keyboardMouseIsOccupied = before; }
        }
    }
}
