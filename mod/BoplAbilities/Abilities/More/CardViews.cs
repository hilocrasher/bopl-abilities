using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>The colours of a charged card. Only for show, like everything in here.</summary>
    internal static class CardColors
    {
        internal static readonly Color Hot = new Color32(0xFF, 0x3D, 0xA5, 255), Pale = new Color32(0xFF, 0xC2, 0xE6, 255), Deep = new Color32(0x9B, 0x3D, 0xF5, 255);
    }

    /// <summary>The card between the fingers. It shines, shakes and spits sparks, more and more until it's fully charged.</summary>
    internal sealed class CardInHand : MonoBehaviour
    {
        private static readonly Vector3 Held = new Vector3(1.28f, 0.2f, 0f);

        private ChargedCard ability = null!;
        private SpriteRenderer hand = null!, shine = null!, card = null!, thumb = null!;
        private float shown, untilSpark, sinceFull;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            GameObject hand = template.GetComponentInChildren<GloveView>(true).gameObject;
            hand.GetComponent<SpriteRenderer>().sortingOrder = look.sortingOrder + 2; // the light is behind the hand, the card in it
            Parts.Picture(hand, "Shine", Artwork.CardShine, look, 1).transform.localPosition = Held;
            Parts.Picture(hand, "Card", Artwork.Card, look, 3).transform.localPosition = Held;
            Parts.Picture(hand, "Thumb", Artwork.CardThumb, look, 4);
            hand.AddComponent<CardInHand>();
        }

        private void Awake()
        {
            ability = GetComponentInParent<ChargedCard>();
            hand = GetComponent<SpriteRenderer>();
            shine = transform.Find("Shine").GetComponent<SpriteRenderer>();
            card = transform.Find("Card").GetComponent<SpriteRenderer>();
            thumb = transform.Find("Thumb").GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => shown = untilSpark = sinceFull = 0f;

        private void LateUpdate()
        {
            shown += Time.deltaTime;
            float charge = ability.Charge, clear = hand.color.a;
            thumb.color = new Color(1f, 1f, 1f, clear);
            card.enabled = shine.enabled = !ability.Fired;
            if (ability.Fired) return;

            bool full = charge >= 1f;
            if (full && sinceFull <= 0f)
            {
                Puffs.Begin("Card ready", 0.28f).Add(Artwork.Ripple, card.transform.position, Vector2.zero, CardColors.Hot, 0.8f * Size, 3.6f * Size, card, 1);
                AudioManager.Get().Play("loadLightning");
            }
            sinceFull = full ? sinceFull + Time.deltaTime : 0f;

            float jump = full ? 0.35f * Mathf.Clamp01(1f - sinceFull / 0.2f) : 0f, shake = 0.055f * charge * charge;
            card.transform.localPosition = Held + new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake));
            card.transform.localRotation = Quaternion.Euler(0f, 0f, -14f + 3f * charge * Mathf.Sin(shown * 31f));
            card.transform.localScale = Vector3.one * (1f + jump);
            card.color = Color.Lerp(Color.white, CardColors.Pale, charge * (0.75f + 0.25f * Mathf.Sin(shown * 22f))) * new Color(1f, 1f, 1f, clear);
            shine.transform.localRotation = card.transform.localRotation;
            shine.transform.localScale = Vector3.one * (0.75f + 0.33f * charge + 0.06f * charge * Mathf.Sin(shown * 22f) + jump);
            shine.color = new Color(1f, 1f, 1f, clear * Mathf.Clamp01(charge * 1.4f));

            untilSpark -= Time.deltaTime;
            if (untilSpark > 0f || charge < 0.12f || clear < 0.5f) return;
            untilSpark = Mathf.Lerp(0.16f, 0.045f, charge);
            Vector2 out_ = Random.insideUnitCircle.normalized;
            Puffs.Begin("Card spark", 0.3f).Add(Artwork.CardBit, (Vector2)card.transform.position + out_ * 0.7f * Size, out_ * Random.Range(2f, 6f) * Size, Color.white, (0.35f + 0.4f * charge) * Size, 0f, card, 2);
        }

        private float Size => Mathf.Abs(ability.transform.lossyScale.y);
    }

    /// <summary>The spinning card in the air, with a tail that grows with the charge.</summary>
    internal sealed class CardView : MonoBehaviour
    {
        private FlyingCard thrown = null!;
        private SpriteRenderer look = null!, shine = null!;
        private Transform card = null!;
        private float untilDrop, turned, age;

        internal static void AddTo(GameObject template)
        {
            // The game's own picture is hidden, not empty: it says how to sort ours, and black holes break it into bits.
            var look = template.GetComponent<SpriteRenderer>();
            look.sprite = Artwork.Card;
            look.enabled = false;
            Parts.Picture(template, "Shine", Artwork.CardShine, look, 1);
            Parts.Picture(template, "Card", Artwork.Card, look, 2);
            template.AddComponent<CardView>();
        }

        private void Awake()
        {
            thrown = GetComponent<FlyingCard>();
            look = GetComponent<SpriteRenderer>();
            shine = transform.Find("Shine").GetComponent<SpriteRenderer>();
            card = transform.Find("Card");
        }

        private void LateUpdate()
        {
            float power = (float)thrown.power;
            shine.color = new Color(1f, 1f, 1f, Mathf.Clamp01(power * 1.4f));
            shine.transform.localScale = Vector3.one * (0.75f + 0.33f * power);
            if (GameTime.IsTimeStopped()) return;
            var speed = (Vector2)thrown.Speed;
            age += Time.deltaTime;
            turned -= (speed.x < 0f ? -1f : 1f) * Mathf.Clamp(speed.magnitude, 6f, 70f) * 16f * Time.deltaTime;
            card.rotation = shine.transform.rotation = Quaternion.Euler(0f, 0f, turned);
            card.localScale = Vector3.one * (1f + 0.05f * power * Mathf.Sin(age * 40f));
            untilDrop -= Time.deltaTime;
            if (untilDrop > 0f || speed.sqrMagnitude < 60f) return;
            untilDrop = 0.018f;
            float size = (float)thrown.Scale;
            Puffs tail = Puffs.Begin("Card tail", 0.16f + 0.2f * power);
            tail.Add(Artwork.Dot, transform.position, speed * 0.05f, Color.Lerp(CardColors.Pale, CardColors.Hot, power), (0.7f + 0.75f * power) * size, 0f, look, 0);
            if (power > 0.35f && Random.value < power * 0.5f)
                tail.Add(Artwork.CardBit, (Vector2)transform.position + Random.insideUnitCircle * 0.6f * size, speed * 0.1f + Random.insideUnitCircle * 6f, Color.white, 0.75f * size, 0f, look, 3);
        }
    }

    /// <summary>The flash where a card goes off. Its size and the ring show how strong it was.</summary>
    internal static class CardBurst
    {
        internal static void Show(Vector2 at, Vector2 way, float size, float power, float reach, SpriteRenderer near)
        {
            Puffs ring = Puffs.Begin("Card ring", 0.26f + 0.12f * power);
            ring.Add(Artwork.Ripple, at, Vector2.zero, CardColors.Hot, 0.6f * size, 2f * reach + 1.2f * size, near, 4);
            Puffs flash = Puffs.Begin("Card flash", 0.2f + 0.14f * power);
            float wide = (0.55f + 1.15f * power) * size;
            flash.Add(Artwork.CardBang, at, way * 4f * power, Color.white, wide * 0.6f, wide, near, 6);
            Puffs bits = Puffs.Begin("Card bits", 0.34f + 0.26f * power);
            int count = 5 + Mathf.RoundToInt(11f * power);
            for (int i = 0; i < count; i++)
            {
                // Most of them fly on the way the card was going.
                Vector2 to = (Random.insideUnitCircle.normalized + way * 0.9f).normalized;
                bits.Add(i % 3 == 0 ? Artwork.Dot : Artwork.CardBit, at + to * 0.3f * size, to * Random.Range(9f, 17f + 22f * power) * size, i % 3 == 0 ? CardColors.Pale : Color.white, Random.Range(0.55f, 0.8f + 0.5f * power) * size, 0f, near, 7);
            }
            if (power > 0.5f) GameObject.FindGameObjectWithTag("ShakableCamera")?.GetComponent<ShakableCamera>()?.AddTrauma(0.3f * power);
        }
    }
}
