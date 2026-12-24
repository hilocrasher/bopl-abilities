using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using GameImprovements.Looks;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameImprovements.Extras
{
    /// <summary>
    /// The last hit of a round once more, slower and closer. It keeps the finished pictures of the last moment and plays them on
    /// top of everything, like a film. The match below goes on as always, so this can't put an online match out of step, and
    /// nobody waits longer for the next round.
    /// </summary>
    internal static class FinalKill
    {
        private const float Before = 0.95f, After = 0.58f, Starts = 0.62f, Closest = 0.42f, SkipFrom = 0.7f;
        private const int Most = 108, People = 8;

        /// <summary>One picture of the match: which part of the world it shows, and where everybody was.</summary>
        private sealed class Shot
        {
            internal RenderTexture Film = null!;
            internal float At, Tall;
            internal Rect Part;
            internal readonly Vector2[] Where = new Vector2[People];
        }

        private static readonly List<Shot> film = new List<Shot>(), spare = new List<Shot>();
        private static readonly List<(string name, float at)> heard = new List<(string, float)>();
        private static readonly float[] outAt = new float[People];
        private static readonly Vector2[] spot = new Vector2[People];
        private static RenderTexture? desk;
        private static Material? copy, grain;
        private static RenderTextureFormat format;
        private static int width, height, most;

        private static Player? victim;
        private static float killedAt, endedAt = -1f, clock, shown;
        private static bool done, jumping, small, draw;
        private static Vector2 look;
        private static int played, nextSound, said;

        private static GameObject? screen;
        private static RawImage back = null!, front = null!;
        private static RectTransform top = null!, bottom = null!, sign = null!;
        private static Image flash = null!;
        private static CanvasGroup all = null!;
        private static TextMeshProUGUI title = null!, hint = null!;
        private static AudioSource[] voices = new AudioSource[0];

        internal static bool Playing { get; private set; }
        internal static int Shown { get; private set; } // for tests
        internal static string State => $"{film.Count} pictures of {width}x{height} {format}, clock {clock:0.00}, shown {shown:0.00}, played {played}, {said} sounds, \"{(title == null ? "" : title.text)}\"";

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Heard));
            harmony.PatchAll(typeof(Quiet));
            Stage.Every("final kill", Tick);
        }

        // ---- recording

        private static bool Worth => Options.Again && !GameSession.inMenus && !GameLobby.isPlayingAReplay && PlayerHandler.Get().NumberOfPlayers() > 1;

        /// <summary>Called by the camera with every finished picture, before it goes to the screen.</summary>
        internal static void Keep(RenderTexture picture, Material? rich, Camera eye)
        {
            if (Playing || !Worth || GameSessionHandler.GameIsPaused && endedAt < 0f || endedAt >= 0f && Time.time > killedAt + After + 0.05f) return;
            float now = Time.time;
            if (film.Count > 0 && now - film[film.Count - 1].At < 0.0145f) return;
            try { Take(picture, rich, eye, now); }
            catch (Exception e) { Plugin.Once("final kill picture", e); }
        }

        private static void Take(RenderTexture picture, Material? rich, Camera eye, float now)
        {
            float tall = eye.orthographicSize * 2f, wide = tall * eye.aspect;
            Vector2 middle = eye.transform.position;
            var full = new Rect(middle.x - wide / 2f, middle.y - tall / 2f, wide, tall);

            // Only the part around those who can still be hit, so there is more detail left when it comes closer.
            List<Player> players = PlayerHandler.Get().PlayerList();
            Rect part = default;
            bool any = false;
            for (int i = 0; i < players.Count && i < People; i++)
            {
                if (players[i].IsAlive) { spot[i] = Eyes.V(players[i].Position); outAt[i] = now; }
                if (now - outAt[i] > After + 0.2f) continue;
                Rect near = Around(spot[i], Closest * 1.12f, full);
                part = any ? Rect.MinMaxRect(Mathf.Min(part.xMin, near.xMin), Mathf.Min(part.yMin, near.yMin), Mathf.Max(part.xMax, near.xMax), Mathf.Max(part.yMax, near.yMax)) : near;
                any = true;
            }
            if (!any) return;
            float share = Mathf.Min(1f, Mathf.Max(part.width / wide, part.height / tall));
            part = Around(part.center, share, full);

            Size();
            Shot shot = Next();
            shot.At = now;
            shot.Tall = tall;
            shot.Part = part;
            Array.Copy(spot, shot.Where, People);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(picture, desk, new Vector2(part.width / wide, part.height / tall), new Vector2((part.xMin - full.xMin) / wide, (part.yMin - full.yMin) / tall));
            if (format == RenderTextureFormat.RGB565 && grain != null)
            {
                // Half as much memory per picture, and a bit of grain so the sky gets no stripes.
                RenderTexture.active = desk;
                grain.mainTextureOffset = new Vector2(UnityEngine.Random.value, UnityEngine.Random.value);
                Lens.Cover(grain, Color.white);
            }
            RenderTexture.active = shot.Film;
            GL.Clear(false, true, Color.black); // the mixer lets the old picture shine through dark spots
            Graphics.Blit(desk, shot.Film, rich ?? copy);
            RenderTexture.active = before;
            film.Add(shot);
        }

        /// <summary>A part of the view with the same shape, this big, as close to that place as the edges allow.</summary>
        private static Rect Around(Vector2 at, float share, Rect full)
        {
            float w = full.width * share, h = full.height * share;
            return new Rect(Mathf.Clamp(at.x - w / 2f, full.xMin, full.xMax - w), Mathf.Clamp(at.y - h / 2f, full.yMin, full.yMax - h), w, h);
        }

        private static Shot Next()
        {
            float old = Time.time - Before - After - 0.3f;
            while (film.Count > 0 && (film.Count >= most || film[0].At < old)) { spare.Add(film[0]); film.RemoveAt(0); }
            if (spare.Count > 0) { Shot again = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); return again; }
            var made = new RenderTexture(width, height, 0, format) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            made.Create();
            return new Shot { Film = made };
        }

        /// <summary>As sharp as the memory of the graphics card allows, without ever taking much of it.</summary>
        private static void Size()
        {
            int tall = Mathf.Min(Screen.height, Lens.Struggles ? 540 : 1080);
            if (desk != null && small == Lens.Struggles && Mathf.Abs((float)width / height - (float)Screen.width / Screen.height) < 0.01f) return;
            Free();
            small = Lens.Struggles;
            format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB565) ? RenderTextureFormat.RGB565 : RenderTextureFormat.ARGB32;
            float each = format == RenderTextureFormat.RGB565 ? 2f : 4f, budget = Mathf.Clamp(SystemInfo.graphicsMemorySize / 10f, 96f, 300f) * 1048576f, shape = (float)Screen.width / Screen.height;
            most = Most;
            height = Mathf.Min(tall, Mathf.FloorToInt(Mathf.Sqrt(budget / most / each / shape)));
            width = Mathf.RoundToInt(height * shape);
            desk = Picture.Sheet(width, height, 0, false);
            if (copy == null) copy = Picture.Paint("Hidden/BlitCopy");
            if (grain != null) return;
            grain = Picture.Paint("Legacy Shaders/Particles/Additive (Soft)");
            if (grain == null) return;
            var noise = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            var pixels = new Color32[256 * 256];
            var dice = new System.Random(5);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32((byte)dice.Next(9), (byte)dice.Next(5), (byte)dice.Next(9), 255);
            noise.SetPixels32(pixels);
            noise.Apply();
            grain.mainTexture = noise;
            grain.mainTextureScale = new Vector2(width / 256f, height / 256f);
            Plugin.Log.LogInfo($"Final kill: {most} pictures of {width}x{height}, {format}");
        }

        private static void Free()
        {
            foreach (Shot shot in film.Concat(spare)) { shot.Film.Release(); UnityEngine.Object.Destroy(shot.Film); }
            film.Clear();
            spare.Clear();
            if (desk != null) { desk.Release(); UnityEngine.Object.Destroy(desk); desk = null; }
        }

        [HarmonyPatch]
        private static class Heard
        {
            private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(AudioManager), nameof(AudioManager.Play), new[] { typeof(string), typeof(float) });
                yield return AccessTools.Method(typeof(AudioManager), nameof(AudioManager.Play), new[] { typeof(string), typeof(float), typeof(float) });
                yield return AccessTools.Method(typeof(AudioManager), nameof(AudioManager.PlayInterruptable));
            }

            private static void Postfix(string __0, object __result)
            {
                if (GameSession.inMenus || __0 == null) return;
                if (Playing)
                {
                    // What happens behind the film is not heard, only the way to the next round.
                    if (__0 != "startGame" && __0 != "return" && (__result is InterruptableAudio some ? some.source : __result as AudioSource) is { } source && source != null) source.Stop();
                    return;
                }
                if (heard.Count > 60) heard.RemoveRange(0, 30);
                heard.Add((__0, Time.time));
            }
        }

        /// <summary>The platforms leave with a whoosh behind the film, where nobody sees them.</summary>
        [HarmonyPatch(typeof(AudioManager), nameof(AudioManager.PlayPrefixWithInterrupts))]
        private static class Quiet
        {
            private static bool Prefix() => !Playing;
        }

        // ---- playing

        private static void Tick()
        {
            if (!Worth)
            {
                if (Playing) Stop();
                if (GameSession.inMenus && desk != null) Free(); // the menus don't need any of this
                endedAt = -1f; done = false;
                return;
            }
            if (!GameSessionHandler.HasGameEnded())
            {
                if (Playing) Stop();
                if (endedAt >= 0f) { endedAt = -1f; foreach (Shot shot in film) spare.Add(shot); film.Clear(); heard.Clear(); }
                done = false;
                return;
            }
            if (endedAt < 0f)
            {
                endedAt = Time.time;
                victim = Feed.Last == null ? null : PlayerHandler.Get().GetPlayer(Feed.Last.Victim);
                killedAt = Feed.Last?.At ?? -99f;
                draw = PlayerHandler.Get().TeamsLeft() == 0;
                jumping = true;
            }
            if (Playing) { Play(); return; }
            if (done || Time.time < endedAt + Starts) return;
            done = true;
            // Somebody who left, or a round that ended without a hit, is nothing to look at.
            if (victim == null || endedAt - killedAt > 1f || film.Count < 12 || film[0].At > killedAt - 0.4f || MenuOpen()) return;
            Begin();
        }

        private static bool MenuOpen() => PlayerHandler.Get().PlayerList().Any(p => p.IsLocalPlayer && BotMatch.Of(p) == null && p.ignoreAllInputs);

        private static bool Jumps() => PlayerHandler.Get().PlayerList().Any(p => p.IsLocalPlayer && BotMatch.Of(p) == null && (p.JumpButton_isDown_RAW() || p.StartButton_isDown_RAW()));

        private static void Begin()
        {
            if (screen == null) Build();
            Playing = true;
            Shown++;
            played = nextSound = said = 0;
            shown = 0f;
            clock = Mathf.Max(film[0].At, killedAt - Before);
            while (nextSound < heard.Count && heard[nextSound].at < clock) nextSound++;
            look = Spot(film[0]);
            for (int i = sign.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(sign.GetChild(i).gameObject);
            RectTransform pill = Feed.Pill(sign, Feed.Last!);
            pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(0.5f, 0.5f);
            pill.anchoredPosition = Vector2.zero;
            pill.localScale = Vector3.one * 1.55f;
            title.text = draw ? "draw" : Feed.Last!.Water && Feed.Last.Killer == 0 ? "final splash" : Feed.Last.Killer == 0 || Feed.Last.Killer == Feed.Last.Victim ? "final oops" : "final kill";
            screen!.SetActive(true);
            Play();
        }

        private static Vector2 Spot(Shot shot)
        {
            int i = PlayerHandler.Get().PlayerList().IndexOf(victim!);
            return i < 0 || i >= People ? shot.Part.center : shot.Where[i];
        }

        /// <summary>How fast the film runs: almost as it was, very slow around the hit, and a bit faster again at the end.</summary>
        private static float Speed(float at)
        {
            float t = at - killedAt;
            if (t < 0f) return Mathf.Lerp(1f, 0.24f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.45f, -0.18f, t)));
            return Mathf.Lerp(0.24f, 0.62f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.4f, t)));
        }

        private static void Play()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            shown += step;
            bool jump = Jumps();
            if (shown > SkipFrom && jump && !jumping || MenuOpen()) { Stop(); return; }
            jumping = jump;
            clock += Speed(clock) * step;
            float end = Mathf.Min(film[film.Count - 1].At, killedAt + After), last = Mathf.InverseLerp(end - 0.1f, end, clock);
            if (clock >= end) { Stop(); return; }

            int i = played;
            while (i < film.Count - 2 && film[i + 1].At <= clock) i++;
            played = i;
            Shot a = film[i], b = film[i + 1];
            float mix = Mathf.InverseLerp(a.At, b.At, clock);

            // From everybody who was still in it to the one who gets hit. Both views lie inside the picture, so what's between does too.
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(killedAt - Before + 0.08f, killedAt - 0.2f, clock));
            float tall = Mathf.Lerp(a.Tall, b.Tall, mix), share = Mathf.Lerp(Closest * 1.1f, Closest, Mathf.InverseLerp(killedAt - 0.2f, killedAt + After, clock));
            Vector2 goal = Vector2.Lerp(Spot(a), Spot(b), mix);
            look = Vector2.Lerp(look, goal, 1f - Mathf.Exp(-9f * step));
            float h = tall * share, w = h * width / height;
            Vector2 centre = Vector2.Lerp(Vector2.Lerp(a.Part.center, b.Part.center, mix), look, close);
            h = Mathf.Lerp(Mathf.Lerp(a.Part.height, b.Part.height, mix), h, close);
            w = h * width / height;
            var view = new Rect(centre.x - w / 2f, centre.y - h / 2f, w, h);
            Show(back, a, view);
            Show(front, b, view);
            bool gap = b.At - a.At > 0.045f; // the game stopped for a moment here: no double pictures
            front.color = new Color(1f, 1f, 1f, gap ? Mathf.Round(mix) : Mathf.Clamp01((mix - 0.5f) * 1.6f + 0.5f));

            while (nextSound < heard.Count && heard[nextSound].at <= clock) Say(heard[nextSound++].name, Mathf.Lerp(0.55f, 1f, Speed(clock)));

            float come = 1f - Mathf.Pow(1f - Mathf.Clamp01(shown / 0.28f), 3f);
            top.anchoredPosition = new Vector2(0f, Mathf.Lerp(top.sizeDelta.y, 0f, come));
            bottom.anchoredPosition = new Vector2(0f, Mathf.Lerp(-bottom.sizeDelta.y, 0f, come));
            sign.anchoredPosition = new Vector2(0f, Mathf.Lerp(-160f, 74f, 1f - Mathf.Pow(1f - Mathf.Clamp01((shown - 0.12f) / 0.35f), 3f)));
            hint.color = new Color(1f, 1f, 1f, 0.6f * Mathf.InverseLerp(SkipFrom - 0.25f, SkipFrom, shown));
            flash.color = new Color(1f, 1f, 1f, 0.85f * Mathf.Clamp01(1f - shown / 0.2f));
            all.alpha = 1f - last;
        }

        private static void Show(RawImage image, Shot shot, Rect view)
        {
            image.texture = shot.Film;
            float w = Mathf.Min(1f, view.width / shot.Part.width), h = Mathf.Min(1f, view.height / shot.Part.height);
            image.uvRect = new Rect(Mathf.Clamp((view.xMin - shot.Part.xMin) / shot.Part.width, 0f, 1f - w), Mathf.Clamp((view.yMin - shot.Part.yMin) / shot.Part.height, 0f, 1f - h), w, h);
        }

        /// <summary>The same sound once more, deeper. It has its own voices, so the game's own sounds are left alone.</summary>
        private static void Say(string name, float pitch)
        {
            AudioManager box = AudioManager.Get();
            if (box == null || box.sounds == null) return;
            foreach (var sound in box.sounds)
            {
                if (sound.name != name || sound.loop || sound.source == null || sound.source.clip == null) continue;
                AudioSource voice = voices.FirstOrDefault(v => !v.isPlaying) ?? voices[0];
                voice.outputAudioMixerGroup = sound.source.outputAudioMixerGroup;
                voice.clip = sound.source.clip;
                voice.volume = sound.source.volume * 0.8f;
                voice.pitch = sound.pitch * pitch;
                voice.Play();
                said++;
                return;
            }
        }

        private static void Stop()
        {
            Playing = false;
            if (screen != null) screen.SetActive(false);
            back.texture = front.texture = null;
            foreach (AudioSource voice in voices) voice.Stop();
        }

        private static void Build()
        {
            screen = new GameObject("final kill", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            UnityEngine.Object.DontDestroyOnLoad(screen);
            Canvas canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            CanvasScaler scale = screen.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1920f, 1080f);
            scale.matchWidthOrHeight = 1f;
            all = screen.GetComponent<CanvasGroup>();
            all.blocksRaycasts = false;
            RectTransform Sheet(string name, Transform parent)
            {
                var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
                rect.SetParent(parent, false);
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                return rect;
            }
            back = Sheet("film", screen.transform).gameObject.AddComponent<RawImage>();
            front = Sheet("film next", screen.transform).gameObject.AddComponent<RawImage>();
            back.raycastTarget = front.raycastTarget = false;
            var night = new Color(0.07f, 0.1f, 0.22f, 1f);
            RectTransform Bar(string name, float side)
            {
                RectTransform rect = Sheet(name, screen!.transform);
                rect.anchorMin = new Vector2(0f, side); rect.anchorMax = new Vector2(1f, side); rect.pivot = new Vector2(0.5f, side);
                rect.sizeDelta = new Vector2(0f, 92f);
                Image image = rect.gameObject.AddComponent<Image>();
                image.color = night;
                image.raycastTarget = false;
                return rect;
            }
            top = Bar("top", 1f);
            bottom = Bar("bottom", 0f);
            TextMeshProUGUI Words(string name, Transform parent, float size, TextAlignmentOptions side)
            {
                RectTransform rect = Sheet(name, parent);
                rect.offsetMin = new Vector2(40f, 0f); rect.offsetMax = new Vector2(-40f, 0f);
                var words = rect.gameObject.AddComponent<TextMeshProUGUI>();
                TMP_FontAsset? font = Note.Font();
                if (font != null) words.font = font;
                words.fontSize = size;
                words.alignment = side;
                words.enableWordWrapping = false;
                words.raycastTarget = false;
                return words;
            }
            title = Words("title", top, 58f, TextAlignmentOptions.Center);
            hint = Words("hint", bottom, 30f, TextAlignmentOptions.Right);
            hint.text = "jump to skip";
            sign = Sheet("who", screen.transform);
            sign.anchorMin = sign.anchorMax = sign.pivot = new Vector2(0.5f, 0f);
            sign.sizeDelta = new Vector2(400f, 100f);
            flash = Sheet("flash", screen.transform).gameObject.AddComponent<Image>();
            flash.raycastTarget = false;
            voices = Enumerable.Range(0, 6).Select(_ => { AudioSource v = screen!.AddComponent<AudioSource>(); v.playOnAwake = false; return v; }).ToArray();
        }
    }
}
