using System.Collections.Generic;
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

        /// <summary>A white disc with a black outline, or a ring if it has a hole. Sizes go from 0 (middle) to 1 (rim).</summary>
        internal static Sprite Disc(int size, float hole, float outline)
        {
            var pixels = new Color32[size * size];
            float r = size / 2f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float away = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
                    float inside = Mathf.Min(r - away, hole > 0f ? away - hole * r : 1e6f), alpha = Mathf.Clamp01(inside + 0.5f), white = Mathf.Clamp01(inside - outline * r + 0.5f);
                    byte light = (byte)(255 * white);
                    pixels[y * size + x] = new Color32(light, light, light, (byte)(255 * alpha));
                }
            return Make(pixels, size, size);
        }

        private static readonly Dictionary<(Sprite, Material), Sprite> small = new Dictionary<(Sprite, Material), Sprite>();

        /// <summary>A copy of a big picture for small places, already in its colors. Shrunk by halves, so every pixel counts and nothing gets jagged.</summary>
        internal static Sprite Small(Sprite from, Material colors, int size)
        {
            if (small.TryGetValue((from, colors), out Sprite known) && known != null) return known;
            Rect part = from.textureRect;
            Texture2D sheet = from.texture;
            RenderTexture now = RenderTexture.GetTemporary(size * 8, size * 8, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(sheet, now, new Vector2(part.width / sheet.width, part.height / sheet.height), new Vector2(part.x / sheet.width, part.y / sheet.height));
            RenderTexture before = RenderTexture.active;
            RenderTexture painted = RenderTexture.GetTemporary(now.width, now.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture.active = painted;
            GL.Clear(false, true, Color.clear);
            Graphics.Blit(now, painted, colors);
            RenderTexture.ReleaseTemporary(now);
            now = painted;
            while (now.width > size)
            {
                RenderTexture half = RenderTexture.GetTemporary(now.width / 2, now.height / 2, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(now, half);
                RenderTexture.ReleaseTemporary(now);
                now = half;
            }
            RenderTexture.active = now;
            var made = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = from.name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            made.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
            made.Apply(true, true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(now);
            Sprite copy = Sprite.Create(made, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            copy.name = from.name;
            return small[(from, colors)] = copy;
        }

        /// <summary>A card with round corners that can take any size: its middle and its outline.</summary>
        internal static void Card(int size, float outline, out Sprite fill, out Sprite border)
        {
            Capsule(size, size, outline, out Sprite middle, out Sprite ring);
            Sprite Stretch(Sprite s) => Sprite.Create(s.texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * (size / 2f - 2f));
            fill = Stretch(middle);
            border = Stretch(ring);
        }

        /// <summary>A little slime: its body in white, so it can take any color, and the outline with the face on top.</summary>
        internal static void Slime(int size, bool asleep, out Sprite body, out Sprite face)
        {
            var under = new Color32[size * size];
            var over = new Color32[size * size];
            float Dome(float x, float y) // how deep inside the body, in halves of its size
            {
                float up = y + 0.5f, wide = 0.9f, high = up > 0f ? 1.24f : 0.4f;
                float round = Mathf.Pow(Mathf.Pow(Mathf.Abs(x) / wide, 2.5f) + Mathf.Pow(Mathf.Abs(up) / high, up > 0f ? 2.1f : 2.6f), 1f / 2.4f);
                return (1f - round) * 0.82f;
            }
            float Spot(float x, float y, float atX, float atY, float w, float h) => (1f - new Vector2((x - atX) / w, (y - atY) / h).magnitude) * Mathf.Min(w, h);
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f, sharp = size / 2f;
                    float deep = Dome(x, y), inside = Mathf.Clamp01(deep * sharp + 0.5f), line = 1f - Mathf.Clamp01((deep - 0.1f) * sharp + 0.5f);
                    float shine = 0.82f + 0.18f * Mathf.Clamp01(Spot(x, y, -0.36f, 0.38f, 0.2f, 0.13f) * sharp + 0.5f), low = y < -0.55f ? 0.88f : 1f;
                    byte lit = (byte)(255 * Mathf.Min(shine, 1f) * low);
                    under[j * size + i] = new Color32(lit, lit, lit, (byte)(255 * Mathf.Clamp01((deep - 0.04f) * sharp + 0.5f)));
                    float dark = inside * line, white = 0f;
                    foreach (float side in new[] { -0.04f, 0.46f })
                    {
                        if (asleep)
                        {
                            float arc = 0.045f - Mathf.Abs(new Vector2((x - side) * 1f, (y + 0.02f) * 1.25f).magnitude - 0.15f);
                            if (y < -0.03f) dark = Mathf.Max(dark, Mathf.Clamp01(arc * sharp + 0.5f));
                            continue;
                        }
                        dark = Mathf.Max(dark, Mathf.Clamp01(Spot(x, y, side, -0.02f, 0.235f, 0.3f) * sharp + 0.5f));
                        float eye = Mathf.Clamp01(Spot(x, y, side, -0.02f, 0.165f, 0.23f) * sharp + 0.5f), pupil = Mathf.Clamp01(Spot(x, y, side + 0.05f, -0.04f, 0.085f, 0.13f) * sharp + 0.5f);
                        white = Mathf.Max(white, eye * (1f - pupil));
                    }
                    byte tone = (byte)(255 * white);
                    over[j * size + i] = new Color32((byte)Mathf.Max(tone, 22), (byte)Mathf.Max(tone, 28), (byte)Mathf.Max(tone, 44), (byte)(255 * Mathf.Max(dark, white)));
                }
            body = Make(under, size, size);
            face = Make(over, size, size);
        }

        /// <summary>A gear in white: eight round teeth and a hole in the middle.</summary>
        internal static Sprite Gear(int size)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var at = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float tooth = Mathf.Clamp01(Mathf.Cos(Mathf.Atan2(at.y, at.x) * 8f) * 2.4f + 0.5f), rim = Mathf.Lerp(0.7f, 0.95f, tooth);
                    float inside = Mathf.Min(rim - at.magnitude, at.magnitude - 0.3f) * size / 2f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(inside + 0.5f)));
                }
            return Make(pixels, size, size);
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
