using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using GameImprovements.Core;
using UnityEngine.InputSystem;

namespace GameImprovements.Extras
{
    /// <summary>The game forgets abilities, color and keys when it closes. This writes them down when you press ready.</summary>
    internal static class Memory
    {
        private static readonly string file = Path.Combine(Paths.ConfigPath, "gameimprovements-last.txt");
        private static readonly AccessTools.FieldRef<KeyBindButton, InputControl[]> mouseKeys = AccessTools.FieldRefAccess<KeyBindButton, InputControl[]>("newBinding_keyboardMouse"), padKeys = AccessTools.FieldRefAccess<KeyBindButton, InputControl[]>("newBinding_gamepad");

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Ready));
            harmony.PatchAll(typeof(Join));
            harmony.PatchAll(typeof(Online));
        }

        [HarmonyPatch(typeof(CharacterSelectBox), nameof(CharacterSelectBox.OnEnterReady))]
        private static class Ready
        {
            private static void Postfix(CharacterSelectBox __instance) => Try(() => Save(__instance));
        }

        [HarmonyPatch(typeof(CharacterSelectBox), nameof(CharacterSelectBox.OnEnterSelect))]
        private static class Join
        {
            private static void Prefix(CharacterSelectBox __instance, out bool __state) => __state = __instance.menuState == CharSelectMenu.join;
            private static void Postfix(CharacterSelectBox __instance, bool __state) { if (__state) Try(() => Load(__instance)); }
        }

        /// <summary>Online you sit in your seat right away. After a match the game itself still knows what you had.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), "Start")]
        private static class Online
        {
            private static void Prefix(out bool __state) => __state = PlayerHandler.Get().PlayerList().Count == 0;
            private static void Postfix(CharacterSelectHandler_online __instance, bool __state) { if (__state) Try(() => Load(__instance.characterSelectBox)); }
        }

        private static void Try(Action act)
        {
            if (!Options.Remember) return;
            try { act(); }
            catch (Exception e) { Plugin.Once("memory", e); }
        }

        private static string Who(CharacterSelectBox box) => box.UseskeyboardMouse ? "mouse" : "gamepad";

        private static Dictionary<string, string> Read()
        {
            var known = new Dictionary<string, string>();
            if (File.Exists(file)) foreach (string line in File.ReadAllLines(file)) { int at = line.IndexOf('='); if (at > 0) known[line.Substring(0, at)] = line.Substring(at + 1); }
            return known;
        }

        internal static void Save(CharacterSelectBox box)
        {
            Dictionary<string, string> known = Read();
            string who = Who(box);
            List<SelectAbility> picks = box.selectables.OfType<SelectAbility>().ToList();
            known[who + ".abilities"] = string.Join("|", picks.Select(p => p.abilityIcons.sprites[p.SelectedIndex].name));
            SelectColor color = box.selectables.OfType<SelectColor>().FirstOrDefault();
            if (color != null) known[who + ".color"] = color.selectedIndex.ToString();
            KeyBindButton keys = box.selectables.OfType<KeyBindButton>().FirstOrDefault() ?? box.GetComponentInChildren<KeyBindButton>(true);
            InputControl[]? bound = keys == null ? null : box.UseskeyboardMouse ? mouseKeys(keys) : padKeys(keys);
            // A gamepad gets another path when it's plugged in again, so only the button's own name counts.
            if (bound != null) known[who + ".keys"] = string.Join("|", bound.Select(c => c == null ? "" : box.UseskeyboardMouse ? c.path : c.path.Substring(c.device.path.Length)));
            File.WriteAllLines(file, known.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value).ToArray());
        }

        internal static void Load(CharacterSelectBox box)
        {
            Dictionary<string, string> known = Read();
            string who = Who(box);
            if (!box.UseskeyboardMouse && UnityEngine.Object.FindObjectsOfType<CharacterSelectBox>().Any(b => b != box && !b.UseskeyboardMouse && b.menuState != CharSelectMenu.join && !Bots.Seats.IsBot(b))) return; // the second gamepad is somebody else
            if (known.TryGetValue(who + ".abilities", out string names))
            {
                List<SelectAbility> picks = box.selectables.OfType<SelectAbility>().ToList();
                string[] wanted = names.Split('|');
                for (int i = 0; i < picks.Count && i < wanted.Length; i++)
                {
                    int index = picks[i].abilityIcons.sprites.FindIndex(s => s.name == wanted[i]);
                    bool open = SteamManager.instance.dlc.HasDLC() || index < box.abilityGrid.abilityIcons_demo.sprites.Count;
                    if (index > 0 && open) picks[i].Select(index);
                }
            }
            SelectColor color = box.selectables.OfType<SelectColor>().FirstOrDefault();
            if (color != null && known.TryGetValue(who + ".color", out string number) && int.TryParse(number, out int c) && c >= 0 && c < color.playerColors.Length)
            {
                int real = color.playerColors[c].colorIndex;
                if (!(GameLobby.isOnlineGame ? CharacterSelectHandler_online.IsColorTaken(real) : CharacterSelectHandler.IsColorTaken(real, box))) color.Select(c);
            }
            KeyBindButton keys = box.selectables.OfType<KeyBindButton>().FirstOrDefault() ?? box.GetComponentInChildren<KeyBindButton>(true);
            if (keys != null && known.TryGetValue(who + ".keys", out string paths))
            {
                string[] wanted = paths.Split('|');
                InputControl[] into = box.UseskeyboardMouse ? mouseKeys(keys) : padKeys(keys);
                string device = box.UseskeyboardMouse || box.currentGamePad == null ? "" : box.currentGamePad.path;
                for (int i = 0; i < into.Length && i < wanted.Length; i++) if (wanted[i] != "" && InputSystem.FindControl(device + wanted[i]) is { } found) into[i] = found;
            }
            box.UpdatePlayerInit();
        }
    }
}
