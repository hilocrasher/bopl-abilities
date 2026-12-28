using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// How a beam that stays for a moment looks: an ink edge, light that ripples, streaks running along it, and a star at both
    /// ends. Only for show.
    /// </summary>
    internal sealed class ThickBeam
    {
        private const int Points = 18, Streaks = 5;
        private static readonly Color Ink = new Color32(0x0B, 0x2A, 0x4A, 0xFF), Ice = new Color32(0xE6, 0xFD, 0xFF, 0xFF);
        private static Material? body, frozen, plain;

        private readonly LineRenderer edge, light;
        private readonly LineRenderer[] streaks = new LineRenderer[Streaks];
        private readonly SpriteRenderer start, end;
        private readonly SpriteRenderer[] rings = new SpriteRenderer[2];
        private readonly Keyframe[] keys = new Keyframe[Points];
        private readonly AnimationCurve wide = new AnimationCurve();
        private readonly float seed = Random.value * 10f;
        private float flow;

        internal ThickBeam(GameObject on, SpriteRenderer near, int order)
        {
            edge = Line(on, "Beam edge", near, order);
            light = Line(on, "Beam", near, order + 1);
            for (int i = 0; i < Streaks; i++) { streaks[i] = Line(on, "Beam streak", near, order + 2); streaks[i].positionCount = 2; }
            for (int i = 0; i < rings.Length; i++) rings[i] = Parts.Picture(on, "Beam ring", Artwork.Ring, near, order + 3);
            start = Parts.Picture(on, "Beam start", Artwork.Gear("beam_star"), near, order + 4);
            end = Parts.Picture(on, "Beam end", Artwork.Gear("beam_star"), near, order + 4);
        }

        private static LineRenderer Line(GameObject on, string name, SpriteRenderer near, int order)
        {
            LineRenderer line = LightningView.Line(on, name, near, AnimationCurve.Constant(0f, 1f, 1f), order);
            line.positionCount = Points;
            line.numCapVertices = 10;
            return line;
        }

        /// <param name="width">How thick it is on the screen, ink included.</param>
        /// <param name="strength">From 0, gone, to 1.</param>
        internal void Show(Vector2 from, Vector2 to, float width, float size, float strength, bool still)
        {
            if (!still) flow += Time.deltaTime;
            Vector2 way = to - from;
            float length = way.magnitude, ink = Mathf.Min(0.34f * size, width * 0.3f), inner = Mathf.Max(0f, width - ink) * strength, now = flow * 26f + seed;
            way = length < 0.01f ? Vector2.right : way / length;
            var across = new Vector2(-way.y, way.x);

            // Thin where it leaves, then alive all the way: two ripples of different length run along it.
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f), x = t * length / size;
                float ripple = 0.055f * Mathf.Sin(x * 1.5f - now) + 0.04f * Mathf.Sin(x * 0.7f - now * 0.6f + 1f);
                keys[i] = new Keyframe(t, Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(x / 1.6f)) + ripple);
                Vector2 at = from + way * (length * t);
                edge.SetPosition(i, at);
                light.SetPosition(i, at);
            }
            wide.keys = keys;
            edge.widthCurve = light.widthCurve = wide;
            light.widthMultiplier = inner;
            edge.widthMultiplier = inner + ink * Mathf.Clamp01(strength * 3f);
            light.sharedMaterial = still ? Frozen : Body;
            edge.sharedMaterial = Plain;
            edge.startColor = edge.endColor = still ? new Color(0.25f, 0.25f, 0.25f) : Ink;

            for (int i = 0; i < Streaks; i++)
            {
                float run = Mathf.Repeat(flow * (2.1f + 0.35f * i) + i * 0.37f + seed, 1f), side = Mathf.Sin(i * 2.4f + seed) * 0.27f, reach = Mathf.Min(length * 0.22f, 3.2f * size);
                float a = Mathf.Lerp(0.4f * size, length - reach, run);
                streaks[i].enabled = strength > 0.6f && length > 3f * size && width > 0.8f * size;
                streaks[i].sharedMaterial = Plain;
                streaks[i].startColor = new Color(1f, 1f, 1f, 0f);
                streaks[i].endColor = still ? new Color(0.9f, 0.9f, 0.9f) : new Color(1f, 1f, 1f, 0.95f);
                streaks[i].widthMultiplier = inner * 0.09f;
                streaks[i].SetPosition(0, from + way * a + across * (side * inner));
                streaks[i].SetPosition(1, from + way * (a + reach) + across * (side * inner));
            }

            Star(start, from, width * 0.42f, strength, flow * 190f, still);
            Star(end, to, width * 0.6f, strength, -flow * 260f, still);
            for (int i = 0; i < rings.Length; i++)
            {
                float t = Mathf.Repeat(flow * 3.2f + i * 0.5f, 1f);
                rings[i].transform.position = from + way * Mathf.Min(length, (0.4f + t * 3.4f) * size);
                rings[i].transform.right = way;
                float tall = width * (1.15f + 0.55f * t) * strength;
                rings[i].transform.localScale = new Vector3(tall * 0.3f, tall, 1f) / 1.05f;
                rings[i].color = still ? new Color(0.8f, 0.8f, 0.8f, 1f - t) : new Color(Ice.r, Ice.g, Ice.b, (1f - t) * 0.9f);
            }
        }

        private static void Star(SpriteRenderer star, Vector2 at, float size, float strength, float turn, bool still)
        {
            star.transform.position = at;
            star.transform.rotation = Quaternion.Euler(0f, 0f, turn);
            star.transform.localScale = Vector3.one * (size * strength * (still ? 1f : 1f + 0.12f * Mathf.Sin(turn * 0.31f)));
            star.color = still ? new Color(0.75f, 0.75f, 0.75f) : Color.white;
        }

        private static Material Plain => plain != null ? plain : plain = Make(new (float, Color)[] { (0f, Color.white) });
        private static Material Body => body != null ? body : body = Make(new (float, Color)[] { (0f, (Color)new Color32(0x2F, 0xB8, 0xE6, 255)), (0.17f, new Color32(0x7D, 0xEB, 0xFF, 255)), (0.36f, new Color32(0xD2, 0xFA, 0xFF, 255)), (0.52f, Color.white) });
        private static Material Frozen => frozen != null ? frozen : frozen = Make(new (float, Color)[] { (0f, (Color)new Color32(0x86, 0x86, 0x86, 255)), (0.17f, new Color32(0xB2, 0xB2, 0xB2, 255)), (0.36f, new Color32(0xD4, 0xD4, 0xD4, 255)), (0.52f, new Color32(0xEE, 0xEE, 0xEE, 255)) });

        /// <summary>Bands from the edge to the middle, each as flat as the game's own colors, with a smooth rim.</summary>
        private static Material Make((float from, Color color)[] bands)
        {
            const int across = 128;
            var profile = new Texture2D(1, across, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            for (int i = 0; i < across; i++)
            {
                float inside = Mathf.Min(i + 0.5f, across - i - 0.5f) / (across / 2f);
                Color color = bands[0].color;
                for (int b = 1; b < bands.Length; b++) color = Color.Lerp(color, bands[b].color, Mathf.InverseLerp(bands[b].from - 0.03f, bands[b].from + 0.03f, inside));
                color.a = Mathf.InverseLerp(0f, 0.06f, inside);
                profile.SetPixel(0, i, color);
            }
            profile.Apply();
            return new Material(Artwork.Plain) { mainTexture = profile, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }
    }
}
