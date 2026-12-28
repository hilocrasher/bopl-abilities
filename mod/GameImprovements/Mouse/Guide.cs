using System.Collections.Generic;
using GameImprovements.Bots;
using GameImprovements.Core;
using UnityEngine;

namespace GameImprovements.Mouse
{
    /// <summary>Dots along the way your shot will take, and a ring where it hits. Only on the screen of whoever is aiming.</summary>
    internal static class Guide
    {
        private const int Most = 34;
        private const float Gap = 1.9f, First = 2.6f, March = 5f;
        private static readonly View ground = new View();
        private static readonly List<Vector2> path = new List<Vector2>();
        private static readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
        private static SpriteRenderer? ring;
        private static Transform? home;
        private static float shown;

        internal static void Install() => Stage.Every("guide", Tick);

        private static void Build()
        {
            home = new GameObject("shot guide").transform;
            Object.DontDestroyOnLoad(home.gameObject);
            Sprite dot = Shapes.Disc(64, 0f, 0.26f), circle = Shapes.Disc(128, 0.62f, 0.12f);
            for (int i = 0; i < Most; i++) dots.Add(Draw(dot, "dot"));
            ring = Draw(circle, "ring");
        }

        private static SpriteRenderer Draw(Sprite sprite, string name)
        {
            var made = new GameObject(name);
            made.transform.SetParent(home, false);
            SpriteRenderer drawn = made.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sortingOrder = 31000;
            return drawn;
        }

        private static void Tick()
        {
            bool now = Options.Guide && Pointer.HasShot && Pointer.Playing && !GameTime.IsTimeStopped();
            shown = Mathf.MoveTowards(shown, now ? 1f : 0f, Time.unscaledDeltaTime * 9f);
            if (shown <= 0f) { if (home != null && home.gameObject.activeSelf) home.gameObject.SetActive(false); return; }
            if (home == null) { dots.Clear(); Build(); }
            if (!home!.gameObject.activeSelf) home.gameObject.SetActive(true);

            bool hit = false;
            Vector2 end = default;
            if (now)
            {
                Eyes.OnlyBlocks(ground);
                Pointer.Shot.Path(ground, Pointer.Way, path, out end, out hit);
                Place(end, hit);
            }
            foreach (SpriteRenderer dot in dots) if (dot.enabled) Fade(dot);
            if (ring!.enabled) Fade(ring);
        }

        private static void Fade(SpriteRenderer drawn)
        {
            Color c = drawn.color;
            c.a *= shown;
            drawn.color = c;
        }

        private static void Place(Vector2 end, bool hit)
        {
            float size = Pointer.Player == null ? 1f : Mathf.Clamp((float)Pointer.Player.Scale, 0.6f, 1.4f);
            float next = First * size + Mathf.Repeat(Time.unscaledTime * March, Gap), gone = 0f;
            int used = 0;
            for (int i = 1; i < path.Count && used < Most; i++)
            {
                float step = (path[i] - path[i - 1]).magnitude;
                while (gone + step >= next && used < Most)
                {
                    Vector2 at = Vector2.Lerp(path[i - 1], path[i], (next - gone) / Mathf.Max(step, 0.0001f));
                    float far = used / (float)Most;
                    SpriteRenderer dot = dots[used++];
                    dot.enabled = (at - end).magnitude > 1.1f || !hit;
                    dot.transform.position = at;
                    dot.transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 0.75f, far) * size;
                    dot.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.35f, far));
                    next += Gap;
                }
                gone += step;
            }
            for (int i = used; i < Most; i++) dots[i].enabled = false;
            ring!.enabled = hit;
            ring.transform.position = end;
            ring.transform.localScale = Vector3.one * (1.7f + 0.12f * Mathf.Sin(Time.unscaledTime * 9f)) * size;
            ring.color = new Color(1f, 1f, 1f, 0.95f);
        }
    }
}
