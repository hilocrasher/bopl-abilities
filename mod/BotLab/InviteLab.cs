using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Online;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    /// <summary>
    /// The friend list and the invite card with made-up friends: nobody gets a real message. Clicks go through the
    /// game's own pointer, so a button that something else covers counts as broken. pads=N only lists controllers for N seconds.
    /// </summary>
    internal sealed class InviteLab : MonoBehaviour
    {
        private static readonly List<string> did = new List<string>();
        private static ulong room = 500;

        private static void Check(bool good, string what) => BotLab.Say($"{(good ? "ok  " : "FAIL")} {what}");

        [System.Runtime.InteropServices.DllImport("xinput1_4.dll")] private static extern int XInputGetState(int which, byte[] state);

        private static IEnumerator Pads(float seconds)
        {
            string was = "", rawWas = "";
            BotLab.Say("all devices: " + string.Join(", ", InputSystem.devices.Select(d => $"{d.GetType().Name} '{d.displayName}' {d.description.interfaceName} on {d.enabled}")));
            InputSystem.onDeviceChange += (d, change) => BotLab.Say($"change {change}: {d.GetType().Name} {d.displayName}");
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                string now = string.Join("; ", InputSystem.devices.Where(d => d is Gamepad || d is Joystick).Select(d => $"{d.GetType().Name} {d.displayName}" + (d is Gamepad g ? $" south {g.buttonSouth.isPressed} east {g.buttonEast.isPressed} stick {g.leftStick.ReadValue().magnitude > 0.4f}" : "")));
                string raw = "";
                for (int i = 0; i < 4; i++) { var state = new byte[16]; int said = XInputGetState(i, state); raw += said == 0 ? $"#{i} buttons {state[4] | state[5] << 8:x} stick {Mathf.Abs(System.BitConverter.ToInt16(state, 8)) > 12000}; " : $"#{i} error {said}; "; }
                if (raw != rawWas) BotLab.Say($"{t:0.0} s xinput {raw}");
                rawWas = raw;
                if (now != was) BotLab.Say($"{t:0.0} s focus {Application.isFocused} pads: {(now == "" ? "none" : now)}");
                was = now;
                yield return null;
            }
        }

        private static Tap? Find(string name, string parent = "") => Resources.FindObjectsOfTypeAll<Tap>().FirstOrDefault(t => t.name == name && t.isActiveAndEnabled && (parent == "" || t.transform.parent.name == parent));

        /// <summary>Clicks what the pointer would really hit in the middle of the button.</summary>
        private static bool Click(string name, string parent = "")
        {
            Tap? tap = Find(name, parent);
            if (tap == null || EventSystem.current == null) { BotLab.Say($"  no {name}, event system {EventSystem.current != null}"); return false; }
            var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, tap.transform.position) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0 || hits[0].gameObject != tap.gameObject) { BotLab.Say($"  {name} is covered by {(hits.Count == 0 ? "nothing" : hits[0].gameObject.name)}"); return false; }
            tap.OnPointerClick(data);
            return true;
        }

        private static IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return null; yield return null;
        }

        private static IEnumerator Push(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(button));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null; yield return null;
        }

        private static IEnumerator Shoot(string name)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, name + ".png"));
            yield return null; yield return null;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(1.5f);
            if (BotLab.Order("pads", "") is { Length: > 0 } seconds) { yield return Pads(float.Parse(seconds)); BotLab.Finish(); yield break; }
            BotLab.Say($"real list: {Invites.Friends().Count} online, {Invites.Friends().Count(m => m.Playing)} in Bopl, my lobby {(Invites.MyRoom() != 0 ? "is there" : "is missing")}");
            Invites.Friends = () => new List<Mate> { new Mate(11, "Zoe", false, 0), new Mate(12, "Max the very long name of a friend", true, 900), new Mate(13, "Ava", true, 0), new Mate(14, "Ben", false, 0), new Mate(15, "Cleo", false, 0), new Mate(16, "Dan", false, 0), new Mate(17, "Eli", false, 0) };
            Invites.Send = id => { did.Add("invite " + id); return true; };
            Invites.MyRoom = () => room;
            Invites.Enter = (to, from) => { did.Add($"join {to} from {from}"); room = to; };

            FindObjectOfType<InviteFriendsButton>(true).InputActive = true;
            FindObjectOfType<InviteFriendsButton>(true).Click();
            yield return new WaitForSecondsRealtime(0.5f);
            Check(FriendList.IsOpen, "the main menu's button opens the list");
            yield return Shoot("list");
            Check(Click("invite", "friend 1"), "clicked invite in row 2");
            yield return null; yield return null;
            Check(did.SequenceEqual(new[] { "invite 12" }), "one invite went out: " + string.Join(", ", did));
            yield return Shoot("sent");
            Check(Click("more"), "next page"); yield return Shoot("page2");
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(!FriendList.IsOpen && SceneManager.GetActiveScene().name == "MainMenu", "escape closes the list and nothing else");

            Invites.Came(13, "Ava", 900);
            yield return Shoot("card");
            Check(Click("no"), "clicked no"); yield return null; yield return null;
            Check(Invites.Waiting == null && did.Count == 1, "a refused invite is gone");
            Invites.Came(13, "Ava", 900);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(Click("yes"), "clicked join");
            yield return new WaitForSecondsRealtime(2f);
            Check(did.Last() == "join 900 from 13" && SceneManager.GetActiveScene().name == "ChSelect_online", $"joining leads to the online screen: {did.Last()}, {SceneManager.GetActiveScene().name}");
            yield return Shoot("online");
            CharacterSelectHandler_online screen = FindObjectOfType<CharacterSelectHandler_online>();
            Gamepad pad = InputSystem.AddDevice<Gamepad>(); // the game only lets keys take the seat while a controller is there
            yield return null;
            screen.ClickFindButton();
            yield return new WaitForSecondsRealtime(0.4f);
            Check(FriendList.IsOpen, "the online screen's button opens the list");
            yield return Press(Key.DownArrow); yield return Press(Key.DownArrow);
            yield return Shoot("online-list");
            yield return Press(Key.Enter);
            Check(did.Last() == "invite 12", "keys invite the second friend: " + did.Last());
            Check(!CharacterSelectBox.keyboardMouseIsOccupied && screen.characterSelectBox.menuState == CharSelectMenu.join, "the seat behind the list didn't take those keys");
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(1f);
            Check(!FriendList.IsOpen && SceneManager.GetActiveScene().name == "ChSelect_online" && screen.enabled, "escape closes only the list");
            screen.ClickFindButton();
            yield return new WaitForSecondsRealtime(0.4f);
            int before = did.Count;
            yield return Push(pad, GamepadButton.DpadDown); yield return Push(pad, GamepadButton.South);
            Check(did.Count == before + 1 && screen.characterSelectBox.menuState == CharSelectMenu.join, "a controller invites too, and the seat stays free: " + did.Last());
            yield return Push(pad, GamepadButton.East);
            Check(!FriendList.IsOpen, "circle closes the list");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Push(pad, GamepadButton.South);
            Check(screen.characterSelectBox.menuState != CharSelectMenu.join && screen.characterSelectBox.currentGamePad == pad, "afterwards the controller takes the seat");
            yield return Shoot("seat");
            CharacterSelectHandler_online.CheckForMods();
            BotLab.Finish();
        }
    }
}
