using System.Collections.Generic;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>A short flash of light along a ray, with rings leaving the hand. Only for show: it never touches the match.</summary>
    internal sealed class BeamView : MonoBehaviour
    {
        private static readonly Color Cyan = new Color32(0x09, 0xED, 0xFA, 0xFF);
        private static readonly AnimationCurve Taper = AnimationCurve.Linear(0f, 1f, 1f, 0.7f);
        private const float Life = 0.24f, Width = 1.0f;
        private static Material? light, grey;

        private readonly List<SpriteRenderer> rings = new List<SpriteRenderer>();
        private LineRenderer line = null!;
        private SpriteRenderer flash = null!;
        private Transform? hand;
        private Vector3[] path = null!;
        private float size, age;

        /// <param name="hand">The beam stays attached to this while the hand kicks back.</param>
        internal static void Show(Transform hand, List<Vec2> points, float size, SpriteRenderer near)
        {
            var view = new GameObject("Repulsor beam").AddComponent<BeamView>();
            view.size = size;
            view.hand = hand;
            view.path = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++) view.path[i] = (Vector2)points[i];
            view.AddLine(near);
            view.flash = view.AddPicture(Artwork.Orb, Color.white, near, 5);
            for (int i = 0; i < 2; i++) view.rings.Add(view.AddPicture(Artwork.Ring, Cyan, near, 4));
            view.LateUpdate();
        }

        private void AddLine(SpriteRenderer near)
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = Light;
            line.positionCount = path.Length;
            line.numCornerVertices = 8;
            line.numCapVertices = 8;
            line.widthCurve = Taper;
            line.sortingLayerID = near.sortingLayerID;
            line.sortingOrder = near.sortingOrder + 3;
        }

        private SpriteRenderer AddPicture(Sprite picture, Color color, SpriteRenderer near, int order)
        {
            var child = new GameObject(picture.name);
            child.transform.SetParent(transform);
            var drawing = child.AddComponent<SpriteRenderer>();
            drawing.sprite = picture;
            drawing.color = color;
            drawing.sharedMaterial = Artwork.Plain;
            drawing.sortingLayerID = near.sortingLayerID;
            drawing.sortingOrder = near.sortingOrder + order;
            return drawing;
        }

        /// <summary>Runs after the glove has moved, so the beam never comes loose from the palm.</summary>
        private void LateUpdate()
        {
            age += Time.deltaTime;
            float t = age / Life;
            if (t >= 1f) { Destroy(gameObject); return; }

            if (hand != null && hand.gameObject.activeInHierarchy) path[0] = hand.position;
            line.SetPositions(path);
            float strength = t < 0.3f ? 1f : Mathf.InverseLerp(1f, 0.3f, t);
            line.widthMultiplier = Width * size * Mathf.Lerp(0.35f, 1f, strength);
            line.startColor = line.endColor = new Color(1f, 1f, 1f, Mathf.Clamp01(strength * 2f));

            flash.transform.position = path[0];
            flash.transform.localScale = Vector3.one * size * 1.15f * strength;

            Vector3 forward = (path[1] - path[0]).normalized;
            for (int i = 0; i < rings.Count; i++)
            {
                rings[i].transform.position = path[0] + forward * (1.1f + i * 1.2f + t * 3f) * size;
                rings[i].transform.right = forward;
                rings[i].transform.localScale = Vector3.one * size * (2.1f - i * 0.6f) * (0.8f + 0.4f * t);
                rings[i].color = new Color(Cyan.r, Cyan.g, Cyan.b, 1f - t * t);
            }
        }

        /// <summary>White core, cyan edge and a soft rim, so the edges stay smooth at any angle.</summary>
        internal static Material Light => light != null ? light : light = Profile(Cyan, Color.white);

        /// <summary>The same line without its power.</summary>
        internal static Material Grey => grey != null ? grey : grey = Profile(new Color32(0x8C, 0x8C, 0x8C, 0xFF), new Color32(0xD8, 0xD8, 0xD8, 0xFF));

        private static Material Profile(Color edge, Color core)
        {
            const int across = 64;
            var profile = new Texture2D(1, across, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            for (int i = 0; i < across; i++)
            {
                float fromEdge = Mathf.Min(i + 0.5f, across - i - 0.5f) / (across / 2f);
                Color color = Color.Lerp(edge, core, Mathf.InverseLerp(0.42f, 0.5f, fromEdge));
                color.a = Mathf.InverseLerp(0f, 0.14f, fromEdge);
                profile.SetPixel(0, i, color);
            }
            profile.Apply();
            return new Material(Artwork.Plain) { mainTexture = profile, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }
    }
}
