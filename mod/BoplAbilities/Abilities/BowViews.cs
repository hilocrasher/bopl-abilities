using System.Collections.Generic;
using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>Puts the next arrow's tip on the drawn bow. Only for show.</summary>
    internal sealed class BowView : MonoBehaviour
    {
        private HawkeyeBow bow = null!;
        private SpriteRenderer look = null!, tip = null!;

        internal static void AddTo(GameObject template)
        {
            Parts.Picture(template, "Tip", Artwork.Tips[0], template.GetComponent<SpriteRenderer>(), 1).transform.localScale = Vector3.one * TipSize;
            template.AddComponent<BowView>();
        }

        private void Awake()
        {
            bow = GetComponent<HawkeyeBow>();
            look = GetComponent<SpriteRenderer>();
            tip = transform.Find("Tip").GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            // The number at the end of the game's picture says how far the bow is drawn. 3 to 10 have an arrow in them.
            string name = look.sprite != null ? look.sprite.name : "";
            tip.enabled = int.TryParse(name.Substring(name.LastIndexOf('_') + 1), out int frame) && frame >= 3 && frame <= 10;
            if (!tip.enabled) return;
            tip.sprite = Artwork.Tips[(int)bow.Next];
            tip.color = new Color(1f, 1f, 1f, look.color.a);
            // Fully drawn, the game hides the arrow's tip behind the bow. Ours keeps poking out so everyone can see it.
            float covered = frame <= 6 ? 1f : frame == 7 ? 0.7f : 0.25f;
            tip.transform.localPosition = new Vector3(0f, Top(look.sprite!) - HeadLength * covered, 0f);
        }

        /// <summary>Length of the arrow head the game draws. Our tips sit on top of it.</summary>
        internal const float HeadLength = 1.45f;
        internal const float TipSize = 1.5f;

        /// <summary>Where the drawing really ends. The bounds are bigger than that.</summary>
        internal static float Top(Sprite sprite)
        {
            if (Tops.TryGetValue(sprite, out float top)) return top;
            top = float.MinValue;
            foreach (Vector2 corner in sprite.vertices) top = Mathf.Max(top, corner.y);
            return Tops[sprite] = top;
        }

        private static readonly Dictionary<Sprite, float> Tops = new Dictionary<Sprite, float>();
    }

    /// <summary>The coloured tip of a flying arrow. The game removes it when the arrow lands.</summary>
    internal sealed class ArrowView : MonoBehaviour
    {
        private float age;
        private bool flickers;

        internal static void AddTo(GameObject arrow, Tip tip)
        {
            var look = arrow.GetComponent<SpriteRenderer>();
            SpriteRenderer picture = Parts.Picture(arrow, "Tip", Artwork.Tips[(int)tip], look, 1);
            picture.transform.localPosition = new Vector3(0f, BowView.Top(look.sprite) - BowView.HeadLength, 0f);
            picture.gameObject.AddComponent<ArrowView>();
        }

        private void Awake() => flickers = GetComponent<SpriteRenderer>().sprite == Artwork.Tips[(int)Tip.Fire];

        private void Update()
        {
            age += Time.deltaTime;
            float flicker = flickers ? 0.12f * Mathf.Sin(age * 40f) : 0f;
            transform.localScale = new Vector3(1f - flicker * 0.5f, 1f + flicker, 1f) * BowView.TipSize;
        }
    }

    /// <summary>A spinning swirl with rings closing in on it. Only for show.</summary>
    internal sealed class WellView : MonoBehaviour
    {
        private const int Rings = 3;
        private static readonly Color Purple = new Color32(0xA5, 0x6B, 0xFF, 0xFF);

        private readonly SpriteRenderer[] rings = new SpriteRenderer[Rings];
        private GravityWell well = null!;
        private SpriteRenderer swirl = null!;
        private float age;

        internal static void AddTo(GameObject template)
        {
            // In front of platforms and behind slimes. Smoke is on the same drawing layer, 5 steps in front of them.
            var smoke = GameAssets.Prefab<FlammableSmoke>("SmokeCircle").GetComponent<SpriteRenderer>();
            var look = template.AddComponent<SpriteRenderer>();
            look.sprite = Artwork.Well;
            Parts.Blend(look, smoke, -6);
            for (int i = 0; i < Rings; i++) Parts.Picture(template, "Ring " + i, Artwork.Pull, look, -1);
            template.AddComponent<WellView>();
        }

        private void Awake()
        {
            well = GetComponent<GravityWell>();
            swirl = GetComponent<SpriteRenderer>();
            for (int i = 0; i < Rings; i++) rings[i] = transform.Find("Ring " + i).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (!GameTime.IsTimeStopped()) age += Time.deltaTime;
            float strength = Mathf.SmoothStep(0f, 1f, age / 0.15f) * Mathf.SmoothStep(0f, 1f, (1f - well.Age) * 8f);
            swirl.enabled = !well.Hidden;
            transform.rotation = Quaternion.Euler(0f, 0f, -age * 420f);
            swirl.color = new Color(1f, 1f, 1f, strength);
            for (int i = 0; i < Rings; i++)
            {
                float t = Mathf.Repeat(age * 1.1f + i / (float)Rings, 1f), across = (float)Tuning.Bow.PullRange * 1.8f * (1f - t) + 1f;
                rings[i].enabled = !well.Hidden;
                rings[i].transform.localScale = Vector3.one * (across / rings[i].sprite.bounds.size.x);
                rings[i].color = new Color(Purple.r, Purple.g, Purple.b, 0.8f * strength * Mathf.Sin(t * Mathf.PI));
            }
        }
    }
}
