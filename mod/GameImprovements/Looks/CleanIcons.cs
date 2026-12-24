using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Looks
{
    /// <summary>The icons above a slime are drawn without any smoothing, which leaves them jagged. This turns it on.</summary>
    [HarmonyPatch(typeof(AbilityReadyIndicator), nameof(AbilityReadyIndicator.SetSprite))]
    internal static class CleanIcons
    {
        private static void Prefix(Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D sheet = sprite.texture;
            if (sheet == null || sheet.filterMode == FilterMode.Trilinear) return;
            sheet.filterMode = FilterMode.Trilinear;
            sheet.mipMapBias = 0f;
        }
    }
}
