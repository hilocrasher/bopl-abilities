using System;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GameImprovements.Core
{
    /// <summary>What was just pressed, on the keyboard or on any controller, for the mod's own pages.</summary>
    internal static class Press
    {
        internal static bool Key(Func<Keyboard, ButtonControl> which) => Keyboard.current is { } k && which(k).wasPressedThisFrame;
        internal static bool Pad(Func<Gamepad, ButtonControl> which) => Gamepad.all.Any(p => which(p).wasPressedThisFrame);

        internal static bool Up => Key(k => k.upArrowKey) || Key(k => k.wKey) || Pad(p => p.dpad.up) || Pad(p => p.leftStick.up);
        internal static bool Down => Key(k => k.downArrowKey) || Key(k => k.sKey) || Pad(p => p.dpad.down) || Pad(p => p.leftStick.down);
        internal static bool Left => Key(k => k.leftArrowKey) || Key(k => k.aKey) || Pad(p => p.dpad.left) || Pad(p => p.leftStick.left);
        internal static bool Right => Key(k => k.rightArrowKey) || Key(k => k.dKey) || Pad(p => p.dpad.right) || Pad(p => p.leftStick.right);
        internal static bool Ok => Key(k => k.enterKey) || Key(k => k.spaceKey) || Pad(p => p.buttonSouth);
        internal static bool Back => Key(k => k.escapeKey) || Pad(p => p.buttonEast);
        internal static bool Next => Key(k => k.eKey) || Pad(p => p.rightShoulder);
        internal static bool Before => Key(k => k.qKey) || Pad(p => p.leftShoulder);
    }
}
