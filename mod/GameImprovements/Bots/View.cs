using System.Collections.Generic;
using UnityEngine;

namespace GameImprovements.Bots
{
    internal enum Danger { Ball, Line, Blast }

    /// <summary>Something that kills: where it is, where it goes, and from when until when it hurts.</summary>
    internal struct Threat
    {
        internal int Id, Owner;
        internal Danger Kind;
        internal string What;
        internal Vector2 At, To, Speed;
        internal float Size, Fall, From, Until, Weight, Scale;
        internal bool Bounces, SparesOwner;
    }

    /// <summary>How a slime moves at the moment. Read from the slime itself, so stones, webs and the like count too.</summary>
    internal struct Physique
    {
        internal float Run, Gain, Jump, Sideways, Kept, Hop, Steer, Fall, FallSpeed;

        internal static readonly Physique Slime = new Physique { Run = 19f, Gain = 3f, Jump = 45f, Sideways = 0.6f, Kept = 1f, Hop = 0.01f, Steer = 3f, Fall = 1.7f, FallSpeed = 45f };

        /// <summary>Steering in the air for one tick. The game pushes first and slows down after that, so it never gets faster than running.</summary>
        internal float Glide(float speed, int move) => Legs.Rough ? speed + move * Steer - Steer / (Run + Steer) * speed : (speed + move * Steer) * (1f - Steer / (Run + Steer));
    }

    /// <summary>A slime, or whatever that player has turned into.</summary>
    internal struct Body
    {
        internal Physique Can;
        internal Vector2 Push;
        internal int Player, Team, BlockId;
        internal Vector2 At, Speed, Up, Aim;
        internal float Size, DoingFor;
        internal bool Ground, Hidden, Clone;
        internal string Doing; // "" for a plain slime
        internal SlimeController Slime;

        internal bool Transformed => Doing != "";
    }

    /// <summary>A list that hands out its items without copying them; the bots go through these thousands of times a second.</summary>
    internal sealed class Pile<T> where T : struct
    {
        private T[] items = new T[32];
        internal int Count { get; private set; }

        internal ref T this[int i] => ref items[i];
        internal void Clear() => Count = 0;
        internal void Add(T item)
        {
            if (Count == items.Length) System.Array.Resize(ref items, Count * 2);
            items[Count++] = item;
        }

        public Each GetEnumerator() => new Each { pile = this, at = -1 };

        public struct Each
        {
            internal Pile<T> pile;
            internal int at;
            public T Current => pile.items[at];
            public bool MoveNext() => ++at < pile.Count;
        }
    }

    internal struct Prize
    {
        internal Vector2 At;
        internal float Worth;
    }

    /// <summary>One moment of the match. A bot looks at the current one for itself and at an older one for everybody else.</summary>
    internal sealed class View
    {
        internal int Tick;
        internal readonly Pile<Block> Blocks = new Pile<Block>();
        internal readonly Pile<Body> Bodies = new Pile<Body>();
        internal readonly Pile<Threat> Threats = new Pile<Threat>();
        internal readonly Pile<Prize> Prizes = new Pile<Prize>();
        internal float Water, Pull;
        internal bool Space, Sinking;
        private Guess? guess;
        private readonly System.Collections.Generic.List<Vector2[]> paths = new System.Collections.Generic.List<Vector2[]>();
        private int pathsUsed;

        /// <summary>Room for one platform's way. Every view keeps its own, because a bot that reacts late still looks at old ones.</summary>
        internal Vector2[] NewPath()
        {
            if (pathsUsed == paths.Count) paths.Add(new Vector2[230]);
            return paths[pathsUsed++];
        }

        internal Guess Guess => guess ??= new Guess(this);

        internal void Clear()
        {
            Blocks.Clear(); Bodies.Clear(); Threats.Clear(); Prizes.Clear();
            guess = null;
            pathsUsed = 0;
        }

        internal int BlockIndex(int id)
        {
            for (int i = 0; i < Blocks.Count; i++) if (Blocks[i].Id == id) return i;
            return -1;
        }

        internal int NearestBlock(Vector2 point, out float distance)
        {
            int best = -1;
            distance = 9999f;
            for (int i = 0; i < Blocks.Count; i++)
            {
                ref Block block = ref Blocks[i];
                float reach = block.Reach + distance;
                if ((block.Middle - point).sqrMagnitude > reach * reach) continue;
                float d = block.Distance(point);
                if (d < distance) { distance = d; best = i; }
            }
            return best;
        }

        /// <summary>How far you can go from a point in a direction before a platform is in the way.</summary>
        internal float Free(Vector2 from, Vector2 direction, float upTo, float width = 0.3f, int ignore = -1)
        {
            float gone = 0f;
            for (int step = 0; step < 40 && gone < upTo; step++)
            {
                Vector2 p = from + direction * gone;
                float room = 60f;
                for (int i = 0; i < Blocks.Count; i++)
                {
                    ref Block block = ref Blocks[i];
                    float reach = block.Reach + room;
                    if (block.Id == ignore || (block.Middle - p).sqrMagnitude > reach * reach) continue;
                    float d = block.Distance(p);
                    if (d < room) room = d;
                }
                if (room < width) { if (gone > 1.5f) return gone; room = 0.5f; }
                gone += Mathf.Max(room - width * 0.5f, 0.35f);
            }
            return upTo;
        }

        internal bool Clear(Vector2 from, Vector2 to, float width = 0.3f)
        {
            Vector2 d = to - from;
            float length = d.magnitude;
            return length < 1f || Free(from, d / length, length - 0.9f, width) >= length - 0.9f;
        }

        internal bool Dead(Vector2 p) => p.y < Water + 0.6f || p.x < -104f || p.x > 104f || p.y > 57f;
    }
}
