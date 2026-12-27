using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// A little film of the ability with its parts, with the pictures the game itself uses: what you turn into, what
    /// flies, and what happens to the other one. It's drawn, not played, so nothing in it can touch the match.
    /// </summary>
    internal sealed class Preview
    {
        /// <summary>How something gets to the other one.</summary>
        private enum Way { Shot, Lob, Ray, Charge, Dig, Slam, Above, Around, Own }
        /// <summary>What then happens to them.</summary>
        private enum Fate { None, Die, Blast, Grow, Shrink, Blink, Copy, Swap, Lift, Fling, Wrap, Freeze, Pull, Flip }

        private sealed class Film
        {
            internal readonly string Form, Thing;
            internal readonly Way Way;
            internal readonly Fate Fate;
            internal readonly float Flight, Foe, Bang;

            internal Film(string form, Way way, string thing, float flight, Fate fate, float foe = Far, float bang = 0.55f) { Form = form; Way = way; Thing = thing; Flight = flight; Fate = fate; Foe = foe; Bang = bang; }
        }

        private const float Home = 4.4f, Far = 21.5f, Near = 11.5f, Long = 3.6f, Go = 0.5f, Stand = 1.06f;
        private const string Throwing = "throwGrenadeUp2Ground_2", Placing = "PlaceObject_2";

        private static readonly Dictionary<string, Film> films = new Dictionary<string, Film>
        {
            ["Bow"] = new Film("BowTransform_10", Way.Shot, "BowTransform_17", 0.5f, Fate.Die),
            ["Grenade"] = new Film(Throwing, Way.Lob, "grenade3", 0.95f, Fate.Blast),
            ["Smoke"] = new Film(Throwing, Way.Lob, "smokeGrenade", 0.95f, Fate.None),
            ["Mine"] = new Film(Throwing, Way.Lob, "FlammableObject3", 0.8f, Fate.Blast),
            ["Missile"] = new Film("FireRemoteRocket_0", Way.Shot, "remoteRocket_0", 0.95f, Fate.Blast),
            ["Throw"] = new Film("Throw_0000", Way.Lob, "boulder_0000", 0.85f, Fate.Die),
            ["Black hole"] = new Film("BlackHoleClap_0", Way.Own, "", 1.1f, Fate.Pull),
            ["Gust"] = new Film("ChannelSpell_22", Way.Around, "", 0.12f, Fate.Fling, Near),
            ["Growth ray"] = new Film("QuantumTransform_6", Way.Ray, "FFE14D", 0.22f, Fate.Grow),
            ["Shrink ray"] = new Film("QuantumTransform_6", Way.Ray, "FF5A4D", 0.22f, Fate.Shrink),
            ["Blink gun"] = new Film("GunTransform_7", Way.Ray, "4DE6FF", 0.22f, Fate.Blink),
            ["Duplicator"] = new Film("Timeline 1_0009", Way.Ray, "7DF0FF", 0.22f, Fate.Copy),
            ["Beam"] = new Film("BEAM_GROUNDED_5", Way.Own, "", 0.35f, Fate.Die),
            ["Dash"] = new Film("MeteorSmash_C_9", Way.Charge, "", 0.32f, Fate.Die),
            ["Roll"] = new Film("roll_2", Way.Charge, "", 0.85f, Fate.Die),
            ["Rock"] = new Film("PhysicsBall", Way.Charge, "", 0.95f, Fate.Die),
            ["Drill"] = new Film("Drill_0007", Way.Dig, "", 1f, Fate.Die),
            ["Meteor"] = new Film("MeteorSmash_C_9", Way.Slam, "", 0.8f, Fate.Die),
            ["Magnet gun"] = new Film("Timeline 1_0009", Way.Own, "grenade3", 1.35f, Fate.Blast),
            ["Platform"] = new Film("GunTransform_7", Way.Own, "", 0.3f, Fate.None),
            ["Spike"] = new Film("Spike_C_7", Way.Own, "SpikeSpriteLongRounded", 0.3f, Fate.Die),
            ["Engine"] = new Film(Placing, Way.Own, "RocketEngine", 0.3f, Fate.None),
            ["Tesla coil"] = new Film(Placing, Way.Own, "TeslaCoil", 0.75f, Fate.Die),
            ["Teleport"] = new Film("", Way.Own, "", 0.25f, Fate.None),
            ["Time stop"] = new Film("ChannelSpell_10", Way.Around, "", 0.3f, Fate.Freeze, 15f),
            ["Push"] = new Film("ControlPlatform_1", Way.Own, "", 0.3f, Fate.None),
            ["Revival"] = new Film("", Way.Own, "", 0.9f, Fate.None),
            ["Invisibility"] = new Film("", Way.Own, "", 0.2f, Fate.None),
            ["Grappling hook"] = new Film("", Way.Own, "", 0.2f, Fate.None),
            ["Repulsor"] = new Film("glove", Way.Ray, "7DE8FF", 0.2f, Fate.Blast, 14f, 0.45f),
            ["Shield"] = new Film("", Way.Own, "shield", 0.55f, Fate.Die),
            ["Batons"] = new Film("", Way.Charge, "baton", 0.3f, Fate.Die, 13f),
            ["Hawkeye's Bow"] = new Film("BowTransform_10", Way.Shot, "BowTransform_17", 0.5f, Fate.Blast, Far, 0.42f),
            ["Mjolnir"] = new Film("", Way.Own, "hammer", 1.1f, Fate.Die),
            ["Hulk Smash"] = new Film("", Way.Own, "hulk_body", 1.15f, Fate.Die),
            ["Web Shot"] = new Film("web_glove", Way.Shot, "web_ball", 0.65f, Fate.Wrap),
            ["Sling Ring"] = new Film("ring_hand", Way.Own, "portal", 0.5f, Fate.None),
            ["Swap Shot"] = new Film("hand_swap", Way.Shot, "swap_ball", 0.65f, Fate.Swap),
            ["Charged Card"] = new Film("hand_card", Way.Shot, "card", 0.6f, Fate.Fling),
            ["Rewind"] = new Film("hand_rewind", Way.Own, "clock", 0.3f, Fate.None),
            ["Decoy"] = new Film("hand_decoy", Way.Own, "", 1.35f, Fate.Blast, 17f, 0.45f),
            ["Sentry"] = new Film("hand_sentry", Way.Own, "sentry_ball", 1.35f, Fate.Die),
            ["Ant Swarm"] = new Film("hand_ants", Way.Shot, "ant", 1.15f, Fate.Die),
            ["Force Dome"] = new Film("hand_dome", Way.Around, "", 1.5f, Fate.Fling, Near),
            ["Payback"] = new Film("", Way.Around, "", 1f, Fate.Blast, 8.6f, 0.6f),
            ["Storm Cloud"] = new Film("hand_storm", Way.Own, "cloud", 1.35f, Fate.Die),
            ["Sky Beam"] = new Film("hand_sky", Way.Above, "", 0.5f, Fate.Lift, 17f),
            ["Phase"] = new Film("", Way.Dig, "veil", 0.85f, Fate.Fling, 15f),
            ["Upside Down"] = new Film("hand_flip", Way.Around, "", 0.12f, Fate.Flip, 8.8f),
            ["Rocket Rain"] = new Film("hand_rain", Way.Above, "rocket", 0.95f, Fate.Blast, 19f, 0.4f),
        };

        /// <summary>What happens to the ground itself isn't in the films, so these are still drawn.</summary>
        private static readonly HashSet<string> Drawn = new HashSet<string> { "Platform", "Engine", "Push", "Revival", "Beam", "Black hole", "Time stop", "Grappling hook", "Spike", "Tesla coil" };
        /// <summary>The drawn ones where nothing happens high up. They can be closer.</summary>
        private static readonly HashSet<string> Low = new HashSet<string> { "Beam", "Black hole", "Time stop", "Engine", "Push", "Revival" };

        private Build? build;
        private Pen? pen;
        private Material you = null!, them = null!;
        private Film film = null!;
        private Sprite plate = null!;
        private Sprite[] others = null!;
        private static Sprite? stage, front, ledge;
        private float wide, high, size, speed, began;
        private string shown = "";
        private Color tone;
        internal Color Edge = Draw.Ink;

        internal void Paint(Transform parent, float x, float y, float w, float h, Player player, Build now, Sprite icon, Sprite[] rest)
        {
            List<Player> all = PlayerHandler.Get().PlayerList();
            Player other = all.FirstOrDefault(p => p.Id != player.Id && p.Team != player.Team) ?? all.FirstOrDefault(p => p.Id != player.Id) ?? player;
            Paint(parent, x, y, w, h, player.Color, other.Color, now, icon, rest);
        }

        internal void Paint(Transform parent, float x, float y, float w, float h, Material mine, Material theirs, Build now, Sprite icon, Sprite[] rest)
        {
            build = now;
            plate = icon;
            others = rest;
            you = mine;
            them = theirs;
            Props.Tidy();
            size = speed = 1f;
            foreach (PartInfo part in now.Parts.Select(PartInfo.Of)) { size *= (float)part.Size; speed *= (float)part.Speed; }
            tone = Look.Colors[now.Color];
            film = films.TryGetValue(now.Ability, out Film known) ? known : new Film("", Way.Shot, "", 0.75f, Fate.Die);
            Load();
            string state = now.Ability + string.Join(",", now.Parts);
            if (state != shown) { shown = state; began = Time.unscaledTime; }

            // Everything stays inside the round corners.
            Image frame = Draw.Box(parent, x, y, w, h, 28f, Color.white);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Texture2D view = Props.Own("stage"), island = Props.Own("ledge");
            const float Strip = 113f / 712f; // the ground in front, so things can come out of it
            if (stage == null) stage = Sprite.Create(view, new Rect(0f, 0f, view.width, view.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            if (front == null) front = Sprite.Create(view, new Rect(0f, 0f, view.width, view.height * Strip), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            if (ledge == null) ledge = Sprite.Create(island, new Rect(0f, 0f, island.width, island.height), new Vector2(0.5f, 1f - 14f / 176f), 55f, 0, SpriteMeshType.FullRect);
            Draw.Picture(frame.transform, 0f, 0f, w, h, stage).preserveAspect = false;
            float floor = h * 594f / 712f;
            wide = w / Pen.Unit;
            high = floor / Pen.Unit;
            // What can be behind the ground, and what is always in front of it.
            back = new Pen(Draw.At(frame.transform, "back", 0f, 0f, w, h), floor);
            Draw.Picture(frame.transform, 0f, h * (1f - Strip), w, h * Strip, front).preserveAspect = false;
            pen = new Pen(Draw.At(frame.transform, "scene", 0f, 0f, w, h), floor);
            Draw.Rim(parent, x - 4f, y - 4f, w + 8f, h + 8f, Edge);
            Tick();
        }

        private Pen? back;
        /// <summary>For the test lab: shows this moment instead of playing on.</summary>
        internal static float? Frozen;

        internal void Tick()
        {
            if (pen == null || back == null || build == null || film == null) return;
            back.Begin();
            pen.Begin();
            if (reels.Count > 0) Play(Frozen is { } moment ? moment + Lead - Go : Time.unscaledTime - began);
            else
            {
                if (Low.Contains(build.Ability)) { pen.Zoom = back.Zoom = 1.25f; pen.Left = back.Left = build.Ability is "Engine" or "Push" ? 0.3f : 2f; }
                Scene(pen, back, Frozen ?? (Time.unscaledTime - began) % Long);
                pen.Zoom = back.Zoom = 1f;
                pen.Left = back.Left = 0f;
            }
            back.End();
            pen.End();
        }

        // ---- real moves, if there is a film of them

        /// <summary>Films start this long before the button goes down.</summary>
        private const float Lead = 0.4f, Pause = 0.35f, Beside = 2.9f;
        private readonly List<Reel> reels = new List<Reel>();

        /// <summary>One film for each part. With two parts they take turns.</summary>
        private void Load()
        {
            reels.Clear();
            if (Drawn.Contains(build!.Ability)) return;
            foreach (Part part in build.Plain ? new[] { Part.None } : build.Parts)
            {
                Reel? reel = Reel.Of(build.Ability, part);
                if (reel == null) { reels.Clear(); return; }
                reels.Add(reel);
            }
        }

        private void Play(float time)
        {
            float all = 0f;
            foreach (Reel one in reels) all += one.Seconds + Pause;
            time %= all;
            Reel now = reels[0];
            foreach (Reel one in reels) { now = one; if (time < one.Seconds + Pause) break; time -= one.Seconds + Pause; }
            // As close as possible with both of them in the picture.
            float across = Mathf.Min(wide, Mathf.Max(13f, now.Right - now.Left + 2f * Beside, now.Top * wide / high));
            pen!.Zoom = wide / across;
            pen.Left = (now.Left + now.Right) * 0.5f - across * 0.5f;
            now.Draw(pen, Mathf.Min(time, now.Seconds - 0.01f), you, them);
            pen.Zoom = 1f;
            pen.Left = 0f;
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        private static float Hump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);
        private static int Beat(float perSecond, int count) => (int)(Time.unscaledTime * perSecond) % count;
        private static Color Hex(string rgb) => ColorUtility.TryParseHtmlString("#" + rgb, out Color color) ? color : Color.white;
        private bool Is(string ability) => build!.Ability == ability;

        // What this moment looks like. Set once at the start of every picture.
        private float since, took, meX, meY, foeX, foeY, small;
        private bool showMe, showFoe;

        private void Scene(Pen p, Pen low, float t)
        {
            since = t - Go;
            took = film.Way == Way.Around || film.Way == Way.Above ? film.Flight : film.Flight / speed;
            meX = Home; meY = 0f; foeX = film.Foe; foeY = 0f; small = 1f;
            showMe = showFoe = true;
            float hit = since - took, seen = 1f;

            // Parts that do something with you
            if (build!.Has(Part.Kick) && since > 0f && film.Way != Way.Charge) meX -= 2.6f * Hump(since / 0.9f);
            if (build.Has(Part.Float) && since > 0f) meY += 2.6f * Hump(since / 2.2f);
            if (build.Has(Part.Hop) && since > 0f) meY += 4.4f * Hump(since / 1.1f);
            if (build.Has(Part.Rush) && since > 0.25f && since < 2.15f) meX = Mathf.Clamp(meX + 3.2f * Mathf.Sin((since - 0.25f) * 9.9f), 2f, wide - 2f);
            if (build.Has(Part.Tiny) && since > 0f) small = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(Mathf.Min(since, 2f - since) * 10f));
            if (build.Has(Part.Ghost) && since > 0f && since < 1.7f) seen = 0.2f;
            if (Is("Invisibility") && since > took && since < 2.6f) seen = 0.16f;
            if (Is("Decoy") && since > 0.2f && since < 2f) seen = 0.2f;

            // Under everything: what the parts leave behind
            if (build.Has(Part.Shock) && since > 0f && since < 0.45f) for (int i = 0; i < 2; i++) p.Ring(Home, Stand, Mathf.Lerp(1f, 6.4f - i * 1.6f, since / 0.45f), new Color(1f, 1f, 1f, 0.9f * (1f - since / 0.45f)));
            if (build.Has(Part.Boom) && since > 0f)
            {
                if (since < 0.6f) p.Ring(Home, Stand, Mathf.Lerp(2.4f, 0.7f, since * since / 0.36f), tone);
                else Bang(p, Home, Stand, since - 0.6f, 0.32f);
            }
            bool guarded = build.Has(Part.Guard) && since > 0f && since < 1.1f;
            Before(p, low, hit);
            Foe(p, hit);
            float held = Mathf.Clamp01(Mathf.Min(since, 1.1f - since) * 9f);
            if (guarded) p.Ball(meX, meY + Stand, 2.3f * held, Color.Lerp(tone, Color.white, 0.55f));
            if (showMe) Me(p, seen, hit);

            foreach (float after in build.Has(Part.Echo) ? new[] { 0f, 1f } : new[] { 0f })
                foreach (int lane in build.Has(Part.Twin) ? new[] { -1, 1 } : new[] { 0 })
                    if (since - after > 0f) Attack(p, low, since - after, lane);

            for (int i = 0; build.Has(Part.Combo) && i < others.Length; i++)
            {
                float jump = Hump((since - 0.08f * i) / 0.4f), x = wide - 1.8f - (others.Length - 1 - i) * 2.6f, y = high - 1.7f + 0.35f * jump;
                p.Ball(x, y, 1.1f * (1f + 0.22f * jump), Draw.Navy);
                Icon(p, others[i], x, y, 1.75f * (1f + 0.22f * jump));
            }
        }

        private static void Icon(Pen p, Sprite icon, float x, float y, float across) => p.Put(icon, x, y, across / Mathf.Max(0.01f, Props.SizeOf(icon).x));

        // ---- the two slimes

        private static void Slime(Pen p, Material who, float x, float y, float scale, bool left, float alpha = 1f, float turn = 0f, bool still = false) =>
            p.Put(Props.Game("idle_final_" + (still ? 0 : Beat(12f, 12)), who), x, y + Stand * scale, scale, turn, alpha, null, left);

        /// <summary>You: what the ability turns you into while you use it, and a slime before and after.</summary>
        private void Me(Pen p, float seen, float hit)
        {
            float s = since;
            bool own = film.Form.Length > 0 && Props.Game(film.Form) != null;
            bool busy = s > -0.3f && s < Mathf.Max(0.35f, film.Way == Way.Charge || film.Way == Way.Dig || film.Way == Way.Slam ? took + 0.25f : Is("Beam") || Is("Magnet gun") ? took + 0.8f : 0.35f);
            switch (film.Way)
            {
                case Way.Charge when s > 0f:
                    float far = (film.Foe - Home) * Mathf.Min(1.12f, 0.82f + 0.3f * size);
                    meX = s < 2.6f ? Home + far * Mathf.Clamp01(s / (took * 1.12f)) : Mathf.Lerp(Home + far, Home, (s - 2.6f) / 0.5f);
                    if (!busy) break;
                    for (int i = 3; i > 0; i--) if (meX - i * 1.1f > Home) p.Ball(meX - i * 1.1f, Stand * 0.8f, 0.5f - i * 0.1f, new Color(tone.r, tone.g, tone.b, 0.8f), 0f);
                    if (Is("Roll")) { p.Put(Props.Game("roll_" + Beat(20f, 8), you), meX, meY + Stand, size * small); return; }
                    if (Is("Rock")) { p.Put(Props.Game(film.Form, you), meX, meY + 1.9f * size, 0.5f * size * small, -s * 420f); return; }
                    if (Is("Dash")) { p.Put(Props.Game(film.Form, you), meX, meY + Stand + 0.4f, size * small, 90f); return; }
                    if (film.Thing == "baton")
                    {
                        Slime(p, you, meX, meY, size * small, false);
                        for (int i = 0; i < 2; i++) p.Put(Props.Ours("baton"), meX + 1.2f, meY + 1.3f, size * small, -s * 1300f + i * 180f);
                        if (hit > -0.1f) p.Put(Props.Ours("spark"), meX + 2f, meY + 1.6f, 1.2f * size, s * 900f);
                        return;
                    }
                    break;
                case Way.Slam when s > 0f && s < 2.6f:
                    float rise = Mathf.Clamp01(s / (took * 0.55f)), fall = Mathf.Clamp01((s - took * 0.6f) / (took * 0.4f));
                    meX = Mathf.Lerp(Home, film.Foe, fall); meY = 7.5f * Ease(rise) * (1f - fall * fall);
                    if (!busy) break;
                    p.Put(Props.Game(film.Form, you), meX, meY + 1.4f, size * small, fall > 0f ? 58f * (1f - fall) : 0f);
                    return;
                case Way.Slam when s >= 2.6f: meX = Mathf.Lerp(film.Foe, Home, (s - 2.6f) / 0.5f); break;
                case Way.Dig when s > 0f && s < took + 0.2f: return; // drawn behind the ground
                case Way.Dig when s > 0f: meX = s < 2.6f ? film.Foe - 0.2f : Mathf.Lerp(film.Foe, Home, (s - 2.6f) / 0.5f); if (Is("Drill")) meY += 3f * Hump((s - took) / 0.6f); break;
            }
            if (own && busy)
            {
                bool bow = Is("Bow") || Is("Hawkeye's Bow");
                p.Put(Props.Game(film.Form, you), meX, meY + Stand, small * (bow ? 0.8f : 1f), bow ? -90f : 0f, seen);
                return;
            }
            Slime(p, you, meX, meY, small, false, seen);
            if (Is("Charged Card") && s < 0.35f)
            {
                // It fills up in your hand until you let go.
                float charge = Mathf.Clamp01((s + Go) / Go), x = meX + 1.35f, y = meY + Stand + 0.1f, shake = 0.05f * charge * Mathf.Sin(s * 90f);
                if (s < 0f) p.Put(Props.Ours("card_shine"), x + 1.28f, y + 0.2f, 0.75f + 0.33f * charge, -14f, seen * charge);
                p.Put(Props.Ours(film.Form), x, y, small, 0f, seen);
                if (s < 0f) { p.Put(Props.Ours("card"), x + 1.28f + shake, y + 0.2f, 1f, -14f, seen); p.Put(Props.Ours("card_thumb"), x, y, small, 0f, seen); }
                return;
            }
            if (busy && film.Form.Length > 0) p.Put(Props.Ours(film.Form), meX + 1.35f * small, meY + (Stand + 0.1f) * small, small, 0f, seen);
        }

        /// <summary>The other one, and what happens to them.</summary>
        private void Foe(Pen p, float hit)
        {
            if (!showFoe) return;
            float t = hit, x = foeX, y = foeY, scale = 1f, turn = 0f, alpha = 1f;
            bool still = false;
            // They come back for the next time.
            float again = Mathf.Clamp01((since - 2.75f) / 0.2f);
            if (since < -0.35f && film.Fate != Fate.None) alpha = Mathf.Clamp01((since + Go) / 0.15f);
            if (t > 0f)
            {
                bool over = again > 0f;
                switch (film.Fate)
                {
                    case Fate.Die:
                    case Fate.Blast:
                        int frame = 1 + (int)(t * 26f);
                        if (frame <= 18) p.Put(Props.Game("death2_" + frame, them), x, y + Stand);
                        return;
                    case Fate.Grow: scale = 1f + 0.75f * size * Ease(t / 0.3f); break;
                    case Fate.Shrink: scale = 1f - Mathf.Min(0.75f, 0.45f * size) * Ease(t / 0.3f); break;
                    case Fate.Blink:
                        if (t < 1.5f) { Frames(p, "XGunExplosion_", 15, x, y + Stand, t, 26f, 0.5f * size); return; }
                        break;
                    case Fate.Copy: if (t < 2.2f) { Slime(p, them, x + 3f * Ease(t / 0.25f), y, 1f, true); if (t < 0.3f) p.Ring(x + 1.5f, Stand, 1f + 8f * t, Hex(film.Thing)); } break;
                    case Fate.Swap: x = t < 2f ? Home : x; break;
                    case Fate.Lift: y = t < 1.1f ? 8f * Ease(t / 1f) : 8f * Mathf.Max(0f, 1f - (t - 1.1f) * (t - 1.1f) * 60f); turn = t < 1.25f ? 30f * Mathf.Sin(t * 5f) : 0f; break;
                    case Fate.Fling: x += 10f * size * Ease(t / 0.8f); y += 4.6f * Hump(t / 0.8f); turn = t < 0.8f ? -400f * t : 0f; break;
                    case Fate.Flip: y = t < 1.6f ? 6.4f * Mathf.Min(1f, t * t * 1.6f) : 6.4f * Mathf.Max(0f, 1f - (t - 1.6f) * (t - 1.6f) * 45f); turn = t < 1.6f ? 180f * Ease(t / 0.4f) : 0f; if (t > 0.79f && t < 1.6f) y = 6.4f; break;
                    case Fate.Pull:
                        float pulled = Mathf.Clamp01(t / 0.45f);
                        if (pulled >= 1f) return;
                        x = Mathf.Lerp(x, HoleX, pulled * pulled); y = Mathf.Lerp(0f, 1.6f, pulled); scale = 1f - 0.8f * pulled; turn = pulled * 300f;
                        break;
                    case Fate.Freeze: still = t < 1.9f; break;
                }
                if (over && film.Fate != Fate.None && film.Fate != Fate.Freeze) alpha *= 1f - again;
            }
            Slime(p, them, x, y, scale, true, alpha, turn, still);
            if (film.Fate == Fate.Wrap && t > 0f) p.Put(Props.Ours("cocoon"), x, y + Stand, 1f, 5f * Mathf.Sin(t * 14f), alpha);
        }

        // ---- what flies, falls or grows

        private const float HoleX = Far - 4.2f;

        private static void Frames(Pen p, string name, int count, float x, float y, float t, float perSecond, float scale)
        {
            int frame = (int)(t * perSecond);
            if (t >= 0f && frame < count) p.Put(Props.Game(name + frame), x, y, scale);
        }

        private static void Bang(Pen p, float x, float y, float t, float scale) => Frames(p, "MineExplosion_", 15, x, y, t, 30f, scale);

        /// <summary>Drawn behind both of them.</summary>
        private void Before(Pen p, Pen low, float hit)
        {
            float s = since;
            switch (build!.Ability)
            {
                case "Time stop":
                    if (s > 0f && s < 2.3f) { float r = 34f * Ease(s / 0.6f) * Mathf.Clamp01((2.3f - s) * 6f); p.Ball(Home, Stand, r, new Color(0.13f, 0.1f, 0.28f, 0.45f), 0f); meX = Home + 6.4f * Mathf.Clamp01((s - 0.6f) / 1.3f); }
                    p.Put(Props.Game("grenade3"), 13.2f - 2.4f * Mathf.Clamp01(s > 2.3f ? s - 2.3f : 0f) , 5.2f, 0.75f, s < 2.3f ? 20f : -s * 200f);
                    break;
                case "Platform":
                case "Engine":
                case "Push":
                    Ledges(p, s);
                    break;
                case "Grappling hook":
                    p.Put(ledge, 13f, 8.6f);
                    if (s > 0f && s < 2.5f)
                    {
                        float swing = Mathf.Sin(Mathf.Clamp01(s / 1.6f) * Mathf.PI - Mathf.PI / 2f) * 0.95f;
                        meX = 13f + 7.6f * Mathf.Sin(swing); meY = 6.4f - 6.6f * Mathf.Cos(swing);
                        p.Line(meX, meY + 1.6f, 13f, 6.2f, 0.42f, Pen.Ink);
                        p.Line(meX, meY + 1.6f, 13f, 6.2f, 0.2f, you.HasProperty("_ShadowColor") ? you.GetColor("_ShadowColor") : Color.white);
                    }
                    else if (s >= 2.5f) meX = Mathf.Lerp(19.1f, Home, (s - 2.5f) / 0.6f);
                    foeX = 24.5f;
                    break;
                case "Teleport":
                    p.Put(ledge, 14f, 5.6f);
                    bool gone = s > took && s < 2.5f;
                    if (gone) { meX = 14f; meY = 5.6f; }
                    for (int i = 0; i < 2; i++) { float a = s - took - i * 2.25f; if (a > 0f && a < 0.35f) { p.Ring(Home, Stand, 1f + 7f * a, Hex("4DE6FF")); p.Ring(14f, 5.6f + Stand, 1f + 7f * a, Hex("4DE6FF")); } }
                    break;
                case "Rewind":
                    Vector2 Walk(float t) => new Vector2(Home + 9f * t, 3.2f * Hump((t - 0.45f) / 0.55f));
                    float walked = s < 0f ? Mathf.Clamp01((s + Go) / Go) : s < took + 0.35f ? 1f : 0f;
                    for (int i = 1; i < 9 && s < took + 0.6f; i++)
                        if (i / 9f < (s < 0f ? walked : 1f)) { Vector2 step = Walk(i / 9f); p.Put(Props.Ours("arrow_tip"), step.x, step.y + Stand, 0.6f + 0.2f * Mathf.Sin(s * 14f + i), 180f, 1f, Hex("5DE87E")); }
                    float glide = Ease((s - took) / 0.35f);
                    Vector2 at = Walk(s < took ? walked : 1f - glide);
                    if (s < 2.7f) { meX = at.x; meY = at.y; }
                    if (s > 0f && s < took + 0.7f) { p.Put(Props.Ours("clock"), Home, Stand, 1.5f, 0f, 1f, Hex("5DE87E")); p.Put(Props.Ours("clock_hand"), Home, Stand, 1.5f, s * 520f); }
                    break;
                case "Revival":
                    if (s > 0f && s < 1.7f)
                    {
                        showMe = false;
                        int frame = 1 + (int)(s * 26f);
                        if (frame <= 18) p.Put(Props.Game("death2_" + frame, you), Home, Stand);
                        else { float up = Ease((s - 0.7f) / 0.9f); p.Put(Props.Game("FlyToReviveBlurred_" + Beat(14f, 14), you), Home, Mathf.Lerp(high + 2f, Stand + 1f, up)); }
                    }
                    else if (s >= 1.7f && s < 2.1f) p.Ring(Home, Stand, 1f + 9f * (s - 1.7f), Hex("8DF05A"));
                    break;
                case "Swap Shot":
                    if (hit > 0f && hit < 2f) { meX = Far; }
                    break;
                case "Sling Ring":
                    float open = Ease(s / 0.25f) * Mathf.Clamp01((2.7f - s) * 6f);
                    if (s > 0f) for (int i = 0; i < 2; i++) { float px = i == 0 ? 8.6f : 17.6f, py = i == 0 ? 2.4f : 5.6f; p.Put(Props.Ours("portal"), px, py, 0.8f * size * open); p.Put(Props.Ours("portal_sparks"), px, py, 0.8f * size * open, s * 260f); }
                    if (s > 0.45f && s < 0.85f) { meX = Mathf.Lerp(Home, 8.6f, (s - 0.45f) / 0.4f); meY = 1.4f * Hump((s - 0.45f) / 0.8f); }
                    if (s >= 0.85f && s < 2.6f) { float f = (s - 0.85f) / 0.55f; meX = Mathf.Lerp(17.6f, 21f, f); meY = Mathf.Max(0f, 5f - 5f * f * f); }
                    foeX = 25f;
                    break;
                case "Mine": if (hit > 0.35f) break; foeX = hit < -0.45f ? Far + 2.5f : Mathf.Lerp(Far + 2.5f, Far, (hit + 0.45f) / 0.45f); break;
                case "Shield": case "Mjolnir": if (s > 0f && s < took * (Is("Shield") ? 2.5f : 1f) + 0.5f * (Is("Shield") ? 0f : 1f)) showMe = false; break;
                case "Hulk Smash": if (s > 0f) { showMe = s > 2.5f; meX = Mathf.Lerp(film.Foe - 0.4f, Home, (s - 2.5f) / 0.6f); } break;
                case "Payback": if (s > 0.55f && s < 0.62f) p.Ring(Home, Stand, 2f, Color.white); break;
            }
        }

        private void Ledges(Pen p, float s)
        {
            float x = 13.5f, y = 4.6f;
            if (Is("Platform"))
            {
                float pop = s > took ? (1f + 0.3f * Mathf.Exp(-(s - took) * 8f) * Mathf.Sin((s - took) * 26f)) * Ease((s - took) / 0.14f) : 0f;
                if (s < 2.9f) p.Put(ledge, x, y, pop * Mathf.Lerp(0.6f, 1f, (s - took) / 1.2f) * size);
                float jump = (s - 1.1f) / 0.6f;
                if (jump > 0f && s < 2.9f) { meX = Mathf.Lerp(Home, x, jump); meY = jump < 1f ? 6.8f * Hump(jump * 0.72f) : y; }
                return;
            }
            float move = Is("Push") ? 7f * Mathf.Sin(Mathf.Clamp01((s - took) / 2.4f) * Mathf.PI * 0.5f) : 8f * Mathf.Pow(Mathf.Clamp01((s - took) / 1.9f), 2f);
            x = 5.6f + (s > took ? move : 0f) * size;
            p.Put(ledge, x, y);
            if (Is("Push"))
            {
                meX = x; meY = y;
                for (int i = 0; s > took && s < 2.6f && i < 3; i++) p.Put(Props.Ours("arrow_tip"), x + 5f + i * 1.1f, y - 1.2f, 0.7f, 0f, 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(s * 7f - i)));
                return;
            }
            meX = x + 1.2f; meY = y;
            if (s <= took) return;
            p.Put(Props.Ours("flame"), x - 4.9f, y - 1.1f, (1.7f + 0.3f * Mathf.Sin(s * 55f)) * size, 90f);
            p.Put(Props.Game("RocketEngine"), x - 4.1f, y - 1.1f, 0.8f * size, 90f);
        }

        /// <summary>One use of the ability. A twin has two of them side by side, an echo a second one later.</summary>
        private void Attack(Pen p, Pen low, float s, int lane)
        {
            float flown = s / took, hit = s - took, target = film.Foe, aim = Stand + 0.1f;
            float apart = lane * 0.75f;
            switch (film.Way)
            {
                case Way.Shot: Shot(p, s, flown, hit, apart); return;
                case Way.Lob: Lob(p, s, flown, hit, lane); return;
                case Way.Ray:
                    if (s < 0.5f)
                    {
                        float thick = 0.62f * size * Mathf.Clamp01((0.5f - s) * 5f), end = Mathf.Lerp(Home + 2f, target - 0.6f, Mathf.Clamp01(flown * 1.4f));
                        float y0 = aim + (Is("Repulsor") ? 0f : 0.4f), y1 = aim + apart * 1.6f;
                        p.Line(Home + 2f, y0, end, Mathf.Lerp(y0, y1, end / target), thick + 0.24f, Pen.Ink);
                        p.Line(Home + 2f, y0, end, Mathf.Lerp(y0, y1, end / target), thick, Hex(film.Thing));
                        p.Line(Home + 2f, y0, end, Mathf.Lerp(y0, y1, end / target), thick * 0.45f, Color.white);
                    }
                    if (film.Fate == Fate.Blast) Bang(p, target, aim + apart, hit, film.Bang * size);
                    return;
                case Way.Dig:
                    float down = Mathf.Clamp01(s / (took * 0.3f)), along = Mathf.Clamp01((s - took * 0.25f) / (took * 0.5f)), out_ = Mathf.Clamp01((s - took * 0.75f) / (took * 0.3f));
                    if (hit < 0.2f && lane <= 0)
                    {
                        float x = Mathf.Lerp(Home, target, along), y = Stand - 2.1f * Ease(down) + 2.7f * Ease(out_);
                        if (Is("Phase"))
                        {
                            for (int i = 3; i > 0; i--) p.Put(Props.Ours("veil"), x - i * 0.9f * (along > 0f && along < 1f ? 1f : 0f), y - out_ * i * 0.4f, 1f, 0f, 0.28f - i * 0.06f);
                            Slime(p, you, x, y - Stand, 1f, false, 0.6f);
                            p.Put(Props.Ours("veil"), x, y, 1f);
                        }
                        else
                        {
                            p.Put(Props.Game(film.Form, you), x, y + 0.2f, size, out_ > 0f ? 90f : along > 0f ? 0f : -90f * down);
                            if (s < took) for (int i = 0; i < 4; i++) p.Ball(x + Mathf.Sin(i * 5f + s * 30f) * 1.2f, 0.4f + Mathf.Abs(Mathf.Sin(s * 22f + i)) * 1.3f, 0.24f, Hex(i % 2 == 0 ? "8FE611" : "A9714F"));
                        }
                    }
                    if (Is("Phase") && hit > 0f && hit < 0.35f) { p.Put(Props.Ours("veil"), target, Stand + 3f * hit, 1.2f + 2.5f * hit, 0f, 1f - hit * 2.6f); p.Ring(target, Stand, 1f + 12f * hit, Hex("9FF3FF")); }
                    return;
                case Way.Slam:
                    if (hit > 0f && hit < 0.5f) { p.Ring(target, 0.2f, 1.5f + 13f * hit * size, new Color(1f, 1f, 1f, 1f - hit * 2f), 0.35f); Dust(p, target, hit, size); }
                    return;
                case Way.Above: if (Is("Sky Beam")) Sky(p, s, hit, target + lane * 2.4f); else Rain(p, s, target, lane); return;
                case Way.Around: Around(p, s, hit); return;
                case Way.Own: Own(p, low, s, hit, lane); return;
                case Way.Charge: if (hit > 0f && hit < 0.35f) p.Ring(target, Stand, 1f + 7f * hit, new Color(1f, 1f, 1f, 1f - hit * 2.8f)); return;
            }
        }

        private static void Dust(Pen p, float x, float t, float scale)
        {
            for (int i = 0; i < 6; i++) { float side = i % 2 == 0 ? 1f : -1f; p.Smoke(x + side * (1f + t * (6f + i * 2.5f)), 0.5f + t * (i % 3) * 3f, 0.8f * scale * (1f - t * 1.7f), Color.white); }
        }

        /// <summary>Where a shot is after a share of its way. A Seeker bends.</summary>
        private Vector2 On(float t, float apart, float arch)
        {
            float bend = build!.Has(Part.Seeker) ? 5.4f * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(t), 0.7f) * Mathf.PI) : 0f;
            return new Vector2(Mathf.Lerp(Home + 1.9f, film.Foe - 0.4f, t), Stand + 0.2f + (arch + 0f) * 4f * t * (1f - t) + bend + apart * 1.5f * Mathf.Clamp01(t * 2f));
        }

        private void Trail(Pen p, float flown, float apart, float arch, float thick)
        {
            for (int i = 7; i > 0; i--)
            {
                float t = flown - i * 0.032f;
                if (t < 0f || t > 1f) continue;
                Vector2 at = On(t, apart, arch);
                p.Ball(at.x, at.y, thick * (1f - i / 8f), new Color(tone.r, tone.g, tone.b, 0.85f), 0f);
            }
        }

        private void Shot(Pen p, float s, float flown, float hit, float apart)
        {
            float arch = Is("Bow") || Is("Hawkeye's Bow") ? 0.9f : 0f;
            if (flown < 1f)
            {
                Vector2 at = On(flown, apart, arch), next = On(flown + 0.02f, apart, arch);
                float turn = Mathf.Atan2(next.y - at.y, next.x - at.x) * Mathf.Rad2Deg;
                Trail(p, flown, apart, arch, 0.4f * size);
                switch (build!.Ability)
                {
                    case "Bow": p.Put(Props.Game(film.Thing, you), at.x, at.y, 0.8f * size, turn - 90f); break;
                    case "Hawkeye's Bow":
                        p.Put(Props.Game(film.Thing, you), at.x, at.y, 0.8f * size, turn - 90f);
                        p.Put(Props.Ours("tip_explosive"), at.x + 0.2f * size * Mathf.Cos(turn * Mathf.Deg2Rad), at.y + 0.2f * size * Mathf.Sin(turn * Mathf.Deg2Rad), 0.9f * size, turn - 90f);
                        break;
                    case "Missile":
                        for (int i = 1; i < 5; i++) if (flown - i * 0.07f > 0f) { Vector2 puff = On(flown - i * 0.07f - 0.03f, apart, 0f); p.Smoke(puff.x, puff.y, (0.8f - i * 0.12f) * size, Color.white); }
                        p.Put(Props.Ours("flame"), at.x - 1.2f * size, at.y, (0.9f + 0.2f * Mathf.Sin(s * 60f)) * size, turn + 90f);
                        p.Put(Props.Game("remoteRocket_" + Beat(12f, 6), you), at.x, at.y, size, turn - 90f);
                        break;
                    case "Ant Swarm":
                        for (int i = 0; i < 6; i++)
                        {
                            Vector2 off = new Vector2(Mathf.Sin(s * (5f + i * 0.6f) + i * 2.4f), Mathf.Cos(s * (6f + i * 0.5f) + i * 4f)) * (i == 0 ? 0.3f : 1.35f) * size;
                            p.Put(Props.Ours("ant_wings"), at.x + off.x, at.y + 0.4f + off.y, size, 0f, 1f, null, false, 0.4f + 0.8f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 55f + i)));
                            p.Put(Props.Ours("ant"), at.x + off.x, at.y + 0.4f + off.y, size, 8f * Mathf.Sin(s * 11f + i));
                        }
                        break;
                    case "Charged Card":
                        p.Put(Props.Ours("card_shine"), at.x, at.y, size, -s * 900f);
                        p.Put(Props.Ours("card"), at.x, at.y, size, -s * 900f);
                        break;
                    default:
                        Sprite? thing = Props.Ours(film.Thing);
                        if (thing != null) p.Put(thing, at.x, at.y, size, -s * 500f);
                        else { p.Ball(at.x, at.y, 1.1f * size, tone); Icon(p, plate, at.x, at.y, 1.7f * size); }
                        break;
                }
            }
            if (film.Fate == Fate.Blast) Bang(p, film.Foe, Stand, hit, film.Bang * size);
            if (Is("Charged Card") && hit > 0f && hit < 0.32f)
            {
                p.Ring(film.Foe, Stand, (1f + 9f * hit) * size, Hex("FF3DA5"));
                p.Put(Props.Ours("card_bang"), film.Foe, Stand, size * Mathf.Lerp(0.6f, 1.15f, hit / 0.12f), 0f, Mathf.Clamp01((0.32f - hit) * 6f));
            }
            if (film.Fate == Fate.Swap && hit > 0f && hit < 0.5f)
                for (int i = 0; i < 2; i++)
                {
                    Color c = Hex(i == 0 ? "B46CFF" : "5CF0D0");
                    float x = i == 0 ? Home : film.Foe, go = Mathf.Clamp01(hit * 2.8f);
                    p.Put(Props.Ours("swirl"), x, Stand, size * (1.2f + 1.6f * hit), hit * (i == 0 ? 900f : -900f), 1f - hit * 1.6f, c);
                    for (int k = 0; k < 9; k++) { float t = go - k * 0.035f; if (t > 0f) p.Ball(Mathf.Lerp(x, i == 0 ? film.Foe : Home, t), Stand + (i == 0 ? 1f : 0.35f) * 5f * Hump(t), 0.34f - k * 0.03f, c, k == 0 ? 0.12f : 0f); }
                }
        }

        private void Lob(Pen p, float s, float flown, float hit, int lane)
        {
            float land = Is("Mine") ? film.Foe - 0.4f : film.Foe - 0.8f;
            Vector2 At(float t)
            {
                float bend = build!.Has(Part.Seeker) ? 1.4f : 1f;
                return new Vector2(Mathf.Lerp(Home + 1.2f, land + lane * 1.6f, t), 1.6f + 4.6f * bend * 4f * t * (1f - t) * (1f + lane * 0.12f) - 0.7f * t);
            }
            float scale = (Is("Throw") ? 0.5f : 0.72f) * size;
            bool lies = flown >= 1f && Is("Mine") && hit < 0.05f;
            if (flown < 1f || lies)
            {
                Vector2 at = At(Mathf.Min(flown, 1f));
                for (int i = 7; i > 0 && !lies; i--) { float t = flown - i * 0.03f; if (t > 0f) { Vector2 dot = At(t); p.Ball(dot.x, dot.y, 0.42f * size * (1f - i / 8f), new Color(tone.r, tone.g, tone.b, 0.85f), 0f); } }
                p.Put(Props.Game(film.Thing), at.x, at.y, scale, lies ? 0f : -s * 420f);
            }
            if (Is("Smoke") && hit > 0f)
            {
                float r = 5.2f * size * Ease(hit / 0.3f) * Ease((2.1f - hit) * 3f);
                for (int i = 0; i < 5; i++) p.Smoke(land + lane * 1.6f + Mathf.Sin(i * 2.5f) * r * 0.55f, Stand + 0.6f + Mathf.Cos(i * 2.5f) * r * 0.32f, r * 0.55f, new Color(0.86f, 0.87f, 0.9f));
            }
            if (film.Fate == Fate.Blast) Bang(p, land + 0.6f + lane * 1.6f, Stand, hit, film.Bang * size);
        }

        private void Sky(Pen p, float s, float hit, float x)
        {
            float half = 2.9f * size;
            x += 2.6f * Mathf.Clamp01(hit) - 1.3f; // it sweeps the way it was aimed
            if (hit < 0f) { p.Glow(Props.Ours("beam_glow"), x, 0.9f * half, high + 1f, 0.7f); p.Put(Props.Ours("ground_ring"), x, 0.1f, half * Mathf.Lerp(1.7f, 1f, s / took), 0f, 1f, null, false, 0.8f); return; }
            float on = Mathf.Clamp01(hit * 9f) * Mathf.Clamp01((1.12f - hit) * 9f);
            if (on > 0f)
            {
                p.Glow(Props.Ours("beam_glow"), x, 3.6f * half * on, high + 1f, 0.95f);
                p.Glow(Props.Ours("beam_glow"), x, 1.6f * half * on, high + 1f, 0.85f);
                string[] rainbow = { "F0504A", "FF9A35", "FFD945", "4BCB62", "42A5F5", "A566EE" };
                for (int i = 0; i < 6; i++)
                    for (int pass = 0; pass < 2; pass++)
                        for (int k = 0; k < 16; k++)
                        {
                            float a = k / 16f * (high + 1f), b = (k + 1.15f) / 16f * (high + 1f), way = i % 2 == 0 ? 1f : -1f;
                            float X(float y) => x + Mathf.Sin(y * 0.5f * way - hit * 11f * way + i * 1.05f) * half * (0.5f + 0.06f * i) * on;
                            p.Line(X(a), a, X(b), b, pass == 0 ? 0.62f : 0.4f, pass == 0 ? Pen.Ink : Hex(rainbow[i]));
                        }
                p.Put(Props.Ours("ground_ring"), x, 0.1f, half, 0f, 1f, null, false, 0.8f);
                Slime(p, them, film.Foe, 8f * Ease(hit / 1f), 1f, true, 1f, 30f * Mathf.Sin(hit * 5f));
            }
            float slam = hit - 1.24f;
            if (slam > 0f && slam < 0.45f) { p.Ring(x, 0.2f, half + 9f * slam, new Color(1f, 1f, 1f, 1f - slam * 2.2f), 0.35f); Dust(p, x, slam, 1f); }
        }

        private void Rain(Pen p, float s, float target, int lane)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = target + (i - 2) * 2.3f + lane * 1.1f, start = 0.4f + i * 0.13f, fall = (s - start) / 0.4f, down = s - start - 0.4f;
                if (fall < 1f) p.Put(Props.Ours("target"), x, 0.15f, 1.05f * size * Mathf.Min(1f, s * 8f), 0f, 1f, null, false, 0.8f);
                if (fall > 0f && fall < 1f)
                {
                    float y = Mathf.Lerp(high + 3f, 1f, fall);
                    for (int k = 1; k < 4; k++) p.Smoke(x + 0.25f * Mathf.Sin(k * 4f + i), y + (2.6f + k * 1.15f) * size, (0.85f - 0.16f * k) * size, Color.white);
                    p.Put(Props.Ours("flame"), x, y + 2f * size, 1.3f * size);
                    p.Put(Props.Ours("rocket"), x, y + size, 1.3f * size);
                }
                Bang(p, x, 0.9f, down, film.Bang * size);
            }
        }

        private void Around(Pen p, float s, float hit)
        {
            switch (build!.Ability)
            {
                case "Gust":
                    for (int i = 0; i < 3; i++) { float t = (s - i * 0.09f) / 0.5f; if (t > 0f && t < 1f) p.Ring(meX, meY + Stand, 1f + 9f * size * t, new Color(1f, 1f, 1f, 1f - t * t)); }
                    return;
                case "Force Dome":
                    float r = 5.2f * size * Ease(s / 0.12f);
                    if (hit < 0f)
                    {
                        float wobble = 1f + 0.02f * Mathf.Sin(s * 40f);
                        Color mine = you.HasProperty("_ShadowColor") ? Color.Lerp(you.GetColor("_ShadowColor"), Color.white, 0.25f) : Color.white;
                        p.Put(Props.Ours("dome_bubble"), meX, meY + Stand, r * wobble, 0f, 0.9f, mine, false, 1f / wobble);
                        p.Put(Props.Ours("dome_rim"), meX, meY + Stand, r * wobble, 0f, 1f, null, false, 1f / wobble);
                        // An arrow that has second thoughts.
                        float edge = meX + r + 1f, fly = s / 0.7f, x = fly < 1f ? Mathf.Lerp(wide + 2f, edge, fly) : Mathf.Lerp(edge, wide + 4f, (fly - 1f) * 1.3f);
                        p.Put(Props.Game("BowTransform_17", them), x, 3.4f, 0.75f, fly < 1f ? 90f : -90f);
                        if (fly > 1f && fly < 1.4f) p.Put(Props.Ours("ripple"), edge - 1f, 3.4f, 1f + 5f * (fly - 1f), 0f, 1.4f - fly + 0.6f);
                    }
                    else if (hit < 0.3f) for (int i = 0; i < 2; i++) p.Put(Props.Ours("ripple"), meX, meY + Stand, 2f * r * (1f + hit * (1.6f + i)), 0f, 1f - hit * 3.2f);
                    return;
                case "Payback":
                    if (hit < 0f)
                    {
                        p.Put(Props.Ours("suit"), meX, meY + Stand, 1f);
                        p.Put(Props.Ours("suit_lines"), meX, meY + Stand, 1f, 0f, 1f, s > 0.6f ? Color.white : Hex("B98CFF"));
                        p.Ring(meX, meY + Stand, Mathf.Lerp(2.7f, 2f, s / took), Hex("B98CFF"));
                        if (s < 0.58f) p.Put(Props.Game("BowTransform_17", them), Mathf.Lerp(wide + 2f, meX + 2f, s / 0.58f), Stand + 0.2f, 0.75f, 90f);
                        return;
                    }
                    Bang(p, meX, Stand, hit, film.Bang * size);
                    if (hit < 0.4f) for (int side = -1; side <= 1; side += 2) p.Put(Props.Ours("claws"), meX + side * (2.4f + 6f * hit) * size, Stand + 0.5f, (1.2f + hit) * size, 0f, 1f - hit * 2f, Hex("E0C2FF"));
                    return;
                case "Upside Down":
                    if (hit > 1.7f) return;
                    float round = 9.6f * size * Ease(s / 0.2f), fade = Mathf.Clamp01((1.7f - hit) * 6f);
                    p.Ball(meX, Stand, round, new Color(1f, 0.93f, 0.8f, 0.22f * fade), 0f);
                    p.Put(Props.Ours("flip_ring"), meX, Stand, round, s * 20f, fade);
                    string[] bits = { "leaf", "pebble", "up_arrow", "drop" };
                    for (int i = 0; i < 14; i++)
                    {
                        float run = Mathf.Repeat(s * (0.45f + 0.05f * (i % 5)) + i * 0.31f, 1f), side = Mathf.Sin(i * 7.3f + 0.6f) * 0.85f, y = Mathf.Sqrt(1f - side * side) * round * run;
                        p.Put(Props.Ours(bits[i % 4]), meX + side * round, Stand + y, i % 4 == 2 ? 1f : 1.3f, i % 4 == 2 ? 0f : i % 4 == 3 ? 180f : i * 50f + s * 150f, fade * Mathf.Clamp01(Hump(run) * 4f));
                    }
                    return;
            }
        }

        private void Own(Pen p, Pen low, float s, float hit, int lane)
        {
            float target = film.Foe;
            switch (build!.Ability)
            {
                case "Black hole":
                    float gone = 1f - Ease((s - took - 0.7f) / 0.25f), grown = Mathf.Lerp(0.5f, 2.6f, s / took) * size * gone, hx = Mathf.Lerp(Home + 2f, HoleX, Ease(s / took)), hy = Mathf.Lerp(1.4f, 2.8f, s / took);
                    if (grown <= 0.05f) return;
                    p.Ball(hx, hy, grown * 1.35f, new Color(1f, 0.55f, 0.12f, 0.35f), 0f);
                    p.Ball(hx, hy, grown * 1.12f, Hex("FF9A2E"), 0f);
                    p.Ball(hx, hy, grown, Color.black, 0f);
                    for (int i = 0; i < 8; i++) { float a = i * 0.785f - s * 5f, far = grown * (1.2f + 1.2f * Mathf.Repeat(1f - s * 1.3f + i * 0.37f, 1f)); p.Ball(hx + Mathf.Cos(a) * far, hy + Mathf.Sin(a) * far, 0.16f, Hex("FFD27A"), 0f); }
                    return;
                case "Beam":
                    float on = Mathf.Clamp01((s - 0.15f) * 8f) * Mathf.Clamp01((1.15f - s) * 8f), flick = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 60f);
                    if (on <= 0f) return;
                    string[] layers = { "0A0A0A", "F0303C", "FF9A2E", "FFE14D", "FFFFFF" };
                    for (int i = 0; i < layers.Length; i++) { float thick = (1.9f - i * 0.38f) * size * on * flick; p.Line(Home + 1.9f, Stand + 0.2f, wide + 1f, Stand + 0.2f, thick, Hex(layers[i])); p.Ball(Home + 1.9f, Stand + 0.2f, thick / 2f, Hex(layers[i]), 0f); }
                    return;
                case "Magnet gun":
                    float pull = Mathf.Clamp01(s / (took * 0.55f)), push = Mathf.Clamp01((s - took * 0.72f) / (took * 0.28f)), gx = push > 0f ? Mathf.Lerp(Home + 2.6f, target - 0.6f, push) : Mathf.Lerp(14f, Home + 2.6f, pull * pull), gy = push > 0f ? Stand + 0.6f : Mathf.Lerp(0.9f, Stand + 0.6f, pull);
                    if (hit < 0f)
                    {
                        for (int i = 0; i < 4 && push <= 0f; i++) p.Ring(Mathf.Lerp(Home + 2f, 14f, Mathf.Repeat(1f - s * 1.6f + i * 0.25f, 1f)), Stand + 0.4f, 0.7f, new Color(0.5f, 0.85f, 1f, 0.8f));
                        p.Put(Props.Game("grenade3"), gx, gy, 0.72f, -gx * 40f);
                    }
                    Bang(p, target, Stand, hit, 0.55f);
                    return;
                case "Spike":
                    float up = Ease(s / (took * 1.1f)) * Mathf.Clamp01((2.2f - s) * 5f);
                    low.Put(Props.Game(film.Thing), target, -4.6f + 7.4f * up * Mathf.Min(1.25f, size), Mathf.Min(1.25f, size));
                    if (s < 0.4f) Dust(p, target, s, 0.8f);
                    return;
                case "Tesla coil":
                    float set = Ease(s / 0.2f), set2 = Ease((s - 0.3f) / 0.2f);
                    p.Put(Props.Game(film.Thing), target - 4.6f, 1.9f * set, 0.8f * set * size);
                    p.Put(Props.Game(film.Thing), target + 4.2f, 1.9f * set2, 0.8f * set2 * size);
                    if (hit > -0.1f && hit < 1.3f) p.Lightning(target - 4.6f, 3.1f * size, target + 4.2f, 3.1f * size, 0.4f);
                    if (hit > -0.1f && hit < 0.5f) p.Lightning(target - 4.6f, 3.1f * size, target, Stand, 0.3f);
                    return;
                case "Shield":
                    float there = Mathf.Clamp01(s / took), home = Mathf.Clamp01((s - took * 1.5f) / took), sx = home > 0f ? Mathf.Lerp(target + 1.5f, Home, home) : Mathf.Lerp(Home + 1.5f, target + 1.5f, Mathf.Min(1f, s / (took * 1.1f))), sy = Stand + 0.3f + (home > 0f ? 4.5f * Hump(home) : 0f) + lane * 0.7f;
                    if (home >= 1f) return;
                    for (int i = 5; i > 0; i--) if (there < 1f) p.Ball(Mathf.Max(Home, sx - i * 0.7f), sy, 0.55f * (1f - i / 6f), new Color(tone.r, tone.g, tone.b, 0.8f), 0f);
                    p.Put(Props.Ours(film.Thing, you), sx, sy, 0.8f * size, -s * 700f);
                    if (hit > 0f && hit < 0.3f) p.Ring(target, Stand, 1f + 8f * hit, new Color(1f, 1f, 1f, 1f - hit * 3f));
                    return;
                case "Mjolnir":
                    float lift = Ease(s / 0.35f), y = Stand + 3.4f * lift;
                    if (s < took + 0.5f)
                    {
                        p.Put(Props.Ours("hammer_handle", you), Home, y, 0.85f * size, 8f * Mathf.Sin(s * 9f));
                        p.Put(Props.Ours("hammer", you), Home, y, 0.85f * size, 8f * Mathf.Sin(s * 9f));
                        if (s > 0.45f && s < 0.85f) p.Lightning(Home + 1f, high + 1f, Home, y + 0.8f, 0.5f);
                        if (s > 0.45f) p.Ring(Home, y, 2f + 0.2f * Mathf.Sin(s * 40f), Hex("7DE8FF"));
                    }
                    if (hit > -0.12f && hit < 0.4f) { p.Lightning(Home + 1.4f, y, target, Stand + lane * 1.2f, 0.75f * size); p.Put(Props.Ours("spark"), target, Stand, 1.6f * size, s * 800f); }
                    return;
                case "Hulk Smash":
                    float big = Ease(s / 0.3f), jump = Mathf.Clamp01((s - 0.45f) / (took - 0.45f)), bx = Mathf.Lerp(Home, target - 0.4f, jump), by = 5.4f * Hump(jump);
                    if (s > 2.5f) return;
                    p.Put(Props.Ours("hulk_body"), bx, by + 1.9f * size * big, 0.8f * size * (0.45f + 0.55f * big), jump > 0f && jump < 1f ? -14f * Mathf.Cos(jump * Mathf.PI) : 0f);
                    if (hit > 0f && hit < 0.5f) { p.Ring(target, 0.2f, 1.5f + 13f * hit, new Color(1f, 1f, 1f, 1f - hit * 2f), 0.35f); Dust(p, target, hit, 1.1f); }
                    return;
                case "Decoy":
                    float hop = Mathf.Clamp01((s - 0.2f) / (took - 0.2f)), dx = Mathf.Lerp(Home, target - 2.2f, hop) + lane * 1.2f;
                    if (hit < 0f && s > 0.1f) Slime(p, you, dx, 1.3f * Mathf.Abs(Mathf.Sin(hop * 9.4f)), size, false);
                    Bang(p, target - 1.6f, Stand, hit, film.Bang * size);
                    if (hit > 0f && hit < 0.4f) for (int i = 0; i < 14; i++) { float a = i * 0.449f, far = hit * (9f + 3f * Mathf.Sin(i * 3f)); p.Ball(dx + Mathf.Cos(a) * far, Stand + Mathf.Sin(a) * far, 0.5f * (1f - hit * 2.4f) + 0.05f, you.HasProperty("_ShadowColor") ? you.GetColor("_ShadowColor") : Color.white, 0f); }
                    return;
                case "Sentry":
                    float x = 11f + lane * 2.6f, fly = Mathf.Clamp01(s / 0.35f);
                    if (fly < 1f) { p.Put(Props.Ours("sentry_ball"), Mathf.Lerp(Home + 1.4f, x, fly), Stand + 2f * Hump(fly), size, -s * 700f); return; }
                    float set3 = Ease((s - 0.35f) / 0.15f), kick = Mathf.Clamp01(1f - Mathf.Abs(hit + 0.35f) * 6f) * 0.4f, sy2 = 1.75f * size;
                    Color paint = you.HasProperty("_ShadowColor") ? you.GetColor("_ShadowColor") : Color.white;
                    p.Put(Props.Ours("sentry_foot"), x, sy2 - 0.05f, size * set3);
                    p.Put(Props.Ours("sentry_gun"), x - kick, sy2, size * set3);
                    p.Put(Props.Ours("sentry_body"), x - kick, sy2, size * set3, 0f, 1f, paint);
                    p.Put(Props.Ours("sentry_shade"), x - kick, sy2, size * set3);
                    p.Put(Props.Ours("sentry_eye"), x - kick + 0.25f * size, sy2 + 0.1f, size * set3);
                    p.Put(Props.Ours("sentry_pupil"), x - kick + 0.46f * size, sy2 + 0.1f, size * set3);
                    float shot = Mathf.Clamp01((hit + 0.35f) / 0.35f);
                    if (hit < -0.35f && s > 0.6f) for (int i = 0; i < 5; i++) p.Ball(x + 3f + i * 1.7f + Mathf.Repeat(s * 5f, 1f) * 1.7f, sy2 - 0.2f, 0.16f, Hex("FF4738"), 0f);
                    if (shot > 0f && shot < 1f) p.Put(Props.Ours("bolt"), Mathf.Lerp(x + 2f, target, shot), Mathf.Lerp(sy2, Stand + 0.2f, shot), size);
                    return;
                case "Storm Cloud":
                    float cx = Mathf.Lerp(Home + 1f, target, Ease(s / 0.9f)) + lane * 2.6f, cy = Mathf.Lerp(2f, 7.6f, Ease(s / 0.55f)), charge = Mathf.Clamp01((s - 0.85f) / (took - 0.85f));
                    if (s > 2.6f) return;
                    for (int i = 0; i < 9 && s > 0.7f; i++) { float run = Mathf.Repeat(s * 2.2f + i * 0.618f, 1f); p.Put(Props.Ours("rain_drop"), cx + (i / 8f - 0.5f) * 5f * size, cy * (1f - run), 0.9f, 0f, Hump(run)); }
                    if (hit < 0f && charge > 0f) p.Put(Props.Ours("ground_ring"), cx, 0.1f, Mathf.Lerp(2.6f, 1.2f, charge), 0f, charge, Hex("FFED73"), false, 0.8f);
                    if (hit > 0f && hit < 0.35f) p.Lightning(cx, cy - 0.8f, cx, 0f, 0.65f);
                    p.Put(Props.Ours(hit < 0f && charge > 0.3f ? "cloud_dark" : "cloud"), cx + (charge > 0.5f && hit < 0f ? 0.1f * Mathf.Sin(s * 70f) : 0f), cy, 1.6f * size);
                    return;
            }
        }
    }
}
