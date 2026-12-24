using BepInEx.Configuration;

namespace GameImprovements.Core
{
    /// <summary>Everything that can be switched, read once from BepInEx/config/gameimprovements.cfg.</summary>
    internal static class Options
    {
        internal static bool Bots { get; private set; }

        internal static void Load(ConfigFile file)
        {
            Bots = file.Bind("Bots", "Enabled", true, "Lets you add bots on the local character select screen. They never join online matches.").Value;
        }
    }
}
