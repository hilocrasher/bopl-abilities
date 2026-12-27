using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using GameImprovements.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    /// <summary>Order standin=1: a made-up controller that only the wrapper knows about, in the menus and in a match.</summary>
    internal sealed class PadLab : MonoBehaviour
    {
        private static Pads.Hands? wrapper;

        private static void Check(bool good, string what) => BotLab.Say($"{(good ? "ok  " : "FAIL")} {what}");
        private static Gamepad? StandIn => Gamepad.all.FirstOrDefault(Pads.IsStandIn);
        private static Pads.Hands Hold(ushort buttons = 0, float x = 0f, float y = 0f) => new Pads.Hands { Buttons = buttons, Left = new Vector2(x, y) };
        private static WaitForSecondsRealtime For(float seconds) => new WaitForSecondsRealtime(seconds);

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return For(1.5f);
            BotLab.Say($"real controllers now: {Gamepad.all.Count}, wrapper {Wine.Here}");
            var clock = Stopwatch.StartNew(); Pads.FromOldWay(); double first = clock.Elapsed.TotalMilliseconds;
            clock.Restart(); for (int i = 0; i < 20; i++) Pads.FromOldWay();
            BotLab.Say($"asking the old way: first {first:0.0} ms, then {clock.Elapsed.TotalMilliseconds / 20:0.00} ms each");
            Pads.Read = slot => slot == 0 ? wrapper : null;

            wrapper = Hold(); yield return For(1.5f);
            Check(StandIn == null, "nothing pressed: nobody steps in");
            Gamepad real = InputSystem.AddDevice<Gamepad>();
            for (int i = 0; i < 4; i++)
            {
                wrapper = Hold(0x1000); InputSystem.QueueStateEvent(real, new GamepadState(GamepadButton.South)); yield return For(0.25f);
                wrapper = Hold(); InputSystem.QueueStateEvent(real, new GamepadState()); yield return For(0.15f);
            }
            Check(StandIn == null, "a controller that works is left alone");
            wrapper = Hold(0x1000); yield return For(0.4f);
            Check(StandIn != null && StandIn.buttonSouth.isPressed, "a controller the game lists but doesn't hear gets a stand-in");
            wrapper = Hold(0, 0.9f, -0.2f); yield return For(0.1f);
            Check(StandIn is { } s && !s.buttonSouth.isPressed && s.leftStick.ReadValue().x > 0.8f, "stick arrives, button is let go");
            wrapper = Hold(0x1000); InputSystem.QueueStateEvent(real, new GamepadState(GamepadButton.South)); yield return For(0.7f);
            Check(StandIn == null, "it leaves once the game hears the real one");
            wrapper = Hold(); InputSystem.RemoveDevice(real); yield return For(0.2f);

            SceneManager.LoadScene("CharacterSelect"); yield return For(1.5f);
            wrapper = Hold(0x1000); yield return For(0.4f); wrapper = Hold(); yield return For(0.2f);
            var seats = FindObjectsOfType<CharacterSelectBox>();
            if (seats.All(b => b.currentGamePad == null)) { wrapper = Hold(0x1000); yield return For(0.2f); wrapper = Hold(); yield return For(0.2f); }
            Check(StandIn != null && seats.Any(b => b.currentGamePad == StandIn), "it takes a seat in the ability screen");
            wrapper = null; yield return For(1.4f);
            Check(StandIn == null, "controller off: it's gone in the menus");

            real = InputSystem.AddDevice<Gamepad>();
            yield return Match(real);
            Player me = PlayerHandler.Get().PlayerList()[0];
            InputSystem.QueueStateEvent(real, new GamepadState { leftStick = new Vector2(1f, 0f) }); yield return For(0.3f);
            Check(Walks(me) > 0.5f, $"the real one plays ({Walks(me):0.0})");
            InputSystem.RemoveDevice(real); yield return For(0.3f);
            wrapper = Hold(0, -1f); yield return For(0.8f);
            Check(StandIn != null && me.inputDevice == StandIn && Walks(me) < -0.5f, $"it goes dead in the match, the stand-in takes over ({Walks(me):0.0})");
            wrapper = null; yield return For(1.3f);
            Check(StandIn != null && Mathf.Abs(Walks(me)) < 0.1f, "off for a moment: stands still, keeps the controller");
            wrapper = Hold(0, 1f); yield return For(1.3f);
            Check(me.inputDevice == StandIn && Walks(me) > 0.5f, "and plays on when it's back");
            BotLab.Finish();
        }

        private static float Walks(Player me) => (float)me.HorizontalAxis();

        private static IEnumerator Match(Gamepad pad)
        {
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            for (int i = 0; i < 2; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, IsLocalPlayer = i == 0, UsesKeyboardAndMouse = i == 1, inputDevice = i == 0 ? pad : null };
                foreach (string name in new[] { "Bow", "Grenade", "Repulsor" })
                {
                    NamedSprite pick = SteamManager.instance.abilityIcons.sprites.First(a => a.name == name);
                    player.Abilities.Add(pick.associatedGameObject);
                    player.AbilityIcons.Add(pick.sprite);
                }
                players.Add(player);
            }
            GameSession.Init();
            GameSession.SetCurrentLevel(2);
            GameSessionHandler.LoadNextLevelScene();
            SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
            yield return null; yield return null; yield return null;
            while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded()) yield return null;
            yield return For(3f);
        }
    }
}
