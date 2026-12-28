using System;
using BoplFixedMath;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameImprovements.Mouse
{
    /// <summary>
    /// Aiming with the mouse. The game sends one of 255 directions to everybody; this only picks a better one, so
    /// a match stays the same for all players, with or without it.
    /// </summary>
    internal static class Pointer
    {
        internal static Player? Player { get; private set; }
        internal static SlimeController? Slime { get; private set; }
        internal static Shot Shot;
        internal static bool HasShot { get; private set; }
        /// <summary>The direction that is really sent, after rounding.</summary>
        internal static Vector2 Way { get; private set; } = Vector2.up;
        /// <summary>The point being aimed at.</summary>
        internal static Vector2 At { get; private set; }
        /// <summary>The exit menu doesn't pause the game, it only takes your keys away. There the mouse belongs to the menu.</summary>
        internal static bool Playing => Player != null && !Player.ignoreAllInputs && !GameSession.inMenus && !GameSessionHandler.HasGameEnded() && !GameLobby.isPlayingAReplay;

        private static byte last;
        private static Vector2 swing = new Vector2(8f, 0f);
        private static int looked;
        private static float heldAt;
        private static int walk, asked;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Aim));
            Stage.Every("mouse style", Style);
        }

        internal static Vector2 Of(byte direction)
        {
            float angle = (direction - 1) / 255f * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        /// <summary>The nearest of the 255 directions. The game itself always rounds down, up to 1.4 degrees off.</summary>
        internal static byte Nearest(Vector2 way)
        {
            float turn = Mathf.Atan2(way.y, way.x) / (Mathf.PI * 2f);
            if (turn < 0f) turn += 1f;
            return (byte)(Mathf.RoundToInt(turn * 255f) % 255 + 1);
        }

        private static SlimeController? Find(Player player)
        {
            if (Slime != null && !Slime.IsDestroyed && Slime.playerNumber == player.Id && Time.frameCount - looked < 20) return Slime;
            looked = Time.frameCount;
            SlimeController? best = null;
            foreach (MonoUpdatable thing in Updater.updatables)
                if (thing is SlimeController slime && slime != null && !slime.IsDestroyed && slime.playerNumber == player.Id && (best == null || !best.gameObject.activeInHierarchy && slime.gameObject.activeInHierarchy)) best = slime;
            return best;
        }

        [HarmonyPatch(typeof(InputUpdater), "Update")]
        private static class Aim
        {
            private static void Postfix(Player ___linkedPlayer, Player.InputProfile ___inputProfile, Camera ___mainCam, Vector2 ___mousePos)
            {
                Player player = ___linkedPlayer;
                if (player == null || !player.UsesKeyboardAndMouse || GameLobby.isPlayingAReplay || ___mainCam == null || BotMatch.Of(player) != null) return;
                if (player.ignoreAllInputs || !Options.Mouse) { HasShot = false; return; }
                try { Point(player, ___inputProfile, ___mainCam, ___mousePos); }
                catch (Exception e) { Plugin.Once("aim", e); }
            }
        }

        private static void Point(Player player, Player.InputProfile keys, Camera camera, Vector2 cursor)
        {
            Player = player;
            Slime = Find(player);
            bool custom = player.InSparkShot || player.InPlatformTransform || player.InMachoThrow;
            Vector2 from = Eyes.V(custom ? player.CustomAimAbilityPosition : player.Position);
            if (Options.Style.Value == AimStyle.Stick && Playing && UnityEngine.InputSystem.Mouse.current != null)
            {
                float unit = camera.orthographicSize * 2f / Screen.height;
                swing = Vector2.ClampMagnitude(swing + UnityEngine.InputSystem.Mouse.current.delta.ReadValue() * unit * Options.StickSpeed, camera.orthographicSize * 0.62f);
                At = from + swing;
                player.mouseWorldPos = At;
            }
            else At = camera.ScreenToWorldPoint(cursor);

            bool held = keys.firstAbilityButton_IS_DOWN || keys.secondAbilityButton_IS_DOWN || keys.thirdAbilityButton_IS_DOWN;
            if (held) heldAt = Time.unscaledTime;
            // The game reads the aim in the moment you let go, so the correction has to last a little longer than the button.
            bool ready = Slime != null && !custom && Playing && Time.unscaledTime - heldAt < 0.25f && Shot.Read(player, Slime, out Shot);
            HasShot = ready && held;
            Vector2 way = At - from;
            float still = custom ? 0.45f : 0.85f * (float)player.Scale;
            byte direction;
            if (way.magnitude < still) direction = custom ? (byte)0 : last; // over your own slime: keep the aim you had
            else direction = Nearest(ready && Options.Through ? Shot.Toward(At) : way);
            if (direction != 0) { last = direction; Way = Of(direction); }
            keys.joystickAngleByte = direction;

            bool w = keys.w_IS_DOWN, a = keys.a_IS_DOWN, s = keys.s_IS_DOWN, d = keys.d_IS_DOWN;
            if (Options.Corners) Around(ref w, ref a, ref s, ref d);
            player.ForceSetInputProfile(keys.startButton_IS_DOWN, keys.selectButton_IS_DOWN, keys.jumpButton_IS_DOWN, keys.firstAbilityButton_IS_DOWN, keys.secondAbilityButton_IS_DOWN, keys.thirdAbilityButton_IS_DOWN, direction, w, a, s, d);
        }

        /// <summary>While the same keys stay down, it keeps walking the way it started, whichever side of the platform it's on.</summary>
        private static void Around(ref bool w, ref bool a, ref bool s, ref bool d)
        {
            int now = (w ? 1 : 0) | (a ? 2 : 0) | (s ? 4 : 0) | (d ? 8 : 0);
            if (now == 0 || Slime == null || !Slime.gameObject.activeInHierarchy || !Slime.playerPhysics.IsGrounded()) { walk = 0; asked = 0; return; }
            Vector2 up = Slime.transform.up, along = new Vector2(up.y, -up.x);
            if (now != asked || walk == 0)
            {
                float side = Vector2.Dot(new Vector2((d ? 1f : 0f) - (a ? 1f : 0f), (w ? 1f : 0f) - (s ? 1f : 0f)), along);
                walk = Mathf.Abs(side) < 0.2f ? 0 : side > 0f ? 1 : -1;
                asked = now;
            }
            if (walk == 0) return;
            along *= walk;
            d = along.x > 0.4f; a = along.x < -0.4f; w = along.y > 0.4f; s = along.y < -0.4f;
        }

        private static void Style()
        {
            Keyboard keys = Keyboard.current;
            if (Player != null && (GameSession.inMenus || PlayerHandler.Get().GetPlayer(Player.Id) != Player)) { Player = null; Slime = null; HasShot = false; }
            bool playing = Options.Mouse && Playing && !GameSessionHandler.GameIsPaused && Application.isFocused;
            // Works in the whole match, also in the exit menu or when you're out, so nobody gets stuck in a style.
            if (Options.Mouse && Player != null && !GameLobby.isPlayingAReplay && keys != null && Options.StyleKey != Key.None && keys[Options.StyleKey].wasPressedThisFrame && !Bound(Player, keys[Options.StyleKey]))
            {
                Options.Style.Value = Options.Style.Value == AimStyle.Cursor ? AimStyle.Stick : AimStyle.Cursor;
                swing = Vector2.ClampMagnitude(At - Eyes.V(Player.Position), 12f);
                told = true;
                Tell();
            }
            else if (playing && !told)
            {
                told = true;
                if (Options.Style.Value == AimStyle.Stick) Tell(); // it's remembered from last time, so say how to get out
            }
            CursorLockMode wanted = !playing ? CursorLockMode.None : Options.Style.Value == AimStyle.Stick ? CursorLockMode.Locked : Options.KeepIn && !Wine.Here ? CursorLockMode.Confined : CursorLockMode.None;
            if (wanted == locked) return;
            locked = wanted;
            Cursor.lockState = wanted;
            if (wanted != CursorLockMode.Locked) Cursor.visible = true;
        }

        private static bool Bound(Player player, InputControl key)
        {
            if (player.CustomKeyBinding == null) return false;
            foreach (InputControl mine in player.CustomKeyBinding) if (mine != null && mine.path == key.path) return true;
            return false;
        }

        private static void Tell()
        {
            string back = Options.StyleKey == Key.None ? "" : $", press {Options.StyleKey} to switch";
            Note.Show((Options.Style.Value == AimStyle.Stick ? "Aim: like a stick" : "Aim: at the cursor") + back, 3f);
        }

        private static CursorLockMode locked;
        private static bool told;
    }
}
