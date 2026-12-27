using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// A moving box that hits like one of the game's explosions, minus the bang. The game itself then decides
    /// what happens: slimes die and revive, smoke burns, grenades, mines and missiles go off.
    /// It can't hurt its owner, and it disappears by itself when their ability ends.
    /// </summary>
    internal sealed class Strike : MonoUpdatable, ICollisionCallback
    {
        private static Strike? template;

        private readonly List<int> pushed = new List<int>();
        private DPhysicsBox box = null!;
        private MonoUpdatable owner = null!;
        private Fix pushSpeed;
        private Vec2 pushDirection;

        /// <param name="from">The ability behind it, for a kill feed.</param>
        /// <param name="halfSize">Half the width and half the length of the box, before scaling.</param>
        /// <param name="pushSpeed">How fast a Rock or Shield flies off when it's hit. They don't die to this.</param>
        internal static Strike Begin(MonoUpdatable owner, string from, int playerId, Vec2 halfSize, Fix scale, Fix pushSpeed)
        {
            if (template == null) template = CreateTemplate();
            Strike strike = FixTransform.InstantiateFixed(template, owner.GetComponent<FixTransform>().position);
            strike.owner = owner;
            strike.name = from + " strike";
            strike.pushSpeed = pushSpeed;
            strike.GetComponent<Explosion>().PlayerOwnerId = playerId;
            strike.box.SetExtents(halfSize);
            strike.box.ManualInit();
            strike.box.Scale = scale;
            strike.box.RegisterCollisionCallback(strike);
            return strike;
        }

        private static Strike CreateTemplate()
        {
            GameObject thing = Instantiate(GameAssets.Prefab<Explosion>("XGunExplosion").gameObject, AbilityRegistry.Shelf);
            thing.name = "Strike";
            foreach (Shockwave wave in thing.GetComponentsInChildren<Shockwave>(true)) DestroyImmediate(wave);
            for (int i = thing.transform.childCount - 1; i >= 0; i--) DestroyImmediate(thing.transform.GetChild(i).gameObject);
            foreach (Renderer look in thing.GetComponentsInChildren<Renderer>(true)) look.enabled = false;
            var blast = thing.GetComponent<Explosion>();
            blast.explosionAnimation = null;
            blast.hitBoxActiveOnlyFirstFrame = false;
            blast.canHurtOwner = false;
            blast.cameraShakeTrauma = 0f;
            thing.GetComponent<DPhysicsBox>().manuallyCallInit = true;
            var strike = thing.AddComponent<Strike>();
            strike.HierarchyNumber = blast.HierarchyNumber + 1;
            return strike;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            box = GetComponent<DPhysicsBox>();
        }

        public override void Init() { }

        /// <summary>Puts the box somewhere, with its long side along a direction.</summary>
        internal void Place(Vec2 centre, Vec2 along, Vec2 push)
        {
            pushDirection = push;
            box.position = centre;
            box.up = along;
            box.UpdatePhysicsPositions();
        }

        /// <summary>Another size while it's already there. Half the width and half the length, before scaling.</summary>
        internal void Resize(Vec2 halfSize) => box.SetExtents(halfSize * box.Scale);

        internal bool BelongsTo(MonoUpdatable thing) => owner == thing;

        internal int OwnerId => GetComponent<Explosion>().PlayerOwnerId;

        internal void HurtsOwnerToo() => GetComponent<Explosion>().canHurtOwner = true;

        /// <summary>Off while its owner is frozen in time.</summary>
        internal void SetDeadly(bool on)
        {
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
        }

        internal void End()
        {
            if (!IsDestroyed) Updater.DestroyFix(gameObject);
        }

        public override void UpdateSim(Fix dt)
        {
            if (owner == null || owner.IsDestroyed || !owner.gameObject.activeInHierarchy) End();
        }

        public void OnCollide(CollisionInformation hit)
        {
            if (hit.colliderPP.fixTrans == null || hit.colliderPP.fixTrans.IsDestroyed || pushed.Contains(hit.colliderPP.instanceId)) return;
            // Rock and Shield are the only players made of a solid body. Nothing here kills them, so knock them away.
            var solid = hit.colliderPP.fixTrans.GetComponent<BounceBall>();
            if (solid == null) return;
            pushed.Add(hit.colliderPP.instanceId);
            solid.GetComponent<BoplBody>().velocity = pushDirection * pushSpeed;
            AudioManager.Get().Play("rockBounce");
        }
    }
}
