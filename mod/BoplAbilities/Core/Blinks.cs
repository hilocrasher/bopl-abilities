using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>An ability that wants to know when the Blink Gun makes its player vanish.</summary>
    internal interface IBlinkable
    {
        void OnBlinked();
    }

    /// <summary>
    /// The game switches a blinked player off and later on again, without ending their ability. This
    /// tells our abilities about it, so the ones that should turn back can do so when they reappear.
    /// </summary>
    [HarmonyPatch(typeof(QuantumTunnel), nameof(QuantumTunnel.Init), typeof(GameObject), typeof(BoplFixedMath.Fix), typeof(Material), typeof(bool))]
    internal static class Blinks
    {
        private static void Postfix(GameObject victim)
        {
            if (victim != null) victim.GetComponent<IBlinkable>()?.OnBlinked();
        }
    }
}
