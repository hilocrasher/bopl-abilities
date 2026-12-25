using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbilityWorkshop.Screens;
using AbilityWorkshop.Shop;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbilityWorkshop.PartLab
{
    internal sealed partial class ShopLab
    {
        /// <summary>Everything a person shouldn't do in the shop: half-typed names, broken files, and mashing every button there is.</summary>
        private sealed class Odd
        {
            private readonly ShopLab lab;
            internal Odd(ShopLab lab) { this.lab = lab; new Harmony("partlab.odd").PatchAll(typeof(OwnFile)); Forget(); }

            private static string File => Path.Combine(PartLab.Folder, "coins.txt");

            /// <summary>Several games play at once, so each one gets a file of its own.</summary>
            [HarmonyPatch(typeof(Wallet), "File", MethodType.Getter)]
            internal static class OwnFile { private static bool Prefix(ref string __result) { __result = File; return false; } }

            private static void Forget()
            {
                ((IDictionary)AccessTools.Field(typeof(Wallet), "all").GetValue(null)).Clear();
                AccessTools.Field(typeof(Wallet), "read").SetValue(null, false);
            }

            private static IEnumerator Type(string text)
            {
                Big.Press("name");
                yield return null;
                yield return null;
                foreach (char letter in text) InputSystem.QueueTextEvent(Keyboard.current, letter);
                yield return null;
                yield return null;
            }

            private static string[] Kit => Me.Abilities.Select(a => a.name).ToArray();

            internal IEnumerator Run()
            {
                // ---- Files
                Wallet Read(string text) { Forget(); System.IO.File.WriteAllText(File, text); return Wallet.Of(0); }
                string junk = new string(Enumerable.Range(0, 4000).Select(i => (char)(i * 7919 % 60000 + 1)).ToArray());
                foreach (var (what, text) in new[]
                {
                    ("empty", ""), ("junk", junk), ("no player", "coins = 5\nparts = Quick"), ("words for numbers", "player = 0\ncoins = lots\nparts = Quick, Nothing, 99, -3\nactive = Bow:x,y:z:;Bow;::::;Bow:1,2,3,4,5,6,7,8:9:Name\nsaved = Nope:1:1:x"),
                    ("huge", "player = 0\ncoins = 99999999999999\n"), ("below zero", "player = 0\ncoins = -40\n"), ("strange seat", "player = -5\ncoins = 3\nplayer = 0\ncoins = 4\nplayer = 0\ncoins = 6\n"),
                    ("too much saved", "player = 0\ncoins = 1\nsaved = " + string.Join(";", Enumerable.Range(0, 60).Select(i => $"Bow:1:{i % 5}:N{i}"))),
                })
                {
                    Wallet w = Read(text);
                    bool good = w.Coins >= 0 && w.Saved.Count <= Wallet.MostSaved && w.Active.All(b => b.Parts.Length <= 2 && b.Parts.All(w.Owns) && Build.Read(b.Text)?.Text == b.Text) && !w.Owns((Part)99) && !w.Owns(unchecked((Part)(-3)));
                    w.Earn(1);
                    lab.Check(good, $"file with {what}: {w.Coins} coins, {w.Saved.Count} saved, active {Build.Write(w.Active)}, parts {string.Join("+", Enum.GetValues(typeof(Part)).Cast<Part>().Where(w.Owns))}");
                }
                Read("player = 0\ncoins = 77\nparts = Quick\nactive = \nsaved = \n");
                Forget();
                using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { Wallet.Of(0).Earn(3); }
                Wallet.Of(0).Earn(3);
                string kept = System.IO.File.ReadAllText(File);
                lab.Check(kept.Contains("coins = 83") && kept.Contains("Quick"), "a file another program holds on to isn't lost: " + kept.Replace("\n", " | ").Replace("\r", ""));
                System.IO.File.Delete(File);
                Forget();

                // ---- Names
                Wallet.Of(0).Earn(300);
                foreach (Part part in new[] { Part.Quick, Part.Twin, Part.Ghost, Part.Big }) Wallet.Of(0).Buy(part);
                Match(new[] { "Bow", "Bow", "Grenade" }, new[] { "Random", "Random", "Random" }, true);
                yield return lab.EndRound(true);
                for (float t = 0f; t < 8f && Pages.Page != Page.Card; t += Time.unscaledDeltaTime) yield return null;
                Pages.Open(Me);
                yield return null;
                yield return Type("Zed");
                Big.Press("slot2");
                yield return null;
                lab.Check(Mine.For("Bow").Named == "Zed" && Mine.For("Grenade").Named == "", $"a half-typed name stays with its ability when you pick another: bow '{Mine.For("Bow").Named}', grenade '{Mine.For("Grenade").Named}'");
                Mine.Use(Mine.For("Bow").With(named: "")); Mine.Use(Mine.For("Grenade").With(named: ""));
                Pages.Redraw();
                yield return null;
                yield return Type("Boomer");
                Big.Press("part Quick");
                yield return null;
                lab.Check(Mine.For("Grenade").Named == "Boomer" && Mine.For("Grenade").Has(Part.Quick), $"it survives putting a part on: '{Mine.For("Grenade").Named}' {WorkshopPage.PartsOf(Mine.For("Grenade"))}");
                Mine.Use(Mine.For("Grenade").With(named: ""));
                Pages.Redraw();
                yield return null;
                yield return Type("Saved one");
                Big.Press("save");
                yield return null;
                lab.Check(Mine.Saved.Any(b => b.Name == "Saved one"), "it's in what you save: " + string.Join(",", Mine.Saved.Select(b => b.Name)));
                yield return Type("Mix");
                string held = Mine.For("Grenade").Named;
                Big.Press("tab swap"); yield return null; yield return null; Big.Press("all Mine");
                yield return null;
                lab.Check(Mine.For("Mine").Named == "", $"it doesn't move to an ability you swap in: mine '{Mine.For("Mine").Named}', grenade '{Mine.For("Grenade").Named}'");
                Big.Press("tab swap"); yield return null; yield return null; Big.Press("all Grenade");
                yield return null;
                yield return Type(new string('w', 60));
                yield return Tap(Key.Enter);
                lab.Check(Mine.For("Grenade").Named.Length <= Build.LongestName, "sixty letters become " + Mine.For("Grenade").Named.Length);
                yield return lab.Shoot("longname");
                for (int i = 0; i < 30; i++) { if (!WorkshopPage.Typing) { Big.Press("name"); yield return null; yield return null; } yield return Tap(Key.Backspace); }
                yield return Type("    :;|=,<b>");
                yield return Tap(Key.Enter);
                lab.Check(Build.Read(Mine.For("Grenade").Text)?.Text == Mine.For("Grenade").Text, "signs that could break things: '" + Mine.For("Grenade").Text + "'");

                // ---- The same ability three times, and Random
                foreach (int slot in new[] { 0, 1, 2 }) { Big.Press("slot" + slot); yield return null; Big.Press("tab swap"); yield return null; yield return null; Big.Press("all Random"); yield return null; }
                Big.Press("color3"); yield return null; Big.Press("name"); yield return null; Big.Press("part Quick"); yield return null; Big.Press("save"); yield return null;
                lab.Check(Kit.All(k => k == "Random") && Mine.For("Random").Plain, "three times Random, nothing fits it");
                yield return lab.Shoot("random");
                // The mouse was on the card's button, and then somebody presses Space for the next round.
                Pages.Go(Page.Card);
                yield return Wait(0.4f);
                RectTransform open = Card.Root.GetComponentsInChildren<RectTransform>().First(r => r.name == "open1");
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = open.TransformPoint(open.rect.center) });
                yield return Wait(0.2f);
                lab.Check(Card.Focus == "open1", "the card notices the mouse");
                yield return Tap(Key.Space);
                yield return Tap(Key.Enter);
                yield return Wait(0.2f);
                lab.Check(!Pages.Busy, "space and enter don't open the workshop again");
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(300f, 300f) });
                if (Over && Pages.Page == Page.Card) Pages.Open(Me);
                yield return null;
                Big.Press("next");
                yield return null;
                yield return lab.Shoot("versus");
                Big.Press("ready");
                float until = Time.realtimeSinceStartup + 8f;
                while ((Over || Slime(Me) == null) && Time.realtimeSinceStartup < until) yield return null;
                yield return Wait(1f);
                lab.Check(Slime(Me) != null || GameSessionHandler.HasGameEnded(), "a round with three times Random");
                yield return lab.EndRound(false);
            }

            // ---- Pictures: four players, odd windows, and the replay with parts on

            internal IEnumerator Looks()
            {
                Wallet.Of(0).Earn(300);
                foreach (Part part in new[] { Part.Quick, Part.Twin, Part.Ghost, Part.Echo }) Wallet.Of(0).Buy(part);
                Mine0(new Build("Bow", new[] { Part.Twin, Part.Echo }, "the arrow from the depths", 3));
                Mine0(new Build("Grappling hook", new[] { Part.Ghost, Part.Quick }, "", 1));
                Mine0(new Build("Grenade", new[] { Part.Twin, Part.Echo }, "wwwwwwwwwwwwwwwwwwwwwwww", 4));
                Match(new[] { "Bow", "Grappling hook", "Grenade" }, new[] { "Hawkeye's Bow", "Invisibility", "Black hole" }, true, 4);
                float until = Time.realtimeSinceStartup + 10f;
                while (Slime(Me) == null && Time.realtimeSinceStartup < until) yield return null;
                yield return Wait(1.4f);
                foreach (int id in new[] { 2, 3, 4 })
                    if (Slime(PlayerHandler.Get().GetPlayer(id)) is { } one) { one.GetComponent<PlayerCollision>().killPlayer(1, true, true); yield return Wait(0.25f); }
                var playing = AccessTools.PropertyGetter(AccessTools.TypeByName("GameImprovements.Extras.FinalKill"), "Playing");
                until = Time.realtimeSinceStartup + 6f;
                while (!(bool)playing.Invoke(null, null) && Time.realtimeSinceStartup < until) yield return null;
                lab.Check((bool)playing.Invoke(null, null), "the replay plays");
                yield return Wait(0.2f);
                yield return lab.Shoot("replay");
                yield return Tap(Key.Tab);
                yield return null;
                lab.Check(!Pages.Busy || !(bool)playing.Invoke(null, null), "tab doesn't open the workshop on top of the replay");
                yield return lab.Shoot("replay2");
                until = Time.realtimeSinceStartup + 10f;
                while (Pages.Page == Page.None && Time.realtimeSinceStartup < until) yield return null;
                foreach (var (wide, high) in new[] { (1024, 768), (1720, 720), (800, 600) })
                {
                    Screen.SetResolution(wide, high, false);
                    yield return Wait(0.6f);
                    Pages.Go(Page.Card);
                    yield return lab.Shoot($"card-{wide}");
                    Pages.Open(Me);
                    yield return lab.Shoot($"shop-{wide}");
                    Pages.Go(Page.Versus);
                    yield return lab.Shoot($"versus-{wide}");
                }
            }

            // ---- One game crashed around the end of a replay and a change of the window size, so each of them many times

            internal IEnumerator Resize()
            {
                Match(new[] { "Bow", "Dash", "Grenade" }, new[] { "Bow", "Dash", "Grenade" }, true, 4);
                yield return Wait(3f);
                var sizes = new[] { (1024, 768), (1720, 720), (800, 600), (1512, 982) };
                int times = 0;
                for (float end = Time.realtimeSinceStartup + float.Parse(Order("seconds", "35")); Time.realtimeSinceStartup < end;)
                {
                    var (wide, high) = sizes[times++ % sizes.Length];
                    Screen.SetResolution(wide, high, false);
                    yield return Wait(0.35f);
                    if (times % 10 == 0) Say($"     {times} sizes");
                }
                lab.Check(true, $"{times} window sizes");
            }

            internal IEnumerator Replays()
            {
                var playing = AccessTools.PropertyGetter(AccessTools.TypeByName("GameImprovements.Extras.FinalKill"), "Playing");
                int times = 0, rounds = 0;
                for (float end = Time.realtimeSinceStartup + float.Parse(Order("seconds", "35")); Time.realtimeSinceStartup < end; rounds++)
                {
                    Match(new[] { "Bow", "Dash", "Grenade" }, new[] { "Bow", "Dash", "Grenade" }, true, 4);
                    yield return Wait(2.2f);
                    foreach (int id in new[] { 2, 3, 4 })
                        if (Slime(PlayerHandler.Get().GetPlayer(id)) is { } one) one.GetComponent<PlayerCollision>().killPlayer(1, true, true);
                    float until = Time.realtimeSinceStartup + 4f;
                    while (!(bool)playing.Invoke(null, null) && Time.realtimeSinceStartup < until) yield return null;
                    if ((bool)playing.Invoke(null, null)) times++;
                    if (rounds % 2 == 0) yield return lab.Shoot("replay");
                    until = Time.realtimeSinceStartup + 5f;
                    while ((bool)playing.Invoke(null, null) && Time.realtimeSinceStartup < until) yield return null;
                    yield return Wait(0.3f);
                    Say($"     {times} replays in {rounds + 1} rounds");
                }
                lab.Check(times >= rounds - 1, $"{times} replays in {rounds} rounds");
            }

            /// <summary>Round, replay, score screen, again and again, with the keys and pictures of the game that crashed.</summary>
            internal IEnumerator Ends()
            {
                var playing = AccessTools.PropertyGetter(AccessTools.TypeByName("GameImprovements.Extras.FinalKill"), "Playing");
                int times = 0, cards = 0;
                for (float end = Time.realtimeSinceStartup + float.Parse(Order("seconds", "45")); Time.realtimeSinceStartup < end; times++)
                {
                    Match(new[] { "Bow", "Grappling hook", "Grenade" }, new[] { "Hawkeye's Bow", "Invisibility", "Black hole" }, true, 4);
                    yield return Wait(1.8f);
                    foreach (int id in new[] { 2, 3, 4 })
                        if (Slime(PlayerHandler.Get().GetPlayer(id)) is { } one) one.GetComponent<PlayerCollision>().killPlayer(1, true, true);
                    float until = Time.realtimeSinceStartup + 4f;
                    while (!(bool)playing.Invoke(null, null) && Time.realtimeSinceStartup < until) yield return null;
                    yield return lab.Shoot("replay");
                    yield return Tap(Key.Tab);
                    until = Time.realtimeSinceStartup + 9f;
                    while (Pages.Page == Page.None && Time.realtimeSinceStartup < until) yield return null;
                    if (Pages.Page != Page.None) cards++;
                    yield return Wait(0.5f);
                    Say($"     {cards} score screens after {times + 1} rounds");
                }
                lab.Check(cards == times, $"{cards} score screens after {times} rounds");
            }

            private static void Mine0(Build build) => Wallet.Of(0).Use(build);

            // ---- Mashing

            private static readonly Key[] keys = { Key.Tab, Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.DownArrow, Key.Enter, Key.Enter, Key.Space, Key.Escape, Key.Backspace, Key.W, Key.A, Key.S, Key.D, Key.E, Key.G, Key.Q };
            private static readonly GamepadButton[] pads = { GamepadButton.A, GamepadButton.A, GamepadButton.B, GamepadButton.X, GamepadButton.Y, GamepadButton.Start, GamepadButton.Select, GamepadButton.LeftShoulder, GamepadButton.RightShoulder, GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadRight };

            private void NewMatch(System.Random random)
            {
                string[] any = SteamManager.instance.abilityIcons.sprites.Skip(1).Select(a => a.name).ToArray();
                string[] Pick() => Enumerable.Range(0, 3).Select(_ => any[random.Next(any.Length)]).ToArray();
                Match(Pick(), Pick(), Order("people", "1") == "1");
            }

            internal IEnumerator Mash()
            {
                bool done = false, stay = Order("stay", "") != "";
                Application.wantsToQuit += () => done;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                var random = new System.Random(int.Parse(Order("seed", "1")));
                Gamepad pad = InputSystem.AddDevice<Gamepad>();
                Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
                var visits = new Dictionary<Page, int>();
                int rounds = 0, pressed = 0, left = 0, wrong = 0;
                var last = new Queue<string>();
                Wallet.Of(0).Earn(40);
                Wallet.Of(1).Earn(25);
                NewMatch(random);
                float end = Time.realtimeSinceStartup + float.Parse(Order("mash", "60")), roundSince = Time.realtimeSinceStartup;
                bool wasOver = false;
                float overSince = 0f;
                while (Time.realtimeSinceStartup < end)
                {
                    if (GameSession.inMenus) { left++; yield return Wait(0.7f); NewMatch(random); roundSince = Time.realtimeSinceStartup; yield return Wait(0.5f); continue; }
                    string did;
                    int what = random.Next(10);
                    if (WorkshopPage.Typing && what < 5) { char c = "abcXYZ019 -'!?.:;|=<>\u00e9\u6f22"[random.Next(23)]; InputSystem.QueueTextEvent(Keyboard.current, c); did = "types " + (int)c; }
                    else if (what < 5) { Key key = keys[random.Next(keys.Length)]; if (stay && !Pages.Busy && key == Key.Escape) key = Key.Tab; Down(key); did = key.ToString(); }
                    else if (what < 8 || !Me.UsesKeyboardAndMouse && what < 6)
                    {
                        // Half of the clicks hit a button of the shop.
                        Vector2 at = new Vector2(random.Next(Screen.width), random.Next(Screen.height));
                        if (stay && !Pages.Busy) at = new Vector2(Screen.width * (0.8f + 0.18f * (float)random.NextDouble()), Screen.height * (0.7f + 0.2f * (float)random.NextDouble()));
                        if (Pages.Busy && random.Next(2) == 0 && Big.Ids.ToList() is { Count: > 0 } ids && Big.Root.GetComponentsInChildren<RectTransform>().FirstOrDefault(r => r.name == ids[random.Next(ids.Count)]) is { } spot) at = spot.TransformPoint(spot.rect.center);
                        InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
                        did = "click " + at;
                    }
                    else if (what < 9) { GamepadButton button = pads[random.Next(pads.Length)]; if (stay && button is GamepadButton.Start or GamepadButton.Select or GamepadButton.X) button = GamepadButton.Y; InputSystem.QueueStateEvent(pad, new GamepadState(button) { leftStick = new Vector2(random.Next(-1, 2), random.Next(-1, 2)) }); did = "pad " + button; }
                    else { bool now = !Me.UsesKeyboardAndMouse; if (random.Next(6) == 0) { Me.UsesKeyboardAndMouse = now; Me.inputDevice = now ? (InputDevice)Keyboard.current : pad; } did = "other device"; }
                    last.Enqueue(did);
                    if (last.Count > 12) last.Dequeue();
                    pressed++;
                    yield return null;
                    if (random.Next(3) == 0) yield return null;
                    Down();
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = mouse.position.ReadValue() });
                    yield return null;
                    if (GameSession.inMenus || PlayerHandler.Get().PlayerList().Count < 2) continue;

                    visits[Pages.Page] = visits.TryGetValue(Pages.Page, out int n) ? n + 1 : 1;
                    Wallet w = Wallet.Of(0);
                    string? bad = w.Coins < 0 ? "coins below zero"
                        : w.Active.Any(b => b.Parts.Length > 2 || b.Parts.Any(p => !w.Owns(p))) ? "parts it can't have: " + Build.Write(w.Active)
                        : w.Active.Concat(w.Saved).Any(b => Fits.For(b.Ability).Length > 0 && Build.Read(b.Text)?.Text != b.Text) ? "a build that can't be read again: " + Build.Write(w.Active.Concat(w.Saved))
                        : WorkshopPage.Typing && Pages.Page != Page.Workshop ? "typing outside of the workshop"
                        : Me.Abilities.Count != 3 || Me.Abilities.Any(a => a == null) || Me.AbilityIcons.Any(a => a == null) ? "abilities " + string.Join(",", Kit)
                        : Me.Abilities.Where((a, i) => a.name != "Random" && SteamManager.instance.abilityIcons.GetSprite(SteamManager.instance.abilityIcons.IndexOf(a.name)) != Me.AbilityIcons[i]).Any() && Over ? "icons don't match the abilities: " + string.Join(",", Kit)
                        : w.Saved.Count > Wallet.MostSaved ? "too much saved" : null;
                    if (bad != null && wrong++ < 5) lab.Check(false, bad + " after " + string.Join(" > ", last));

                    bool over = Over;
                    if (over && !wasOver) { rounds++; overSince = Time.realtimeSinceStartup; }
                    if (!over) overSince = Time.realtimeSinceStartup;
                    if (over != wasOver) roundSince = Time.realtimeSinceStartup;
                    wasOver = over;
                    // Whoever stays in the shop for long gets out like a person would.
                    if (over && Time.realtimeSinceStartup - overSince > 9f)
                    {
                        Me.UsesKeyboardAndMouse = true; Me.inputDevice = Keyboard.current;
                        for (int i = 0; i < 6 && Pages.Busy; i++) { if (i > 2) Pages.Open(Me); yield return Tap(Key.Escape); }
                        lab.Check(!Pages.Busy, "escape leads out of the shop");
                        yield return Wait(0.5f);
                        if (GameSessionHandler.HasGameEnded() && Over) { foreach (AbilitySelectController list in FindObjectsOfType<AbilitySelectController>()) if ((bool)AccessTools.Field(typeof(AbilitySelectController), "isOpen").GetValue(list)) AccessTools.Method(typeof(AbilitySelectController), "openCloseMenu").Invoke(list, null); }
                        yield return Wait(0.3f);
                        // The game itself decided at the start of the round which device this player has.
                        yield return Tap(Key.Space);
                        yield return Wait(0.3f);
                        bool byKey = !Over || (bool)AccessTools.Field(typeof(CharacterStatsList), "isLoading").GetValue(null);
                        if (!byKey) { yield return Tap(pad, GamepadButton.A); Say("     (with the controller)"); }
                        float until = Time.realtimeSinceStartup + 7f;
                        while (Over && Time.realtimeSinceStartup < until) yield return null;
                        lab.Check(!Over || GameSession.inMenus, "the next round starts after " + string.Join(" > ", last));
                        if (Over) yield return lab.Shoot("stuck");
                        overSince = Time.realtimeSinceStartup;
                    }
                    if (!over && Time.realtimeSinceStartup - roundSince > 2.5f && !GameSessionHandler.HasGameEnded() && Slime(random.Next(2) == 0 ? Me : Foe) is { } loser)
                    {
                        loser.GetComponent<PlayerCollision>().killPlayer(loser.playerNumber == Me.Id ? Foe.Id : Me.Id, true, true);
                        roundSince = Time.realtimeSinceStartup;
                    }
                }
                Say($"mashed {pressed} buttons in {rounds} rounds, left the match {left} times, pages {string.Join(", ", visits.Select(v => v.Key + " " + v.Value))}, {Wallet.Of(0).Coins} coins, active {Build.Write(Wallet.Of(0).Active)}");
                lab.Check(wrong == 0, $"{wrong} times something was wrong");
                yield return lab.Shoot("end");
                done = true;
            }
        }
    }
}
