using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>Draws the glove on top of the game's own slime and points it where the player aims. Only for show.</summary>
    internal sealed class GloveView : MonoBehaviour
    {
        private const float Reach = 0.95f, KickTime = 0.2f, KickBack = 0.7f, RaiseTime = 0.1f;

        private HandAbility ability = null!;
        private SpriteRenderer slime = null!, glove = null!, glow = null!;
        private float shown, sinceFired, sinceReady;

        /// <summary>The light in the palm, where the blast leaves the glove.</summary>
        internal Transform Palm => glow.transform;

        /// <param name="palm">Where things leave the hand, measured from the wrist.</param>
        internal static void AddTo(GameObject template, Sprite picture, Vector2 palm, Sprite? light = null)
        {
            var look = template.GetComponent<SpriteRenderer>();
            GameObject hand = Parts.Picture(template, "Glove", picture, look, 1).gameObject;
            Parts.Picture(hand, "Glow", light!, look, 2).transform.localPosition = palm;
            hand.AddComponent<GloveView>();
        }

        private void Awake()
        {
            ability = GetComponentInParent<HandAbility>();
            slime = ability.GetComponent<SpriteRenderer>();
            glove = GetComponent<SpriteRenderer>();
            glow = transform.GetChild(0).GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => shown = sinceFired = sinceReady = 0f;

        private void LateUpdate()
        {
            shown += Time.deltaTime;
            if (ability.Fired) sinceFired += Time.deltaTime;

            // The game's throwing pose looks left, so flip it when aiming right.
            Transform body = ability.transform;
            Vector2 aim = (Vector2)ability.Pointing;
            Vector3 scale = body.localScale;
            scale.x = Mathf.Abs(scale.x) * (Vector2.Dot(aim, body.right) >= 0f ? -1f : 1f);
            body.localScale = scale;

            float raise = Mathf.SmoothStep(0f, 1f, shown / RaiseTime);
            float kick = ability.Fired ? 1f - Mathf.Clamp01(sinceFired / KickTime) : 0f;
            transform.position = Point(raise, kick);
            // The body may be mirrored, which would mirror the glove's turn too, so cancel that out.
            // Aiming left also flips the glove over, so its fingers always point up.
            bool mirrored = scale.x < 0f;
            float turn = Vector2.SignedAngle(body.right, aim);
            transform.localRotation = Quaternion.Euler(0f, 0f, mirrored ? -turn : turn);
            transform.localScale = new Vector3(mirrored ? -1f : 1f, aim.x < 0f ? -1f : 1f, 1f) * Mathf.Lerp(0.5f, 1f, raise);

            // The light grows until it can go off, and jumps up once when it is ready.
            float ready = Mathf.Min(Mathf.Clamp01(shown / 0.35f), ability.Charge);
            sinceReady = ability.Charge < 1f ? 0f : sinceReady + Time.deltaTime;
            float jump = ability.WindsUpSlowly && ability.Charge >= 1f ? 0.45f * Mathf.Clamp01(1f - sinceReady / 0.18f) : 0f;
            float charge = ability.Fired ? kick : ready * (0.9f + 0.1f * Mathf.Sin(shown * 24f)) + jump;
            glow.transform.localScale = Vector3.one * charge * 0.8f;
            glove.color = glow.color = new Color(1f, 1f, 1f, slime.color.a);
        }

        private Vector3 Point(float raise, float kick)
        {
            Transform body = ability.transform;
            Vector2 aim = (Vector2)ability.Pointing;
            float size = Mathf.Abs(body.lossyScale.y);
            return body.position + (Vector3)(aim * (Reach * raise - KickBack * kick) * size) - body.up * 0.2f * size;
        }
    }
}
