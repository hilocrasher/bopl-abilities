using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Online;
using Code = GameImprovements.Online.Code;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    /// <summary>
    /// The friends screen and the invite card with made-up friends: nobody gets a real message. Clicks go through the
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
            Logic();

            // Made-up friends that live in this very game. Their letters go straight from one list to the other.
            Crew Friend(ulong id, string name, int color, Doing doing, ulong at)
            {
                id += P;
                var made = new Crew(id, name, null, (to, letter) => post.Add((id, to, letter))) { Version = Plugin.Version, Doing = doing, Room = at, Known = _ => true };
                made.Paint(color);
                made.Waved = b => did.Add(name + " sees a wave from " + b.Name);
                made.Invited = (b, to) => did.Add($"{name} invited to {to}");
                made.Welcome = from => { did.Add(name + " opens"); return at; };
                others[id] = made;
                return made;
            }
            string notes = Path.Combine(BotLab.Folder, "friends.txt");
            Crew me = Buddies.Connect(new Crew(P + 1001, "Robin", notes, (to, letter) => post.Add((P + 1001, to, letter))) { Known = id => id is >= P + 11 and <= P + 16 });
            Invites.MyRoom = () => room;
            Invites.Ticket = id => did.Add("ticket " + id);
            Invites.Enter = (to, from) => { did.Add($"join {to} from {from}"); room = to; };
            string clip = "";
            FriendList.Paste = () => clip;
            FriendList.Copy = text => clip = text;
            StartCoroutine(Postman(me));

            FindObjectOfType<InviteFriendsButton>(true).InputActive = true;
            FindObjectOfType<InviteFriendsButton>(true).Click();
            yield return new WaitForSecondsRealtime(0.5f);
            Check(FriendList.IsOpen, "the main menu's button opens the list");
            yield return Shoot("list-empty");
            Check(Click("add"), "clicked add friend"); yield return Shoot("add");
            Check(Click("do your code, give it to a friend"), "clicked copy"); yield return null;
            Check(clip == Code.Pretty(me.Code) && me.Shared, "my code is copied: " + clip.Length + " signs");
            Crew max = Friend(12, "Max", 0xF0504F, Doing.Picking, 900);
            max.Known = _ => false;
            max.Share();
            string real = max.Code;
            clip = "here's my code: " + Code.Pretty(real.Substring(0, 11) + (real[11] == 'A' ? 'B' : 'A'));
            Check(Click("do a friend's code"), "clicked paste"); yield return new WaitForSecondsRealtime(0.4f);
            Check(!me.Friends.Any(), "a code with a typo adds nobody");
            yield return Shoot("add-typo");
            for (int i = 0; i < 14; i++) InputSystem.QueueTextEvent(Keyboard.current, '\b');
            yield return null; yield return null;
            clip = "yo here's my code:\n" + Code.Pretty(real).ToLower() + " add me";
            Click("do a friend's code"); yield return new WaitForSecondsRealtime(0.6f);
            Check(me.Find(P + 12) is { Asking: false, Name: "Max" } && max.Find(P + 1001) is { Name: "Robin" }, "a code in the middle of a message, and both have each other");
            yield return Shoot("add-done");
            Crew ben = Friend(17, "Ben", 0xF7D24A, Doing.Menu, 800); ben.Known = _ => false; ben.Share();
            foreach (char c in ben.Code) InputSystem.QueueTextEvent(Keyboard.current, char.ToLower(c));
            yield return null; yield return null; yield return Shoot("add-typed");
            yield return Press(Key.Enter); yield return new WaitForSecondsRealtime(0.4f);
            Check(me.Find(P + 17) is { Asking: false }, "a typed code works too, letters like w, a, s and d included");
            Check(Click("do your name"), "clicked change name"); yield return null;
            InputSystem.QueueTextEvent(Keyboard.current, '!'); yield return null; yield return null; yield return Press(Key.Enter); yield return new WaitForSecondsRealtime(0.4f);
            Check(me.Name == "Robin!" && max.Find(P + 1001)!.Name == "Robin!", "a new name shows up at the friends': " + max.Find(P + 1001)!.Name);
            Friend(13, "Ava", 0xB57BF2, Doing.Playing, 0).Meet(P + 1001, "Robin!");
            Friend(14, "Zoe the very long name of a friend", 0x4FD8F0, Doing.Picking, 700).Meet(P + 1001, "Robin!");
            Friend(15, "Sam", 0xFF9AD5, Doing.Menu, 600).Meet(P + 1001, "Robin!");
            Friend(16, "Lee", 0x59C95A, Doing.Menu, 500).Meet(P + 1001, "Robin!");
            for (int i = 0; i < 7; i++) me.Score(P + 12, i % 7 < 4);
            others[P + 16].Bye();
            yield return new WaitForSecondsRealtime(0.8f);
            Click("back"); yield return Shoot("list");
            Check(me.Friends.Count() == 6, "people you meet show up by themselves: " + string.Join(", ", me.Friends.Select(b => b.Name + (me.Here(b) ? "" : " (gone)"))));
            int row = Enumerable.Range(0, 5).First(i => GameObject.Find("friend " + i)?.GetComponentsInChildren<TextMeshProUGUI>().Any(w => w.text == "Max") == true);
            did.Clear();
            Check(Click("wave", "friend " + row), "clicked wave"); yield return new WaitForSecondsRealtime(0.2f);
            Check(did.Contains("Max sees a wave from Robin!"), "the wave arrives");
            yield return Shoot("wave");
            Check(Click("main", "friend " + row), "clicked join at Max, who waits in a lobby"); yield return new WaitForSecondsRealtime(2.2f);
            Check(did.Contains("Max opens") && did.Contains("join 900 from " + (P + 12)) && SceneManager.GetActiveScene().name == "ChSelect_online", $"his door opens and I'm in: {string.Join(", ", did)}, {SceneManager.GetActiveScene().name}");
            SceneManager.LoadScene("MainMenu"); room = 500; yield return new WaitForSecondsRealtime(1.5f);
            FindObjectOfType<InviteFriendsButton>(true).InputActive = true;
            FindObjectOfType<InviteFriendsButton>(true).Click(); yield return new WaitForSecondsRealtime(0.8f);
            row = Enumerable.Range(0, 5).First(i => GameObject.Find("friend " + i)?.GetComponentsInChildren<TextMeshProUGUI>().Any(w => w.text == "Sam") == true);
            did.Clear();
            Check(Click("main", "friend " + row), "clicked invite at Sam"); yield return new WaitForSecondsRealtime(0.3f);
            Check(did.Contains("ticket " + (P + 15)) && did.Contains("Sam invited to 500"), "the invite arrives: " + string.Join(", ", did));
            yield return Shoot("sent");
            Check(Click("more"), "next page"); yield return Shoot("page2");
            Check(Click("edit"), "clicked edit"); yield return Shoot("edit");
            Check(Click("main", "friend 0"), "clicked remove"); yield return new WaitForSecondsRealtime(0.4f);
            Check(me.Friends.Count() == 5, "one less: " + string.Join(", ", me.Friends.Select(b => b.Name)));
            yield return Press(Key.Escape); Check(FriendList.IsOpen, "escape first ends editing");
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(!FriendList.IsOpen && SceneManager.GetActiveScene().name == "MainMenu", "escape closes the list and nothing else");

            others[P + 12].Invite(others[P + 12].Find(P + 1001)!, 900); yield return new WaitForSecondsRealtime(0.2f);
            yield return Shoot("card");
            did.Clear();
            Check(Click("no"), "clicked no"); yield return null; yield return null;
            Check(Invites.Waiting == null && did.Count == 0, "a refused invite is gone");
            others[P + 12].Invite(others[P + 12].Find(P + 1001)!, 900); yield return new WaitForSecondsRealtime(0.3f);
            Check(Click("yes"), "clicked join");
            yield return new WaitForSecondsRealtime(2f);
            Check(did.LastOrDefault() == "join 900 from " + (P + 12) && SceneManager.GetActiveScene().name == "ChSelect_online", $"joining leads to the online screen: {did.LastOrDefault()}, {SceneManager.GetActiveScene().name}");
            yield return Shoot("online");
            CharacterSelectHandler_online screen = FindObjectOfType<CharacterSelectHandler_online>();
            Gamepad pad = InputSystem.AddDevice<Gamepad>(); // the game only lets keys take the seat while a controller is there
            yield return null;
            screen.ClickFindButton();
            yield return new WaitForSecondsRealtime(0.8f);
            Check(FriendList.IsOpen, "the online screen's button opens the list");
            did.Clear();
            yield return Press(Key.DownArrow);
            string first = GameObject.Find("friend 0").GetComponentsInChildren<TextMeshProUGUI>()[0].text;
            yield return Press(Key.RightArrow);
            yield return Shoot("online-list");
            yield return Press(Key.Enter); yield return new WaitForSecondsRealtime(0.2f);
            Check(did.Any(d => d.Contains("sees a wave")), $"keys wave at {first}: " + string.Join(", ", did));
            Check(!CharacterSelectBox.keyboardMouseIsOccupied && screen.characterSelectBox.menuState == CharSelectMenu.join, "the seat behind the list didn't take those keys");
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(1f);
            Check(!FriendList.IsOpen && SceneManager.GetActiveScene().name == "ChSelect_online" && screen.enabled, "escape closes only the list");
            screen.ClickFindButton();
            yield return new WaitForSecondsRealtime(0.8f);
            did.Clear();
            yield return Push(pad, GamepadButton.DpadDown); yield return Push(pad, GamepadButton.DpadRight); yield return Push(pad, GamepadButton.South); yield return new WaitForSecondsRealtime(0.2f);
            Check(screen.characterSelectBox.menuState == CharSelectMenu.join, "a controller works too, and the seat stays free: " + string.Join(", ", did));
            yield return Push(pad, GamepadButton.North); yield return Push(pad, GamepadButton.West); yield return null;
            Check(clip == Code.Pretty(me.Code), "a controller copies my code");
            yield return Push(pad, GamepadButton.East); yield return Push(pad, GamepadButton.East);
            Check(!FriendList.IsOpen, "circle goes back and closes the list");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Push(pad, GamepadButton.South);
            Check(screen.characterSelectBox.menuState != CharSelectMenu.join && screen.characterSelectBox.currentGamePad == pad, "afterwards the controller takes the seat");
            yield return Shoot("seat");
            var again = new Crew(P + 1001, "Robin", notes, (_, __) => { });
            Check(again.Name == "Robin!" && again.Friends.Count() == 5 && again.Code == me.Code && again.Find(P + 12) is { Won: 4, Lost: 3 }, "everything is still there after a restart: " + string.Join(", ", again.Friends.Select(b => b.Name)));
            Real();
            CharacterSelectHandler_online.CheckForMods();
            BotLab.Finish();
        }

        private const ulong P = 0x0110000100000000UL;
        private static readonly List<(ulong from, ulong to, byte[] letter)> post = new List<(ulong, ulong, byte[])>();
        private static readonly Dictionary<ulong, Crew> others = new Dictionary<ulong, Crew>();

        /// <summary>Carries the letters between me and the made-up friends.</summary>
        private static IEnumerator Postman(Crew me)
        {
            while (true)
            {
                foreach (var other in others) if (other.Key != P + 16) other.Value.Tick(Time.realtimeSinceStartupAsDouble);
                var now = post.ToArray();
                post.Clear();
                foreach (var (from, to, letter) in now)
                    if (to == me.Me) { if (me.Opens(from)) me.Hear(from, letter, Time.realtimeSinceStartupAsDouble); }
                    else if (others.TryGetValue(to, out Crew other) && to != P + 16) other.Hear(from, letter, Time.realtimeSinceStartupAsDouble);
                yield return null;
            }
        }

        /// <summary>The list on its own, with a made-up clock: thousands of codes, strangers, lost letters and nonsense.</summary>
        private static void Logic()
        {
            var dice = new System.Random(5);
            int wrong = 0, slipped = 0, tries = 0;
            for (int i = 0; i < 4000; i++)
            {
                ulong id = P | (uint)dice.Next(int.MinValue, int.MaxValue);
                uint secret = (uint)dice.Next(1 << Code.SecretBits);
                string code = Code.Write(id, secret);
                if (!Code.Read(Code.Pretty(code).ToLower(), out ulong back, out uint key) || back != id || key != secret) wrong++;
                char[] typo = code.ToCharArray();
                int at = dice.Next(typo.Length);
                char other = Code.Clean("ABCDEFGHJKLM"[dice.Next(12)].ToString())[0];
                if (typo[at] == other) continue;
                typo[at] = other;
                tries++;
                if (Code.Read(new string(typo), out _, out _)) slipped++;
            }
            Check(wrong == 0, "4000 codes there and back");
            Check(slipped < tries / 100, $"typos that still look like a code: {slipped} of {tries}");

            double clock = 0;
            var mail = new List<(ulong from, ulong to, byte[] letter)>();
            var all = new Dictionary<ulong, Crew>();
            float loss = 0f;
            Crew Person(ulong id) => all[id] = new Crew(P | id, "p" + id, null, (to, letter) => mail.Add((P | id, to, letter)));
            void Pass(double seconds)
            {
                for (double end = clock + seconds; clock < end; clock += 0.5)
                {
                    foreach (Crew c in all.Values) c.Tick(clock);
                    for (int hops = 0; hops < 6 && mail.Count > 0; hops++)
                    {
                        var now = mail.ToArray(); mail.Clear();
                        foreach (var (from, to, letter) in now) if (dice.NextDouble() >= loss && all.Values.FirstOrDefault(c => c.Me == to) is { } there && there.Opens(from)) there.Hear(from, letter, clock);
                    }
                }
            }
            Crew a = Person(1), b = Person(2), stranger = Person(3);
            b.Share();
            Check(a.Add(a.Code) == Crew.Reply.Own && a.Add("ABCD") == Crew.Reply.Typo, "own code and half a code are refused");
            a.Add(b.Code); Pass(2);
            Check(a.Find(b.Me) != null && b.Find(a.Me) != null, "a code links two people");
            Check(a.Add(b.Code) == Crew.Reply.Already, "twice is once");
            stranger.Add(Code.Write(b.Me, b.Secret ^ 1)); stranger.Add(Code.Write(a.Me, a.Secret)); Pass(300);
            Check(b.Find(stranger.Me) == null && a.Find(stranger.Me) == null, "no way in with a wrong secret, or to somebody who never gave a code away");
            Check(!b.Opens(stranger.Me), "after a few wrong tries nobody listens any more");
            loss = 0.25f; Pass(120);
            int seen = 0; for (int i = 0; i < 200; i++) { Pass(1); if (a.Here(a.Find(b.Me)!)) seen++; }
            Check(seen > 180, $"a quarter of all letters lost: still there {seen / 2} % of the time");
            loss = 0f; Pass(30);
            all.Remove(2); Pass(20);
            Check(!a.Here(a.Find(b.Me)!), "somebody who's gone is shown as gone");
            all[2] = b; Pass(25);
            Check(a.Here(a.Find(b.Me)!), "and is back by themselves");
            b.Remove(a.Me); Pass(40);
            Check(b.Find(a.Me) == null && !a.Here(a.Find(b.Me)!), "whoever is taken off the list stays off");
            b.Meet(a.Me, "p1"); Check(b.Find(a.Me) == null, "also after playing together");
            a.Remove(b.Me); a.Add(b.Code); Pass(5);
            Check(b.Find(a.Me) != null, "until they get the code again");
            for (int i = 0; i < 3000; i++) { var junk = new byte[dice.Next(0, 500)]; dice.NextBytes(junk); a.Hear(b.Me, junk, clock); a.Hear((ulong)dice.Next(), junk, clock); }
            a.Hear(b.Me, System.Text.Encoding.UTF8.GetBytes("bopl friends 1\nhi\n0\n\u0007\t" + new string('W', 200) + "\nzz\n99\n-4\n" + new string('9', 40)), clock);
            Check(a.Friends.Count() == 1 && a.Find(b.Me)!.Name.Length <= 18, "nonsense changes nothing, and long names are cut");
        }

        /// <summary>The real connection, only with myself: nobody else gets a letter.</summary>
        private static void Real()
        {
            if (!Steamworks.SteamClient.IsValid) { BotLab.Say("no connection here"); return; }
            try
            {
                Steamworks.SteamId self = Steamworks.SteamClient.SteamId;
                bool sent = Steamworks.SteamNetworking.SendP2PPacket(self, new byte[] { 1, 2, 3 }, 3, 47, Steamworks.P2PSend.Reliable);
                BotLab.Say($"a letter to myself: sent {sent}, waiting {Steamworks.SteamNetworking.IsP2PPacketAvailable(47)}");
            }
            catch (System.Exception e) { Check(false, "the real connection: " + e.Message); }
        }
    }
}
