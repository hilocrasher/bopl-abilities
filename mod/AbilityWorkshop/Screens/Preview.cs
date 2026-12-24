using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// A little scene that shows what the parts do: how big, how fast, how many, and what happens to you. It's a
    /// drawing, not the real thing, so it stays the same for every ability of one kind.
    /// </summary>
    internal static class Preview
    {
        private enum Kind { Shot, Dash, Strike, Around }

        private const float Long = 3f;

        private static readonly HashSet<string> dashes = new HashSet<string> { "Dash", "Roll", "Rock", "Drill", "Batons", "Teleport", "Grappling hook" };
        private static readonly HashSet<string> strikes = new HashSet<string> { "Mjolnir", "Meteor", "Hulk Smash" };
        private static readonly HashSet<string> arounds = new HashSet<string> { "Gust", "Time stop", "Push", "Revival", "Invisibility", "Sling Ring", "Spike", "Platform", "Engine" };

        private static Build? build;
        private static Image? me, other;
        private static readonly List<(RectTransform shot, RectTransform boom, int lane, float after)> flying = new List<(RectTransform, RectTransform, int, float)>();
        private static float wide, high, size, speed, floor, began;
        private static string shown = "";
        private static Kind kind;

        internal static void Paint(Transform parent, float x, float y, float w, float h, Player player, Build now, Sprite icon)
        {
            build = now;
            wide = w;
            high = h;
            floor = h - 58f;
            size = 1f;
            speed = 1f;
            foreach (PartInfo part in now.Parts.Select(PartInfo.Of)) { size *= (float)part.Size; speed *= (float)part.Speed; }
            kind = dashes.Contains(now.Ability) ? Kind.Dash : strikes.Contains(now.Ability) ? Kind.Strike : arounds.Contains(now.Ability) ? Kind.Around : Kind.Shot;
            string state = now.Ability + string.Join(",", now.Parts);
            if (state != shown) { shown = state; began = Time.unscaledTime; }

            Image sky = Draw.Box(parent, x, y, w, h, 28f, new Color32(0x5F, 0xB6, 0xF8, 0xFF));
            Transform area = sky.transform;
            // The ground keeps the round corners of the picture, the grass lies straight across it.
            Color earth = new Color32(0x73, 0x5B, 0x4C, 0xFF);
            Draw.Box(area, 0f, floor - 30f, w, h - floor + 30f, 28f, earth);
            Draw.Box(area, 0f, floor, w, h - floor - 28f, 1f, earth);
            Draw.Box(area, 0f, floor - 31f, w, 24f, 1f, new Color32(0x5F, 0xB6, 0xF8, 0xFF));
            Draw.Box(area, 0f, floor - 8f, w, 24f, 6f, new Color32(0x8F, 0xE6, 0x11, 0xFF));
            me = Slimes.Show(area, 0f, 0f, 104f, player);
            Player? enemy = PlayerHandler.Get().PlayerList().FirstOrDefault(p => p.Id != player.Id && p.Team != player.Team) ?? PlayerHandler.Get().PlayerList().FirstOrDefault(p => p.Id != player.Id);
            other = Slimes.Show(area, 0f, 0f, 104f, enemy ?? player, false);
            flying.Clear();
            foreach (float after in now.Has(Part.Echo) ? new[] { 0f, 1f } : new[] { 0f })
                foreach (int lane in now.Has(Part.Twin) ? new[] { -1, 1 } : new[] { 0 })
                {
                    float wideBoom = (kind == Kind.Around ? 130f : 120f) * size, wideShot = 62f * size;
                    Image boom = Draw.Box(area, 0f, 0f, wideBoom, wideBoom, wideBoom / 2f, Draw.Ink);
                    Draw.Box(boom.transform, 5f, 5f, wideBoom - 10f, wideBoom - 10f, wideBoom / 2f, Look.Colors[now.Color]);
                    Image shot = Draw.Box(area, 0f, 0f, wideShot, wideShot, wideShot / 2f, Draw.Ink);
                    Draw.Box(shot.transform, 4f, 4f, wideShot - 8f, wideShot - 8f, wideShot / 2f, Look.Colors[now.Color]);
                    Draw.Picture(shot.transform, wideShot * 0.14f, wideShot * 0.14f, wideShot * 0.72f, wideShot * 0.72f, icon);
                    flying.Add((shot.rectTransform, boom.rectTransform, lane, after));
                }
            Tick();
        }

        private static void Put(RectTransform what, float x, float y, float scale = 1f)
        {
            what.anchoredPosition = new Vector2(x, -y);
            what.localScale = Vector3.one * scale;
        }

        internal static void Tick()
        {
            if (me == null || other == null || build == null) return;
            float t = (Time.unscaledTime - began) % Long, home = wide * 0.2f, target = wide * 0.82f, body = floor - 40f;
            float took = kind == Kind.Around ? 0.1f : kind == Kind.Strike ? 0.45f : 0.75f / speed, go = 0.35f;

            // You
            float mine = home, up = 0f;
            float since = t - go;
            float reach = 0.8f * size; // how far a dash gets on the way to the other one
            if (kind == Kind.Dash && since > 0f && t < Long - 0.4f) mine = Mathf.Lerp(home, home + (target - home) * Mathf.Min(reach, 1f), Mathf.Clamp01(since / took));
            if (build.Has(Part.Kick) && since > 0f && kind != Kind.Dash) mine = home - wide * 0.13f * Mathf.Sin(Mathf.Clamp01(since / 0.9f) * Mathf.PI);
            if (build.Has(Part.Float) && since > 0f) up = 74f * Mathf.Sin(Mathf.Clamp01(since / 2.2f) * Mathf.PI);
            Put(me.rectTransform, mine, body - up);
            float seen = build.Has(Part.Ghost) && since > 0f && since < 1.7f ? 0.12f : 1f;
            me.canvasRenderer.SetAlpha(seen);

            // What you hit
            bool struck = false;
            foreach (var (shot, boom, lane, after) in flying)
            {
                float s = since - after, x, y;
                float slant = lane * 26f;
                bool flies = s > 0f && s < took;
                switch (kind)
                {
                    case Kind.Strike: x = target + lane * 46f; y = Mathf.Lerp(50f, body, Mathf.Clamp01(s / took)); break;
                    case Kind.Around: x = home + lane * 60f; y = body - up; break;
                    case Kind.Dash: x = mine; y = body; break;
                    default: x = Mathf.Lerp(home + 50f, target, Mathf.Clamp01(s / took)); y = body - 6f + slant * Mathf.Clamp01(s / took); break;
                }
                bool drawn = flies && (kind == Kind.Shot || kind == Kind.Strike);
                if (shot.gameObject.activeSelf != drawn) shot.gameObject.SetActive(drawn);
                if (drawn) Put(shot, x, y);
                float b = s - took;
                bool bang = b > 0f && b < 0.45f && (kind != Kind.Dash || reach > 0.7f);
                if (boom.gameObject.activeSelf != bang) boom.gameObject.SetActive(bang);
                if (bang) Put(boom, x, y, Mathf.Sin(Mathf.Clamp01(b / 0.45f) * Mathf.PI) * 0.5f + 0.5f);
                struck |= bang;
            }
            Put(other.rectTransform, target + (struck && kind != Kind.Around ? Mathf.Sin(Time.unscaledTime * 60f) * 5f : 0f), body);
        }
    }
}
