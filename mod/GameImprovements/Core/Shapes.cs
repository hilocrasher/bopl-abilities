using UnityEngine;

namespace GameImprovements.Core
{
    /// <summary>Draws the few round shapes the new buttons need, in white so they can take any color.</summary>
    internal static class Shapes
    {
        /// <summary>A capsule: the filled middle and the thick outline around it, as two sprites of the same size.</summary>
        internal static void Capsule(int width, int height, float outline, out Sprite fill, out Sprite border)
        {
            var inner = new Color32[width * height];
            var ring = new Color32[width * height];
            float r = height / 2f - 1f;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - width / 2f) - (width / 2f - 1f - r)), dy = y + 0.5f - height / 2f;
                    float away = Mathf.Sqrt(dx * dx + dy * dy);
                    float inside = Mathf.Clamp01(r - away + 0.5f), middle = Mathf.Clamp01(r - outline - away + 0.5f);
                    inner[y * width + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(r - outline / 2f - away + 0.5f)));
                    ring[y * width + x] = new Color32(255, 255, 255, (byte)(255 * inside * (1f - middle)));
                }
            fill = Make(inner, width, height);
            border = Make(ring, width, height);
        }

        internal static Sprite Make(Color32[] pixels, int width, int height)
        {
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            picture.SetPixels32(pixels);
            picture.Apply(true, true);
            return Sprite.Create(picture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
