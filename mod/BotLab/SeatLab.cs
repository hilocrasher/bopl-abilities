using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Bots;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameImprovements.BotLab
{
    /// <summary>Looks at the local character select: its layout, and later the bot seats on it.</summary>
    internal sealed class SeatLab : MonoBehaviour
    {
        private int photo;

        private static IEnumerator Memory(CharacterSelectBox box, string step)
        {
            var picks = box.selectables.OfType<SelectAbility>().ToList();
            SelectColor color = box.selectables.OfType<SelectColor>().First();
            KeyBindButton keys = box.GetComponentInChildren<KeyBindButton>(true);
            var bound = HarmonyLib.AccessTools.FieldRefAccess<KeyBindButton, UnityEngine.InputSystem.InputControl[]>("newBinding_keyboardMouse");
            void Tell(string when) => BotLab.Say($"{when}: abilities {string.Join(",", picks.Select(p => p.abilityIcons.sprites[p.SelectedIndex].name))} color {color.selectedIndex} keys {string.Join(",", bound(keys).Select(k => k == null ? "-" : k.path))} sent {box.playerInit.ability0},{box.playerInit.ability1},{box.playerInit.ability2} color {box.playerInit.color} keys {box.playerInit.keybindOverride?.Count(k => k != null)}");
            yield return new WaitForSecondsRealtime(0.5f);
            Tell(step + " on joining");
            if (step != "write") yield break;
            int next = 2;
            foreach (SelectAbility pick in picks) pick.Select(next += 8);
            color.Select(4);
            bound(keys)[0] = UnityEngine.InputSystem.InputSystem.FindControl("/Keyboard/j");
            bound(keys)[2] = UnityEngine.InputSystem.InputSystem.FindControl("/Mouse/middleButton");
            box.OnEnterReady();
            Tell("chose");
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(1f);
            SceneManager.LoadScene("CharacterSelect");
            yield return new WaitForSecondsRealtime(2.5f);
            CharacterSelectBox[] boxes = FindObjectOfType<CharacterSelectHandler>().characterSelectBoxes;
            if (BotLab.Order("screen", "") == "2")
            {
                foreach (CharacterSelectBox box in boxes) Click(box, "add bot");
                yield return new WaitForSecondsRealtime(1.2f);
                CharacterSelectHandler.TryStartGame();
                int round = 0;
                bool ended = true;
                for (float t = 0f; t < 45f && round < 5; t += Time.unscaledDeltaTime)
                {
                    Time.timeScale = 1f;
                    bool now = GameSessionHandler.HasGameEnded();
                    if (!now && !GameSession.inMenus) for (int i = 0; i < 6 && !GameSessionHandler.HasGameEnded(); i++) Updater.TickSimulation(GameTime.FixedTimeStep);
                    if (ended && !now) BotLab.Say($"{t:0.0} s: round {++round} on level {GameSession.CurrentLevel()}: " + string.Join("; ", PlayerHandler.Get().PlayerList().Select(p => $"P{p.Id} {p.GamesWon} wins {string.Join("/", p.Abilities.Select(a => a.name))}")));
                    ended = now;
                    yield return null;
                }
                yield return Shoot("later");
                BotLab.Finish();
                yield break;
            }
            if (BotLab.Order("screen", "") == "pad") { yield return Pad(boxes); BotLab.Finish(); yield break; }
            yield return Shoot("empty");
            boxes[0].UseskeyboardMouse = true;
            CharacterSelectBox.keyboardMouseIsOccupied = true;
            boxes[0].OnEnterSelect();
            if (BotLab.Order("memory", "") is { Length: > 0 } step) { yield return Memory(boxes[0], step); BotLab.Finish(); yield break; }
            Click(boxes[1], "add bot"); Click(boxes[2], "add bot"); Click(boxes[3], "add bot");
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Shoot("arriving");
            yield return new WaitForSecondsRealtime(1.2f);
            Click(boxes[2], "bot level"); Click(boxes[3], "bot level"); Click(boxes[3], "bot level"); Click(boxes[2], "next team"); Click(boxes[1], "bot ability");
            yield return new WaitForSecondsRealtime(1f);
            Say(boxes);
            yield return Shoot("bots");
            Click(boxes[2], "remove bot");
            yield return new WaitForSecondsRealtime(1.2f);
            Say(boxes);
            yield return Shoot("removed");
            Click(boxes[2], "add bot");
            boxes[0].OnEnterReady();
            yield return new WaitForSecondsRealtime(1.2f);
            Say(boxes);
            yield return Shoot("allready");
            CharacterSelectHandler.TryStartGame();
            yield return new WaitForSecondsRealtime(4f);
            var players = PlayerHandler.Get().PlayerList();
            BotLab.Say($"match: {players.Count} players, {BotMatch.Brains.Count()} bots, scene {SceneManager.GetActiveScene().name}");
            foreach (Player p in players) BotLab.Say($"  P{p.Id} team {p.Team} local {p.IsLocalPlayer} keyboard {p.UsesKeyboardAndMouse} bot {(BotMatch.Of(p) is { } b ? b.Level.Name + " " + b.Persona.Name : "no")} kit {string.Join(", ", p.Abilities.Select(a => a.name))}");
            yield return Shoot("match");
            if (BotLab.Order("out", "") != "") { var me = FindObjectsOfType<SlimeController>().First(x => x.playerNumber == players[0].Id); me.GetComponent<PlayerCollision>().killPlayer(2, false, true, CauseOfDeath.Other); }
            var pace = new Dictionary<bool, (double ticks, float time)>();
            for (float t = 0f; t < 25f && !GameSessionHandler.HasGameEnded(); t += 0.25f)
            {
                bool fast = Extras.Hurry.On;
                double from = Updater.SimulationTicks;
                float began = Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(0.25f);
                pace.TryGetValue(fast, out var sum);
                pace[fast] = (sum.ticks + Updater.SimulationTicks - from, sum.time + Time.realtimeSinceStartup - began);
            }
            foreach (var one in pace) BotLab.Say($"fast forward {one.Key}: {one.Value.ticks / one.Value.time:0} ticks per second for {one.Value.time:0.0} s");
            yield return new WaitForSecondsRealtime(4f);
            yield return Shoot("between");
            BotLab.Say($"round over {GameSessionHandler.HasGameEnded()}, wins {string.Join(" ", players.Select(p => p.GamesWon))}");
            FindObjectOfType<CharacterStatsList>()?.OnClick_AbilitySelect();
            yield return new WaitForSecondsRealtime(3.5f);
            BotLab.Say("back on the select screen: " + SceneManager.GetActiveScene().name + ", keyboard taken " + CharacterSelectBox.keyboardMouseIsOccupied);
            Say(FindObjectOfType<CharacterSelectHandler>().characterSelectBoxes);
            yield return Shoot("back");
            BotLab.Finish();
        }

        /// <summary>Everything a player with a controller can do here, with a controller that only exists in software.</summary>
        private IEnumerator Pad(CharacterSelectBox[] boxes)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            IEnumerator Press(GamepadButton button, string what)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState(button));
                yield return new WaitForSecondsRealtime(0.15f);
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return new WaitForSecondsRealtime(1.2f);
                BotLab.Say($"pressed {button}: {what}");
                Say(boxes);
            }
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Press(GamepadButton.A, "joins");
            boxes[0].OnEnterReady();
            yield return Press(GamepadButton.Y, "one bot");
            yield return Press(GamepadButton.Y, "two bots");
            yield return Press(GamepadButton.RightShoulder, "both change level");
            yield return Shoot("pad");
            yield return Press(GamepadButton.X, "one bot leaves");
            yield return Press(GamepadButton.Start, "match starts");
            yield return new WaitForSecondsRealtime(2f);
            var players = PlayerHandler.Get().PlayerList();
            BotLab.Say($"match: {players.Count} players, {BotMatch.Brains.Count()} bots, scene {SceneManager.GetActiveScene().name}, mouse part busy {Mouse.Pointer.Player != null}, in menus {GameSession.inMenus}");
            yield return Shoot("padmatch");
        }

        private static void Click(CharacterSelectBox box, string name) => box.GetComponentsInChildren<Tap>().First(t => t.name == name).OnPointerClick(null!);

        private static void Say(CharacterSelectBox[] boxes)
        {
            foreach (CharacterSelectBox b in boxes)
                BotLab.Say($"  seat {b.RectangleIndex}: {b.menuState} team {b.playerInit.team} color {b.playerInit.color} kit {b.playerInit.ability0},{b.playerInit.ability1},{b.playerInit.ability2} bot {(Seats.Of(b) is { IsBot: true } s ? s.Level.Name + " " + s.Persona.Name : "no")} keyboard {b.UseskeyboardMouse}");
        }

        internal IEnumerator Shoot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"{photo++}-{name}.png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private static void Tree(Transform at, int depth)
        {
            var rect = at as RectTransform;
            string what = string.Join(" ", at.GetComponents<Component>().Where(c => c != null && !(c is Transform) && !(c is CanvasRenderer)).Select(c =>
                c is TextMeshProUGUI t ? $"TMP('{t.text}' {t.fontSize:0} {t.font.name} {(Color32)t.color} {t.alignment})" : c is Image i ? $"Image({(i.sprite == null ? "none" : i.sprite.name)} {(Color32)i.color} ray {i.raycastTarget})" : c.GetType().Name));
            BotLab.Say(new string(' ', depth * 2) + at.name + (at.gameObject.activeSelf ? "" : " (off)") + (rect != null ? $" at {rect.anchoredPosition} size {rect.rect.size} scale {rect.localScale.x:0.##}" : "") + " " + what);
            if (depth < 6) foreach (Transform child in at) Tree(child, depth + 1);
        }
    }

    internal static class Paths2
    {
        internal static string GetPath(this Transform at) => at.parent == null ? at.name : at.parent.GetPath() + "/" + at.name;
    }
}
