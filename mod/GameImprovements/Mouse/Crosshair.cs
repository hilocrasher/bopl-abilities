using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Mouse
{
    /// <summary>A crosshair in the slime's color: as the real cursor in the Cursor style, drawn by the game in the Stick style.</summary>
    internal static class Crosshair
    {
        private const int Size = 32;
        private static Texture2D? cursor;
        private static SpriteRenderer? drawn;
        private static Color color = Color.white;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Recolor));
            Stage.Every("crosshair", Tick);
            Options.Changed += (section, key) => { if (section == "Mouse" && key is "Enabled" or "Crosshair" && !GameSession.inMenus && CursorUpdater.selfRef != null) CursorUpdater.selfRef.SetCursor(color); };
        }

        /// <summary>The game calls this with the slime's color at the start of a level, and with its own color in the menus.</summary>
        [HarmonyPatch(typeof(CursorUpdater), nameof(CursorUpdater.SetCursor))]
        private static class Recolor
        {
            private static void Postfix(CursorUpdater __instance, Color CursorColor)
            {
                if (GameSession.inMenus || CursorColor == __instance.defaultCursorColor) return;
                color = CursorColor;
                if (!Options.Mouse || !Options.Crosshair) return;
                if (cursor == null) cursor = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "crosshair", filterMode = FilterMode.Bilinear };
                cursor.SetPixels32(Paint(Size, color));
                cursor.Apply(false, false);
                Cursor.SetCursor(cursor, new Vector2(Size / 2f, Size / 2f), CursorMode.Auto);
            }
        }

        /// <summary>A ring with a dot in the middle, thick black outline and all.</summary>
        private static Color32[] Paint(int size, Color fill)
        {
            var pixels = new Color32[size * size];
            float unit = size / 32f;
            Color bright = Color.Lerp(fill, Color.white, 0.35f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / unit;
                    float ring = Mathf.Abs(r - 11f), dot = r;
                    float black = Mathf.Max(Mathf.Clamp01((4.2f - ring) * unit + 0.5f), Mathf.Clamp01((4.4f - dot) * unit + 0.5f));
                    float inner = Mathf.Max(Mathf.Clamp01((2f - ring) * unit + 0.5f), Mathf.Clamp01((2.3f - dot) * unit + 0.5f));
                    Color c = Color.Lerp(Color.black, bright, inner);
                    c.a = black;
                    pixels[y * size + x] = c;
                }
            return pixels;
        }

        private static void Tick()
        {
            bool stick = Options.Mouse && Options.Crosshair && Options.Style.Value == AimStyle.Stick && Pointer.Playing && !GameSessionHandler.GameIsPaused;
            if (!stick) { if (drawn != null) drawn.enabled = false; return; }
            if (drawn == null)
            {
                var made = new GameObject("crosshair");
                Object.DontDestroyOnLoad(made);
                drawn = made.AddComponent<SpriteRenderer>();
                drawn.sprite = Shapes.Make(Paint(128, Color.white), 128, 128);
                drawn.sortingOrder = 31500;
            }
            drawn.enabled = true;
            drawn.color = Color.Lerp(color, Color.white, 0.35f);
            drawn.transform.position = Pointer.At;
            drawn.transform.localScale = Vector3.one * (Camera.main == null ? 1f : Camera.main.orthographicSize / 13f);
        }
    }
}
