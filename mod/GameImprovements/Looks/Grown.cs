using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GameImprovements.Looks
{
    /// <summary>
    /// The game only stretches a platform that grows, so its picture gets blurry and the slime on it gets steps. This gives
    /// the slime a larger sheet with smooth edges, and draws the platform again with more pixels. Size, weight and everything
    /// else that counts stay as they are.
    /// </summary>
    internal static class Grown
    {
        /// <summary>Below this many points of a picture per point of the screen, one starts to see it. Above the other, the game's own picture is better again.</summary>
        private const float Blurry = 1.6f, Fine = 2.2f, Steps = 2.2f; // steps along the edge of slime show earlier
        private const int Largest = 4096;

        private sealed class Platform
        {
            internal StickyRoundedRectangle Body = null!;
            internal SpriteRenderer Ground = null!;
            internal readonly List<SpriteRenderer> Parts = new List<SpriteRenderer>();
            internal Camera? Painter;
            internal Vector2Int Sheet;
            internal int Looked;
        }

        private static readonly Dictionary<int, Platform> platforms = new Dictionary<int, Platform>();
        private static readonly List<int> gone = new List<int>();
        private static readonly List<(Camera painter, RenderTexture sheet)> sheets = new List<(Camera, RenderTexture)>();
        private static readonly List<(RenderTexture sheet, float until)> old = new List<(RenderTexture, float)>();
        private static float next;
        private static int level;
        private static Material? brush;

        // Pictures that were drawn again in this level, and which sprite stands for which.
        private sealed class Job { internal Texture2D From = null!; internal int Times, Width, Height, Level; internal IntPtr Pixels; internal volatile bool Done; internal Texture2D? Made, Strip; internal int Row; }
        private static readonly Dictionary<Texture2D, Texture2D?> redrawn = new Dictionary<Texture2D, Texture2D?>();
        private static readonly Dictionary<Sprite, Sprite> sharp = new Dictionary<Sprite, Sprite>(), plain = new Dictionary<Sprite, Sprite>();
        private static readonly List<Job> jobs = new List<Job>();

        internal static bool Busy => jobs.Count > 0; // for tests
        internal static string State => $"{platforms.Count} platforms, {sheets.Count} larger slime sheets, {redrawn.Count} pictures drawn again, {sharp.Count} sprites, {jobs.Count} waiting, slowest {slowest} ms"; // for tests
        private static volatile int slowest;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Copied));
            Stage.Every("grown platforms", Tick);
        }

        internal static bool Hidden; // for tests
        private static bool Off => Hidden || !Options.Graphics || !Options.Sharp;

        private static void Tick()
        {
            int now = SceneManager.GetSceneAt(0).handle;
            if (now != level) { level = now; Forget(); }
            Finish();
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 0.2f; Look(); }
            foreach (Platform platform in platforms.Values)
                foreach (SpriteRenderer part in platform.Parts)
                {
                    // moving grass gets a new picture all the time
                    if (part == null || part.sprite is not { } sprite || plain.ContainsKey(sprite)) continue;
                    if (sharp.TryGetValue(sprite, out Sprite better) || (Wanted(part, sprite, Blurry) && (better = Better(sprite)!) != null)) part.sprite = better;
                }
        }

        /// <summary>Points of the screen per unit of the world.</summary>
        private static float points = 40f;

        private static bool Wanted(SpriteRenderer part, Sprite sprite, float below) => sprite.pixelsPerUnit < below * Mathf.Abs(part.transform.lossyScale.x) * points;

        private static void Look()
        {
            for (int i = sheets.Count - 1; i >= 0; i--) if (sheets[i].painter == null) { Drop(sheets[i].sheet); sheets.RemoveAt(i); }
            for (int i = old.Count - 1; i >= 0; i--) if (Time.unscaledTime > old[i].until) { Drop(old[i].sheet); old.RemoveAt(i); }
            Camera main = Camera.main;
            if (main == null || GameSession.inMenus || Off) return;
            points = Screen.height / (main.orthographicSize * 2f);
            List<MonoUpdatable> all = Updater.updatables;
            bool busy = false; // one new sheet per frame is enough
            for (int i = 0; i < all.Count; i++)
            {
                if (!(all[i] is StickyRoundedRectangle body) || body == null || body.IsDestroyed) continue;
                int id = body.GetInstanceID();
                if (!platforms.TryGetValue(id, out Platform platform))
                {
                    SpriteRenderer ground = body.GetSpriteRenderer();
                    if (ground == null || ground.sprite == null) continue;
                    PlatformSlimeTrailCamera painter = body.GetComponentInChildren<PlatformSlimeTrailCamera>();
                    platforms[id] = platform = new Platform { Body = body, Ground = ground, Painter = painter == null ? null : painter.GetComponent<Camera>() };
                }
                if (platform.Looked++ % 5 == 0) Parts(platform);
                if (platform.Painter != null && platform.Painter.targetTexture is { } sheet && sheet != null)
                {
                    float has = sheet.height / (platform.Painter.orthographicSize * 2f * points);
                    platform.Sheet = new Vector2Int(sheet.width, sheet.height);
                    if (busy) { }
                    else if (has < Steps) { if (Enlarge(platform, sheet, 3f / has)) busy = true; }
                    else if (has > 7f && sheet.name == Name) { Change(platform, sheet, sheet.width / 2, sheet.height / 2); busy = true; } // it shrank again
                }
                foreach (SpriteRenderer part in platform.Parts)
                {
                    if (part == null || !part.enabled || part.sprite == null) continue;
                    if (plain.TryGetValue(part.sprite, out Sprite first)) { if (!Wanted(part, first, Fine)) part.sprite = first; }
                    else if (Wanted(part, part.sprite, Blurry)) Sharpen(part.sprite.texture, Wanted(part, part.sprite, Blurry / 2f) ? 4 : 2);
                }
            }
            foreach (KeyValuePair<int, Platform> one in platforms) if (one.Value.Body == null || one.Value.Body.IsDestroyed) gone.Add(one.Key);
            foreach (int id in gone) platforms.Remove(id);
            gone.Clear();
            if (busy) next = 0f;
        }

        private static readonly string[] Shaders = { "Unlit/SlimeTrailedMovable", "Custom/CustomColourShader", "Custom/FlippableSprite", "Sprites/Default" };

        /// <summary>The platform and what belongs to it, like grass and crystals, but nothing that somebody put on it.</summary>
        private static void Parts(Platform platform)
        {
            platform.Body.GetComponentsInChildren(platform.Parts);
            for (int i = platform.Parts.Count - 1; i >= 0; i--)
            {
                SpriteRenderer part = platform.Parts[i];
                Material look = part.sharedMaterial;
                // Platforms that somebody makes are drawn by numbers and sharp at any size, and their shader counts the points of the picture.
                if (look == null || Array.IndexOf(Shaders, look.shader.name) < 0) { platform.Parts.RemoveAt(i); continue; }
                if (part != platform.Ground && (part.drawMode != SpriteDrawMode.Simple || part.gameObject.layer == 5 || part.GetComponentInParent<StickyRoundedRectangle>() != platform.Body || part.GetComponentInParent<IPlatformAttachable>() != null || part.GetComponent<BoplBody>() != null)) platform.Parts.RemoveAt(i);
            }
        }

        /// <summary>The game copies the slime along with a platform, which only works between two sheets of the same size.</summary>
        [HarmonyPatch(typeof(ShootDuplicator), nameof(ShootDuplicator.DuplicateObject))]
        private static class Copied
        {
            private static void Postfix(GameObject __1, GameObject __result)
            {
                try
                {
                    if (__1 == null || __result == null || !(__1.GetComponent<StickyRoundedRectangle>() is { } first) || !platforms.TryGetValue(first.GetInstanceID(), out Platform platform) || platform.Sheet.x == 0) return;
                    StickyRoundedRectangle body = __result.GetComponent<StickyRoundedRectangle>();
                    PlatformSlimeTrailCamera trail = __result.GetComponentInChildren<PlatformSlimeTrailCamera>();
                    Camera? painter = trail == null ? null : trail.GetComponent<Camera>();
                    if (body == null || painter == null || !(painter.targetTexture is { } sheet) || sheet == null || (sheet.width == platform.Sheet.x && sheet.height == platform.Sheet.y)) return;
                    var same = new RenderTexture(platform.Sheet.x, platform.Sheet.y, 0, sheet.format) { filterMode = FilterMode.Bilinear, name = Name };
                    Give(body, painter, sheet, same);
                }
                catch (Exception e) { Plugin.Once("copied platform", e); }
            }
        }

        // ---- the slime on it

        private const string Name = "slime on a grown platform";

        private static bool Enlarge(Platform platform, RenderTexture from, float times)
        {
            long taken = 0;
            foreach (var (_, other) in sheets) taken += other.width * (long)other.height;
            long room = Math.Min(5000000L, SystemInfo.graphicsMemorySize * 1048576L / 160 - taken); // 1/40 of the graphics memory for all of them, four bytes per point
            if (room <= 0) return false;
            times = Mathf.Min(times, Mathf.Sqrt(room / (float)(from.width * from.height)), Mathf.Min(Largest, SystemInfo.maxTextureSize) / (float)Mathf.Max(from.width, from.height));
            if (times < 1.3f) return false;
            Change(platform, from, Mathf.RoundToInt(from.width * times), Mathf.RoundToInt(from.height * times));
            return true;
        }

        private static void Change(Platform platform, RenderTexture from, int width, int height)
        {
            RenderTexture before = RenderTexture.active;
            var sheet = new RenderTexture(width, height, 0, from.format) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = Name };
            Smooth(from, sheet);
            RenderTexture.active = before;
            Give(platform.Body, platform.Painter!, from, sheet);
            platform.Sheet = new Vector2Int(sheet.width, sheet.height);
        }

        private static void Give(StickyRoundedRectangle body, Camera painter, RenderTexture from, RenderTexture sheet)
        {
            painter.targetTexture = sheet;
            ShakablePlatform shakes = body.GetComponent<ShakablePlatform>();
            if (shakes != null && shakes.Original() != null) shakes.Original().SetTexture("_SlimeRT", sheet); // the one it goes back to after shaking
            SpriteRenderer ground = body.GetComponent<SpriteRenderer>();
            if (ground != null && ground.material.HasProperty("_SlimeRT")) ground.material.SetTexture("_SlimeRT", sheet);
            for (int i = sheets.Count - 1; i >= 0; i--) if (sheets[i].sheet == from) sheets.RemoveAt(i);
            sheets.Add((painter, sheet));
            old.Add((from, Time.unscaledTime + 8f)); // an effect may still be showing it
        }

        /// <summary>
        /// Copies the slime to a larger sheet and turns the steps along its edge into curves: blurs how much is covered, and then
        /// lets only the middle of that blur count as the edge.
        /// </summary>
        private static void Smooth(RenderTexture from, RenderTexture to)
        {
            if (brush == null) brush = Picture.Paint("UI/Default");
            if (brush == null) { Graphics.Blit(from, to); return; }
            float x = 1f / from.width, y = 1f / from.height;
            RenderTexture Room(RenderTexture like) { RenderTexture room = RenderTexture.GetTemporary(like.width, like.height, 0, RenderTextureFormat.ARGB32); room.filterMode = FilterMode.Bilinear; room.wrapMode = TextureWrapMode.Clamp; return room; }
            RenderTexture a = Room(from), b = Room(from), wide = Room(to), wide2 = Room(to);
            void Shift(RenderTexture one, RenderTexture other, float by) => Graphics.Blit(one, other, Vector2.one, new Vector2(by * x, by * y));
            Shift(from, a, 0.5f); Shift(a, b, -0.5f);
            Shift(b, a, 0.5f); Shift(a, b, -0.5f);
            Shift(b, wide, 0.5f); Shift(wide, wide2, -0.5f);

            // The color comes only from points that are fully covered, since the others are darker, and reaches a bit further than the slime.
            RenderTexture.active = wide;
            GL.Clear(false, true, Color.clear);
            Stroke(from, Vector2.zero, ColorWriteMask.All, 1f, 0f);
            for (float far = 3.6f; far > 1f; far -= 1.2f)
                for (int way = 0; way < 8; way++)
                    Stroke(from, new Vector2(Mathf.Cos(way * Mathf.PI / 4f) * far * x, Mathf.Sin(way * Mathf.PI / 4f) * far * y), ColorWriteMask.All, 8f, -0.875f);
            Stroke(from, Vector2.zero, ColorWriteMask.All, 8f, -0.875f);

            RenderTexture.active = to;
            GL.Clear(false, true, Color.clear);
            Stroke(wide, Vector2.zero, ColorWriteMask.Red | ColorWriteMask.Green | ColorWriteMask.Blue, 1f, 0f);
            Stroke(wide2, Vector2.zero, ColorWriteMask.Alpha, 4f, -0.375f);
            RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); RenderTexture.ReleaseTemporary(wide); RenderTexture.ReleaseTemporary(wide2);
        }

        private static void Stroke(Texture picture, Vector2 shift, ColorWriteMask only, float strength, float add)
        {
            brush!.mainTexture = picture;
            brush.mainTextureOffset = shift;
            brush.SetFloat("_ColorMask", (float)only);
            brush.SetColor("_Color", new Color(1f, 1f, 1f, strength));
            brush.SetVector("_TextureSampleAdd", new Vector4(0f, 0f, 0f, add));
            Lens.Cover(brush, Color.white);
        }

        // ---- the platform itself

        /// <summary>The same sprite from the picture with more points, if that is ready. The game must not notice a difference in size.</summary>
        private static Sprite? Better(Sprite sprite)
        {
            Texture2D from = sprite.texture;
            if (from == null || !redrawn.TryGetValue(from, out Texture2D? ready) || ready == null) return null;
            float larger = (float)ready.width / from.width;
            Rect part = sprite.rect;
            Sprite better = Sprite.Create(ready, new Rect(part.x * larger, part.y * larger, part.width * larger, part.height * larger), new Vector2(sprite.pivot.x / part.width, sprite.pivot.y / part.height), sprite.pixelsPerUnit * larger, 0, SpriteMeshType.FullRect);
            better.name = sprite.name;
            if ((better.bounds.center - sprite.bounds.center).sqrMagnitude > 1e-6f || (better.bounds.size - sprite.bounds.size).sqrMagnitude > 1e-6f)
            {
                Plugin.Log.LogInfo($"{sprite.name} stays as it is: {sprite.bounds} is not {better.bounds}");
                Object.Destroy(better);
                redrawn[from] = null;
                return null;
            }
            sharp[sprite] = better;
            plain[better] = sprite;
            return better;
        }

        /// <summary>How many pictures are drawn at the same time.</summary>
        private static readonly SemaphoreSlim desks = new SemaphoreSlim(Mathf.Clamp(SystemInfo.processorCount / 4, 1, 3));

        private static void Sharpen(Texture2D from, int times)
        {
            if (from == null || from.format == TextureFormat.Alpha8 || Mathf.Min(from.width, from.height) < 32 || redrawn.ContainsKey(from)) return; // those are only soft light or plain color
            int most = Mathf.Min(Largest, SystemInfo.maxTextureSize);
            while (times > 1 && (Mathf.Max(from.width, from.height) * times > most || from.width * from.height * times * times > 5000000)) times /= 2;
            redrawn[from] = null;
            if (times < 2 || !SystemInfo.supportsAsyncGPUReadback) return;
            var job = new Job { From = from, Times = times, Width = from.width, Height = from.height, Level = level };
            RenderTexture sheet = RenderTexture.GetTemporary(from.width, from.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(from, sheet);
            RenderTexture.active = before;
            jobs.Add(job);
            AsyncGPUReadback.Request(sheet, 0, TextureFormat.RGBA32, answer =>
            {
                RenderTexture.ReleaseTemporary(sheet);
                if (answer.hasError || job.Level != level) { jobs.Remove(job); return; }
                Unity.Collections.NativeArray<byte> data = answer.GetData<byte>();
                IntPtr pixels = Marshal.AllocHGlobal(data.Length);
                unsafe { Buffer.MemoryCopy(Unity.Collections.LowLevel.Unsafe.NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(data), (void*)pixels, data.Length, data.Length); }
                new Thread(() => Work(job, pixels)) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "platform picture" }.Start();
            });
        }

        private static unsafe void Work(Job job, IntPtr pixels)
        {
            desks.Wait();
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int t = 1, w = job.Width, h = job.Height; t < job.Times; t *= 2, w *= 2, h *= 2)
                {
                    IntPtr larger = Marshal.AllocHGlobal(w * h * 16);
                    Redraw.Twice((byte*)pixels, w, h, (byte*)larger);
                    Marshal.FreeHGlobal(pixels);
                    pixels = larger;
                }
                if (watch.ElapsedMilliseconds > slowest) slowest = (int)watch.ElapsedMilliseconds;
                job.Pixels = pixels;
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Could not draw {job.Width}x{job.Height} again: {e.Message}"); }
            finally { desks.Release(); }
            job.Done = true;
        }

        /// <summary>
        /// Finished pictures go to the graphics card in strips, one per frame. In one piece the game would stand still for a tenth
        /// of a second, and even an empty texture takes that long if it isn't told to skip its first upload.
        /// </summary>
        private static void Finish()
        {
            for (int i = 0; i < jobs.Count; i++)
            {
                Job job = jobs[i];
                if (!job.Done) continue;
                int w = job.Width * job.Times, h = job.Height * job.Times, rows = Mathf.Min(h, Mathf.Max(16, 262144 / w));
                bool wanted = job.Pixels != IntPtr.Zero && job.Level == level && job.From != null;
                if (wanted && job.Made == null)
                {
                    job.Made = new Texture2D(w, h, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.DontInitializePixels | TextureCreationFlags.DontUploadUponCreate) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = job.From!.name };
                    job.Strip = new Texture2D(w, rows, TextureFormat.RGBA32, false);
                    return;
                }
                if (wanted)
                {
                    int y = Mathf.Min(job.Row, h - rows);
                    job.Strip!.LoadRawTextureData(new IntPtr(job.Pixels.ToInt64() + (long)y * w * 4), w * rows * 4);
                    job.Strip.Apply(false, false);
                    Graphics.CopyTexture(job.Strip, 0, 0, 0, 0, w, rows, job.Made!, 0, 0, 0, y);
                    job.Row = y + rows;
                    if (job.Row < h) return;
                    redrawn[job.From!] = job.Made;
                }
                else if (job.Made != null) Object.Destroy(job.Made);
                jobs.RemoveAt(i);
                if (job.Strip != null) Object.Destroy(job.Strip);
                if (job.Pixels != IntPtr.Zero) Marshal.FreeHGlobal(job.Pixels);
                return;
            }
        }

        private static void Drop(RenderTexture sheet)
        {
            if (sheet == null) return;
            sheet.Release();
            Object.Destroy(sheet);
        }

        private static void Forget()
        {
            platforms.Clear();
            foreach (var (_, sheet) in sheets) Drop(sheet);
            foreach (var (sheet, _) in old) Drop(sheet);
            sheets.Clear(); old.Clear();
            foreach (Sprite better in plain.Keys) if (better != null) Object.Destroy(better);
            foreach (Texture2D? made in redrawn.Values) if (made != null) Object.Destroy(made);
            sharp.Clear(); plain.Clear(); redrawn.Clear();
        }
    }
}
