using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// For a moment nothing can hurt you. If something tries, you give it back as a blast around you, bigger the more hits you
    /// took, and may do it again soon. If nothing does, you stood there for nothing and it takes long until the next time.
    /// </summary>
    internal sealed class Payback : CustomAbility, IUntouchable, IBlinkable
    {
        internal const string Name = "Payback";

        private static readonly Fix Most = (Fix)1.6;
        private Fix age, sinceHit, usual, power = Fix.One, lastHit;
        private bool blinked;

        /// <summary>It took a hit.</summary>
        internal bool Hit { get; private set; }
        internal float Age => (float)age;
        internal float SinceHit => (float)sinceHit;
        /// <summary>How big the blast gets: more for every further hit.</summary>
        internal float Power => (float)power;

        internal static GameObject CreateTemplate()
        {
            Payback payback = CreateTemplate<Payback>(Name, Tuning.Payback.Cooldown);
            SuitView.AddTo(payback.gameObject);
            return payback.gameObject;
        }

        protected override void Enter()
        {
            if (usual <= 0L) usual = ability.Cooldown;
            ability.Cooldown = usual;
            age = sinceHit = Fix.Zero;
            Hit = blinked = false;
            power = Fix.One;
            AudioManager.Get().Play("transform1");
        }

        public void OnBlinked() => blinked = true;

        public bool Shrugs(int killer)
        {
            if (!gameObject.activeInHierarchy) return false;
            if (!Hit)
            {
                Hit = true;
                lastHit = age;
                AudioManager.Get().Play("loadLightning");
            }
            else if (age > lastHit && sinceHit < Tuning.Payback.Delay)
            {
                lastHit = age;
                power = Fix.Min(power + Tuning.Payback.More, Most);
            }
            return true;
        }

        public override void UpdateSim(Fix dt)
        {
            if (blinked) { Exit(); return; }
            if (GameTime.IsTimeStoppedFor(PlayerId)) return;
            UpdateAim();
            age += dt;
            if (Hit)
            {
                // The blast comes a blink later, so everybody can see what's about to happen. Its owner is safe until it's over.
                bool before = sinceHit < Tuning.Payback.Delay;
                sinceHit += dt;
                if (before && sinceHit >= Tuning.Payback.Delay)
                {
                    HeldExplosion.Spawn(body.position, Tuning.Payback.ExplosionSize * power * body.fixtrans.Scale, PlayerId, Name);
                    Encore.WentOff?.Invoke(this, body.position, Aim);
                }
                if (sinceHit >= Tuning.Payback.Delay + (Fix)0.25)
                {
                    ability.Cooldown = usual * Tuning.Payback.Reward;
                    Exit();
                    return;
                }
            }
            else if (age >= Tuning.Payback.Lasts) { Exit(); return; }
            StandOrFall(dt, (Fix)0.5);
        }
    }
}
