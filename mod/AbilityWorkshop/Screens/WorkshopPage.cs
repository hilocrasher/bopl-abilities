using System;
using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Shop;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// Where parts go on abilities. On the left your three and what to swap them for, in the middle the one you're
    /// working on, on the right the parts. Every change counts at once, there is nothing to confirm.
    /// </summary>
    internal static class WorkshopPage
    {
        private const float Low = 1032f;

        private static Player player = null!;
        private static Wallet wallet = null!;
        private static int slot;
        private static bool showSaved;
        private static string typed = "";
        private static int typingSince;
        private static TextMeshProUGUI? nameText;

        internal static bool Typing { get; private set; }

        private static NamedSpriteList Icons => SteamManager.instance.abilityIcons;
        private static string Ability => player.Abilities[slot].name;
        private static Build Now => wallet.For(Ability);

        /// <summary>The game keeps the second and third ability the other way round.</summary>
        internal static int[] Order(Player of) => of.Abilities.Count == 3 && Settings.Get().NumberOfAbilities == 3 ? new[] { 0, 2, 1 } : Enumerable.Range(0, Mathf.Min(of.Abilities.Count, Settings.Get().NumberOfAbilities)).ToArray();

        internal static string PartsOf(Build build) => build.Plain ? "no parts" : string.Join(" and ", build.Parts.Select(p => p.ToString()));

        internal static void Begin(Player who)
        {
            if (player != who) { showSaved = false; slot = Order(who)[0]; }
            player = who;
            wallet = Seats.Wallet(who);
            if (!Order(who).Contains(slot)) slot = Order(who)[0];
            StopTyping();
        }

        internal static void Tick()
        {
            Preview.Tick();
            if (Typing) Type();
        }

        internal static void Paint(Board board)
        {
            board.Clear();
            board.Backdrop(Draw.Deep);
            Draw.Words(board.Root, 60f, 34f, 1200f, 74f, "build your ability", 62f, Draw.White);
            Draw.Words(board.Root, 60f, 104f, 1290f, 36f, "pick one of your three abilities, then put up to two parts on it. every part has a downside.", 28f, Draw.Pale);
            Draw.Coins(board.Root, 1660f, 40f, 66f, wallet.Coins, Draw.White);
            Left(board);
            Middle(board);
            Parts(board);
            if (board.Focused == null) board.Focus = "slot" + slot;
        }

        // ---- Left

        private static void Left(Board board)
        {
            const float X = 60f, Wide = 400f;
            float y = 158f;
            foreach (int i in Order(player))
            {
                int mine = i;
                Build build = wallet.For(player.Abilities[i].name);
                RectTransform row = board.Add("slot" + i, board.Root, X, y, Wide, 100f, 34f, i == slot ? Draw.Chosen : Draw.White, Draw.Ink, () => { slot = mine; StopTyping(); Pages.Redraw(); });
                Slimes.Ability(row, 14f, 12f, 76f, Slimes.Icon(player, i));
                if (!build.Plain) Draw.Box(Draw.Box(row, 70f, 66f, 26f, 26f, 13f, Draw.Ink).transform, 4f, 4f, 18f, 18f, 9f, Look.Colors[build.Color]);
                Draw.Words(row, 106f, 12f, Wide - 122f, 44f, build.Name, 34f, Draw.Ink);
                Draw.Words(row, 106f, 53f, Wide - 122f, 32f, PartsOf(build), 24f, Draw.Ink);
                y += 110f;
            }
            y += 6f;
            for (int i = 0; i < 2; i++)
            {
                bool saved = i == 1;
                board.Add(saved ? "tab saved" : "tab all", board.Root, X + i * 204f, y, 196f, 52f, saved ? "saved by you" : "swap it for", 26f, showSaved == saved ? Draw.Chosen : Draw.Pale, () => { showSaved = saved; StopTyping(); Pages.Redraw(); });
            }
            y += 66f;
            if (showSaved) Saved(board, X, y, Wide); else All(board, X, y, Wide);
        }

        private static void All(Board board, float x, float y, float wide)
        {
            const int Across = 6;
            List<NamedSprite> all = Icons.sprites.Skip(1).ToList(); // the first one is "nothing"
            int rows = (all.Count + Across - 1) / Across;
            float step = Mathf.Min(wide / Across, (Low - y) / rows), size = step - 4f, left = x + (wide - step * Across) / 2f;
            for (int i = 0; i < all.Count; i++)
            {
                NamedSprite one = all[i];
                RectTransform spot = board.Add("all " + one.name, board.Root, left + i % Across * step, y + i / Across * step, size, size, size * 0.3f, one.name == Ability ? Draw.Chosen : Draw.Navy, Draw.Clear, () =>
                {
                    AudioManager.Get()?.Play("navigateMenu2");
                    Pages.Swap(player, slot, one);
                    StopTyping();
                    Pages.Redraw();
                });
                Draw.Picture(spot, 3f, 3f, size - 6f, size - 6f, one.sprite);
            }
        }

        private static void Saved(Board board, float x, float y, float wide)
        {
            if (wallet.Saved.Count == 0)
            {
                Draw.Words(board.Root, x + 6f, y, wide - 12f, 120f, "nothing yet. press \"save for later\" to keep a build here.", 26f, Draw.Pale, TextAlignmentOptions.TopLeft, wrap: true);
                return;
            }
            float step = (Low - y) / Wallet.MostSaved;
            foreach (Build build in wallet.Saved.ToList())
            {
                int at = Icons.IndexOf(build.Ability);
                RectTransform row = board.Add("saved " + build.Text, board.Root, x, y, wide - 58f, step - 6f, 22f, Draw.Navy, Draw.Clear, () =>
                {
                    AudioManager.Get()?.Play("navigateMenu2");
                    if (build.Ability != Ability) Pages.Swap(player, slot, Icons.sprites[at]);
                    wallet.Use(build);
                    StopTyping();
                    Pages.Redraw();
                }, off: at < 0); // from a mod that isn't there any more
                float high = step - 6f;
                if (at >= 0) Draw.Picture(row, 8f, 4f, high - 8f, high - 8f, Icons.GetSprite(at));
                Draw.Words(row, high + 8f, 0f, wide - 58f - high - 20f, high, build.Name, 26f, Draw.White);
                RectTransform bin = board.Add("forget " + build.Text, board.Root, x + wide - 50f, y, 50f, high, 22f, Draw.Navy, Draw.Clear, () => { wallet.Forget(build); Pages.Redraw(); });
                Draw.Words(bin, 0f, 0f, 50f, high, "x", 28f, Draw.Pale, TextAlignmentOptions.Center);
                y += step;
            }
        }

        // ---- Middle

        private static void Middle(Board board)
        {
            Build now = Now;
            const float Wide = 830f, In = 20f;
            Transform area = Draw.Framed(board.Root, 500f, 158f, Wide, Low - 158f, 40f, Draw.White, Draw.Ink, 6f).transform;
            float wide = Wide - 12f - 2f * In;
            Preview.Paint(area, In, In, wide, 350f, player, now, Slimes.Icon(player, slot));

            float y = 388f;
            RectTransform box = board.Add("name", area, In, y, 490f, 66f, 22f, Typing ? Draw.White : Draw.Pale, Draw.Ink, () => { if (Typing) StopTyping(); else StartTyping(); Pages.Redraw(); }, off: Fits.For(Ability).Length == 0, thick: 4f);
            nameText = Draw.Words(box, 20f, 0f, 350f, 66f, now.Name, 38f, Draw.Ink);
            if (Typing) Draw.Words(box, 372f, 0f, 100f, 66f, "enter", 24f, Draw.Ink, TextAlignmentOptions.Right);
            else Draw.Words(box, 372f, 0f, 100f, 66f, player.UsesKeyboardAndMouse ? "rename" : now.Named.Length > 0 ? "reset" : "", 24f, Draw.Ink, TextAlignmentOptions.Right);
            for (int i = 0; i < Build.Colors; i++)
            {
                int color = i;
                RectTransform dot = board.Add("color" + i, area, In + 506f + i * 54f, y + 9f, 48f, 48f, 24f, Look.Colors[i], Draw.Ink, () => { wallet.Use(Now.With(color: color)); Pages.Redraw(); }, thick: now.Color == i ? 9f : 3f);
                if (now.Color == i) Draw.Box(dot, 17f, 17f, 14f, 14f, 7f, Draw.Ink);
            }

            y += 84f;
            float half = (wide - 14f) / 2f;
            bool fits = Fits.For(Ability).Length > 0;
            for (int i = 0; i < PartInfo.Most; i++)
            {
                bool has = i < now.Parts.Length;
                Part part = has ? now.Parts[i] : Part.None;
                RectTransform socket = board.Add("socket" + i, area, In + i * (half + 14f), y, half, 88f, 30f, has ? Draw.Chosen : Draw.Pale, has ? Draw.Ink : Draw.Same, () => TakeOff(part), off: !has, thick: 4f);
                if (has) Draw.Picture(socket, 18f, 18f, 52f, 52f, Draw.Icon(part)).color = Draw.Ink;
                Draw.Words(socket, has ? 86f : 20f, has ? 10f : 0f, half - (has ? 100f : 40f), has ? 42f : 88f, has ? part.ToString() : fits ? "room for a part" : "no part fits this one", has ? 36f : 28f, Draw.Ink, has ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
                if (has) Draw.Words(socket, 86f, 48f, half - 100f, 30f, "press to take it off", 22f, Draw.Ink);
            }

            y += 104f;
            float cooldown = 1f, size = 1f, speed = 1f;
            foreach (PartInfo part in now.Parts.Select(PartInfo.Of)) { cooldown *= (float)part.Cooldown; size *= (float)part.Size; speed *= (float)part.Speed; }
            float seconds = Seconds(player.Abilities[slot]);
            Stat(area, In, y, wide, "cooldown", cooldown, seconds > 0f ? (seconds * cooldown).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " seconds" : Change(cooldown), true);
            Stat(area, In, y + 50f, wide, "size", size, Change(size), false);
            Stat(area, In, y + 100f, wide, "speed", speed, Change(speed), false);
            Draw.Words(area, In, y + 146f, wide, 30f, "the dark line is the ability without parts.", 22f, Draw.Ink);

            y += 184f;
            float big = wide * 0.62f;
            bool saved = wallet.Saved.Any(b => b.Text == now.Text), empty = now.Plain && now.Named.Length == 0;
            board.Add("next", area, In, y, big, 82f, "use it next round", 40f, Draw.Orange, () => { AudioManager.Get()?.Play("accept"); Pages.Go(Page.Versus); });
            board.Add("save", area, In + big + 14f, y, wide - big - 14f, 82f, saved ? "saved" : "save for later", 30f, Draw.White, () => { AudioManager.Get()?.Play("accept2"); wallet.Keep(Now); Pages.Redraw(); }, off: saved || empty);
        }

        private static string Change(float times) => Mathf.Abs(times - 1f) < 0.01f ? "normal" : times.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "x";

        private static void Stat(Transform area, float x, float y, float wide, string name, float times, string value, bool moreIsWorse)
        {
            float bar = wide - 340f;
            Draw.Words(area, x, y, 160f, 42f, name, 28f, Draw.Ink);
            Draw.Box(area, x + 160f, y + 11f, bar, 20f, 10f, Draw.Pale);
            Draw.Box(area, x + 160f, y + 11f, Mathf.Clamp(bar * times * 0.4f, 20f, bar), 20f, 10f, Mathf.Abs(times - 1f) < 0.01f ? Draw.Same : times > 1f == moreIsWorse ? Draw.Worse : Draw.Better);
            Draw.Box(area, x + 160f + bar * 0.4f - 2f, y + 5f, 4f, 32f, 2f, Draw.Ink);
            Draw.Words(area, x + 160f + bar, y, 180f, 42f, value, 28f, Draw.Ink, TextAlignmentOptions.Right);
        }

        /// <summary>How long the ability needs without parts. Some keep that number somewhere else.</summary>
        private static float Seconds(GameObject ability)
        {
            foreach (var (type, field) in new[] { (typeof(ShootQuantum), "baseCD"), (typeof(HookshotInstant), "cooldown"), (typeof(Invisibility), "cooldown"), (typeof(InstantAbility), "cooldown"), (typeof(Ability), "Cooldown") })
                if (ability.TryGetComponent(type, out Component found) && (BoplFixedMath.Fix)AccessTools.Field(type, field).GetValue(found) is var time && time > BoplFixedMath.Fix.Zero) return (float)time;
            return 0f;
        }

        // ---- Right

        private static void Parts(Board board)
        {
            const float X = 1360f, Wide = 244f, Gap = 12f;
            Build now = Now;
            float high = (Low - 158f - 44f - 3f * Gap) / 4f;
            for (int i = 0; i < PartInfo.All.Length; i++)
            {
                PartInfo part = PartInfo.All[i];
                bool on = now.Has(part.Part), own = wallet.Owns(part.Part), fits = Fits.Can(Ability, part.Part), full = now.Parts.Length >= PartInfo.Most, poor = wallet.Coins < part.Price;
                string label = !fits ? "doesn't fit" : on ? "take off" : own ? full ? "two parts max" : "put on" : poor ? "costs " + part.Price : "buy for " + part.Price;
                bool off = !fits || !on && (own ? full : poor);
                Transform card = Draw.Box(board.Root, X + i % 2 * (Wide + Gap), 158f + i / 2 * (high + Gap), Wide, high, 28f, on ? Draw.Chosen : own ? Draw.White : Draw.Pale).transform;
                Draw.Picture(card, 14f, 9f, 36f, 36f, Draw.Icon(part.Part)).color = Draw.Ink;
                Draw.Words(card, 60f, 7f, Wide - 72f, 40f, part.Name, 33f, Draw.Ink);
                Draw.Words(card, 14f, 48f, Wide - 24f, 46f, part.Good, 20f, Draw.Ink, TextAlignmentOptions.TopLeft, wrap: true);
                Draw.Words(card, 14f, 95f, Wide - 24f, 46f, part.Bad, 20f, Draw.Warn, TextAlignmentOptions.TopLeft, wrap: true);
                board.Add("part " + part.Name, card, 10f, high - 50f, Wide - 20f, 42f, label, 24f, on ? Draw.White : own ? Draw.Chosen : Draw.Orange, () => Act(part.Part), off);
            }
            Draw.Words(board.Root, X, Low - 36f, 2f * Wide + Gap, 36f, "a part you own works on every ability it fits.", 22f, Draw.Pale, TextAlignmentOptions.Center);
        }

        private static void Act(Part part)
        {
            Build now = Now;
            StopTyping();
            if (now.Has(part)) { TakeOff(part); return; }
            bool bought = false;
            if (!wallet.Owns(part))
            {
                if (!wallet.Buy(part)) { AudioManager.Get()?.Play("smallError"); return; }
                bought = true;
            }
            AudioManager.Get()?.Play(bought ? "accept" : "accept2");
            if (now.Parts.Length < PartInfo.Most) wallet.Use(now.With(parts: now.Parts.Append(part)));
            Pages.Redraw();
        }

        private static void TakeOff(Part part)
        {
            AudioManager.Get()?.Play("return");
            wallet.Use(Now.With(parts: Now.Parts.Where(p => p != part)));
            Pages.Redraw();
        }

        // ---- The name

        private static void StartTyping()
        {
            if (!player.UsesKeyboardAndMouse || Keyboard.current == null) { wallet.Use(Now.With(named: "")); return; }
            Typing = true;
            typed = Now.Named;
            typingSince = Time.frameCount;
            Keyboard.current.onTextInput += Letter;
        }

        internal static void StopTyping()
        {
            if (!Typing) return;
            Typing = false;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= Letter;
            // The name that comes by itself isn't a name of its own, so it keeps changing with the parts.
            string named = Build.Clean(typed);
            wallet.Use(Now.With(named: string.Equals(named, Now.Usual, StringComparison.OrdinalIgnoreCase) ? "" : named));
            Pages.Redraw();
        }

        private static void Letter(char letter)
        {
            if (Time.frameCount == typingSince || typed.Length >= Build.LongestName) return;
            if (!char.IsLetterOrDigit(letter) && " '-!?.".IndexOf(letter) < 0) return;
            if (Draw.Font() is { } font && letter != ' ' && !font.HasCharacter(char.ToLower(letter), true)) return;
            typed += letter;
        }

        private static void Type()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) { StopTyping(); return; }
            if (Time.frameCount != typingSince)
            {
                if (keys.backspaceKey.wasPressedThisFrame && typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
                if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) { StopTyping(); return; }
            }
            if (nameText != null) nameText.text = typed.ToLower() + (Time.unscaledTime % 1f < 0.55f ? "|" : "");
        }
    }
}
