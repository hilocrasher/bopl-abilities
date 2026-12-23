using System.Collections.Generic;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// Flickering lightning along a path, with a few forks. Only for show: it uses Unity's random, which the
    /// match never sees. It turns grey while the player it belongs to is frozen in time.
    /// </summary>
    internal sealed class LightningView : MonoBehaviour
    {
        private const float Flicker = 0.045f, Piece = 1.1f, Width = 1.15f;
        private const int Forks = 3;
        private static readonly AnimationCurve Even = AnimationCurve.Constant(0f, 1f, 1f);
        private static readonly AnimationCurve Tapered = AnimationCurve.Linear(0f, 1f, 1f, 0.1f);

        private readonly List<Vector3> path = new List<Vector3>(), drawn = new List<Vector3>();
        private readonly LineRenderer[] forks = new LineRenderer[Forks];
        private LineRenderer line = null!;
        private float size, life, age, sinceFlicker = 1f, jag = 0.55f;
        private int owner = -1;

        internal static LightningView Along(List<Vec2> points, float size, float life, int owner, SpriteRenderer near)
        {
            LightningView view = Create(size, life, near);
            view.owner = owner;
            foreach (Vec2 point in points) view.path.Add((Vector2)point);
            view.LateUpdate();
            return view;
        }

        /// <summary>For lightning between two things that move.</summary>
        internal void Move(Vector2 from, Vector2 to)
        {
            path[0] = from;
            path[path.Count - 1] = to;
        }

        internal static void SkyStrike(Vec2 sky, Vec2 ground, float size, SpriteRenderer near)
        {
            LightningView view = Create(size * 1.9f, 0.28f, near);
            view.path.Add((Vector2)sky);
            view.path.Add((Vector2)ground);
            view.jag = 1.1f;
            view.LateUpdate();
            Object.FindObjectOfType<ShakableCamera>()?.AddTrauma(0.45f);
        }

        private static LightningView Create(float size, float life, SpriteRenderer near)
        {
            var thing = new GameObject("Lightning");
            var view = thing.AddComponent<LightningView>();
            view.size = size;
            view.life = life;
            view.line = Line(thing, "Line", near, Even);
            for (int i = 0; i < Forks; i++) view.forks[i] = Line(thing, "Fork " + i, near, Tapered);
            return view;
        }

        /// <summary>A line that looks like our lightning, for anything that wants to draw some.</summary>
        internal static LineRenderer Line(GameObject parent, string name, SpriteRenderer near, AnimationCurve? width = null, int order = 6)
        {
            LineRenderer line = Parts.Line(parent, name, 2, width ?? Tapered, near, order);
            line.sharedMaterial = BeamView.Light;
            line.numCornerVertices = 1;
            line.numCapVertices = 2;
            return line;
        }

        private void LateUpdate()
        {
            bool frozen = owner >= 0 && GameTime.IsTimeStoppedFor(owner);
            line.sharedMaterial = frozen ? BeamView.Grey : BeamView.Light;
            foreach (LineRenderer fork in forks) fork.sharedMaterial = line.sharedMaterial;
            if (frozen && drawn.Count > 0) return;

            age += Time.deltaTime;
            if (age >= life) { Destroy(gameObject); return; }
            sinceFlicker += Time.deltaTime;
            if (sinceFlicker >= Flicker) { sinceFlicker = 0f; Redraw(); }

            float left = Mathf.Clamp01((life - age) / Mathf.Min(0.12f, life * 0.5f));
            line.widthMultiplier = Width * size * Mathf.Lerp(0.15f, 1f, left);
            foreach (LineRenderer fork in forks) fork.widthMultiplier = line.widthMultiplier * 0.55f;
        }

        private void Redraw()
        {
            drawn.Clear();
            for (int i = 1; i < path.Count; i++) Jagged(path[i - 1], path[i], jag * Mathf.Min(size, 1.2f), drawn);
            drawn.Add(path[path.Count - 1]);
            Draw(line, drawn);

            foreach (LineRenderer fork in forks)
            {
                Vector3 root = drawn[Random.Range(0, drawn.Count)], along = (path[path.Count - 1] - path[0]).normalized;
                Vector3 way = Quaternion.Euler(0f, 0f, Random.Range(25f, 65f) * (Random.value < 0.5f ? -1f : 1f)) * along;
                var branch = new List<Vector3>();
                Jagged(root, root + way * Random.Range(1.5f, 3.6f) * size, jag * 0.7f, branch);
                branch.Add(root + way * 3f * size);
                Draw(fork, branch);
            }
        }

        internal static void Draw(LineRenderer line, List<Vector3> points)
        {
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i]);
        }

        /// <summary>Adds the start and a few crooked points on the way, but not the end.</summary>
        internal static void Jagged(Vector3 a, Vector3 b, float jag, List<Vector3> into)
        {
            Vector3 along = b - a, across = new Vector3(-along.y, along.x).normalized;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / (Piece * (jag > 1f ? 2f : 1f))));
            into.Add(a);
            for (int i = 1; i < pieces; i++) into.Add(a + along * (i / (float)pieces) + across * Random.Range(-jag, jag));
        }
    }
}
