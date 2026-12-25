using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// The game's walking and jumping, worked out ahead of time in the bot's head. The numbers are the game's own
    /// (PlayerPhysics), so a jump that lands here also lands in the match, unless something moves.
    /// </summary>
    internal struct Legs
    {
        internal const float Tick = 1f / 60f;

        internal Vector2 At, Speed, Push;
        internal bool Ground, Dead, Landed;
        internal int Block, Pinched;
        /// <summary>Ticks it touches a second platform. Whoever keeps pushing into a narrowing gap gets squashed there.</summary>
        internal int Tight;
        /// <summary>How much the last landing only brushed the platform: 0 is straight onto it, 1 is just along its side.</summary>
        internal float Brushed;
        internal float Along, Run, Radius;
        private Physique can;
        private int clear; // ticks for which nothing can be close enough to matter

        /// <summary>For comparing: the way it was before the bots knew about steering in the air and platforms that go in circles.</summary>
        internal static bool Rough;

        internal static Legs From(View view, Body body)
        {
            var legs = new Legs { At = body.At, Speed = body.Speed, Push = body.Push, Radius = 0.76f * body.Size, Block = -1, can = body.Can };
            if (!body.Ground) return legs;
            legs.Block = view.BlockIndex(body.BlockId);
            if (legs.Block < 0) return legs;
            legs.Ground = true;
            ref Block block = ref view.Blocks[legs.Block];
            legs.Along = block.Along(body.At, legs.Radius);
            Vector2 n = block.Normal(body.At);
            legs.Run = Mathf.Clamp(Vector2.Dot(body.Speed - block.Speed, new Vector2(n.y, -n.x)), -body.Can.Run, body.Can.Run);
            legs.Speed = legs.Push = Vector2.zero;
            return legs;
        }

        /// <summary>In the air at this place and speed, for anything that isn't walking there itself.</summary>
        internal static Legs Flying(Body body, Vector2 at, Vector2 speed) => new Legs { At = at, Speed = speed, Radius = 0.76f * body.Size, Block = -1, can = body.Can };

        /// <summary>One tick. On the ground, move is along the edge (1 is clockwise); in the air it is left or right.</summary>
        internal void Step(View view, int move, bool jump, float later)
        {
            if (Dead) return;
            Landed = false;
            if (Ground)
            {
                ref Block block = ref view.Blocks[Block];
                Vector2 n = block.Normal(At, later);
                if (jump)
                {
                    float up = Mathf.Clamp01(n.y + 1f);
                    Speed = new Vector2(n.y, -n.x) * Run * can.Kept + new Vector2(n.x * can.Sideways, up) * can.Jump;
                    At += Speed * can.Hop + n * 0.05f;
                    Speed.x = can.Glide(Speed.x, move);
                    At += Speed * Tick;
                    Ground = false;
                    Block = -1;
                    Run = 0f;
                    clear = 0;
                    return;
                }
                if (move == 0) Run *= block.Ice ? 0.87f : 0.5f;
                else
                {
                    if (Run * move < 0f) Run = 0f;
                    Run = Mathf.Clamp(Run + move * can.Gain, -can.Run, can.Run);
                }
                Vector2 before = At;
                float next = Along + Run * Tick;
                At = block.PointAt(next, Radius, later);
                if (clear-- > 0) { Along = next; return; }
                int other = Nearest(view, later, Block, 6f, out float room);
                if (other >= 0 && room < Radius + 0.12f) Tight++;
                if (other < 0) { clear = 4; Along = next; }
                else if (room < 0.15f && Pinched++ > 1) Dead = true; // two platforms on one slime
                else if (room < Radius + 0.04f && Run != 0f && view.Blocks[other].Distance(before, later) > room)
                {
                    Run = 0f; // it's in the way
                    At = block.PointAt(Along, Radius, later);
                }
                else Along = next;
            }
            else
            {
                float pull = can.Fall * view.Pull;
                Speed.y = Rough ? Speed.y - pull - pull / can.FallSpeed * Speed.y : (Speed.y - pull) * (1f - pull / can.FallSpeed);
                Vector2 fall = (Speed + Push) * Tick; // the game feels for the ground before and after it steers
                Speed.x = can.Glide(Speed.x, move);
                Vector2 from = At, way = (Speed + Push) * Tick;
                At += way;
                Push *= 0.95f;
                if (clear-- <= 0)
                {
                    int i = Nearest(view, later, -1, 8f, out float room);
                    if (i >= 0 && room <= Radius + way.magnitude && (Touches(ref view.Blocks[i], from, fall, later) || Touches(ref view.Blocks[i], from, way, later)))
                    {
                        ref Block block = ref view.Blocks[i];
                        Ground = Landed = true;
                        Block = i;
                        Along = block.Along(At, Radius, later);
                        Vector2 n = block.Normal(At, later);
                        Brushed = 1f + Mathf.Min(0f, Vector2.Dot(way, n) / Mathf.Max(0.001f, way.magnitude));
                        Run = Mathf.Clamp(Speed.x * n.y - Speed.y * n.x, -can.Run, can.Run);
                        At = block.PointAt(Along, Radius, later);
                        Speed = Push = Vector2.zero;
                        clear = 0;
                    }
                    else clear = (int)((room - Radius) / ((Speed.magnitude + Push.magnitude + 12f) * Tick)) - 1;
                }
            }
            if (view.Dead(At)) Dead = true;
        }

        /// <summary>
        /// The game feels for the ground with three thin rays that go the way the slime flies: from its front and from both sides.
        /// What lies between those three points can dip into a platform without landing on it.
        /// </summary>
        private bool Touches(ref Block block, Vector2 from, Vector2 way, float later)
        {
            float long_ = way.magnitude;
            if (long_ < 0.0001f) return false;
            Vector2 ahead = way / long_, side = new Vector2(-ahead.y, ahead.x) * Radius;
            for (int k = 0; k < 3; k++)
            {
                Vector2 start = from + (k == 0 ? ahead * Radius : k == 1 ? -side : side);
                if (block.Distance(start, later) > 0f && block.Distance(start + way, later) > 0f) continue;
                At = k == 0 ? start + way : from + way;
                return true;
            }
            return false;
        }

        /// <summary>The nearest platform apart from one, if there is any within that distance.</summary>
        private int Nearest(View view, float later, int except, float within, out float room)
        {
            int best = -1;
            room = within;
            for (int i = 0; i < view.Blocks.Count; i++)
            {
                if (i == except) continue;
                ref Block block = ref view.Blocks[i];
                float reach = block.Reach + room;
                Vector2 d = At - block.MiddleAt(later);
                if (d.x * d.x + d.y * d.y > reach * reach) continue;
                float away = block.Distance(At, later);
                if (away >= room) continue;
                room = away;
                best = i;
            }
            return best;
        }
    }
}
