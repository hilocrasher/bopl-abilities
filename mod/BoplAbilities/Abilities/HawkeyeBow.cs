using System.Collections.Generic;
using BoplAbilities.Core;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    internal enum Tip { Explosive, Fire, Gravity }

    /// <summary>
    /// The game's own bow with three trick arrows that take turns. Which one is next is part of the match,
    /// so it only ever changes when a shot is fired, never because of anything on screen.
    /// </summary>
    internal sealed class HawkeyeBow : MonoBehaviour
    {
        internal const string Name = "Hawkeye's Bow";
        /// <summary>Like the game's smoke grenades: the oldest clouds go first when there are too many.</summary>
        private const int MostClouds = 40;

        private static readonly BoplBody[] Arrows = new BoplBody[3];
        private readonly List<FlammableSmoke> clouds = new List<FlammableSmoke>();
        private int shots;
        private Tip last;

        /// <summary>The bow that is firing right now. New arrows read it as they come to life.</summary>
        internal static HawkeyeBow? Firing { get; private set; }

        internal Tip Next { get; private set; }
        /// <summary>Different for every shot in a match, the same on every computer, and never 0.</summary>
        internal int ShotNumber => GetComponent<Ability>().GetPlayerId() * 10000 + shots + 1;

        internal static GameObject CreateTemplate()
        {
            GameObject template = Instantiate(GameAssets.Ability("Bow").associatedGameObject, AbilityRegistry.Shelf);
            template.name = Name;
            template.GetComponent<Ability>().Cooldown = Tuning.Bow.Cooldown;
            template.AddComponent<HawkeyeBow>();
            BowView.AddTo(template);
            BoplBody arrow = AccessTools.FieldRefAccess<BowTransform, BoplBody>("Arrow")(template.GetComponent<BowTransform>());
            for (int i = 0; i < Arrows.Length; i++) Arrows[i] = TrickArrow.CreateTemplate(arrow, (Tip)i);
            return template;
        }

        internal static Sprite? IconFor(Tip tip) => tip == Tip.Fire ? Artwork.Icon("bow_fire") : tip == Tip.Gravity ? Artwork.Icon("bow_gravity") : null;

        internal void Remember(FlammableSmoke cloud)
        {
            clouds.Add(cloud);
            if (clouds.Count <= MostClouds) return;
            if (clouds[0] != null && !clouds[0].IsDestroyed) Updater.DestroyFix(clouds[0].gameObject);
            clouds.RemoveAt(0);
        }

        private void NextArrow()
        {
            shots++;
            Next = (Tip)(((int)Next + 1) % Arrows.Length);
            PlayerInfo info = GetComponent<Ability>().GetPlayerInfo();
            NextIcon.Show(info.slimeController, info.AbilityButtonUsedIndex012, IconFor(Next));
        }

        [HarmonyPatch(typeof(BowTransform), "Shoot")]
        internal static class Shots
        {
            private static void Prefix(BowTransform __instance, ref BoplBody ___Arrow)
            {
                Firing = __instance.GetComponent<HawkeyeBow>();
                if (Firing == null) return;
                if (!Encore.Repeating) Firing.last = Firing.Next;
                ___Arrow = Arrows[(int)Firing.last];
            }

            private static void Postfix(BowTransform __instance)
            {
                Firing = null;
                if (!Encore.Repeating && __instance.TryGetComponent(out HawkeyeBow bow)) bow.NextArrow();
            }
        }
    }
}
