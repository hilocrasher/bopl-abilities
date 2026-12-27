using System;
using System.Linq;
using BoplAbilities.Abilities;
using BoplAbilities.Abilities.Extras;
using BoplAbilities.Abilities.Military;
using BoplAbilities.Abilities.More;
using BoplAbilities.Abilities.Stark;
using BoplAbilities.Stones;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// Adds our abilities to the end of the game's shared ability list. Every menu, the Random ability,
    /// Revive and online matches read that same list. Abilities travel online as a position in it, so
    /// the order here must never depend on anything local.
    /// </summary>
    [HarmonyPatch(typeof(SteamManager), "Awake")]
    internal static class AbilityRegistry
    {
        /// <summary>In list order. Only ever add to the end.</summary>
        private static readonly (string name, Func<GameObject> create)[] All =
        {
            (Repulsor.Name, Repulsor.CreateTemplate),
            (Shield.Name, Shield.CreateTemplate),
            (Batons.Name, Batons.CreateTemplate),
            (HawkeyeBow.Name, HawkeyeBow.CreateTemplate),
            (Mjolnir.Name, Mjolnir.CreateTemplate),
            (Hulk.Name, Hulk.CreateTemplate),
            // Extras. To drop one for good, delete its line here. To switch it off, use the settings.
            (WebShot.Name, WebShot.CreateTemplate),
            (SlingRing.Name, SlingRing.CreateTemplate),
            (SwapShot.Name, SwapShot.CreateTemplate),
            (Rewind.Name, Rewind.CreateTemplate),
            (Decoy.Name, Decoy.CreateTemplate),
            (Sentry.Name, Sentry.CreateTemplate),
            (AntSwarm.Name, AntSwarm.CreateTemplate),
            (ForceDome.Name, ForceDome.CreateTemplate),
            (Payback.Name, Payback.CreateTemplate),
            (StormCloud.Name, StormCloud.CreateTemplate),
            (SkyBeam.Name, SkyBeam.CreateTemplate),
            (Phase.Name, Phase.CreateTemplate),
            (UpsideDown.Name, UpsideDown.CreateTemplate),
            (RocketRain.Name, RocketRain.CreateTemplate),
            (ChargedCard.Name, ChargedCard.CreateTemplate),
            (SuitUp.Name, SuitUp.CreateTemplate),
            (RocketBoots.Name, RocketBoots.CreateTemplate),
            (SmartMissiles.Name, SmartMissiles.CreateTemplate),
            (RocketFist.Name, RocketFist.CreateTemplate),
            (Unibeam.Name, Unibeam.CreateTemplate),
            (WristLaser.Name, WristLaser.CreateTemplate),
            (NanoBlade.Name, NanoBlade.CreateTemplate),
            (NanoWall.Name, NanoWall.CreateTemplate),
            (ArcReactor.Name, ArcReactor.CreateTemplate),
            (EMP.Name, EMP.CreateTemplate),
            (Tank.Name, Tank.CreateTemplate),
            (StickyCharge.Name, StickyCharge.CreateTemplate),
            (Sniper.Name, Sniper.CreateTemplate),
            (Airstrike.Name, Airstrike.CreateTemplate),
            (Shotgun.Name, Shotgun.CreateTemplate),
            (Flamethrower.Name, Flamethrower.CreateTemplate),
            (Mortar.Name, Mortar.CreateTemplate),
            (Tripwire.Name, Tripwire.CreateTemplate),
            (SupplyDrop.Name, SupplyDrop.CreateTemplate),
            (Flashbang.Name, Flashbang.CreateTemplate),
        };

        private static Transform? shelf;
        private static bool added;

        /// <summary>Everything with an on/off switch in the settings.</summary>
        internal static System.Collections.Generic.IEnumerable<string> Switches => All.Select(a => a.name).Append(StoneRound.Name);

        internal static bool IsOurs(string name) => All.Any(a => string.Equals(a.name, name, StringComparison.OrdinalIgnoreCase));

        /// <summary>An inactive, permanent parent. Templates under it exist without ever waking up.</summary>
        internal static Transform Shelf
        {
            get
            {
                if (shelf == null)
                {
                    var holder = new GameObject("BoplAbilities templates");
                    holder.SetActive(false);
                    UnityEngine.Object.DontDestroyOnLoad(holder);
                    shelf = holder.transform;
                }
                return shelf;
            }
        }

        private static void Postfix()
        {
            var list = SteamManager.instance.abilityIcons;
            if (added) return;
            added = true;
            try
            {
                Artwork.Load(list.sprites[2].sprite);
                foreach (var (name, create) in All)
                    if (Tuning.IsOn(name)) Add(list, name, create());
                Plugin.Log.LogInfo($"Abilities added. The list now has {list.sprites.Count} entries.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Could not add the abilities. The game carries on without them.\n{e}");
            }
        }

        private static void Add(NamedSpriteList list, string name, GameObject template) =>
            list.sprites.Add(new NamedSprite(name, Artwork.Icon(name), template, isOffensiveAbility: true));
    }

    /// <summary>The game looks ability names up in its translations. Ours aren't there, so show them as they are.</summary>
    [HarmonyPatch(typeof(LocalizationTable), nameof(LocalizationTable.GetText))]
    internal static class AbilityNames
    {
        private static bool Prefix(string enText, ref string __result)
        {
            if (!AbilityRegistry.IsOurs(enText)) return true;
            __result = enText;
            return false;
        }
    }
}
