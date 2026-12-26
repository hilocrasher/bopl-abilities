using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>A bubble of air where leaves, pebbles and drops float up instead of down, between chunky arrows. Only for show.</summary>
    internal sealed class FlipView : MonoBehaviour
    {
        private const int Bits = 18, Arrows = 5;
        private FlipZone zone = null!;
        private SpriteRenderer ring = null!, field = null!;
        private readonly SpriteRenderer[] bits = new SpriteRenderer[Bits], arrows = new SpriteRenderer[Arrows];

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Field", Artwork.Dot, like, -9);
            Parts.Picture(template, "Ring", Artwork.FlipRing, like, -8);
            Sprite[] kinds = { Artwork.Leaf, Artwork.Pebble, Artwork.Leaf, Artwork.Drop };
            for (int i = 0; i < Arrows; i++) Parts.Picture(template, "Arrow", Artwork.UpArrow, like, -7);
            for (int i = 0; i < Bits; i++) Parts.Picture(template, "Bit", kinds[i % kinds.Length], like, i % 3 == 0 ? 5 : -6);
            template.AddComponent<FlipView>();
        }

        private void Awake()
        {
            zone = GetComponent<FlipZone>();
            field = transform.GetChild(0).GetComponent<SpriteRenderer>();
            ring = transform.GetChild(1).GetComponent<SpriteRenderer>();
            for (int i = 0; i < Arrows; i++) arrows[i] = transform.GetChild(i + 2).GetComponent<SpriteRenderer>();
            for (int i = 0; i < Bits; i++) bits[i] = transform.GetChild(i + 2 + Arrows).GetComponent<SpriteRenderer>();
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        }

        /// <summary>Where something on this lane is after a share of its way up, inside the circle.</summary>
        private static Vector3 Lane(float side, float run) => new Vector3(side, Mathf.Lerp(-1f, 1f, run) * Mathf.Sqrt(1f - side * side) * 0.93f, 0f);

        private void LateUpdate()
        {
            if (zone.Age <= 0f) return;
            float open = Mathf.Min(1f, zone.Age / 0.18f), fade = Mathf.Clamp01(zone.Left / 0.2f), size = zone.Size * Mathf.Sin(open * Mathf.PI * 0.5f) * (1f + 0.12f * Mathf.Exp(-zone.Age * 9f) * Mathf.Sin(zone.Age * 32f));
            float beat = zone.Left < 0.8f && Mathf.Repeat(zone.Left, 0.2f) < 0.08f ? 0.55f : 1f; // nearly over
            field.enabled = ring.enabled = true;
            field.transform.localScale = Vector3.one * size * 2f;
            field.color = new Color(1f, 0.93f, 0.8f, 0.24f * fade * beat); // orange over blue would be grey
            ring.transform.localScale = Vector3.one * size;
            ring.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 20f);
            ring.color = new Color(1f, 1f, 1f, fade * beat);
            for (int i = 0; i < Arrows; i++)
            {
                float run = Mathf.Repeat(zone.Age * 0.8f + i * 0.43f, 1f);
                arrows[i].enabled = true;
                arrows[i].transform.localPosition = Lane(Mathf.Sin(i * 2.6f + 0.4f) * 0.75f, run) * size;
                arrows[i].transform.localScale = Vector3.one * zone.Size * 0.15f * (0.6f + 0.4f * Mathf.Sin(run * Mathf.PI));
                arrows[i].color = new Color(1f, 1f, 1f, 0.75f * fade * Mathf.Clamp01(Mathf.Sin(run * Mathf.PI) * 2f));
            }
            for (int i = 0; i < Bits; i++)
            {
                float run = Mathf.Repeat(zone.Age * (0.42f + 0.05f * (i % 5)) + i * 0.31f, 1f);
                bits[i].enabled = true;
                Vector3 at = Lane(Mathf.Sin(i * 7.3f + 0.6f) * 0.85f, run);
                at.x += 0.03f * Mathf.Sin(zone.Age * 5f + i);
                bits[i].transform.localPosition = at * size;
                bits[i].transform.rotation = i % 4 == 3 ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.Euler(0f, 0f, i * 50f + zone.Age * (i % 2 == 0 ? 160f : -130f));
                bits[i].transform.localScale = Vector3.one * (1.45f + 0.35f * Mathf.Sin(i * 3f)) * zone.Size / 12f;
                bits[i].color = new Color(1f, 1f, 1f, fade * Mathf.Clamp01(Mathf.Sin(run * Mathf.PI) * 4f));
            }
        }
    }
}
