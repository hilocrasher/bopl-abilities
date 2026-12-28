using BepInEx.Configuration;
using GameImprovements.Extras;
using UnityEngine.InputSystem;

namespace GameImprovements.Core
{
    internal enum AimStyle { Cursor, Stick }

    /// <summary>Everything that can be switched. Kept in BepInEx/config/gameimprovements.cfg, and changed while playing on the settings page.</summary>
    internal static class Options
    {
        /// <summary>Which section and which key, right after somebody changed it.</summary>
        internal static event System.Action<string, string>? Changed;

        internal static bool Bots => theBots.Value;
        internal static bool Mouse => theMouse.Value;
        internal static bool Guide => theGuide.Value;
        internal static bool Through => theThrough.Value;
        internal static bool Crosshair => theCrosshair.Value;
        internal static bool KeepIn => theKeepIn.Value;
        internal static bool Corners => theCorners.Value;
        internal static float StickSpeed => theStickSpeed.Value;
        internal static Key StyleKey => theStyleKey.Value;
        internal static ConfigEntry<AimStyle> Style { get; private set; } = null!;
        internal static bool Remember => theRemember.Value;
        internal static bool Feed => theFeed.Value;
        internal static bool Hurry => theHurry.Value;
        internal static bool Again => theAgain.Value;
        internal static bool Invites => theInvites.Value;
        internal static bool Graphics => theGraphics.Value;
        internal static bool Sharp => theSharp.Value;
        internal static bool Smooth => theSmooth.Value;
        internal static bool Depth => theDepth.Value;
        internal static bool Cooldowns => theCooldowns.Value;
        internal static bool Stats => theStats.Value;
        internal static bool Sets => theSets.Value;
        internal static bool Signal => theSignal.Value;
        internal static ConfigEntry<string> Maps { get; private set; } = null!;
        internal static bool Lost => theLost.Value;
        internal static float Haptics => theHaptics.Value;
        internal static bool Triggers => theTriggers.Value;
        internal static bool Lights => theLights.Value;
        internal static float Glow => theGlow.Value;
        internal static float Colors => theColors.Value;

        private static ConfigEntry<bool> theBots = null!, theMouse = null!, theGuide = null!, theThrough = null!, theCrosshair = null!, theKeepIn = null!, theCorners = null!, theRemember = null!, theFeed = null!, theHurry = null!, theAgain = null!, theInvites = null!, theGraphics = null!, theSharp = null!, theSmooth = null!, theDepth = null!;
        private static ConfigEntry<bool> theCooldowns = null!, theStats = null!, theSets = null!, theSignal = null!;
        private static ConfigEntry<bool> theLost = null!, theTriggers = null!, theLights = null!;
        private static ConfigEntry<float> theHaptics = null!;
        private static ConfigEntry<float> theStickSpeed = null!, theGlow = null!, theColors = null!;
        private static ConfigEntry<Key> theStyleKey = null!;

        private static bool unsaved;
        private static float saveAt;

        /// <summary>The launcher may be reading or writing the same file just then, so it's saved a moment later instead.</summary>
        internal static void SaveSoon(ConfigFile file)
        {
            file.SaveOnConfigSet = false;
            void Save()
            {
                if (!unsaved) return;
                try { file.Save(); unsaved = false; }
                catch (System.Exception e) when (e is System.IO.IOException || e is System.UnauthorizedAccessException) { saveAt = UnityEngine.Time.unscaledTime + 0.5f; }
            }
            Stage.Every("save settings", () => { if (unsaved && UnityEngine.Time.unscaledTime > saveAt) Save(); });
            UnityEngine.Application.quitting += Save;
        }

        internal static void Load(ConfigFile file)
        {
            file.SettingChanged += (_, _) => unsaved = true;
            file.SettingChanged += (_, e) => Changed?.Invoke(e.ChangedSetting.Definition.Section, e.ChangedSetting.Definition.Key);
            theBots = file.Bind("Bots", "Enabled", true, "Lets you add bots on the character select screen, also in a lobby with friends who have this mod too.");

            const string m = "Mouse";
            theMouse = file.Bind(m, "Enabled", true, "Makes aiming with the mouse exact, and keeps your aim when the cursor is over your own slime.");
            theGuide = file.Bind(m, "Guide", true, "Shows where your shot will go while you hold the button. Only you see it.");
            theThrough = file.Bind(m, "HitTheCursor", true, "Arrows and thrown things fly through the cursor. The throw is raised by itself to make up for the drop.");
            theCrosshair = file.Bind(m, "Crosshair", true, "A clear crosshair in your slime's color instead of the small arrow.");
            Style = file.Bind(m, "Style", AimStyle.Cursor, "Cursor: you aim at the cursor. Stick: the crosshair stays with your slime, like the stick of a controller.");
            theStyleKey = file.Bind(m, "StyleKey", Key.G, "Switches between the two styles during a match. Does nothing if you use the same key to play.");
            theStickSpeed = file.Bind(m, "StickSpeed", 1f, new ConfigDescription("How far the crosshair moves in the Stick style.", new AcceptableValueRange<float>(0.2f, 5f)));
            theKeepIn = file.Bind(m, "KeepInWindow", true, "The cursor can't leave the window during a round. Windows only.");
            theCorners = file.Bind(m, "WalkAroundCorners", false, "Keep holding a direction and you walk all the way around a platform, instead of stopping at the corner.");

            const string e = "Extras";
            theRemember = file.Bind(e, "RememberChoices", true, "Your abilities, color and keys are still there the next time you start the game.");
            theFeed = file.Bind(e, "KillFeed", true, "Shows at the top right who got whom, and with what.");
            theHurry = file.Bind(e, "FastForward", true, "When only bots are left in a round, the rest of it plays three times as fast.");
            theAgain = file.Bind(e, "FinalKillReplay", true, "Shows the last hit of every round again, in slow motion and close up. Jump skips it.");

            theCooldowns = file.Bind(e, "Cooldowns", true, "The seconds until your abilities are back, on their small pictures above your slime.");
            theStats = file.Bind(e, "MatchStats", true, "Wins, kills, streaks and favorite weapons after every round. Always there in the exit menu.");
            theSets = file.Bind(e, "SavedSets", true, "Four places for your favorite abilities on the character select screen.");
            theSignal = file.Bind(e, "Connection", true, "How good the connection to every friend is, during an online match.");
            Maps = file.Bind(e, "SkippedMaps", "", "The numbers of maps you don't want to see. Only counts for whoever owns the lobby.");
            theInvites = file.Bind(e, "InvitesInGame", true, "Invite friends and join them inside the game, without Steam's own window.");

            const string c = "Controller";
            theHaptics = file.Bind(c, "Vibration", 1f, new ConfigDescription("How strongly a controller lets you feel the match. 0 is the game's own simple rumble.", new AcceptableValueRange<float>(0f, 2f)));
            theTriggers = file.Bind(c, "Triggers", true, "The triggers of a DualSense push back while an ability is ready. Mac only.");
            theLost = file.Bind(c, "WaitForLost", true, "When a controller drops out, a match on this computer waits for it. Any other controller can take over.");
            theLights = file.Bind(c, "Light", true, "The light of a PlayStation controller glows in your slime's color.");

            const string g = "Graphics";
            theGraphics = file.Bind(g, "Enabled", true, "The better graphics below. Only for you, it changes nothing in a match.");
            theSharp = file.Bind(g, "SharpTextures", true, "Always uses the full-size pictures, which the game shrinks on screens below 1550 pixels in height, and keeps platforms sharp when they grow.");
            theSmooth = file.Bind(g, "SmoothEdges", true, "Draws everything larger and shrinks it, so edges look smooth. Turns itself down if your computer gets too slow.");
            theGlow = file.Bind(g, "Glow", 1f, new ConfigDescription("How strongly explosions, beams, lightning and portals shine. 0 turns it off.", new AcceptableValueRange<float>(0f, 2f)));
            theColors = file.Bind(g, "Colors", 1f, new ConfigDescription("How much richer the colors are. 0 is the normal game.", new AcceptableValueRange<float>(0f, 3f)));
            theDepth = file.Bind(g, "Depth", true, "Soft shadows behind the platforms, sunlight and slightly darker corners.");
            SaveSoon(file);
        }

        /// <summary>The same switches for the page in the game, with fewer words.</summary>
        internal static void List()
        {
            SettingsPage.Item Of(string name, ConfigEntry<bool> entry, string about) => SettingsPage.Switch(name, () => entry.Value, v => entry.Value = v, about);
            SettingsPage.Item Much(string name, ConfigEntry<float> entry, float most, string about) => SettingsPage.Range(name, () => entry.Value, v => entry.Value = v, most, 0.25f, about);

            SettingsPage.Add("match", Of("bot buttons", theBots, "add bots when you pick your abilities"));
            SettingsPage.Add("match", Of("kill feed", theFeed, "who got whom, and with what"));
            SettingsPage.Add("match", Of("last hit replay", theAgain, "the end of every round again, jump skips it"));
            SettingsPage.Add("match", Of("fast forward", theHurry, "when only bots are left"));
            SettingsPage.Add("match", Of("cooldown seconds", theCooldowns, "on the small pictures above your slime"));
            SettingsPage.Add("match", Of("stats after a round", theStats, "they are always in the exit menu"));
            SettingsPage.Add("match", Of("saved sets", theSets, "four places for your favorite abilities"));

            SettingsPage.Add("game", Of("connection", theSignal, "bars for every friend during an online match"));
            SettingsPage.Add("game", SettingsPage.Switch("play this map", () => !Extras.Maps.SkipsThis, v => Extras.Maps.Skip(!v), "off: it never comes again while you own the lobby", () => Extras.Maps.Chooses));
            SettingsPage.Add("game", new SettingsPage.Item { Name = "skipped maps", About = "bring them all back", Value = () => Extras.Maps.Skipped.Count == 0 ? "none" : Extras.Maps.Skipped.Count + " back",
                On = () => Extras.Maps.Skipped.Count > 0, Step = _ => Maps.Value = "" });
            SettingsPage.Add("game", new SettingsPage.Item { Name = "score", About = "everybody back to 0, same abilities", Value = () => "to 0", Step = _ => Extras.Board.StartOver(), Here = () => Extras.Maps.Chooses });

            SettingsPage.Add("mouse", Of("better aiming", theMouse, "off is the normal game. only for you, friends pick their own"));
            SettingsPage.Add("mouse", Of("aim guide", theGuide, "shows where your shot will go"));
            SettingsPage.Add("mouse", Of("hit the cursor", theThrough, "arrows and throws fly through your cursor"));
            SettingsPage.Add("mouse", Of("crosshair", theCrosshair, "in your slime's color"));
            SettingsPage.Add("mouse", new SettingsPage.Item { Name = "aim like", About = "a cursor, or the stick of a controller", Value = () => Style.Value == AimStyle.Stick ? "stick" : "cursor",
                Step = _ => Style.Value = Style.Value == AimStyle.Stick ? AimStyle.Cursor : AimStyle.Stick });
            SettingsPage.Add("mouse", Much("stick speed", theStickSpeed, 3f, "only when aiming like a stick"));
            SettingsPage.Add("mouse", Of("walk around corners", theCorners, "hold one key to walk all the way around"));

            SettingsPage.Add("pads", Much("vibration", theHaptics, 2f, "feel hits, landings and abilities that are ready. off is the normal game"));
            if (Wine.Here) SettingsPage.Add("pads", Of("trigger feel", theTriggers, "a dualsense pushes back while an ability is ready"));
            SettingsPage.Add("pads", Of("light", theLights, "playstation controllers glow in your slime's color"));
            SettingsPage.Add("pads", Of("wait for lost ones", theLost, "a match on this computer stops until the controller is back"));
            SettingsPage.Add("pads", new SettingsPage.Item { Name = "try it", About = "every controller shakes for a moment", Value = () => "shake", Step = _ => Feel.Sample() });

            SettingsPage.Add("looks", Of("better graphics", theGraphics, "everything below, only on your screen"));
            SettingsPage.Add("looks", Of("sharp pictures", theSharp, "also for platforms that were made bigger"));
            SettingsPage.Add("looks", Of("smooth edges", theSmooth, "turn it off if the game feels slow"));
            SettingsPage.Add("looks", Of("shadows and sun", theDepth, "soft shadows behind the platforms"));
            SettingsPage.Add("looks", Much("glow", theGlow, 3f, "explosions, beams, lightning and portals"));
            SettingsPage.Add("looks", Much("colors", theColors, 3f, "how rich the colors are"));
        }
    }
}
