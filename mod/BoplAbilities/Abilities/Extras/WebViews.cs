using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>A round ball of web that stretches as it flies and loses a few drops. Only for show.</summary>
    internal sealed class WebBallView : MonoBehaviour
    {
        private const float DropEvery = 0.035f;
        private BoplBody body = null!;
        private SpriteRenderer look = null!;
        private Transform ball = null!;
        private float untilDrop, turned;

        internal static void AddTo(GameObject template)
        {
            // The game's own picture is hidden, not empty: it says how to sort ours, and black holes break it into bits.
            var look = template.GetComponent<SpriteRenderer>();
            look.sprite = Artwork.WebBall;
            look.enabled = false;
            Parts.Picture(template, "Ball", Artwork.WebBall, look, 1);
            template.AddComponent<WebBallView>();
        }

        private void Awake()
        {
            body = GetComponent<BoplBody>();
            look = GetComponent<SpriteRenderer>();
            ball = transform.Find("Ball");
        }

        private void LateUpdate()
        {
            if (!body.HasBeenInitialized) return;
            var speed = (Vector2)body.velocity;
            float fast = Mathf.Clamp01(speed.magnitude / 60f);
            ball.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(speed.y, speed.x) * Mathf.Rad2Deg);
            ball.localScale = new Vector3(1f + 0.28f * fast, 1f - 0.16f * fast, 1f);
            untilDrop -= Time.deltaTime;
            if (untilDrop > 0f || fast < 0.15f || GameTime.IsTimeStopped()) return;
            untilDrop = DropEvery;
            turned += 2.4f;
            float size = (float)body.Scale;
            Vector2 side = Vector2.Perpendicular(speed.normalized) * Mathf.Sin(turned) * 0.4f * size;
            Puffs.Begin("Web drop", 0.3f).Add(Artwork.Dot, (Vector2)transform.position - speed.normalized * 0.9f * size + side, speed * 0.15f, new Color(1f, 1f, 1f, 0.9f), 0.42f * size, 0f, look, 0);
        }
    }

    /// <summary>The web on a platform: half of it is hidden behind the ground it sticks to. Only for show.</summary>
    internal sealed class WebPatchView : MonoBehaviour
    {
        private WebPatch patch = null!;
        private SpriteRenderer web = null!;
        private float age;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Threads", Artwork.WebPatch, like, -1);
            template.AddComponent<WebPatchView>();
        }

        private void Awake()
        {
            patch = GetComponent<WebPatch>();
            web = transform.GetChild(0).GetComponent<SpriteRenderer>();
            web.enabled = false;
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            float left = (float)patch.Left, size = (float)patch.Size;
            web.enabled = !patch.Hidden;
            // Splats a bit too wide first, then settles.
            float grow = Mathf.Min(1f, age / 0.08f), wobble = Mathf.Exp(-age * 9f) * Mathf.Sin(age * 38f) * 0.22f;
            web.transform.localScale = new Vector3(grow * (1f + wobble), grow * (1f - wobble), 1f) * size;
            web.transform.rotation = Quaternion.FromToRotation(Vector3.up, (Vector2)patch.Up);
            web.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.6f));
        }

        /// <summary>Bits of web that fly off when it hits or tears.</summary>
        internal static void Splash(Vector2 at, float size, SpriteRenderer near)
        {
            Puffs puffs = Puffs.Begin("Web splash", 0.35f);
            for (int i = 0; i < 9; i++)
            {
                float turn = (i + Random.value * 0.6f) / 9f * 2f * Mathf.PI;
                puffs.Add(Artwork.Dot, at, new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * Random.Range(8f, 17f) * size, Color.white, Random.Range(0.3f, 0.6f) * size, 0f, near, 6);
            }
        }
    }

    /// <summary>The web around a slime. It shakes when they fight it. Only for show.</summary>
    internal sealed class WrappedView : MonoBehaviour
    {
        private Wrapped wrapped = null!;
        private SpriteRenderer web = null!;
        private float age, shake;
        private int struggles;
        private bool sorted;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Cocoon", Artwork.Cocoon, like, 5);
            template.AddComponent<WrappedView>();
        }

        private void Awake()
        {
            wrapped = GetComponent<Wrapped>();
            web = transform.GetChild(0).GetComponent<SpriteRenderer>();
            web.enabled = false;
        }

        private void LateUpdate()
        {
            SlimeController slime = wrapped.Slime;
            if (slime == null || slime.IsDestroyed) { web.enabled = false; return; }
            SpriteRenderer body = slime.GetPlayerSprite();
            if (!sorted) { sorted = true; web.sortingLayerID = body.sortingLayerID; web.sortingOrder = body.sortingOrder + 5; }
            web.enabled = slime.gameObject.activeInHierarchy;
            age += Time.deltaTime;
            if (struggles != wrapped.Struggles) { struggles = wrapped.Struggles; shake = 1f; }
            shake = Mathf.Max(0f, shake - Time.deltaTime * 4f);
            float size = Mathf.Abs(slime.transform.lossyScale.y) * (1f + 0.5f * Mathf.Exp(-age * 14f)), wiggle = 0.12f * Mathf.Sin(Time.time * 9f) + shake * Mathf.Sin(Time.time * 60f);
            transform.position = slime.transform.position;
            web.transform.rotation = slime.transform.rotation * Quaternion.Euler(0f, 0f, wiggle * 9f);
            web.transform.localScale = new Vector3(1f + 0.06f * wiggle, 1f - 0.06f * wiggle, 1f) * size;
            web.color = new Color(1f, 1f, 1f, body.color.a);
        }
    }
}
