using BepInEx.Configuration;

namespace AbilityWorkshop.Core
{
    /// <summary>Everything that can be switched, read once from BepInEx/config/abilityworkshop.cfg.</summary>
    internal static class Options
    {
        internal static bool Enabled { get; private set; }
        internal static bool Keep { get; private set; }
        internal static bool Bots { get; private set; }

        internal static void Load(ConfigFile file)
        {
            const string w = "Workshop";
            Enabled = file.Bind(w, "Enabled", true, "Win coins, buy parts and put them on your abilities. In an online match everyone needs this mod, or the parts stay off.").Value;
            Keep = file.Bind(w, "KeepCoins", true, "Your coins and parts are still there the next time you play. Off: everyone starts every match with nothing.").Value;
            Bots = file.Bind(w, "BotsUseParts", true, "Bots win coins and buy parts too.").Value;
        }
    }
}
