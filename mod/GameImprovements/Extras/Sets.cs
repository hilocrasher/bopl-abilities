using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace GameImprovements.Extras
{
    /// <summary>Four places for your favorite three abilities, above your seat. A press takes them, holding on puts what you have now in there.</summary>
    internal static class Sets
    {
        internal const int Places = 4;
        private static string file = "";
        private static readonly string[]?[] saved = new string[Places][];

        internal static void Install(Harmony harmony)
        {
            file = Path.Combine(Paths.ConfigPath, "gameimprovements-sets.txt");
            try
            {
                if (File.Exists(file))
                    foreach (string line in File.ReadAllLines(file))
                        if (line.IndexOf('=') is var at && at > 0 && int.TryParse(line.Substring(0, at), out int n) && n >= 1 && n <= Places) saved[n - 1] = line.Substring(at + 1).Split('|');
            }
            catch (Exception e) { Plugin.Once("sets", e); }
            harmony.PatchAll(typeof(Sat));
            SetRow.Install(harmony);
            harmony.PatchAll(typeof(Online.SameKits));
        }

        /// <summary>Sets are kept as the select screen shows them, from the top down. The game counts its three abilities in another order. -1 if there are fewer.</summary>
        internal static int Slot(int shown)
        {
            int many = Settings.Get() == null ? 3 : Settings.Get().NumberOfAbilities, at = 2 - shown;
            return many == 3 ? (3 - at) % 3 : at < many ? at : -1;
        }

        private static Sprite? dot, dotEdge, pill, pillEdge;

        internal static void Shape(out Sprite aDot, out Sprite aDotEdge, out Sprite aPill, out Sprite aPillEdge)
        {
            if (dot == null || dotEdge == null) Shapes.Capsule(128, 128, 17f, out dot, out dotEdge);
            if (pill == null || pillEdge == null) Shapes.Capsule(384, 128, 17f, out pill, out pillEdge);
            aDot = dot; aDotEdge = dotEdge; aPill = pill; aPillEdge = pillEdge;
        }

        internal static string[]? Get(int place) => saved[place];

        internal static void Save(int place, string[] names)
        {
            saved[place] = names;
            try { File.WriteAllLines(file, saved.Select((s, i) => (s, i)).Where(s => s.s != null).Select(s => $"{s.i + 1}={string.Join("|", s.s!)}").ToArray()); }
            catch (Exception e) { Plugin.Once("sets", e); }
        }

        [HarmonyPatch(typeof(CharacterSelectBox), nameof(CharacterSelectBox.OnEnterSelect))]
        private static class Sat
        {
            private static void Postfix(CharacterSelectBox __instance)
            {
                try { if (__instance.GetComponent<SetChips>() == null) __instance.gameObject.AddComponent<SetChips>().Build(__instance); }
                catch (Exception e) { Plugin.Once("sets", e); }
            }
        }
    }

    internal sealed class SetChips : MonoBehaviour
    {
        private const float Long = 0.55f;
        private CharacterSelectBox box = null!;
        private readonly List<SelectAbility> picks = new List<SelectAbility>();
        private readonly Tap[] chips = new Tap[Sets.Places];
        private readonly float[] heldSince = new float[Sets.Places];
        private readonly bool[] done = new bool[Sets.Places];
        private GameObject peek = null!;
        private readonly Image[] peeks = new Image[3];
        private int looks = -1, last = -1, padAt = -1;
        private float looksUntil, northSince = -1f;

        internal void Build(CharacterSelectBox seat)
        {
            box = seat;
            picks.AddRange(seat.selectables.OfType<SelectAbility>().Reverse());
            var like = seat.joinColor.GetComponent<CharSelectClickToJoin>().textComponent;
            Sets.Shape(out Sprite dot, out Sprite dotEdge, out Sprite pill, out Sprite pillEdge);
            for (int i = 0; i < Sets.Places; i++)
            {
                int mine = i;
                heldSince[i] = -1f;
                chips[i] = Tap.Make(transform, "set " + (i + 1), dot, dotEdge, Spot(i), new Vector2(112f, 112f), like, 66f, () => { });
                chips[i].Text = (i + 1).ToString();
                Hold hold = chips[i].gameObject.AddComponent<Hold>();
                hold.Down = down => { if (box.UseskeyboardMouse) Hand(mine, down); };
                hold.Over = over => { if (!box.UseskeyboardMouse) return; if (over) Peek(mine, 1000f); else if (looks == mine) looksUntil = 0f; };
            }
            var back = (RectTransform)Paper.Put(transform, "set peek", Spot(0) + new Vector2(330f, 0f), new Vector2(470f, 150f)).transform;
            peek = back.gameObject;
            peek.layer = gameObject.layer;
            Paper.Plate(back, "fill", Vector2.zero, back.sizeDelta, pill, new Color32(222, 243, 255, 255)).raycastTarget = false;
            Paper.Plate(back, "edge", Vector2.zero, back.sizeDelta, pillEdge, new Color32(16, 74, 120, 255)).raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                peeks[i] = Paper.Plate(back, "ability", new Vector2((i - 1) * 132f, 0f), new Vector2(118f, 118f), null, Color.white);
                peeks[i].material = picks[0].abilityIconRenderer.material;
                peeks[i].preserveAspect = true;
                peeks[i].raycastTarget = false;
            }
            peek.SetActive(false);
        }

        private static Vector2 Spot(int i) => new Vector2(352f, 350f - i * 128f); // next to the panel, from the top down
        private bool Here => Options.Sets && box.menuState == CharSelectMenu.select && !Seats.IsBot(box) && (box.UseskeyboardMouse || box.currentGamePad != null);

        private void Peek(int place, float lasts)
        {
            looks = place;
            looksUntil = Time.unscaledTime + lasts;
            string[]? names = Sets.Get(place);
            for (int i = 0; i < 3; i++)
            {
                int at = names == null || i >= names.Length ? -1 : picks[0].abilityIcons.sprites.FindIndex(s => s.name == names[i]);
                peeks[i].enabled = at >= 0;
                if (at >= 0) peeks[i].sprite = picks[0].abilityIcons.sprites[at].sprite;
            }
        }

        private void Hand(int place, bool down)
        {
            if (down) { heldSince[place] = Time.unscaledTime; done[place] = false; return; }
            if (heldSince[place] < 0f) return;
            heldSince[place] = -1f;
            if (!done[place]) Take(place);
        }

        internal void Take(int place)
        {
            if (!Here) return;
            if (!(Sets.Get(place) is { } names)) { Keep(place); return; }
            for (int i = 0; i < picks.Count && i < names.Length; i++)
            {
                int index = picks[i].abilityIcons.sprites.FindIndex(s => s.name == names[i]);
                bool open = SteamManager.instance.dlc.HasDLC() || index < box.abilityGrid.abilityIcons_demo.sprites.Count;
                if (index > 0 && open) { picks[i].Select(index); picks[i].PlayScaleAnimation(); }
            }
            last = padAt = place;
            box.UpdatePlayerInit();
            Peek(place, 1.6f);
            AudioManager.Get()?.Play("accept");
        }

        internal void Keep(int place)
        {
            if (!Here) return;
            Sets.Save(place, picks.Select(p => p.abilityIcons.sprites[p.SelectedIndex].name).ToArray());
            last = padAt = place;
            Peek(place, 2f);
            Note.Show("saved as set " + (place + 1), 1.8f);
            AudioManager.Get()?.Play("abilityPickup");
        }

        private void Update()
        {
            bool here = Here;
            for (int i = 0; i < chips.Length; i++) chips[i].Show(here);
            if (peek.activeSelf != (here && Time.unscaledTime < looksUntil && Sets.Get(looks) != null)) peek.SetActive(!peek.activeSelf);
            if (!here) { for (int i = 0; i < chips.Length; i++) heldSince[i] = -1f; northSince = -1f; return; }
            if (!Front.Busy)
            {
                if (box.UseskeyboardMouse && Keyboard.current is { } keys)
                    for (int i = 0; i < Sets.Places; i++)
                    {
                        KeyControl key = keys[(Key)((int)Key.Digit1 + i)];
                        if (key.wasPressedThisFrame) Hand(i, true); else if (key.wasReleasedThisFrame) Hand(i, false);
                    }
                if (box.currentGamePad is { } pad && pad.added)
                {
                    int step = (pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
                    if (step != 0) Step(step);
                    if (pad.buttonNorth.wasPressedThisFrame) northSince = Time.unscaledTime;
                    if (!pad.buttonNorth.isPressed) northSince = -1f;
                    if (northSince >= 0f && Time.unscaledTime - northSince > Long) { northSince = -1f; Keep(Enumerable.Range(0, Sets.Places).FirstOrDefault(i => Sets.Get(i) == null) is var free && Sets.Get(free) == null ? free : Mathf.Max(padAt, 0)); }
                }
            }
            for (int i = 0; i < chips.Length; i++)
            {
                if (heldSince[i] >= 0f && !done[i] && Time.unscaledTime - heldSince[i] > Long) { done[i] = true; Keep(i); }
                bool full = Sets.Get(i) != null, mine = i == last && Same(i);
                chips[i].Marked = mine || heldSince[i] >= 0f;
                chips[i].Color(mine ? new Color32(255, 146, 43, 255) : full ? new Color32(222, 243, 255, 255) : new Color32(92, 184, 255, 255), new Color32(16, 74, 120, 255), mine ? Color.white : full ? (Color)new Color32(16, 74, 120, 255) : new Color32(16, 74, 120, 130));
            }
        }

        private bool Same(int place) => Sets.Get(place) is { } names && !picks.Where((p, i) => i < names.Length && p.abilityIcons.sprites[p.SelectedIndex].name != names[i]).Any();

        private void Step(int way)
        {
            for (int i = 1; i <= Sets.Places; i++)
            {
                int next = ((padAt < 0 ? (way > 0 ? -1 : 0) : padAt) + way * i + Sets.Places * 2) % Sets.Places;
                if (Sets.Get(next) == null) continue;
                Take(next);
                return;
            }
            Note.Show($"hold {Pads.North(Gamepad.current)} to save these three", 2.5f);
        }

        private sealed class Hold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
        {
            internal Action<bool> Down = _ => { }, Over = _ => { };
            public void OnPointerDown(PointerEventData data) => Down(true);
            public void OnPointerUp(PointerEventData data) => Down(false);
            public void OnPointerEnter(PointerEventData data) => Over(true);
            public void OnPointerExit(PointerEventData data) => Over(false);
        }
    }
}
