using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// The ball of web on its way. It's the body of the game's grenade without the bomb, so Gust, holes, Time Stop,
    /// the Magnet Gun, portals and the rest treat it like anything else that was thrown.
    /// </summary>
    internal sealed class WebBall : MonoUpdatable, ICollisionCallback
    {
        /// <summary>What's left of the speed of a loose thing it hits.</summary>
        private static readonly Fix Slowed = (Fix)0.15;
        private static readonly Fix Weight = (Fix)0.25;
        /// <summary>Small enough that a level shot doesn't land right at your own feet.</summary>
        private static readonly Fix Radius = (Fix)0.55;
        private static WebBall? template;

        /// <summary>Public, so copies from the Duplicator have it too.</summary>
        public int owner;

        private BoplBody body = null!;
        private bool spent;

        internal static void Throw(Vec2 at, Vec2 velocity, Fix scale, int owner)
        {
            if (template == null) template = CreateTemplate();
            WebBall ball = FixTransform.InstantiateFixed(template, at);
            ball.owner = owner;
            ball.GetComponent<Item>().OwnerId = owner;
            ball.body.StartVelocity = velocity;
            var circle = ball.GetComponent<DPhysicsCircle>();
            circle.radius = Radius;
            circle.ManualInit();
            circle.Scale = scale;
        }

        private static WebBall CreateTemplate()
        {
            Grenade like = GameAssets.Prefab<Grenade>("Grenade");
            GameObject thing = Instantiate(like.gameObject, AbilityRegistry.Shelf);
            thing.name = "Web ball";
            DestroyImmediate(thing.GetComponent<GrenadeExplode>());
            DestroyImmediate(thing.GetComponent<Grenade>());
            thing.GetComponent<BoplBody>().gravityScale = Weight;
            // Grenades come back down from the sky much later. Webs shouldn't rain on anybody.
            var limits = thing.GetComponent<DestroyIfOutsideSceneBounds>();
            limits.DoNotDestroyUp = false;
            limits.UpEffect = null;
            WebBallView.AddTo(thing);
            var ball = thing.AddComponent<WebBall>();
            ball.HierarchyNumber = 1;
            return ball;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            body = GetComponent<BoplBody>();
            GetComponent<DPhysicsCircle>().RegisterCollisionCallback(this);
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt) { }

        public void OnCollide(CollisionInformation hit)
        {
            FixTransform it = hit.colliderPP.fixTrans;
            if (spent || body.IsBeingHeld() || it == null || it.IsDestroyed || it.GetComponent<WebBall>() != null) return;
            bool player = hit.layer == LayerMask.NameToLayer("Player");
            if (player && it.GetComponent<IPlayerIdHolder>() is { } holder && holder.GetPlayerId() == owner) return;

            var loose = it.GetComponent<BoplBody>();
            if (it.gameObject.Is(Tag.Platform)) WebPatch.Stick(hit.contactPoint, it, body.Scale, owner);
            else if (loose != null) loose.velocity *= Slowed; // also Rock and Shield, which can't be wrapped
            else if (player) Wrapped.Up(it, body.Scale);
            else return;

            spent = true;
            WebPatchView.Splash((Vector2)hit.contactPoint, (float)body.Scale, GetComponent<SpriteRenderer>());
            AudioManager.Get().Play("hookshotOnHit");
            Updater.DestroyFix(gameObject);
        }
    }
}
