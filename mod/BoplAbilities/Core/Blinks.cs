using System.Reflection;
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
        private static ShootQuantum? gun;

        /// <summary>
        /// Makes something vanish exactly like a hit from the game's Blink Gun, by letting a Blink Gun do it:
        /// platforms shake first, players come back somewhere else, everything else comes back where it was.
        /// </summary>
        internal static void Vanish(PhysicsParent thing, int by)
        {
            // Its particles belong to the level, so every level needs a new one.
            if (gun == null) gun = MakeGun();
            RaycastInformation hit = RaycastInformation.Empty();
            hit.pp = thing;
            hit.layer = thing.fixTrans.gameObject.layer;
            hit.nearPos = hit.farPos = thing.fixTrans.position;
            hit.nearDist = hit.farDist = BoplFixedMath.Fix.Zero;
            bool fired = false;
            gun.BlinkObject(hit, hit.nearPos, Vec2.up, Vec2.up, ref fired, by);
        }

        /// <summary>Only the part of the Blink Gun that blinks, without a slime holding it.</summary>
        private static ShootQuantum MakeGun()
        {
            ShootQuantum like = GameAssets.Prefab<ShootQuantum>();
            var thing = new GameObject("Blinker");
            thing.SetActive(false);
            var copy = thing.AddComponent<ShootQuantum>();
            foreach (FieldInfo field in typeof(ShootQuantum).GetFields(BindingFlags.Public | BindingFlags.Instance)) field.SetValue(copy, field.GetValue(like));
            thing.SetActive(true);
            return copy;
        }

        private static void Postfix(GameObject victim)
        {
            if (victim != null) victim.GetComponent<IBlinkable>()?.OnBlinked();
        }
    }
}
