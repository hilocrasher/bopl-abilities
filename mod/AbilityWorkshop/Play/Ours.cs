using System;
using System.Reflection;
using AbilityWorkshop.Shop;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>
    /// The way to BoplAbilities, found by name, so this mod also works without it. An older version without this way in
    /// only means that some parts do nothing on its abilities, the same for everyone.
    /// </summary>
    internal static class Ours
    {
        private static Action<Component, Vec2, Vec2>? again;
        private static Action<Component, Fix>? hurry;
        private static FieldInfo? repeating;

        internal static void Install()
        {
            Type? way = AccessTools.TypeByName("BoplAbilities.Core.Encore");
            if (way == null) return;
            again = AccessTools.MethodDelegate<Action<Component, Vec2, Vec2>>(AccessTools.Method(way, "Again"));
            hurry = AccessTools.MethodDelegate<Action<Component, Fix>>(AccessTools.Method(way, "Hurry"));
            repeating = AccessTools.Field(way, "Repeating");
            AccessTools.Field(way, "WentOff").SetValue(null, (Action<Component, Vec2, Vec2>)WentOff);
        }

        /// <summary>Tells our bow to keep the arrow it just had.</summary>
        internal static void Repeating(bool now) => repeating?.SetValue(null, now);

        internal static void Hurry(GameObject copy, Fix times)
        {
            if (hurry == null) return;
            foreach (MonoUpdatable part in copy.GetComponents<MonoUpdatable>()) hurry(part, times);
        }

        private static void WentOff(Component ability, Vec2 at, Vec2 aim)
        {
            try
            {
                if (ability.TryGetComponent(out Fitted fitted)) Shots.Volley(fitted, at, aim, turned => again!(ability, at, turned));
            }
            catch (Exception e) { Plugin.Once("one of ours", e); }
        }
    }
}
