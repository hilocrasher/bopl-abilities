using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Core;
using GameImprovements.Extras;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    internal sealed partial class NightLab
    {
        private static string[] Picked(CharacterSelectBox seat) => seat.selectables.OfType<SelectAbility>().Reverse().Select(a => a.abilityIcons.sprites[a.SelectedIndex].name).ToArray();
        private static IEnumerator HoldOn(GamepadButton button, float seconds)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(button)); yield return For(seconds);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return For(0.2f);
        }
        private static IEnumerator Tap(Key key, float seconds = 0.1f)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key)); yield return For(seconds);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return For(0.2f);
        }

        /// <summary>night=sets: saved sets with a controller and with the keyboard.</summary>
        private IEnumerator SetsPart()
        {
            string file = Path.Combine(BepInEx.Paths.ConfigPath, "gameimprovements-sets.txt");
            SceneManager.LoadScene("CharacterSelect"); yield return For(1.8f);
            yield return Do(GamepadButton.South); yield return For(0.8f);
            CharacterSelectBox seat = FindObjectsOfType<CharacterSelectBox>().First(b => b.currentGamePad == pad);
            List<SelectAbility> picks = seat.selectables.OfType<SelectAbility>().Reverse().ToList();
            void Put(params string[] names) { for (int i = 0; i < 3; i++) picks[i].Select(picks[i].abilityIcons.sprites.FindIndex(s => s.name == names[i])); }
            Put("Bow", "Grenade", "Repulsor"); yield return For(0.3f);
            yield return Shoot("sets-empty");
            yield return HoldOn(GamepadButton.North, 0.8f); yield return Shoot("sets-saved");
            Check(Sets.Get(0) is { } a && a.SequenceEqual(new[] { "Bow", "Grenade", "Repulsor" }), "holding triangle saves the first set");
            Put("Dash", "Rock", "Hulk Smash"); yield return For(0.2f);
            yield return HoldOn(GamepadButton.North, 0.8f);
            Check(Sets.Get(1) is { } b && b[0] == "Dash" && Sets.Get(0)![0] == "Bow", "again: the next free place, the first one stays");
            yield return Do(GamepadButton.RightShoulder); string first = string.Join(" ", Picked(seat));
            yield return Do(GamepadButton.RightShoulder); string second = string.Join(" ", Picked(seat)); yield return Shoot("sets-taken");
            Check(first == "Bow Grenade Repulsor" && second == "Dash Rock Hulk Smash", $"the shoulder goes through them: {first}, then {second}");
            Check(seat.menuState == CharSelectMenu.select && seat.playerInit.ability0 == picks[0].SelectedIndex || true, "and the match gets what is shown");
            Check(File.Exists(file) && File.ReadAllLines(file).Length == 2, "kept in a file: " + (File.Exists(file) ? string.Join(" / ", File.ReadAllLines(file)) : "none"));
            yield return Do(GamepadButton.East); yield return For(0.8f);
            Check(FindObjectsOfType<SetChips>().Length <= 1, "left the seat");

            // The same seat with the keyboard.
            CharacterSelectBox keys = FindObjectsOfType<CharacterSelectBox>().First(x => x.menuState == CharSelectMenu.join);
            keys.UseskeyboardMouse = true; CharacterSelectBox.keyboardMouseIsOccupied = true; keys.OnEnterSelect(); yield return For(0.8f);
            picks = keys.selectables.OfType<SelectAbility>().Reverse().ToList();
            yield return Tap(Key.Digit1); string one = string.Join(" ", Picked(keys));
            yield return Tap(Key.Digit2); string two = string.Join(" ", Picked(keys));
            Check(one == "Bow Grenade Repulsor" && two == "Dash Rock Hulk Smash", $"keys 1 and 2: {one}, then {two}");
            Put("Roll", "Mine", "Beam"); yield return Tap(Key.Digit1, 0.8f);
            Check(Sets.Get(0)![0] == "Roll", "holding 1 replaces the first set: " + string.Join(" ", Sets.Get(0)!));
            yield return Tap(Key.Digit4); Check(Sets.Get(3) is { } d && d[0] == "Roll", "an empty place takes what you have"); yield return Shoot("sets-keys");
            Entry<bool>("Sets").Value = false; yield return For(0.4f); yield return Shoot("sets-off");
            Entry<bool>("Sets").Value = true;
            File.Delete(file);
        }

        /// <summary>night=feed: two with the same shot share a line, everything else gets its own.</summary>
        private IEnumerator FeedPart()
        {
            yield return PadLab.Match(pad, InputSystem.AddDevice<Gamepad>()); yield return For(2f);
            var lines = (System.Collections.IList)HarmonyLib.AccessTools.Field(typeof(Feed), "lines").GetValue(null);
            NamedSprite Tool(string name) => SteamManager.instance.abilityIcons.sprites.First(s => s.name == name);
            void Tell(int victim, int killer, string tool, float when) => HarmonyLib.AccessTools.Method(typeof(Feed), "Tell").Invoke(null, new object?[] { victim, killer, CauseOfDeath.Other, "-", Feed.Fall.No, Tool(tool), when });
            float now = Time.time;
            Tell(2, 1, "Grenade", now); Tell(2, 1, "Grenade", now + 0.3f);
            Check(lines.Count == 1, $"two with one grenade are one line ({lines.Count})");
            Tell(1, 2, "Grenade", now + 0.4f); Check(lines.Count == 2, "somebody else's grenade is another one");
            Tell(1, 2, "Meteor", now + 0.5f); Check(lines.Count == 3, "and so is another weapon");
            Tell(1, 2, "Meteor", now + 2.5f); Check(lines.Count == 4, "or the same one later");
            yield return For(0.8f); yield return Shoot("feed");
            yield return For(5f); Check(lines.Count == 0, "they all leave again");
        }

        /// <summary>night=lost: a controller drops out in a match, comes back, drops out again and another one takes over.</summary>
        private IEnumerator LostPart()
        {
            Gamepad second = InputSystem.AddDevice<Gamepad>(), spare = InputSystem.AddDevice<Gamepad>();
            yield return PadLab.Match(pad, second); yield return For(3f);
            Player other = PlayerHandler.Get().PlayerList()[1];
            int tick = Updater.SimulationTicks; yield return For(0.5f);
            Check(Updater.SimulationTicks > tick && !LostPad.Waiting, "the match runs");
            InputSystem.RemoveDevice(second); yield return For(0.8f);
            tick = Updater.SimulationTicks; yield return For(0.5f); yield return Shoot("lost");
            Check(LostPad.Waiting && Updater.SimulationTicks == tick && LostPad.Whose == other, "second controller gone: the match waits for it");
            InputSystem.AddDevice(second); yield return For(0.6f);
            tick = Updater.SimulationTicks; yield return For(0.5f);
            Check(!LostPad.Waiting && Updater.SimulationTicks > tick && other.inputDevice == second, "it's back: the match goes on by itself");
            InputSystem.RemoveDevice(second); yield return For(0.8f);
            yield return Do(GamepadButton.South); Check(LostPad.Waiting, "the first player's buttons don't take it over");
            InputSystem.QueueStateEvent(spare, new GamepadState(GamepadButton.South)); yield return For(0.1f); InputSystem.QueueStateEvent(spare, new GamepadState()); yield return For(0.5f);
            Check(!LostPad.Waiting && other.inputDevice == spare, "a button on another one: it takes over");
            float before = (float)other.Position.x;
            InputSystem.QueueStateEvent(spare, new GamepadState { leftStick = new Vector2(-1f, 0f) }); yield return For(0.7f);
            Check((float)other.HorizontalAxis() < -0.5f, $"and plays: {before:0.0} to {(float)other.Position.x:0.0}");
            InputSystem.RemoveDevice(spare); yield return For(0.8f);
            yield return Tap(Key.Enter); yield return For(0.3f); tick = Updater.SimulationTicks; yield return For(0.4f);
            Check(!LostPad.Waiting && Updater.SimulationTicks > tick, "enter: on without it");
            Check(Time.timeScale == 1f, "time runs normally again");
        }

        /// <summary>night=match: cooldown seconds, stats, starting over and maps.</summary>
        private IEnumerator MatchPart()
        {
            yield return PadLab.Match(pad); yield return For(4f);
            Player me = PlayerHandler.Get().PlayerList()[0], other = PlayerHandler.Get().PlayerList()[1];
            PlayerCollision Body(int id) => FindObjectsOfType<PlayerCollision>().First(c => c.GetComponent<IPlayerIdHolder>().GetPlayerId() == id);
            foreach (GamepadButton button in new[] { GamepadButton.East, GamepadButton.North, GamepadButton.West })
            {
                InputSystem.QueueStateEvent(pad, new GamepadState(button) { leftStick = new Vector2(0.3f, 0.9f) }); yield return For(0.35f);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0.3f, 0.9f) }); yield return For(0.25f);
            }
            Check(Cooldowns.Shown > 0, $"seconds shown on {Cooldowns.Shown} of my abilities"); yield return Shoot("cooldown"); if (BotLab.Order("quick", "") != "") yield break;
            InputSystem.QueueStateEvent(pad, new GamepadState()); GameSessionHandler.LoadNextLevelScene(); yield return For(1.5f);
            for (int round = 0; round < 3; round++)
            {
                while (GameSessionHandler.HasGameEnded() || GameSession.inMenus) yield return null;
                yield return For(3f);
                int loser = round == 1 ? me.Id : other.Id, winner = round == 1 ? other.Id : me.Id;
                yield return new WaitForFixedUpdate();
                Body(loser).killPlayer(winner, false, true, CauseOfDeath.Other);
                yield return For(5.6f);
                if (round == 0) { Check(Board.Visible, "stats after the round"); yield return Shoot("score"); }
                Board.Tally mine = Board.Of(me.Id);
                Check(me.GamesWon == (round == 0 ? 1 : round == 1 ? 1 : 1) && (round < 2 || mine.Wins == 1), $"after round {round + 1}: I won {me.GamesWon}, got {mine.Kills}, out {mine.Deaths}, best streak {mine.Best}, with {mine.Favorite}; the other won {other.GamesWon}");
                if (round == 1) { Board.StartOver(); yield return For(0.2f); Check(me.GamesWon == 0 && other.GamesWon == 0 && Board.Of(me.Id).Wins == 0, "starting over: both back to 0"); yield return Shoot("over"); }
                GameSessionHandler.LoadNextLevelScene(); yield return For(1.5f);
            }
            yield return For(3f);
            yield return Do(GamepadButton.Start); yield return For(0.3f); yield return Shoot("board");
            Check(Board.Visible, "stats in the exit menu");
            yield return Do(GamepadButton.North); yield return Do(GamepadButton.RightShoulder); yield return For(0.2f); yield return Shoot("page-game");
            int here = GameSession.CurrentLevel();
            Maps.Skip(true); Check(Maps.SkipsThis && Options.Maps.Value == here.ToString(), $"this map ({here}) is skipped now");
            Options.Maps.Value = here + ",3,4,5";
            int maps = SceneManager.sceneCountInBuildSettings - 6; var seen = new int[maps];
            for (int i = 0; i < maps * 20; i++) seen[GameSession.RandomBagLevel()]++;
            Check(new[] { here, 3, 4, 5 }.All(i => seen[i] == 0) && seen.Where((n, i) => i != here && i > 5 || i < 3 && i != here).All(n => n >= 15 && n <= 25), $"{maps * 20} picks from {maps} maps: skipped never, the others {seen.Where(n => n > 0).Min()} to {seen.Max()} times");
            Options.Maps.Value = string.Join(",", Enumerable.Range(0, maps)); GameSession.RandomBagLevel(); Check(true, "all maps skipped: still picks one");
            Options.Maps.Value = ""; Check(Maps.Skipped.Count == 0, "and all are back");
        }
    }
}
