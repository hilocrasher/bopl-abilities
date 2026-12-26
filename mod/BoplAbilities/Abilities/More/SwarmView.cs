using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>Round, angry ants with flickering wings that buzz around the middle of the swarm and kick up dust. Only for show.</summary>
    internal sealed class SwarmView : MonoBehaviour
    {
        private const int Ants = 6;
        private Swarm swarm = null!;
        private SpriteRenderer look = null!;
        private readonly SpriteRenderer[] ants = new SpriteRenderer[Ants], wings = new SpriteRenderer[Ants];
        private float untilDust;
        private int seen = Ants;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            look.sprite = Artwork.Ant;
            look.enabled = false;
            for (int i = 0; i < Ants; i++)
            {
                GameObject ant = Parts.Picture(template, "Ant", Artwork.Ant, look, 3 + i * 2).gameObject;
                Parts.Picture(ant, "Wings", Artwork.AntWings, look, 2 + i * 2);
            }
            template.AddComponent<SwarmView>();
        }

        private void Awake()
        {
            swarm = GetComponent<Swarm>();
            look = GetComponent<SpriteRenderer>();
            for (int i = 0; i < Ants; i++) { ants[i] = transform.GetChild(i).GetComponent<SpriteRenderer>(); wings[i] = ants[i].transform.GetChild(0).GetComponent<SpriteRenderer>(); }
        }

        private void LateUpdate()
        {
            var speed = (Vector2)swarm.Speed;
            bool still = GameTime.IsTimeStopped();
            float time = still ? 0f : swarm.Age + 1f, size = (float)swarm.Scale, fade = Mathf.Clamp01(swarm.Left / 0.4f);
            int left = Mathf.Clamp(swarm.Lives * 2, 0, Ants); // two ants for every hit it can still take
            for (int i = 0; i < Ants; i++)
            {
                float a = i * 2.4f;
                Vector2 off = new Vector2(Mathf.Sin(time * (4.4f + i * 0.6f) + a), Mathf.Cos(time * (5.3f + i * 0.5f) + a * 1.7f) * 0.8f) * (i == 0 ? 0.25f : 1.5f) * Mathf.Min(1f, swarm.Age * 5f);
                ants[i].transform.position = (Vector2)transform.position + off * size;
                bool back = speed.x < 0f;
                float tilt = Mathf.Atan2(speed.y, Mathf.Abs(speed.x) + 4f) * Mathf.Rad2Deg * 0.6f;
                ants[i].transform.rotation = Quaternion.Euler(0f, 0f, (back ? -1f : 1f) * tilt + 9f * Mathf.Sin(time * 11f + a));
                ants[i].transform.localScale = new Vector3(back ? -1f : 1f, 1f, 1f) * (1.15f + 0.17f * Mathf.Sin(a)) * Mathf.Lerp(0.4f, 1f, fade);
                wings[i].transform.localScale = new Vector3(1f, Mathf.Abs(Mathf.Sin(Time.time * 55f + a)) * 0.8f + 0.35f, 1f);
                ants[i].enabled = wings[i].enabled = i < left;
                if (i < left || i >= seen) continue;
                Puffs.Begin("Ant gone", 0.5f).Add(Artwork.Ant, ants[i].transform.position, new Vector2(Random.Range(-6f, 6f), 13f) * size, Color.white, 0.9f * size, 0.3f * size, look, 3);
            }
            seen = left;
            untilDust -= Time.deltaTime;
            if (still || untilDust > 0f) return;
            untilDust = 0.07f;
            Puffs.Begin("Dust", 0.45f).Add(Artwork.Smoke, (Vector2)transform.position + Random.insideUnitCircle * 0.8f * size, speed * 0.12f, new Color(1f, 0.93f, 0.82f, 0.75f), 1.2f * size, 0.4f * size, look, 0);
        }

        internal static void Scatter(Vector2 at, float size, int left, SpriteRenderer near)
        {
            Puffs puffs = Puffs.Begin("Ants gone", 0.6f);
            int count = Mathf.Clamp(left * 2, 1, Ants);
            for (int i = 0; i < count; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, i * 360f / count + Random.Range(-15f, 15f)) * Vector2.right;
                puffs.Add(Artwork.Ant, at + way * 0.4f * size, way * Random.Range(9f, 16f) * size, Color.white, 0.9f * size, 0.4f * size, near, 2);
            }
            puffs.Add(Artwork.Smoke, at, Vector2.zero, Color.white, 1.2f * size, 2.6f * size, near, 1);
        }
    }
}
