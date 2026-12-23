using System.Collections.Generic;
using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>The hammer, the lightning gathering around it and the pointer. Only for show.</summary>
    internal sealed class HammerView : MonoBehaviour
    {
        private const float PopTime = 0.18f, PointerReach = 3.4f;
        private const int Sparks = 4;

        private readonly LineRenderer[] sparks = new LineRenderer[Sparks];
        private readonly List<Vector3> points = new List<Vector3>();
        private Mjolnir hammer = null!;
        private SpriteRenderer look = null!, head = null!, handle = null!, pointer = null!, ring = null!;
        private LineRenderer feeler = null!;
        private float shown, tilt, sinceFlicker;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            look.sprite = Artwork.Hammer;
            look.enabled = false; // the slime's own renderer can't tilt, so a copy of it does the showing
            GameObject body = Parts.Child(template, "Hammer");
            Parts.Picture(body, "Handle", Artwork.HammerHandle, look, -1);
            Parts.Picture(body, "Head", Artwork.Hammer, look, 0);
            Parts.Picture(template, "Pointer", Artwork.Pointer, look, 3);
            Parts.Picture(template, "Ring", Artwork.Pull, look, -2);
            LightningView.Line(template, "Feeler", look, order: -2);
            for (int i = 0; i < Sparks; i++) LightningView.Line(template, "Spark " + i, look, order: 2);
            template.AddComponent<HammerView>();
        }

        private void Awake()
        {
            hammer = GetComponent<Mjolnir>();
            look = GetComponent<SpriteRenderer>();
            head = transform.Find("Hammer/Head").GetComponent<SpriteRenderer>();
            handle = transform.Find("Hammer/Handle").GetComponent<SpriteRenderer>();
            pointer = transform.Find("Pointer").GetComponent<SpriteRenderer>();
            ring = transform.Find("Ring").GetComponent<SpriteRenderer>();
            feeler = transform.Find("Feeler").GetComponent<LineRenderer>();
            for (int i = 0; i < Sparks; i++) sparks[i] = transform.Find("Spark " + i).GetComponent<LineRenderer>();
        }

        private void OnEnable()
        {
            shown = 0f;
            sinceFlicker = 1f;
            tilt = 0f;
        }

        private void LateUpdate()
        {
            if (head.sharedMaterial != look.sharedMaterial) head.sharedMaterial = look.sharedMaterial; // the player's colour
            bool frozen = GameTime.IsTimeStoppedFor(GetComponent<Ability>().GetPlayerId());
            float dt = frozen ? 0f : Time.deltaTime;
            shown += dt;
            sinceFlicker += dt;
            Vector2 aim = (Vector2)hammer.Aim;
            bool charged = hammer.Now == Mjolnir.Phase.Charged, fired = hammer.Now == Mjolnir.Phase.Fired;

            // Leans back while it waits and swings through when it fires.
            float want = -aim.x * (fired ? 38f : charged ? -16f : -8f);
            tilt = Mathf.Lerp(tilt, want, 1f - Mathf.Exp(-(fired ? 40f : 12f) * dt));
            float t = Mathf.Clamp01(shown / PopTime), pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.22f - (1f - t) * 0.6f;
            float shiver = charged ? 0.05f : 0.05f * hammer.Charge * hammer.Charge;
            Transform picture = head.transform.parent;
            picture.localPosition = new Vector3(Random.Range(-shiver, shiver), 0.16f * Mathf.Sin(shown * 5f), 0f);
            picture.localRotation = Quaternion.Inverse(transform.rotation) * Quaternion.Euler(0f, 0f, tilt);
            picture.localScale = Vector3.one * pop;
            head.flipX = aim.x < 0f;
            head.color = handle.color = new Color(1f, 1f, 1f, look.color.a);

            pointer.enabled = !fired;
            Vector3 middle = transform.position;
            float size = Mathf.Abs(transform.lossyScale.y);
            pointer.transform.position = middle + (Vector3)(aim * (PointerReach + 0.12f * Mathf.Sin(shown * 14f)) * size);
            pointer.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, aim));
            pointer.transform.localScale = Vector3.one * t;
            pointer.color = new Color(1f, 1f, 1f, (charged ? 1f : 0.45f) * look.color.a);

            // A ring closes in on the hammer. When it gets there, the lightning strikes.
            ring.enabled = hammer.Now == Mjolnir.Phase.Charging;
            ring.transform.rotation = Quaternion.identity;
            ring.transform.localScale = Vector3.one * (Mathf.Lerp(3.4f, 0.8f, hammer.Charge) * Mathf.Clamp01(shown * 8f));
            ring.color = new Color(0.55f, 0.97f, 1f, 0.2f + 0.8f * hammer.Charge);

            if (sinceFlicker < 0.05f) return;
            sinceFlicker = 0f;
            feeler.enabled = ring.enabled && hammer.Charge > 0.2f && Random.value < 0.35f + hammer.Charge * 0.6f;
            if (feeler.enabled)
            {
                points.Clear();
                Vector3 sky = new Vector3(middle.x, (float)SceneBounds.BlastZone_YMax);
                LightningView.Jagged(sky, middle, 0.7f, points);
                points.Add(middle);
                LightningView.Draw(feeler, points);
                feeler.widthMultiplier = Mathf.Lerp(0.15f, 0.45f, hammer.Charge) * size;
            }
            for (int i = 0; i < Sparks; i++)
            {
                sparks[i].enabled = !fired && Random.value < (charged ? 0.9f : hammer.Charge * 0.6f);
                if (!sparks[i].enabled) continue;
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                points.Clear();
                Vector3 from = middle + Vector3.Scale(way, new Vector3(1.8f, 1.1f)) * size, to = from + way * Random.Range(0.7f, charged ? 1.9f : 1.2f) * size;
                LightningView.Jagged(from, to, 0.3f, points);
                points.Add(to);
                LightningView.Draw(sparks[i], points);
                sparks[i].widthMultiplier = 0.42f * size;
            }
        }
    }
}
