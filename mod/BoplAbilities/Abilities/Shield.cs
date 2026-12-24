using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>
    /// Turns the player into a shield. Hold to aim, let go to fly off, bounce a few times and come back.
    /// It extends the game's Rock, so the Magnet Gun, Duplicator, Blink Gun, holes and Gust treat it like
    /// one, and only water, map edges and black holes can kill it.
    /// </summary>
    internal sealed class Shield : BounceBall, IAbilityComponent, ICollisionCallback, IBlinkable
    {
        internal const string Name = "Shield";

        internal enum Phase { Aiming, Flying, Returning, Held, Thrown }

        /// <summary>The slow sinking the game's guns have while you aim in the air.</summary>
        private static readonly Fix AimingFall = (Fix)0.03;
        /// <summary>A touch that changes the speed by less than this share is sliding, not bouncing.</summary>
        private static readonly Fix BounceShare = (Fix)0.12;
        /// <summary>How quickly it turns around to fly home, per tick.</summary>
        private static readonly Fix Turning = (Fix)0.2;
        private static readonly Fix LongestReturn = (Fix)2.5;
        private static readonly Fix SlowestSkip = (Fix)14L;
        private const int TicksBetweenBounces = 3;
        private static readonly Fix SlowestSlide = (Fix)0.25, SlideLoss = (Fix)0.95;

        private Ability ability = null!;
        private BoplBody body = null!;
        private DPhysicsCircle circle = null!;
        private Player player = null!;
        private PlayerInfo info;
        private readonly List<Projectile> stuckArrows = new List<Projectile>();

        private StickyRoundedRectangle? ground;
        private Fix groundSpot, timer;
        private Vec2 home, lastVelocity;
        private int bouncesLeft, skipsLeft, ticksSinceBounce;
        private bool touched, blinked;

        internal Phase Now { get; private set; }
        internal Vec2 Aim { get; private set; }
        internal Fix Haste = Fix.One;
        internal int BouncesLeft => bouncesLeft;
        internal int PlayerId => info.playerId;
        /// <summary>0 to 1 while aiming. It launches by itself at 1.</summary>
        internal float Charge => Now == Phase.Aiming ? (float)(timer / Tuning.Shield.LongestAim) : 0f;

        internal static GameObject CreateTemplate()
        {
            GameObject template = Instantiate(GameAssets.Ability("Rock").associatedGameObject, AbilityRegistry.Shelf);
            template.name = Name;
            int place = template.GetComponent<BounceBall>().HierarchyNumber;
            DestroyImmediate(template.GetComponent<BounceBall>());
            for (int i = template.transform.childCount - 1; i >= 0; i--) DestroyImmediate(template.transform.GetChild(i).gameObject);
            template.GetComponent<Ability>().Cooldown = Tuning.Shield.Cooldown;
            template.GetComponent<SpriteRenderer>().sprite = Artwork.Shield;
            template.AddComponent<Shield>().HierarchyNumber = place;
            ShieldView.AddTo(template);
            return template;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            ability = GetComponent<Ability>();
            body = GetComponent<BoplBody>();
            circle = GetComponent<DPhysicsCircle>();
            circle.RegisterCollisionCallback(this);
        }

        public new void OnEnterAbility()
        {
            if (!circle.initHasBeenCalled) circle.ManualInit();
            info = ability.GetPlayerInfo();
            player = PlayerHandler.Get().GetPlayer(info.playerId);
            GetComponent<SpriteRenderer>().material = info.playerMaterial;
            ropeBody = info.ropeBody;
            topAttachment = info.topAttachment;
            LetGoOfRope();

            Now = Phase.Aiming;
            timer = Fix.Zero;
            touched = blinked = false;
            bouncesLeft = Tuning.Shield.Bounces;
            skipsLeft = 1;
            ticksSinceBounce = TicksBetweenBounces;
            Aim = info.isFacingRight ? Vec2.right : Vec2.left;
            ground = info.isGrounded ? info.currentlyAttachedGround : null;
            groundSpot = info.groundedLocalPosition;
            home = info.position;

            PhaseThroughTerrain(false);
            Physics.bounciness = Fix.One;
            Physics.staticFriction = Physics.dynamicFriction = Fix.Zero;
            Physics.gravityScale = AimingFall;
            body.rotation = Fix.Zero;
            body.angularVelocity = Fix.Zero;
            body.position = GroundIsThere ? RestingPlace() : info.position;
            transform.position = (Vector3)body.position;
            body.velocity = GroundIsThere ? Vec2.zero : (info.selfImposedVelocity + info.externalVelocity) * (Fix)0.1;
            circle.UpdatePhysicsPositions();
            lastVelocity = body.velocity;
            AudioManager.Get().Play("transform2");
        }

        private ref PhysicsBody Physics
        {
            get
            {
                var circles = DetPhysics.Get().circles;
                return ref circles.physicsBodies[circles.ColliderIndex(circle.pp.instanceId)];
            }
        }

        private bool GroundIsThere => ground != null && !ground.IsDestroyed && ground.gameObject.activeInHierarchy;

        /// <summary>Where the shield sits while it aims from a platform.</summary>
        private Vec2 RestingPlace()
        {
            Vec2 surface = ground!.PositionFromLocalPlayerPos(groundSpot, Fix.Zero);
            return surface + ground.currentNormal(surface) * circle.radius;
        }

        /// <summary>Home follows the platform it launched from. In the air it's just a place.</summary>
        private Vec2 Home => GroundIsThere ? RestingPlace() : home;

        public override void UpdateSim(Fix dt)
        {
            if (ropeBody != null) LetGoOfRope();
            if (blinked) { TurnBack(landed: false); return; }
            if (body.IsBeingHeld())
            {
                if (Now != Phase.Held) PhaseThroughTerrain(false);
                Now = Phase.Held;
                return;
            }
            // Its own Time Stop freezes it in flight like every other physics object. Aiming still works.
            if (GameTime.IsTimeStopped() && (Now != Phase.Aiming || GameTime.IsTimeStoppedFor(PlayerId))) return;

            timer += dt;
            switch (Now)
            {
                case Phase.Aiming: Aiming(); break;
                case Phase.Flying: Flying(); break;
                case Phase.Returning: Returning(dt); break;
                case Phase.Held: Thrown(); break;
                case Phase.Thrown: if (timer >= Tuning.Shield.ThrownTime) TurnBack(landed: false); break;
            }
        }

        public override void LateUpdateSim(Fix dt) { }

        private void Aiming()
        {
            Vec2 input = player.AimVector();
            Fix length = Vec2.Magnitude(input);
            if (length > Constants.DEADZONE) Aim = input / length;

            if (ground != null)
            {
                // Something like a Gust or a hole can still drag it off the platform.
                if (!GroundIsThere || Vec2.SqrMagnitude(body.velocity) > (Fix)36L) ground = null;
                else SlideAlong();
            }
            if (player.AbilityButtonIsDown(info.AbilityButtonUsedIndex012) && timer < Tuning.Shield.LongestAim) return;

            home = body.position;
            Now = Phase.Flying;
            timer = Fix.Zero;
            Physics.gravityScale = Fix.Zero;
            body.velocity = lastVelocity = Aim * Tuning.Shield.Speed * Haste;
            body.angularVelocity = (Aim.x >= 0L ? -Fix.One : Fix.One) * Tuning.Shield.Spin;
            touched = false;
            AudioManager.Get().Play("rollRelease");
        }

        /// <summary>Stays on the platform, but a pull or a push can slide it along, like any slime.</summary>
        private void SlideAlong()
        {
            Vec2 normal = ground!.currentNormal(body.position);
            Vec2 slide = body.velocity - normal * Vec2.Dot(body.velocity, normal);
            if (Vec2.SqrMagnitude(slide) > SlowestSlide) groundSpot = ground.LocalPlayerPosFromPos(body.position, circle.radius);
            else slide = Vec2.zero;
            body.position = RestingPlace();
            body.velocity = slide * SlideLoss;
        }

        private void Flying()
        {
            ticksSinceBounce++;
            SkipOffWater();
            if (touched)
            {
                touched = false;
                Vec2 change = body.velocity - lastVelocity;
                Fix speed = Vec2.Magnitude(body.velocity), before = Vec2.Magnitude(lastVelocity);
                if (Vec2.Magnitude(change) < before * BounceShare)
                {
                    if (speed > (Fix)0.1) body.velocity *= before / speed; // it only brushed past, which costs no bounce and no speed
                }
                else if (ticksSinceBounce >= TicksBetweenBounces)
                {
                    AudioManager.Get().Play("rockBounce");
                    if (bouncesLeft == 0 || speed <= (Fix)0.1) { GoHome(); return; }
                    bouncesLeft--;
                    ticksSinceBounce = 0;
                    timer = Fix.Zero;
                    body.velocity *= Tuning.Shield.Speed * Haste / speed;
                }
            }
            lastVelocity = body.velocity;
            if (timer >= Tuning.Shield.FlightTime) GoHome();
        }

        private void GoHome()
        {
            // The platform it came from is gone, so there is nothing to go back to.
            if (ground != null && !GroundIsThere) { TurnBack(landed: false); return; }
            Now = Phase.Returning;
            timer = Fix.Zero;
            PhaseThroughTerrain(true);
        }

        private void Returning(Fix dt)
        {
            bool lostGround = ground != null && !GroundIsThere;
            if (lostGround && !DetPhysics.Get().PointCheckAllRoundedRects(body.position)) { TurnBack(landed: false); return; }

            Vec2 way = Home - body.position;
            Fix distance = Vec2.Magnitude(way);
            if (distance <= Tuning.Shield.ReturnSpeed * Haste * dt * (Fix)1.5 || timer > LongestReturn) { TurnBack(landed: !lostGround); return; }
            body.velocity += (way * (Tuning.Shield.ReturnSpeed * Haste / distance) - body.velocity) * Turning;
        }

        /// <summary>A Magnet Gun let go of it. It flies like a Rock now, still deadly, and doesn't come back.</summary>
        private void Thrown()
        {
            Now = Phase.Thrown;
            timer = Fix.Zero;
            Physics.gravityScale = Fix.One;
        }

        private void SkipOffWater()
        {
            if (Constants.isSpaceLevel || skipsLeft == 0 || body.velocity.y >= 0L) return;
            if (body.position.y - circle.radius * (Fix)0.5 > SceneBounds.WaterHeight) return;
            skipsLeft--;
            timer = Fix.Zero;
            body.velocity = new Vec2(body.velocity.x, Fix.Max(-body.velocity.y, SlowestSkip));
            lastVelocity = body.velocity;
            Effects.WaterRing(body.position);
        }

        /// <summary>
        /// The physics layer decides what it bumps into. "weapon" touches players and holes but no terrain.
        /// The object itself stays on the player layer, so it still counts as a deadly player.
        /// </summary>
        private void PhaseThroughTerrain(bool on)
        {
            var circles = DetPhysics.Get().circles;
            circles.colliders[circles.ColliderIndex(circle.pp.instanceId)].layer = on ? LayerMask.NameToLayer("weapon") : gameObject.layer;
        }

        public new void OnCollide(CollisionInformation hit)
        {
            if (!gameObject.activeSelf || hit.colliderPP.fixTrans == null || hit.colliderPP.fixTrans.IsDestroyed) return;
            GameObject other = hit.colliderPP.fixTrans.gameObject;

            var hole = other.GetComponent<BlackHole>();
            if (hole != null)
            {
                // The hole only eats things on the player layer, which it isn't on while it flies home.
                if (Now == Phase.Returning && !other.Is(Tag.PushesAway))
                    ExitAbility(new AbilityExitInfo { position = body.position, isDead = true, killerId = hole.OwnerId });
                return;
            }
            if (Now != Phase.Flying) return;
            bool softBody = hit.layer == LayerMask.NameToLayer("Player") && other.GetComponent<BoplBody>() == null && other.GetComponent<Hulk>() == null;
            if (softBody) body.velocity = lastVelocity; // cuts straight through slimes
            else touched = true;
        }

        public void OnBlinked() => blinked = true;

        private void LetGoOfRope()
        {
            AttachRope(null, topAttachment);
            ropeBody = null;
        }

        private void TurnBack(bool landed)
        {
            var exit = new AbilityExitInfo { position = landed ? Home : body.position, isFacingRight = Aim.x >= 0L, radius = info.radius };
            Landing.Place(ref exit, landed && GroundIsThere ? ground : null, groundSpot);
            ExitAbility(exit);
        }

        /// <summary>Also called by the game when water, a map edge or a black hole kills it.</summary>
        public new void ExitAbility(AbilityExitInfo exit)
        {
            PhaseThroughTerrain(false);
            body.velocity = Vec2.zero;
            body.rotation = Fix.Zero;
            exit.ropeAttachment = null;
            exit.radius = info.radius;
            GetComponentsInChildren(stuckArrows);
            foreach (Projectile arrow in stuckArrows) Updater.DestroyFix(arrow.gameObject);
            ability.ExitAbility(exit);
        }
    }
}
