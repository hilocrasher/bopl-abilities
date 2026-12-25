using AbilityWorkshop.Shop;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>Only for the eyes: a bubble around a guarded slime, a trail behind a fast one, a puff when one shrinks or grows back.</summary>
    internal sealed class Glow : MonoBehaviour
    {
        private const float TrailShown = 0.6f;
        private After after = null!;
        private Part part;
        private SpriteRenderer ring = null!, fill = null!;
        private TrailRenderer? trail;
        private float shown, size = 1f;
        private Color color;

        internal static void Around(After after, Part part, int color)
        {
            foreach (Glow old in FindObjectsOfType<Glow>()) if (old.after == after && old.part == part) return;
            var glow = new GameObject(part + " glow").AddComponent<Glow>();
            glow.after = after;
            glow.part = part;
            glow.color = Look.Colors[color];
            glow.ring = glow.Add(Look.Ring, 40);
            glow.fill = glow.Add(Look.Dot, 39);
            if (part == Part.Rush) glow.trail = glow.Trail(glow.color, 1.5f, 0.28f);
            glow.LateUpdate();
        }

        private SpriteRenderer Add(Sprite picture, int order)
        {
            var one = new GameObject("part").AddComponent<SpriteRenderer>();
            one.transform.SetParent(transform, false);
            one.sprite = picture;
            one.sortingOrder = order;
            one.color = Color.clear;
            return one;
        }

        private TrailRenderer Trail(Color color, float wide, float lasts)
        {
            var line = gameObject.AddComponent<TrailRenderer>();
            Tail(line, color, wide, lasts);
            return line;
        }

        internal static void Tail(TrailRenderer line, Color color, float wide, float lasts)
        {
            line.sharedMaterial = Look.Plain;
            line.time = lasts;
            line.startWidth = wide;
            line.endWidth = 0f;
            line.numCapVertices = 5;
            line.minVertexDistance = 0.15f;
            line.startColor = new Color(color.r, color.g, color.b, TrailShown);
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            line.sortingOrder = -1;
        }

        private bool Going => part == Part.Guard ? after.Guarded : part == Part.Rush ? after.Rushing : after.Tiny;

        private void LateUpdate()
        {
            if (after == null) { Destroy(gameObject); return; }
            Transform? where = after.Seen;
            bool on = Going && where != null;
            if (where != null)
            {
                transform.position = where.position;
                size = Mathf.Abs(where.lossyScale.y);
            }
            shown = Mathf.MoveTowards(shown, on ? 1f : 0f, Time.deltaTime * (on ? 10f : 6f));
            float pop = part == Part.Tiny ? Mathf.Lerp(1.6f, 0.85f, shown) : 1f + (1f - shown) * 0.4f;
            ring.transform.localScale = Vector3.one * (3.4f * size * pop * (1f + 0.03f * Mathf.Sin(Time.time * 18f)));
            fill.transform.localScale = Vector3.one * (3.3f * size * pop);
            bool bubble = part == Part.Guard;
            float seen = Unseen.Shown(after.Slime.GetPlayerId());
            ring.color = new Color(1f, 1f, 1f, seen * (bubble ? shown * 0.95f : part == Part.Tiny ? shown * (1f - shown) * 3f : 0f));
            fill.color = new Color(color.r, color.g, color.b, seen * (bubble ? shown * 0.35f : 0f));
            if (trail != null)
            {
                trail.emitting = on;
                trail.startColor = new Color(color.r, color.g, color.b, seen * TrailShown);
            }
            if (!Going && shown <= 0f && (trail == null || trail.positionCount == 0)) Destroy(gameObject);
        }
    }

    /// <summary>Only for the eyes: the line behind a shot that looks for its target.</summary>
    internal sealed class SeekTail : MonoBehaviour
    {
        private Transform shot = null!;

        internal static void On(Transform shot, int color)
        {
            var tail = new GameObject("Seeker tail").AddComponent<SeekTail>();
            tail.shot = shot;
            tail.transform.position = shot.position;
            Glow.Tail(tail.gameObject.AddComponent<TrailRenderer>(), Look.Colors[color], 0.7f, 0.35f);
        }

        private void LateUpdate()
        {
            if (shot != null && shot.gameObject.activeInHierarchy) transform.position = shot.position;
            else if (GetComponent<TrailRenderer>().positionCount == 0) Destroy(gameObject);
        }
    }
}
