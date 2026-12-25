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

        private static readonly HashSet<string> dashes = new HashSet<string> { "Dash", "Roll", "Rock", "Drill", "Batons", "Teleport", "Grappling hook", "Phase" };
        private static readonly HashSet<string> strikes = new HashSet<string> { "Mjolnir", "Meteor", "Hulk Smash", "Storm Cloud", "Sky Beam", "Rocket Rain" };
        private static readonly HashSet<string> arounds = new HashSet<string> { "Gust", "Time stop", "Push", "Revival", "Invisibility", "Sling Ring", "Spike", "Platform", "Engine", "Rewind", "Decoy", "Force Dome", "Payback", "Upside Down", "Sentry" };

        private static Build? build;
        private static Image? me, other, bubble, gust, boom, mark;
        private static readonly List<RectTransform> waiting = new List<RectTransform>();
        private static readonly List<(RectTransform shot, RectTransform boom, int lane, float after)> flying = new List<(RectTransform, RectTransform, int, float)>();
        private static float wide, high, size, speed, floor, began;
        private static string shown = "";
        private static Kind kind;

        internal static void Paint(Transform parent, float x, float y, float w, float h, Player player, Build now, Sprite icon, Sprite[] others)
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
            waiting.Clear();
            Color mine = Look.Colors[now.Color];
            // A ring that runs outwards, and a small blast where you were. Both lie behind the shots.
            gust = now.Has(Part.Shock) ? Draw.Picture(area, 0f, 0f, 300f, 300f, Look.Ring) : null;
            mark = now.Has(Part.Boom) ? Draw.Picture(area, 0f, 0f, 60f, 60f, Look.Ring) : null;
            if (mark != null) mark.color = mine;
            boom = now.Has(Part.Boom) ? Draw.Box(area, 0f, 0f, 118f, 118f, 59f, Draw.Ink) : null;
            if (boom != null) Draw.Box(boom.transform, 5f, 5f, 108f, 108f, 54f, mine);
            bubble = now.Has(Part.Guard) ? Draw.Box(area, 0f, 0f, 140f, 140f, 70f, new Color(1f, 1f, 1f, 0.9f)) : null;
            if (bubble != null) Draw.Box(bubble.transform, 6f, 6f, 128f, 128f, 64f, Color.Lerp(mine, Color.white, 0.55f));
            if (bubble != null) me.transform.SetAsLastSibling();
            // Your other two, getting ready.
            if (now.Has(Part.Combo))
                for (int i = 0; i < others.Length; i++)
                {
                    RectTransform one = Draw.At(area, "other", 0f, 0f, 64f, 64f);
                    Slimes.Ability(one, 0f, 0f, 64f, others[i]);
                    waiting.Add(one);
                }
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
            if (build.Has(Part.Hop) && since > 0f && since < 1.1f) up += 118f * Mathf.Sin(since / 1.1f * Mathf.PI);
            float ran = since - 0.25f; // to and fro, faster than any slime
            if (build.Has(Part.Rush) && ran > 0f && ran < 1.9f) mine = Mathf.Clamp(mine + wide * 0.13f * Mathf.Sin(ran * 9.9f), 60f, wide - 60f);
            float small = build.Has(Part.Tiny) && since > 0f ? Mathf.Lerp(1f, 0.55f, Mathf.Min(since, 2f - since) * 10f) : 1f;
            Put(me.rectTransform, mine, body - up + (1f - small) * 40f, small);
            if (bubble != null)
            {
                float held = Mathf.Clamp01(Mathf.Min(since, 1.1f - since) * 9f);
                if (bubble.gameObject.activeSelf != held > 0f) bubble.gameObject.SetActive(held > 0f);
                Put(bubble.rectTransform, mine, body - up, held * (1f + 0.03f * Mathf.Sin(Time.unscaledTime * 18f)));
            }
            if (gust != null)
            {
                float blown = since / 0.45f;
                gust.color = new Color(1f, 1f, 1f, blown > 0f && blown < 1f ? 0.9f * (1f - blown * blown) : 0f);
                Put(gust.rectTransform, home, body, Mathf.Lerp(0.3f, 1.15f, blown));
            }
            if (boom != null && mark != null)
            {
                float left = since / 0.6f, bangs = since - 0.6f;
                mark.color = new Color(mark.color.r, mark.color.g, mark.color.b, left > 0f && left < 1f ? 1f : 0f);
                Put(mark.rectTransform, home, body, Mathf.Lerp(1.7f, 0.5f, left * left));
                bool now = bangs > 0f && bangs < 0.45f;
                if (boom.gameObject.activeSelf != now) boom.gameObject.SetActive(now);
                if (now) Put(boom.rectTransform, home, body, Mathf.Sin(bangs / 0.45f * Mathf.PI) * 0.5f + 0.5f);
            }
            for (int i = 0; i < waiting.Count; i++)
                Put(waiting[i], wide - 60f - (waiting.Count - 1 - i) * 78f, 52f - 10f * Mathf.Sin(Mathf.Clamp01((since - 0.08f * i) / 0.4f) * Mathf.PI), 1f + 0.22f * Mathf.Sin(Mathf.Clamp01((since - 0.08f * i) / 0.4f) * Mathf.PI));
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
                    default: x = Mathf.Lerp(home + 50f, target, Mathf.Clamp01(s / took)); y = body - 6f + slant * Mathf.Clamp01(s / took) - (build.Has(Part.Seeker) ? 120f * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(s / took), 0.75f) * Mathf.PI) : 0f); break;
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
