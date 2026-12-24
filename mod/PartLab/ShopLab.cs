using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbilityWorkshop.Screens;
using AbilityWorkshop.Shop;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbilityWorkshop.PartLab
{
    /// <summary>Plays a round against a bot, walks through the shop like a person would and takes pictures of every page.</summary>
    internal sealed class ShopLab : MonoBehaviour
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

        private static void Match(string[] mine, string[] theirs, bool bot)
        {
            GameLobby.isOnlineGame = false;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            for (int i = 0; i < 2; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i == 0 ? 1 : 3].playerMaterial, CanUseAbilities = true, UsesKeyboardAndMouse = true };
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
            var walk = Walk();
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

        private IEnumerator Walk()
        {
            bool ours = SteamManager.instance.abilityIcons.IndexOf("Shield") >= 0;
            Match(ours ? new[] { "Hawkeye's Bow", "Web Shot", "Shield" } : new[] { "Bow", "Dash", "Grenade" }, ours ? new[] { "Repulsor", "Mjolnir", "Bow" } : new[] { "Rock", "Missile", "Bow" }, true);
            int before = Mine.Coins;
            Check(before == 0, "a new wallet is empty");
            yield return EndRound(true);
            Check(Mine.Coins == before + 3, $"winning pays 3 (now {Mine.Coins})");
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
            Check(Mine.Owns(Part.Quick) && Mine.For(mine).Has(Part.Quick) && Mine.Coins == 24, $"buying puts the part on ({Mine.Coins} coins left)");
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
            Big.Press("tab all");
            yield return null; yield return null;
            Big.Press("slot2");
            yield return null; yield return null;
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
