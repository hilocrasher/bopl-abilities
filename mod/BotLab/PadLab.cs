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
            if (BotLab.Order("mixup", "") != "") { yield return Mixup(); BotLab.Finish(); yield break; }
            if (BotLab.Order("bridge", "") != "") { yield return Bridge(); BotLab.Finish(); yield break; }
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

        private static System.Net.Sockets.UdpClient mouth = new System.Net.Sockets.UdpClient();

        /// <summary>The same letter that the launcher sends.</summary>
        private static void Post(Pads.Hands? hands, byte slot = 0, System.Net.Sockets.UdpClient? who = null)
        {
            Pads.Hands h = hands ?? default;
            var bytes = new List<byte> { (byte)'B', (byte)'P', (byte)'A', (byte)'D', slot, (byte)(hands == null ? 0 : 1), (byte)h.Buttons, (byte)(h.Buttons >> 8), (byte)(h.LeftTrigger * 255), (byte)(h.RightTrigger * 255) };
            foreach (float side in new[] { h.Left.x, h.Left.y, h.Right.x, h.Right.y }) bytes.AddRange(System.BitConverter.GetBytes((short)(side * 32767)));
            (who ?? mouth).Send(bytes.ToArray(), bytes.Count, "127.0.0.1", MacPads.Port);
        }

        // ---- several controllers that the launcher and the wrapper number differently

        private static readonly Pads.Hands[] three = new Pads.Hands[3];
        private static readonly int[] other = { 2, 0, 1 }; // the wrapper's order, and an old helper's
        private static bool oldHelper, newHelper;
        private static readonly System.Net.Sockets.UdpClient oldMouth = new System.Net.Sockets.UdpClient();

        private static bool Wrapper(int slot, ref Pads.Hands? __result) { __result = slot < 3 ? three[other[slot]] : (Pads.Hands?)null; return false; }

        private static IEnumerator Talking()
        {
            while (true)
            {
                for (byte i = 0; i < 3; i++) { if (oldHelper) Post(three[other[i]], i, oldMouth); if (newHelper) Post(three[i], i); }
                yield return null;
            }
        }

        /// <summary>Order mixup=1: every press has to arrive at one controller only, always the same one.</summary>
        private IEnumerator Mixup()
        {
            new HarmonyLib.Harmony("pad lab").Patch(HarmonyLib.AccessTools.Method(typeof(Pads), "FromWrapper"), new HarmonyLib.HarmonyMethod(typeof(PadLab), nameof(Wrapper)));
            BotLab.Say($"in front {Application.isFocused}, real ones {Gamepad.all.Count}");
            Pads.InFront = () => true;
            var first = new int[3];
            for (int round = 0; round < 3; round++)
            {
                if (round == 0) { newHelper = true; StartCoroutine(Talking()); yield return For(0.5f); }
                if (round == 1) { oldHelper = true; yield return For(0.8f); newHelper = false; yield return For(1.5f); mouth = new System.Net.Sockets.UdpClient(); newHelper = true; yield return For(0.8f); }
                if (round == 2) { oldHelper = false; SceneManager.LoadScene("CharacterSelect"); yield return For(1.5f); }
                string how = round == 0 ? "wrapper in another order" : round == 1 ? "and an old helper still talking" : "ability screen";
                for (int c = 0; c < 3; c++)
                {
                    three[c] = Hold(0x1000); yield return For(0.4f);
                    int[] pressed = Gamepad.all.Where(g => g.buttonSouth.isPressed).Select(g => g.deviceId).ToArray();
                    if (round == 0 && pressed.Length > 0) first[c] = pressed[0];
                    three[c] = Hold(); yield return For(0.25f);
                    int seats = FindObjectsOfType<CharacterSelectBox>().Count(b => b.currentGamePad != null);
                    Check(pressed.Length == 1 && pressed[0] == first[c] && (round < 2 || seats == c + 1), $"{how}: controller {c + 1} plays for {pressed.Length}" + (round == 2 ? $", {seats} seats taken" : ""));
                }
                Check(first.Distinct().Count() == 3 && Gamepad.all.Count == 3, $"{how}: {Gamepad.all.Count} controllers, all different");
            }
            yield return Shoot("pad-three");
        }

        private static Pads.Hands? held;
        private static IEnumerator Holding() { while (true) { Post(held); yield return null; } }
        private static IEnumerator Do(ushort buttons, float x = 0f, float y = 0f, float seconds = 0.12f) { held = Hold(buttons, x, y); yield return For(seconds); held = Hold(); yield return For(0.18f); }
        private static IEnumerator Shoot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, name + ".png")); yield return For(0.3f); }

        /// <summary>
        /// Order bridge=1: the launcher's helper plays a made-up controller from outside, every button once. After that
        /// the lab sends the same letters itself and goes through the ability screen and a match with them.
        /// </summary>
        private IEnumerator Bridge()
        {
            BotLab.Say($"real controllers: {Gamepad.all.Count}, in front {Application.isFocused}");
            var seen = new HashSet<string>();
            float until = Time.realtimeSinceStartup + 30f, longest = 0f, lastBeat = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < until && seen.Count < 24)
            {
                if (StandIn is { } pad)
                {
                    foreach (UnityEngine.InputSystem.Controls.ButtonControl b in pad.allControls.OfType<UnityEngine.InputSystem.Controls.ButtonControl>()) if (b.isPressed) seen.Add(b.path.Substring(pad.path.Length + 1));
                }
                longest = Mathf.Max(longest, Time.realtimeSinceStartup - lastBeat); lastBeat = Time.realtimeSinceStartup;
                yield return null;
            }
            string[] wanted = { "dpad/up", "dpad/down", "dpad/left", "dpad/right", "start", "select", "leftStickPress", "rightStickPress", "leftShoulder", "rightShoulder", "buttonSouth", "buttonEast", "buttonWest", "buttonNorth",
                "leftTrigger", "rightTrigger", "leftStick/up", "leftStick/down", "leftStick/left", "leftStick/right", "rightStick/up", "rightStick/down", "rightStick/left", "rightStick/right" };
            Check(wanted.All(seen.Contains), $"from the launcher's helper into the game: {wanted.Count(seen.Contains)} of {wanted.Length} buttons and directions" + (wanted.All(seen.Contains) ? "" : ", missing " + string.Join(", ", wanted.Where(w => !seen.Contains(w)))));
            for (float t = 0f; t < 50f && MacPads.Count > 0; t += Time.unscaledDeltaTime) yield return null;
            yield return For(2f);
            Check(StandIn == null, "helper gone: the controller is gone too");

            StartCoroutine(Holding());
            SceneManager.LoadScene("CharacterSelect"); yield return For(1.5f);
            held = Hold(); yield return For(0.3f);
            for (int i = 0; i < 3 && FindObjectsOfType<CharacterSelectBox>().All(b => b.currentGamePad == null); i++) yield return Do(0x1000);
            CharacterSelectBox seat = FindObjectsOfType<CharacterSelectBox>().FirstOrDefault(b => b.currentGamePad != null);
            Check(seat != null, "cross takes a seat");
            if (seat == null) yield break;
            yield return For(0.5f); yield return Shoot("pad-seat");
            SelectAbility first = seat.selectables.OfType<SelectAbility>().First();
            string before = first.abilityIcons.sprites[first.SelectedIndex].name;
            for (int i = 0; i < 6 && seat.menuState != CharSelectMenu.abilityGrid; i++) { yield return Do(0x1000); if (seat.menuState != CharSelectMenu.abilityGrid) yield return Do(0x2); }
            Check(seat.menuState == CharSelectMenu.abilityGrid, "cross opens the abilities");
            yield return Do(0x200); yield return Shoot("pad-tab");
            yield return Do(0x8); yield return Do(0x2); yield return Do(0, 1f); yield return Shoot("pad-grid");
            yield return Do(0x1000); yield return For(0.4f);
            string picked = string.Join(", ", seat.selectables.OfType<SelectAbility>().Select(a => a.abilityIcons.sprites[a.SelectedIndex].name));
            Check(seat.menuState != CharSelectMenu.abilityGrid, $"and picks one with d-pad, stick and shoulder: first was {before}, now {picked}");
            for (int i = 0; i < 10 && seat.menuState != CharSelectMenu.ready; i++) { yield return Do(0x2); yield return Do(0x10); }
            Check(seat.menuState == CharSelectMenu.ready, "options gets ready: " + seat.menuState);
            yield return Shoot("pad-ready");
            yield return Do(0x2000); yield return For(0.2f);
            Check(seat.menuState != CharSelectMenu.ready, "circle goes back: " + seat.menuState);

            yield return Match(StandIn!);
            Player me = PlayerHandler.Get().PlayerList()[0];
            held = Hold(0, 1f); yield return For(0.4f); float right = Walks(me);
            held = Hold(0, -1f); yield return For(0.4f); float left = Walks(me);
            Check(right > 0.5f && left < -0.5f, $"the stick walks both ways ({right:0.0}, {left:0.0})");
            held = Hold(); yield return For(0.2f);
            var jobs = new Dictionary<ushort, string>();
            foreach (ushort button in new ushort[] { 0x1000, 0x2000, 0x4000, 0x8000, 0x100, 0x200 })
            {
                held = Hold(button);
                string what = "";
                for (int i = 0; i < 8 && what == ""; i++) { yield return null; what = me.JumpButton_isDown_RAW() ? "jump" : me.AbilityButtonIsDown(0) ? "ability 1" : me.AbilityButtonIsDown(1) ? "ability 2" : me.AbilityButtonIsDown(2) ? "ability 3" : ""; }
                jobs[button] = what;
                held = Hold(); yield return For(0.5f);
            }
            Check(new[] { "jump", "ability 1", "ability 2", "ability 3" }.All(jobs.ContainsValue), "in the match: " + string.Join(", ", jobs.Select(j => $"{j.Key:x} {j.Value}")));
            yield return For(1f);
            ushort bow = jobs.First(j => j.Value == "ability 1").Key;
            held = Hold(bow, 0.7f, 0.7f); yield return For(0.5f);
            Vector2 aim = (Vector2)me.AimVector(); yield return Shoot("pad-aim");
            held = Hold(bow, -0.7f, 0.7f); yield return For(0.3f);
            Vector2 other = (Vector2)me.AimVector();
            Check(aim.x > 0.4f && aim.y > 0.4f && other.x < -0.4f && other.y > 0.4f, $"aiming follows the stick: {aim}, then {other}");
            held = Hold(); yield return For(0.4f);
            // How long from the letter to the game's own button.
            var waits = new List<double>();
            ushort jump = jobs.First(j => j.Value == "jump").Key;
            for (int i = 0; i < 12; i++)
            {
                var clock = Stopwatch.StartNew(); held = Hold(jump);
                while (!me.JumpButton_isDown_RAW() && clock.ElapsedMilliseconds < 500) yield return null;
                waits.Add(clock.Elapsed.TotalMilliseconds); held = Hold(); yield return For(0.25f);
            }
            waits.Sort();
            Check(waits[waits.Count / 2] < 60, $"from pressing to jumping: usually {waits[waits.Count / 2]:0} ms, at most {waits.Last():0} ms, a picture takes {Time.smoothDeltaTime * 1000f:0} ms");
        }

        private static float Walks(Player me) => (float)me.HorizontalAxis();

        internal static IEnumerator Match(Gamepad pad, Gamepad? second = null)
        {
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            for (int i = 0; i < 2; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, IsLocalPlayer = i == 0 || second != null, UsesKeyboardAndMouse = i == 1 && second == null, inputDevice = i == 0 ? pad : second ?? null };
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
