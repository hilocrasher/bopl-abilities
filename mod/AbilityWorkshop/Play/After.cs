using System.Collections.Generic;
using AbilityWorkshop.Shop;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>What happens to the slime because of its parts: everything on the shelves for moving and protecting.</summary>
    internal sealed class After : MonoBehaviour
    {
        private const int FloatTicks = 120, KickTicks = 90, RushTicks = 120, TinyTicks = 120, GuardTicks = 48, BoomTicks = 36;
        /// <summary>The slowest it goes down while floating. A normal slime falls several times as fast.</summary>
        private static readonly Fix FloatSpeed = (Fix)7L;
        /// <summary>The game ends invisibility after five seconds and fades you in during the last one.</summary>
        private static readonly Fix GameInvisible = (Fix)5L, Invisible = (Fix)2.25;
        /// <summary>The cooldown that marks an Invisibility which is still going on.</summary>
        private static readonly Fix StillGoingOn = (Fix)10000L;

        /// <summary>A jump is 45.</summary>
        private static readonly Fix HopSpeed = (Fix)60L, RushSpeed = (Fix)1.5, Sooner = (Fix)1.5, NoTime = (Fix)0.001, Forever = (Fix)1000L;
        private static readonly AccessTools.FieldRef<SlimeController, Fix[]> Timers = AccessTools.FieldRefAccess<SlimeController, Fix[]>("abilityCooldownTimers");

        private static readonly List<After> all = new List<After>();

        private SlimeController slime = null!;
        private PlayerPhysics physics = null!;
        private PlayerBody body = null!;
        private int floating, kickFor, rushing, guarded;
        private bool hop;
        private Fix walk, run;
        private Fitted? kicker;
        private Vec2 kick;

        /// <summary>The changed ability this slime is using right now.</summary>
        internal Fitted? Using;
        /// <summary>What the slime has turned into, if it's in an ability.</summary>
        internal Transform? Form;

        internal bool Guarded => guarded > 0;
        internal bool Rushing => rushing > 0;
        internal bool Tiny => Sizes.IsTiny(slime.GetPlayerId());
        internal SlimeController Slime => slime;
        /// <summary>Where it is right now, or nothing if it's gone.</summary>
        internal Transform? Seen => gameObject.activeSelf ? transform : Form != null && Form.gameObject.activeInHierarchy ? Form : null;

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
            int owner = player.Id;
            if (fitted.Has(Part.Float)) floating = FloatTicks;
            if (fitted.Has(Part.Hop)) hop = true;
            if (fitted.Has(Part.Rush)) StartRush();
            if (fitted.Has(Part.Guard)) { guarded = GuardTicks; Glow.Around(this, Part.Guard, fitted.Build.Color); }
            if (fitted.Has(Part.Combo)) HelpOthers(fitted);
            if (fitted.Has(Part.Shock)) Blasts.Gust(body.position, player.Scale, owner);
            if (fitted.Has(Part.Boom)) Blasts.Add(fitted, body.position, player.Scale, owner, BoomTicks);
            if (fitted.Has(Part.Tiny)) { Sizes.Shrink(player, TinyTicks); Glow.Around(this, Part.Tiny, fitted.Build.Color); }
            if (fitted.Has(Part.Rush)) Glow.Around(this, Part.Rush, fitted.Build.Color);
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
                if (after.hop) after.Up();
                if (after.rushing > 0) after.Run();
                if (after.guarded > 0 && !GameTime.IsTimeStoppedFor(after.slime.GetPlayerId())) after.guarded--;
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

        /// <summary>Like a jump, only higher, and it also works in the middle of a fall.</summary>
        private void Up()
        {
            if (!gameObject.activeSelf) return;
            hop = false;
            if (physics.IsGrounded()) physics.UnGround(nullRotation: true, playSoundEffect: false);
            body.selfImposedVelocity = new Vec2(body.selfImposedVelocity.x, HopSpeed);
            AudioManager.Get()?.Play("slimeJump" + slime.GetPlayerId());
        }

        private void StartRush()
        {
            if (rushing == 0) { walk = physics.Speed; run = physics.Speed = walk * RushSpeed; }
            rushing = RushTicks;
        }

        private void Run()
        {
            if (GameTime.IsTimeStoppedFor(slime.GetPlayerId()) || --rushing > 0) return;
            physics.Speed = physics.Speed == run ? walk : physics.Speed / RushSpeed;
        }

        /// <summary>The others get ready a little sooner. Never at once, so the game notices it in its own way.</summary>
        private void HelpOthers(Fitted fitted)
        {
            Fix[] timers = Timers(slime);
            for (int i = 0; i < timers.Length && i < slime.abilities.Count; i++)
            {
                AbilityMonoBehaviour other = slime.abilities[i];
                if (other == null || other.IsDestroyed || other.gameObject == fitted.gameObject) continue;
                Fix needs = other.GetCooldown();
                if (timers[i] < needs && needs < Forever) timers[i] = Fix.Max(timers[i], Fix.Min(timers[i] + Sooner, needs - NoTime));
            }
        }

        /// <summary>The slime of this body, or of the ability it has turned into.</summary>
        private static SlimeController? SlimeOf(Component body) =>
            body.TryGetComponent(out SlimeController slime) ? slime : body.TryGetComponent(out AbilityMonoBehaviour form) ? form.GetSlimeController() : null;

        /// <summary>Whatever would kill a guarded slime doesn't. The water and holes don't ask.</summary>
        [HarmonyPatch(typeof(PlayerCollision), nameof(PlayerCollision.killPlayer))]
        internal static class Saved
        {
            private static bool Prefix(PlayerCollision __instance, bool ignoreInvulnerability, ref bool __result)
            {
                if (ignoreInvulnerability || SlimeOf(__instance) is not { } slime || !slime.TryGetComponent(out After after) || !after.Guarded) return true;
                __result = false;
                return false;
            }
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
