using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// A full screen of buttons for one player. Works with the mouse, the keyboard or that player's own controller,
    /// without touching the game's menus underneath.
    /// </summary>
    internal sealed class Board
    {
        internal sealed class Button
        {
            internal string Id = "";
            internal RectTransform Root = null!;
            internal Image Halo = null!;
            internal Action Act = () => { };
            internal bool Off;
        }

        private readonly GameObject home;
        private readonly List<Button> buttons = new List<Button>();
        private Vector2 mouseWas;
        private Vector2 stickWas;
        private float hop, grown = 1f, again;
        private string focus = "";

        internal RectTransform Root { get; private set; } = null!;
        internal Gamepad? Pad;
        internal bool Keys = true;
        /// <summary>Told right before a button does its thing.</summary>
        internal Action<string> Before = _ => { };

        internal Board(string name, int order)
        {
            home = new GameObject(name, typeof(RectTransform));
            UnityEngine.Object.DontDestroyOnLoad(home);
            Canvas canvas = home.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = home.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Clear();
        }

        internal bool Shown { get => home.activeSelf; set { if (home.activeSelf != value) home.SetActive(value); } }
        internal string Focus { get => focus; set => focus = value; }
        internal Button? Focused => buttons.FirstOrDefault(b => b.Id == focus);

        /// <summary>Starts a new drawing. The focus stays on the button with the same name.</summary>
        internal void Clear()
        {
            if (Root != null) UnityEngine.Object.Destroy(Root.gameObject);
            buttons.Clear();
            Root = (RectTransform)new GameObject("page", typeof(RectTransform)).transform;
            Root.SetParent(home.transform, false);
            Root.anchorMin = Root.anchorMax = new Vector2(0.5f, 0.5f);
            Root.sizeDelta = new Vector2(1920f, 1080f);
        }

        /// <summary>Covers everything, also at the sides of a wider screen.</summary>
        internal Image Backdrop(Color color)
        {
            Image image = new GameObject("backdrop", typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(Root, false);
            image.rectTransform.sizeDelta = new Vector2(6000f, 4000f);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal RectTransform Add(string id, Transform parent, float x, float y, float wide, float high, float round, Color fill, Color edge, Action act, bool off = false, float thick = 5f)
        {
            RectTransform root = Draw.At(parent, id, x, y, wide, high);
            Image halo = Draw.Box(root, -7f, -7f, wide + 14f, high + 14f, round + 7f, Draw.Halo);
            halo.enabled = false;
            if (off) halo.color = new Color(halo.color.r, halo.color.g, halo.color.b, 0.3f);
            if (edge.a > 0f) Draw.Framed(root, 0f, 0f, wide, high, round, fill, edge, thick);
            else if (fill.a > 0f) Draw.Box(root, 0f, 0f, wide, high, round, fill);
            buttons.Add(new Button { Id = id, Root = root, Halo = halo, Act = act, Off = off });
            return root;
        }

        internal RectTransform Add(string id, Transform parent, float x, float y, float wide, float high, string text, float size, Color fill, Action act, bool off = false)
        {
            RectTransform root = Add(id, parent, x, y, wide, high, high / 2f, off ? Draw.Clear : fill, off ? Draw.Clear : Draw.Ink, act, off);
            Draw.Words(root, high * 0.25f, 0f, wide - high * 0.5f, high, text, size, Draw.Ink, TextAlignmentOptions.Center);
            return root;
        }

        /// <summary>Looks at the devices. Returns true if the player wants to go back.</summary>
        internal bool Listen(bool typing)
        {
            if (!Shown) return false;
            Mouse mouse = Mouse.current;
            Button? pressed = null;
            if (mouse != null)
            {
                Vector2 at = mouse.position.ReadValue();
                bool click = mouse.leftButton.wasPressedThisFrame;
                if (click || (at - mouseWas).sqrMagnitude > 4f)
                {
                    mouseWas = at;
                    Button? under = buttons.LastOrDefault(b => RectTransformUtility.RectangleContainsScreenPoint(b.Root, at, null));
                    if (under != null && !under.Off) Go(under.Id);
                    else if (under == null && !Keys && Pad == null) focus = "";
                    if (click) pressed = under;
                }
            }
            bool back = false, press = false;
            Vector2 move = Vector2.zero;
            Keyboard keys = Keyboard.current;
            if (Keys && keys != null && !typing)
            {
                if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) move = Vector2.left;
                if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) move = Vector2.right;
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) move = Vector2.up;
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) move = Vector2.down;
                press = keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
                back = keys.escapeKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame;
            }
            if (Pad != null && Pad.added)
            {
                Vector2 stick = Pad.leftStick.ReadValue() + Pad.dpad.ReadValue();
                bool pushed = stick.magnitude > 0.6f, was = stickWas.magnitude > 0.6f;
                stickWas = stick;
                if (pushed && (!was || Time.unscaledTime > again))
                {
                    again = Time.unscaledTime + (was ? 0.14f : 0.35f);
                    move = Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2(Mathf.Sign(stick.x), 0f) : new Vector2(0f, Mathf.Sign(stick.y));
                }
                press |= Pad.buttonSouth.wasPressedThisFrame;
                back |= Pad.buttonEast.wasPressedThisFrame;
            }
            if (move != Vector2.zero) Step(move);
            if (press) pressed = Focused;
            if (pressed != null) Press(pressed);
            Glow();
            return back;
        }

        private void Press(Button button)
        {
            if (button.Off) { AudioManager.Get()?.Play("smallError"); return; }
            hop = 1f;
            Before(button.Id);
            button.Act();
        }

        internal void Press(string id) { if (buttons.FirstOrDefault(b => b.Id == id) is { } button) { Go(id); Press(button); } }
        internal IEnumerable<string> Ids => buttons.Select(b => b.Id);

        private void Go(string id)
        {
            if (focus == id) return;
            if (Focused is { } old) old.Root.localScale = Vector3.one;
            focus = id;
            grown = 1f;
            AudioManager.Get()?.Play("navigateMenu");
        }

        /// <summary>The nearest button in that direction, from edge to edge. Being off to the side counts more than being far.</summary>
        private void Step(Vector2 way)
        {
            Button? from = Focused;
            if (from == null) { if (buttons.FirstOrDefault(b => !b.Off) is { } first) Go(first.Id); return; }
            Vector2 middle = from.Root.position, mine = from.Root.rect.size / 2f * from.Root.lossyScale.x;
            Button? best = null;
            float least = float.MaxValue;
            foreach (Button one in buttons)
            {
                if (one == from || one.Off) continue;
                Vector2 to = (Vector2)one.Root.position - middle, half = one.Root.rect.size / 2f * one.Root.lossyScale.x;
                bool across = way.x != 0f;
                float along = Vector2.Dot(to, way), side = Mathf.Abs(to.x * way.y - to.y * way.x);
                if (along <= (across ? mine.x : mine.y) * 0.9f) continue;
                float gap = Mathf.Max(0f, along - (across ? mine.x + half.x : mine.y + half.y));
                float cost = gap + Mathf.Max(0f, side - (across ? mine.y + half.y : mine.x + half.x)) * 3f + side * 0.15f;
                if (cost < least) { least = cost; best = one; }
            }
            if (best != null) Go(best.Id);
        }

        private void Glow()
        {
            hop = Mathf.MoveTowards(hop, 0f, Time.unscaledDeltaTime * 5f);
            grown = Mathf.Lerp(grown, 1.035f, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            foreach (Button one in buttons)
            {
                bool on = one.Id == focus;
                if (one.Halo.enabled != on) one.Halo.enabled = on;
                one.Root.localScale = Vector3.one * (on ? grown - Mathf.Sin(hop * Mathf.PI) * 0.06f : 1f);
            }
        }
    }
}
