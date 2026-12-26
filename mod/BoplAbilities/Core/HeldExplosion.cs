using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>Sets off one of the game's real explosions. During Time Stop it hangs in the air and goes off when time resumes.</summary>
    internal sealed class HeldExplosion : MonoUpdatable
    {
        private static HeldExplosion? template;
        private static Explosion? grenadeExplosion;

        private FixTransform place = null!;
        private Fix size, shove;
        private int owner;
        private string from = "";

        /// <param name="from">The ability behind it, so that a kill feed doesn't take it for a grenade.</param>
        /// <param name="shove">How hard it pushes platforms, compared with the game's own blasts. Many small ones add up.</param>
        internal static void Spawn(Vec2 at, Fix size, int owner, string from, Fix? shove = null)
        {
            if (template == null) template = CreateTemplate();
            HeldExplosion held = FixTransform.InstantiateFixed(template, at);
            held.size = size;
            held.owner = owner;
            held.shove = shove ?? Fix.One;
            held.from = from;
            held.transform.localScale = Vector3.one * (float)size;
        }

        private static HeldExplosion CreateTemplate()
        {
            var thing = new GameObject("Held blast");
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            var orb = thing.AddComponent<SpriteRenderer>();
            orb.sprite = Artwork.Orb;
            orb.sharedMaterial = Artwork.Plain;
            var look = GrenadeExplosion.GetComponent<SpriteRenderer>();
            orb.sortingLayerID = look.sortingLayerID;
            orb.sortingOrder = look.sortingOrder;
            var held = thing.AddComponent<HeldExplosion>();
            held.HierarchyNumber = 1;
            return held;
        }

        private static Explosion GrenadeExplosion =>
            grenadeExplosion != null ? grenadeExplosion : grenadeExplosion = GameAssets.Prefab<Explosion>("XGunExplosion");

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
        }

        public override void Init() { }

        public override void UpdateSim(Fix SimDeltaTime)
        {
            if (GameTime.IsTimeStopped()) return;
            Explosion explosion = FixTransform.InstantiateFixed(GrenadeExplosion, place.position);
            explosion.GetComponent<IPhysicsCollider>().Scale = size;
            explosion.PlayerOwnerId = owner;
            if (shove != Fix.One) foreach (Shockwave wave in explosion.GetComponents<Shockwave>()) wave.platformForce *= shove; // it has two of them
            explosion.name = from + " blast";
            Updater.DestroyFix(gameObject);
        }
    }
}
