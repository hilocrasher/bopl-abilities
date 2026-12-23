using BepInEx.Configuration;
using BoplFixedMath;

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

        internal static class Repulsor
        {
            internal static Fix Cooldown, Range, ExplosionSize, BlastWidth, PushSpeed, Recoil, WindUp, Recover, WhiteHoleBend;
        }

        internal static void Load(ConfigFile file)
        {
            ArenaEnabled = file.Bind("Test arena", "Enabled", false,
                "Testing tools for local matches. Never active online.").Value;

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
        }

        private static Fix Number(ConfigFile file, string section, string key, float value, float min, float max, string about) =>
            (Fix)file.Bind(section, key, value, new ConfigDescription(about, new AcceptableValueRange<float>(min, max))).Value;
    }
}
