using System.Reflection;
using AbilityWorkshop.Shop;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>
    /// Sits on one player's own copy of an ability for one round and says which parts are on it. The game makes a new
    /// copy for every round and every player, so changing the numbers of a copy never touches anybody else's.
    /// </summary>
    internal sealed class Fitted : MonoBehaviour
    {
        internal Build Build { get; private set; } = null!;
        internal Fix Cooldown { get; private set; } = Fix.One;
        internal Fix Size { get; private set; } = Fix.One;
        internal Fix Speed { get; private set; } = Fix.One;

        /// <summary>Whoever used it last.</summary>
        internal SlimeController? Slime;

        internal bool Has(Part part) => Build.Has(part);

        internal static void Put(AbilityMonoBehaviour? copy, Build? build)
        {
            if (copy == null || build == null || build.Plain) return;
            var fitted = copy.gameObject.AddComponent<Fitted>();
            fitted.Build = build;
            foreach (Part part in build.Parts)
            {
                PartInfo info = PartInfo.Of(part);
                fitted.Cooldown *= info.Cooldown;
                fitted.Size *= info.Size;
                fitted.Speed *= info.Speed;
            }
            fitted.ChangeNumbers();
        }

        private void ChangeNumbers()
        {
            if (Cooldown != Fix.One)
            {
                Times<Ability>("Cooldown", Cooldown);
                Times<InstantAbility>("cooldown", Cooldown);
                // These three set the cooldown themselves, from numbers of their own.
                Times<ShootQuantum>("baseCD", Cooldown);
                Times<ShootQuantum>("onPlayerHitCD", Cooldown);
                Times<HookshotInstant>("cooldown", Cooldown);
                Times<Invisibility>("cooldown", Cooldown);
            }
            // The size of a dash is how far it goes. Everything else grows with the player, see Sizes.
            if (Size != Fix.One) Times<Dash>("dashLength", Size);
            if (Speed == Fix.One) return;
            Times<BowTransform>("ArrowSpeed", Speed);
            Times<ThrowItem2>("minThrowForce", Speed);
            Times<ThrowItem2>("maxThrowForce", Speed);
            Times<ThrowItem>("throwStrength", Speed);
            Times<ThrowItem>("minThrowStrength", Speed);
            Times<ThrowItem>("airealThrowStrength", Speed);
            Times<SparkShot>("projectileStartSpeed", Speed);
            Times<MachoThrow2>("throwSpeed", Speed);
            Times<MachoThrow2>("quickThrowStr", Speed);
            Times<MachoThrow2>("quickThrowChargeScaling", Speed);
            Times<Roll>("MaxSpeed", Speed);
            Times<Roll>("MinSpeed", Speed);
            Times<Drill>("minUndergroundSpeed", Speed);
            Times<Drill>("EnterGroundSpeedMultiplier", Speed);
            Ours.Hurry(gameObject, Speed);
        }

        private void Times<T>(string field, Fix by) where T : Component
        {
            if (TryGetComponent(out T part)) Times(part, field, by);
        }

        internal static void Times(Component on, string field, Fix by)
        {
            FieldInfo found = AccessTools.Field(on.GetType(), field);
            if (found == null) { Plugin.Log.LogError($"{on.GetType().Name} has no {field}"); return; }
            found.SetValue(on, (Fix)found.GetValue(on) * by);
        }
    }
}
