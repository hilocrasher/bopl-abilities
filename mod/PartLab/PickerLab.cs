using System.Collections;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AbilityWorkshop.PartLab
{
    internal sealed partial class ShopLab
    {
        /// <summary>The ability picker on the character screen: order shop=picker.</summary>
        private IEnumerator Picker()
        {
            PlayerHandler.Get().PlayerList().Clear();
            GameLobby.isOnlineGame = false;
            SceneManager.LoadScene("CharacterSelect");
            yield return Wait(1.5f);
            CharacterSelectBox box = FindObjectOfType<CharacterSelectHandler>().characterSelectBoxes[0];
            CharacterSelectBox.keyboardMouseIsOccupied = true;
            box.UseskeyboardMouse = true;
            box.OnEnterSelect();
            yield return Wait(1f);
            box.SetSelected(2);
            box.EnterAbilityGrid();
            yield return Wait(1f);
            foreach (RectTransform part in box.abilityGrid.GetComponentsInChildren<RectTransform>(true).Take(9))
                Say($"     {part.name} under {part.parent.name}: at {part.anchoredPosition}, size {part.rect.size}, scale {part.localScale}, parts {string.Join(" ", part.GetComponents<Component>().Select(c => c.GetType().Name))}");
            var text = box.abilityGrid.text;
            Say($"     name: {text.transform.parent.name} {text.rectTransform.anchoredPosition} {text.rectTransform.rect.size} size {text.fontSize} {text.font.name}, border {box.abilityGrid.borderImage.name} {box.abilityGrid.borderImage.rectTransform.rect.size} {box.abilityGrid.borderImage.sprite.name}, {box.abilityGrid.abilityIcons.sprites.Count} entries");
            AbilityGrid grid = box.abilityGrid;
            string Name() => grid.abilityIcons.sprites[grid.SelectedIcon + 1].name;
            string Shown() => string.Join(", ", grid.GetComponentsInChildren<AbilityGridEntry>(false).Select(e => grid.abilityIcons.sprites[(int)AccessTools.Field(typeof(AbilityGridEntry), "index").GetValue(e) + 1].name));
            yield return Shoot("open");
            foreach (CharacterSelectBox other in FindObjectOfType<CharacterSelectHandler>().characterSelectBoxes)
                if (other != box) Check(other.abilityGrid.GetComponentsInChildren<AbilityGridEntry>(false).Length < 15, $"a closed list only has one section: {other.abilityGrid.GetComponentsInChildren<AbilityGridEntry>(false).Length} pictures");
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 5; i++)
            {
                yield return Tap(Key.E);
                yield return Wait(0.6f);
                foreach (string one in Shown().Split(new[] { ", " }, System.StringSplitOptions.None)) seen.Add(one);
                Say($"     E: marked {Name()}; {Shown()}");
                yield return Shoot("section" + i);
            }
            Check(seen.Count == grid.abilityIcons.sprites.Count - 1, $"every ability is in a section: {seen.Count} of {grid.abilityIcons.sprites.Count - 1}");
            // The film of every ability, one after the other.
            int stood = grid.SelectedIcon; float slowest = 0f, total = 0f; int pictures = 0; string where = "";
            for (int i = 0; i < grid.abilityIcons.sprites.Count - 1; i++)
            {
                grid.SelectedIcon = i;
                for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime) { yield return null; pictures++; total += Time.unscaledDeltaTime; if (Time.unscaledDeltaTime > slowest) { slowest = Time.unscaledDeltaTime; where = Name(); } }
                if (i % 9 == 4) yield return Shoot("film-" + Name().Replace(" ", "").Replace("'", ""));
            }
            Say($"films: {pictures / total:0} pictures a second, the slowest took {slowest * 1000f:0} ms at {where}");
            Check(AccessTools.Field(System.Type.GetType("BoplAbilities.Core.Picker, BoplAbilities"), "Film").GetValue(null) != null, "the films still play after all of them");
            grid.SelectedIcon = stood;
            yield return null;
            foreach (Key key in new[] { Key.D, Key.S, Key.S, Key.W, Key.A, Key.A, Key.A, Key.RightArrow, Key.UpArrow, Key.Q }) { yield return Tap(key); Say($"     {key}: {Name()}"); }
            string chosen = Name();
            yield return Tap(Key.Enter);
            yield return Wait(0.7f);
            SelectAbility[] picks = box.GetComponentsInChildren<SelectAbility>(true);
            Say("     picks " + string.Join(", ", picks.Select(p => p.name + " " + p.SelectedIndex + " " + grid.abilityIcons.sprites[p.SelectedIndex].name)));
            Check(picks.Any(p => grid.abilityIcons.sprites[p.SelectedIndex].name == chosen), "enter takes what was marked: " + chosen);
            yield return Shoot("chosen");
            // By mouse: open it again, press a section, press a picture.
            box.EnterAbilityGrid();
            yield return Wait(0.8f);
            Check(Name() == chosen, "opens at what you have: " + Name());
            Camera? cam = grid.GetComponentInParent<Canvas>().rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : grid.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            IEnumerator Press(Transform what)
            {
                Vector2 at = RectTransformUtility.WorldToScreenPoint(cam, what.position);
                InputSystem.QueueStateEvent(Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { position = at });
                yield return Wait(0.15f);
                InputSystem.QueueStateEvent(Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { position = at }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
                yield return Wait(0.1f);
                InputSystem.QueueStateEvent(Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { position = at });
                yield return Wait(0.3f);
            }
            yield return Press(grid.transform.Find("section Tricks"));
            Say($"     pressed Tricks: {Name()}; {Shown()}");
            Check(Shown().Contains("Time stop"), "the mouse changes the section");
            AbilityGridEntry last = grid.GetComponentsInChildren<AbilityGridEntry>(false).Last(); string wanted = Shown().Split(new[] { ", " }, System.StringSplitOptions.None).Last();
            yield return Press(last.transform);
            yield return Wait(0.6f);
            Say("     picks " + string.Join(", ", picks.Select(p => grid.abilityIcons.sprites[p.SelectedIndex].name)));
            Check(picks.Any(p => grid.abilityIcons.sprites[p.SelectedIndex].name == wanted), "the mouse picks what it presses: " + wanted);

            var order = new System.Collections.Generic.List<string>();
            for (int i = 0; i < grid.abilityIcons.sprites.Count; i++) { picks[0].Move(true); order.Add(grid.abilityIcons.sprites[picks[0].SelectedIndex].name); }
            Say("     right: " + string.Join(", ", order));
            Check(order.Distinct().Count() == grid.abilityIcons.sprites.Count - 1 && order[0] == order[order.Count - 1] && order.Contains("Random"), "right goes once through everything");
            string here = order[order.Count - 1];
            picks[0].Move(true); picks[0].Move(false);
            Check(grid.abilityIcons.sprites[picks[0].SelectedIndex].name == here, "left undoes right");

            // Three more people with controllers, all choosing at the same time.
            CharacterSelectBox[] all = FindObjectOfType<CharacterSelectHandler>().characterSelectBoxes;
            var pads = new System.Collections.Generic.List<Gamepad>();
            for (int i = 1; i < all.Length; i++)
            {
                Gamepad pad = InputSystem.AddDevice<Gamepad>();
                pads.Add(pad);
                yield return Tap(pad, UnityEngine.InputSystem.LowLevel.GamepadButton.A);
                yield return Wait(0.7f);
            }
            for (int i = 1; i < all.Length; i++) { all[i].SetSelected(1 + i); all[i].EnterAbilityGrid(); }
            box.EnterAbilityGrid();
            yield return Wait(0.8f);
            for (int i = 1; i < all.Length; i++) for (int k = 0; k < i; k++) yield return Tap(pads[i - 1], UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder);
            yield return Wait(0.5f);
            foreach (CharacterSelectBox one in all) Say($"     {one.name} pad {one.currentGamePad != null} open {one.menuState}: {one.abilityGrid.abilityIcons.sprites[one.abilityGrid.SelectedIcon + 1].name}");
            yield return Shoot("four");
            var before = all.Select(o => o.abilityGrid.SelectedIcon).ToArray();
            yield return Tap(pads[0], UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight);
            yield return Tap(pads[0], UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown);
            Check(all.Select((o, i) => o.abilityGrid.SelectedIcon != before[i]).SequenceEqual(new[] { false, true, false, false }), "a controller only moves its own picker");
            string want = all[1].abilityGrid.abilityIcons.sprites[all[1].abilityGrid.SelectedIcon + 1].name;
            yield return Tap(pads[0], UnityEngine.InputSystem.LowLevel.GamepadButton.A);
            yield return Wait(0.6f);
            Check(all[1].GetComponentsInChildren<SelectAbility>(true).Any(p => grid.abilityIcons.sprites[p.SelectedIndex].name == want), "A takes what was marked: " + want);
            yield return Tap(pads[1], UnityEngine.InputSystem.LowLevel.GamepadButton.B);
            yield return Wait(0.6f);
            Say($"     after B: {all[2].menuState}");
            yield return Shoot("fourafter");
        }
    }
}
