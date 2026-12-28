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
using UnityEngine.SceneManagement;

namespace AbilityWorkshop.PartLab
{
    /// <summary>Plays a round against a bot, walks through the shop like a person would and takes pictures of every page.</summary>
    internal sealed partial class ShopLab : MonoBehaviour
    {
        private int photo, failed;

        private static Player Me => PlayerHandler.Get().GetPlayer(1);
        private static Player Foe => PlayerHandler.Get().GetPlayer(2);
        private static Wallet Mine => Seats.Wallet(Me);
        private static Board Big => (Board)AccessTools.Field(typeof(Pages), "big").GetValue(null);
        private static Board Card => (Board)AccessTools.Field(typeof(Pages), "card").GetValue(null);
        private static string Order(string key, string otherwise) => PartLab.Orders.TryGetValue(key, out string value) ? value : otherwise;

        private static void Say(string text) => PartLab.Log.WriteLine(text);
        private void Check(bool good, string what) { if (!good) failed++; Say((good ? "ok   " : "FAIL ") + what); }
        private static object Wait(float seconds) => new WaitForSecondsRealtime(seconds);

        private IEnumerator Shoot(string name)
        {
            yield return Wait(0.3f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(PartLab.Folder, $"{++photo:00}-{name}.png"));
            yield return null;
            yield return null;
        }

        private static void Match(string[] mine, string[] theirs, bool bot, int people = 2)
        {
            GameLobby.isOnlineGame = false;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            for (int i = 0; i < people; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i == 0 ? 1 : i + 2].playerMaterial, CanUseAbilities = true, UsesKeyboardAndMouse = true };
                foreach (string name in i == 0 ? mine : theirs)
                {
                    NamedSprite pick = SteamManager.instance.abilityIcons.sprites.First(a => a.name == name);
                    player.Abilities.Add(pick.associatedGameObject);
                    player.AbilityIcons.Add(pick.sprite);
                }
                players.Add(player);
            }
            if (bot)
            {
                Type level = AccessTools.TypeByName("GameImprovements.Bots.Level"), persona = AccessTools.TypeByName("GameImprovements.Bots.Persona");
                object First(Type type) => ((Array)AccessTools.Field(type, "All").GetValue(null)).GetValue(0);
                AccessTools.Method(AccessTools.TypeByName("GameImprovements.Bots.BotMatch"), "Add").Invoke(null, new[] { players[1], First(level), First(persona) });
            }
            GameSession.Init();
            GameSession.inMenus = false;
            Updater.PreLevelLoad();
            BlackHole.OnNewLevel();
            Rope.ropeNumber = 0u;
            SceneManager.LoadScene("Level1", LoadSceneMode.Single);
            Updater.PostLevelLoad();
            if (!WinnerTriangleCanvas.HasBeenSpawned) SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
        }

        private static bool Over => WinnerTriangleCanvas.instance != null && WinnerTriangleCanvas.instance.charStatsList.isActiveAndEnabled;
        private static SlimeController? Slime(Player player) => FindObjectsOfType<SlimeController>().FirstOrDefault(s => s.playerNumber == player.Id);

        private IEnumerator EndRound(bool win)
        {
            float until = Time.realtimeSinceStartup + 12f;
            while ((Slime(Me) == null || Slime(Foe) == null) && Time.realtimeSinceStartup < until) yield return null;
            yield return Wait(1.6f);
            if (Slime(win ? Foe : Me) is { } loser && !GameSessionHandler.HasGameEnded()) loser.GetComponent<PlayerCollision>().killPlayer(win ? Me.Id : Foe.Id, true, true);
            while (!Over && Time.realtimeSinceStartup < until) yield return null;
            Check(Over, "score screen is there");
        }

        private IEnumerator Start()
        {
            yield return Wait(0.5f);
            foreach (string line in Pretend.Run()) { if (line.StartsWith("FAIL")) failed++; Say(line); }
            var walk = Order("shop", "1") switch { "hands" => Hands(), "ways" => Ways(), "odd" => new Odd(this).Run(), "mash" => new Odd(this).Mash(), "looks" => new Odd(this).Looks(), "picker" => Picker(), "films" => Films(), "resize" => new Odd(this).Resize(), "replays" => new Odd(this).Replays(), "ends" => new Odd(this).Ends(), "tour" => Tour(), _ => Walk() };
            while (true)
            {
                object? step;
                try { if (!walk.MoveNext()) break; step = walk.Current; }
                catch (Exception e) { failed++; Say("FAIL " + e); break; }
                yield return step;
            }
            Say($"DONE game errors {PartLab.Errors}, failed {failed}");
            Application.Quit();
        }

        private static bool Down(params Key[] keys) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); return true; }

        private static IEnumerator Tap(Key key) { Down(key); yield return Wait(0.08f); Down(); yield return Wait(0.08f); }

        private static IEnumerator Tap(Gamepad pad, GamepadButton button) { InputSystem.QueueStateEvent(pad, new GamepadState(button)); yield return Wait(0.08f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.08f); }

        /// <summary>The shop with a real keyboard's and a real controller's signals, and a bot that wears parts from the first round on.</summary>
        private IEnumerator Hands()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Wallet first = Wallet.Of(0);
            first.Earn(60);
            foreach (Part part in new[] { Part.Quick, Part.Twin, Part.Ghost }) first.Buy(part);
            first.Use(new Build("Bow", new[] { Part.Quick, Part.Twin }, "", 3));
            first.Use(new Build("Dash", new[] { Part.Quick }, "", 1));
            Match(new[] { "Bow", "Dash", "Grenade" }, new[] { "Grenade", "Missile", "Bow" }, true);
            float until = Time.realtimeSinceStartup + 10f;
            while ((Slime(Me) == null || Slime(Foe) == null) && Time.realtimeSinceStartup < until) yield return null;
            string Worn(Player who) => string.Join(", ", Slime(who)!.abilities.Select(a => a.GetComponent<Play.Fitted>()).Select(f => f == null ? "-" : f.Build.Name));
            Check(Worn(Foe).Any(char.IsLetter), "the bot wears parts from the first round: " + Worn(Foe));
            int rings = FindObjectsOfType<Play.PartRing>(true).Length, fitted = Slime(Me)!.abilities.Concat(Slime(Foe)!.abilities).Count(a => a.GetComponent<Play.Fitted>() != null);
            Check(rings == fitted, $"{rings} rings for {fitted} abilities with parts");
            yield return Wait(1.6f);
            yield return Shoot("rings");
            yield return EndRound(true);
            int mine = Foe.Abilities.Sum(a => BotParts.For(Foe, a.name).Parts.Length);
            for (float t = 0f; t < 8f && Pages.Page != Page.Card; t += Time.unscaledDeltaTime) yield return null;
            yield return Wait(0.4f);

            // Keyboard
            yield return Tap(Key.Tab);
            Check(Pages.Page == Page.Workshop, "tab opens the workshop");
            string was = Big.Focus = "slot0"; // the real mouse may lie anywhere
            yield return Tap(Key.RightArrow);
            Check(Big.Focus != was, $"right goes from {was} to {Big.Focus}");
            Big.Focus = "name";
            yield return Tap(Key.Enter);
            Check(WorkshopPage.Typing, "enter on the name starts typing");
            foreach (char letter in "Wasp%: 7") { InputSystem.QueueTextEvent(Keyboard.current, letter); yield return null; }
            yield return Wait(0.1f);
            yield return Shoot("typing");
            yield return Tap(Key.Escape);
            Check(!WorkshopPage.Typing && Pages.Page == Page.Workshop, "escape only ends the typing");
            Check(Mine.For("Bow").Name == "Wasp 7", "the name is " + Mine.For("Bow").Name);
            var menu = FindObjectOfType<ExitGameMenu>();
            yield return Tap(Key.Escape);
            Check(Pages.Page == Page.Card, "escape goes back to the score");
            yield return Wait(0.4f);
            Check(PlayerHandler.Get().PlayerList().All(p => !p.ignoreAllInputs), "the game's own menu stayed closed" + (menu == null ? " (no menu here)" : ""));

            // Controller
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            Me.UsesKeyboardAndMouse = false;
            Me.inputDevice = pad;
            yield return null;
            yield return Tap(pad, GamepadButton.Y);
            Check(Pages.Page == Page.Workshop, "Y opens the workshop on a controller");
            was = Big.Focus = "slot0";
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(1f, 0f) });
            yield return Wait(0.1f);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return Wait(0.1f);
            Check(Big.Focus == "slot2", $"the stick goes from {was} to {Big.Focus}");
            yield return Tap(pad, GamepadButton.A);
            Big.Focus = "part Ghost";
            yield return Tap(pad, GamepadButton.A);
            Check(Mine.For("Grenade").Has(Part.Ghost), "A puts a part on");
            yield return Tap(pad, GamepadButton.B);
            Check(Pages.Page == Page.Card, "B goes back");
            yield return Wait(0.4f);
            Check(Over, "none of that started the next round");
            yield return Tap(pad, GamepadButton.Y);
            Big.Focus = "next";
            yield return Tap(pad, GamepadButton.A);
            yield return Shoot("versus-bot");
            yield return Tap(pad, GamepadButton.A);
            until = Time.realtimeSinceStartup + 8f;
            while (Over && Time.realtimeSinceStartup < until) yield return null;
            Check(!Over, "A starts the next round");
            yield return Wait(1.2f);
            // What a restart of the game does: forget everything and read the file.
            string Pocket(Wallet w) => $"{w.Coins} coins, {string.Join("+", PartInfo.All.Where(i => w.Owns(i.Part)).Select(i => i.Part))}, {Build.Write(w.Active)}";
            first.Keep(first.For("Bow"));
            string before = Pocket(Wallet.Of(0));
            ((System.Collections.IDictionary)AccessTools.Field(typeof(Wallet), "all").GetValue(null)).Clear();
            AccessTools.Field(typeof(Wallet), "read").SetValue(null, false);
            Check(Wallet.Of(0) != first && Pocket(Wallet.Of(0)) == before && Wallet.Of(0).Saved.Count == 1 && Wallet.Of(0).Saved[0].Name == "Wasp 7", "still there after a restart: " + Pocket(Wallet.Of(0)));
            Check(Foe.Abilities.Sum(a => BotParts.For(Foe, a.name).Parts.Length) >= mine, "the bot kept its parts: " + (Slime(Foe) == null ? "(already gone)" : Worn(Foe)));
        }

        /// <summary>Sorting, comparing, trading a part for another one, and the whole workshop with nothing but a controller.</summary>
        private IEnumerator Ways()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            Wallet first = Wallet.Of(0);
            first.Earn(60);
            foreach (Part part in new[] { Part.Quick, Part.Twin, Part.Big }) first.Buy(part);
            first.Use(new Build("Bow", new[] { Part.Quick, Part.Twin }));
            Match(new[] { "Bow", "Dash", "Grenade" }, new[] { "Grenade", "Missile", "Bow" }, true);
            Me.UsesKeyboardAndMouse = false;
            Me.inputDevice = pad;
            yield return EndRound(true);
            for (float t = 0f; t < 8f && Pages.Page != Page.Card; t += Time.unscaledDeltaTime) yield return null;
            yield return Wait(0.4f);
            yield return Tap(pad, GamepadButton.Y);
            Check(Pages.Page == Page.Workshop, "Y opens the workshop");
            Check(Big.Ids.Contains("sort"), "there is a button to sort");
            string Parts() => string.Join(" ", Big.Ids.Where(i => i.StartsWith("part ")).Select(i => i.Substring(5)));
            string kind = Parts();
            int count = PartInfo.All.Length;
            Big.Focus = "part Big"; yield return Wait(0.5f);
            yield return Shoot("compare");
            yield return Tap(pad, GamepadButton.A); yield return Wait(0.1f);
            Build now = Mine.For("Bow");
            Check(now.Parts.Length == 2 && now.Has(Part.Big), "a third part takes the place of one: " + now.Name);
            Check(Mine.Owns(Part.Quick) && Mine.Owns(Part.Twin), "and the other one stays mine");
            yield return Tap(pad, GamepadButton.X); yield return Wait(0.1f);
            string price = Parts();
            Check(price != kind && Big.Ids.Count(i => i.StartsWith("part ")) == count, "X sorts by price: " + price);
            var prices = price.Split(' ').Select(n => PartInfo.All.First(p => p.Name == n)).Where(p => Fits.Can("Bow", p.Part)).Select(p => Mine.Owns(p.Part) ? 0 : p.Price).ToList();
            Check(prices.SequenceEqual(prices.OrderBy(p => p)), "cheap ones first: " + string.Join(" ", prices));
            yield return Shoot("cheap");
            yield return Tap(pad, GamepadButton.X); yield return Wait(0.1f);
            Check(Parts().Split(' ').Take(2).All(n => now.Parts.Any(p => p.ToString() == n)), "then what's on it and what's mine: " + Parts());
            yield return Shoot("yours");
            yield return Tap(pad, GamepadButton.X); yield return Wait(0.1f);
            Check(Parts() == kind, "and by kind again");
            var seen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 3; i++) { yield return Tap(pad, GamepadButton.RightShoulder); yield return Wait(0.1f); seen.Add((string)AccessTools.PropertyGetter(typeof(WorkshopPage), "Ability").Invoke(null, null)); }
            Check(seen.Distinct().Count() == 3 && seen[2] == "Bow", "the shoulder goes through my three: " + string.Join(", ", seen));
            yield return Tap(pad, GamepadButton.LeftShoulder); yield return Wait(0.1f);
            Check((string)AccessTools.PropertyGetter(typeof(WorkshopPage), "Ability").Invoke(null, null) == seen[1], "and back");
            InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1f }); yield return Wait(0.08f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.1f);
            Check(Big.Ids.Any(i => i.StartsWith("all ")), "the trigger opens swapping");
            InputSystem.QueueStateEvent(pad, new GamepadState { leftTrigger = 1f }); yield return Wait(0.08f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.1f);
            Check(Big.Ids.Any(i => i.StartsWith("part ")), "and the other one goes back to the parts");
            yield return Tap(pad, GamepadButton.RightShoulder); yield return Wait(0.1f); // back to the one with parts
            // Every part can be reached with the stick, in every order.
            for (int order = 0; order < 3; order++)
            {
                var been = new System.Collections.Generic.HashSet<string>();
                been.Add("tab parts");
                var open = new System.Collections.Generic.Queue<string>(been);
                while (open.Count > 0)
                {
                    string from = open.Dequeue();
                    foreach (Vector2 way in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                    {
                        Big.Focus = from;
                        AccessTools.Method(typeof(Board), "Step").Invoke(Big, new object[] { way });
                        if (been.Add(Big.Focus)) open.Enqueue(Big.Focus);
                    }
                }
                string[] never = Big.Ids.Where(i => !been.Contains(i)).ToArray();
                Check(never.Length == 0, $"the stick gets everywhere (order {order}, {been.Count} buttons){(never.Length > 0 ? ", never: " + string.Join(", ", never) : "")}");
                Big.Focus = "tab parts";
                yield return Tap(pad, GamepadButton.X); yield return Wait(0.1f);
            }
            yield return Tap(pad, GamepadButton.Y); yield return Wait(0.1f);
            Check(Pages.Page == Page.Versus, "Y is done here, on to the next round");
            yield return Tap(pad, GamepadButton.B); yield return Wait(0.1f);
            Check(Pages.Page == Page.Workshop, "B goes back");
        }

        /// <summary>Points at every part and takes a picture in the middle of its little scene.</summary>
        private IEnumerator Tour()
        {
            Match(Order("kit", "Swap Shot,Bow,Ant Swarm").Split(','), new[] { "Grenade", "Missile", "Bow" }, true);
            yield return EndRound(true);
            for (float t = 0f; t < 10f && Pages.Page != Page.Card; t += Time.unscaledDeltaTime) yield return null;
            yield return Wait(0.5f);
            Mine.Earn(17);
            Card.Press("open1");
            yield return Shoot("empty");
            Big.Press("part Hop");
            yield return Wait(0.2f);
            foreach (PartInfo part in PartInfo.All)
            {
                Big.Focus = "part " + part.Name;
                yield return Wait(Order("at", "0.75") is var at ? float.Parse(at, System.Globalization.CultureInfo.InvariantCulture) : 0f);
                yield return Shoot(part.Name.ToLower());
            }
            Check(Pages.Page == Page.Workshop && Big.Focus.StartsWith("part "), "pointing at parts changes nothing");
            Check(Mine.For(Me.Abilities[0].name).Parts.Length == 1, "and puts nothing on");
        }

        private IEnumerator Walk()
        {
            bool ours = SteamManager.instance.abilityIcons.IndexOf("Shield") >= 0;
            Match(ours ? new[] { "Hawkeye's Bow", "Web Shot", "Shield" } : new[] { "Bow", "Dash", "Grenade" }, ours ? new[] { "Repulsor", "Mjolnir", "Bow" } : new[] { "Rock", "Missile", "Bow" }, true);
            int before = Mine.Coins;
            Check(before == 0, "a new wallet is empty");
            yield return EndRound(true);
            int paid = Me.IsMostRecentWinner ? 3 : 2; // the bot sometimes wins
            Check(Mine.Coins == before + paid, $"winning pays 3 and losing 2 (now {Mine.Coins}), I won {Me.IsMostRecentWinner}, alive {Me.IsAlive}, the bot won {Foe.IsMostRecentWinner}, alive {Foe.IsAlive}");
            yield return Wait(1.5f);
            for (float t = 0f; t < 8f && Pages.Page != Page.Card; t += Time.unscaledDeltaTime) yield return null;
            Check(Pages.Page == Page.Card, "the card shows up after the replay");
            yield return Wait(0.5f);
            yield return Shoot("card");
            Mine.Earn(27); // as if a few more rounds had been played

            Card.Press("open1");
            Check(Pages.Page == Page.Workshop, "the card opens the workshop");
            yield return Shoot("workshop");
            string mine = Me.Abilities[0].name;
            Big.Press("part Quick");
            Check(Mine.Owns(Part.Quick) && Mine.For(mine).Has(Part.Quick) && Mine.Coins == before + paid + 21, $"buying puts the part on ({Mine.Coins} coins left)");
            yield return null; yield return null;
            Big.Press("part Twin");
            Check(Mine.For(mine).Name == "Twin Quick " + mine, "name " + Mine.For(mine).Name);
            yield return null; yield return null;
            Big.Press("color3");
            yield return Wait(0.55f);
            yield return Shoot("two-parts");
            Big.Press("part Big");
            Check(!Mine.Owns(Part.Big) || Mine.For(mine).Parts.Length == 2, "never more than two parts");
            int coins = Mine.Coins;
            yield return null; yield return null;
            Big.Press("save");
            yield return null; yield return null;
            Big.Press("tab saved");
            yield return Shoot("saved");
            Check(Mine.Saved.Count == 1, "saved for later");
            Big.Press("socket0");
            yield return null; yield return null;
            Check(Mine.For(mine).Parts.Length == 1 && Mine.Coins == coins, "taking a part off costs nothing");
            Big.Press("tab swap");
            yield return Shoot("swap");
            yield return null; yield return null;
            Big.Press("slot2");
            yield return null; yield return null;
            Big.Focus = "all Meteor";
            yield return Shoot("swap-about");
            string other = ours ? "Mjolnir" : "Meteor";
            Big.Press("all " + other);
            yield return null; yield return null;
            Check(Me.Abilities[2].name == other, "swapped to " + Me.Abilities[2].name);
            Big.Press("part Quick");
            Check(Mine.For(other).Has(Part.Quick), "a part you own goes on every ability it fits");
            yield return Wait(0.5f);
            yield return Shoot("swapped");
            Big.Press("next");
            Check(Pages.Page == Page.Versus, "the page before the round");
            yield return Shoot("versus");
            Say("the bot has " + string.Join(", ", Foe.Abilities.Select(a => BotParts.For(Foe, a.name).Name)));
            int level = GameSession.CurrentLevel();
            Big.Press("ready");
            Check(Pages.Page == Page.None, "the shop closes");
            float until = Time.realtimeSinceStartup + 8f;
            while (Over && Time.realtimeSinceStartup < until) yield return null;
            Check(!Over, "the next round starts");
            yield return Wait(1.5f);
            Say($"level {level} -> {GameSession.CurrentLevel()}");
            var fitted = Slime(Me)!.abilities.Select(a => a.GetComponent<Play.Fitted>()).Select(f => f == null ? "-" : f.Build.Name);
            Check(fitted.Count(n => n != "-") == 2, "my parts are in the round: " + string.Join(", ", fitted));
            Say("bot parts in the round: " + string.Join(", ", Slime(Foe)!.abilities.Select(a => a.GetComponent<Play.Fitted>()).Select(f => f == null ? "-" : f.Build.Name)));
            yield return Shoot("round");
            yield return EndRound(false);
            Check(Mine.Coins == coins + 2, $"losing pays 2 ({coins} -> {Mine.Coins})");
            yield return Wait(1.5f);
            yield return Shoot("card-lost");
        }
    }
}
