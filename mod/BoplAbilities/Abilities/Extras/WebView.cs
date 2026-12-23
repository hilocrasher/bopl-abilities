using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>The thread between the hand and whatever it stuck to. Only for show.</summary>
    internal sealed class WebView : MonoBehaviour
    {
        private const float Life = 0.45f, Width = 0.26f, Wobble = 1.1f;
        private const int Points = 24;

        private LineRenderer line = null!;
        private SpriteRenderer? splat;
        private Transform? hand;
        private FixTransform? caught;
        private Vector2 from, to;
        private Vector3 grip;
        private float age, size;

        internal static void Show(Transform hand, Vector2 to, FixTransform? caught, bool sticks, float size, SpriteRenderer near)
        {
            var view = new GameObject("Web").AddComponent<WebView>();
            view.hand = hand;
            view.from = hand.position;
            view.to = to;
            view.size = size;
            view.caught = caught;
            if (caught != null) view.grip = caught.transform.InverseTransformPoint(to);
            view.line = Parts.Line(view.gameObject, "Thread", Points, AnimationCurve.Constant(0f, 1f, 1f), near, 3);
            if (sticks)
            {
                view.splat = Parts.Picture(view.gameObject, "Splat", Artwork.Web, near, 4);
                view.splat.transform.Rotate(0f, 0f, Random.value * 360f);
            }
            view.LateUpdate();
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            float t = age / Life;
            if (t >= 1f) { Destroy(gameObject); return; }

            if (hand != null && hand.gameObject.activeInHierarchy) from = hand.position;
            if (caught != null && !caught.IsDestroyed && caught.gameObject.activeInHierarchy) to = caught.transform.TransformPoint(grip);

            // It shoots out, snaps tight, and fades.
            float reach = Mathf.Clamp01(t / 0.12f), slack = Wobble * size * Mathf.Pow(1f - t, 5f), fade = Mathf.InverseLerp(1f, 0.65f, t);
            Vector2 way = (to - from) * reach, side = Vector2.Perpendicular(way.normalized);
            for (int i = 0; i < Points; i++)
            {
                float along = i / (Points - 1f);
                line.SetPosition(i, from + way * along + side * (Mathf.Sin(along * 16f + age * 40f) * slack * along * (1f - along)));
            }
            line.widthMultiplier = Width * size;
            line.startColor = line.endColor = new Color(1f, 1f, 1f, fade);
            if (splat == null) return;
            splat.enabled = reach >= 1f;
            splat.transform.position = to;
            splat.transform.localScale = Vector3.one * size * Mathf.Lerp(0.5f, 1.15f, Mathf.InverseLerp(0.12f, 0.25f, t));
            splat.color = new Color(1f, 1f, 1f, fade);
        }
    }
}
