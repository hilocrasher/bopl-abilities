using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>
    /// A slime that's wrapped in web. It uses the switch the game has for slimes that aren't on the map yet: they
    /// can't walk, jump or use anything, but they still fall, get pushed and die like always.
    /// </summary>
    internal sealed class Wrapped : MonoUpdatable
    {
        /// <summary>Every jump you try gets you out this much sooner.</summary>
        private static readonly Fix Struggle = (Fix)0.14;
        private static Wrapped? template;

        private SlimeController slime = null!;
        private FixTransform place = null!;

        internal SlimeController Slime => slime;
        internal Fix Left { get; private set; }
        internal int Struggles { get; private set; }

        /// <summary>Knocks a player out of the ability they're in, like the Magnet Gun does, and wraps them up.</summary>
        internal static void Up(FixTransform player, Fix strength)
        {
            var slime = player.GetComponent<SlimeController>();
            if (slime == null)
            {
                var form = player.GetComponent<Ability>();
                var body = player.GetComponent<PlayerBody>();
                if (form == null || !form.isPushable || body == null || player.GetComponent<Hulk>() != null) return; // the Hulk just tears it, and it slides off Rock
                slime = form.GetSlimeController();
                player.GetComponent<IAbilityComponent>().ExitAbility(new AbilityExitInfo
                {
                    position = player.position, isFacingRight = true, externalVelocity = body.externalVelocity, selfImposedVelocity = body.selfImposedVelocity,
                });
            }
            if (slime == null || slime.IsDestroyed || !slime.HasSpawned || !slime.gameObject.activeInHierarchy || slime.GetPlayerCollision().IsInvulnerable) return;

            foreach (Wrapped old in FindObjectsOfType<Wrapped>())
                if (old.slime == slime && !old.IsDestroyed) { old.Left = Fix.Max(old.Left, Tuning.WebShot.WrapTime * strength); return; }
            if (template == null) template = CreateTemplate();
            Wrapped web = FixTransform.InstantiateFixed(template, slime.GetPos());
            web.slime = slime;
            web.Left = Tuning.WebShot.WrapTime * strength;
            slime.suppressInput = true;
        }

        private static Wrapped CreateTemplate()
        {
            var thing = new GameObject("Wrapped");
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            WrappedView.AddTo(thing);
            var web = thing.AddComponent<Wrapped>();
            web.HierarchyNumber = 2;
            return web;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            // Dead, or about to come back to life: the game decides about its own switch then.
            if (slime == null || slime.IsDestroyed || !slime.HasSpawned) { Updater.DestroyFix(gameObject); return; }
            place.position = slime.GetPos();
            if (GameTime.IsTimeStoppedFor(slime.playerNumber)) return;
            Left -= dt;
            if (PlayerHandler.Get().GetPlayer(slime.playerNumber).jumpButton_PressedThisFrame()) { Left -= Struggle; Struggles++; }
            slime.suppressInput = Left > 0L;
            if (Left > 0L) return;
            WebPatchView.Splash((Vector2)place.position, (float)slime.body.fixtrans.Scale, slime.GetPlayerSprite());
            Updater.DestroyFix(gameObject);
        }
    }
}
