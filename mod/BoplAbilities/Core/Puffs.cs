using System.Collections.Generic;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>A handful of pictures that fly, change size and fade together. Only for show.</summary>
    internal sealed class Puffs : MonoBehaviour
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
