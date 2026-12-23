using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>Two burning rings that whirl open, flash when something goes through, and shrink away at the end. Only for show.</summary>
    internal sealed class PortalView : MonoBehaviour
    {
        private const float Closing = 0.25f;

        private Portals portals = null!;
        private Transform[] ends = null!;
        private float flash;
        private int trips;

        internal static void AddTo(GameObject template)
        {
            var look = GameAssets.Ability("Growth ray").associatedGameObject.GetComponent<SpriteRenderer>();
            GameObject holder = Parts.Child(template, "Look");
            for (int i = 0; i < 2; i++)
            {
                GameObject end = Parts.Child(holder, i == 0 ? "Near" : "Far");
                Parts.Picture(end, "Ring", Artwork.Portal, look, -3);
                Parts.Picture(end, "Sparks", Artwork.PortalSparks, look, -2);
                Parts.Picture(end, "More sparks", Artwork.PortalSparks, look, -2);
            }
            holder.AddComponent<PortalView>();
        }

        private void Awake()
        {
            portals = GetComponentInParent<Portals>();
            ends = new[] { transform.GetChild(0), transform.GetChild(1) };
        }

        private void LateUpdate()
        {
            if (trips != portals.Trips) { trips = portals.Trips; flash = 1f; }
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);

            float age = (float)portals.Age, left = (float)Tuning.SlingRing.Lasts - age;
            float open = Mathf.Min(Mathf.SmoothStep(0f, 1f, age / (float)Portals.Opening), Mathf.Clamp01(left / Closing));
            float size = (float)portals.Size * open * (1f + 0.12f * flash);
            for (int i = 0; i < 2; i++)
            {
                Transform end = ends[i];
                end.position = (Vector2)(i == 0 ? portals.Near : portals.Far);
                end.localScale = Vector3.one * size;
                float turn = Time.time * (i == 0 ? 1f : -1f);
                end.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, turn * 60f);
                end.GetChild(1).localRotation = Quaternion.Euler(0f, 0f, Time.time * 260f);
                end.GetChild(2).localRotation = Quaternion.Euler(0f, 0f, Time.time * 180f + 70f);
                end.GetChild(2).localScale = Vector3.one * (1.12f + 0.05f * Mathf.Sin(Time.time * 9f));
            }
        }
    }
}
