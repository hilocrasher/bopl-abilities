using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Arena
{
    /// <summary>
    /// A real second player with nobody holding the controller. It stands still, aims at the tester,
    /// and uses its ability on command.
    /// </summary>
    internal static class Dummy
    {
        private const int TapTicks = 30;
        private static readonly AccessTools.FieldRef<CastSpell, Fix> CastTime = AccessTools.FieldRefAccess<CastSpell, Fix>("castTime");
        private static Player? player;
        private static int pressTicks;

        internal static bool Holding;
        internal static Player? Player => player;

        internal static bool Is(Player other) => player != null && ReferenceEquals(player, other);

        internal static void JoinIfAlone()
        {
            List<Player> all = PlayerHandler.Get().PlayerList();
            Holding = false;
            pressTicks = 0;
            if (player != null && all.Contains(player)) return;
            player = null;
            if (all.Count != 1) return;

            Player me = all[0];
            NamedSprite ability = GameAssets.Ability("Rock");
            int slots = Settings.Get().NumberOfAbilities; // the game expects every player to fill them all
            player = new Player(me.Id + 1, me.Team == 0 ? 1 : 0)
            {
                IsLocalPlayer = false,
                UsesKeyboardAndMouse = true, // otherwise aiming would also make it walk
                Color = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors.Select(c => c.playerMaterial).First(c => c != me.Color),
                Abilities = Enumerable.Repeat(ability.associatedGameObject, slots).ToList(),
                AbilityIcons = Enumerable.Repeat(ability.sprite, slots).ToList(),
            };
            all.Add(player);
        }

        internal static void Leave()
        {
            if (player == null) return;
            PlayerHandler.Get().PlayerList().Remove(player);
            player = null;
        }

        internal static void ChangeAbility(NamedSprite ability)
        {
            if (player == null) return;
            for (int i = 0; i < player.Abilities.Count; i++)
            {
                player.Abilities[i] = ability.associatedGameObject;
                player.AbilityIcons[i] = ability.sprite;
            }
            Slimes.RespawnInPlace(player);
        }

        /// <summary>Presses the button for as long as the ability needs. Spells like Time stop fizzle if let go early.</summary>
        internal static void UseAbility()
        {
            CastSpell? spell = player?.Abilities[0].GetComponent<CastSpell>();
            pressTicks = TapTicks + (spell == null ? 0 : (int)(CastTime(spell) * (Fix)60L));
        }

        internal static bool Friendly => player != null && TestArena.Me != null && player.Team == TestArena.Me.Team;

        internal static void SwitchTeam()
        {
            if (player == null || TestArena.Me == null) return;
            player.Team = Friendly ? (TestArena.Me.Team == 0 ? 1 : 0) : TestArena.Me.Team;
            Slimes.RespawnInPlace(player);
        }

        internal static void Tick()
        {
            Player? me = TestArena.Me;
            if (player == null || me == null) return;
            bool press = Holding || pressTicks > 0;
            if (pressTicks > 0) pressTicks--;
            byte aim = Player.InputProfile.JoyStickAngleByteFromVector(Vec2.NormalizedSafe(me.Position - player.Position));
            player.mouseWorldPos = (Vector2)me.Position;
            player.ForceSetInputProfile(false, false, false, press, false, false, aim, false, false, false, false);
        }
    }
}
