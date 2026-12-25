using System;
using System.Collections.Generic;
using HarmonyLib;

namespace BoplAbilities.Online
{
    /// <summary>
    /// Between the owner's start message and the new level there is half a second in which somebody can still turn their
    /// ability list. The game then shows the new ability on their own screen only, and the match comes apart. What the
    /// start message says is the same for everybody, so right before the slimes appear everyone gets exactly that.
    /// </summary>
    [HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
    internal static class SameKits
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix()
        {
            if (!GameLobby.isOnlineGame || GameLobby.isPlayingAReplay || SteamManager.instance == null) return;
            try
            {
                StartRequestPacket start = SteamManager.startParameters;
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
                    if (kit != null) Give(player, kit, Math.Min((int)start.nrOfAbilites, 3), SteamManager.instance.abilityIcons.sprites);
                }
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }

        private static void Give(Player player, byte[] kit, int count, List<NamedSprite> all)
        {
            for (int i = 0; i < count && i < player.Abilities.Count; i++)
            {
                if (kit[i] >= all.Count || player.Abilities[i] == all[kit[i]].associatedGameObject) continue;
                Plugin.Log.LogInfo($"Player {player.Id} plays with {all[kit[i]].name}, as the round was started, not with {player.Abilities[i].name}.");
                player.Abilities[i] = all[kit[i]].associatedGameObject;
                if (i < player.AbilityIcons.Count) player.AbilityIcons[i] = all[kit[i]].sprite;
            }
        }
    }
}
