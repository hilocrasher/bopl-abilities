using System;
using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Abilities.Gear
{
    /// <summary>Something one of the newer weapons leaves on the map. It waits during Time Stop, and its strike goes with it.</summary>
    internal abstract class Device : MonoUpdatable, IPlaced
    {
        private static readonly Dictionary<Type, Device> Templates = new Dictionary<Type, Device>();
        private static readonly List<Device> All = new List<Device>();
        private static PhysicsParent[] near = new PhysicsParent[8];

        protected FixTransform place = null!;
        protected SpriteRenderer[] looks = null!;
        protected Strike? strike;
        protected Fix age, scale = Fix.One;
        protected int owner = -1, button = -1;
        protected bool letGo;

        internal int Owner => owner;
        internal float Age => (float)age;
        internal float Size => (float)scale;
        protected Vector2 Spot => (Vector2)place.position;

        internal static SpriteRenderer Like => GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);

        /// <param name="pictures">Drawn in this order. "Looks" holds them in the same order.</param>
        protected static T Put<T>(Vec2 at, int owner, Fix scale, params (string picture, int order)[] pictures) where T : Device
        {
            if (!Templates.TryGetValue(typeof(T), out Device template) || template == null)
            {
                var thing = new GameObject(typeof(T).Name);
                thing.transform.SetParent(AbilityRegistry.Shelf);
                thing.AddComponent<FixTransform>();
                foreach (var (picture, order) in pictures) Parts.Picture(thing, picture, Artwork.Gear(picture), Like, order);
                template = thing.AddComponent<T>();
                template.HierarchyNumber = 2;
                Templates[typeof(T)] = template;
            }
            var device = FixTransform.InstantiateFixed((T)template, at);
            device.owner = owner;
            device.scale = scale;
            All.RemoveAll(d => d == null || d.IsDestroyed); // from earlier rounds
            All.Add(device);
            return device;
        }

        /// <summary>In the order they were made, which is the same on every computer.</summary>
        internal static List<T> Every<T>() where T : class
        {
            var found = new List<T>();
            foreach (Device device in All) if (device != null && !device.IsDestroyed && device is T it) found.Add(it);
            return found;
        }

        protected virtual void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
            looks = GetComponentsInChildren<SpriteRenderer>(true);
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            bool frozen = GameTime.IsTimeStopped();
            if (strike != null && !strike.IsDestroyed) strike.SetDeadly(!frozen);
            if (frozen) return;
            age += dt;
            Tick(dt);
        }

        protected abstract void Tick(Fix dt);

        protected void Gone()
        {
            if (strike != null) strike.End();
            if (!IsDestroyed) Updater.DestroyFix(gameObject);
        }

        /// <summary>A blast, a strike or a shot touches it, but nothing of its owner's own strikes.</summary>
        protected bool WasHit(Fix radius)
        {
            int hits = DetPhysics.Get().CircleCastAll(place.position, radius, LayerMask.GetMask("Explosion", "Projectile"), ref near);
            for (int i = 0; i < hits; i++)
            {
                FixTransform it = near[i].fixTrans;
                if (it == null || it.IsDestroyed || it.TryGetComponent(out Strike other) && other.OwnerId == owner) continue;
                return true;
            }
            return false;
        }

        protected Color Seen(float alpha) => new Color(1f, 1f, 1f, alpha);
    }

    /// <summary>Has wires inside, so an EMP switches it off.</summary>
    internal interface IWired { void Fry(); }

    /// <summary>A shot that goes off where it hits. It can steer towards somebody.</summary>
    internal sealed class Shell : Thrown, IWarns
    {
        private static readonly Dictionary<string, Shell> Templates = new Dictionary<string, Shell>();
        public Fix size, shove, speed, turn, life, age;
        public int target = -1;
        public string from = "";

        internal float Reach => 5.4f * (float)(size * Scale);

        internal static Shell Fire(string from, string picture, Vec2 at, Vec2 velocity, Fix weight, Fix radius, Fix scale, int owner, Fix size, Fix shove, Color? drops)
        {
            if (!Templates.TryGetValue(from, out Shell template) || template == null)
            {
                template = Template<Shell>(from + " shell", weight);
                More.BallView.AddTo(template.gameObject, Artwork.Gear(picture), More.BallView.Spin.Along, drops);
                Templates[from] = template;
            }
            Shell shell = Throw(template, at, velocity, scale, radius, owner);
            shell.size = size;
            shell.shove = shove;
            shell.from = from;
            shell.speed = Vec2.Magnitude(velocity);
            return shell;
        }

        void IWarns.Warn(Signs signs) => signs.Spot(from, owner, (Vector2)place.position, (Vector2)Speed, Reach, 0f, 1.5f);

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (it.TryGetComponent(out Shell other) && other.owner == owner) return; // its own brothers
            Boom();
        }

        private void Boom()
        {
            HeldExplosion.Spawn(body.position, size * Scale, owner, from, shove);
            Gone();
        }

        public override void UpdateSim(Fix dt)
        {
            if (spent || GameTime.IsTimeStopped() || body.IsBeingHeld()) return;
            age += dt;
            if (life > 0L && age >= life) { Boom(); return; }
            if (target < 0 || turn <= 0L) return;
            FixTransform? prey = Crowd.Body(target, body.position);
            if (prey == null || PlayerHandler.Get().GetPlayer(target) is { isInvisible: true }) return;
            Vec2 way = Vec2.NormalizedSafe(prey.position - body.position), now = Vec2.NormalizedSafe(body.velocity);
            body.velocity = Steer(now, way, turn * dt) * speed;
        }

        /// <summary>Turns one direction towards another, but not further than that. In radians.</summary>
        internal static Vec2 Steer(Vec2 now, Vec2 way, Fix most)
        {
            if (way == Vec2.zero || now == Vec2.zero) return now;
            Fix side = now.x * way.y - now.y * way.x;
            Fix angle = Vec2.Dot(now, way) < 0L ? (side >= 0L ? most : -most) : Fix.Clamp(side, -most, most);
            return Vec2.NormalizedSafe(Vec2.ComplexMul(now, new Vec2(angle)));
        }
    }

    /// <summary>Somebody who sees stars. They can't do anything for a moment, but they still fall and get pushed.</summary>
    internal sealed class Dazed : Device
    {
        private SlimeController slime = null!;
        private Fix left;

        /// <summary>Knocks a player out of the ability they're in and leaves them helpless for a moment.</summary>
        internal static void Hit(FixTransform player, Fix seconds)
        {
            SlimeController? slime = OutOfForm(player);
            if (slime == null || slime.IsDestroyed || !slime.HasSpawned || !slime.gameObject.activeInHierarchy || slime.GetPlayerCollision().IsInvulnerable) return;
            foreach (Dazed old in Every<Dazed>()) if (old.slime == slime) { old.left = Fix.Max(old.left, seconds); return; }
            Dazed dazed = Put<Dazed>(slime.GetPos(), slime.playerNumber, slime.body.fixtrans.Scale, ("daze_star", 12), ("daze_star", 12), ("daze_star", 12));
            dazed.slime = slime;
            dazed.left = seconds;
            slime.suppressInput = true;
        }

        /// <summary>The slime behind a player, after it was thrown out of its ability. Forms that nothing can push stay.</summary>
        internal static SlimeController? OutOfForm(FixTransform player)
        {
            if (player.TryGetComponent(out SlimeController slime)) return slime;
            if (!player.TryGetComponent(out Ability form) || !form.isPushable || !player.TryGetComponent(out PlayerBody body)) return null;
            slime = form.GetSlimeController();
            player.GetComponent<IAbilityComponent>().ExitAbility(new AbilityExitInfo
            {
                position = player.position, isFacingRight = true, externalVelocity = body.externalVelocity, selfImposedVelocity = body.selfImposedVelocity,
            });
            return slime;
        }

        protected override void Tick(Fix dt)
        {
            if (slime == null || slime.IsDestroyed || !slime.HasSpawned) { Gone(); return; } // the game decides about its own switch then
            place.position = slime.GetPos();
            left -= dt;
            slime.suppressInput = left > 0L;
            if (left <= 0L) Gone();
        }

        private void LateUpdate()
        {
            if (slime == null) return;
            bool hidden = PlayerHandler.Get().GetPlayer(owner) is { isInvisible: true };
            for (int i = 0; i < looks.Length; i++)
            {
                float turn = Time.time * 5f + i * 2.094f;
                looks[i].enabled = !hidden;
                looks[i].transform.position = (Vector2)slime.transform.position + new Vector2(Mathf.Cos(turn) * 1.15f, 1.45f + Mathf.Sin(turn) * 0.32f) * Size;
                looks[i].transform.localScale = Vector3.one * Size * (0.8f + 0.2f * Mathf.Sin(turn));
                looks[i].sortingOrder = Like.sortingOrder + (Mathf.Sin(turn) > 0f ? -1 : 12);
            }
        }
    }
}
