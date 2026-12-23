using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// The game's ability picker is full at 3 columns of 10. With our abilities it gets a fourth
    /// column, centred in the panel, so everything fits inside it.
    /// </summary>
    [HarmonyPatch(typeof(AbilityGrid), "Awake")]
    internal static class PickerLayout
    {
        private const int GameColumns = 3, GameRows = 10, Columns = 4;

        private static void Prefix(AbilityGrid __instance)
        {
            if (__instance.columns == GameColumns && __instance.abilityIcons.sprites.Count - 1 > GameColumns * GameRows)
                __instance.columns = Columns;
        }

        private static void Postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid, float ___entrySize, int ___rows)
        {
            if (__instance.columns != Columns) return;
            float was = ___entrySize * Mathf.Sqrt((float)Columns * ___rows / (GameColumns * GameRows));
            RectTransform panel = __instance.borderImage.rectTransform;
            float centre = panel.localPosition.x + panel.rect.center.x;
            float left = ___grid[0].rectTrans.localPosition.x;
            var shift = new Vector2(
                centre - left - (Columns - 1) * ___entrySize / 2f,
                -((GameRows - 1) * was - (___rows - 1) * ___entrySize) / 2f);
            foreach (AbilityGridEntry entry in ___grid) entry.rectTrans.anchoredPosition += shift;
        }
    }
}
