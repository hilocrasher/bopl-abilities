using UnityEngine;

namespace GameImprovements.Looks
{
    /// <summary>Soft shadows behind the platforms, a little sunlight, and corners that are slightly darker.</summary>
    internal sealed class Depth : MonoBehaviour
    {
        private const float Shade = 0.3f, Corner = 0.55f, Sun = 0.11f;
        private static Texture2D? corners, rays;

        private Camera eye = null!, main = null!;
        private RenderTexture? seen, soft, softer;
        private Material dark = null!, plain = null!, copy = null!, light = null!;
        private Transform sheet = null!;
        private Mesh shape = null!;
        private Color sun;
        private float drawnAt, cutNow = -1f;

        internal static Depth? Make(Camera main)
        {
            Material? dark = Picture.Paint("Sprites/Default"), plain = Picture.Paint("Sprites/Default"), copy = Picture.Paint("Hidden/BlitCopy"), light = Picture.Paint("Legacy Shaders/Particles/Additive (Soft)");
            if (dark == null || plain == null || copy == null || light == null) return null;
            var made = new GameObject("shadow camera");
            made.transform.SetParent(main.transform, false);
            Camera eye = made.AddComponent<Camera>();
            eye.CopyFrom(main);
            eye.depth = main.depth - 0.6f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.clear;
            eye.cullingMask = LayerMask.GetMask("wall", "Player");
            Depth depth = made.AddComponent<Depth>();
            depth.eye = eye; depth.main = main; depth.dark = dark; depth.plain = plain; depth.copy = copy; depth.light = light;
            depth.Build();
            return depth;
        }

        private void Build()
        {
            if (corners == null) corners = Corners(256);
            if (rays == null) rays = Rays(512);
            plain.mainTexture = corners;
            light.mainTexture = rays;
            bool space = GameObject.Find("SpaceBG") != null, snow = GameObject.Find("Background_SNOW") != null;
            sun = space ? new Color(0.55f, 0.45f, 1f) * 0.35f : snow ? new Color(0.85f, 0.95f, 1f) : new Color(1f, 0.93f, 0.7f);

            var made = new GameObject("shadow sheet") { layer = main.gameObject.layer };
            sheet = made.transform;
            shape = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            made.AddComponent<MeshFilter>().sharedMesh = shape;
            MeshRenderer drawn = made.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = dark;
            drawn.sortingLayerName = "background";
            drawn.sortingOrder = -5;
            dark.color = new Color(0f, 0.04f, 0.14f, Shade);
        }

        private static Texture2D Corners(int size)
        {
            var made = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                    pixels[y * size + x] = new Color32(8, 20, 70, (byte)(255f * 0.32f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1.5f, r))));
                }
            made.SetPixels32(pixels);
            made.Apply();
            return made;
        }

        /// <summary>Light that falls in from the top left, in soft uneven beams.</summary>
        private static Texture2D Rays(int size)
        {
            var made = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var from = new Vector2((x + 0.5f) / size + 0.12f, 1.18f - (y + 0.5f) / size);
                    float angle = Mathf.Atan2(from.y, from.x), away = from.magnitude;
                    float beam = Mathf.PerlinNoise(angle * 7f, 0.3f) * 0.65f + Mathf.PerlinNoise(angle * 19f, 4.1f) * 0.35f;
                    float light = Mathf.SmoothStep(0.36f, 0.72f, beam) * Mathf.Pow(Mathf.Clamp01(1f - away / 1.35f), 1.4f);
                    byte v = (byte)(255f * Mathf.Clamp01(light + (Mathf.PerlinNoise(x * 0.9f, y * 0.9f) - 0.5f) * 0.008f));
                    pixels[y * size + x] = new Color32(v, v, v, 255);
                }
            made.SetPixels32(pixels);
            made.Apply();
            return made;
        }

        private void LateUpdate()
        {
            if (main == null || sheet == null) return;
            eye.enabled = Time.unscaledTime - drawnAt > Lens.Soft;
            if (eye.enabled) drawnAt = Time.unscaledTime;
            eye.orthographicSize = main.orthographicSize;
            int height = Screen.height / 4, width = Screen.width / 4;
            if (seen == null || seen.width != width || seen.height != height)
            {
                Free();
                eye.targetTexture = seen = Picture.Sheet(width, height, 16, false);
                soft = Picture.Sheet(width / 2, height / 2, 0, false);
                softer = Picture.Sheet(width / 4, height / 4, 0, false);
                dark.mainTexture = softer;
            }
            float tall = main.orthographicSize * 2f;
            Vector3 at = main.transform.position;
            // It ends at the water, or shadows would lie on the reflections.
            float drop = 1.5f, low = at.y - tall / 2f, cut = Mathf.Clamp01(((float)SceneBounds.WaterHeight + drop * 0.4f - (low - drop)) / tall);
            if (Mathf.Abs(cut - cutNow) > 0.0005f)
            {
                cutNow = cut;
                shape.vertices = new[] { new Vector3(-0.5f, cut - 0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, cut - 0.5f) };
                shape.uv = new[] { new Vector2(0f, cut), Vector2.up, Vector2.one, new Vector2(1f, cut) };
            }
            sheet.position = new Vector3(at.x + 0.9f, at.y - drop, 0f);
            sheet.localScale = new Vector3(tall * main.aspect, tall, 1f);
        }

        private void OnPostRender()
        {
            if (seen == null) return;
            Graphics.Blit(seen, soft, copy);
            Graphics.Blit(soft, softer, copy);
        }

        internal void Lay()
        {
            Color c = sun * (Sun * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 0.35f)));
            c.a = 1f;
            Lens.Cover(light, c);
            Lens.Cover(plain, new Color(1f, 1f, 1f, Corner));
        }

        private void Free()
        {
            if (eye != null) eye.targetTexture = null;
            foreach (RenderTexture? one in new[] { seen, soft, softer }) if (one != null) { one.Release(); Destroy(one); }
        }

        private void OnDestroy()
        {
            Free();
            if (sheet != null) Destroy(sheet.gameObject);
            if (shape != null) Destroy(shape);
        }
    }
}
