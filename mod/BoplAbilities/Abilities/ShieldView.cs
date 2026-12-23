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
            Add(template, "Pointer", Artwork.Pointer, look, -1);
            var tail = new GameObject("Trail") { layer = template.layer };
            tail.transform.SetParent(template.transform, worldPositionStays: false);
            var trail = tail.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Artwork.Plain;
            trail.time = 0.16f;
            trail.minVertexDistance = 0.3f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f);
            trail.startColor = new Color(1f, 1f, 1f, 0.55f);
            trail.endColor = new Color(1f, 1f, 1f, 0f);
            trail.sortingLayerID = look.sortingLayerID;
            trail.sortingOrder = look.sortingOrder - 2;
            template.AddComponent<ShieldView>();
        }

        private static void Add(GameObject template, string name, Sprite picture, SpriteRenderer like, int order)
        {
            var part = new GameObject(name) { layer = template.layer };
            part.transform.SetParent(template.transform, worldPositionStays: false);
            var drawing = part.AddComponent<SpriteRenderer>();
            drawing.sprite = picture;
            drawing.sharedMaterial = Artwork.Plain;
            drawing.sortingLayerID = like.sortingLayerID;
            drawing.sortingOrder = like.sortingOrder + order;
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
