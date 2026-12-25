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
        private const float Before = 0.95f, After = 0.58f, Starts = 0.62f, SkipFrom = 0.7f, NearFrom = 0.42f, Room = 1.25f;
        private const int Most = 136, People = 8;

        /// <summary>One moment of the match: the view around everybody who can still be hit, and a close-up of each of them.</summary>
        private sealed class Shot
        {
            internal float At, Tall;
            internal RenderTexture? Film;
            internal Rect Part;
            internal readonly List<Near> Close = new List<Near>();
            internal readonly Vector2[] Where = new Vector2[People];
            internal Near? Of(int who) { foreach (Near near in Close) if (near.Who == who) return near; return null; }
        }

        private sealed class Near { internal int Who; internal RenderTexture Film = null!; internal Rect Part; }

        private static readonly List<Shot> film = new List<Shot>();
        private static readonly Stack<RenderTexture> spare = new Stack<RenderTexture>();
        private static readonly List<(string name, float at)> heard = new List<(string, float)>();
        private static readonly float[] outAt = new float[People];
        private static readonly Vector2[] spot = new Vector2[People];
        private static readonly RenderTexture?[] desk = new RenderTexture?[2];
        private static readonly RenderTexture?[] onDesk = new RenderTexture?[2];
        private static Material? grain, mixer;
        private static RenderTextureFormat format;
        private static int width, height, made;
        private static float closest = 0.42f;

        private static Player? victim;
        private static float killedAt, endedAt = -1f, clock, shown, begun;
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
        internal static string State => $"{film.Count} moments, {made} pictures of {width}x{height} {format}, clock {clock:0.00}, shown {shown:0.00}, played {played}, {said} sounds, \"{(title == null ? "" : title.text)}\"";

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
            closest = Mathf.Max(0.42f, Screen.width / (1.6f * picture.width)); // only as close as there is something to see
            mixer = rich;
            Size();
            Tidy(now);

            var shot = new Shot { At = now, Tall = tall };
            List<Player> players = PlayerHandler.Get().PlayerList();
            Rect part = default;
            bool any = false;
            int alive = 0;
            for (int i = 0; i < players.Count && i < People; i++)
            {
                if (players[i].IsAlive) { spot[i] = Eyes.V(players[i].Position); outAt[i] = now; alive++; }
                if (now - outAt[i] > After + 0.2f) continue;
                Rect near = Around(spot[i], closest * 1.12f, full);
                part = any ? Rect.MinMaxRect(Mathf.Min(part.xMin, near.xMin), Mathf.Min(part.yMin, near.yMin), Mathf.Max(part.xMax, near.xMax), Mathf.Max(part.yMax, near.yMax)) : near;
                any = true;
            }
            if (!any) return;
            Array.Copy(spot, shot.Where, People);
            RenderTexture before = RenderTexture.active;
            if (format == RenderTextureFormat.RGB565 && grain != null)
            {
                // Two bytes for every point instead of four, and a bit of grain so the sky gets no stripes.
                RenderTexture.active = picture;
                grain.mainTextureScale = new Vector2(picture.width / 512f, picture.height / 512f);
                grain.mainTextureOffset = new Vector2(UnityEngine.Random.value, UnityEngine.Random.value);
                Lens.Cover(grain, Color.white);
            }
            // Close-ups: of the last two, and after the hit only of the one who got it.
            if (!small)
                for (int i = 0; i < players.Count && i < People; i++)
                {
                    if (endedAt >= 0f ? players[i] != victim : alive > 2 || !players[i].IsAlive) continue;
                    if (!(Sheet() is { } sheet)) break;
                    var near = new Near { Who = i, Film = sheet, Part = Around(spot[i], closest * Room, full) };
                    Copy(picture, sheet, near.Part, full);
                    shot.Close.Add(near);
                }
            if ((endedAt < 0f || shot.Close.Count == 0) && Sheet() is { } whole)
            {
                shot.Film = whole;
                shot.Part = Around(part.center, Mathf.Min(1f, Mathf.Max(part.width / wide, part.height / tall)), full);
                Copy(picture, whole, shot.Part, full);
            }
            RenderTexture.active = before;
            if (shot.Film != null || shot.Close.Count > 0) film.Add(shot);
        }

        private static void Copy(RenderTexture from, RenderTexture to, Rect part, Rect full) =>
            Graphics.Blit(from, to, new Vector2(part.width / full.width, part.height / full.height), new Vector2((part.xMin - full.xMin) / full.width, (part.yMin - full.yMin) / full.height));

        /// <summary>A part of the view with the same shape, this big, as close to that place as the edges allow.</summary>
        private static Rect Around(Vector2 at, float share, Rect full)
        {
            share = Mathf.Min(1f, share);
            float w = full.width * share, h = full.height * share;
            return new Rect(Mathf.Clamp(at.x - w / 2f, full.xMin, full.xMax - w), Mathf.Clamp(at.y - h / 2f, full.yMin, full.yMax - h), w, h);
        }

        /// <summary>Gives back every picture the film can't need any more.</summary>
        private static void Tidy(float now)
        {
            float hit = endedAt >= 0f ? killedAt : now;
            int who = endedAt >= 0f && victim != null ? PlayerHandler.Get().PlayerList().IndexOf(victim) : -1;
            for (int i = film.Count - 1; i >= 0; i--)
            {
                Shot shot = film[i];
                for (int k = shot.Close.Count - 1; k >= 0; k--)
                    if (shot.At < hit - NearFrom - 0.05f || who >= 0 && shot.Close[k].Who != who) { spare.Push(shot.Close[k].Film); shot.Close.RemoveAt(k); }
                if (shot.At >= hit - Before - 0.06f) continue;
                if (shot.Film != null) spare.Push(shot.Film);
                film.RemoveAt(i);
            }
        }

        private static RenderTexture? Sheet()
        {
            if (spare.Count > 0) return spare.Pop();
            if (made >= Most) return null;
            made++;
            var sheet = new RenderTexture(width, height, 0, format) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            sheet.Create();
            return sheet;
        }

        /// <summary>As sharp as the memory of the graphics card allows, without ever taking much of it.</summary>
        private static void Size()
        {
            if (height > 0 && small == Lens.Struggles && Mathf.Abs((float)width / height - (float)Screen.width / Screen.height) < 0.01f) return;
            Free();
            small = Lens.Struggles;
            format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB565) ? RenderTextureFormat.RGB565 : RenderTextureFormat.ARGB32;
            float each = format == RenderTextureFormat.RGB565 ? 2f : 4f, budget = Mathf.Clamp(SystemInfo.graphicsMemorySize / 10f, 96f, 480f) * 1048576f, shape = (float)Screen.width / Screen.height;
            height = Mathf.Min(Mathf.Min(Screen.height, small ? 540 : 1080), Mathf.FloorToInt(Mathf.Sqrt(budget / Most / each / shape)));
            width = Mathf.RoundToInt(height * shape);
            Plugin.Log.LogInfo($"Final kill: pictures of {width}x{height}, {format}");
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
        }

        private static void Empty()
        {
            foreach (Shot shot in film) { if (shot.Film != null) spare.Push(shot.Film); foreach (Near near in shot.Close) spare.Push(near.Film); }
            film.Clear();
        }

        private static void Free()
        {
            Empty();
            foreach (RenderTexture sheet in spare) { sheet.Release(); UnityEngine.Object.Destroy(sheet); }
            spare.Clear();
            made = width = height = 0;
            for (int i = 0; i < desk.Length; i++) { if (desk[i] != null) { desk[i]!.Release(); UnityEngine.Object.Destroy(desk[i]); } desk[i] = onDesk[i] = null; }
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
                if (GameSession.inMenus && height > 0) Free(); // the menus don't need any of this
                endedAt = -1f; done = false;
                return;
            }
            if (!GameSessionHandler.HasGameEnded())
            {
                if (Playing) Stop();
                if (endedAt >= 0f) { endedAt = -1f; Empty(); heard.Clear(); }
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
            begun = Time.unscaledTime;
            clock = Mathf.Max(film[0].At, killedAt - Before);
            while (nextSound < heard.Count && heard[nextSound].at < clock) nextSound++;
            look = Spot(film[0]);
            for (int i = sign.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(sign.GetChild(i).gameObject);
            RectTransform pill = Feed.Pill(sign, Feed.Last!);
            pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(0.5f, 0.5f);
            pill.anchoredPosition = Vector2.zero;
            pill.localScale = Vector3.one * 1.55f;
            title.text = draw ? "draw" : Feed.Last!.Killer == 0 && Feed.Last.Fall != Feed.Fall.No ? Feed.Last.Fall switch { Feed.Fall.Space => "lost in space", Feed.Fall.Away => "final flight", _ => "final splash" } : Feed.Last.Killer == 0 || Feed.Last.Killer == Feed.Last.Victim ? "final oops" : "final kill";
            screen!.SetActive(true);
            Play();
        }

        private static Vector2 Spot(Shot shot)
        {
            int i = PlayerHandler.Get().PlayerList().IndexOf(victim!);
            return i < 0 || i >= People ? shot.Film != null ? shot.Part.center : shot.Close[0].Part.center : shot.Where[i];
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
            if (clock >= end || Time.unscaledTime - begun > 3.45f) { Stop(); return; } // nobody waits for it, not even on a slow computer

            int i = played;
            while (i < film.Count - 2 && film[i + 1].At <= clock) i++;
            played = i;
            Shot a = film[i], b = film[i + 1];
            float mix = Mathf.InverseLerp(a.At, b.At, clock);

            // From everybody who was still in it to the one who gets hit.
            int who = PlayerHandler.Get().PlayerList().IndexOf(victim!);
            Near? nearA = a.Of(who), nearB = b.Of(who);
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(killedAt - Before + 0.08f, killedAt - 0.2f, clock));
            float tall = Mathf.Lerp(a.Tall, b.Tall, mix), h = tall * Mathf.Lerp(closest * 1.1f, closest, Mathf.InverseLerp(killedAt - 0.2f, killedAt + After, clock));
            look = Vector2.Lerp(look, Vector2.Lerp(Spot(a), Spot(b), mix), 1f - Mathf.Exp(-9f * step));
            Vector2 centre = look;
            if (close < 1f && a.Film != null && b.Film != null)
            {
                centre = Vector2.Lerp(Vector2.Lerp(a.Part.center, b.Part.center, mix), look, close);
                h = Mathf.Lerp(Mathf.Lerp(a.Part.height, b.Part.height, mix), h, close);
            }
            bool sharp = nearA != null && nearB != null && (h < Mathf.Min(nearA.Part.height, nearB.Part.height) * 0.995f || a.Film == null || b.Film == null);
            Rect partA = sharp || a.Film == null ? nearA!.Part : a.Part, partB = sharp || b.Film == null ? nearB!.Part : b.Part;
            // Both pictures have to show the same place, so the view stays inside both of them.
            h = Mathf.Min(h, Mathf.Min(partA.height, partB.height));
            float w = h * width / height;
            centre.x = Between(centre.x, Mathf.Max(partA.xMin, partB.xMin) + w / 2f, Mathf.Min(partA.xMax, partB.xMax) - w / 2f);
            centre.y = Between(centre.y, Mathf.Max(partA.yMin, partB.yMin) + h / 2f, Mathf.Min(partA.yMax, partB.yMax) - h / 2f);
            var view = new Rect(centre.x - w / 2f, centre.y - h / 2f, w, h);
            RenderTexture filmA = sharp || a.Film == null ? nearA!.Film : a.Film, filmB = sharp || b.Film == null ? nearB!.Film : b.Film;
            Show(back, Mixed(filmA, filmB), partA, view);
            Show(front, Mixed(filmB, filmA), partB, view);
            bool gap = b.At - a.At > 0.045f; // the game stopped for a moment here: no double pictures. Otherwise a short change, since a long one looks like seeing double
            front.color = new Color(1f, 1f, 1f, gap ? Mathf.Round(mix) : Mathf.Clamp01((mix - 0.5f) * 3.6f + 0.5f));

            while (nextSound < heard.Count && heard[nextSound].at <= clock) Say(heard[nextSound++].name, Mathf.Lerp(0.55f, 1f, Speed(clock)));

            float come = 1f - Mathf.Pow(1f - Mathf.Clamp01(shown / 0.28f), 3f);
            top.anchoredPosition = new Vector2(0f, Mathf.Lerp(top.sizeDelta.y, 0f, come));
            bottom.anchoredPosition = new Vector2(0f, Mathf.Lerp(-bottom.sizeDelta.y, 0f, come));
            sign.anchoredPosition = new Vector2(0f, Mathf.Lerp(-160f, 74f, 1f - Mathf.Pow(1f - Mathf.Clamp01((shown - 0.12f) / 0.35f), 3f)));
            hint.color = new Color(1f, 1f, 1f, 0.6f * Mathf.InverseLerp(SkipFrom - 0.25f, SkipFrom, shown));
            flash.color = new Color(1f, 1f, 1f, 0.85f * Mathf.Clamp01(1f - shown / 0.2f));
            all.alpha = 1f - last;
        }

        private static float Between(float value, float least, float most) => least > most ? (least + most) / 2f : Mathf.Clamp(value, least, most);

        /// <summary>The picture with the stronger colors. The other one stays on its desk, because the next moment needs it again.</summary>
        private static Texture Mixed(RenderTexture picture, RenderTexture other)
        {
            if (mixer == null) return picture;
            for (int i = 0; i < desk.Length; i++) if (desk[i] != null && onDesk[i] == picture) return desk[i]!;
            int free = onDesk[0] == other ? 1 : 0;
            if (desk[free] == null) desk[free] = Picture.Sheet(width, height, 0, false);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = desk[free];
            GL.Clear(false, true, Color.black); // the mixer lets what was there before shine through dark spots
            Graphics.Blit(picture, desk[free], mixer);
            RenderTexture.active = before;
            onDesk[free] = picture;
            return desk[free]!;
        }

        private static void Show(RawImage image, Texture picture, Rect part, Rect view)
        {
            image.texture = picture;
            image.uvRect = new Rect((view.xMin - part.xMin) / part.width, (view.yMin - part.yMin) / part.height, view.width / part.width, view.height / part.height);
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
            onDesk[0] = onDesk[1] = null;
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
