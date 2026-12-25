using System;
using System.Collections.Generic;
using AbilityWorkshop.Shop;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>
    /// Twin, Echo, Seeker and Kick. Every ability that shoots does it in one method of the game. Right after that method has
    /// run, these patches run it once more, turned a little (Twin) or a second later from the same place (Echo).
    /// </summary>
    internal static class Shots
    {
        private const int EchoTicks = 60;
        /// <summary>How far the second one of a pair is turned, about 8 degrees.</summary>
        private static readonly Fix Along = (Fix)0.9903, Across = (Fix)0.1392;
        private static readonly Fix KickBack = (Fix)38L, KickUp = (Fix)12L;

        /// <summary>What was made in this tick.</summary>
        internal static readonly AccessTools.FieldRef<List<MonoUpdatable>> Newest =
            AccessTools.StaticFieldRefAccess<List<MonoUpdatable>>(AccessTools.Field(typeof(Updater), "toBeAddedUpdatables"));

        /// <summary>True while a second shot goes off, which must not set off more of them.</summary>
        private static bool again;

        /// <summary>Called right after a shot. <paramref name="shoot"/> fires one more from the same place in the direction it gets.</summary>
        /// <param name="up">Mines and missiles leave a platform straight up. The kick goes against where the player points instead.</param>
        internal static void Volley(Fitted fitted, Vec2 at, Vec2 aim, Action<Vec2> shoot, bool up = false)
        {
            bool twin = fitted.Has(Part.Twin), seek = fitted.Has(Part.Seeker);
            if (twin) Again(shoot, Turned(aim));
            if (seek) Seekers.Follow(fitted);
            if (fitted.Has(Part.Echo))
                Echoes.Add(fitted, at, EchoTicks, () =>
                {
                    Again(shoot, aim);
                    if (twin) Again(shoot, Turned(aim));
                    if (seek) Seekers.Follow(fitted);
                });
            if (fitted.Has(Part.Kick) && fitted.Slime != null) After.Of(fitted.Slime).Throw(fitted, -(up ? Pointing(fitted.Slime) : aim) * KickBack + Vec2.up * KickUp);
        }

        private static Vec2 Pointing(SlimeController slime)
        {
            Vec2 aim = PlayerHandler.Get().GetPlayer(slime.GetPlayerId()).AimVector();
            return Vec2.SqrMagnitude(aim) > (Fix)0.01 ? Vec2.NormalizedSafe(aim) : slime.GetComponentInChildren<FlippingTransform>().facingRight() ? Vec2.right : Vec2.left;
        }

        private static void Again(Action<Vec2> shoot, Vec2 aim)
        {
            again = true;
            Ours.Repeating(true);
            try { shoot(aim); }
            finally { again = false; Ours.Repeating(false); }
        }

        /// <summary>The second one of a pair always flies a little higher.</summary>
        private static Vec2 Turned(Vec2 aim) => Vec2.ComplexMul(aim, new Vec2(Along, aim.x >= Fix.Zero ? Across : -Across));

        /// <summary>The changed ability that just fired, or null if it's a normal one or a second shot.</summary>
        private static Fitted? Just(Component ability) => !again && ability.TryGetComponent(out Fitted fitted) ? fitted : null;

        /// <summary>What the game created last in this tick.</summary>
        private static T? Last<T>() where T : Component
        {
            List<MonoUpdatable> made = Newest();
            for (int i = made.Count - 1; i >= 0; i--)
                if (made[i] != null && !made[i].IsDestroyed && made[i].TryGetComponent(out T one)) return one;
            return null;
        }

        private static void Try(string what, Action act)
        {
            try { act(); }
            catch (Exception e) { Plugin.Once(what, e); }
        }

        // ---- Bow, Hawkeye's Bow

        [HarmonyPatch(typeof(BowTransform), "Shoot")]
        internal static class Bows
        {
            private static readonly Action<BowTransform, Vec2> Shoot = AccessTools.MethodDelegate<Action<BowTransform, Vec2>>(AccessTools.Method(typeof(BowTransform), "Shoot"));
            private static readonly AccessTools.FieldRef<BowTransform, int> Pull = AccessTools.FieldRefAccess<BowTransform, int>("loadingFrame");
            private static readonly AccessTools.FieldRef<BowTransform, bool> Done = AccessTools.FieldRefAccess<BowTransform, bool>("hasFired");
            private static readonly AccessTools.FieldRef<BowTransform, PlayerBody> Body = AccessTools.FieldRefAccess<BowTransform, PlayerBody>("body");

            private static void Postfix(BowTransform __instance, Vec2 dir)
            {
                if (Just(__instance) is not { } fitted) return;
                Try("bow", () =>
                {
                    PlayerBody body = Body(__instance);
                    Vec2 at = body.position, moving = body.selfImposedVelocity;
                    int pull = Pull(__instance);
                    Volley(fitted, at, dir, aim => From(__instance, body, at, moving, pull, aim));
                });
            }

            /// <summary>Shoots as if the player still stood there with the bow drawn, and leaves everything as it was.</summary>
            private static void From(BowTransform bow, PlayerBody body, Vec2 at, Vec2 moving, int pull, Vec2 aim)
            {
                Vec2 position = body.position, velocity = body.selfImposedVelocity;
                Fix rotation = body.rotation;
                int pulled = Pull(bow);
                bool done = Done(bow);
                body.position = at;
                body.up = aim;
                body.selfImposedVelocity = moving;
                Pull(bow) = pull;
                Shoot(bow, aim);
                body.position = position;
                body.rotation = rotation;
                body.selfImposedVelocity = velocity;
                Pull(bow) = pulled;
                Done(bow) = done;
            }
        }

        // ---- Growth ray, Shrink ray, Blink gun, Duplicator

        [HarmonyPatch(typeof(GunTransform), "Fire")]
        internal static class Guns
        {
            private static readonly Func<GunTransform, Vec2> Muzzle = AccessTools.MethodDelegate<Func<GunTransform, Vec2>>(AccessTools.Method(typeof(GunTransform), "CurrentFirePoint"));

            private static void Postfix(GunTransform __instance, Vec2 inputVector, IGun ___gun, PlayerInfo ___playerInfo)
            {
                if (Just(__instance) is not { } fitted) return;
                Try("gun", () =>
                {
                    Vec2 at = Muzzle(__instance);
                    int owner = ___playerInfo.playerId;
                    Volley(fitted, at, Vec2.NormalizedSafe(inputVector), aim =>
                    {
                        // Two of these guns switch themselves on while they look for something to hit.
                        bool on = __instance.gameObject.activeSelf, fired = false;
                        ___gun.Shoot(at, aim, ref fired, owner, false);
                        if (__instance.gameObject.activeSelf != on) __instance.gameObject.SetActive(on);
                    });
                });
            }
        }

        // ---- Grenade, Smoke

        [HarmonyPatch(typeof(ThrowItem2), "Fire")]
        internal static class Throws
        {
            private static void Prefix(Grenade ___grenade, out bool __state) => __state = ___grenade != null && !___grenade.hasBeenThrown;

            private static void Postfix(ThrowItem2 __instance, bool __state, Vec2 ___dir, BoplBody ___grenadeBody, PlayerInfo ___playerInfo, Fix ___FireInputTimeStamp)
            {
                if (!__state || Just(__instance) is not { } fitted) return;
                Try("throw", () =>
                {
                    Vec2 at = ___grenadeBody.position;
                    Fix scale = ___grenadeBody.Scale, rotation = ___grenadeBody.rotation;
                    Fix strength = Fix.Lerp(__instance.minThrowForce, __instance.maxThrowForce, Fix.Clamp01(___FireInputTimeStamp * __instance.ThrowForceGainSpeed));
                    int owner = ___playerInfo.playerId;
                    Volley(fitted, at, ___dir, aim =>
                    {
                        BoplBody thing = FixTransform.InstantiateFixed(__instance.ItemPrefab, at, rotation);
                        thing.GetComponent<Item>().OwnerId = owner;
                        var grenade = thing.GetComponent<Grenade>();
                        grenade.Initialize(__instance);
                        grenade.DetonatesOnOwner = false;
                        grenade.DelayedEnableHurtOwner(__instance.DisableGrenadeHitBoxTime * Fix.Max(scale, Fix.One));
                        grenade.hasBeenThrown = true;
                        thing.StartVelocity = aim * strength * scale * thing.InverseMass;
                        thing.Scale = scale;
                        thing.GetComponent<DPhysicsCircle>().ManualInit();
                        AudioManager.Get().Play("throwSmallItem");
                    });
                });
            }
        }

        // ---- Mine

        [HarmonyPatch(typeof(ThrowItem), "Fire")]
        internal static class Mines
        {
            private static void Postfix(ThrowItem __instance, PlayerInfo ___playerInfo)
            {
                if (Just(__instance) is not { } fitted) return;
                Try("mine", () =>
                {
                    Item? first = Last<Item>();
                    if (first == null) return;
                    var body = first.GetComponent<BoplBody>();
                    Vec2 at = body.position, thrown = body.StartVelocity;
                    Fix scale = body.Scale, speed = Vec2.Magnitude(thrown);
                    PlayerInfo info = ___playerInfo;
                    Volley(fitted, at, Vec2.NormalizedSafe(thrown), aim =>
                    {
                        BoplBody thing = FixTransform.InstantiateFixed(__instance.GrenadePrefab, at);
                        thing.GetComponent<Mine>()?.SetMaterial(info.playerMaterial);
                        thing.Scale = scale;
                        thing.StartVelocity = aim * speed;
                        thing.GetComponent<Item>().OwnerId = info.playerId;
                        AudioManager.Get().Play("throwSmallItem");
                    }, up: true);
                });
            }
        }

        // ---- Missile

        [HarmonyPatch(typeof(SparkShot), "Fire")]
        internal static class Missiles
        {
            private static readonly Fix SideBySide = (Fix)2.5, Clear = (Fix)3L;

            private static void Postfix(SparkShot __instance, BoplBody ___sparkBody, BoplBody ___SparkPrefab, PlayerInfo ___playerInfo)
            {
                if (Just(__instance) is not { } fitted) return;
                Try("missile", () =>
                {
                    Hurry(___sparkBody, fitted.Speed);
                    Vec2 at = ___sparkBody.position, thrown = ___sparkBody.StartVelocity;
                    Fix scale = ___sparkBody.Scale, speed = Vec2.Magnitude(thrown);
                    PlayerInfo info = ___playerInfo;
                    Vec2 ahead = Vec2.NormalizedSafe(thrown);
                    int fired = Updater.SimulationTicks;
                    Volley(fitted, at, ahead, aim =>
                    {
                        // Missiles blow up when they touch anything, so two of them start side by side and a later one starts clear of whoever still stands there.
                        Vec2 from = at;
                        if (aim != ahead) from += (Vec2.Dot(aim, new Vec2(-ahead.y, ahead.x)) > Fix.Zero ? new Vec2(-ahead.y, ahead.x) : new Vec2(ahead.y, -ahead.x)) * SideBySide * scale;
                        if (Updater.SimulationTicks != fired) from += ahead * Clear * scale;
                        BoplBody thing = FixTransform.InstantiateFixed(___SparkPrefab, from);
                        thing.up = aim;
                        thing.Scale = scale;
                        thing.StartVelocity = aim * speed;
                        thing.GetComponent<SpriteRenderer>().material = info.playerMaterial;
                        thing.GetComponent<Item>().OwnerId = info.playerId;
                        Hurry(thing, fitted.Speed);
                        AudioManager.Get().Play("transform1");
                    }, up: true);
                });
            }

            private static void Hurry(BoplBody thing, Fix times)
            {
                if (times == Fix.One) return;
                var missile = thing.GetComponent<Missile>();
                Fitted.Times(missile, "minimumForwardsSpeed", times);
                Fitted.Times(missile, "accel", times);
            }
        }

        // ---- Black hole: its size is its mass

        [HarmonyPatch(typeof(BlackHoleClap), "FireCommon")]
        internal static class Holes
        {
            private static void Postfix(BlackHoleClap __instance, PlayerBody ___body)
            {
                if (Just(__instance) is not { } fitted) return;
                Try("black hole", () =>
                {
                    BlackHole? hole = Last<BlackHole>();
                    if (hole != null && fitted.Size != Fix.One) hole.SetMass(hole.GetMass() * fitted.Size);
                    Volley(fitted, ___body.position, ___body.right * (__instance.transform.localScale.x < 0f ? -Fix.One : Fix.One), _ => { });
                });
            }
        }

        // ---- Gust

        [HarmonyPatch(typeof(QuickSpell), "Cast")]
        internal static class Gusts
        {
            private static void Postfix(QuickSpell __instance, GameObject ___spell, PlayerInfo ___playerInfo, ParticleSystem ___ParticleCastPrefab, string ___AudioToPlayOnCast)
            {
                if (___spell == null || Just(__instance) is not { } fitted || __instance.GetComponent<Revive>() != null) return;
                Try("gust", () =>
                {
                    Shockwave? first = Last<Shockwave>();
                    if (first == null) return;
                    Vec2 at = first.GetComponent<FixTransform>().position;
                    int owner = ___playerInfo.playerId;
                    Fix scale = PlayerHandler.Get().GetPlayer(owner).Scale;
                    Volley(fitted, at, Vec2.up, _ =>
                    {
                        GameObject wave = FixTransform.InstantiateFixed(___spell, at);
                        wave.GetComponent<IPlayerIdHolder>()?.SetPlayerId(owner);
                        if (wave.GetComponent<IPhysicsCollider>() is { } body) body.Scale = scale;
                        wave.GetComponent<Shockwave>().SetScale(scale);
                        ParticleSystem dust = UnityEngine.Object.Instantiate(___ParticleCastPrefab, (Vector3)at, Quaternion.identity);
                        dust.transform.localScale = ___ParticleCastPrefab.transform.localScale * (float)scale;
                        if (!string.IsNullOrEmpty(___AudioToPlayOnCast)) AudioManager.Get().Play(___AudioToPlayOnCast);
                    });
                });
            }
        }

        // ---- Throw: only the kick, because Twin and Echo don't fit it

        [HarmonyPatch(typeof(MachoThrow2), "Fire")]
        internal static class Boulders
        {
            private static void Postfix(MachoThrow2 __instance, PlayerBody ___body, Player ___player)
            {
                if (Just(__instance) is not { } fitted || !fitted.Has(Part.Kick)) return;
                Vec2 aim = Vec2.NormalizedSafe(___player.AimVector());
                if (aim == Vec2.zero) aim = ___body.right * (__instance.transform.localScale.x < 0f ? -Fix.One : Fix.One);
                Volley(fitted, ___body.position, aim, _ => { });
            }
        }
    }
}
