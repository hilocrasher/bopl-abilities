using System;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Abilities.Extras;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BoplAbilities.Arena
{
    /// <summary>Places the game's own objects, owned by the dummy so they count as an enemy's.</summary>
    internal static class Spawner
    {
        private static readonly Fix ArrowSpeed = (Fix)55L, MissileSpeed = (Fix)15L;
        private static SimpleSparkNode? lastCoil;

        internal static readonly (string name, Action<Vec2> place)[] Things =
        {
            ("Smoke", at => Item(Make(GameAssets.Prefab<FlammableSmoke>(), at))),
            ("Grenade", Grenade),
            ("Mine", at => Item(Make(GameAssets.Prefab<Mine>(), at))),
            ("Missile", Missile),
            ("Arrow", Arrow),
            ("Black hole", at => Make(GameAssets.Prefab<BlackHole>("BlackHole2"), at)),
            ("White hole", at => { BlackHole hole = Make(GameAssets.Prefab<BlackHole>("BlackHole2"), at); hole.SetMass(-hole.startingMass); }),
            ("Tesla coil", Coil),
            ("Boulder", Boulder),
            ("Spike", Spike),
            ("Engine", Engine),
        };

        private static int Owner => Dummy.Player?.Id ?? Constants.ENVIRONMENTAL_PLAYER_ID;

        internal static void Place(string name, Vec2 at) => Things.First(t => t.name == name).place(at);

        /// <summary>Removes every loose or planted object, but not slimes or platforms.</summary>
        internal static void ClearAll()
        {
            foreach (FixTransform thing in Object.FindObjectsOfType<FixTransform>())
            {
                if (thing.IsDestroyed) continue;
                GameObject go = thing.gameObject;
                if (go.GetComponent<Item>() || go.GetComponent<Projectile>() || go.GetComponent<BlackHole>() || go.GetComponent<SimpleSparkNode>()
                    || go.GetComponent<SpikeAttack>() || go.GetComponent<RocketEngine>() || go.GetComponent<DynamicAbilityPickup>()
                    || go.GetComponent<WebPatch>() || go.GetComponent<IPlaced>() != null) Updater.DestroyFix(go);
            }
            lastCoil = null;
        }

        private static T Make<T>(T prefab, Vec2 at) where T : MonoBehaviour => FixTransform.InstantiateFixed(prefab, at);

        private static Vec2 TowardMe(Vec2 from) =>
            TestArena.Me is { } me ? Vec2.NormalizedSafe(me.Position - from) : Vec2.right;

        private static void Item(Component thing) => thing.GetComponent<Item>().OwnerId = Owner;

        private static void Grenade(Vec2 at)
        {
            Grenade grenade = Make(GameAssets.Prefab<Grenade>("Grenade"), at);
            Item(grenade);
            grenade.hasBeenThrown = true;
            grenade.DetonatesOnOwner = true;
            grenade.GetComponent<DPhysicsCircle>().ManualInit();
        }

        private static void Missile(Vec2 at)
        {
            Missile missile = Make(GameAssets.Prefab<Missile>(), at);
            Item(missile);
            Vec2 way = TowardMe(at);
            missile.GetComponent<FixTransform>().up = way;
            missile.GetComponent<BoplBody>().StartVelocity = way * MissileSpeed;
            Paint(missile);
        }

        private static void Arrow(Vec2 at)
        {
            Arrow arrow = Make(GameAssets.Prefab<Arrow>("Arrow"), at);
            Vec2 way = TowardMe(at);
            arrow.GetComponent<Projectile>().SetPlayerId(Owner);
            arrow.GetComponent<FixTransform>().right = way;
            arrow.GetComponent<BoplBody>().StartVelocity = way * ArrowSpeed;
            Paint(arrow);
        }

        private static void Boulder(Vec2 at)
        {
            Boulder boulder = Make(GameAssets.Prefab<Boulder>(), at);
            boulder.GetComponent<StickyRoundedRectangle>().platformType = PlatformType.grass;
            boulder.GetComponent<SpriteRenderer>().sprite = Resources.FindObjectsOfTypeAll<NamedSpriteList>().First(l => l.name == "boulders").sprites[0].sprite;
            boulder.hitbox.ManualInit();
            boulder.Drop();
        }

        /// <summary>Two coils placed one after the other link up, like the real ability.</summary>
        private static void Coil(Vec2 at)
        {
            var ability = GameAssets.Prefab<PlaceSparkNode>();
            Fix lift = Private<Vec2>(ability, "plantOffset").y;
            StickyRoundedRectangle ground = Nearest(at);
            Vec2 spot = OnSurface(ground, at, lift, out Fix along, out Vec2 up);
            SimpleSparkNode coil = Plant(GameAssets.Prefab<SimpleSparkNode>(), ground, spot, up);
            bool linked = lastCoil != null && !lastCoil.IsDestroyed;
            coil.Initialize(Owner, linked ? lastCoil : null, lift, along, ground, Fix.One);
            lastCoil = linked ? null : coil;
        }

        private static void Engine(Vec2 at)
        {
            Fix lift = Private<Vec2>(GameAssets.Prefab<PlaceRocketEngine>(), "plantOffset").y;
            StickyRoundedRectangle ground = Nearest(at);
            Vec2 spot = OnSurface(ground, at, lift, out _, out Vec2 up);
            Plant(GameAssets.Prefab<RocketEngine>(), ground, spot, up).RocketEngineInit(ground, lift, spot, Fix.One, Owner);
        }

        private static void Spike(Vec2 at)
        {
            Fix lift = Private<Fix>(GameAssets.Prefab<Spike>(), "surfaceOffset");
            StickyRoundedRectangle ground = Nearest(at);
            Vec2 spot = OnSurface(ground, at, Fix.Zero, out _, out Vec2 up);
            SpikeAttack spike = Plant(GameAssets.Prefab<SpikeAttack>(), ground, spot, up);
            spike.transform.localScale = Vector3.one / ground.transform.localScale.x;
            spike.Initialize(spot, lift, ground, Fix.One);
            spike.GetComponent<Hitbox>()?.SetPlayerId(Owner);
        }

        private static T Plant<T>(T prefab, StickyRoundedRectangle ground, Vec2 at, Vec2 up) where T : MonoBehaviour
        {
            T thing = Make(prefab, at);
            thing.transform.SetParent(ground.transform);
            thing.GetComponent<FixTransform>().up = up;
            return thing;
        }

        private static StickyRoundedRectangle Nearest(Vec2 at) =>
            Object.FindObjectsOfType<StickyRoundedRectangle>().Where(g => !g.IsDestroyed && g.GetComponent<Boulder>() == null)
                .OrderBy(g => (float)Vec2.SqrMagnitude(g.GetClosestPoint(at) - at)).First();

        private static Vec2 OnSurface(StickyRoundedRectangle ground, Vec2 near, Fix lift, out Fix along, out Vec2 up)
        {
            along = ground.LocalPlayerPosFromPos(ground.GetClosestPoint(near), Fix.Zero);
            Vec2 spot = ground.PositionFromLocalPlayerPos(along, Fix.Zero);
            up = ground.currentNormal(spot);
            return spot + up * lift;
        }

        private static void Paint(Component thing)
        {
            if (Dummy.Player != null) thing.GetComponent<SpriteRenderer>().material = Dummy.Player.Color;
        }

        private static T Private<T>(object on, string field) => (T)AccessTools.Field(on.GetType(), field).GetValue(on);
    }
}
