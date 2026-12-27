using System.Collections.Generic;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Abilities.More;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>A ring that switches things off: enemies drop out of their ability and can't use any for a moment, and everything with wires dies.</summary>
    internal sealed class EMP : HandAbility
    {
        internal const string Name = "EMP";

        protected override Fix WindUp => Tuning.EMP.WindUp;
        protected override Fix Recover => (Fix)0.15;
        protected override bool FiresByItself => true;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<EMP>(Name, Tuning.EMP.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_stark"), new Vector2(1.2f, 0f), Artwork.Orb);
            return template;
        }

        internal override Vec2 Pointing => Vec2.up;

        protected override void Fire()
        {
            Pulse.Begin(body.position, body.fixtrans.Scale, PlayerId);
            AudioManager.Get().Play("lightning");
        }
    }

    internal sealed class Pulse : Device, IWarns
    {
        private readonly List<int> done = new List<int>();
        private float untilSpark;

        internal float Radius => (float)Reach;
        private Fix Reach => Fix.Min(age * Tuning.EMP.Speed, Tuning.EMP.Range) * scale;

        internal static void Begin(Vec2 at, Fix scale, int owner) => Put<Pulse>(at, owner, scale, ("emp_ring", 8), ("emp_ring", 7));

        void IWarns.Warn(Signs signs) => signs.Spot(EMP.Name, owner, Spot, Vector2.zero, (float)(Tuning.EMP.Range * scale), 0f, 0.4f, 0.3f);

        protected override void Tick(Fix dt)
        {
            Fix reach = Reach;
            foreach (FixTransform other in Crowd.Players().ToArray())
            {
                int id = Crowd.IdOf(other);
                if (done.Contains(id) || Crowd.Friends(owner, id) || Vec2.Distance(other.position, place.position) > reach) continue;
                done.Add(id);
                Dazed.Hit(other, Tuning.EMP.Daze);
                FixTransform? now = Crowd.Body(id, other.position);
                if (now != null && Crowd.SlimeOf(now) is { } slime) SwitchOff(slime, Tuning.EMP.Dead);
                Static.Cling(id, other.position, scale);
            }
            foreach (Device device in Every<Device>())
                if (device is IWired wires && !Crowd.Friends(owner, device.Owner) && Vec2.Distance(device.GetComponent<FixTransform>().position, place.position) <= reach) wires.Fry();
            // The game's own list has the same order on every computer.
            foreach (MonoUpdatable thing in Updater.updatables.ToArray())
            {
                if (thing is SentryGun gun && !gun.IsDestroyed && !Crowd.Friends(owner, gun.Owner) && Vec2.Distance(gun.Eye, place.position) <= reach) gun.Break(quietly: false);
                if (thing is Shell shell && !shell.IsDestroyed && shell.target >= 0 && !Crowd.Friends(owner, shell.owner) && Vec2.Distance(shell.GetComponent<FixTransform>().position, place.position) <= reach) shell.target = -1;
            }
            if (age >= Tuning.EMP.Range / Tuning.EMP.Speed + (Fix)0.12) Gone();
        }

        /// <summary>Every ability of a slime needs at least this long until it's ready.</summary>
        internal static void SwitchOff(SlimeController slime, Fix seconds)
        {
            Fix[] ready = Recall.Timers(slime);
            for (int i = 0; i < ready.Length && i < slime.abilities.Count; i++)
                ready[i] = Fix.Min(ready[i], Fix.Max(Fix.Zero, slime.abilities[i].GetCooldown() - seconds));
        }

        private void LateUpdate()
        {
            float radius = Radius, gone = Mathf.Clamp01((float)(age * Tuning.EMP.Speed / Tuning.EMP.Range));
            for (int i = 0; i < 2; i++)
            {
                looks[i].transform.localScale = Vector3.one * radius * (i == 0 ? 1f : 0.8f);
                looks[i].transform.rotation = Quaternion.Euler(0f, 0f, Time.time * (i == 0 ? 90f : -120f));
                looks[i].color = Seen((1f - gone * gone) * (i == 0 ? 1f : 0.55f));
            }
            untilSpark -= Time.deltaTime;
            if (untilSpark > 0f || GameTime.IsTimeStopped()) return;
            untilSpark = 0.02f;
            Vector2 a = Random.insideUnitCircle.normalized * radius, b = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(14f, 30f)) * a);
            LightningView.Along(new List<Vec2> { new Vec2((Fix)(Spot.x + a.x), (Fix)(Spot.y + a.y)), new Vec2((Fix)(Spot.x + b.x), (Fix)(Spot.y + b.y)) }, 0.35f, 0.1f, -1, looks[0]);
        }
    }

    /// <summary>Little sparks on somebody whose abilities are off. Only for show.</summary>
    internal sealed class Static : Device
    {
        private float untilSpark;

        internal static void Cling(int player, Vec2 at, Fix scale)
        {
            foreach (Static old in Every<Static>()) if (old.owner == player) { old.age = Fix.Zero; return; }
            Put<Static>(at, player, scale);
        }

        protected override void Tick(Fix dt)
        {
            FixTransform? body = Crowd.Body(owner, place.position);
            if (body == null || age >= Tuning.EMP.Dead) { Gone(); return; }
            place.position = body.position;
        }

        private void LateUpdate()
        {
            untilSpark -= Time.deltaTime;
            if (untilSpark > 0f || GameTime.IsTimeStopped() || PlayerHandler.Get().GetPlayer(owner) is not { isInvisible: false }) return;
            untilSpark = Random.Range(0.08f, 0.2f);
            Vector2 a = Spot + Random.insideUnitCircle.normalized * 1.1f * Size, b = Spot + Random.insideUnitCircle.normalized * 1.5f * Size;
            LightningView.Along(new List<Vec2> { new Vec2((Fix)a.x, (Fix)a.y), new Vec2((Fix)b.x, (Fix)b.y) }, 0.28f * Size, 0.09f, -1, Like);
        }
    }
}
