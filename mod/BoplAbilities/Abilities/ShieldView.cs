using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>The pointer while aiming and the trail in flight. Only for show.</summary>
    internal sealed class ShieldView : MonoBehaviour
    {
        private const float PopTime = 0.16f, PointerReach = 3.1f;

        private Shield shield = null!;
        private SpriteRenderer face = null!, pointer = null!;
        private TrailRenderer trail = null!;
        private float shown;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            Parts.Picture(template, "Pointer", Artwork.Pointer, look, -1);
            var trail = Parts.Child(template, "Trail").AddComponent<TrailRenderer>();
            Parts.Blend(trail, look, -2);
            trail.time = 0.16f;
            trail.minVertexDistance = 0.3f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f);
            trail.startColor = new Color(1f, 1f, 1f, 0.55f);
            trail.endColor = new Color(1f, 1f, 1f, 0f);
            template.AddComponent<ShieldView>();
        }

        private void Awake()
        {
            shield = GetComponent<Shield>();
            face = GetComponent<SpriteRenderer>();
            pointer = transform.Find("Pointer").GetComponent<SpriteRenderer>();
            trail = GetComponentInChildren<TrailRenderer>();
        }

        private void OnEnable()
        {
            shown = 0f;
            trail.emitting = false;
            trail.Clear();
        }

        private void LateUpdate()
        {
            shown += Time.deltaTime;
            bool aiming = shield.Now == Shield.Phase.Aiming;
            float size = Mathf.Abs(transform.lossyScale.y);
            trail.widthMultiplier = 3.4f * size;
            trail.emitting = !aiming && shield.Now != Shield.Phase.Held && !GameTime.IsTimeStopped();

            Vector2 aim = (Vector2)shield.Aim;
            pointer.enabled = aiming;
            if (aiming)
            {
                float pop = Mathf.Clamp01(shown / PopTime);
                float beat = 0.12f * Mathf.Sin(shown * 14f);
                pointer.transform.position = transform.position + (Vector3)(aim * (PointerReach + beat) * size);
                pointer.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, aim));
                pointer.transform.localScale = Vector3.one * pop;
            }
            pointer.color = new Color(1f, 1f, 1f, face.color.a);
        }
    }
}
