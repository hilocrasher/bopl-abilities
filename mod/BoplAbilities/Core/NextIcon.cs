using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// Shows another picture on an ability's icon above the slime, for example the arrow that comes next.
    /// The game resets those icons on every tick, so this steps in there. The icon the game itself
    /// remembers stays the same, because Revive looks abilities up by it.
    /// </summary>
    internal sealed class NextIcon : MonoBehaviour
    {
        private Sprite? picture;

        internal static void Show(SlimeController slime, int slot, Sprite? picture)
        {
            if (slime == null || slime.IsDestroyed || slot >= slime.AbilityReadyIndicators.Length) return;
            AbilityReadyIndicator icon = slime.AbilityReadyIndicators[slot];
            if (icon == null) return;
            if (!icon.TryGetComponent(out NextIcon next)) next = icon.gameObject.AddComponent<NextIcon>();
            next.picture = picture;
        }

        [HarmonyPatch(typeof(AbilityReadyIndicator), nameof(AbilityReadyIndicator.UpdateOverriden))]
        internal static class KeepShowing
        {
            private static void Prefix(AbilityReadyIndicator __instance, ref Sprite overrideSprite, ref bool shouldOverride)
            {
                if (shouldOverride || !__instance.TryGetComponent(out NextIcon next) || next.picture == null) return;
                overrideSprite = next.picture;
                shouldOverride = true;
            }
        }
    }
}
