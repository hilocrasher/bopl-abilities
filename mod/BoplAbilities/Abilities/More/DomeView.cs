using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>A soap bubble in its owner's colour. It wobbles, and a ring runs out from where something bounces off. Only for show.</summary>
    internal sealed class DomeView : MonoBehaviour
    {
        private Dome dome = null!;
        private SpriteRenderer bubble = null!, rim = null!;
        private float hit;
        private int hits;
        private float spark, pulse;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Bubble", Artwork.DomeBubble, like, -3);
            Parts.Picture(template, "Rim", Artwork.DomeRim, like, 6);
            template.AddComponent<DomeView>();
        }

        private void Awake()
        {
            dome = GetComponent<Dome>();
            bubble = transform.GetChild(0).GetComponent<SpriteRenderer>();
            rim = transform.GetChild(1).GetComponent<SpriteRenderer>();
            bubble.enabled = rim.enabled = false;
        }

        private void LateUpdate()
        {
            if (dome.Age <= 0f) return;
            bubble.enabled = rim.enabled = true;
            if (hits != dome.Hits)
            {
                hits = dome.Hits;
                hit = 1f;
                Puffs.Begin("Dome hit", 0.3f).Add(Artwork.Ripple, dome.HitAt, Vector2.zero, Color.white, 0.6f, 3.4f, rim, 2);
            }
            hit = Mathf.MoveTowards(hit, 0f, Time.deltaTime * 2.5f);
            float open = Mathf.Min(1f, dome.Age / 0.12f), spring = 0.14f * Mathf.Exp(-dome.Age * 6f) * Mathf.Sin(dome.Age * 34f);
            float wobble = 0.018f * Mathf.Sin(Time.time * 7f) + 0.06f * hit * Mathf.Sin(Time.time * 45f) + spring;
            float fade = dome.Left < 1f && Mathf.Repeat(dome.Left, 0.25f) < 0.09f ? 0.45f : 1f; // nearly over
            var size = new Vector3(1f + wobble, 1f - wobble, 1f) * (dome.Size * open);
            bubble.transform.localScale = rim.transform.localScale = size;
            Color team = Color.Lerp(SentryView.TeamColor(dome.Owner), Color.white, 0.25f + 0.5f * hit);
            bubble.color = new Color(team.r, team.g, team.b, 0.9f * fade);
            rim.color = new Color(1f, 1f, 1f, fade);
            if (!dome.Charged) return;
            // Loaded with lightning: it flickers yellow, and sparks run around it.
            float flicker = 0.75f + 0.25f * Mathf.Sin(Time.time * 40f);
            bubble.color = Color.Lerp(bubble.color, new Color(1f, 0.9f, 0.2f, 1f), 0.9f * flicker);
            rim.color = new Color(1f, 0.9f, 0.25f, 1f);
            if ((pulse -= Time.deltaTime) <= 0f)
            {
                pulse = 0.3f;
                Puffs.Begin("Dome charge", 0.35f).Add(Artwork.Ripple, transform.position, Vector2.zero, new Color32(0xFF, 0xE8, 0x4A, 255), dome.Size * 2.05f, dome.Size * 2.5f, rim, 2);
            }
            if ((spark -= Time.deltaTime) > 0f) return;
            spark = 0.04f;
            Vector2 way = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector2.right;
            Puffs.Begin("Spark", 0.25f).Add(Artwork.Star, (Vector2)transform.position + way * dome.Size, way * 5f, new Color32(0xFF, 0xF2, 0x7A, 255), 3f, 0.4f, rim, 3);
        }

        /// <summary>Drops of soap where the rim was.</summary>
        internal static void Pop(Vector2 at, float size, int owner, SpriteRenderer near)
        {
            Color team = Color.Lerp(SentryView.TeamColor(owner), Color.white, 0.35f);
            Puffs drops = Puffs.Begin("Dome gone", 0.4f);
            for (int i = 0; i < 16; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, i * 22.5f + Random.Range(-7f, 7f)) * Vector2.right;
                drops.Add(Artwork.Dot, at + way * size, way * Random.Range(4f, 11f), i % 3 == 0 ? Color.white : team, Random.Range(0.4f, 0.8f), 0f, near, 6);
            }
            Puffs.Begin("Dome ring", 0.25f).Add(Artwork.Ripple, at, Vector2.zero, Color.white, size * 2f, size * 2.5f, near, 5);
        }
    }
}
