using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>
    /// What the special tip of an arrow does. The arrow itself is the game's own, so it flies, kills, freezes,
    /// gets grabbed, blinked, copied and eaten like any other. Copies keep the public fields.
    /// </summary>
    internal sealed class TrickArrow : MonoUpdatable, ICollisionCallback
    {
        public Tip tip;
        public HawkeyeBow? bow;
        public int shot;

        /// <summary>No smoke right at the bow, or the archer would stand in it.</summary>
        private static readonly Fix CleanStart = (Fix)6L;
        private static readonly Fix Edge = (Fix)4L;
        private static readonly Fix TipReach = (Fix)0.6;
        private static FlammableSmoke? smoke;

        private BoplBody body = null!;
        private Projectile projectile = null!;
        private Arrow arrow = null!;
        private Vec2 lastPlace;
        private Fix untilCloud;
        private bool flying, spent;

        internal static BoplBody CreateTemplate(BoplBody original, Tip tip)
        {
            BoplBody copy = Instantiate(original, AbilityRegistry.Shelf);
            copy.name = tip + " arrow";
            copy.GetComponent<Projectile>().IgnitesExplosives = true;
            var trick = copy.gameObject.AddComponent<TrickArrow>();
            trick.tip = tip;
            trick.HierarchyNumber = copy.GetComponent<Arrow>().HierarchyNumber + 1;
            ArrowView.AddTo(copy.gameObject, tip);
            return copy;
        }

        private void Awake()
        {
            var hitbox = GetComponent<DPhysicsCircle>();
            if (hitbox == null) { Destroy(this); return; } // copied along with the platform it is stuck in: only a leftover
            Updater.RegisterUpdatable(this);
            body = GetComponent<BoplBody>();
            projectile = GetComponent<Projectile>();
            arrow = GetComponent<Arrow>();
            hitbox.RegisterCollisionCallback(this);
            if (HawkeyeBow.Firing == null) return; // a copy, or not shot by a bow
            bow = HawkeyeBow.Firing;
            shot = bow.ShotNumber;
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            if (spent || tip != Tip.Fire || GameTime.IsTimeStopped()) return;
            Vec2 place = body.position;
            if (!flying) { flying = true; lastPlace = place; untilCloud = CleanStart * body.Scale; }
            Effects.LightSmoke(lastPlace, place, TipReach * body.Scale, exceptShot: shot);
            if (!body.IsBeingHeld()) LeaveTrail(place);
            lastPlace = place;
        }

        private void LeaveTrail(Vec2 place)
        {
            Vec2 step = place - lastPlace;
            Fix length = Vec2.Magnitude(step), gap = Tuning.Bow.TrailGap * body.Scale, along = untilCloud;
            for (; along <= length; along += gap)
            {
                Vec2 spot = lastPlace + step * (along / length);
                if (!OnScreen(spot)) continue;
                if (smoke == null) smoke = GameAssets.Prefab<FlammableSmoke>("SmokeCircle");
                FlammableSmoke cloud = FixTransform.InstantiateFixed(smoke, spot, Luck.Between(Fix.Zero, Fix.PiTimes2));
                cloud.GetComponent<DPhysicsCircle>().Scale = Tuning.Bow.TrailSize * body.Scale;
                cloud.SetPlayerOwnerId(projectile.GetPlayerId());
                cloud.gameObject.AddComponent<TrailMark>().Shot = shot;
                if (bow != null) bow.Remember(cloud);
            }
            untilCloud = along - length;
        }

        /// <summary>Smoke nobody can see would only push out the older clouds that are still in play.</summary>
        private static bool OnScreen(Vec2 spot) =>
            spot.y < SceneBounds.Camera_YMax + Edge && spot.x > SceneBounds.Camera_XMin - Edge && spot.x < SceneBounds.Camera_XMax + Edge;

        public void OnCollide(CollisionInformation hit)
        {
            if (spent || body.IsBeingHeld() || hit.colliderPP.fixTrans == null || hit.colliderPP.fixTrans.IsDestroyed) return;
            bool slime = hit.layer == LayerMask.NameToLayer("Player") && hit.colliderPP.fixTrans.GetComponent<BoplBody>() == null;
            if (slime && (tip != Tip.Explosive || IsMyArcher(hit))) return; // arrows fly on through slimes
            if (!slime && !Tools.LayerMaskContains(arrow.StickTo, hit.layer)) return;

            spent = true;
            if (tip == Tip.Explosive)
            {
                HeldExplosion.Spawn(slime ? body.position : hit.contactPoint, Tuning.Bow.ExplosionSize * body.Scale, projectile.GetPlayerId(), HawkeyeBow.Name);
                Updater.DestroyFix(gameObject);
            }
            else if (tip == Tip.Gravity)
            {
                GravityWell.Begin(hit.contactPoint, hit.colliderPP.fixTrans, body.Scale);
            }
        }

        /// <summary>An arrow can't hurt whoever shot it for the first moment, so it doesn't go off on them either.</summary>
        private bool IsMyArcher(CollisionInformation hit)
        {
            var holder = hit.colliderPP.fixTrans.GetComponent<IPlayerIdHolder>();
            return !projectile.canHurtOwner && holder != null && holder.GetPlayerId() == projectile.GetPlayerId();
        }
    }

    /// <summary>Remembers which shot left this smoke, so a Fire arrow doesn't light its own trail.</summary>
    internal sealed class TrailMark : MonoBehaviour
    {
        internal int Shot;
    }
}
