using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>You turn into a ghost and glide where you aim, through platforms and through everything that kills. Only water still gets you. Whoever you scare when you come out is thrown off their feet.</summary>
    internal sealed class Phase : CustomAbility, IUntouchable, IBlinkable
    {
        internal const string Name = "Phase";
        private static readonly Fix Turning = (Fix)0.16, Shortest = (Fix)0.15;

        private Fix age;
        private bool blinked, letGo;

        internal float Age => (float)age;
        internal float Left => (float)(Tuning.Phase.Lasts - age);

        internal static GameObject CreateTemplate()
        {
            Phase phase = CreateTemplate<Phase>(Name, Tuning.Phase.Cooldown);
            GhostView.AddTo(phase.gameObject);
            return phase.gameObject;
        }

        protected override void Enter()
        {
            age = Fix.Zero;
            blinked = letGo = false;
            physics.UnGround(nullRotation: true, playSoundEffect: false);
            body.selfImposedVelocity = Aim * Tuning.Phase.Speed * Haste * (Fix)0.6;
            AudioManager.Get().Play("transform1");
        }

        public void OnBlinked() => blinked = true;

        public bool Shrugs(int killer) => gameObject.activeInHierarchy;

        public override void UpdateSim(Fix dt)
        {
            if (blinked) { Exit(); return; }
            if (GameTime.IsTimeStoppedFor(PlayerId)) return;
            UpdateAim();
            if (!ButtonHeld) letGo = true;
            age += dt;
            if (age >= Tuning.Phase.Lasts || letGo && age >= Shortest) { Exit(); return; }
            body.selfImposedVelocity += (Aim * Tuning.Phase.Speed * Haste - body.selfImposedVelocity) * Turning;
        }

        private void Boo(Vec2 at)
        {
            Fix scale = body.fixtrans.Scale, reach = Tuning.Phase.BooRange * scale;
            bool any = false;
            foreach (FixTransform other in Crowd.Players().ToArray())
            {
                if (Crowd.Friends(PlayerId, Crowd.IdOf(other)) || Vec2.Distance(other.position, at) > reach) continue;
                Vec2 away = Vec2.NormalizedSafe(other.position - at + new Vec2(Fix.Zero, (Fix)1.2));
                Crowd.Knock(other, away * Tuning.Phase.Boo);
                any = true;
            }
            GhostView.Boo((Vector2)at, (float)reach, any, sprite);
            if (any) AudioManager.Get().Play("swapIndicator");
        }

        /// <summary>Inside a platform it comes out at the nearest edge.</summary>
        public override void ExitAbility(AbilityExitInfo exit)
        {
            if (exit.isDead) { base.ExitAbility(exit); return; }
            exit.position = body.position;
            exit.radius = physics.radius;
            exit.isGrounded = false;
            exit.selfImposedVelocity = body.selfImposedVelocity * (Fix)0.7;
            exit.externalVelocity = body.externalVelocity;
            exit.isFacingRight = Aim.x >= 0L;
            exit.lastSprite = ExitPose;
            Landing.Place(ref exit, null, Fix.Zero);
            if (!blinked) Boo(exit.position);
            physics.gravity_modifier = Fix.One;
            ability.ExitAbility(exit);
        }
    }
}
