using System.Collections.Generic;
using BepInEx.Configuration;
using BoplFixedMath;
using UnityEngine.InputSystem;

namespace BoplAbilities.Core
{
    /// <summary>
    /// Every number that can be tuned, read once from BepInEx/config/boplabilities.cfg at startup.
    /// Gameplay values become the game's fixed-point type straight away, so no float maths reaches
    /// the simulation. Everyone in an online match needs the same gameplay values.
    /// </summary>
    internal static class Tuning
    {
        internal static bool ArenaEnabled { get; private set; }
        internal static bool MacFocusEnabled { get; private set; }
        internal static Key SnapKey { get; private set; }

        internal static class Repulsor
        {
            internal static Fix Cooldown, Range, ExplosionSize, BlastWidth, PushSpeed, Recoil, WindUp, Recover, WhiteHoleBend;
        }

        internal static class Shield
        {
            internal static Fix Cooldown, Speed, FlightTime, ReturnSpeed, LongestAim, ThrownTime, Spin = (Fix)14L;
            internal static int Bounces;
        }

        internal static class Batons
        {
            internal static Fix Cooldown, WindUp, DashSpeed, DashTime, EndSpeed, Reach, SwingTime, PushSpeed, Recover;
        }

        internal static class Bow
        {
            internal static Fix Cooldown, ExplosionSize, TrailGap, TrailSize, PullTime, PullRange, PlayerPull, ObjectPull;
        }

        internal static class Mjolnir
        {
            internal static Fix Cooldown, StrikeTime, StrikeSize, LongestAim, HoverHeight, Range, Arc, BoltWidth, BoltTime, HoleBend, PushSpeed, WaterSpread, LinkTime, Recover;
        }

        internal static class Hulk
        {
            internal static Fix Cooldown, Lasts, WalkSpeed, JumpStrength, LargestSize, PushedBy, MagnetSlow, DiveSpeed, PoundRange, PoundPush, PoundPlatform, BounceSpeed;
        }

        internal static class WebShot
        {
            internal static Fix Cooldown, Speed, WrapTime, PatchTime, PatchSize, StickySpeed, StickyJump;
        }

        internal static class Snap
        {
            internal static Fix WindUp, Share;
        }

        internal static class Stones
        {
            internal static Fix First, Every, Lasts, Reach, RunFaster, JumpHigher, FallSlower, FasterCooldowns, LongerReach;
            internal static int AtOnce;
        }

        internal static class SlingRing
        {
            internal static Fix Cooldown, Range, Lasts, Size;
        }

        private static readonly HashSet<string> TurnedOff = new HashSet<string>();

        /// <summary>Abilities that are switched off never enter the game's list, so everyone needs the same switches.</summary>
        internal static bool IsOn(string ability) => !TurnedOff.Contains(ability);

        internal static void Load(ConfigFile file)
        {
            foreach (string name in AbilityRegistry.Switches)
                if (!file.Bind("Abilities", name.Replace("'", ""), true, "Set to false to take this out of the game.").Value) TurnedOff.Add(name);

            MacFocusEnabled = file.Bind("Mac", "Take the keyboard at start-up", true,
                "Mac only: brings the game to the front once when it opens, because macOS leaves the keyboard with Steam otherwise.").Value;
            ArenaEnabled = file.Bind("Test arena", "Enabled", false,
                "Testing tools for local matches. Never active online.").Value;

            SnapKey = file.Bind("Controls", "SnapKey", Key.E, "Hold this key to snap once you have all six stones. On a controller it's Select.").Value;

            const string r = "Repulsor";
            Repulsor.Cooldown = Number(file, r, "Cooldown", 3f, 0f, 60f, "Seconds before it can be used again.");
            Repulsor.Range = Number(file, r, "Range", 22f, 2f, 200f, "How far the blast reaches. A slime is about 2.7 wide.");
            Repulsor.ExplosionSize = Number(file, r, "ExplosionSize", 0.6f, 0.1f, 5f, "Size of the explosion at the end. 1 is a normal grenade.");
            Repulsor.BlastWidth = Number(file, r, "BlastWidth", 0.5f, 0f, 5f, "How close smoke must be to the blast to catch fire.");
            Repulsor.PushSpeed = Number(file, r, "PushSpeed", 28f, 0f, 200f, "How hard the blast shoves the thing it hits.");
            Repulsor.Recoil = Number(file, r, "Recoil", 12f, 0f, 100f, "How hard it kicks you back.");
            Repulsor.WindUp = Number(file, r, "WindUp", 0.1f, 0f, 2f, "Shortest time between pressing the button and firing, in seconds.");
            Repulsor.Recover = Number(file, r, "Recover", 0.2f, 0f, 2f, "Seconds after firing before you are a normal slime again.");
            Repulsor.WhiteHoleBend = Number(file, r, "WhiteHoleBend", 0.5f, 0f, 5f, "How strongly white holes push the end of the blast away.");

            const string s = "Shield";
            Shield.Cooldown = Number(file, s, "Cooldown", 3f, 0f, 60f, "Seconds before it can be used again. Starts when you turn back.");
            Shield.Speed = Number(file, s, "Speed", 50f, 5f, 200f, "How fast it flies out.");
            Shield.FlightTime = Number(file, s, "FlightTime", 0.6f, 0.1f, 5f, "Seconds it flies before turning around. Every bounce starts this again.");
            Shield.Bounces = file.Bind(s, "Bounces", 4, new ConfigDescription("How often it bounces before it flies back.", new AcceptableValueRange<int>(0, 20))).Value;
            Shield.ReturnSpeed = Number(file, s, "ReturnSpeed", 60f, 5f, 200f, "How fast it flies back.");
            Shield.LongestAim = Number(file, s, "LongestAim", 1.5f, 0.1f, 10f, "Seconds you can hold it before it launches by itself. Nothing can shoot you while you hold it.");
            Shield.ThrownTime = Number(file, s, "ThrownTime", 1.5f, 0.1f, 10f, "Seconds you stay a shield after a Magnet Gun throws you.");

            const string b = "Batons";
            Batons.Cooldown = Number(file, b, "Cooldown", 3f, 0f, 60f, "Seconds before it can be used again.");
            Batons.WindUp = Number(file, b, "WindUp", 0.07f, 0f, 2f, "Seconds between pressing the button and dashing.");
            Batons.DashSpeed = Number(file, b, "DashSpeed", 60f, 5f, 200f, "How fast you dash.");
            Batons.DashTime = Number(file, b, "DashTime", 0.2f, 0.05f, 2f, "Seconds the dash lasts.");
            Batons.EndSpeed = Number(file, b, "EndSpeed", 20f, 0f, 200f, "The speed you have left after the dash.");
            Batons.Reach = Number(file, b, "Reach", 4.2f, 1f, 20f, "How far the baton reaches from the middle of the slime. A slime is about 2.7 wide.");
            Batons.SwingTime = Number(file, b, "SwingTime", 0.18f, 0.02f, 2f, "Seconds the swing takes. Only the swing kills.");
            Batons.PushSpeed = Number(file, b, "PushSpeed", 80f, 0f, 200f, "How fast a Rock or Shield flies off when you hit it. Slower than your dash and you run into it.");
            Batons.Recover = Number(file, b, "Recover", 0.15f, 0f, 2f, "Seconds after the dash before you are a normal slime again.");

            const string h = "Hawkeyes Bow";
            Bow.Cooldown = Number(file, h, "Cooldown", 2.5f, 0f, 60f, "Seconds before it can be used again.");
            Bow.ExplosionSize = Number(file, h, "ExplosionSize", 0.6f, 0.1f, 5f, "Explosive arrow: size of the explosion. 1 is a normal grenade.");
            Bow.TrailSize = Number(file, h, "TrailSize", 0.6f, 0.1f, 3f, "Fire arrow: size of the smoke clouds it leaves. 1 is a cloud from a smoke grenade.");
            Bow.TrailGap = Number(file, h, "TrailGap", 2.6f, 0.5f, 20f, "Fire arrow: distance between those clouds.");
            Bow.PullTime = Number(file, h, "PullTime", 2.5f, 0.1f, 20f, "Gravity arrow: seconds it pulls.");
            Bow.PullRange = Number(file, h, "PullRange", 14f, 1f, 100f, "Gravity arrow: how far it reaches.");
            Bow.PlayerPull = Number(file, h, "PlayerPull", 70f, 0f, 1000f, "Gravity arrow: how hard it pulls slimes.");
            Bow.ObjectPull = Number(file, h, "ObjectPull", 120f, 0f, 1000f, "Gravity arrow: how hard it pulls loose things.");

            const string m = "Mjolnir";
            Mjolnir.Cooldown = Number(file, m, "Cooldown", 6f, 0f, 60f, "Seconds before it can be used again.");
            Mjolnir.StrikeTime = Number(file, m, "StrikeTime", 0.7f, 0.1f, 5f, "Seconds until lightning strikes the hammer. Let go before that and it's cancelled.");
            Mjolnir.StrikeSize = Number(file, m, "StrikeSize", 2.3f, 0.5f, 10f, "How close an enemy has to be to die to that lightning.");
            Mjolnir.LongestAim = Number(file, m, "LongestAim", 3f, 0.1f, 20f, "Seconds you can keep the lightning before it fires by itself.");
            Mjolnir.HoverHeight = Number(file, m, "HoverHeight", 0.8f, 0f, 5f, "How high the hammer hovers above its platform.");
            Mjolnir.Range = Number(file, m, "Range", 30f, 3f, 100f, "How far the bolt reaches.");
            Mjolnir.Arc = Number(file, m, "Arc", 25f, 0f, 90f, "The bolt can end up this many degrees off your aim.") * Fix.Pi / (Fix)180L;
            Mjolnir.BoltWidth = Number(file, m, "BoltWidth", 0.6f, 0.1f, 5f, "Half the width of the bolt.");
            Mjolnir.BoltTime = Number(file, m, "BoltTime", 0.18f, 0.02f, 3f, "Seconds the bolt stays deadly.");
            Mjolnir.HoleBend = Number(file, m, "HoleBend", 0.5f, 0f, 5f, "How much black and white holes bend the bolt.");
            Mjolnir.PushSpeed = Number(file, m, "PushSpeed", 45f, 0f, 200f, "How fast a Rock flies off when the bolt hits it.");
            Mjolnir.WaterSpread = Number(file, m, "WaterSpread", 8f, 0f, 50f, "How far the bolt spreads to each side on water.");
            Mjolnir.LinkTime = Number(file, m, "LinkTime", 0.7f, 0.05f, 5f, "Seconds water and coils stay deadly after the bolt hits them.");
            Mjolnir.Recover = Number(file, m, "Recover", 0.25f, 0f, 2f, "Seconds after the bolt before you are a slime again.");

            const string k = "Hulk Smash";
            Hulk.Cooldown = Number(file, k, "Cooldown", 10f, 0f, 60f, "Seconds before it can be used again.");
            Hulk.Lasts = Number(file, k, "Lasts", 5f, 0.5f, 60f, "Seconds you stay the Hulk.");
            Hulk.WalkSpeed = Number(file, k, "WalkSpeed", 12f, 1f, 60f, "A normal slime walks at 19.");
            Hulk.JumpStrength = Number(file, k, "JumpStrength", 32f, 0f, 100f, "A normal slime jumps with 45.");
            Hulk.LargestSize = Number(file, k, "LargestSize", 1.7f, 1f, 3f, "Growing stacks with the Hulk up to this many times the normal Hulk.");
            Hulk.PushedBy = Number(file, k, "PushedBy", 0.5f, 0f, 2f, "How much Gusts and holes move you, compared to a slime.");
            Hulk.MagnetSlow = Number(file, k, "MagnetSlow", 0.45f, 0f, 1f, "How fast you still walk inside a Magnet Gun's beam.");
            Hulk.DiveSpeed = Number(file, k, "DiveSpeed", 50f, 5f, 150f, "How fast you slam down when you pound in the air.");
            Hulk.PoundRange = Number(file, k, "PoundRange", 9f, 0f, 50f, "How far the pound reaches.");
            Hulk.PoundPush = Number(file, k, "PoundPush", 4f, 0f, 50f, "How hard it pushes players and loose things.");
            Hulk.PoundPlatform = Number(file, k, "PoundPlatform", 8f, 0f, 50f, "How hard it shoves the platform.");
            Hulk.BounceSpeed = Number(file, k, "BounceSpeed", 32f, 0f, 200f, "How fast a Rock or Shield flies off when you bump into it.");

            const string w = "Web Shot";
            WebShot.Cooldown = Number(file, w, "Cooldown", 3f, 0f, 60f, "Seconds before it can be used again.");
            WebShot.Speed = Number(file, w, "Speed", 52f, 5f, 150f, "How fast the ball of web flies.");
            WebShot.WrapTime = Number(file, w, "WrapTime", 1.6f, 0f, 10f, "Seconds a player it hits is wrapped up. Jumping gets them out sooner.");
            WebShot.PatchTime = Number(file, w, "PatchTime", 6f, 0f, 60f, "Seconds the sticky web on a platform stays.");
            WebShot.PatchSize = Number(file, w, "PatchSize", 3.2f, 0.5f, 15f, "Radius of that web. A slime is about 2.7 wide.");
            WebShot.StickySpeed = Number(file, w, "StickySpeed", 0.25f, 0f, 1f, "How fast others still run on that web.");
            WebShot.StickyJump = Number(file, w, "StickyJump", 0.5f, 0f, 1f, "How hard others still jump off that web.");

            const string i = "Infinity Stones";
            Stones.First = Number(file, i, "First", 3f, 0f, 120f, "Seconds into the round before the first stone appears.");
            Stones.Every = Number(file, i, "Every", 3.5f, 0.2f, 120f, "Seconds between stones with two players. With four players they come twice as fast.");
            Stones.AtOnce = file.Bind(i, "AtOnce", 3, new ConfigDescription("How many can wait on the map at the same time, not counting the ones dead players dropped.", new AcceptableValueRange<int>(1, 12))).Value;
            Stones.Lasts = Number(file, i, "Lasts", 12f, 1f, 120f, "Seconds before a stone that nobody takes disappears.");
            Stones.Reach = Number(file, i, "Reach", 2.1f, 0.5f, 20f, "How close you have to get to a stone. A slime is about 2.7 wide.");
            Stones.RunFaster = Number(file, i, "RunFaster", 1.2f, 1f, 3f, "Space stone: how much faster you run.");
            Stones.FallSlower = Number(file, i, "FallSlower", 0.75f, 0.1f, 1f, "Reality stone: how much of the normal gravity you feel.");
            Stones.JumpHigher = Number(file, i, "JumpHigher", 1.2f, 1f, 3f, "Power stone: how much harder you jump.");
            Stones.FasterCooldowns = Number(file, i, "FasterCooldowns", 1.3f, 1f, 5f, "Time stone: how much faster your abilities are ready again.");
            Stones.LongerReach = Number(file, i, "LongerReach", 2.2f, 1f, 10f, "Soul stone: how much further you can grab other stones.");

            const string p = "Snap";
            Snap.WindUp = Number(file, p, "WindUp", 0.8f, 0.1f, 5f, "Seconds you have to hold the button. Let go before that and it's cancelled.");
            Snap.Share = Number(file, p, "Share", 0.5f, 0.05f, 1f, "The part of everything that vanishes. 0.5 is half.");

            const string o = "Sling Ring";
            SlingRing.Cooldown = Number(file, o, "Cooldown", 7f, 0f, 60f, "Seconds before it can be used again.");
            SlingRing.Range = Number(file, o, "Range", 26f, 6f, 150f, "How far away the second portal opens.");
            SlingRing.Lasts = Number(file, o, "Lasts", 5f, 0.5f, 60f, "Seconds the portals stay open.");
            SlingRing.Size = Number(file, o, "Size", 2.1f, 0.8f, 8f, "Radius of the portals. A slime is about 2.7 wide.");
        }

        private static Fix Number(ConfigFile file, string section, string key, float value, float min, float max, string about) =>
            (Fix)file.Bind(section, key, value, new ConfigDescription(about, new AcceptableValueRange<float>(min, max))).Value;
    }
}
