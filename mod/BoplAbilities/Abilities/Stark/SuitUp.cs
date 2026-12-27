using System.Collections.Generic;
using BoplAbilities.Abilities.Gear;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Stark
{
    /// <summary>Armor flies in piece by piece. Once it's on, it takes one hit for you and throws its pieces at whoever stands close.</summary>
    internal sealed class SuitUp : CustomAbility
    {
        internal const string Name = "Suit Up";

        private Fix age;
        private SpriteRenderer[] pieces = null!;

        internal static GameObject CreateTemplate()
        {
            SuitUp suit = CreateTemplate<SuitUp>(Name, Tuning.SuitUp.Cooldown);
            foreach (var (picture, _, _) in Armor.Pieces) Parts.Picture(suit.gameObject, picture, Artwork.Gear(picture), suit.GetComponent<SpriteRenderer>(), 2);
            return suit.gameObject;
        }

        protected override void Awake()
        {
            base.Awake();
            pieces = Armor.Find(transform);
        }

        protected override void Enter()
        {
            age = Fix.Zero;
            More.Pose.Stay(this);
            sprite.flipX = Aim.x >= 0L;
            AudioManager.Get().Play("transform1");
        }

        public override void UpdateSim(Fix dt)
        {
            if (GameTime.IsTimeStoppedFor(PlayerId)) return;
            age += dt;
            UpdateAim();
            if (!StandOrFall(dt, (Fix)0.35)) return;
            if (age < Tuning.SuitUp.Dress / Haste) return;
            Armor.Wear(PlayerId, body.position, body.fixtrans.Scale);
            Exit();
        }

        private void LateUpdate()
        {
            float all = (float)(age / (Tuning.SuitUp.Dress / Haste));
            for (int i = 0; i < pieces.Length; i++)
            {
                // One after the other, each from its own side, with a little bump when it arrives.
                float t = Mathf.Clamp01((all - i * 0.17f) / 0.42f), come = 1f - Mathf.Pow(1f - t, 3f);
                Vector2 home = Armor.Pieces[i].home, from = home + Armor.Pieces[i].from * 6f;
                pieces[i].transform.localPosition = Vector2.Lerp(from, home, come);
                pieces[i].transform.localRotation = Quaternion.Euler(0f, 0f, (1f - come) * (i % 2 == 0 ? 260f : -260f));
                pieces[i].transform.localScale = Vector3.one * (t >= 1f ? 1f : 1f + 0.35f * Mathf.Sin(come * Mathf.PI));
                pieces[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 5f) * sprite.color.a);
            }
        }
    }

    /// <summary>The armor somebody wears, whatever ability they use meanwhile. Water and holes still get them.</summary>
    internal sealed class Armor : Device, IListens
    {
        internal static readonly (string picture, Vector2 home, Vector2 from)[] Pieces =
        {
            ("suit_side_l", new Vector2(-0.95f, -0.42f), new Vector2(-1f, -0.2f)), ("suit_side_r", new Vector2(0.95f, -0.42f), new Vector2(1f, -0.2f)),
            ("suit_core", new Vector2(0f, -0.55f), new Vector2(0f, -1f)), ("suit_helmet", new Vector2(0f, 0.2f), new Vector2(0f, 1f)),
        };

        private bool hit, burst;
        private Fix sinceHit;
        private Transform? wearer;

        internal bool Broken => hit;
        internal float Left => (float)(Tuning.SuitUp.Lasts - age);

        internal static SpriteRenderer[] Find(Transform on)
        {
            var found = new SpriteRenderer[Pieces.Length];
            for (int i = 0; i < found.Length; i++) found[i] = on.Find(Pieces[i].picture).GetComponent<SpriteRenderer>();
            return found;
        }

        internal static void Wear(int player, Vec2 at, Fix scale)
        {
            foreach (Armor old in Every<Armor>()) if (old.owner == player && !old.hit) { old.age = Fix.Zero; return; }
            Put<Armor>(at, player, scale, (Pieces[0].picture, 3), (Pieces[1].picture, 3), (Pieces[2].picture, 3), (Pieces[3].picture, 4));
            AudioManager.Get().Play("reload2");
        }

        internal static bool Wears(int player)
        {
            foreach (Armor armor in Every<Armor>()) if (armor.owner == player && !armor.hit) return true;
            return false;
        }

        /// <summary>The game is about to kill somebody. Does their armor take it?</summary>
        internal static bool Takes(PlayerCollision body)
        {
            if (!body.TryGetComponent(out IPlayerIdHolder who)) return false;
            foreach (Armor armor in Every<Armor>())
            {
                if (armor.owner != who.GetPlayerId()) continue;
                armor.hit = true;
                return true;
            }
            return false;
        }

        void IListens.Tell(Signs signs) { if (!hit) signs.Mine(SuitUp.Name, owner, Spot, 0f, Left); }

        protected override void Tick(Fix dt)
        {
            FixTransform? body = Crowd.Body(owner, place.position);
            if (body == null || PlayerHandler.Get().GetPlayer(owner) is not { IsAlive: true }) { Gone(); return; }
            wearer = body.transform;
            place.position = body.position;
            scale = body.Scale;
            if (!hit)
            {
                if (age < Tuning.SuitUp.Lasts) return;
                Fly(4f);
                Gone();
                return;
            }
            if (!burst)
            {
                burst = true;
                Fix reach = Tuning.SuitUp.PushRange * scale;
                foreach (FixTransform other in Crowd.Players().ToArray())
                {
                    Vec2 away = other.position - place.position;
                    Fix far = Vec2.Magnitude(away);
                    if (Crowd.Friends(owner, Crowd.IdOf(other)) || far > reach || far < (Fix)0.1) continue;
                    Crowd.Knock(other, away / far * Tuning.SuitUp.Push);
                }
                Fly(17f);
                AudioManager.Get().Play("debris");
            }
            sinceHit += dt;
            if (sinceHit >= Tuning.SuitUp.Safe) Gone();
        }

        /// <summary>The pieces fly off. Only for show.</summary>
        private void Fly(float fast)
        {
            foreach (var (picture, home, from) in Pieces)
            {
                Puffs.Begin("Armor piece", 0.55f).Add(Artwork.Gear(picture), Spot + home * Size, (from + Random.insideUnitCircle * 0.5f + Vector2.up * 0.4f) * fast, Color.white, Size, 0.55f * Size, looks[0], 6);
            }
            if (fast > 10f) Puffs.Splash("Armor sparks", Spot, Size, new Color32(0xFF, 0xD0, 0x5A, 255), 12, looks[0]);
        }

        private void LateUpdate()
        {
            bool shown = !hit && wearer != null && wearer.gameObject.activeInHierarchy && PlayerHandler.Get().GetPlayer(owner) is { isInvisible: false };
            float ending = Left < 1.2f ? 0.55f + 0.45f * Mathf.Sin(Time.time * 28f) : 1f;
            for (int i = 0; i < looks.Length; i++)
            {
                looks[i].enabled = shown;
                if (!shown) continue;
                Transform on = wearer!;
                looks[i].transform.position = on.position + on.rotation * (Pieces[i].home * Size);
                looks[i].transform.rotation = on.rotation;
                looks[i].transform.localScale = Vector3.one * Size;
                looks[i].color = Seen(ending);
            }
        }
    }
}
