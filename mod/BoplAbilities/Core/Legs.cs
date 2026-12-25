using BoplAbilities.Abilities.Extras;
using BoplAbilities.Abilities.More;
using BoplAbilities.Stones;
using BoplFixedMath;
using HarmonyLib;

namespace BoplAbilities.Core
{
    /// <summary>
    /// Makes slimes run, jump and fall differently because of a stone or a web. The game's own numbers are
    /// only changed while its own code runs, so nothing can be left behind on anybody.
    /// </summary>
    [HarmonyPatch(typeof(PlayerPhysics))]
    internal static class Legs
    {
        private static readonly AccessTools.FieldRef<PlayerPhysics, IPlayerIdHolder> Holder =
            AccessTools.FieldRefAccess<PlayerPhysics, IPlayerIdHolder>("playerIdHolder");

        private static bool InWeb(PlayerPhysics legs) => WebPatch.Holds(Holder(legs).GetPlayerId(), legs.GetPlayerBody().position);
        private static bool Has(PlayerPhysics legs, Stone stone) => StoneRound.Has(Holder(legs).GetPlayerId(), stone);

        [HarmonyPatch(nameof(PlayerPhysics.Move)), HarmonyPrefix]
        private static void BeforeRunning(PlayerPhysics __instance, out Fix __state)
        {
            __state = __instance.Speed;
            if (Has(__instance, Stone.Space)) __instance.Speed *= Tuning.Stones.RunFaster;
            if (InWeb(__instance)) __instance.Speed *= Tuning.WebShot.StickySpeed;
        }

        [HarmonyPatch(nameof(PlayerPhysics.Move)), HarmonyPostfix]
        private static void AfterRunning(PlayerPhysics __instance, Fix __state) => __instance.Speed = __state;

        [HarmonyPatch(nameof(PlayerPhysics.Jump)), HarmonyPrefix]
        private static void BeforeJumping(PlayerPhysics __instance, out Fix __state)
        {
            __state = __instance.jumpStrength;
            if (Has(__instance, Stone.Power)) __instance.jumpStrength *= Tuning.Stones.JumpHigher;
            if (InWeb(__instance)) __instance.jumpStrength *= Tuning.WebShot.StickyJump;
        }

        [HarmonyPatch(nameof(PlayerPhysics.Jump)), HarmonyPostfix]
        private static void AfterJumping(PlayerPhysics __instance, Fix __state) => __instance.jumpStrength = __state;

        [HarmonyPatch(nameof(PlayerPhysics.AddGravityFactor)), HarmonyPrefix]
        private static bool BeforeFalling(PlayerPhysics __instance, out Fix __state)
        {
            __state = __instance.gravity_modifier;
            if (Has(__instance, Stone.Reality)) __instance.gravity_modifier *= Tuning.Stones.FallSlower;
            PlayerBody body = __instance.GetPlayerBody();
            if (!FlipZone.Holds(Holder(__instance).GetPlayerId(), body.position)) return true;
            // The same as the game does, but upwards.
            Fix pull = __instance.gravity_accel * (Constants.isSpaceLevel ? __instance.gravity_modifier * (Fix)0.5 : __instance.gravity_modifier);
            body.selfImposedVelocity += Vec2.up * (pull - pull / __instance.gravity_maxFallSpeed * body.selfImposedVelocity.y);
            return false;
        }

        [HarmonyPatch(nameof(PlayerPhysics.AddGravityFactor)), HarmonyPostfix]
        private static void AfterFalling(PlayerPhysics __instance, Fix __state) => __instance.gravity_modifier = __state;
    }
}
