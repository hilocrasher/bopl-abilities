using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using static GameImprovements.Core.Paper;

namespace GameImprovements.Extras
{
    /// <summary>
    /// A controller that runs out of battery doesn't cost you the round: a match on this computer waits until it's back or
    /// somebody presses a button on another one. Online nobody can stop the match, but another controller can still take over.
    /// </summary>
    internal static class LostPad
    {
        private static GameObject? canvas;
        private static TextMeshProUGUI words = null!, small = null!;
        private static Player? without;
        private static bool ignored;
        private static float since;

        internal static bool Waiting { get; private set; }
        internal static Player? Whose => without;

        internal static void Install() => Stage.Every("lost controller", Tick);

        private static bool Gone(Player p) => p.inputDevice is Gamepad pad ? !pad.added || Pads.Silent(pad) : p.inputDevice != null;

        private static void Tick()
        {
            bool match = !GameSession.inMenus && !GameLobby.isPlayingAReplay && !GameSessionHandler.HasGameEnded();
            Player? now = !match || !Options.Lost ? null : PlayerHandler.Get().PlayerList().FirstOrDefault(p => p.IsLocalPlayer && p.IsAlive && !p.UsesKeyboardAndMouse && BotMatch.Of(p) == null && p.inputDevice != null && Gone(p));
            if (now != without) { without = now; since = Time.unscaledTime; ignored = false; }
            bool show = without != null && !ignored && Time.unscaledTime - since > 0.35f; // some come back at once
            bool wait = show && !GameLobby.isOnlineGame;
            if (wait != Waiting)
            {
                Waiting = wait;
                Time.timeScale = wait ? 0f : 1f;
                if (!wait) foreach (Gamepad pad in Gamepad.all) Feel.Tell(pad, "back", 0.2f, 0.5f, 0.12f);
            }
            if (canvas != null && canvas.activeSelf != show) canvas.SetActive(show);
            if (!show) return;
            if (canvas == null) { Build(); canvas!.SetActive(true); }
            Color color = without!.Color != null && without.Color.HasProperty("_ShadowColor") ? without.Color.GetColor("_ShadowColor") : Sun;
            slime.color = color;
            words.text = "controller lost";
            small.text = Waiting ? "turn it on, or press a button on another one. enter: go on without" : "turn it on, or press a button on another one";
            if (Press.Key(k => k.enterKey)) { ignored = true; return; }
            Gamepad? other = Gamepad.all.FirstOrDefault(p => p.added && !Pads.Silent(p) && PlayerHandler.Get().PlayerList().All(q => q.inputDevice != p || !q.IsLocalPlayer) && p.allControls.OfType<ButtonControl>().Any(b => b.wasPressedThisFrame && !b.synthetic));
            if (other != null) Give(without, other);
        }

        private static void Give(Player player, Gamepad pad)
        {
            foreach (InputUpdater hand in Object.FindObjectsOfType<InputUpdater>())
            {
                Traverse look = Traverse.Create(hand);
                if (look.Field("linkedPlayer").GetValue<Player>() != player) continue;
                player.inputDevice = pad;
                look.Field("controlSchemeHasBeenInitialized").SetValue(false);
                AudioManager.Get()?.Play("accept");
                return;
            }
        }

        private static UnityEngine.UI.Image slime = null!;

        private static void Build()
        {
            canvas = Page("bopl lost controller", 30500);
            Object.DontDestroyOnLoad(canvas);
            Shapes.Card(160, 10f, out Sprite panel, out Sprite panelEdge);
            Shapes.Slime(192, true, out Sprite body, out Sprite asleep);
            Plate(canvas.transform, "panel", Vector2.zero, new Vector2(860f, 250f), panel, Sky).raycastTarget = false;
            Plate(canvas.transform, "edge", Vector2.zero, new Vector2(860f, 250f), panelEdge, Deep).raycastTarget = false;
            slime = Plate(canvas.transform, "slime", new Vector2(-325f, 10f), new Vector2(150f, 150f), body, Color.white);
            UnityEngine.UI.Image face = Plate(canvas.transform, "face", new Vector2(-325f, 10f), new Vector2(150f, 150f), asleep, Color.white);
            slime.type = face.type = UnityEngine.UI.Image.Type.Simple;
            slime.raycastTarget = face.raycastTarget = false;
            words = Words(canvas.transform, "", new Vector2(85f, 36f), new Vector2(620f, 90f), 62f, TextAlignmentOptions.Center);
            small = Words(canvas.transform, "", new Vector2(85f, -46f), new Vector2(640f, 90f), 30f, TextAlignmentOptions.Center);
            small.enableWordWrapping = true;
        }
    }
}
