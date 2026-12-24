using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace GameImprovements.Core
{
    internal enum AimStyle { Cursor, Stick }

    /// <summary>Everything that can be switched, read once from BepInEx/config/gameimprovements.cfg.</summary>
    internal static class Options
    {
        internal static bool Bots { get; private set; }
        internal static bool Mouse { get; private set; }
        internal static bool Guide { get; private set; }
        internal static bool Through { get; private set; }
        internal static bool Crosshair { get; private set; }
        internal static bool KeepIn { get; private set; }
        internal static bool Corners { get; private set; }
        internal static float StickSpeed { get; private set; }
        internal static Key StyleKey { get; private set; }
        internal static ConfigEntry<AimStyle> Style { get; private set; } = null!;

        internal static void Load(ConfigFile file)
        {
            Bots = file.Bind("Bots", "Enabled", true, "Lets you add bots on the local character select screen. They never join online matches.").Value;

            const string m = "Mouse";
            Mouse = file.Bind(m, "Enabled", true, "Makes aiming with the mouse exact, and keeps your aim when the cursor is over your own slime.").Value;
            Guide = file.Bind(m, "Guide", true, "Shows where your shot will go while you hold the button. Only you see it.").Value;
            Through = file.Bind(m, "HitTheCursor", true, "Arrows and thrown things fly through the cursor. The throw is raised by itself to make up for the drop.").Value;
            Crosshair = file.Bind(m, "Crosshair", true, "A clear crosshair in your slime's color instead of the small arrow.").Value;
            Style = file.Bind(m, "Style", AimStyle.Cursor, "Cursor: you aim at the cursor. Stick: the crosshair stays with your slime, like the stick of a controller.");
            StyleKey = file.Bind(m, "StyleKey", Key.F6, "Switches between the two styles during a match.").Value;
            StickSpeed = file.Bind(m, "StickSpeed", 1f, new ConfigDescription("How far the crosshair moves in the Stick style.", new AcceptableValueRange<float>(0.2f, 5f))).Value;
            KeepIn = file.Bind(m, "KeepInWindow", true, "The cursor can't leave the window during a round. Windows only.").Value;
            Corners = file.Bind(m, "WalkAroundCorners", false, "Keep holding a direction and you walk all the way around a platform, instead of stopping at the corner.").Value;
        }
    }
}
