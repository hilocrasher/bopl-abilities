using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>Only for the eyes: a ring in the owner's color around the bubble of an ability that has parts on it, so the other side can see it coming.</summary>
    internal sealed class PartRing : MonoBehaviour
    {
        private SlimeController slime = null!;
        private int slot;
        private SpriteRenderer bubble = null!, ring = null!;

        internal static void Around(SlimeController slime)
        {
            for (int i = 0; i < slime.abilities.Count && i < slime.AbilityReadyIndicators.Length; i++)
            {
                if (slime.abilities[i] == null || slime.AbilityReadyIndicators[i] == null || !slime.abilities[i].TryGetComponent(out Fitted fitted)) continue;
                if (!slime.AbilityReadyIndicators[i].TryGetComponent(out SpriteRenderer bubble) || bubble.sprite == null) continue;
                var home = new GameObject("part ring") { layer = bubble.gameObject.layer };
                home.transform.SetParent(bubble.transform, false);
                Vector3 size = bubble.sprite.bounds.size;
                home.transform.localPosition = bubble.sprite.bounds.center;
                home.transform.localScale = Vector3.one * Mathf.Min(size.x, size.y) * 0.97f;
                var one = home.AddComponent<PartRing>();
                one.slime = slime;
                one.slot = i;
                one.bubble = bubble;
                one.ring = home.AddComponent<SpriteRenderer>();
                one.ring.sprite = Look.Ring;
                one.ring.color = Look.Colors[fitted.Build.Color];
                one.ring.sortingLayerID = bubble.sortingLayerID;
                one.ring.sortingOrder = bubble.sortingOrder + 1;
            }
        }

        private void LateUpdate()
        {
            // Whoever picks up another ability in the round gets it without parts.
            if (slime == null || slot >= slime.abilities.Count || slime.abilities[slot] == null || !slime.abilities[slot].TryGetComponent(out Fitted _)) { Destroy(gameObject); return; }
            ring.enabled = bubble.enabled;
            Color color = ring.color;
            // The game fades the bubble of an invisible player late in the frame, often after this, so its color alone isn't enough.
            color.a = Mathf.Min(bubble.color.a, Unseen.Shown(slime.GetPlayerId()));
            ring.color = color;
        }
    }
}
