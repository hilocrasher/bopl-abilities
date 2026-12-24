using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// Which platform can be reached from which with a plain jump, and how far it is to get anywhere that way.
    /// Everybody who has played a level for ten seconds knows this, so all bots share one map.
    /// </summary>
    internal sealed class Roads
    {
        private const int Most = 48;
        private const float None = 1e6f;
        private static readonly Roads shared = new Roads();
        private static readonly float[][] tables = new float[2][];

        private readonly float[,] far = new float[Most, Most];
        private readonly bool[,] next = new bool[Most, Most];
        private int count, madeAt = -9999;

        internal static Roads Of(View view)
        {
            if (view.Tick < shared.madeAt || view.Tick - shared.madeAt > 40 || shared.count != Mathf.Min(Most, view.Blocks.Count)) shared.Draw(view);
            return shared;
        }

        internal static void Forget() => shared.madeAt = -9999;

        /// <summary>How far to the side a running jump gets before it is this much higher or lower than where it started.</summary>
        private static float Leap(float higher, bool space)
        {
            float[] table = tables[space ? 1 : 0] ??= Table(space ? 0.5f : 1f);
            int i = Mathf.RoundToInt(20f - higher);
            return i < 0 ? 0f : table[Mathf.Min(i, table.Length - 1)];
        }

        private static float[] Table(float pull)
        {
            var table = new float[90]; // from 20 higher to 69 lower
            Physique can = Physique.Slime;
            Vector2 at = Vector2.zero, speed = new Vector2(can.Run * 0.9f, can.Jump);
            for (int t = 0; t < 400; t++)
            {
                speed.y -= can.Fall * pull * (1f + speed.y / can.FallSpeed);
                speed.x += can.Steer - can.Steer / (can.Run + can.Steer) * speed.x;
                at += speed / 60f;
                for (int i = 0; i < table.Length; i++) if (at.y >= 20f - i) table[i] = at.x;
            }
            return table;
        }

        private static Vector2 Extent(in Block block) => new Vector2(
            Mathf.Abs(block.Right.x) * block.Half.x + Mathf.Abs(block.Right.y) * block.Half.y + block.Round,
            Mathf.Abs(block.Right.y) * block.Half.x + Mathf.Abs(block.Right.x) * block.Half.y + block.Round);

        private void Draw(View view)
        {
            madeAt = view.Tick;
            count = Mathf.Min(Most, view.Blocks.Count);
            for (int i = 0; i < count; i++)
                for (int j = 0; j < count; j++)
                {
                    far[i, j] = i == j ? 0f : None;
                    next[i, j] = false;
                    if (i == j) continue;
                    ref Block a = ref view.Blocks[i];
                    ref Block b = ref view.Blocks[j];
                    Vector2 ea = Extent(a), eb = Extent(b), d = b.Middle - a.Middle;
                    float gap = Mathf.Max(0f, Mathf.Abs(d.x) - ea.x - eb.x), higher = d.y - eb.y * 0.4f - ea.y; // anywhere on its side will do
                    if (b.Middle.y + eb.y < view.Water + 1f || gap > Leap(higher, view.Space) * 0.85f || higher > 0f && gap <= 0f && d.y - eb.y - ea.y > (view.Space ? 11f : 5.4f)) continue;
                    next[i, j] = true;
                    far[i, j] = 4f + gap + Mathf.Abs(d.y) * 0.5f + (ea.x + eb.x) * 0.5f + (d.y < 0f && gap <= 0f ? ea.x : 0f);
                }
            for (int k = 0; k < count; k++)
                for (int i = 0; i < count; i++)
                {
                    float ik = far[i, k];
                    if (ik >= None) continue;
                    for (int j = 0; j < count; j++) if (ik + far[k, j] < far[i, j]) far[i, j] = ik + far[k, j];
                }
        }

        /// <summary>For tests: the route in words.</summary>
        internal string Say(View view, int on, int goal)
        {
            if (on < 0 || goal < 0 || on >= count || goal >= count) return $"from {on} to {goal}";
            string all = $"from {on} to {goal}: {far[on, goal]:0}, reach from here:";
            for (int c = 0; c < count; c++) if (next[on, c]) all += $" {c}({far[on, c]:0}+{far[c, goal]:0})";
            for (int c = 0; c < count; c++) all += $" | {c} {view.Blocks[c].Middle} +-{Extent(view.Blocks[c])}";
            return all;
        }

        /// <summary>The way from a place on a platform (or in the air: -1) to another one, going from platform to platform.</summary>
        internal float Way(View view, Vector2 at, int on, Vector2 to, int goal)
        {
            float straight = (to - at).magnitude;
            if (goal < 0 || goal >= count || on >= count) return straight;
            if (on == goal)
            {
                // Same platform, maybe on the other side of it: the way is along the edge.
                ref Block own = ref view.Blocks[on];
                float around = own.Around(0.76f), along = Mathf.Repeat(own.Along(to, 0.76f) - own.Along(at, 0.76f), around);
                return Mathf.Max(straight, Mathf.Min(along, around - along));
            }
            Vector2 middle = Vector2.zero, wide = Vector2.zero;
            if (on >= 0) { middle = view.Blocks[on].Middle; wide = Extent(view.Blocks[on]); }
            float best = None;
            for (int c = 0; c < count; c++)
            {
                if (on >= 0 && !next[on, c] || far[c, goal] >= None) continue;
                ref Block block = ref view.Blocks[c];
                Vector2 step = block.PointAt(block.Along(at, 0.5f), 0.5f);
                float rest = c == goal ? (to - step).magnitude : far[c, goal] + (block.Middle - step).magnitude * 0.5f;
                float first = (step - at).magnitude * (on < 0 ? 1.3f : 1f);
                if (on >= 0 && Mathf.Abs(step.x - middle.x) < wide.x && step.y < middle.y == at.y > middle.y)
                {
                    // Below this very platform: over one of its ends and back underneath.
                    Vector2 left = new Vector2(middle.x - wide.x - 1f, middle.y), right = new Vector2(middle.x + wide.x + 1f, middle.y);
                    first = Mathf.Min((left - at).magnitude + (step - left).magnitude, (right - at).magnitude + (step - right).magnitude);
                }
                float all = first + rest;
                if (all < best) best = all;
            }
            return best >= None ? straight + 25f : Mathf.Max(straight, best);
        }
    }
}
