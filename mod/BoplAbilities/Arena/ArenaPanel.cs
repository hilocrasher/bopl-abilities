using System;
using System.Collections.Generic;
using System.Linq;
using BoplFixedMath;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BoplAbilities.Arena
{
    /// <summary>
    /// The arena's panel. The game only uses Unity's new input system, which doesn't send clicks to
    /// OnGUI, so OnGUI just draws and Update checks which button the mouse is over.
    /// </summary>
    internal sealed class ArenaPanel : MonoBehaviour
    {
        private const float Width = 330f, Pad = 14f, Row = 32f, Gap = 6f, DesignHeight = 900f;
        private const string MoveDummy = "Move dummy";
        private static readonly Color Back = new Color32(0x1B, 0x1F, 0x3B, 0xF2), Off = new Color32(0x34, 0x3A, 0x63, 0xFF),
            On = new Color32(0xF7, 0x8C, 0x2E, 0xFF), Hover = new Color32(0x47, 0x50, 0x86, 0xFF);

        private static bool open, overPanel;
        private static string? placing;

        private readonly List<(Rect area, Action click)> buttons = new List<(Rect, Action)>();
        private Texture2D rounded = null!;
        private GUIStyle box = null!, text = null!, heading = null!;
        private Rect panel;
        private float y, shownHeight = 400f;

        /// <summary>True while the mouse belongs to the panel instead of the slime.</summary>
        internal static bool TakesClicks => open && (overPanel || placing != null);

        private void Update()
        {
            if (!TestArena.InMatch) { open = false; placing = null; return; }
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys != null && keys.tKey.wasPressedThisFrame) { open = !open; placing = null; }
            if (!open || mouse == null) return;

            Vector2 pointer = Pointer(mouse);
            overPanel = panel.Contains(pointer);
            if (mouse.rightButton.wasPressedThisFrame) placing = null;
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (overPanel)
            {
                foreach (var (area, click) in buttons.ToArray())
                    if (area.Contains(pointer)) { click(); return; }
            }
            else if (placing != null)
            {
                Vec2 at = (Vec2)(Vector2)Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
                string what = placing;
                TestArena.Do(() => Put(what, at));
            }
        }

        private static void Put(string what, Vec2 at)
        {
            if (what != MoveDummy) Spawner.Place(what, at);
            else if (Dummy.Player != null) Slimes.Respawn(Dummy.Player, at);
        }

        private static float Zoom => Screen.height / DesignHeight;

        private static Vector2 Pointer(Mouse mouse)
        {
            Vector2 at = mouse.position.ReadValue();
            return new Vector2(at.x, Screen.height - at.y) / Zoom;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !TestArena.InMatch) return;
            PrepareStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Zoom, Zoom, 1f));
            buttons.Clear();
            if (!open)
            {
                Fill(new Rect(12f, 12f, 176f, 34f), Back);
                GUI.Label(new Rect(12f, 12f, 176f, 34f), "T: test arena", text);
                return;
            }

            panel = new Rect(12f, 12f, Width, shownHeight);
            Fill(panel, Back);
            y = panel.y + Pad;

            Heading(placing == null ? "Place" : $"Click to place: {placing}");
            Grid(3, Spawner.Things.Select(t => (t.name, placing == t.name, (Action)(() => Pick(t.name)))).ToArray());
            Grid(1, ("Clear everything", false, () => TestArena.Do(Spawner.ClearAll)));

            Player? dummy = Dummy.Player;
            if (dummy != null)
            {
                Heading("Dummy");
                AbilityRow(dummy, 0);
                Grid(2, ("Use it at me", false, Dummy.UseAbility), ("Hold it", Dummy.Holding, () => Dummy.Holding = !Dummy.Holding),
                    (MoveDummy, placing == MoveDummy, () => Pick(MoveDummy)), ("On my team", Dummy.Friendly, () => TestArena.Do(Dummy.SwitchTeam)));
            }

            Player? me = TestArena.Me;
            if (me != null)
            {
                Heading("Me");
                for (int i = 0; i < me.Abilities.Count; i++) AbilityRow(me, i);
            }

            Heading("Rules");
            Grid(1, ("Freeze round timer", TestArena.FreezeTimer, () => TestArena.FreezeTimer = !TestArena.FreezeTimer),
                ("No cooldowns", TestArena.NoCooldowns, () => TestArena.NoCooldowns = !TestArena.NoCooldowns),
                ("Come back after dying", TestArena.ComeBack, () => TestArena.ComeBack = !TestArena.ComeBack));
            shownHeight = y - panel.y + Pad - Gap;
        }

        private static void Pick(string name) => placing = placing == name ? null : name;

        private void AbilityRow(Player player, int slot)
        {
            List<NamedSprite> all = SteamManager.instance.abilityIcons.sprites;
            int now = all.FindIndex(s => s.sprite == player.AbilityIcons[slot]);
            float x = panel.x + Pad, wide = Width - 2f * Pad;
            Button(new Rect(x, y, Row, Row), "<", false, () => Step(-1));
            GUI.Label(new Rect(x + Row, y, wide - 2f * Row, Row), now >= 0 ? all[now].name : "?", text);
            Button(new Rect(x + wide - Row, y, Row, Row), ">", false, () => Step(1));
            y += Row + Gap;

            // Entry 0 is the empty slot and 1 is Random, so skip both.
            void Step(int by)
            {
                int count = all.Count - 2;
                NamedSprite next = all[2 + ((now - 2 + by) % count + count) % count];
                TestArena.Do(() =>
                {
                    if (Dummy.Is(player)) Dummy.ChangeAbility(next);
                    else Slimes.ChangeAbility(player, slot, next);
                });
            }
        }

        private void Heading(string title)
        {
            GUI.Label(new Rect(panel.x + Pad, y, Width - 2f * Pad, 24f), title, heading);
            y += 28f;
        }

        private void Grid(int columns, params (string label, bool on, Action click)[] items)
        {
            float wide = (Width - 2f * Pad - Gap * (columns - 1)) / columns;
            for (int i = 0; i < items.Length; i++)
            {
                if (i > 0 && i % columns == 0) y += Row + Gap;
                Button(new Rect(panel.x + Pad + i % columns * (wide + Gap), y, wide, Row), items[i].label, items[i].on, items[i].click);
            }
            y += Row + Gap;
        }

        private void Button(Rect area, string label, bool on, Action click)
        {
            bool hover = Mouse.current != null && area.Contains(Pointer(Mouse.current));
            Fill(area, on ? On : hover ? Hover : Off);
            GUI.Label(area, label, text);
            buttons.Add((area, click));
        }

        private void Fill(Rect area, Color color)
        {
            GUI.backgroundColor = color;
            box.Draw(area, GUIContent.none, false, false, false, false);
            GUI.backgroundColor = Color.white;
        }

        private void PrepareStyles()
        {
            if (rounded != null) return;
            const int size = 32;
            const float radius = 9f;
            rounded = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
            for (int i = 0; i < size * size; i++)
            {
                float dx = Mathf.Max(0f, radius - Mathf.Min(i % size + 0.5f, size - i % size - 0.5f));
                float dy = Mathf.Max(0f, radius - Mathf.Min(i / size + 0.5f, size - i / size - 0.5f));
                rounded.SetPixel(i % size, i / size, new Color(1f, 1f, 1f, Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy))));
            }
            rounded.Apply();
            box = new GUIStyle { normal = { background = rounded }, border = new RectOffset(10, 10, 10, 10) };
            text = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            heading = new GUIStyle(text) { alignment = TextAnchor.MiddleLeft, fontSize = 16, normal = { textColor = new Color32(0xFF, 0xD1, 0x8A, 0xFF) } };
        }
    }
}
