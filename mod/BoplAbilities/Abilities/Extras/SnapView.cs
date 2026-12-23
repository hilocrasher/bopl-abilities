using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.Extras
{
    /// <summary>A light that gathers at the fingers, a flash, and dust that blows away. Only for show.</summary>
    internal sealed class SnapView : MonoBehaviour
    {
        private static readonly Color Violet = new Color32(0xC9, 0xA2, 0xFF, 0xFF), Gold = new Color32(0xFF, 0xF1, 0xB0, 0xFF);

        private Snap snap = null!;
        private Transform palm = null!;
        private SpriteRenderer light = null!, inner = null!;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            GameObject holder = Parts.Child(template, "Gathering");
            Parts.Picture(holder, "Outer", Artwork.Dot, look, 2).color = Violet;
            Parts.Picture(holder, "Inner", Artwork.Dot, look, 3).color = Gold;
            holder.AddComponent<SnapView>();
        }

        private void Awake()
        {
            snap = GetComponentInParent<Snap>();
            palm = snap.GetComponentInChildren<GloveView>().Palm;
            light = transform.GetChild(0).GetComponent<SpriteRenderer>();
            inner = transform.GetChild(1).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            float size = Mathf.Abs(snap.transform.lossyScale.y), charge = snap.Fired ? 0f : snap.Charge;
            transform.position = palm.position;
            transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 220f);
            float beat = charge * (0.92f + 0.08f * Mathf.Sin(Time.time * 30f));
            Vector3 parent = transform.parent.lossyScale;
            var even = new Vector3(size / parent.x, size / parent.y, 1f);
            transform.localScale = even;
            light.transform.localScale = Vector3.one * beat * 1.15f;
            inner.transform.localScale = Vector3.one * beat * 0.6f;
        }

        internal static void Flash(Vector2 at, float size, SpriteRenderer near)
        {
            var puffs = Puffs.Begin("Snap flash", 0.4f);
            puffs.Add(Artwork.Dot, at, Vector2.zero, new Color(Violet.r, Violet.g, Violet.b, 0.55f), 1f * size, 11f * size, near, 5);
            puffs.Add(Artwork.Bang, at, Vector2.zero, Color.white, 0.5f * size, 1.1f * size, near, 7);
            for (int i = 0; i < 12; i++) puffs.Add(Artwork.Dot, at, Spread(i / 12f) * (i % 2 == 0 ? 20f : 13f) * size, i % 2 == 0 ? Violet : Gold, 0.7f * size, 0f, near, 6);
        }

        /// <summary>Specks across the whole thing that drift up and away.</summary>
        internal static void Dust(FixTransform thing, SpriteRenderer near)
        {
            var picture = thing.GetComponentInChildren<SpriteRenderer>();
            if (picture == null) return;
            Bounds area = picture.bounds;
            var color = Color.Lerp(new Color32(0x9A, 0x7B, 0x62, 0xFF), Color.white, 0.25f);
            int count = Mathf.Clamp((int)(area.size.x * area.size.y * 0.6f), 8, 40);
            var puffs = Puffs.Begin("Dust", 1.1f);
            for (int i = 0; i < count; i++)
            {
                var spot = new Vector2(Random.Range(area.min.x, area.max.x), Random.Range(area.min.y, area.max.y));
                puffs.Add(Artwork.Dot, spot, new Vector2(Random.Range(3f, 9f), Random.Range(1f, 5f)), Color.Lerp(color, Color.black, Random.value * 0.3f), Random.Range(0.25f, 0.6f), 0f, near, 4);
            }
        }

        private static Vector2 Spread(float turn) => new Vector2(Mathf.Cos(turn * 2f * Mathf.PI), Mathf.Sin(turn * 2f * Mathf.PI));

        /// <summary>A handful of pictures that fly, change size and fade together.</summary>
        private sealed class Puffs : MonoBehaviour
        {
            private readonly List<(SpriteRenderer look, Vector2 speed, Color color, float from, float to)> all = new List<(SpriteRenderer, Vector2, Color, float, float)>();
            private float life, age;

            internal static Puffs Begin(string name, float life)
            {
                var puffs = new GameObject(name).AddComponent<Puffs>();
                puffs.life = life;
                return puffs;
            }

            internal void Add(Sprite picture, Vector2 at, Vector2 speed, Color color, float from, float to, SpriteRenderer near, int order)
            {
                SpriteRenderer look = Parts.Picture(gameObject, "Puff", picture, near, order);
                look.transform.position = at;
                look.transform.localScale = Vector3.one * from;
                look.color = color;
                all.Add((look, speed, color, from, to));
            }

            private void Update()
            {
                age += Time.deltaTime;
                float t = age / life;
                if (t >= 1f) { Destroy(gameObject); return; }
                foreach (var (look, speed, color, from, to) in all)
                {
                    look.transform.position += (Vector3)(speed * (Time.deltaTime * (1f - 0.5f * t)));
                    look.transform.localScale = Vector3.one * Mathf.Lerp(from, to, t);
                    look.color = new Color(color.r, color.g, color.b, color.a * (1f - t * t));
                }
            }
        }
    }
}
