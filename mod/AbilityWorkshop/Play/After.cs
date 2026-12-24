using System.Collections.Generic;
using AbilityWorkshop.Shop;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>What happens to the slime because of its parts: Kick, Ghost and Float.</summary>
    internal sealed class After : MonoBehaviour
    {
        private const int FloatTicks = 120, KickTicks = 90;
        /// <summary>The slowest it goes down while floating. A normal slime falls several times as fast.</summary>
        private static readonly Fix FloatSpeed = (Fix)7L;
        /// <summary>The game ends invisibility after five seconds and fades you in during the last one.</summary>
        private static readonly Fix GameInvisible = (Fix)5L, Invisible = (Fix)2.25;
        /// <summary>The cooldown that marks an Invisibility which is still going on.</summary>
        private static readonly Fix StillGoingOn = (Fix)10000L;

        private static readonly List<After> all = new List<After>();

        private SlimeController slime = null!;
        private PlayerPhysics physics = null!;
        private PlayerBody body = null!;
        private int floating, kickFor;
        private Fitted? kicker;
        private Vec2 kick;

        /// <summary>The changed ability this slime is using right now.</summary>
        internal Fitted? Using;

        internal static void Clear() => all.Clear();

        internal static After Of(SlimeController slime)
        {
            if (slime.TryGetComponent(out After after)) return after;
            after = slime.gameObject.AddComponent<After>();
            after.slime = slime;
            after.physics = slime.GetComponent<PlayerPhysics>();
            after.body = slime.GetComponent<PlayerBody>();
            all.Add(after);
            return after;
        }

        internal void Used(Fitted fitted, Player player)
        {
            if (fitted.Has(Part.Float)) floating = FloatTicks;
            if (fitted.Has(Part.Ghost) && !player.isInvisible)
            {
                player.isInvisible = true;
                player.timeSpentInvisible = GameInvisible - Invisible;
                player.timeSinceEnteredAbility = Fix.Zero;
            }
        }

        /// <summary>
        /// Throws the slime away on the next tick. Some abilities are over the moment they fire, others keep the slime a
        /// little longer. It gets thrown while it's still in there if it can move, and once it's out if it can't.
        /// </summary>
        internal void Throw(Fitted from, Vec2 speed)
        {
            kicker = from;
            kick = speed;
            kickFor = KickTicks;
        }

        internal static void Tick()
        {
            foreach (After after in all)
            {
                if (after == null || after.slime.IsDestroyed) continue;
                if (after.kickFor > 0) after.Kick();
                if (after.floating > 0) after.Fall();
            }
        }

        private void Kick()
        {
            kickFor--;
            if (gameObject.activeSelf) Kick(physics, body);
            // A mine and a missile hold the slime still until they are gone, so those have to be over first.
            else if (kicker != null && !kicker.TryGetComponent(out ThrowItem _) && !kicker.TryGetComponent(out SparkShot _) && kicker.TryGetComponent(out PlayerPhysics theirs) && kicker.TryGetComponent(out PlayerBody moving)) Kick(theirs, moving);
        }

        private void Kick(PlayerPhysics how, PlayerBody who)
        {
            if (how.IsGrounded()) how.UnGround(nullRotation: true, playSoundEffect: false);
            who.externalVelocity += kick;
            kickFor = 0;
        }

        private void Fall()
        {
            if (GameTime.IsTimeStoppedFor(slime.GetPlayerId())) return;
            floating--;
            if (!gameObject.activeSelf || physics.IsGrounded()) return;
            if (body.selfImposedVelocity.y < -FloatSpeed) body.selfImposedVelocity = new Vec2(body.selfImposedVelocity.x, -FloatSpeed);
        }

        /// <summary>The game thinks every invisibility comes from the ability of that name and starts its cooldown over. Ghost isn't one.</summary>
        [HarmonyPatch(typeof(SlimeController), "invisibiltyEnded")]
        internal static class OnlyTheRealOne
        {
            private static bool Prefix(SlimeController __instance)
            {
                foreach (AbilityMonoBehaviour ability in __instance.abilities)
                    if (ability != null && !ability.IsDestroyed && ability.IsInstant() && ability.GetCooldown() == StillGoingOn) return true;
                return false;
            }
        }
    }
}
