using System.Collections.Generic;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// Where the dangerous things will be over the next second and a half, worked out once per look and shared by all bots.
    /// </summary>
    internal sealed class Guess
    {
        internal const int Steps = 32, TicksPerStep = 3;
        internal readonly View View;
        private readonly Vector2[][] paths;

        internal Guess(View view)
        {
            View = view;
            paths = new Vector2[view.Threats.Count][];
        }

        internal int Count => View.Threats.Count;
        internal ref Threat this[int i] => ref View.Threats[i];

        /// <summary>Middle of a threat this many ticks from the moment of the view.</summary>
        internal Vector2 At(int threat, int ticks)
        {
            Vector2[] path = paths[threat] ??= Path(View.Threats[threat]);
            return path[Mathf.Clamp(ticks / TicksPerStep, 0, Steps - 1)];
        }

        private Vector2[] Path(Threat threat)
        {
            var path = new Vector2[Steps];
            Vector2 at = threat.At, speed = threat.Speed;
            // Boulders and rocks are thick and heavy, everything else that bounces is small.
            bool heavy = threat.What == "Boulder" || threat.What == "Rock";
            float dt = TicksPerStep / 60f, room = 0f, thick = heavy ? threat.Size : 0.5f, back = threat.What == "Boulder" ? 1.3f : 1.6f, keep = threat.What == "Boulder" ? 0.7f : 0.93f;
            for (int i = 0; i < Steps; i++)
            {
                path[i] = at;
                if (threat.Kind == Danger.Line || speed == Vector2.zero && threat.Fall == 0f) continue;
                speed.y -= threat.Fall * dt;
                Vector2 next = at + speed * dt;
                room -= speed.magnitude * dt;
                if (room > thick + 0.1f) { at = next; continue; }
                View.NearestBlock(next, out room);
                for (int b = 0; room <= thick && b < View.Blocks.Count; b++)
                {
                    if (View.Blocks[b].Id == threat.Id || View.Blocks[b].Distance(next) > thick || !heavy && View.Blocks[b].Distance(at) < 0.3f) continue;
                    if (!threat.Bounces) { speed = Vector2.zero; threat.Fall = 0f; next = at; break; }
                    Vector2 n = View.Blocks[b].Normal(at);
                    float into = Vector2.Dot(speed, n);
                    if (heavy && into >= 0f) continue; // already on its way out
                    speed = (speed - back * into * n) * keep;
                    next = at;
                    break;
                }
                if (room <= thick) room = 0f;
                at = next;
            }
            return path;
        }

        /// <summary>How deadly it is to stand here at that moment: 0 is safe, 1 is certain death.</summary>
        internal float Risk(int threat, Vector2 at, float radius, int ticks, float margin)
        {
            ref Threat t = ref View.Threats[threat];
            float when = ticks / 60f;
            if (when < t.From || when > t.Until) return 0f;
            float apart;
            if (t.Kind == Danger.Line) apart = ToLine(at, t.At, t.To);
            else apart = (At(threat, ticks) - at).magnitude;
            float over = apart - t.Size - radius;
            if (over > margin) return 0f;
            if (over <= 0f) return t.Weight;
            float near = 1f - over / margin;
            return t.Weight * near * near * 0.45f;
        }

        internal static float ToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float along = d.sqrMagnitude < 0.01f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return (a + d * along - p).magnitude;
        }
    }
}
