using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// Draws the little scene anew in every picture: what is drawn later lies on top. Places are in the game's own
    /// units, counted from the left and from the ground up.
    /// </summary>
    internal sealed class Pen
    {
        internal const float Unit = 28f;
        private readonly Transform area;
        private readonly float floor;
        private readonly List<Image> pool = new List<Image>();
        private int used;

        internal Pen(Transform area, float floor) { this.area = area; this.floor = floor; }

        /// <summary>How much closer it looks, and what is at the left edge then.</summary>
        internal float Zoom = 1f, Left;

        internal void Begin() => used = 0;
        internal void End() { for (int i = used; i < pool.Count; i++) if (pool[i].enabled) pool[i].enabled = false; }

        private Image Next(Sprite? sprite, float x, float y, float wide, float high, float turn, Color color, Vector2 pivot)
        {
            if (used == pool.Count)
            {
                Image made = Draw.At(area, "piece", 0f, 0f, 10f, 10f).gameObject.AddComponent<Image>();
                made.raycastTarget = false;
                pool.Add(made);
            }
            Image image = pool[used++];
            image.enabled = true;
            if (image.sprite != sprite) image.sprite = sprite;
            image.color = color;
            RectTransform rect = image.rectTransform;
            rect.pivot = pivot;
            rect.sizeDelta = new Vector2(Mathf.Abs(wide), Mathf.Abs(high)) * (Unit * Zoom);
            rect.anchoredPosition = new Vector2((x - Left) * Unit * Zoom, -(floor - y * Unit * Zoom));
            rect.localScale = new Vector3(wide < 0f ? -1f : 1f, high < 0f ? -1f : 1f, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, turn);
            return image;
        }

        /// <summary>A picture in its real size, times a scale. Below zero turns it round.</summary>
        internal void Put(Sprite? sprite, float x, float y, float scale = 1f, float turn = 0f, float alpha = 1f, Color? tint = null, bool left = false, float flat = 1f)
        {
            if (sprite == null || scale == 0f) return;
            Vector2 size = Props.SizeOf(sprite) * scale;
            Color color = tint ?? Color.white;
            color.a *= alpha;
            Next(sprite, x, y, left ? -size.x : size.x, size.y * flat, turn, color, new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height));
        }

        /// <summary>A picture with its own width and height, below zero turned round.</summary>
        internal void Stretch(Sprite? sprite, float x, float y, float wide, float high, float turn, Color tone)
        {
            if (sprite == null) return;
            Vector2 size = Props.SizeOf(sprite);
            Next(sprite, x, y, size.x * wide, size.y * high, turn, tone, new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height));
        }

        internal void Bar(float x, float y, float along, float thick, float turn, Color tone) => Next(null, x, y, along, thick, turn, tone, middle);

        /// <summary>A soft shaft of light from the ground to the top.</summary>
        internal void Glow(Sprite? sprite, float x, float wide, float high, float alpha) { if (sprite != null) Next(sprite, x, high * 0.5f - 0.3f, wide, high, 0f, new Color(1f, 1f, 1f, alpha), middle); }

        private static readonly Vector2 middle = new Vector2(0.5f, 0.5f);
        internal static readonly Color Ink = new Color(0.04f, 0.04f, 0.04f);

        /// <summary>A round thing with a black edge.</summary>
        internal void Ball(float x, float y, float r, Color fill, float edge = 0.13f)
        {
            if (edge > 0f) Next(Look.Dot, x, y, 2f * (r + edge), 2f * (r + edge), 0f, new Color(Ink.r, Ink.g, Ink.b, fill.a), middle);
            Next(Look.Dot, x, y, 2f * r, 2f * r, 0f, fill, middle);
        }

        internal void Ring(float x, float y, float r, Color color, float flat = 1f) => Next(Look.Ring, x, y, 2f * r, 2f * r * flat, 0f, color, middle);

        internal void Line(float ax, float ay, float bx, float by, float thick, Color color)
        {
            var way = new Vector2(bx - ax, by - ay);
            Next(null, (ax + bx) / 2f, (ay + by) / 2f, way.magnitude, thick, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, color, middle);
        }

        /// <summary>A flash of lightning that looks different every moment.</summary>
        internal void Lightning(float ax, float ay, float bx, float by, float thick = 0.35f)
        {
            const int Steps = 7;
            var points = new Vector2[Steps + 1];
            Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by), side = new Vector2(ay - by, bx - ax).normalized;
            int beat = (int)(Time.unscaledTime * 18f);
            for (int i = 0; i <= Steps; i++) points[i] = Vector2.Lerp(a, b, i / (float)Steps) + side * (i % Steps == 0 ? 0f : Mathf.Sin(beat * 7.3f + i * 4.1f) * 0.75f);
            for (int pass = 0; pass < 3; pass++)
            {
                Color color = pass == 0 ? Ink : pass == 1 ? new Color32(0x35, 0xD6, 0xFF, 255) : Color.white;
                float wide = pass == 0 ? thick + 0.26f : pass == 1 ? thick : thick * 0.45f;
                for (int i = 0; i < Steps; i++)
                {
                    Line(points[i].x, points[i].y, points[i + 1].x, points[i + 1].y, wide, color);
                    Next(Look.Dot, points[i].x, points[i].y, wide, wide, 0f, color, middle);
                }
            }
        }

        /// <summary>A cloud of smoke, drawn like the game's: a black edge around white bumps.</summary>
        internal void Smoke(float x, float y, float r, Color color)
        {
            if (r <= 0.05f) return;
            color.a = 1f; // the edges would show through each other
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 1.047f, far = i == 6 ? 0f : 0.62f * r, bump = r * (0.46f + 0.07f * Mathf.Sin(i * 2.4f + Time.unscaledTime * 3f));
                    Next(Look.Dot, x + Mathf.Cos(a) * far, y + Mathf.Sin(a) * far, 2f * bump + (pass == 0 ? 0.28f : 0f), 2f * bump + (pass == 0 ? 0.28f : 0f), 0f, pass == 0 ? new Color(Ink.r, Ink.g, Ink.b, color.a) : color, middle);
                }
        }
    }
}
