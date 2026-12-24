using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Stones
{
    /// <summary>A bobbing gem with a soft glow. It blinks when it's about to go. Only for show.</summary>
    internal sealed class StoneView : MonoBehaviour
    {
        private const float Size = 1.4f, Blink = 2.5f;

        private LooseStone stone = null!;
        private SpriteRenderer gem = null!, glow = null!, outer = null!;
        private float shift;
        private bool painted;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Outer", Artwork.Dot, like, 6);
            Parts.Picture(template, "Glow", Artwork.Dot, like, 7);
            Parts.Picture(template, "Gem", Artwork.Gems[0], like, 8);
            template.AddComponent<StoneView>();
        }

        private void Awake()
        {
            stone = GetComponent<LooseStone>();
            outer = transform.GetChild(0).GetComponent<SpriteRenderer>();
            glow = transform.GetChild(1).GetComponent<SpriteRenderer>();
            gem = transform.GetChild(2).GetComponent<SpriteRenderer>();
            shift = Random.value * 10f;
            gem.enabled = glow.enabled = outer.enabled = false;
        }

        private void LateUpdate()
        {
            if (!painted) { painted = true; gem.sprite = Artwork.Gems[(int)stone.Kind]; gem.enabled = glow.enabled = outer.enabled = true; }
            float age = (float)stone.Age, left = (float)stone.Left, time = Time.time + shift;
            // Pops in a little too big, and shrinks away at the end.
            float pop = stone.Dropped ? 1f : Mathf.Min(1f, age / 0.25f) * (1f + 0.35f * Mathf.Max(0f, 1f - Mathf.Abs(age - 0.25f) / 0.2f));
            float size = Size * pop * Mathf.Clamp01(left / 0.2f);
            var bob = new Vector3(0f, Mathf.Sin(time * 3.2f) * 0.22f, 0f);
            gem.transform.localPosition = glow.transform.localPosition = outer.transform.localPosition = bob;
            gem.transform.localRotation = Quaternion.Euler(0f, 0f, stone.Ready ? Mathf.Sin(time * 2.1f) * 7f : age * 900f);
            gem.transform.localScale = Vector3.one * size;
            float beat = 1f + 0.08f * Mathf.Sin(time * 5f);
            glow.transform.localScale = Vector3.one * size * 2f * beat;
            outer.transform.localScale = Vector3.one * size * 2.7f * beat;
            bool dim = left < Blink && Mathf.Repeat(left * 5f, 1f) < 0.4f;
            Color color = Six.Colors[(int)stone.Kind];
            gem.color = new Color(1f, 1f, 1f, dim ? 0.35f : 1f);
            glow.color = new Color(color.r, color.g, color.b, dim ? 0.1f : 0.38f);
            outer.color = new Color(color.r, color.g, color.b, dim ? 0.05f : 0.18f);
        }

        /// <summary>Sparks in the stone's colour when somebody takes it.</summary>
        internal static void Burst(Stone kind, Vector2 at)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Color color = Six.Colors[(int)kind], light = Color.Lerp(color, Color.white, 0.6f);
            Puffs puffs = Puffs.Begin("Stone taken", 0.45f);
            puffs.Add(Artwork.Ring, at, Vector2.zero, color, 0.8f, 4.2f, like, 8);
            puffs.Add(Artwork.Gems[(int)kind], at, new Vector2(0f, 5f), Color.white, Size, Size * 1.5f, like, 10);
            for (int i = 0; i < 10; i++)
            {
                float turn = i / 10f * 2f * Mathf.PI;
                puffs.Add(Artwork.Dot, at, new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (i % 2 == 0 ? 13f : 8f), i % 2 == 0 ? color : light, 0.55f, 0f, like, 9);
            }
        }
    }

    /// <summary>With the Mind stone you see where the next stone will appear. Friends on another computer don't.</summary>
    internal sealed class NextStoneView : MonoBehaviour
    {
        private StoneRound round = null!;
        private SpriteRenderer ring = null!, gem = null!;

        /// <summary>On its own, because the round itself is somewhere far off the map.</summary>
        internal static void For(StoneRound round)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            var view = new GameObject("Next stone").AddComponent<NextStoneView>();
            view.round = round;
            view.ring = Parts.Picture(view.gameObject, "Ring", Artwork.Ring, like, 6);
            view.gem = Parts.Picture(view.gameObject, "Gem", Artwork.Gems[0], like, 6);
            view.ring.enabled = view.gem.enabled = false;
        }

        private void LateUpdate()
        {
            if (round == null || round.IsDestroyed) { Destroy(gameObject); return; }
            bool seen = false;
            foreach (StoneRound.Hand hand in round.Hands) seen |= hand.Player.IsLocalPlayer && hand.Player.IsAlive && hand.Has(Stone.Mind);
            var next = seen ? round.Next : null;
            ring.enabled = gem.enabled = next != null;
            if (next == null) return;
            Color color = Six.Colors[(int)next.Value.kind];
            transform.position = (Vector2)next.Value.at;
            gem.sprite = Artwork.Gems[(int)next.Value.kind];
            gem.color = new Color(1f, 1f, 1f, 0.45f);
            gem.transform.localScale = Vector3.one * 1.1f;
            ring.color = new Color(color.r, color.g, color.b, 0.85f);
            ring.transform.localScale = Vector3.one * (2.8f - 0.6f * Mathf.Repeat(Time.time * 1.6f, 1f));
        }
    }
}
