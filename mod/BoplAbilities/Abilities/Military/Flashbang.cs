using BoplAbilities.Abilities.Gear;
using BoplAbilities.Abilities.Stark;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Military
{
    /// <summary>Bounces, then blinds every enemy who can see it. They drop out of their ability and can't do anything for a moment.</summary>
    internal sealed class Flashbang : HandAbility
    {
        internal const string Name = "Flashbang";

        protected override Fix WindUp => (Fix)0.05;
        protected override Fix Recover => (Fix)0.1;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<Flashbang>(Name, Tuning.Flashbang.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_army"), new Vector2(1.2f, 0f));
            return template;
        }

        protected override void Fire()
        {
            FlashCan.Throw(Thrown.Hand(body.position, Aim, body.fixtrans.Scale), Aim * Tuning.Flashbang.Speed * Haste, body.fixtrans.Scale, PlayerId);
            AudioManager.Get().Play("throwSmallItem");
        }
    }

    internal sealed class FlashCan : Thrown, IWarns
    {
        private static FlashCan? template;
        private Fix age;

        internal static void Throw(Vec2 at, Vec2 velocity, Fix scale, int owner)
        {
            if (template == null)
            {
                template = Template<FlashCan>("Flash can", Fix.One);
                More.BallView.AddTo(template.gameObject, Artwork.Gear("flash_can"), More.BallView.Spin.Round, null);
            }
            Throw(template, at, velocity, scale, (Fix)0.45, owner);
        }

        void IWarns.Warn(Signs signs) => signs.Spot(Flashbang.Name, owner, (Vector2)place.position, (Vector2)Speed, (float)(Tuning.Flashbang.Range * Scale), Mathf.Max(0f, (float)(Tuning.Flashbang.Fuse - age) - 0.05f), (float)(Tuning.Flashbang.Fuse - age) + 0.1f, 0.35f);

        protected override void Touch(CollisionInformation hit, FixTransform it)
        {
            if (IsDeadly(hit) || IsPlayer(hit) && !Crowd.Friends(owner, Crowd.IdOf(it))) Flash();
        }

        public override void UpdateSim(Fix dt)
        {
            if (spent || GameTime.IsTimeStopped() || body.IsBeingHeld()) return;
            age += dt;
            if (age >= Tuning.Flashbang.Fuse) Flash();
        }

        private void Flash()
        {
            Vec2 at = body.position;
            Fix range = Tuning.Flashbang.Range * Scale;
            foreach (FixTransform other in Crowd.Players().ToArray())
            {
                int id = Crowd.IdOf(other);
                Fix far = Vec2.Distance(other.position, at);
                if (Crowd.Friends(owner, id) || far > range || !Crowd.Sees(at, other.position) || Wall.Between(at, other.position)) continue;
                Fix seconds = Tuning.Flashbang.Daze * (Fix.One - (Fix)0.55 * far / range);
                Dazed.Hit(other, seconds);
                if (GameLobby.isOnlineGame && PlayerHandler.Get().GetPlayer(id) is { IsLocalPlayer: true }) Whiteout.Show((float)seconds);
            }
            FlashView.Show((Vector2)at, (float)range);
            AudioManager.Get().Play("explosion");
            Gone();
        }
    }

    /// <summary>The flash itself. Only for show.</summary>
    internal sealed class FlashView : MonoBehaviour
    {
        private SpriteRenderer glow = null!, star = null!;
        private float age, range;

        internal static void Show(Vector2 at, float range)
        {
            var view = new GameObject("Flash").AddComponent<FlashView>();
            view.transform.position = at;
            view.range = range;
            view.glow = Parts.Picture(view.gameObject, "glow", Artwork.Gear("flash_glow"), Device.Like, 18);
            view.star = Parts.Picture(view.gameObject, "star", Artwork.Gear("flash_star"), Device.Like, 19);
            view.LateUpdate();
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            float t = age / 0.5f;
            if (t >= 1f) { Destroy(gameObject); return; }
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 5f), 3f);
            glow.transform.localScale = Vector3.one * range * 0.62f * open;
            glow.color = new Color(1f, 1f, 1f, 0.95f * (1f - t) * (1f - t));
            star.transform.localScale = Vector3.one * range * 0.28f * open * (1f - 0.5f * t);
            star.transform.rotation = Quaternion.Euler(0f, 0f, 20f * t);
            star.color = new Color(1f, 1f, 1f, 1f - t);
        }
    }

    /// <summary>What a blinded player sees at their own computer: white, then the map again. Only for show.</summary>
    internal sealed class Whiteout : MonoBehaviour
    {
        private UnityEngine.UI.Image white = null!;
        private float left, all;

        internal static void Show(float seconds)
        {
            var thing = new GameObject("Whiteout", typeof(Canvas));
            var canvas = thing.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var view = thing.AddComponent<Whiteout>();
            view.white = new GameObject("white").AddComponent<UnityEngine.UI.Image>();
            view.white.transform.SetParent(thing.transform, false);
            view.white.rectTransform.anchorMin = Vector2.zero;
            view.white.rectTransform.anchorMax = Vector2.one;
            view.white.rectTransform.sizeDelta = Vector2.zero;
            view.white.raycastTarget = false;
            view.left = view.all = Mathf.Max(0.3f, seconds);
        }

        private void Update()
        {
            left -= Time.unscaledDeltaTime;
            if (left <= 0f) { Destroy(gameObject); return; }
            white.color = new Color(1f, 1f, 1f, 0.93f * Mathf.Clamp01(left / all * 1.6f));
        }
    }
}
