using System;
using System.Linq;
using System.Runtime.InteropServices;
using GameImprovements.Online;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GameImprovements.Core
{
    /// <summary>
    /// On a Mac the game sometimes doesn't notice a controller, although the wrapper around it or the launcher does. Then
    /// a stand-in takes their word for what is pressed and hands it on. It only steps in once the game has clearly missed
    /// something, so a controller that works is left alone.
    /// </summary>
    internal static class Pads
    {
        /// <summary>What one controller says at this moment.</summary>
        internal struct Hands
        {
            internal ushort Buttons;
            internal bool Sony;
            internal Vector2 Left, Right;
            internal float LeftTrigger, RightTrigger;
            internal bool Busy => Buttons != 0 || Left.magnitude > 0.5f || Right.magnitude > 0.5f || LeftTrigger > 0.5f || RightTrigger > 0.5f;
        }

        private const int Slots = 4;
        private const float Patience = 0.12f, LookAgain = 1f;

        private static readonly (int bit, GamepadButton button)[] names =
        {
            (0x1, GamepadButton.DpadUp), (0x2, GamepadButton.DpadDown), (0x4, GamepadButton.DpadLeft), (0x8, GamepadButton.DpadRight),
            (0x10, GamepadButton.Start), (0x20, GamepadButton.Select), (0x40, GamepadButton.LeftStick), (0x80, GamepadButton.RightStick),
            (0x100, GamepadButton.LeftShoulder), (0x200, GamepadButton.RightShoulder),
            (0x1000, GamepadButton.South), (0x2000, GamepadButton.East), (0x4000, GamepadButton.West), (0x8000, GamepadButton.North),
        };

        /// <summary>Asks for one of the four places. Null means nobody is there. Tests put their own in.</summary>
        internal static Func<int, Hands?> Read = FromBoth;
        internal static Func<bool> InFront = () => Application.isFocused;

        private static readonly Gamepad?[] standIns = new Gamepad?[Slots];
        private static readonly float[] missed = new float[Slots], twice = new float[Slots], lookAt = new float[Slots];
        private static float last;
        private static bool broken;

        internal static void Install(bool evenHere = false)
        {
            if (!Wine.Here && !evenHere) return;
            InputSystem.onBeforeUpdate -= Tick;
            InputSystem.onBeforeUpdate += Tick;
        }

        /// <summary>What the button at the top is called on this one.</summary>
        internal static string North(InputDevice? pad) => pad is UnityEngine.InputSystem.DualShock.DualShockGamepad || pad?.name.StartsWith("PlayStation") == true ? "triangle" : "Y";

        internal static bool IsStandIn(InputDevice pad) => Array.IndexOf(standIns, pad) >= 0;
        /// <summary>A stand-in that stays although the controller behind it went away.</summary>
        internal static bool Silent(Gamepad pad) => Slot(pad) is var slot && slot >= 0 && silent[slot];
        private static readonly bool[] silent = new bool[Slots];
        internal static int Slot(Gamepad pad) => Array.IndexOf(standIns, pad);

        private static void Tick()
        {
            if (broken) return;
            try
            {
                float now = Time.realtimeSinceStartup, passed = Mathf.Min(now - last, 0.05f);
                if (passed <= 0f) return;
                last = now;
                bool noticed = Gamepad.all.Any(p => !IsStandIn(p) && p.enabled && Moves(p));
                for (int i = 0; i < Slots; i++) One(i, now, passed, noticed);
            }
            catch (Exception e)
            {
                broken = true;
                Plugin.Once("controllers", e);
            }
        }

        private static void One(int slot, float now, float passed, bool noticed)
        {
            if (now < lookAt[slot]) return;
            Hands? said = Read(slot);
            Gamepad? mine = standIns[slot];
            silent[slot] = said == null;
            if (said is not { } hands)
            {
                lookAt[slot] = now + (mine == null ? LookAgain : 0.1f);
                missed[slot] = 0f;
                // During a match it stays, so the player still has a controller when it comes back.
                if (mine == null) return;
                if (Invites.InMenus) Leave(slot); else InputSystem.QueueStateEvent(mine, new GamepadState());
                return;
            }
            if (mine != null)
            {
                InputSystem.QueueStateEvent(mine, Say(hands));
                twice[slot] = hands.Busy && noticed ? twice[slot] + passed : hands.Busy ? 0f : twice[slot];
                if (twice[slot] > 0.4f && Invites.InMenus) Leave(slot);
                return;
            }
            if (!hands.Busy) return;
            missed[slot] = noticed ? 0f : missed[slot] + passed;
            if (missed[slot] < Patience) return;
            missed[slot] = twice[slot] = 0f;
            mine = standIns[slot] = InputSystem.AddDevice<Gamepad>((hands.Sony ? "PlayStation " : "Controller ") + (slot + 1));
            Plugin.Log.LogInfo($"The game missed controller {slot + 1}, handing its buttons on.");
            TakeOver(mine);
        }

        private static void Leave(int slot)
        {
            if (standIns[slot] is { } mine) InputSystem.RemoveDevice(mine);
            standIns[slot] = null;
            twice[slot] = 0f;
        }

        private static bool Moves(Gamepad p) =>
            p.leftStick.ReadValue().magnitude > 0.3f || p.rightStick.ReadValue().magnitude > 0.3f || p.leftTrigger.isPressed || p.rightTrigger.isPressed || p.dpad.ReadValue() != Vector2.zero
            || p.buttonSouth.isPressed || p.buttonEast.isPressed || p.buttonWest.isPressed || p.buttonNorth.isPressed || p.leftShoulder.isPressed || p.rightShoulder.isPressed
            || p.startButton.isPressed || p.selectButton.isPressed || p.leftStickButton.isPressed || p.rightStickButton.isPressed;

        private static GamepadState Say(Hands hands)
        {
            var state = new GamepadState { leftStick = hands.Left, rightStick = hands.Right, leftTrigger = hands.LeftTrigger, rightTrigger = hands.RightTrigger };
            foreach (var (bit, button) in names) if ((hands.Buttons & bit) != 0) state = state.WithButton(button);
            return state;
        }

        /// <summary>Somebody whose controller went away or went dead in the middle of a match gets this one instead.</summary>
        private static void TakeOver(Gamepad mine)
        {
            if (Invites.InMenus) return;
            foreach (InputUpdater hand in UnityEngine.Object.FindObjectsOfType<InputUpdater>())
            {
                Player? player = Traverse.Create(hand).Field("linkedPlayer").GetValue<Player>();
                if (player == null || !player.IsLocalPlayer || player.UsesKeyboardAndMouse || IsStandIn(player.inputDevice)) continue; // the one they had is gone or says nothing
                player.inputDevice = mine;
                Traverse.Create(hand).Field("controlSchemeHasBeenInitialized").SetValue(false);
                return;
            }
        }

        // ---- what the wrapper says

        [StructLayout(LayoutKind.Sequential)]
        private struct Raw { internal uint Packet; internal ushort Buttons; internal byte LeftTrigger, RightTrigger; internal short LeftX, LeftY, RightX, RightY; }

        [DllImport("xinput1_4.dll")] private static extern int XInputGetState(int which, out Raw state);

        [StructLayout(LayoutKind.Sequential)]
        private struct Old { internal int Size, Flags; internal uint X, Y, Z, R, U, V; internal uint Buttons, Number, Hat, One, Two; }

        [DllImport("winmm.dll")] private static extern int joyGetPosEx(int which, ref Old state);

        /// <summary>The order in which the wrapper counts the buttons there, as the bits above.</summary>
        private static readonly ushort[] order = { 0x1000, 0x2000, 0x4000, 0x8000, 0x100, 0x200, 0x20, 0x10, 0x40, 0x80 };
        private static readonly ushort[] hats = { 0x1, 0x9, 0x8, 0xA, 0x2, 0x6, 0x4, 0x5 };
        private static bool byOld;

        /// <summary>The way old games ask. It still answers when the wrapper has set up only half of a controller. Looking for one takes a moment, so only in the menus.</summary>
        internal static Hands? FromOldWay()
        {
            if (!byOld && (!Invites.InMenus || Gamepad.all.Count > 0)) return null;
            var state = new Old { Size = Marshal.SizeOf<Old>(), Flags = 0xFF };
            byOld = joyGetPosEx(0, ref state) == 0;
            if (!byOld) return null;
            float Side(uint x) => Mathf.Clamp(x / 32767.5f - 1f, -1f, 1f);
            var hands = new Hands { Left = new Vector2(Side(state.X), -Side(state.Y)), Right = new Vector2(Side(state.U), -Side(state.V)), LeftTrigger = Mathf.Max(Side(state.Z), 0f), RightTrigger = Mathf.Max(-Side(state.Z), 0f) };
            for (int i = 0; i < order.Length; i++) if ((state.Buttons >> i & 1) != 0) hands.Buttons |= order[i];
            if (state.Hat < 36000) hands.Buttons |= hats[state.Hat / 4500 % 8];
            return hands;
        }

        /// <summary>Whoever has something to say. The launcher also hears a controller that never got into the wrapper, but it doesn't know whether the game is in front.</summary>
        private static Hands? FromBoth(int slot)
        {
            Hands? launcher = MacPads.Read(slot);
            // The wrapper counts the controllers in an order of its own, and then one of them would play for two.
            if (MacPads.Count > (slot == 0 ? 1 : 0)) return launcher is { } one && !InFront() ? new Hands() : launcher;
            Hands? wrapper = FromWrapper(slot);
            if (launcher is { } hands && !InFront()) launcher = new Hands();
            return launcher is { Busy: true } || wrapper == null ? launcher : wrapper;
        }

        private static Hands? FromWrapper(int slot)
        {
            if (XInputGetState(slot, out Raw raw) != 0) return slot == 0 ? FromOldWay() : null;
            if (slot == 0) byOld = false;
            return new Hands
            {
                Buttons = raw.Buttons, LeftTrigger = raw.LeftTrigger / 255f, RightTrigger = raw.RightTrigger / 255f,
                Left = new Vector2(Mathf.Max(raw.LeftX / 32767f, -1f), Mathf.Max(raw.LeftY / 32767f, -1f)),
                Right = new Vector2(Mathf.Max(raw.RightX / 32767f, -1f), Mathf.Max(raw.RightY / 32767f, -1f)),
            };
        }
    }
}
