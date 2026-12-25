using UnityEngine;

namespace AbilityWorkshop
{
    /// <summary>Colors and small shapes that several parts of the mod draw with.</summary>
    internal static class Look
    {
        /// <summary>The colors an owner can give an ability: orange, red, yellow, green, white.</summary>
        internal static readonly Color[] Colors =
        {
            new Color32(0xFF, 0x9A, 0x2E, 0xFF), new Color32(0xF0, 0x50, 0x3C, 0xFF), new Color32(0xFF, 0xE1, 0x4D, 0xFF), new Color32(0x5F, 0xD0, 0x6A, 0xFF), new Color32(0xFF, 0xFF, 0xFF, 0xFF),
        };

        private static Sprite? ring, dot;
        private static Material? plain;

        /// <summary>For lines without a picture.</summary>
        internal static Material Plain => plain != null ? plain : plain = new Material(Shader.Find("Sprites/Default"));

        /// <summary>One unit wide.</summary>
        internal static Sprite Ring => ring != null ? ring : ring = Disc(128, 0.8f);
        internal static Sprite Dot => dot != null ? dot : dot = Disc(64, 0f);

        private static Sprite Disc(int size, float hole)
        {
            var pixels = new Color32[size * size];
            float r = size / 2f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float away = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
                    float inside = Mathf.Min(r - away, hole > 0f ? away - hole * r : 1e6f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(inside + 0.5f)));
                }
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            picture.SetPixels32(pixels);
            picture.Apply(true, true);
            return Sprite.Create(picture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
        }
    }
}
