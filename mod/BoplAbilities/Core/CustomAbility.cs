using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// Shared base for our abilities. The game switches the slime off and this object on, runs
    /// UpdateSim 60 times a second, and gets the slime back through ExitAbility, deaths included.
    /// Everything in UpdateSim must stay deterministic: Fix maths and Updater's random only.
    /// </summary>
    internal abstract class CustomAbility : MonoUpdatable, IAbilityComponent
    {
        private static readonly AccessTools.FieldRef<DPhysicsBox, Vec2> StartExtents =
            AccessTools.FieldRefAccess<DPhysicsBox, Vec2>("startExtents");

        protected static readonly System.Action<PlayerPhysics, Fix> SetSpot =
            AccessTools.MethodDelegate<System.Action<PlayerPhysics, Fix>>(AccessTools.PropertySetter(typeof(PlayerPhysics), nameof(PlayerPhysics.LocalPlatformPos)));

        protected Ability ability = null!;
        protected PlayerBody body = null!;
        protected PlayerPhysics physics = null!;
        protected DPhysicsBox hurtbox = null!;
        protected SpriteAnimator animator = null!;
        protected SpriteRenderer sprite = null!;
        protected PlayerInfo info;
        protected Player player = null!;

        /// <summary>Where the player is aiming. Never zero.</summary>
        internal Vec2 Aim { get; private protected set; }
        /// <summary>How many times as fast as usual, for a mod that changes single abilities.</summary>
        internal Fix Haste = Fix.One;

        protected int PlayerId => info.playerId;
        /// <summary>Which of the three buttons this ability is on.</summary>
        protected int Button => info.AbilityButtonUsedIndex012;
        /// <summary>Sits this player at this computer? Only for show.</summary>
        internal bool Here => player != null && player.IsLocalPlayer;
        protected bool ButtonHeld => player.AbilityButtonIsDown(info.AbilityButtonUsedIndex012);

        /// <summary>
        /// Builds the hidden original that the game copies for each player. It starts as the game's ray
        /// gun, which already has a killable, pushable, scalable player body, minus the gun itself.
        /// </summary>
        protected static T CreateTemplate<T>(string name, Fix cooldown) where T : CustomAbility
        {
            GameObject template = Instantiate(GameAssets.Ability("Growth ray").associatedGameObject, AbilityRegistry.Shelf);
            template.name = name;
            int place = template.GetComponent<GunTransform>().HierarchyNumber;
            DestroyImmediate(template.GetComponent<GunTransform>());
            DestroyImmediate(template.GetComponent<ShootScaleChange>());

            // The ray gun is longer than a slime. Ours looks like a slime, so it gets the slime's body.
            SlimeController slime = GameAssets.Prefab<SlimeController>("Player");
            StartExtents(template.GetComponent<DPhysicsBox>()) = StartExtents(slime.GetComponent<DPhysicsBox>());
            template.GetComponent<FixTransform>().offset = slime.GetComponent<FixTransform>().offset;

            template.GetComponent<Ability>().Cooldown = cooldown;
            var component = template.AddComponent<T>();
            component.HierarchyNumber = place;
            return component;
        }

        /// <summary>Gives the ability a hurtbox of its own instead of the slime's. Half the width and half the height.</summary>
        protected static void SetBody(GameObject template, Vec2 halfSize)
        {
            StartExtents(template.GetComponent<DPhysicsBox>()) = halfSize;
            template.GetComponent<FixTransform>().offset = Vec2.zero;
        }

        /// <summary>
        /// Stands taller or shorter without sliding sideways. The game remembers a spot as a share of the way
        /// around the platform, and that way is longer for someone tall, so the same share is another place.
        /// </summary>
        protected static Fix SameSpot(StickyRoundedRectangle ground, Fix spot, Fix height, Fix newHeight)
        {
            Vec2 place = ground.PositionFromLocalPlayerPos(spot, height);
            return ground.LocalPlayerPosFromPos(place + ground.currentNormal(place) * (newHeight - height), newHeight);
        }

        /// <summary>For when the ability has just begun and is taller than the slime was.</summary>
        protected void StandWhereSlimeStood()
        {
            if (!physics.IsGrounded()) return;
            SetSpot(physics, SameSpot(physics.getAttachedGround(), info.groundedLocalPosition, info.radius, physics.radius));
            physics.AlignToGround();
            transform.position = (Vector3)body.position;
            hurtbox.UpdatePhysicsPositions();
        }

        /// <summary>The picture the slime grows back out of. None means it just appears.</summary>
        protected virtual Sprite? ExitPose => sprite.sprite;

        protected virtual void Awake()
        {
            Updater.RegisterUpdatable(this);
            ability = GetComponent<Ability>();
            body = GetComponent<PlayerBody>();
            physics = GetComponent<PlayerPhysics>();
            hurtbox = GetComponent<DPhysicsBox>();
            animator = GetComponent<SpriteAnimator>();
            sprite = GetComponent<SpriteRenderer>();
        }

        public override void Init() { }

        public virtual void OnScaleChanged(Fix scaleMultiplier) { }

        public void OnEnterAbility()
        {
            info = ability.GetPlayerInfo();
            player = PlayerHandler.Get().GetPlayer(info.playerId);
            sprite.material = info.playerMaterial;
            physics.SyncPhysicsTo(info);
            hurtbox.UpdatePhysicsPositions();
            Aim = info.isFacingRight ? Vec2.right : Vec2.left;
            UpdateAim();
            Enter();
        }

        protected abstract void Enter();

        /// <summary>Follows the stick or mouse, and keeps the last direction when there is no input.</summary>
        protected void UpdateAim()
        {
            Vec2 input = player.AimVector();
            Fix length = Vec2.Magnitude(input);
            if (length > Constants.DEADZONE) Aim = input / length;
        }

        protected void Exit() => ExitAbility(default);

        /// <summary>Also called by the game when the player dies or their platform drops them.</summary>
        public virtual void ExitAbility(AbilityExitInfo exit)
        {
            exit.position = body.position;
            exit.selfImposedVelocity = body.selfImposedVelocity;
            exit.externalVelocity = body.externalVelocity;
            exit.isFacingRight = Aim.x >= 0L;
            exit.isGrounded = physics.IsGrounded();
            exit.groundedSpeed = physics.groundedSpeed;
            exit.currentlyAttachedGround = physics.getAttachedGround();
            exit.groundedLocalPosition = physics.LocalPlatformPos;
            exit.radius = physics.radius;
            exit.lastSprite = ExitPose;
            physics.gravity_modifier = Fix.One;
            ability.ExitAbility(exit);
        }

        /// <summary>
        /// Stands still on a platform, or falls. Returns false if the ability ended because of it.
        /// </summary>
        protected bool StandOrFall(Fix dt, Fix fallSpeed)
        {
            if (physics.IsGrounded())
            {
                physics.Move(Vec2.zero, dt);
                if (!gameObject.activeInHierarchy) return false;
            }
            if (physics.IsGrounded())
            {
                physics.getAttachedGround().alignRotation(body);
                return true;
            }
            body.rotation = Fix.Zero;
            physics.gravity_modifier = fallSpeed;
            physics.AddGravityFactor();
            physics.VelocityBasedRaycasts(attachToGroundIfHit: true, dt);
            return true;
        }
    }
}
