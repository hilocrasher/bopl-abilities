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
    /// Where parts go on abilities. Your three at the top, the one you're working on at the left, and at the right what
    /// you can do with it: put parts on, swap it, or take a build you saved. Pointing at a part shows what it would be
    /// like with it. Every change counts at once, there is nothing to confirm.
    /// </summary>
    internal static class WorkshopPage
    {
        private enum View { Parts, Swap, Saved }

        private const float Low = 1040f, Side = 60f, Under = 240f, Right = 904f, RightWide = 956f;
        private static readonly string[] ShelfNames = { "tune it", "hit harder", "move you", "protect you" };
        private static readonly Color[] ShelfColors = { new Color32(0x6A, 0xA9, 0xDD, 255), new Color32(0xF0, 0x6A, 0x4F, 255), new Color32(0x5F, 0xD0, 0x6A, 255), new Color32(0xB7, 0x8B, 0xF2, 255) };

        private static Player player = null!;
        private static Wallet wallet = null!;
        private static int slot;
        private static View view;
        private static string typed = "", pointed = "";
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
            if (player != who) slot = Order(who)[0];
            view = View.Parts;
            player = who;
            wallet = Seats.Wallet(who);
            if (!Order(who).Contains(slot)) slot = Order(who)[0];
            StopTyping();
        }

        private static readonly Preview film = new Preview();

        internal static void Tick(Board board)
        {
            film.Tick();
            if (Typing) Type();
            if (!Typing && board.Focus != pointed && (Describes(board.Focus) || Describes(pointed))) Pages.Redraw();
        }

        /// <summary>Buttons that change what the page says while you point at them.</summary>
        private static bool Describes(string button) => button.StartsWith("part ") || button.StartsWith("all ");

        internal static void Paint(Board board)
        {
            pointed = board.Focus;
            board.Clear();
            board.Backdrop(Draw.Deep);
            Draw.Words(board.Root, Side, 26f, 900f, 74f, "ability workshop", 62f, Draw.White);
            Draw.Coins(board.Root, 1660f, 32f, 62f, wallet.Coins, Draw.White);
            Three(board);
            Working(board, Pointed());
            Tabs(board);
            if (view == View.Parts) Parts(board, Pointed()); else if (view == View.Swap) Swap(board); else Saved(board);
            board.Add("next", board.Root, Right + 300f, Low - 84f, RightWide - 300f, 84f, "use it next round", 42f, Draw.Orange, () => { AudioManager.Get()?.Play("accept"); Pages.Go(Page.Versus); });
            if (board.Focused == null) board.Focus = pointed = "slot" + slot;
        }

        /// <summary>The part under the mouse or the focus.</summary>
        private static PartInfo? Pointed() => view == View.Parts && pointed.StartsWith("part ") ? PartInfo.All.FirstOrDefault(p => "part " + p.Name == pointed) : null;

        // ---- Top: your three

        private static void Three(Board board)
        {
            const float Gap = 18f, High = 104f;
            int[] order = Order(player);
            float wide = (1920f - 2f * Side - Gap * (order.Length - 1)) / order.Length, x = Side;
            foreach (int i in order)
            {
                int mine = i;
                Build build = wallet.For(player.Abilities[i].name);
                RectTransform tab = board.Add("slot" + i, board.Root, x, 114f, wide, High, 34f, i == slot ? Draw.Chosen : Draw.White, Draw.Ink, () => { slot = mine; StopTyping(); Pages.Redraw(); });
                Slimes.Ability(tab, 16f, 12f, 80f, Slimes.Icon(player, i));
                Draw.Words(tab, 114f, 10f, wide - 134f, 46f, build.Name, 36f, Draw.Ink);
                float at = 114f;
                foreach (Part part in build.Parts)
                {
                    Draw.Box(tab, at, 58f, 34f, 34f, 17f, Look.Colors[build.Color]);
                    Draw.Picture(tab, at + 5f, 63f, 24f, 24f, Draw.Icon(part)).color = Draw.Ink;
                    at += 40f;
                }
                Draw.Words(tab, at + (at > 114f ? 4f : 0f), 58f, wide - at - 24f, 34f, PartsOf(build), 25f, Draw.Ink);
                x += wide + Gap;
            }
        }

        // ---- Left: the one you're working on

        private static void Working(Board board, PartInfo? trying)
        {
            const float Wide = 820f, In = 20f;
            Build now = Now;
            bool tries = trying != null && !now.Has(trying.Part) && Fits.Can(Ability, trying.Part) && now.Parts.Length < PartInfo.Most;
            Build shown = tries ? now.With(parts: now.Parts.Append(trying!.Part)) : now;
            Transform area = Draw.Framed(board.Root, Side, Under, Wide, Low - Under, 40f, Draw.White, Draw.Ink, 6f).transform;
            float wide = Wide - 12f - 2f * In;

            float y = 18f;
            RectTransform box = board.Add("name", area, In, y, 470f, 62f, 22f, Typing ? Draw.White : Draw.Pale, Draw.Ink, () => { if (Typing) StopTyping(); else StartTyping(); Pages.Redraw(); }, off: Fits.For(Ability).Length == 0, thick: 4f);
            nameText = Draw.Words(box, 20f, 0f, 330f, 62f, now.Name, 36f, Draw.Ink);
            Draw.Words(box, 352f, 0f, 100f, 62f, Typing ? "enter" : player.UsesKeyboardAndMouse ? "rename" : now.Named.Length > 0 ? "reset" : "", 24f, Draw.Ink, TextAlignmentOptions.Right);
            for (int i = 0; i < Build.Colors; i++)
            {
                int color = i;
                RectTransform dot = board.Add("color" + i, area, In + 494f + i * 54f, y + 7f, 48f, 48f, 24f, Look.Colors[i], Draw.Ink, () => { wallet.Use(Now.With(color: color)); Pages.Redraw(); }, thick: now.Color == i ? 9f : 3f);
                if (now.Color == i) Draw.Box(dot, 17f, 17f, 14f, 14f, 7f, Draw.Ink);
            }

            y += 76f;
            film.Paint(area, In, y, wide, 356f, player, shown, Slimes.Icon(player, slot), Order(player).Where(i => i != slot).Select(i => Slimes.Icon(player, i)).ToArray());
            if (tries)
            {
                Transform tag = Draw.Box(area, In + wide / 2f - 170f, y + 306f, 340f, 42f, 21f, Draw.Gold).transform;
                Draw.Words(tag, 16f, 0f, 308f, 42f, "this is it with " + trying!.Name, 25f, Draw.Ink, TextAlignmentOptions.Center);
            }

            y += 372f;
            float half = (wide - 14f) / 2f;
            bool fits = Fits.For(Ability).Length > 0;
            for (int i = 0; i < PartInfo.Most; i++)
            {
                bool has = i < now.Parts.Length, next = tries && i == now.Parts.Length;
                Part part = has ? now.Parts[i] : next ? trying!.Part : Part.None;
                RectTransform socket = board.Add("socket" + i, area, In + i * (half + 14f), y, half, 84f, 30f, has ? Draw.Chosen : next ? Draw.Gold : Draw.Pale, has || next ? Draw.Ink : Draw.Same, () => TakeOff(part), off: !has, thick: 4f);
                if (has || next) Draw.Picture(socket, 18f, 17f, 50f, 50f, Draw.Icon(part)).color = Draw.Ink;
                Draw.Words(socket, has || next ? 84f : 20f, has ? 8f : 0f, half - (has || next ? 98f : 40f), has ? 42f : 84f, has ? part.ToString() : next ? part + "?" : fits ? "room for a part" : "no part fits this one", has || next ? 36f : 28f, Draw.Ink, has || next ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
                if (has) Draw.Words(socket, 84f, 46f, half - 98f, 28f, "press to take it off", 22f, Draw.Ink);
            }

            y += 98f;
            float cooldown = 1f, size = 1f, speed = 1f;
            foreach (PartInfo part in shown.Parts.Select(PartInfo.Of)) { cooldown *= (float)part.Cooldown; size *= (float)part.Size; speed *= (float)part.Speed; }
            float seconds = Seconds(player.Abilities[slot]);
            Stat(area, In, y, wide, "cooldown", cooldown, seconds > 0f ? (seconds * cooldown).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " seconds" : Change(cooldown), true);
            Stat(area, In, y + 46f, wide, "size", size, Change(size), false);
            Stat(area, In, y + 92f, wide, "speed", speed, Change(speed), false);

            bool saved = wallet.Saved.Any(b => b.Text == now.Text), empty = now.Plain && now.Named.Length == 0;
            Draw.Words(area, In, y + 150f, wide - 330f, 60f, "the dark line is the ability without parts.", 22f, Draw.Ink, wrap: true);
            board.Add("save", area, In + wide - 310f, y + 148f, 310f, 64f, saved ? "saved" : "save this build", 28f, Draw.White, () => { AudioManager.Get()?.Play("accept2"); wallet.Keep(Now); Pages.Redraw(); }, off: saved || empty);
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

        // ---- Right: what you can do with it

        private const float Inside = Under + 70f, TellAt = 812f, TellHigh = 128f;

        private static void Tabs(Board board)
        {
            const float Gap = 14f, Wide = (RightWide - 2f * Gap) / 3f;
            string[] names = { "put parts on", "swap ability", wallet.Saved.Count > 0 ? $"saved builds ({wallet.Saved.Count})" : "saved builds" };
            for (int i = 0; i < names.Length; i++)
            {
                var goal = (View)i;
                board.Add("tab " + goal.ToString().ToLower(), board.Root, Right + i * (Wide + Gap), Under, Wide, 56f, names[i], 29f, view == goal ? Draw.Chosen : Draw.Pale, () => { view = goal; StopTyping(); Pages.Redraw(); });
            }
        }

        /// <summary>The box under the parts and the abilities that says more about what you point at.</summary>
        private static Transform Tell(Board board) => Draw.Framed(board.Root, Right, TellAt, RightWide, TellHigh, 30f, Draw.White, Draw.Ink, 5f).transform;

        private static void Parts(Board board, PartInfo? pointedAt)
        {
            const float Label = 148f, Gap = 10f, High = 116f, Wide = (RightWide - Label - 4f * Gap) / 4f;
            Build now = Now;
            for (int shelf = 0; shelf < ShelfNames.Length; shelf++)
            {
                float y = Inside + shelf * (High + Gap);
                Draw.Box(board.Root, Right, y, Label, High, 24f, ShelfColors[shelf]);
                Draw.Words(board.Root, Right + 12f, y, Label - 24f, High, ShelfNames[shelf], 33f, Draw.Ink, TextAlignmentOptions.Center, wrap: true);
                int across = 0;
                foreach (PartInfo part in PartInfo.All.Where(p => (int)p.Shelf == shelf))
                {
                    bool on = now.Has(part.Part), own = wallet.Owns(part.Part), fits = Fits.Can(Ability, part.Part);
                    RectTransform tile = board.Add("part " + part.Name, board.Root, Right + Label + Gap + across++ * (Wide + Gap), y, Wide, High, 26f, !fits ? Draw.Navy : on ? Draw.Chosen : own ? Draw.White : Draw.Pale, fits ? Draw.Ink : Draw.Clear, () => Act(part.Part), thick: 4f);
                    Color ink = fits ? Draw.Ink : Draw.Same;
                    Draw.Picture(tile, 14f, 14f, 44f, 44f, Draw.Icon(part.Part)).color = ink;
                    Draw.Words(tile, 66f, 12f, Wide - 78f, 48f, part.Name, 34f, ink);
                    if (!fits) Draw.Words(tile, 14f, 66f, Wide - 28f, 36f, "doesn't fit", 24f, ink);
                    else if (on || own) Draw.Words(tile, 14f, 66f, Wide - 28f, 36f, on ? "on" : "yours", 24f, ink);
                    else Draw.Coins(tile, 14f, 70f, 28f, part.Price, wallet.Coins < part.Price ? Draw.Warn : Draw.Ink);
                }
            }

            Transform tell = Tell(board);
            if (pointedAt == null)
            {
                Draw.Words(tell, 26f, 0f, RightWide - 62f, TellHigh - 10f, Fits.For(Ability).Length == 0 ? "no part fits this one. swap it, or pick another of your three." : "point at a part to see what it does. two fit on one ability, every part has a downside, and what you own works on every ability it fits.", 28f, Draw.Ink, wrap: true);
                return;
            }
            Draw.Picture(tell, 22f, 24f, 70f, 70f, Draw.Icon(pointedAt.Part)).color = Draw.Ink;
            Draw.Words(tell, 112f, 8f, 210f, 54f, pointedAt.Name, 42f, Draw.Ink);
            Draw.Words(tell, 112f, 62f, 210f, 44f, Can(pointedAt), 25f, Draw.Brown, wrap: true);
            Draw.Words(tell, 336f, 12f, 26f, 48f, "+", 38f, Draw.Better);
            Draw.Words(tell, 366f, 12f, RightWide - 396f, 48f, pointedAt.Good, 31f, Draw.Ink);
            Draw.Words(tell, 336f, 60f, 26f, 48f, "-", 38f, Draw.Worse);
            Draw.Words(tell, 366f, 60f, RightWide - 396f, 48f, pointedAt.Bad, 31f, Draw.Warn);
        }

        /// <summary>What pressing it does right now.</summary>
        private static string Can(PartInfo part)
        {
            Build now = Now;
            if (!Fits.Can(Ability, part.Part)) return "doesn't fit";
            if (now.Has(part.Part)) return "press to take off";
            bool full = now.Parts.Length >= PartInfo.Most;
            if (wallet.Owns(part.Part)) return full ? "take one off first" : "press to put on";
            if (wallet.Coins < part.Price) return $"{part.Price - wallet.Coins} more {(part.Price - wallet.Coins == 1 ? "coin" : "coins")}";
            return "press to buy";
        }

        private static void Swap(Board board)
        {
            const float Label = 124f;
            List<Groups.Group> groups = Groups.All();
            float high = (TellAt - 10f - Inside) / groups.Count, x = Right + Label + 10f;
            float step = Mathf.Min((RightWide - Label - 10f) / groups.Max(g => g.Abilities.Count), high - 14f), size = step - 5f;
            foreach (Groups.Group group in groups)
            {
                float y = Inside + groups.IndexOf(group) * high;
                Draw.Box(board.Root, Right, y, Label, high - 10f, 22f, group.Color);
                Draw.Words(board.Root, Right + 8f, y, Label - 16f, high - 10f, group.Name, 30f, Draw.Ink, TextAlignmentOptions.Center);
                Draw.Box(board.Root, Right + Label + 4f, y, RightWide - Label - 4f, high - 10f, 22f, Draw.Navy);
                for (int i = 0; i < group.Abilities.Count; i++)
                {
                    NamedSprite one = group.Abilities[i];
                    bool mine = one.name == Ability;
                    RectTransform spot = board.Add("all " + one.name, board.Root, x + i * step, y + (high - 10f - size) / 2f, size, size, size * 0.3f, mine ? Draw.Chosen : Draw.Navy, Draw.Clear, () =>
                    {
                        AudioManager.Get()?.Play("navigateMenu2");
                        Pages.Swap(player, slot, one);
                        view = View.Parts;
                        board.Focus = "slot" + slot;
                        StopTyping();
                        Pages.Redraw();
                    });
                    Draw.Picture(spot, -3f, -3f, size + 6f, size + 6f, one.sprite);
                }
            }
            Transform tell = Tell(board);
            NamedSprite? at = pointed.StartsWith("all ") ? Icons.sprites.Skip(1).Cast<NamedSprite?>().FirstOrDefault(a => "all " + a!.Value.name == pointed) : null;
            if (at is not { } found)
            {
                Draw.Words(tell, 26f, 0f, RightWide - 62f, TellHigh - 10f, "pick what you want to play instead of " + Ability + ".", 30f, Draw.Ink, wrap: true);
                return;
            }
            Build has = wallet.For(found.name);
            string more = Groups.About(found.name);
            Slimes.Ability(tell, 18f, 12f, 94f, found.sprite);
            Draw.Words(tell, 132f, 8f, 460f, 54f, found.name, 42f, Draw.Ink);
            Draw.Words(tell, 600f, 14f, RightWide - 640f, 46f, Fits.For(found.name).Length == 0 ? "no part fits it" : has.Plain ? "" : "yours has " + PartsOf(has), 25f, Draw.Brown, TextAlignmentOptions.Right);
            Draw.Words(tell, 132f, 62f, RightWide - 172f, 46f, more, 30f, Draw.Ink);
        }

        private static void Saved(Board board)
        {
            if (wallet.Saved.Count == 0)
            {
                Draw.Words(board.Root, Right + 10f, Inside + 10f, RightWide - 20f, 120f, "nothing here yet. put parts on an ability and press \"save this build\" to keep it.", 32f, Draw.Pale, TextAlignmentOptions.TopLeft, wrap: true);
                return;
            }
            float step = (Low - 100f - Inside) / Wallet.MostSaved, high = step - 10f, y = Inside;
            foreach (Build build in wallet.Saved.ToList())
            {
                int at = Icons.IndexOf(build.Ability);
                RectTransform row = board.Add("saved " + build.Text, board.Root, Right, y, RightWide - 80f, high, 24f, Draw.White, Draw.Ink, () =>
                {
                    AudioManager.Get()?.Play("navigateMenu2");
                    if (build.Ability != Ability) Pages.Swap(player, slot, Icons.sprites[at]);
                    wallet.Use(build);
                    view = View.Parts;
                    board.Focus = "slot" + slot;
                    StopTyping();
                    Pages.Redraw();
                }, off: at < 0, thick: 4f); // from a mod that isn't there any more
                if (at >= 0) Slimes.Ability(row, 14f, 6f, high - 12f, Icons.GetSprite(at));
                Draw.Words(row, high + 16f, 0f, 420f, high, build.Name, 32f, Draw.Ink);
                Draw.Words(row, high + 446f, 0f, RightWide - 80f - high - 466f, high, build.Named.Length > 0 ? build.Ability + ", " + PartsOf(build) : PartsOf(build), 25f, Draw.Ink, TextAlignmentOptions.Right);
                RectTransform bin = board.Add("forget " + build.Text, board.Root, Right + RightWide - 70f, y, 70f, high, 24f, Draw.Navy, Draw.Clear, () => { wallet.Forget(build); Pages.Redraw(); });
                Draw.Words(bin, 0f, 0f, 70f, high, "x", 32f, Draw.Pale, TextAlignmentOptions.Center);
                y += step;
            }
        }

        private static void Act(Part part)
        {
            Build now = Now;
            StopTyping();
            if (now.Has(part)) { TakeOff(part); return; }
            if (!Fits.Can(Ability, part) || wallet.Owns(part) && now.Parts.Length >= PartInfo.Most) { AudioManager.Get()?.Play("smallError"); return; }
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
