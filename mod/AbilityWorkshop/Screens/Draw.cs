using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// Boxes, words and pictures for the shop, in the game's own letters. Positions count from the top left corner of
    /// the parent, on a screen that is 1920 wide and 1080 high.
    /// </summary>
    internal static class Draw
    {
        internal static readonly Color Ink = Hex(0x16203A), Deep = Hex(0x0B4C9C), Blue = Hex(0x1479E0), Navy = Hex(0x16407E), Pale = Hex(0xCFE4FA), White = Color.white,
            Chosen = Hex(0x8DF0FF), Orange = Hex(0xFF9A2E), Gold = Hex(0xFFC83D), Brown = Hex(0xB36A00), Warn = Hex(0xA02C10), Halo = Hex(0xFFE14D), Better = Hex(0x35A853), Worse = Hex(0xE2603C), Same = Hex(0x6AA9DD), Clear = new Color(0f, 0f, 0f, 0f);

        private const int Corner = 63;
        private static Sprite? box;
        private static readonly Dictionary<Part, Sprite> icons = new Dictionary<Part, Sprite>();
        private static TMP_FontAsset? font;

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        internal static RectTransform At(Transform parent, string name, float x, float y, float wide, float high)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer }.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(wide, high);
            rect.anchoredPosition = new Vector2(x + wide / 2f, -y - high / 2f);
            return rect;
        }

        internal static Image Box(Transform parent, float x, float y, float wide, float high, float round, Color color)
        {
            Image image = At(parent, "box", x, y, wide, high).gameObject.AddComponent<Image>();
            image.sprite = box != null ? box : box = Shape((px, py) => 1f - Vector2.Distance(new Vector2(px, py), Vector2.one * 64f) + Corner, 128, new Vector4(Corner, Corner, Corner, Corner));
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Corner / Mathf.Max(0.5f, Mathf.Min(round, high / 2f, wide / 2f));
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Sprite? rim;

        /// <summary>Only the edge of a round box, 7 thick with corners of 32. It lies on top and hides the hard edge of a mask.</summary>
        internal static Image Rim(Transform parent, float x, float y, float wide, float high, Color color)
        {
            const float Thick = 7f / 32f * Corner;
            Image image = At(parent, "rim", x, y, wide, high).gameObject.AddComponent<Image>();
            float Out(float px, float py) => Vector2.Distance(new Vector2(px, py), Vector2.one * 64f) - Corner;
            image.sprite = rim != null ? rim : rim = Shape((px, py) => Mathf.Min(1f - Out(px, py), Out(px, py) + Thick), 128, new Vector4(Corner, Corner, Corner, Corner));
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
            image.pixelsPerUnitMultiplier = Corner / 32f;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A filled box with a thick edge.</summary>
        internal static Image Framed(Transform parent, float x, float y, float wide, float high, float round, Color fill, Color edge, float thick = 5f)
        {
            Image outside = Box(parent, x, y, wide, high, round, edge);
            return Box(outside.transform, thick, thick, wide - 2f * thick, high - 2f * thick, round - thick, fill);
        }

        internal static TextMeshProUGUI Words(Transform parent, float x, float y, float wide, float high, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left, bool wrap = false)
        {
            TextMeshProUGUI words = At(parent, "words", x, y, wide, high).gameObject.AddComponent<TextMeshProUGUI>();
            if (Font() is { } letters) words.font = letters;
            words.enableWordWrapping = wrap;
            if (!wrap) words.overflowMode = TextOverflowModes.Truncate; // 24 times W doesn't fit at any size
            words.enableAutoSizing = true; // only ever smaller, so long names stay inside
            words.fontSizeMax = size;
            words.fontSizeMin = size * 0.5f;
            words.lineSpacing = -14f;
            words.alignment = align;
            words.color = color;
            words.raycastTarget = false;
            words.richText = false;
            words.text = text.ToLower();
            return words;
        }

        internal static Image Picture(Transform parent, float x, float y, float wide, float high, Sprite? sprite, Material? material = null)
        {
            Image image = At(parent, "picture", x, y, wide, high).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (material != null) image.material = material;
            if (sprite == null) image.enabled = false;
            return image;
        }

        internal static void Coins(Transform parent, float x, float y, float size, int amount, Color color)
        {
            Image rim = Box(parent, x, y, size, size, size / 2f, Ink);
            Image gold = Box(rim.transform, size * 0.08f, size * 0.08f, size * 0.84f, size * 0.84f, size / 2f, Gold);
            Image ring = Box(gold.transform, size * 0.2f, size * 0.2f, size * 0.44f, size * 0.44f, size / 2f, Brown);
            Box(ring.transform, size * 0.07f, size * 0.07f, size * 0.3f, size * 0.3f, size / 2f, Gold);
            Words(parent, x + size * 1.25f, y, size * 3f, size, amount.ToString(), size * 0.95f, color);
        }

        /// <summary>The game's own letters, without an outline.</summary>
        internal static TMP_FontAsset? Font()
        {
            if (font != null) return font;
            TMP_FontAsset[] all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Where(f => f.name.StartsWith("en_se_de_fr_it_es")).ToArray();
            return font = all.FirstOrDefault(f => !f.name.ToLower().Contains("stroke")) ?? all.FirstOrDefault();
        }

        internal static Sprite Icon(Part part)
        {
            if (icons.TryGetValue(part, out Sprite known) && known != null) return known;
            List<Vector2[]> lines = Lines[part].Split('|').Select(l => l.Trim().Split(' ').Select(p => new Vector2(float.Parse(p.Split(',')[0]) / 10f, float.Parse(p.Split(',')[1]) / 10f)).ToArray()).ToList();
            const float Scale = 96f / 24f, Half = 1.4f;
            return icons[part] = Shape((px, py) =>
            {
                var at = new Vector2(px / Scale, 24f - py / Scale);
                float near = 99f;
                foreach (Vector2[] line in lines) for (int i = 1; i < line.Length; i++) near = Mathf.Min(near, Away(at, line[i - 1], line[i]));
                return (Half - near) * Scale + 0.5f;
            }, 96, Vector4.zero);
        }

        private static float Away(Vector2 at, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            float t = along.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(at - a, along) / along.sqrMagnitude);
            return Vector2.Distance(at, a + along * t);
        }

        private static Sprite Shape(System.Func<float, float, float> inside, int size, Vector4 border)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(inside(x + 0.5f, y + 0.5f))));
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            picture.SetPixels32(pixels);
            picture.Apply(true, true);
            return Sprite.Create(picture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>Drawn as thick lines on a 240 x 240 sheet.</summary>
        private static readonly Dictionary<Part, string> Lines = new Dictionary<Part, string>
        {
            [Part.Quick] = "120,30 100,32 81,39 64,50 50,64 39,81 32,100 30,120 32,140 39,159 50,176 64,190 81,201 100,208 120,210 140,208 159,201 176,190 190,176 201,159 208,140 210,120 208,100 201,81 190,64 176,50 159,39 140,32 120,30 | 120,70 120,120 150,150",
            [Part.Big] = "90,30 30,30 30,90 | 150,210 210,210 210,150 | 30,30 100,100 | 210,210 140,140",
            [Part.Fast] = "40,60 110,120 40,180 | 120,60 190,120 120,180",
            [Part.Twin] = "70,80 61,81 53,84 45,89 39,95 34,103 31,111 30,120 31,129 34,137 39,145 45,151 53,156 61,159 70,160 79,159 87,156 95,151 101,145 106,137 109,129 110,120 109,111 106,103 101,95 95,89 87,84 79,81 70,80 | 170,80 161,81 153,84 145,89 139,95 134,103 131,111 130,120 131,129 134,137 139,145 145,151 153,156 161,159 170,160 179,159 187,156 195,151 201,145 206,137 209,129 210,120 209,111 206,103 201,95 195,89 187,84 179,81 170,80",
            [Part.Echo] = "50,120 50,120 | 90,80 94,85 97,90 100,96 102,102 104,108 105,114 105,120 105,126 104,132 102,138 100,144 97,150 94,155 90,160 | 140,50 146,59 152,68 157,78 160,88 163,98 165,109 165,120 165,131 163,142 160,152 157,162 152,172 146,181 140,190",
            [Part.Kick] = "200,120 50,120 | 110,60 50,120 110,180",
            [Part.Ghost] = "50,210 50,110 52,94 57,80 65,66 76,55 90,47 104,42 120,40 136,42 150,47 164,55 175,66 183,80 188,94 190,110 190,210 160,190 140,210 120,190 100,210 80,190 50,210 | 100,110 100,110 | 140,110 140,110",
            [Part.Float] = "30,110 32,90 39,71 50,54 64,40 81,29 100,22 120,20 140,22 159,29 176,40 190,54 201,71 208,90 210,110 30,110 | 30,110 120,210 210,110 | 120,110 120,210",
            [Part.Combo] = "60,95 60,60 180,60 180,100 | 150,75 180,105 210,75 | 180,145 180,180 60,180 60,140 | 30,165 60,135 90,165",
            [Part.Seeker] = "120,58 139,61 156,70 170,84 179,101 182,120 179,139 170,156 156,170 139,179 120,182 101,179 84,170 70,156 61,139 58,120 61,101 70,84 84,70 101,61 120,58 | 120,25 120,85 | 120,155 120,215 | 25,120 85,120 | 155,120 215,120",
            [Part.Boom] = "120,28 140,72 185,55 168,100 212,120 168,140 185,185 140,168 120,212 100,168 55,185 72,140 28,120 72,100 55,55 100,72 120,28",
            [Part.Hop] = "120,165 120,40 | 70,90 120,40 170,90 | 60,210 180,210",
            [Part.Rush] = "30,65 95,65 | 15,120 75,120 | 30,175 95,175 | 110,120 215,120 | 165,70 215,120 165,170",
            [Part.Guard] = "120,28 195,58 195,122 180,162 120,212 60,162 45,122 45,58 120,28",
            [Part.Shock] = "120,120 120,120 | 120,75 120,28 | 120,165 120,212 | 75,120 28,120 | 165,120 212,120 | 88,88 55,55 | 152,88 185,55 | 88,152 55,185 | 152,152 185,185",
            [Part.Tiny] = "100,42 100,100 42,100 | 140,198 140,140 198,140 | 100,100 35,35 | 140,140 205,205",
        };
    }
}
