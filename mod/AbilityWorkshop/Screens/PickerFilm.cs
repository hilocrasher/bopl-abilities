using System;
using System.Linq;
using AbilityWorkshop.Shop;
using UnityEngine;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// The same little films in the ability screen of BoplAbilities, for whatever is marked there. That mod has an empty
    /// place for it, and neither needs the other.
    /// </summary>
    internal static class PickerFilm
    {
        internal const float Wide = 772f, High = 356f;

        internal static void Offer() =>
            Type.GetType("BoplAbilities.Core.Picker, BoplAbilities")?.GetField("Film", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.SetValue(null, (Func<RectTransform, AbilityGrid, string, Action?>)Show);

        /// <summary>Puts the film there and gives back what has to happen every frame. Nothing if there's no film.</summary>
        private static Action? Show(RectTransform place, AbilityGrid grid, string ability)
        {
            if (!Fits.Abilities.Contains(ability)) return null;
            SelectColor? colors = grid.csb.GetComponentInChildren<SelectColor>(true);
            if (colors == null) return null;
            int mine = Mathf.Clamp(colors.selectedIndex, 0, colors.playerColors.Length - 1);
            var film = new Preview { Edge = grid.borderImage.color };
            Sprite icon = grid.abilityIcons.sprites.First(s => s.name == ability).sprite;
            film.Paint(place, 0f, 0f, Wide, High, colors.playerColors[mine].playerMaterial, colors.playerColors[(mine + colors.playerColors.Length / 2) % colors.playerColors.Length].playerMaterial,
                new Build(ability, Array.Empty<Part>()), icon, Array.Empty<Sprite>());
            return film.Tick;
        }
    }
}
