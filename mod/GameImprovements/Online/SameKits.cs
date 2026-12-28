using System;
using System.Collections.Generic;
using GameImprovements.Core;
using HarmonyLib;

namespace GameImprovements.Online
{
    /// <summary>
    /// Somebody may take another set in the very moment the lobby's owner starts the next round. Their own screen would
    /// then show abilities nobody else knows of. The start message is the same for everybody, so its abilities count.
    /// BoplAbilities does the same, but this mod has to be safe without it as well.
    /// </summary>
    [HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
    internal static class SameKits
    {
        internal static int Helped { get; private set; } // for tests

        [HarmonyPriority(Priority.First)]
        private static void Prefix()
        {
            if (!GameLobby.isOnlineGame || GameLobby.isPlayingAReplay || SteamManager.instance == null) return;
            try
            {
                StartRequestPacket start = SteamManager.startParameters;
                List<NamedSprite> all = SteamManager.instance.abilityIcons.sprites;
                foreach (Player player in PlayerHandler.Get().PlayerList())
                {
                    byte[]? kit = player.Id switch
                    {
                        1 => new[] { start.p1_ability1, start.p1_ability2, start.p1_ability3 },
                        2 => new[] { start.p2_ability1, start.p2_ability2, start.p2_ability3 },
                        3 => new[] { start.p3_ability1, start.p3_ability2, start.p3_ability3 },
                        4 => new[] { start.p4_ability1, start.p4_ability2, start.p4_ability3 },
                        _ => null,
                    };
                    for (int i = 0; kit != null && i < Math.Min((int)start.nrOfAbilites, 3) && i < player.Abilities.Count; i++)
                    {
                        if (kit[i] >= all.Count || player.Abilities[i] == all[kit[i]].associatedGameObject) continue;
                        Helped++;
                        player.Abilities[i] = all[kit[i]].associatedGameObject;
                        if (i < player.AbilityIcons.Count) player.AbilityIcons[i] = all[kit[i]].sprite;
                    }
                }
            }
            catch (Exception e) { Plugin.Once("same kits", e); }
        }
    }
}
