using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Core;
using GameImprovements.Extras;
using GameImprovements.Online;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    internal sealed partial class NightLab
    {
        private static readonly string[][] kits = { new[] { "Bow", "Grenade", "Dash" }, new[] { "Rock", "Mine", "Beam" }, new[] { "Roll", "Drill", "Blink gun" } };

        private static string Has(Player p) => string.Join(" ", new[] { 1, 2, 0 }.Select(i => p.Abilities[i].name)); // as the select screen shows them, from the top down
        private static string Kit(int i) => string.Join(" ", kits[i]);
        private static SetRow? RowOf(int id) => FindObjectsOfType<SetRow>().FirstOrDefault(r => r.GetComponent<AbilitySelectController>().isActiveAndEnabled && r.GetComponent<AbilitySelectController>().GetPlayerId() == id);
        private static int Chips(int id) => RowOf(id) is { } r ? r.GetComponentsInChildren<Bots.Tap>().Length : 0;
        private static IEnumerator Shoulder(Gamepad which, GamepadButton button)
        {
            InputSystem.QueueStateEvent(which, new GamepadState(button)); yield return For(0.1f);
            InputSystem.QueueStateEvent(which, new GamepadState()); yield return For(0.14f);
        }
        private static void Out(int loser, int winner) => FindObjectsOfType<PlayerCollision>().First(c => c.GetComponent<IPlayerIdHolder>().GetPlayerId() == loser).killPlayer(winner, false, true, CauseOfDeath.Other);

        private static void Tree(Transform t, int deep)
        {
            var r = t as RectTransform;
            BotLab.Say($"TREE {new string(' ', deep * 2)}{t.name} at {(r != null ? r.anchoredPosition.ToString("0") : "")} size {(r != null ? r.rect.size.ToString("0") : "")} scale {t.localScale.x:0.00} {(t.gameObject.activeSelf ? "" : "OFF")}");
            foreach (Transform c in t) if (deep < 4) Tree(c, deep + 1);
        }

        /// <summary>night=row people=2: a duel with all four sets full, mostly for the pictures.</summary>
        private IEnumerator RowDuel()
        {
            Sets.Save(0, kits[0]); Sets.Save(1, kits[1]); Sets.Save(2, new[] { "Teleport", "Black hole", "Smoke" }); Sets.Save(3, kits[2]);
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            List<Player> players = PlayerHandler.Get().PlayerList(); players.Clear();
            for (int i = 0; i < 2; i++)
            {
                var one = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, IsLocalPlayer = true, UsesKeyboardAndMouse = i == 1, inputDevice = i == 0 ? pad : null };
                foreach (string name in new[] { "Smoke", "Revival", "Black hole" })
                {
                    NamedSprite pick = SteamManager.instance.abilityIcons.sprites.First(a => a.name == name);
                    one.Abilities.Add(pick.associatedGameObject); one.AbilityIcons.Add(pick.sprite);
                }
                players.Add(one);
            }
            GameSession.Init(); GameSession.SetCurrentLevel(4); GameSessionHandler.LoadNextLevelScene(); SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
            yield return null; yield return null; yield return null;
            while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded()) yield return null;
            yield return For(3f); yield return new WaitForFixedUpdate(); Out(1, 2); yield return For(1.5f);
            while (FinalKill.Playing) yield return null;
            yield return For(5f); Check(Chips(1) == 4 && Chips(2) == 0, $"duel: {Chips(1)} sets for the loser, {Chips(2)} for the winner");
            for (int i = 0; i < 4; i++) { yield return Shoulder(pad, GamepadButton.RightShoulder); yield return Shoot("duel-" + (i + 1)); }
            Check(Has(players[0]) == Kit(2), "all the way to the last one: " + Has(players[0]));
            yield return For(2.2f); yield return Shoot("duel-later");
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 1f) }); yield return For(0.3f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return For(0.9f);
            yield return Shoulder(pad, GamepadButton.LeftShoulder); yield return Shoot("duel-open");
        }

        /// <summary>night=row: four people on one computer. Who's out takes a saved set, during the round and after it.</summary>
        private IEnumerator RowPart()
        {
            if (BotLab.Order("people", "4") == "2") { yield return RowDuel(); yield break; }
            Gamepad third = InputSystem.AddDevice<Gamepad>(), fourth = InputSystem.AddDevice<Gamepad>();
            Sets.Save(0, kits[0]); Sets.Save(1, kits[1]); Sets.Save(2, null!); Sets.Save(3, kits[2]); // the third place stays empty
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            List<Player> players = PlayerHandler.Get().PlayerList(); players.Clear();
            for (int i = 0; i < 4; i++)
            {
                var one = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, IsLocalPlayer = true, UsesKeyboardAndMouse = i == 1, inputDevice = i == 0 ? pad : i == 2 ? third : i == 3 ? fourth : null };
                foreach (string name in new[] { "Smoke", "Revival", "Black hole" })
                {
                    NamedSprite pick = SteamManager.instance.abilityIcons.sprites.First(a => a.name == name);
                    one.Abilities.Add(pick.associatedGameObject); one.AbilityIcons.Add(pick.sprite);
                }
                players.Add(one);
            }
            GameSession.Init(); GameSession.SetCurrentLevel(2); GameSessionHandler.LoadNextLevelScene(); SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
            yield return null; yield return null; yield return null;
            while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded()) yield return null;
            yield return For(3f);
            Player a = players[0], b = players[1], c = players[2], d = players[3];
            string before = Has(a);
            yield return Shoulder(pad, GamepadButton.RightShoulder); yield return Tap(Key.Digit2);
            Check(Has(a) == before && Has(b) == before && Chips(1) == 0, "alive: the buttons change nothing");

            yield return new WaitForFixedUpdate(); Out(1, 4);
            for (int i = 0; i < 6; i++) yield return Shoulder(pad, GamepadButton.RightShoulder);
            Check(!a.IsAlive && !GameSessionHandler.HasGameEnded() && Has(a) == before, "just out: hammering a button changes nothing");
            yield return For(2.4f);
            Check(Chips(1) == 3 && Chips(4) == 0, $"out while the others play on: {Chips(1)} sets shown"); yield return Shoot("row-dead");
            yield return Shoulder(pad, GamepadButton.RightShoulder); string first = Has(a); yield return Shoot("row-took");
            yield return Shoulder(pad, GamepadButton.RightShoulder); string second = Has(a);
            yield return Shoulder(pad, GamepadButton.RightShoulder); string last = Has(a);
            yield return Shoulder(pad, GamepadButton.LeftShoulder); string back = Has(a);
            Check(first == Kit(0) && second == Kit(1) && last == Kit(2) && back == Kit(1), $"R1 goes through them and past the empty one, L1 back: {first} / {second} / {last} / {back}");
            Check(!GameSessionHandler.HasGameEnded() && Has(d) == before, "the round goes on, the others keep theirs");
            Tree(RowOf(1)!.transform.parent, 0);

            Out(2, 4); yield return new WaitForFixedUpdate(); Out(3, 4);
            yield return For(1.5f);
            bool played = FinalKill.Playing; float over = Time.unscaledTime;
            if (played) Check(Chips(1) + Chips(2) + Chips(3) + Chips(4) == 0, "nothing in the way of the replay");
            while (FinalKill.Playing && Time.unscaledTime - over < 15f) yield return null;
            yield return For(5f);
            BotLab.Say($"after the round: replay {played}, playing {FinalKill.Playing}, shopping {Board.Shopping()}, busy {Front.Busy}, lists " + string.Join(", ", FindObjectsOfType<AbilitySelectController>().Select(l => $"{l.GetPlayerId()} {l.isActiveAndEnabled} {l.GetComponent<SetRow>() != null}")));
            Check(GameSessionHandler.HasGameEnded() && Chips(1) == 3 && Chips(2) == 3 && Chips(3) == 3 && Chips(4) == 0, $"after the round: sets for the three who lost ({Chips(1)} {Chips(2)} {Chips(3)}), none for the winner ({Chips(4)})"); yield return Shoot("row-score");
            yield return Tap(Key.Digit2); Check(Has(b) == Kit(1) && Has(c) == before, "key 2: only the one with the keyboard changes: " + Has(b)); yield return Shoot("row-key");
            yield return Tap(Key.Digit3); Check(Has(b) == Kit(1), "an empty place does nothing");
            var chip = RowOf(2)!.GetComponentsInChildren<Bots.Tap>().Last();
            ExecuteEvents.Execute(chip.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler); yield return For(0.2f);
            Check(Has(b) == Kit(2), "a click on 4 takes that one: " + Has(b));
            chip = RowOf(3)!.GetComponentsInChildren<Bots.Tap>().First();
            ExecuteEvents.Execute(chip.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler); yield return For(0.2f);
            Check(Has(c) == before, "the mouse can't change somebody with a controller");
            yield return Shoulder(fourth, GamepadButton.RightShoulder); Check(Has(d) == before, "the winner keeps theirs, as always in Bopl");

            // With the game's own list open.
            InputSystem.QueueStateEvent(third, new GamepadState { leftStick = new Vector2(0f, 1f) }); yield return For(0.3f); InputSystem.QueueStateEvent(third, new GamepadState()); yield return For(0.9f);
            Check(c.HasAbilitySelectOpenend, "the third one opens the list"); yield return Shoot("row-open");
            yield return Shoulder(third, GamepadButton.RightShoulder); yield return Shoot("row-open-took");
            MidGameAbilitySelect circles = RowOf(3)!.GetComponentInChildren<MidGameAbilitySelect>(true);
            Check(Has(c) == Kit(0) && circles.CircleImages[0].sprite == c.AbilityIcons[0] && circles.CircleImages[1].sprite == c.AbilityIcons[2] && c.HasAbilitySelectOpenend, "a set lands in the open list: " + Has(c));
            InputSystem.QueueStateEvent(third, new GamepadState { leftStick = new Vector2(-1f, 0f) }); yield return For(0.15f); InputSystem.QueueStateEvent(third, new GamepadState()); yield return For(0.5f);
            Check(Has(c) != Kit(0), "and can be changed from there: " + Has(c));
            yield return Shoulder(third, GamepadButton.East); yield return For(1f); Check(!c.HasAbilitySelectOpenend, "the list closes again");
            Entry<bool>("Sets").Value = false; yield return For(0.2f); Check(Chips(1) + Chips(2) + Chips(3) == 0, "switched off in the settings: gone"); Entry<bool>("Sets").Value = true; yield return For(0.2f);

            string wantA = Has(a), wantB = Has(b), wantC = Has(c);
            yield return Shoulder(pad, GamepadButton.Start); yield return Tap(Key.Digit1); yield return Tap(Key.Digit1);
            Check(Has(b) == wantB, "once the next round starts, it stays as it is");
            float asked = Time.unscaledTime;
            while (GameSessionHandler.HasGameEnded() && Time.unscaledTime - asked < 8f) yield return null;
            yield return For(2.5f);
            string Real(int id) { SlimeController s = FindObjectsOfType<SlimeController>().First(x => x.playerNumber == id); return string.Join(" ", new[] { 1, 2, 0 }.Select(i => s.abilities[i].name.Replace("(Clone)", ""))); }
            Check(Real(1) == wantA && Real(2) == wantB && Real(3) == wantC && Real(4) == before, $"the new round is played with them: {Real(1)} | {Real(2)} | {Real(3)} | {Real(4)}");
            Check(Chips(1) + Chips(2) + Chips(3) + Chips(4) == 0, "and the row is gone"); yield return Shoot("row-next");
            File.Delete(Path.Combine(BepInEx.Paths.ConfigPath, "gameimprovements-sets.txt"));
        }
    }

    /// <summary>Order takesets=1 next to net=1: both people keep taking other sets whenever they can, also in the moment the next round starts.</summary>
    internal sealed class RowNet : MonoBehaviour
    {
        private readonly Dictionary<int, string> last = new Dictionary<int, string>();
        private float next, told;
        private int took, during, right, late;
        private bool ended = true;

        /// <summary>What the start message makes of the sets: with whom it didn't agree, and how long ago that person had last changed something.</summary>
        [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.ForceLoadNextLevel))]
        private static class Begins
        {
            private static readonly Dictionary<int, string> before = new Dictionary<int, string>();
            private static string All(Player p) => string.Join(" ", p.Abilities.Select(x => x.name));
            private static void Prefix() { before.Clear(); foreach (Player p in PlayerHandler.Get().PlayerList().Where(p => p.IsLocalPlayer)) before[p.Id] = All(p); }
            private static void Postfix()
            {
                foreach (Player p in PlayerHandler.Get().PlayerList().Where(p => p.IsLocalPlayer && before.ContainsKey(p.Id)))
                {
                    string old = before[p.Id];
                    if (old.Contains("Random")) continue; // the owner rolls the dice
                    if (old == All(p)) { kept++; if (Changes.TryGetValue(p.Id, out var c) && Time.unscaledTime - c.at < 60f) keptAfterChange++; continue; }
                    BotLab.Say($"NET sets: P{p.Id} saw {old}, plays {All(p)}, last change {(Changes.TryGetValue(p.Id, out var last) ? Time.unscaledTime - last.at : -1f):0.00} s before the start message");
                }
            }
        }

        private static int kept, keptAfterChange;
        private static readonly Dictionary<int, (string kit, float at)> Changes = new Dictionary<int, (string kit, float at)>();

        private void LateUpdate()
        {
            if (!GameLobby.isOnlineGame || GameSession.inMenus) return;
            foreach (Player p in PlayerHandler.Get().PlayerList().Where(p => p.IsLocalPlayer))
            {
                string kit = string.Join(" ", p.Abilities.Select(x => x.name));
                if (!Changes.TryGetValue(p.Id, out var old) || old.kit != kit) Changes[p.Id] = (kit, Time.unscaledTime);
            }
        }

        private void Start()
        {
            new Harmony("rownet").PatchAll(typeof(Begins));
            string[] names = SteamManager.instance.abilityIcons.sprites.Skip(1).Where(s => s.name != "Random" && s.associatedGameObject != null).Select(s => s.name).ToArray();
            for (int i = 0; i < Sets.Places; i++) Sets.Save(i, Enumerable.Range(0, 3).Select(_ => names[Random.Range(0, names.Length)]).ToArray());
        }

        private void Update()
        {
            if (GameSession.inMenus || !GameLobby.isOnlineGame) { last.Clear(); return; }
            bool over = GameSessionHandler.HasGameEnded();
            if (ended && !over)
                foreach (Player p in PlayerHandler.Get().PlayerList())
                    if (last.TryGetValue(p.Id, out string meant)) { if (meant == string.Join(" ", p.Abilities.Select(x => x.name))) right++; else late++; }
            if (ended && !over) last.Clear();
            ended = over;
            float now = Time.unscaledTime;
            if (now > told + 20f) { told = now; BotLab.Say($"NET sets: took {took}, {during} of them during a round, {right} times played with the last one, {late} times too late, {SameKits.Helped} abilities put right, start message agreed {kept} times, {keptAfterChange} of them after a change"); }
            if (now < next) return;
            next = now + Random.Range(0.02f, 0.25f);
            foreach (SetRow row in FindObjectsOfType<SetRow>())
            {
                AbilitySelectController list = row.GetComponent<AbilitySelectController>();
                if (!list.isActiveAndEnabled || !row.Take(Random.Range(0, Sets.Places))) continue;
                Player p = PlayerHandler.Get().GetPlayer(list.GetPlayerId());
                took++; if (!over) during++;
                last[p.Id] = string.Join(" ", p.Abilities.Select(x => x.name));
            }
        }
    }
}
