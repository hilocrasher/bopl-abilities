using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>A shaft of light with six ribbons in the colours of the rainbow that wind around each other. Only for show.</summary>
    internal sealed class ColumnView : MonoBehaviour
    {
        private const int Points = 110;
        private const float Low = -20f, High = 62f;
        private static readonly Color[] Rainbow = { new Color32(0xF0, 0x50, 0x4A, 255), new Color32(0xFF, 0x9A, 0x35, 255), new Color32(0xFF, 0xD9, 0x45, 255), new Color32(0x4B, 0xCB, 0x62, 255), new Color32(0x42, 0xA5, 0xF5, 255), new Color32(0xA5, 0x66, 0xEE, 255) };
        private Column column = null!;
        private SpriteRenderer glow = null!, core = null!, ring = null!;
        private readonly LineRenderer[] ribbons = new LineRenderer[6], edges = new LineRenderer[6];
        private readonly SpriteRenderer[] stars = new SpriteRenderer[9];

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Glow", Artwork.BeamGlow, like, -17);
            Parts.Picture(template, "Core", Artwork.BeamGlow, like, -16);
            Parts.Picture(template, "Ring", Artwork.GroundRing, like, -3);
            for (int i = 0; i < 6; i++)
            {
                Parts.Line(template, "Edge", Points, AnimationCurve.Constant(0f, 1f, 1f), like, -15 + i * 2);
                Parts.Line(template, "Ribbon", Points, AnimationCurve.Constant(0f, 1f, 1f), like, -14 + i * 2);
            }
            for (int i = 0; i < 9; i++) Parts.Picture(template, "Star", Artwork.Star, like, 6);
            template.AddComponent<ColumnView>();
        }

        private void Awake()
        {
            column = GetComponent<Column>();
            glow = transform.GetChild(0).GetComponent<SpriteRenderer>();
            core = transform.GetChild(1).GetComponent<SpriteRenderer>();
            ring = transform.GetChild(2).GetComponent<SpriteRenderer>();
            for (int i = 0; i < 6; i++)
            {
                edges[i] = transform.GetChild(3 + i * 2).GetComponent<LineRenderer>();
                ribbons[i] = transform.GetChild(4 + i * 2).GetComponent<LineRenderer>();
                edges[i].startColor = edges[i].endColor = new Color(0.04f, 0.04f, 0.04f, 1f);
                ribbons[i].startColor = ribbons[i].endColor = Rainbow[i];
            }
            for (int i = 0; i < stars.Length; i++) stars[i] = transform.GetChild(15 + i).GetComponent<SpriteRenderer>();
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        }

        /// <summary>The first thing the light lands on.</summary>
        internal static Vector2 Lands(float x)
        {
            RaycastInformation hit = BoplAbilities.Core.Ray.First(new Vec2((Fix)x, SceneBounds.Camera_YMax), Vec2.down, (Fix)70L, 1 << LayerMask.NameToLayer("wall"), 0);
            return new Vector2(x, hit ? (float)hit.nearPos.y : (float)SceneBounds.WaterHeight);
        }

        private void LateUpdate()
        {
            float on = (float)Tuning.SkyBeam.Warning, age = column.Age, up = age - on, half = column.Half, x = transform.position.x;
            if (age <= 0f) return;
            bool open = up >= 0f;
            float wide = open ? Mathf.Min(1f, up / 0.12f) : 0f, flicker = 0.9f + 0.1f * Mathf.Sin(age * 50f);
            glow.enabled = core.enabled = ring.enabled = true;
            glow.transform.localScale = new Vector3(half * (open ? 1.8f * wide : 0.45f), 260f, 1f);
            glow.color = new Color(1f, 1f, 1f, open ? 0.95f : 0.7f * flicker);
            core.transform.localScale = new Vector3(half * (open ? 0.8f * wide : 0.14f), 260f, 1f);
            core.color = new Color(1f, 1f, 1f, open ? 0.85f : flicker);
            // While it warns, the ring on the ground closes in on where the light will be.
            column.Ground(out Vec2 below);
            var ground = (Vector2)below;
            float near = open ? 1f + 0.06f * Mathf.Sin(age * 24f) : Mathf.Lerp(1.8f, 1f, age / on);
            ring.transform.position = ground;
            ring.transform.localScale = new Vector3(half * near, half * near * 0.75f, 1f);
            ring.color = new Color(1f, 1f, 1f, open ? 1f : Mathf.Clamp01(age / on * 1.5f));

            for (int i = 0; i < 6; i++)
            {
                ribbons[i].enabled = edges[i].enabled = open;
                if (!open) continue;
                float way = i % 2 == 0 ? 1f : -1f;
                for (int p = 0; p < Points; p++)
                {
                    float y = Mathf.Lerp(Low, High, p / (Points - 1f));
                    float off = Mathf.Sin(y * 0.24f * way - up * 11f * way + i * 1.05f) * half * (0.55f + 0.06f * i) * wide;
                    var at = new Vector3(x + off, y, 0f);
                    ribbons[i].SetPosition(p, at);
                    edges[i].SetPosition(p, at);
                }
                ribbons[i].widthMultiplier = 0.19f * half * wide;
                edges[i].widthMultiplier = 0.19f * half * wide + 0.24f;
            }
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].enabled = open;
                float run = Mathf.Repeat(up * 1.25f + i * 0.37f, 1f), side = Mathf.Sin(i * 12.9f) * 0.95f;
                stars[i].transform.position = new Vector3(x + side * half, ground.y + Mathf.Lerp(-2f, 34f, run), 0f);
                stars[i].transform.rotation = Quaternion.Euler(0f, 0f, run * 220f);
                stars[i].transform.localScale = Vector3.one * (1.5f + 0.7f * Mathf.Sin(i * 5f)) * Mathf.Sin(run * Mathf.PI);
            }
        }

        /// <summary>Everything in it has just been thrown down: dust to both sides and a ring that runs outwards.</summary>
        internal static void Slam(Column column, float half, SpriteRenderer near)
        {
            column.Ground(out Vec2 below);
            var ground = (Vector2)below;
            Puffs dust = Puffs.Begin("Slam", 0.5f);
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                dust.Add(Artwork.Smoke, ground + new Vector2(side * half * 0.5f, 0.4f), new Vector2(side * (7f + i * 2.4f), 2f + i % 3 * 3f), Color.white, 1.6f, 0.5f, near, 8);
            }
            Puffs.Begin("Slam ring", 0.35f).Add(Artwork.GroundRing, ground, Vector2.zero, Color.white, half, half * 2.6f, near, 7);
        }
    }
}
