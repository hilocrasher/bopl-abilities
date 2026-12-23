using System.Collections.Generic;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Arena
{
    /// <summary>Takes slimes out of the match and puts fresh ones in, the way the game does at the start of a round.</summary>
    internal static class Slimes
    {
        internal static void ChangeAbility(Player player, int slot, NamedSprite ability)
        {
            player.Abilities[slot] = ability.associatedGameObject;
            player.AbilityIcons[slot] = ability.sprite;
            RespawnInPlace(player);
        }

        internal static void RespawnInPlace(Player player) =>
            Respawn(player, player.IsAlive ? player.Position : StartingPlace(player));

        internal static Vec2 StartingPlace(Player player)
        {
            Vec2[] places = GameSessionHandler.playerSpawns_readonly;
            return places[PlayerHandler.Get().PlayerList().IndexOf(player) % places.Length];
        }

        internal static void Respawn(Player player, Vec2 at)
        {
            Remove(player);
            GameSessionHandler session = TestArena.Session!;
            SlimeController slime = FixTransform.InstantiateFixed(session.PlayerPrefab, at);
            slime.playerNumber = player.Id;
            slime.transform.SetParent(session.playerSpawnsRoot.transform);
            slime.GetPlayerSprite().sprite = null;
            slime.GetPlayerSprite().material = player.Color;

            slime.abilities = new List<AbilityMonoBehaviour>();
            player.CurrentAbilities = new List<GameObject>();
            foreach (GameObject prefab in player.Abilities)
            {
                GameObject ability = FixTransform.InstantiateFixed(prefab, Vec2.zero);
                ability.SetActive(false);
                player.CurrentAbilities.Add(ability);
                slime.abilities.Add(ability.GetComponent<AbilityMonoBehaviour>());
            }

            slime.AbilityReadyIndicators = new AbilityReadyIndicator[3];
            for (int i = 0; i < 3; i++)
            {
                var icon = Object.Instantiate(session.AbilityReadyIndicators[i], session.playerSpawnsRoot.transform).GetComponent<AbilityReadyIndicator>();
                icon.Init();
                icon.SetColor(session.teamColors.teamColors[player.Team].fill);
                icon.GetComponent<FollowTransform>().Leader = slime.transform;
                icon.gameObject.SetActive(false);
                if (i < player.AbilityIcons.Count) icon.SetSprite(player.AbilityIcons[i]);
                slime.AbilityReadyIndicators[i] = icon;
            }

            player.Position = at;
            player.Scale = Fix.One;
            player.playersAndClonesStillAlive = 1;
            player.stillAliveThisRound = true;
            player.WonThisRound = false;
            player.CauseOfDeath = CauseOfDeath.NotDeadYet;
            player.ExtraLife = ReviveStatus.NoRevive;
            player.InSparkShot = player.InMachoThrow = player.InPlatformTransform = false;
        }

        private static void Remove(Player player)
        {
            foreach (SlimeController slime in Object.FindObjectsOfType<SlimeController>(includeInactive: true))
            {
                if (slime.playerNumber != player.Id || slime.IsDestroyed) continue;
                foreach (AbilityMonoBehaviour ability in slime.abilities)
                    if (ability != null && !ability.IsDestroyed) Updater.DestroyFix(ability.gameObject);
                foreach (AbilityReadyIndicator icon in slime.AbilityReadyIndicators)
                    if (icon != null) Updater.DestroyFix(icon.gameObject);
                Updater.DestroyFix(slime.gameObject);
            }
        }
    }
}
