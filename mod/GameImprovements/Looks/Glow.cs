using System;
using System.Collections.Generic;
using GameImprovements.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameImprovements.Looks
{
    /// <summary>
    /// Light around things that shine. A second camera sees only those, its picture is blurred in several sizes and added
    /// on top. Normal bloom would make the white clouds shine too.
    /// </summary>
    internal sealed class Glow : MonoBehaviour
    {
        private const int Rings = 5;
        private const float Rescan = 0.09f, Strength = 0.62f;
        private static readonly HashSet<string> shiny = new HashSet<string> { "Custom/AdditiveColoredA8", "Custom/BeamGlow", "Custom/BeamWhite", "Custom/Beam", "Custom/AdditiveSoftBorders", "Custom/LightningA8" };
        private static readonly string[] names = { "stars", "glow", "Fork", "Bolt", "Portals", "Repulsor b", "Lightning", "Stone", "hitAnim", "INDICATOR_portal" };

        private Camera eye = null!, main = null!;
        private RenderTexture? seen;
        private readonly RenderTexture[] rings = new RenderTexture[Rings];
        private Material add = null!, copy = null!;
        private readonly List<Renderer> extras = new List<Renderer>();
        private readonly CommandBuffer drawing = new CommandBuffer { name = "shining things" };
        private readonly Dictionary<int, bool> known = new Dictionary<int, bool>(); // asking for names makes garbage, so only once per thing and material
        private float scanAt, drawnAt;

        internal static Glow? Make(Camera main)
        {
            Material? add = Picture.Paint("Legacy Shaders/Particles/Additive (Soft)"), copy = Picture.Paint("Hidden/BlitCopy");
            if (add == null || copy == null) return null;
            var made = new GameObject("glow camera");
            made.transform.SetParent(main.transform, false);
            Camera eye = made.AddComponent<Camera>();
            eye.CopyFrom(main);
            eye.depth = main.depth - 0.5f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.cullingMask = LayerMask.GetMask("Explosion", "spell");
            eye.useOcclusionCulling = false;
            Glow glow = made.AddComponent<Glow>();
            glow.eye = eye; glow.main = main; glow.add = add; glow.copy = copy;
            eye.AddCommandBuffer(CameraEvent.AfterEverything, glow.drawing);
            return glow;
        }

        private bool Shines(Renderer r)
        {
            Material m = r.sharedMaterial;
            if (m == null || r.gameObject.layer == 20) return false;
            int id = r.GetInstanceID() * 397 ^ m.GetInstanceID();
            if (!known.TryGetValue(id, out bool shines)) known[id] = shines = Named(r, m);
            return shines;
        }

        private static bool Named(Renderer r, Material m)
        {
            if (shiny.Contains(m.shader.name)) return true;
            string own = r.name, root = r.transform.root.name;
            foreach (string name in names) if (own.StartsWith(name, StringComparison.Ordinal) || root.StartsWith(name, StringComparison.Ordinal)) return true;
            return false;
        }

        private void LateUpdate()
        {
            if (main == null) return;
            // Light is soft, so on a fast screen it doesn't need a new picture every time.
            eye.enabled = Time.unscaledTime - drawnAt > Lens.Soft;
            if (!eye.enabled) return;
            drawnAt = Time.unscaledTime;
            eye.orthographicSize = main.orthographicSize;
            int height = Screen.height / 2, width = Screen.width / 2;
            if (seen == null || seen.width != width || seen.height != height) Size(width, height);

            if (Time.unscaledTime >= scanAt)
            {
                scanAt = Time.unscaledTime + Rescan;
                extras.Clear();
                if (known.Count > 6000) known.Clear();
                int mask = eye.cullingMask;
                foreach (Renderer r in FindObjectsOfType<Renderer>()) if ((mask >> r.gameObject.layer & 1) == 0 && Shines(r)) extras.Add(r);
            }
            drawing.Clear();
            foreach (Renderer r in extras) if (r != null && r.enabled && r.gameObject.activeInHierarchy && r.isVisible) drawing.DrawRenderer(r, r.sharedMaterial);
        }

        private void Size(int width, int height)
        {
            Free();
            eye.targetTexture = seen = Picture.Sheet(width, height, 16, false);
            for (int i = 0; i < Rings; i++) rings[i] = Picture.Sheet(width >> i + 1, height >> i + 1, 0, true);
        }

        private void OnPostRender()
        {
            if (seen == null) return;
            RenderTexture from = seen;
            foreach (RenderTexture ring in rings) { Graphics.Blit(from, ring, copy); from = ring; }
            for (int i = Rings - 1; i > 0; i--) Graphics.Blit(rings[i], rings[i - 1], add);
        }

        internal void Lay()
        {
            if (seen == null) return;
            float strength = Mathf.Min(1f, Strength * Options.Glow);
            add.mainTexture = rings[0];
            Lens.Cover(add, new Color(strength, strength, strength, 1f));
        }

        private void Free()
        {
            if (eye != null) eye.targetTexture = null;
            if (seen != null) { seen.Release(); Destroy(seen); seen = null; }
            for (int i = 0; i < Rings; i++) if (rings[i] != null) { rings[i].Release(); Destroy(rings[i]); }
        }

        private void OnDestroy() { Free(); drawing.Release(); }
    }
}
