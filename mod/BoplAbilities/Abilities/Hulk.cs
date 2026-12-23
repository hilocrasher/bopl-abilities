using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>
    /// A huge, slow slime for a few seconds. The game's own "kills on contact" rule smashes everyone who
    /// touches it, from any side. Pressing the button again pounds the ground.
    /// </summary>
    internal sealed class Hulk : CustomAbility, ICollisionCallback
    {
        internal const string Name = "Hulk Smash";

        internal enum Phase { Walking, WindUp, Diving, Recovering }

        private static readonly Vec2 HalfBody = new Vec2((Fix)2.75, (Fix)2.0);
        /// <summary>How high its middle is above the ground.</summary>
        private static readonly Fix Height = (Fix)2.1;
        private static readonly Fix SlimeHeight = (Fix)0.76;
        private static readonly AccessTools.FieldRef<PlayerPhysics, bool>
            Falls = AccessTools.FieldRefAccess<PlayerPhysics, bool>("ApplyGravity"),
            Tilts = AccessTools.FieldRefAccess<PlayerPhysics, bool>("SyncRotationToPlatform");
        private static readonly Fix WindUpTime = (Fix)0.2, RecoverTime = (Fix)0.25;
        private const int TicksUntouchedByOwnShock = 3, TicksBetweenBounces = 8, MagnetTicks = 3;

        private Fix lastSize;
        private Phase phase;
        private Fix phaseTime;
        private bool buttonWasHeld, onGround;
        private int ownShock, sinceBounce, magnet;

        internal Phase Now => phase;
        internal Fix TimeLeft { get; private set; }
        internal Fix PhaseTime => phaseTime;
        internal bool OnGround => physics.IsGrounded();
        internal Fix Pace => physics.IsGrounded() ? physics.groundedSpeed / physics.Speed : Fix.Zero;
        /// <summary>For the picture. Counts up each time.</summary>
        internal int Pounds { get; private set; }
        internal int Landings { get; private set; }

        internal static GameObject CreateTemplate()
        {
            Hulk hulk = CreateTemplate<Hulk>(Name, Tuning.Hulk.Cooldown);
            GameObject template = hulk.gameObject;
            template.GetComponent<SpriteAnimator>().enabled = false;
            template.GetComponent<Ability>().KillPlayersOnContact = true;
            SetBody(template, HalfBody);
            template.GetComponent<DPhysicsBox>().MaxScale = Tuning.Hulk.LargestSize;

            // Walks, jumps and falls like the slime itself, only heavier.
            var legs = template.GetComponent<PlayerPhysics>();
            PlayerPhysics slime = GameAssets.Prefab<SlimeController>("Player").GetComponent<PlayerPhysics>();
            legs.radius = Height;
            legs.Speed = Tuning.Hulk.WalkSpeed;
            legs.jumpStrength = Tuning.Hulk.JumpStrength;
            legs.accel = slime.accel;
            legs.airAccel = slime.airAccel;
            legs.gravity_accel = slime.gravity_accel;
            legs.gravity_maxFallSpeed = slime.gravity_maxFallSpeed;
            legs.jumpKeptMomentum = slime.jumpKeptMomentum;
            Falls(legs) = Tilts(legs) = true;
            legs.inverseMass01 = slime.inverseMass01 * Tuning.Hulk.PushedBy; // Gusts and holes move it less
            HulkView.AddTo(template);
            return template;
        }

        protected override Sprite? ExitPose => null;

        protected override void Awake()
        {
            base.Awake();
            hurtbox.RegisterCollisionCallback(this);
        }

        protected override void Enter()
        {
            TimeLeft = Tuning.Hulk.Lasts;
            lastSize = player.Scale;
            buttonWasHeld = true;
            onGround = physics.IsGrounded();
            ownShock = magnet = 0;
            sinceBounce = TicksBetweenBounces;
            ability.isPushable = true;
            Go(Phase.Walking);
            StandWhereSlimeStood();
            MakeRoom();
            AudioManager.Get().Play("transform3");
            AudioManager.Get().Play("grow");
        }

        public override void ExitAbility(AbilityExitInfo exit)
        {
            // Give the slime its own height back, or it would stand in the air.
            Fix height = physics.radius, slime = SlimeHeight * player.Scale;
            StickyRoundedRectangle ground = physics.getAttachedGround();
            if (!exit.isDead && physics.IsGrounded() && ground != null && !ground.IsDestroyed)
                SetSpot(physics, SameSpot(ground, physics.LocalPlatformPos, height, slime));
            physics.radius = slime;
            base.ExitAbility(exit);
            physics.radius = height;
        }

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStoppedFor(PlayerId)) return; // the clock waits too

            TimeLeft -= dt;
            phaseTime += dt;
            sinceBounce++;
            if (magnet > 0) magnet--;
            if (ownShock > 0 && --ownShock == 0) ability.isPushable = true;
            if (player.Scale < lastSize) TimeLeft *= player.Scale / lastSize; // shrinking costs time
            lastSize = player.Scale;
            UpdateAim();
            if (TimeLeft <= 0L) { Exit(); return; }

            bool pressed = ButtonHeld && !buttonWasHeld;
            buttonWasHeld = ButtonHeld;
            Vec2 walk = Vec2.zero;
            switch (phase)
            {
                case Phase.Walking:
                    if (pressed) { Go(physics.IsGrounded() ? Phase.WindUp : Phase.Diving); break; }
                    walk = player.InputVector();
                    if (physics.IsGrounded() && player.jumpButton_PressedThisFrame()) physics.Jump();
                    break;
                case Phase.WindUp:
                    if (!physics.IsGrounded()) Go(Phase.Diving);
                    else if (phaseTime >= WindUpTime) Pound();
                    break;
                case Phase.Diving:
                    body.selfImposedVelocity = Vec2.down * Tuning.Hulk.DiveSpeed;
                    break;
                case Phase.Recovering:
                    if (phaseTime >= RecoverTime) Go(Phase.Walking);
                    break;
            }

            physics.Speed = Tuning.Hulk.WalkSpeed * (magnet > 0 ? Tuning.Hulk.MagnetSlow : Fix.One);
            physics.Move(walk, dt);
            if (!gameObject.activeInHierarchy) return; // a held boulder shook it off
            if (!physics.IsGrounded()) MakeRoom();
            if (physics.IsGrounded() && !onGround)
            {
                Landings++;
                if (phase == Phase.Diving) Pound();
                else AudioManager.Get().Play("slimeLand");
            }
            onGround = physics.IsGrounded();
        }

        private void Go(Phase next)
        {
            phase = next;
            phaseTime = Fix.Zero;
        }

        private void Pound()
        {
            Go(Phase.Recovering);
            Pounds++;
            // Its own shockwave doesn't move it.
            ability.isPushable = false;
            ownShock = TicksUntouchedByOwnShock;
            StickyRoundedRectangle ground = physics.getAttachedGround();
            Vec2 up = ground != null ? ground.currentNormal(body) : Vec2.up;
            Vec2 feet = body.position - up * physics.radius;
            Effects.GroundShock(feet, body.fixtrans.Scale, PlayerId);
            PoundView.Show((Vector2)feet, (Vector2)up, (float)body.fixtrans.Scale);
            AudioManager.Get().Play("spikeRock");
            AudioManager.Get().Play("debris");
        }

        /// <summary>It's a lot bigger than the slime it came from, so in the air it has to back out of platforms.</summary>
        private void MakeRoom()
        {
            if (physics.IsGrounded()) return;
            Fix room = physics.radius * (Fix)0.85;
            StickyRoundedRectangle? wall = Landing.InTheWay(body.position, room, null);
            if (wall == null) return;
            Vec2 edge = wall.GetClosestPoint(body.position), away = wall.currentNormal(edge);
            body.position = edge + away * room;
            hurtbox.UpdatePhysicsPositions();
        }

        public void OnCollide(CollisionInformation hit)
        {
            if (!gameObject.activeSelf || hit.colliderPP.fixTrans == null || hit.colliderPP.fixTrans.IsDestroyed) return;
            var ball = hit.colliderPP.fixTrans.GetComponent<BounceBall>();
            if (ball == null || sinceBounce < TicksBetweenBounces) return;
            if (ball is Shield shield && shield.Now == Shield.Phase.Returning) return;

            // Rock and Shield can't be smashed and can't kill it either: both fly apart.
            var solid = ball.GetComponent<BoplBody>();
            Vec2 way = Vec2.NormalizedSafe(solid.position - body.position);
            if (way == Vec2.zero) way = Vec2.up;
            solid.velocity = way * Fix.Max(Vec2.Magnitude(solid.velocity), Tuning.Hulk.BounceSpeed);
            body.externalVelocity -= way * Tuning.Hulk.BounceSpeed * (Fix)0.4;
            sinceBounce = 0;
            AudioManager.Get().Play("rockBounce");
        }

        [HarmonyPatch(typeof(PlayerCollision), nameof(PlayerCollision.KillPlayerOnCollision))]
        internal static class Touch
        {
            private static bool Prefix(PlayerCollision __instance, CollisionInformation collision, ref bool __result)
            {
                if (collision.colliderPP.fixTrans == null || collision.colliderPP.fixTrans.IsDestroyed) return true;
                if (__instance.GetComponent<Hulk>() == null || collision.colliderPP.fixTrans.GetComponent<BounceBall>() == null) return true;
                __result = false;
                return false;
            }

            private static void Postfix(PlayerCollision __instance, CollisionInformation collision, bool __result)
            {
                if (!__result || collision.colliderPP.fixTrans == null) return;
                var hulk = collision.colliderPP.fixTrans.GetComponent<Hulk>();
                if (hulk == null) return;
                SquashView.Show(__instance);
                if (__instance.GetComponent<Hulk>() == null || !hulk.gameObject.activeSelf) return;
                // Two of them smash each other. Without this, only the one the game happens to check first would die.
                var other = hulk.GetComponent<PlayerCollision>();
                if (other.killPlayer(__instance.GetPlayerId(), spawnEffect: true)) SquashView.Show(other);
            }
        }

        /// <summary>A much bigger slime eats smaller ones, but not this one.</summary>
        [HarmonyPatch(typeof(SlimeController), nameof(SlimeController.OnCollide))]
        internal static class NotFood
        {
            private static bool Prefix(CollisionInformation collision) =>
                collision.colliderPP.fixTrans == null || collision.colliderPP.fixTrans.GetComponent<Hulk>() == null;
        }

        /// <summary>The Magnet Gun can't pick it up. Being in its beam only slows it down.</summary>
        [HarmonyPatch(typeof(MagnetGun))]
        internal static class TooHeavy
        {
            private static readonly List<Hulk> Hidden = new List<Hulk>();
            private static readonly List<Vec2> Speeds = new List<Vec2>();

            [HarmonyPrefix, HarmonyPatch("TryPickupNearbyItems")]
            private static void Hide()
            {
                Collect();
                foreach (Hulk hulk in Hidden) hulk.hurtbox.enabled = false;
            }

            [HarmonyPostfix, HarmonyPatch("TryPickupNearbyItems")]
            private static void ShowAgain()
            {
                foreach (Hulk hulk in Hidden) hulk.hurtbox.enabled = true;
                Hidden.Clear();
            }

            [HarmonyPrefix, HarmonyPatch("TryPullItems")]
            private static void BeforePull()
            {
                Collect();
                Speeds.Clear();
                foreach (Hulk hulk in Hidden) Speeds.Add(hulk.body.externalVelocity);
            }

            [HarmonyPostfix, HarmonyPatch("TryPullItems")]
            private static void AfterPull()
            {
                for (int i = 0; i < Hidden.Count; i++)
                {
                    if (Hidden[i].body.externalVelocity == Speeds[i]) continue;
                    Hidden[i].body.externalVelocity = Speeds[i];
                    Hidden[i].magnet = MagnetTicks;
                }
                Hidden.Clear();
            }

            /// <summary>In the order of the game's own list of boxes, which is the same on every computer.</summary>
            private static void Collect()
            {
                Hidden.Clear();
                var boxes = DetPhysics.Get().boxes;
                for (int i = 0; i < boxes.Length; i++)
                {
                    if (!DetPhysics.IsActive(boxes.physicsParents[i]) || boxes.physicsParents[i].fixTrans == null) continue;
                    var hulk = boxes.physicsParents[i].fixTrans.GetComponent<Hulk>();
                    if (hulk != null) Hidden.Add(hulk);
                }
            }
        }
    }
}
