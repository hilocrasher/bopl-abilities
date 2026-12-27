using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Military
{
    /// <summary>Stretches a wire from you to the platform you aim at. Whoever touches it blows up right there.</summary>
    internal sealed class Tripwire : HandAbility
    {
        internal const string Name = "Tripwire";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.15;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Tripwire>(Name, Tuning.Tripwire.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_army"), new Vector2(1.2f, 0f));
            return template;
        }

        protected override void Fire()
        {
            Fix scale = body.fixtrans.Scale, range = Tuning.Tripwire.Range * scale;
            int wall = 1 << LayerMask.NameToLayer("wall");
            RaycastInformation far = Ray.First(body.position, Aim, range, wall, 0), near = Ray.First(body.position, -Aim, (Fix)3L * scale, wall, 0);
            FixTransform? under = physics.IsGrounded() ? physics.getAttachedGround().GetComponent<FixTransform>() : null;
            Vec2 a = near ? near.nearPos : body.position, b = far ? far.nearPos : body.position + Aim * range;
            Wire.Stretch(a, near ? near.pp.fixTrans : under, b, far ? far.pp.fixTrans : null, scale, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class Wire : Device, IWarns, IListens, IWired
    {
        /// <summary>How close to the wire counts as touching it.</summary>
        private static readonly Fix Close = (Fix)0.75;
        private Anchor? first, second;
        private Vec2 a, b;
        private LineRenderer line = null!;

        internal Vec2 A => a;
        internal Vec2 B => b;
        internal bool Armed => age >= Tuning.Tripwire.Arms;

        internal static void Stretch(Vec2 a, FixTransform? onA, Vec2 b, FixTransform? onB, Fix scale, int owner)
        {
            foreach (Wire old in Every<Wire>()) if (old.owner == owner) old.Fry();
            Wire wire = Put<Wire>((a + b) * (Fix)0.5, owner, scale, ("trip_peg", 5), ("trip_peg", 5), ("charge_light", 6), ("charge_light", 6));
            wire.a = a;
            wire.b = b;
            if (onA != null) wire.first = new Anchor(onA, a);
            if (onB != null) wire.second = new Anchor(onB, b);
        }

        protected override void Awake()
        {
            base.Awake();
            line = Parts.Line(gameObject, "wire", 2, AnimationCurve.Constant(0f, 1f, 1f), Like, 4);
        }

        private bool Hidden => first is { Gone: false, Hidden: true } || second is { Gone: false, Hidden: true };

        void IListens.Tell(Signs signs) => signs.Mine(Tripwire.Name, owner, Spot, 0f, (float)(Tuning.Tripwire.Lasts - age));
        void IWarns.Warn(Signs signs)
        {
            if (!Hidden) signs.Line(Tripwire.Name, owner, (Vector2)a, (Vector2)b, (float)Close + 0.8f, Mathf.Max(0f, (float)(Tuning.Tripwire.Arms - age)), (float)(Tuning.Tripwire.Lasts - age), 0.9f);
        }

        public void Fry()
        {
            Puffs.Splash("Wire gone", (Vector2)a, 0.6f * Size, new Color32(0x8A, 0x93, 0xA6, 255), 5, looks[0]);
            Puffs.Splash("Wire gone", (Vector2)b, 0.6f * Size, new Color32(0x8A, 0x93, 0xA6, 255), 5, looks[0]);
            Gone();
        }

        protected override void Tick(Fix dt)
        {
            if (first is { Gone: true } || second is { Gone: true } || age >= Tuning.Tripwire.Lasts) { Fry(); return; }
            bool hidden = Hidden;
            foreach (SpriteRenderer look in looks) look.enabled = !hidden;
            line.enabled = !hidden;
            if (hidden) return;
            if (first is { } one) a = one.Place;
            if (second is { } two) b = two.Place;
            place.position = (a + b) * (Fix)0.5;
            if (Vec2.Distance(a, b) > Tuning.Tripwire.Range * scale * (Fix)1.6) { Fry(); return; } // the platforms drifted apart
            if (!Armed) return;
            foreach (FixTransform body in Crowd.Players())
            {
                if (Crowd.Friends(owner, Crowd.IdOf(body))) continue;
                Fix room = Close * scale + (Fix)0.55 * body.Scale;
                if (Effects.DistanceToLineSquared(body.position, a, b) > room * room) continue;
                Vec2 along = b - a;
                Fix part = Fix.Clamp01(Vec2.Dot(body.position - a, along) / Fix.Max(Vec2.SqrMagnitude(along), (Fix)0.01));
                HeldExplosion.Spawn(a + along * part, Tuning.Tripwire.ExplosionSize * scale, owner, Tripwire.Name);
                Gone();
                return;
            }
        }

        private void LateUpdate()
        {
            Vector2 from = (Vector2)a, to = (Vector2)b, way = (to - from).normalized;
            float born = Mathf.Clamp01(Age / 0.12f), blink = Armed ? 0.5f + 0.5f * Mathf.Sin(Time.time * 7f) : 0f;
            Vector2 end = Vector2.Lerp(from, to, born);
            for (int i = 0; i < 2; i++)
            {
                Vector2 at = i == 0 ? from : end, up = i == 0 ? way : -way;
                looks[i].transform.position = at;
                looks[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg - 90f);
                looks[i].transform.localScale = Vector3.one * Size * 0.9f;
                looks[i + 2].transform.position = at + up * 0.62f * Size;
                looks[i + 2].transform.localScale = Vector3.one * Size * (0.55f + 0.2f * blink);
                looks[i + 2].color = Armed ? Seen(0.4f + 0.6f * blink) : new Color(0.6f, 0.6f, 0.6f, 0.6f);
            }
            line.SetPosition(0, from + way * 0.6f * Size);
            line.SetPosition(1, end - way * 0.6f * Size);
            line.widthMultiplier = 0.13f * Size;
            // Its owner's side sees it well, everybody else has to look closely.
            bool mine = PlayerHandler.Get().GetPlayer(owner) is { IsLocalPlayer: true };
            var tone = Armed ? new Color(1f, 0.25f, 0.22f, mine ? 0.8f : 0.42f + 0.12f * blink) : new Color(0.75f, 0.78f, 0.84f, 0.6f);
            line.startColor = line.endColor = tone;
        }
    }
}
