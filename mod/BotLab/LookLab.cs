using System;
using System.Runtime.InteropServices;
using BoplFixedMath;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Bots;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    /// <summary>Lists what the renderer has to offer, and takes the same photos with and without the better graphics.</summary>
    internal sealed class LookLab : MonoBehaviour
    {
        /// <summary>Does the game take the size of the screen it's on, and leave a size alone that somebody picked?</summary>
        private static IEnumerator Fit()
        {
            void Tell(string what) => BotLab.Say($"FIT {what}: window {Screen.width}x{Screen.height} {Screen.fullScreenMode}, saved {PlayerPrefs.GetInt("ResolutionWidth")}x{PlayerPrefs.GetInt("ResolutionHeight")}, screen {Screen.mainWindowDisplayInfo.width}x{Screen.mainWindowDisplayInfo.height}, quality {QualitySettings.GetQualityLevel()} | {Core.ScreenFit.Told}");
            yield return new WaitForSecondsRealtime(1f);
            Tell("as the player left it");
            ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, "fit.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            Settings settings = Settings.Get();
            settings.FullScreen = 1; // windows are left alone
            void Pick(int wide, int high) { settings.ResolutionWidth = wide; settings.ResolutionHeight = high; settings.Save(); Screen.SetResolution(wide, high, FullScreenMode.FullScreenWindow); }
            Pick(1280, 720);
            yield return new WaitForSecondsRealtime(3f);
            Tell("picked a smaller size");
            // As if the game was last played on another screen: now it has to take this one's size.
            PlayerPrefs.SetString("GameImprovements screen", "800x600");
            yield return new WaitForSecondsRealtime(3f);
            Tell("came from another screen");
        }

        private static class Native
        {
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            internal struct Mode
            {
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string device;
                public ushort spec, driver, size, extra; public uint fields; public int x, y; public uint turn, fixedOut;
                public short color, duplex, yres, tt, collate;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string form;
                public ushort log; public uint bits, wide, high, flags, hertz, a, b, c, d, e, f, g, h;
            }
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern bool EnumDisplaySettingsW(string? device, int which, ref Mode mode);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int ChangeDisplaySettingsExW(string? device, IntPtr mode, IntPtr window, uint flags, IntPtr more);
            [DllImport("user32.dll")] internal static extern int GetSystemMetrics(int what);
            [DllImport("win32u.dll")] internal static extern UIntPtr NtUserCallNoParam(uint code);
        }

        /// <summary>What Windows thinks of the screen, and what makes it look again.</summary>
        private IEnumerator Stale()
        {
            void Tell(string what)
            {
                Native.Mode m = default; m.size = (ushort)Marshal.SizeOf<Native.Mode>();
                string One(int which) => Native.EnumDisplaySettingsW(null, which, ref m) ? $"{m.wide}x{m.high}@{m.hertz}" : "none";
                string now = One(-1), saved = One(-2); int count = 0; bool ours = false;
                while (Native.EnumDisplaySettingsW(null, count, ref m)) { count++; ours |= m.wide == 1920 && m.high == 1080; }
                BotLab.Say($"STALE {what}: metrics {Native.GetSystemMetrics(0)}x{Native.GetSystemMetrics(1)}, now {now}, saved {saved}, {count} modes, 1920x1080 {ours}, unity {Screen.mainWindowDisplayInfo.width}x{Screen.mainWindowDisplayInfo.height}, window {Screen.width}x{Screen.height} {Screen.fullScreenMode}");
            }
            Tell("at the start");
            BotLab.Say($"STALE call 10 says {Native.NtUserCallNoParam(10)}");
            yield return new WaitForSecondsRealtime(1.5f);
            Tell("after call 10");
            BotLab.Say($"STALE test says {Native.ChangeDisplaySettingsExW(null, IntPtr.Zero, IntPtr.Zero, 2, IntPtr.Zero)}");
            BotLab.Say($"STALE change says {Native.ChangeDisplaySettingsExW(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero)}");
            yield return new WaitForSecondsRealtime(1.5f);
            Tell("after the change");
            yield return new WaitForSecondsRealtime(2f);
            Tell("later");
        }

        private IEnumerator Start()
        {
            if (BotLab.Order("size", "") is { Length: > 0 } size)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                int[] want = System.Array.ConvertAll(size.Split('x'), int.Parse);
                Screen.SetResolution(want[0], want[1], FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(1f);
                BotLab.Say($"screen is now {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            }
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(1.5f);
            if (BotLab.Order("stale", "") != "") { yield return Stale(); BotLab.Finish(); yield break; }
            if (BotLab.Order("fit", "") != "") { yield return Fit(); BotLab.Finish(); yield break; }
            AccessTools.Property(typeof(Core.Options), nameof(Core.Options.Again)).SetValue(null, false); // no replay over the photos
            if (BotLab.Order("mix", "") != "") { Mix(); BotLab.Finish(); yield break; }
            NamedSpriteList icons = SteamManager.instance.abilityIcons;
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            List<Player> players = PlayerHandler.Get().PlayerList();
            string[] kit = BotLab.Order("kit", "Grenade,Beam,Bow").Split(',');
            foreach (string level in BotLab.Order("levels", "2").Split(','))
            {
                players.Clear();
                for (int i = 0; i < 4; i++)
                {
                    var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true };
                    foreach (string name in kit) { NamedSprite pick = icons.sprites.First(a => a.name == name); player.Abilities.Add(pick.associatedGameObject); player.AbilityIcons.Add(pick.sprite); }
                    players.Add(player);
                }
                GameSession.Init();
                GameSession.SetCurrentLevel((byte)int.Parse(level));
                GameSessionHandler.LoadNextLevelScene();
                SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
                yield return null; yield return null; yield return null;
                while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded()) yield return null;
                yield return new WaitForSecondsRealtime(2.5f);
                if (BotLab.Order("list", "") != "") List();
                if (BotLab.Order("grow", "") is { Length: > 0 } grow) { yield return Grow(level, float.Parse(grow, System.Globalization.CultureInfo.InvariantCulture)); continue; }
                BotLab.Say($"level {level}: {1f / Time.smoothDeltaTime:0} pictures per second");
                ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"level{level}.png"));
                yield return null; yield return null;
                if (BotLab.Order("boom", "") != "")
                {
                    Vector2 at = Eyes.V(players[1].Position);
                    GameObject blast = Resources.FindObjectsOfTypeAll<Explosion>().First(e => e.name == BotLab.Order("boom", "") && !e.gameObject.scene.IsValid()).gameObject;
                    FixTransform.InstantiateFixed<Explosion>(blast.GetComponent<Explosion>(), (Vec2)(at + new Vector2(6f, 7f)));
                    for (int t = 0; t < 9; t++) yield return new WaitForFixedUpdate();
                    ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"level{level}-boom.png"));
                }
                yield return null; yield return null;
            }
            if (BotLab.Order("upload", "") != "") yield return Upload();
            if (BotLab.Order("slow", "") != "")
            {
                Looks.Lens.WatchAlways = true;
                foreach (int rate in new[] { 60, 40 })
                {
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = rate;
                    yield return new WaitForSecondsRealtime(9.5f);
                    BotLab.Say($"at {1f / Time.smoothDeltaTime:0} pictures per second it draws at {Looks.Lens.Size}x");
                    ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"rate{rate}.png"));
                    yield return null; yield return null;
                }
            }
            BotLab.Finish();
        }

        /// <summary>How long does the game stand still when a large picture goes to the graphics card, in one piece or in strips?</summary>
        private static IEnumerator Upload()
        {
            const int N = 2048, High = 128;
            byte[] pixels = new byte[N * N * 4];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)(i * 7 + i / 5000);
            float worst = 0f; var each = new List<string>();
            IEnumerator Watch(int frames, string what) { for (int i = 0; i < frames; i++) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > 0.022f) each.Add($"{what} {i}: {Time.unscaledDeltaTime * 1000f:0}"); } }
            for (int round = 0; round < 3; round++)
                for (int way = 0; way < 4; way++)
                {
                    yield return Watch(60, "rest"); worst = 0f; each.Clear();
                    Texture2D made;
                    if (way == 0) { made = new Texture2D(N, N, TextureFormat.RGBA32, false); made.LoadRawTextureData(pixels); made.Apply(false, true); }
                    else
                    {
                        if (way == 1) made = new Texture2D(N, N, TextureFormat.RGBA32, false);
                        else if (way == 2) made = new Texture2D(N, N, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, UnityEngine.Experimental.Rendering.TextureCreationFlags.DontInitializePixels | UnityEngine.Experimental.Rendering.TextureCreationFlags.DontUploadUponCreate);
                        else { made = new Texture2D(N, N, TextureFormat.RGBA32, false); made.Apply(false, true); }
                        yield return Watch(20, "made");
                        var strip = new Texture2D(N, High, TextureFormat.RGBA32, false);
                        byte[] some = new byte[N * High * 4];
                        yield return Watch(5, "strip");
                        for (int y = 0; y < N; y += High)
                        {
                            System.Buffer.BlockCopy(pixels, y * N * 4, some, 0, some.Length);
                            strip.LoadRawTextureData(some); strip.Apply(false, false);
                            Graphics.CopyTexture(strip, 0, 0, 0, 0, N, High, made, 0, 0, 0, y);
                            yield return Watch(1, "piece");
                        }
                        Destroy(strip);
                    }
                    yield return Watch(20, "after");
                    yield return new WaitForEndOfFrame();
                    RenderTexture sheet = RenderTexture.GetTemporary(N, N, 0, RenderTextureFormat.ARGB32);
                    Graphics.Blit(made, sheet);
                    RenderTexture.active = sheet;
                    var read = new Texture2D(N, N, TextureFormat.RGBA32, false);
                    read.ReadPixels(new Rect(0, 0, N, N), 0, 0);
                    RenderTexture.active = null;
                    byte[] back = read.GetRawTextureData(); int wrong = 0;
                    for (int i = 0; i < back.Length; i += 997) if (System.Math.Abs(back[i] - pixels[i]) > 1) wrong++;
                    RenderTexture.ReleaseTemporary(sheet); Destroy(read); Destroy(made);
                    BotLab.Say($"upload way {way}: worst {worst * 1000f:0} ms, wrong {wrong} of {back.Length / 997}; {string.Join(", ", each)}");
                }
        }

        /// <summary>Platforms as the growth ray leaves them, from close up.</summary>
        private static IEnumerator Grow(string level, float times)
        {
            StickyRoundedRectangle[] all = FindObjectsOfType<StickyRoundedRectangle>().Where(p => p.GetSpriteRenderer() != null).ToArray();
            Camera main = Camera.main;
            float dense = Screen.height / (main.orthographicSize * 2f);
            foreach (StickyRoundedRectangle p in all)
            {
                SpriteRenderer r = p.GetSpriteRenderer();
                if (r.sprite == null) continue;
                Material m = r.sharedMaterial;
                var maps = Enumerable.Range(0, m.shader.GetPropertyCount()).Where(i => m.shader.GetPropertyType(i) == ShaderPropertyType.Texture).Select(i => m.shader.GetPropertyName(i)).Where(n => m.GetTexture(n) != null).Select(n => { Texture t = m.GetTexture(n); return $"{n}={t.name} {t.width}x{t.height} {t.filterMode} mips {t.mipmapCount} {t.GetType().Name} tile {m.GetTextureScale(n)}"; });
                BotLab.Say($"platform {p.name} scale {r.transform.lossyScale.x:0.00} sprite {r.sprite.name} {r.sprite.texture.width}x{r.sprite.texture.height} ppu {r.sprite.pixelsPerUnit} readable {r.sprite.texture.isReadable} -> {r.sprite.texture.width / (r.sprite.bounds.size.x * r.transform.lossyScale.x) / dense:0.00} texels per screen pixel, shader {m.shader.name}, {string.Join("; ", maps)}; resizable {p.GetComponent<ResizablePlatform>() != null}");
                foreach (Camera c in p.GetComponentsInChildren<Camera>()) BotLab.Say($"   paint camera {c.targetTexture.width}x{c.targetTexture.height} {c.targetTexture.format} mask {c.cullingMask:x} clear {c.clearFlags} size {c.orthographicSize} msaa {c.targetTexture.antiAliasing}");
            }
            if (BotLab.Order("dump", "") != "")
            {
                var done = new HashSet<string>();
                foreach (StickyRoundedRectangle p in all)
                    foreach (SpriteRenderer r in p.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (r.sprite == null || !done.Add(r.name.Split('(')[0] + r.sprite.name + r.enabled + r.gameObject.activeInHierarchy)) continue;
                        Sprite s = r.sprite;
                        BotLab.Say($"part {p.name}/{r.name} layer {LayerMask.LayerToName(r.gameObject.layer)} on {r.enabled} {r.gameObject.activeInHierarchy} sprite {s.name} rect {s.rect} of {s.texture.width}x{s.texture.height} {s.texture.format} mips {s.texture.mipmapCount} packed {s.packed} pivot {s.pivot} border {s.border} mesh {s.vertices.Length} mode {r.drawMode} mask {r.maskInteraction} shader {r.sharedMaterial.shader.name} scale {r.transform.lossyScale} parts {string.Join(",", r.GetComponents<Component>().Select(c => c.GetType().Name))}");
                        RenderTexture sheet = RenderTexture.GetTemporary(s.texture.width, s.texture.height, 0, RenderTextureFormat.ARGB32);
                        Graphics.Blit(s.texture, sheet);
                        if (done.Add("sheet " + s.texture.name)) Save(sheet, "art-" + s.texture.name);
                        RenderTexture.ReleaseTemporary(sheet);
                    }
                BotLab.Say($"color space {QualitySettings.activeColorSpace}, readback {SystemInfo.supportsAsyncGPUReadback}, processors {SystemInfo.processorCount}");
            }
            Player me = PlayerHandler.Get().PlayerList()[0];
            StickyRoundedRectangle big = all.OrderBy(p => ((Vector2)p.transform.position - Eyes.V(me.Position)).magnitude).First();
            IEnumerator Photo(string name)
            {
                float size = main.orthographicSize; Vector3 at = main.transform.position;
                var follow = main.GetComponent<PlayerAverageCamera>(); follow.enabled = false;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"grow{level}-{name}-far.png"));
                yield return null;
                main.orthographicSize = size * 0.35f; Vector2 to = Eyes.V(me.Position); main.transform.position = new Vector3(to.x, to.y, at.z);
                yield return null; yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"grow{level}-{name}-near.png"));
                yield return null; yield return null;
                main.orthographicSize = size; main.transform.position = at; follow.enabled = true;
            }
            if (BotLab.Order("paint", "") != "")
            {
                // What does the platform's shader make of half-covered paint? Left to right the alpha goes from 0 to 1, in the upper half on purple, in the lower half on transparent black.
                RenderTexture sheet = big.GetComponentInChildren<Camera>().targetTexture;
                yield return new WaitForEndOfFrame();
                Save(sheet, $"sheet{level}");
                var ramp = new Texture2D(256, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                Color mine = me.Color.GetColor("_ShadowColor");
                for (int x = 0; x < 256; x++) for (int y = 0; y < 4; y++) ramp.SetPixel(x, y, y > 1 ? new Color(mine.r, mine.g, mine.b, x / 255f) : new Color(mine.r * x / 255f, mine.g * x / 255f, mine.b * x / 255f, x / 255f));
                ramp.Apply();
                Graphics.Blit(ramp, sheet);
                yield return Photo("ramp");
            }
            yield return Photo("before");
            if (BotLab.Order("place", "") != "")
            {
                StickyRoundedRectangle prefab = Resources.FindObjectsOfTypeAll<PlatformTransform>().First(p => p.platformPrefab != null).platformPrefab;
                Vec2 spot = me.Position + new Vec2((Fix)0L, (Fix)14L);
                StickyRoundedRectangle placed = FixTransform.InstantiateFixed(prefab, spot);
                placed.rr.Scale = Fix.One;
                placed.GetComponent<DPhysicsRoundedRect>().ManualInit();
                placed.GetComponent<SpriteRenderer>().color = me.Color.GetColor("_ShadowColor");
                placed.GetComponent<ResizablePlatform>().ResizePlatform((Fix)2L, (Fix)5L, (Fix)1L);
                all = all.Append(placed).ToArray();
                big = placed;
            }
            Looks.Grown.Off = true;
            for (int i = 0; i < 40; i++) { yield return new WaitForFixedUpdate(); foreach (StickyRoundedRectangle p in all) if (p != null && !p.IsDestroyed) p.GetGroundBody().Scale += (Fix)((times - 1f) / 40f); }
            yield return new WaitForSecondsRealtime(0.8f);
            Time.timeScale = 0f; // so both pictures show the same moment
            yield return Photo("stretched");
            Looks.Grown.Off = false;
            float since = Time.unscaledTime, worst = 0f; int frames = 0;
            var slow = new List<string>();
            while (Time.unscaledTime - since < 0.4f || (Looks.Grown.Busy && Time.unscaledTime - since < 8f)) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > 0.022f) slow.Add($"{Time.unscaledDeltaTime * 1000f:0} at {Time.unscaledTime:0.00}"); }
            BotLab.Say($"grown: {big.name} scale {big.transform.lossyScale.x:0.00}, sharp after {Time.unscaledTime - since:0.00} s, {frames} pictures, worst {worst * 1000f:0} ms; {Looks.Grown.State}; slow: {string.Join(", ", slow)}");
            yield return new WaitForSecondsRealtime(0.4f);
            foreach (StickyRoundedRectangle p in all)
            {
                if (p == null || p.IsDestroyed) continue;
                SpriteRenderer r = p.GetSpriteRenderer(); Camera c = p.GetComponentInChildren<Camera>();
                BotLab.Say($"  now {p.name} scale {r.transform.lossyScale.x:0.00} sprite {r.sprite.name} {r.sprite.texture.width}x{r.sprite.texture.height} ppu {r.sprite.pixelsPerUnit}, slime {(c == null || c.targetTexture == null ? "none" : c.targetTexture.width + "x" + c.targetTexture.height)}, same on it {(c != null && r.material.HasProperty("_SlimeRT") && r.material.GetTexture("_SlimeRT") == c.targetTexture)}, shader {r.sharedMaterial.shader.name}");
            }
            if (BotLab.Order("paint", "") != "") Save(big.GetComponentInChildren<PlatformSlimeTrailCamera>().GetComponent<Camera>().targetTexture, $"sheet{level}-after");
            yield return Photo("after");
            Time.timeScale = 1f;
            if (BotLab.Order("copy", "") != "")
            {
                DuplicatePlatformEffect prefab = Resources.FindObjectsOfTypeAll<DuplicatePlatformEffect>().First(e => !e.gameObject.scene.IsValid());
                DuplicatePlatformEffect effect = FixTransform.InstantiateFixed(prefab, big.rr.position);
                effect.Initialize(big, Vec2.up, Fix.One, 1);
                yield return new WaitForSecondsRealtime(2.2f);
                StickyRoundedRectangle copy = FindObjectsOfType<StickyRoundedRectangle>().First(p => !all.Contains(p) && p.GetSpriteRenderer() != null);
                foreach (StickyRoundedRectangle p in new[] { big, copy })
                {
                    Camera c = p.GetComponentInChildren<Camera>();
                    BotLab.Say($"  copy {p.name} scale {p.transform.lossyScale.x:0.00} sprite {p.GetSpriteRenderer().sprite.texture.width}, slime {c.targetTexture.width}x{c.targetTexture.height}, same on it {p.GetSpriteRenderer().material.GetTexture("_SlimeRT") == c.targetTexture}");
                    Save(c.targetTexture, $"slime-{(p == big ? "first" : "copy")}");
                }
                yield return Photo("copied");
                foreach (StickyRoundedRectangle p in all.Append(copy)) if (p != null && !p.IsDestroyed) p.GetGroundBody().Scale = Fix.One;
                yield return new WaitForSecondsRealtime(1.5f);
                BotLab.Say($"small again: sprite {big.GetSpriteRenderer().sprite.texture.width}, slime {big.GetComponentInChildren<Camera>().targetTexture.width}; {Looks.Grown.State}");
                yield return Photo("small");
            }
        }

        private static void Save(RenderTexture sheet, string name)
        {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = sheet;
            var read = new Texture2D(sheet.width, sheet.height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, sheet.width, sheet.height), 0, 0);
            RenderTexture.active = before;
            var alphas = new SortedDictionary<int, int>();
            foreach (Color32 c in read.GetPixels32()) { int a = c.a / 16 * 16; alphas[a] = alphas.TryGetValue(a, out int n) ? n + 1 : 1; }
            BotLab.Say($"{name} {sheet.width}x{sheet.height}: alpha {string.Join(", ", alphas.Select(p => p.Key + ":" + p.Value))}");
            File.WriteAllBytes(Path.Combine(BotLab.Folder, name + ".png"), read.EncodeToPNG());
        }

        /// <summary>What does the game's channel shader do with its numbers?</summary>
        private static void Mix()
        {
            foreach (string name in new[] { "Unlit/ColorChannelsSeparetely", "Custom/ColorSingleChannel", "Custom/WhiteToColA8", "Custom/CustomColourShader", "Custom/GrabInvert", "Hidden/BlitCopy", "Sprites/Default", "Legacy Shaders/Particles/Additive (Soft)", "Particles/Standard Unlit" })
                foreach (float a in new[] { 0f, 0.5f, 1f, 20f })
                {
                    Material m = new Material(Resources.FindObjectsOfTypeAll<Shader>().First(s => s.name == name));
                    foreach (string p in new[] { "_RedChannel", "_ColorMask", "_MainColor" }) m.SetVector(p, new Vector4(1f, -0.25f, 0f, a));
                    foreach (string p in new[] { "_GreenChannel", "_ShadowColor" }) m.SetVector(p, new Vector4(0f, 1f, 0f, a));
                    foreach (string p in new[] { "_BlueChannel", "_ReflectionColour" }) m.SetVector(p, new Vector4(0f, 0f, 1f, a));
                    var line = new List<string>();
                    foreach (Color c in new[] { new Color(0.8f, 0.4f, 0.2f, 1f), new Color(0.8f, 0.4f, 0.2f, 0.5f), new Color(0.1f, 0.1f, 0.1f, 1f) })
                        foreach (Color under in new[] { Color.black, new Color(0f, 0f, 1f, 1f) })
                        {
                            var dot = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                            dot.SetPixels(Enumerable.Repeat(c, 16).ToArray()); dot.Apply();
                            RenderTexture to = RenderTexture.GetTemporary(4, 4, 0, RenderTextureFormat.ARGB32);
                            RenderTexture.active = to; GL.Clear(false, true, under);
                            Graphics.Blit(dot, to, m);
                            RenderTexture.active = to;
                            var read = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                            read.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
                            Color got = read.GetPixel(1, 1);
                            line.Add($"({got.r:0.00} {got.g:0.00} {got.b:0.00} {got.a:0.00})");
                            RenderTexture.active = null; RenderTexture.ReleaseTemporary(to);
                        }
                    BotLab.Say($"mix {name} a{a}: {string.Join(" ", line)}");
                }
        }

        private static void List()
        {
            for (int q = 0; q < QualitySettings.names.Length; q++) { int now = QualitySettings.GetQualityLevel(); QualitySettings.SetQualityLevel(q); BotLab.Say($"quality {QualitySettings.names[q]}: mip {QualitySettings.globalTextureMipmapLimit} aa {QualitySettings.antiAliasing} aniso {QualitySettings.anisotropicFiltering} vsync {QualitySettings.vSyncCount} lod {QualitySettings.lodBias} soft {QualitySettings.softParticles}"); QualitySettings.SetQualityLevel(now); }
            BotLab.Say($"device {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceVersion}, color {QualitySettings.activeColorSpace}, pipeline {GraphicsSettings.currentRenderPipeline}, aa {QualitySettings.antiAliasing}, level {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync {QualitySettings.vSyncCount}, aniso {QualitySettings.anisotropicFiltering}, mip {QualitySettings.globalTextureMipmapLimit}, target {Application.targetFrameRate}, screen {Screen.width}x{Screen.height}");
            foreach (Camera c in Camera.allCameras.OrderBy(c => c.depth))
                BotLab.Say($"camera {c.name} depth {c.depth} mask {c.cullingMask:x} clear {c.clearFlags} hdr {c.allowHDR} msaa {c.allowMSAA} to {(c.targetTexture == null ? "screen" : c.targetTexture.name + " " + c.targetTexture.width + "x" + c.targetTexture.height + " " + c.targetTexture.format)} size {c.orthographicSize} parts {string.Join(",", c.GetComponents<Component>().Select(p => p.GetType().Name))}");
            foreach (Shader s in Resources.FindObjectsOfTypeAll<Shader>().OrderBy(s => s.name))
                BotLab.Say($"shader {s.name} ok {s.isSupported} queue {s.renderQueue} passes {s.passCount} props {string.Join(" ", Enumerable.Range(0, s.GetPropertyCount()).Select(i => s.GetPropertyName(i) + ":" + s.GetPropertyType(i).ToString().Substring(0, 1)))}");
            foreach (var group in FindObjectsOfType<Renderer>().Where(r => r.enabled).GroupBy(r => (r.sharedMaterial == null ? "none" : r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name) + " layer " + LayerMask.LayerToName(r.gameObject.layer) + " sort " + r.sortingLayerName + "/" + r.sortingOrder))
                BotLab.Say($"drawn {group.Key} x{group.Count()}: {string.Join(", ", group.Take(4).Select(r => r.name + " z" + r.transform.position.z.ToString("0")))}");
        }
    }
}
