using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// A platform or boulder the way the bots picture it: a rounded box that may be moving.
    /// Slimes stick to it all the way round, so a place on it is one number, going clockwise from its top left.
    /// </summary>
    internal struct Block
    {
        internal StickyRoundedRectangle Rect;
        internal int Id;
        internal Vector2 Middle, Half, Speed;
        internal Vector2 Right;
        internal float Round, Reach;
        internal bool Ice, Boulder;
        /// <summary>Where its middle will be, tick by tick. Nothing for one that stays or flies straight on.</summary>
        internal Vector2[]? Path;

        /// <summary>Straight on is only a good guess for a moment, so after that it stays put.</summary>
        internal Vector2 MiddleAt(float later)
        {
            if (Path == null || Legs.Rough) return Middle + Speed * Mathf.Min(later, 0.667f);
            int tick = (int)(later * 60f + 0.5f);
            return Path[tick < Path.Length ? tick : Path.Length - 1];
        }

        internal Vector2 Up => new Vector2(-Right.y, Right.x);
        internal float Around(float radius) => 4f * (Half.x + Half.y) + 2f * Mathf.PI * (Round + radius);

        private Vector2 Inside(Vector2 point, float later)
        {
            Vector2 d = point - MiddleAt(later);
            return new Vector2(d.x * Right.x + d.y * Right.y, d.y * Right.x - d.x * Right.y);
        }

        private Vector2 Outside(Vector2 d) => new Vector2(d.x * Right.x - d.y * Right.y, d.x * Right.y + d.y * Right.x);

        /// <summary>How far a point is from the surface. Below 0 is inside.</summary>
        internal float Distance(Vector2 point, float later = 0f)
        {
            Vector2 d = Inside(point, later);
            float x = Mathf.Abs(d.x) - Half.x, y = Mathf.Abs(d.y) - Half.y;
            if (x > 0f && y > 0f) return Mathf.Sqrt(x * x + y * y) - Round;
            return (x > y ? x : y) - Round;
        }

        internal Vector2 Normal(Vector2 point, float later = 0f)
        {
            Vector2 d = Inside(point, later);
            float x = Mathf.Abs(d.x) - Half.x, y = Mathf.Abs(d.y) - Half.y;
            Vector2 n;
            if (x > 0f && y > 0f) n = new Vector2(x, y).normalized;
            else n = x > y ? Vector2.right : Vector2.up;
            return Outside(new Vector2(d.x < 0f ? -n.x : n.x, d.y < 0f ? -n.y : n.y));
        }

        /// <summary>Where a slime of this size sits when it is this far along the edge.</summary>
        internal Vector2 PointAt(float along, float radius, float later = 0f)
        {
            float around = Around(radius), corner = (Round + radius) * Mathf.PI * 0.5f, far = Round + radius;
            along %= around;
            if (along < 0f) along += around;
            Vector2 d;
            float w = Half.x * 2f, h = Half.y * 2f;
            if (along < w) d = new Vector2(-Half.x + along, Half.y + far);
            else if ((along -= w) < corner) d = Half + Turn(Mathf.PI * 0.5f - along / far) * far;
            else if ((along -= corner) < h) d = new Vector2(Half.x + far, Half.y - along);
            else if ((along -= h) < corner) d = new Vector2(Half.x, -Half.y) + Turn(-along / far) * far;
            else if ((along -= corner) < w) d = new Vector2(Half.x - along, -Half.y - far);
            else if ((along -= w) < corner) d = -Half + Turn(-Mathf.PI * 0.5f - along / far) * far;
            else if ((along -= corner) < h) d = new Vector2(-Half.x - far, -Half.y + along);
            else d = new Vector2(-Half.x, Half.y) + Turn(Mathf.PI - (along - h) / far) * far;
            return MiddleAt(later) + Outside(d);
        }

        internal float Along(Vector2 point, float radius, float later = 0f)
        {
            Vector2 d = Inside(point, later);
            float x = Mathf.Abs(d.x) - Half.x, y = Mathf.Abs(d.y) - Half.y, far = Round + radius, corner = far * Mathf.PI * 0.5f;
            float w = Half.x * 2f, h = Half.y * 2f;
            if (x > 0f && y > 0f)
            {
                float turn = Mathf.Atan2(y, x) * far; // 0 at the side, a whole corner at the top
                if (d.x > 0f && d.y > 0f) return w + corner - turn;
                if (d.x > 0f) return w + corner + h + turn;
                if (d.y < 0f) return w + corner * 2f + h + w + corner - turn;
                return Around(radius) - corner + turn;
            }
            if (x > y) return d.x > 0f ? w + corner + (Half.y - d.y) : w * 2f + corner * 3f + h + (d.y + Half.y);
            return d.y > 0f ? d.x + Half.x : w + corner * 2f + h + (Half.x - d.x);
        }

        private static Vector2 Turn(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }
}
