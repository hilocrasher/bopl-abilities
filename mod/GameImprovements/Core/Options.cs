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
        internal static bool Remember { get; private set; }
        internal static bool Feed { get; private set; }
        internal static bool Hurry { get; private set; }
        internal static bool Again { get; private set; }
        internal static bool Invites { get; private set; }
        internal static bool Graphics { get; private set; }
        internal static bool Sharp { get; private set; }
        internal static bool Smooth { get; private set; }
        internal static bool Depth { get; private set; }
        internal static float Glow { get; private set; }
        internal static float Colors { get; private set; }

        internal static void Load(ConfigFile file)
        {
            Bots = file.Bind("Bots", "Enabled", true, "Lets you add bots on the character select screen, also in a lobby with friends who have this mod too.").Value;

            const string m = "Mouse";
            Mouse = file.Bind(m, "Enabled", true, "Makes aiming with the mouse exact, and keeps your aim when the cursor is over your own slime.").Value;
            Guide = file.Bind(m, "Guide", true, "Shows where your shot will go while you hold the button. Only you see it.").Value;
            Through = file.Bind(m, "HitTheCursor", true, "Arrows and thrown things fly through the cursor. The throw is raised by itself to make up for the drop.").Value;
            Crosshair = file.Bind(m, "Crosshair", true, "A clear crosshair in your slime's color instead of the small arrow.").Value;
            Style = file.Bind(m, "Style", AimStyle.Cursor, "Cursor: you aim at the cursor. Stick: the crosshair stays with your slime, like the stick of a controller.");
            StyleKey = file.Bind(m, "StyleKey", Key.G, "Switches between the two styles during a match. Does nothing if you use the same key to play.").Value;
            StickSpeed = file.Bind(m, "StickSpeed", 1f, new ConfigDescription("How far the crosshair moves in the Stick style.", new AcceptableValueRange<float>(0.2f, 5f))).Value;
            KeepIn = file.Bind(m, "KeepInWindow", true, "The cursor can't leave the window during a round. Windows only.").Value;
            Corners = file.Bind(m, "WalkAroundCorners", false, "Keep holding a direction and you walk all the way around a platform, instead of stopping at the corner.").Value;

            const string e = "Extras";
            Remember = file.Bind(e, "RememberChoices", true, "Your abilities, color and keys are still there the next time you start the game.").Value;
            Feed = file.Bind(e, "KillFeed", true, "Shows at the top right who got whom, and with what.").Value;
            Hurry = file.Bind(e, "FastForward", true, "When only bots are left in a round, the rest of it plays three times as fast.").Value;
            Again = file.Bind(e, "FinalKillReplay", true, "Shows the last hit of every round again, in slow motion and close up. Jump skips it.").Value;

            Invites = file.Bind(e, "InvitesInGame", true, "Invite friends and join them inside the game, without Steam's own window.").Value;

            const string g = "Graphics";
            Graphics = file.Bind(g, "Enabled", true, "The better graphics below. Only for you, it changes nothing in a match.").Value;
            Sharp = file.Bind(g, "SharpTextures", true, "Always uses the full-size pictures, which the game shrinks on screens below 1550 pixels in height, and keeps platforms sharp when they grow.").Value;
            Smooth = file.Bind(g, "SmoothEdges", true, "Draws everything larger and shrinks it, so edges look smooth. Turns itself down if your computer gets too slow.").Value;
            Glow = file.Bind(g, "Glow", 1f, new ConfigDescription("How strongly explosions, beams, lightning and portals shine. 0 turns it off.", new AcceptableValueRange<float>(0f, 2f))).Value;
            Colors = file.Bind(g, "Colors", 1f, new ConfigDescription("How much richer the colors are. 0 is the normal game.", new AcceptableValueRange<float>(0f, 3f))).Value;
            Depth = file.Bind(g, "Depth", true, "Soft shadows behind the platforms, sunlight and slightly darker corners.").Value;
        }
    }
}
