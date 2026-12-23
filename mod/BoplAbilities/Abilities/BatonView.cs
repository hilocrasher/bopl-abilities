using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>The two batons and the brush stroke of the swing. Only for show.</summary>
    internal sealed class BatonView : MonoBehaviour
    {
        private const int Points = 18;
        private const float Raise = 0.07f, Fade = 0.14f, Tail = 0.6f;
        private static readonly AnimationCurve Brush = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.55f));
        /// <summary>From the outside in: colour, distance from the slime and width, as parts of the reach.</summary>
        private static readonly (Color color, float at, float width)[] Strokes =
        {
            (new Color32(0x09, 0xED, 0xFA, 0x90), 0.70f, 0.46f),
            (new Color32(0xA9, 0xFA, 0xFF, 0xE8), 0.80f, 0.22f),
            (new Color32(0xFF, 0xFF, 0xFF, 0xFF), 0.86f, 0.08f),
        };

        private readonly LineRenderer[] strokes = new LineRenderer[Strokes.Length];
        private readonly Vector3[] path = new Vector3[Points];
        private Batons batons = null!;
        private SpriteRenderer slime = null!, front = null!, back = null!, spark = null!;
        private float shown, sinceSwing;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            for (int i = 0; i < Strokes.Length; i++) Parts.Line(template, "Stroke " + i, Points, Brush, look, 1 + i);
            Parts.Picture(template, "Back", Artwork.Baton, look, -1);
            Parts.Picture(template, "Front", Artwork.Baton, look, 5);
            Parts.Picture(template, "Spark", Artwork.Spark, look, 6);
            template.AddComponent<BatonView>();
        }

        private void Awake()
        {
            batons = GetComponent<Batons>();
            slime = GetComponent<SpriteRenderer>();
            for (int i = 0; i < strokes.Length; i++) strokes[i] = transform.Find("Stroke " + i).GetComponent<LineRenderer>();
            back = transform.Find("Back").GetComponent<SpriteRenderer>();
            front = transform.Find("Front").GetComponent<SpriteRenderer>();
            spark = transform.Find("Spark").GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            shown = sinceSwing = 0f;
            LateUpdate();
        }

        private void LateUpdate()
        {
            shown += Time.deltaTime;
            float swing = (float)batons.Swing, size = Mathf.Abs(transform.lossyScale.y);
            bool done = swing >= 1f;
            if (done) sinceSwing += Time.deltaTime;
            float grow = Mathf.SmoothStep(0.4f, 1f, shown / Raise), leave = 1f - Mathf.Clamp01(sinceSwing / Fade);

            Vector2 along = (Vector2)batons.Direction(batons.Swing);
            Vector3 middle = transform.position;
            Put(front, middle + (Vector3)along * (float)Batons.Hand * size, along, grow * Mathf.Lerp(0.5f, 1f, leave), leave);
            Vector2 heading = (Vector2)batons.Heading, behind = Quaternion.Euler(0f, 0f, (float)batons.Side * 155f) * heading;
            Put(back, middle + (Vector3)behind * (float)Batons.Hand * size * 0.8f, behind, grow * 0.85f, leave);

            // The spark jumps around the tip a few times a second.
            bool hot = !done && batons.Now != Batons.Phase.WindUp;
            spark.enabled = hot;
            int beat = (int)(shown * 30f);
            spark.transform.position = middle + (Vector3)along * (float)Tuning.Batons.Reach * size * 0.98f;
            spark.transform.rotation = Quaternion.Euler(0f, 0f, beat * 137f);
            spark.transform.localScale = Vector3.one * (0.8f + 0.35f * (beat % 3));

            DrawStroke(swing, leave, middle, size);
        }

        private void Put(SpriteRenderer baton, Vector3 at, Vector2 along, float size, float alpha)
        {
            baton.transform.position = at;
            baton.transform.up = along;
            baton.transform.localScale = Vector3.one * size;
            baton.color = new Color(1f, 1f, 1f, alpha * slime.color.a);
        }

        private void DrawStroke(float swing, float leave, Vector3 middle, float size)
        {
            float from = Mathf.Lerp(swing, Mathf.Max(0f, swing - Tail), leave);
            for (int i = 0; i < strokes.Length; i++)
            {
                strokes[i].enabled = swing > 0.03f && leave > 0f;
                if (!strokes[i].enabled) continue;
                var (color, at, width) = Strokes[i];
                float reach = (float)Tuning.Batons.Reach * size;
                for (int p = 0; p < Points; p++)
                {
                    float turn = Mathf.Lerp((float)Batons.SwingFrom, (float)Batons.SwingTo, Mathf.Lerp(from, swing, p / (Points - 1f)));
                    Vector3 along = Quaternion.Euler(0f, 0f, turn * (float)batons.Side * Mathf.Rad2Deg) * (Vector2)batons.Heading;
                    path[p] = middle + along * reach * at;
                }
                strokes[i].SetPositions(path);
                strokes[i].widthMultiplier = reach * width * Mathf.Lerp(0.5f, 1f, leave);
                color.a *= leave * slime.color.a;
                strokes[i].startColor = strokes[i].endColor = color;
            }
        }
    }
}
