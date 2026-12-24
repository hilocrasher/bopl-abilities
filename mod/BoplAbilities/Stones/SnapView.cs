using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Stones
{
    /// <summary>
    /// A golden glove rises above the slime and the six stones circle in, so everybody can see what's coming and
    /// stop it. Then a flash, and dust that blows away. Only for show.
    /// </summary>
    internal sealed class SnapView : MonoBehaviour
    {
        /// <summary>The fingertips, measured from the middle of a normal slime.</summary>
        internal static readonly Vector2 HandAt = new Vector2(0f, 5.4f);
        private static readonly Color Violet = new Color32(0xC9, 0xA2, 0xFF, 0xFF), Gold = new Color32(0xFF, 0xF1, 0xB0, 0xFF);
        private const float Turn = 62f, SinkTime = 0.3f, Big = 2.1f;
        /// <summary>From the wrist to the fingertips in the glove's own picture.</summary>
        private static readonly Vector2 Fingers = new Vector2(1.25f, 0.42f) * Big;

        private StoneRound.Hand hand = null!;
        private FixTransform slime = null!;
        private Transform glove = null!, inner = null!, outer = null!;
        private readonly SpriteRenderer[] gems = new SpriteRenderer[Six.Count];
        private int snapsBefore;
        private float shown, sinking, turned;

        internal static void Raise(StoneRound.Hand hand, FixTransform slime)
        {
            foreach (SnapView old in FindObjectsOfType<SnapView>()) if (old.hand == hand) Destroy(old.gameObject);
            var view = new GameObject("Snap").AddComponent<SnapView>();
            view.hand = hand;
            view.slime = slime;
            view.snapsBefore = hand.Snaps;
            SpriteRenderer like = slime.GetComponent<SlimeController>().GetPlayerSprite();
            view.outer = Parts.Picture(view.gameObject, "Outer", Artwork.Dot, like, 8).transform;
            view.outer.GetComponent<SpriteRenderer>().color = Violet;
            view.inner = Parts.Picture(view.gameObject, "Inner", Artwork.Dot, like, 9).transform;
            view.inner.GetComponent<SpriteRenderer>().color = Gold;
            view.glove = Parts.Picture(view.gameObject, "Glove", Artwork.SnapGlove, like, 10).transform;
            for (int i = 0; i < Six.Count; i++) view.gems[i] = Parts.Picture(view.gameObject, "Gem", Artwork.Gems[i], like, 11);
            // In front of the ability icons around the slime.
            foreach (AbilityReadyIndicator icon in slime.GetComponent<SlimeController>().AbilityReadyIndicators)
                if (icon != null && icon.GetSpriteRen() is { } front && front != null)
                    foreach (SpriteRenderer part in view.GetComponentsInChildren<SpriteRenderer>()) { part.sortingLayerID = front.sortingLayerID; part.sortingOrder = front.sortingOrder + 10 + (part.transform.GetSiblingIndex() + 1) / 2; }
            view.LateUpdate();
        }

        private void LateUpdate()
        {
            bool there = slime != null && !slime.IsDestroyed && slime.gameObject.activeInHierarchy, snapped = hand.Snaps != snapsBefore;
            if (!there) { Destroy(gameObject); return; }
            float dt = Time.deltaTime, size = (float)slime!.Scale, charge = snapped ? 1f : Mathf.Clamp01((float)(hand.Charge / Tuning.Snap.WindUp));
            if (snapped || hand.Charge <= 0L) sinking += dt; else shown += dt;
            float up = Mathf.SmoothStep(0f, 1f, shown / 0.18f) * (1f - Mathf.Clamp01(sinking / SinkTime));
            if (sinking >= SinkTime) { Destroy(gameObject); return; }

            transform.position = (Vector2)slime.position;
            transform.localScale = Vector3.one * size;
            // The wrist sits so that the fingertips end up right above the slime. A shiver before, a kick after.
            float shiver = snapped ? 0f : charge * charge * 0.06f;
            Vector2 tips = HandAt * Mathf.Lerp(0.35f, 1f, up) + new Vector2(Mathf.Sin(Time.time * 70f), Mathf.Cos(Time.time * 63f)) * shiver;
            float angle = Turn + (snapped ? -24f * (1f - sinking / SinkTime) : 0f);
            Vector2 reach = Quaternion.Euler(0f, 0f, angle) * Fingers;
            glove.localRotation = Quaternion.Euler(0f, 0f, angle);
            glove.localPosition = tips - reach * up;
            glove.localScale = Vector3.one * up * Big;

            turned += dt * Mathf.Lerp(3f, 13f, charge);
            for (int i = 0; i < gems.Length; i++)
            {
                float turn = turned + i * 2f * Mathf.PI / gems.Length, far = Mathf.Lerp(5.5f, 1.4f, charge * charge);
                gems[i].enabled = !snapped;
                gems[i].transform.localPosition = tips + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
                gems[i].transform.localScale = Vector3.one * 0.95f * up;
            }
            float beat = snapped ? 0f : charge * (0.92f + 0.08f * Mathf.Sin(Time.time * 30f));
            outer.localPosition = inner.localPosition = tips;
            outer.localScale = Vector3.one * beat * 3.6f;
            inner.localScale = Vector3.one * beat * 2f;
        }

        internal static void Flash(Vector2 at, float size, SpriteRenderer near)
        {
            Puffs puffs = Puffs.Begin("Snap flash", 0.5f);
            puffs.Add(Artwork.Dot, at, Vector2.zero, new Color(Violet.r, Violet.g, Violet.b, 0.55f), 1f * size, 14f * size, near, 12);
            puffs.Add(Artwork.Bang, at, Vector2.zero, Color.white, 0.9f * size, 2f * size, near, 14);
            for (int i = 0; i < 18; i++) puffs.Add(Artwork.Dot, at, Spread(i / 18f) * (i % 2 == 0 ? 24f : 15f) * size, Six.Colors[i % Six.Count], 0.8f * size, 0f, near, 13);
        }

        /// <summary>Specks across the whole thing that drift up and away.</summary>
        internal static void Dust(FixTransform thing, SpriteRenderer near)
        {
            var picture = thing.GetComponentInChildren<SpriteRenderer>();
            if (picture == null) return;
            Bounds area = picture.bounds;
            var color = Color.Lerp(new Color32(0x9A, 0x7B, 0x62, 0xFF), Color.white, 0.25f);
            int count = Mathf.Clamp((int)(area.size.x * area.size.y * 0.6f), 8, 40);
            Puffs puffs = Puffs.Begin("Dust", 1.1f);
            for (int i = 0; i < count; i++)
            {
                var spot = new Vector2(Random.Range(area.min.x, area.max.x), Random.Range(area.min.y, area.max.y));
                puffs.Add(Artwork.Dot, spot, new Vector2(Random.Range(3f, 9f), Random.Range(1f, 5f)), Color.Lerp(color, Color.black, Random.value * 0.3f), Random.Range(0.25f, 0.6f), 0f, near, 4);
            }
        }

        private static Vector2 Spread(float turn) => new Vector2(Mathf.Cos(turn * 2f * Mathf.PI), Mathf.Sin(turn * 2f * Mathf.PI));
    }
}
