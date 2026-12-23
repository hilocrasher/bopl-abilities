using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>Draws the glove on top of the game's own slime and points it where the player aims. Only for show.</summary>
    internal sealed class GloveView : MonoBehaviour
    {
        private const float Reach = 0.95f, PalmReach = 1.1f, KickTime = 0.2f, KickBack = 0.7f, RaiseTime = 0.1f;

        private Repulsor repulsor = null!;
        private SpriteRenderer slime = null!, glove = null!, glow = null!;
        private float shown, sinceFired;

        /// <summary>The light in the palm, where the blast leaves the glove.</summary>
        internal Transform Palm => glow.transform;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            var hand = new GameObject("Glove") { layer = template.layer };
            hand.transform.SetParent(template.transform, worldPositionStays: false);
            AddPicture(hand, Artwork.Glove, look, 1);
            var glow = new GameObject("Glow") { layer = template.layer };
            glow.transform.SetParent(hand.transform, worldPositionStays: false);
            glow.transform.localPosition = new Vector3(PalmReach, 0.23f, 0f);
            AddPicture(glow, Artwork.Orb, look, 2);
            hand.AddComponent<GloveView>();
        }

        private static void AddPicture(GameObject on, Sprite picture, SpriteRenderer like, int order)
        {
            var drawing = on.AddComponent<SpriteRenderer>();
            drawing.sprite = picture;
            drawing.sharedMaterial = Artwork.Plain;
            drawing.sortingLayerID = like.sortingLayerID;
            drawing.sortingOrder = like.sortingOrder + order;
        }

        private void Awake()
        {
            repulsor = GetComponentInParent<Repulsor>();
            slime = repulsor.GetComponent<SpriteRenderer>();
            glove = GetComponent<SpriteRenderer>();
            glow = transform.GetChild(0).GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => shown = sinceFired = 0f;

        private void LateUpdate()
        {
            shown += Time.deltaTime;
            if (repulsor.Fired) sinceFired += Time.deltaTime;

            // The game's throwing pose looks left, so flip it when aiming right.
            Transform body = repulsor.transform;
            Vector2 aim = (Vector2)repulsor.Aim;
            Vector3 scale = body.localScale;
            scale.x = Mathf.Abs(scale.x) * (Vector2.Dot(aim, body.right) >= 0f ? -1f : 1f);
            body.localScale = scale;

            float raise = Mathf.SmoothStep(0f, 1f, shown / RaiseTime);
            float kick = repulsor.Fired ? 1f - Mathf.Clamp01(sinceFired / KickTime) : 0f;
            transform.position = Point(raise, kick);
            // The body may be mirrored, which would mirror the glove's turn too, so cancel that out.
            // Aiming left also flips the glove over, so its fingers always point up.
            bool mirrored = scale.x < 0f;
            float turn = Vector2.SignedAngle(body.right, aim);
            transform.localRotation = Quaternion.Euler(0f, 0f, mirrored ? -turn : turn);
            transform.localScale = new Vector3(mirrored ? -1f : 1f, aim.x < 0f ? -1f : 1f, 1f) * Mathf.Lerp(0.5f, 1f, raise);

            float charge = repulsor.Fired ? kick : Mathf.Clamp01(shown / 0.35f) * (0.9f + 0.1f * Mathf.Sin(shown * 24f));
            glow.transform.localScale = Vector3.one * charge * 0.8f;
            glove.color = glow.color = new Color(1f, 1f, 1f, slime.color.a);
        }

        private Vector3 Point(float raise, float kick)
        {
            Transform body = repulsor.transform;
            Vector2 aim = (Vector2)repulsor.Aim;
            float size = Mathf.Abs(body.lossyScale.y);
            return body.position + (Vector3)(aim * (Reach * raise - KickBack * kick) * size) - body.up * 0.2f * size;
        }
    }
}
