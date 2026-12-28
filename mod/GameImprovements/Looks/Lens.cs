using GameImprovements.Core;
using GameImprovements.Extras;
using UnityEngine;

namespace GameImprovements.Looks
{
    /// <summary>Sits on the main camera: draws the picture larger and shrinks it, and lays glow and light on top.</summary>
    internal sealed class Lens : MonoBehaviour
    {
        private static readonly float[] Sizes = { 1f, 1.5f, 2f };
        private const float Look = 1f;
        /// <summary>Below 54 pictures per second, or a bit below what the screen can show. A 60 or 50 Hz screen must not count as slow.</summary>
        private static float TooSlow => 1f / (0.9f * Mathf.Clamp(Screen.currentResolution.refreshRate, 30, 60));
        internal static bool WatchAlways; // for tests
        /// <summary>Blurry things like shadows and glow get a new picture at most this often, in seconds. At 60 pictures per second that's still every one.</summary>
        internal const float Soft = 1f / 75f;
        private static int step = -1;
        internal static float Size => Sizes[Mathf.Max(0, step)];
        /// <summary>This computer is too slow for a sharper picture.</summary>
        internal static bool Struggles { get; private set; }

        private Camera eye = null!;
        private RenderTexture? large;
        private Glow? glow;
        private Material? rich, solid;
        private Depth? depth;
        private float watched, slow;
        private int frames;

        private void Awake()
        {
            eye = GetComponent<Camera>();
            if (step < 0) step = !Options.Graphics || !Options.Smooth ? 0 : Screen.height > 1700 ? 0 : Screen.height > 1200 ? 1 : 2;
            if (!Options.Graphics) return; // here only for the final kill
            if (Options.Glow > 0f) glow = Glow.Make(eye);
            if (Options.Depth) depth = Depth.Make(eye);
            if (Options.Colors > 0f) rich = Rich(1f + 0.16f * Options.Colors);
            solid = rich == null ? null : Picture.Paint("Legacy Shaders/Particles/Additive (Soft)");
            if (solid == null) rich = null;
            else solid.mainTexture = Texture2D.whiteTexture;
        }

        private void OnPreRender()
        {
            if (step <= 0 && rich == null && !Options.Again || eye.targetTexture != null) return;
            int width = Mathf.RoundToInt(Screen.width * Sizes[step]), height = Mathf.RoundToInt(Screen.height * Sizes[step]);
            if (large != null && (large.width != width || large.height != height)) Drop();
            if (large == null) large = Picture.Sheet(width, height, 24, false);
            eye.targetTexture = large;
        }

        private void OnPostRender()
        {
            if (glow != null) glow.Lay();
            if (depth != null) depth.Lay();
            if (large == null || eye.targetTexture != large) return;
            if (rich != null) Cover(solid!, new Color(0f, 0f, 0f, 1f)); // adds no light, only makes the picture opaque for the mixer
            eye.targetTexture = null;
            if (rich != null)
            {
                RenderTexture.active = null;
                GL.Clear(false, true, Color.black); // the mixer lets what was there before shine through dark spots
                Graphics.Blit(large, (RenderTexture)null!, rich);
            }
            else Graphics.Blit(large, (RenderTexture)null!);
            if (Options.Again) FinalKill.Keep(large, rich, eye);
        }

        /// <summary>Stronger colors: every channel gives up a bit of the others. Uses a shader of the game that mixes channels.</summary>
        private static Material? Rich(float amount)
        {
            Material? mix = Picture.Paint("Unlit/ColorChannelsSeparetely");
            if (mix == null) return null;
            const float r = 0.299f, g = 0.587f, b = 0.114f;
            float rest = 1f - amount;
            mix.SetVector("_RedChannel", new Vector4(r * rest + amount, r * rest, r * rest, 1f));
            mix.SetVector("_GreenChannel", new Vector4(g * rest, g * rest + amount, g * rest, 1f));
            mix.SetVector("_BlueChannel", new Vector4(b * rest, b * rest, b * rest + amount, 1f));
            return mix;
        }

        private void Update()
        {
            if (step <= 0 || !Application.isFocused && !WatchAlways || Time.timeSinceLevelLoad < 1.5f) { watched = 0f; frames = 0; return; }
            watched += Time.unscaledDeltaTime;
            frames++;
            if (watched < Look) return;
            float each = watched / frames;
            slow = each > TooSlow ? slow + 1f : 0f;
            watched = 0f;
            frames = 0;
            if (slow < 2f) return;
            slow = 0f;
            step = each > TooSlow * 1.5f ? 0 : step - 1; // far too slow: no half measures, online everybody waits for the slowest
            Struggles = step == 0;
            Plugin.Log.LogInfo($"Drawing at {Sizes[step]}x to stay fast.");
            if (step == 0 && rich == null && !Options.Again) Drop();
        }

        private void Drop()
        {
            if (large == null) return;
            if (eye != null && eye.targetTexture == large) eye.targetTexture = null;
            large.Release();
            Destroy(large);
            large = null;
        }

        private void OnDestroy()
        {
            Drop();
            if (glow != null) Destroy(glow.gameObject);
            if (depth != null) Destroy(depth.gameObject);
        }

        /// <summary>Decide anew how large to draw.</summary>
        internal static void Again() { step = -1; Struggles = false; }

        /// <summary>One picture over the whole view.</summary>
        internal static void Cover(Material paint, Color color)
        {
            GL.PushMatrix();
            GL.LoadOrtho();
            paint.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(color);
            GL.TexCoord2(0f, 0f); GL.Vertex3(0f, 0f, 0f);
            GL.TexCoord2(0f, 1f); GL.Vertex3(0f, 1f, 0f);
            GL.TexCoord2(1f, 1f); GL.Vertex3(1f, 1f, 0f);
            GL.TexCoord2(1f, 0f); GL.Vertex3(1f, 0f, 0f);
            GL.End();
            GL.PopMatrix();
        }
    }
}
