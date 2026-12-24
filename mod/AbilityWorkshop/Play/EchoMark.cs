using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>Only for the eyes: a ring that closes where a shot goes off again.</summary>
    internal sealed class EchoMark : MonoBehaviour
    {
        private const float Wide = 3.2f, Narrow = 0.7f;
        private SpriteRenderer ring = null!, core = null!;
        private float lasts, age;

        internal static GameObject Show(Vector2 at, float lasts, int color)
        {
            var mark = new GameObject("Echo mark").AddComponent<EchoMark>();
            mark.transform.position = at;
            mark.lasts = lasts;
            mark.ring = mark.Add(Look.Ring, color, 40);
            mark.core = mark.Add(Look.Dot, color, 41);
            mark.Update();
            return mark.gameObject;
        }

        private SpriteRenderer Add(Sprite picture, int color, int order)
        {
            var part = new GameObject("part").AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = picture;
            part.color = Look.Colors[color];
            part.sortingOrder = order;
            return part;
        }

        private void Update()
        {
            if (!GameTime.IsTimeStopped()) age += Time.deltaTime;
            float done = Mathf.Clamp01(age / lasts);
            ring.transform.localScale = Vector3.one * Mathf.Lerp(Wide, Narrow, done * done);
            core.transform.localScale = Vector3.one * (0.45f + 0.12f * Mathf.Sin(age * 25f));
            ring.color = new Color(ring.color.r, ring.color.g, ring.color.b, Mathf.Lerp(0.35f, 1f, done));
            if (age > lasts + 1f) Destroy(gameObject);
        }
    }
}
