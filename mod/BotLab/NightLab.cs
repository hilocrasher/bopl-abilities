using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using GameImprovements.Core;
using GameImprovements.Extras;
using GameImprovements.Mouse;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    /// <summary>Order night=page: the settings page with a controller in the menus and in a match, and every switch while playing.</summary>
    internal sealed partial class NightLab : MonoBehaviour
    {
        private static Gamepad pad = null!;

        private static void Check(bool good, string what) => BotLab.Say($"{(good ? "ok  " : "FAIL")} {what}");
        private static WaitForSecondsRealtime For(float seconds) => new WaitForSecondsRealtime(seconds);
        private static IEnumerator Shoot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, name + ".png")); yield return For(0.3f); }
        private static IEnumerator Do(GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(button)); yield return For(0.1f);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return For(0.14f);
        }
        internal static ConfigEntry<T> Entry<T>(string name) => (ConfigEntry<T>)AccessTools.Field(typeof(Options), "the" + name).GetValue(null);
        private static bool Menus => (bool)(AccessTools.Field(typeof(Front), "menuOff").GetValue(null)) == false;

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return For(2f);
            pad = InputSystem.AddDevice<Gamepad>();
            foreach (string part in BotLab.Order("night", "page").Split(',')) yield return part switch { "page" => PagePart(), "feel" => FeelPart(), "sets" => SetsPart(), "row" => RowPart(), "match" => MatchPart(), "lost" => LostPart(), "feed" => FeedPart(), _ => PagePart() };
            BotLab.Finish();
        }

        private IEnumerator PagePart()
        {
            yield return Shoot("menu");
            yield return Do(GamepadButton.LeftStick); yield return For(0.3f);
            Check(SettingsPage.IsOpen && !Menus, "main menu: the stick opens the settings, the menu behind is quiet");
            int count = ((ICollection)AccessTools.Field(typeof(SettingsPage), "tabs").GetValue(null)).Count;
            for (int i = 0; i < count; i++) { yield return Shoot("page-" + i); yield return Do(GamepadButton.RightShoulder); }
            bool feed = Options.Feed;
            yield return Do(GamepadButton.DpadDown); yield return Do(GamepadButton.DpadDown); yield return Do(GamepadButton.South);
            Check(Options.Feed != feed, $"down and cross switch the kill feed: {feed} -> {Options.Feed}");
            yield return Shoot("page-marked");
            yield return Do(GamepadButton.South);
            Check(Options.Feed == feed, "and back");
            yield return Do(GamepadButton.East); yield return For(0.2f);
            Check(!SettingsPage.IsOpen && Menus, "circle closes, the menu listens again");

            SceneManager.LoadScene("CharacterSelect"); yield return For(1.6f);
            yield return Shoot("select");
            yield return Do(GamepadButton.LeftStick); yield return For(0.2f);
            yield return Do(GamepadButton.South); yield return Do(GamepadButton.South); yield return Do(GamepadButton.East); yield return For(0.3f);
            Check(!SettingsPage.IsOpen && SceneManager.GetActiveScene().name == "CharacterSelect" && FindObjectsOfType<CharacterSelectBox>().All(b => b.currentGamePad == null), "ability screen: nobody takes a seat or leaves behind the page");
            yield return Do(GamepadButton.South); yield return For(0.2f);
            Check(FindObjectsOfType<CharacterSelectBox>().Any(b => b.currentGamePad != null), "after that cross takes a seat as always");
            yield return Do(GamepadButton.LeftStick); yield return Shoot("select-page"); yield return Do(GamepadButton.East);

            yield return PadLab.Match(pad); yield return For(1.5f);
            Player me = PlayerHandler.Get().PlayerList()[0];
            yield return Do(GamepadButton.Start); yield return For(0.2f); yield return Shoot("exit");
            yield return Do(GamepadButton.North); yield return For(0.2f);
            Check(SettingsPage.IsOpen, "in a match: options, then triangle opens the settings"); yield return Shoot("exit-page");
            for (int i = 0; i < 2; i++) { yield return Do(GamepadButton.RightShoulder); yield return For(0.2f); } // match, game, mouse
            bool aim = Options.Mouse; yield return Do(GamepadButton.South); yield return For(0.1f);
            Check(Options.Mouse != aim, "cross switches better aiming off in the match");
            yield return Do(GamepadButton.South); yield return Do(GamepadButton.East); yield return For(0.2f);
            Check(!SettingsPage.IsOpen && me.ignoreAllInputs, "circle goes back to the exit menu only");
            yield return Do(GamepadButton.East); yield return For(0.2f);
            Check(!me.ignoreAllInputs, "circle again: you play on");

            foreach (string name in new[] { "Graphics", "Sharp", "Smooth", "Depth" })
                foreach (bool on in new[] { false, true })
                {
                    Entry<bool>(name).Value = on; yield return For(0.5f);
                    int glows = FindObjectsOfType<Camera>().Count(c => c.name == "glow camera"), shadows = FindObjectsOfType<Camera>().Count(c => c.name == "shadow camera"), lenses = FindObjectsOfType<Looks.Lens>().Length;
                    bool all = Options.Graphics;
                    Check(lenses == 1 && glows == (all ? 1 : 0) && shadows == (all && Options.Depth ? 1 : 0), $"{name} {(on ? "on" : "off")} while playing: {lenses} lens, {glows} glow, {shadows} shadows");
                    if (!on) yield return Shoot("off-" + name);
                }
            yield return Shoot("all-on");
            foreach (float glow in new[] { 0f, 3f, 1f }) { Entry<float>("Glow").Value = glow; Entry<float>("Colors").Value = glow; yield return For(0.4f); }

            // The mouse: exact, then the game's own way, then exact again.
            me.UsesKeyboardAndMouse = true;
            var board = FindObjectOfType<InputUpdater>();
            Check(board != null, "somebody reads the keyboard");
        }
    }
}
