using System;
using System.Runtime.InteropServices;

namespace GameImprovements.Looks
{
    /// <summary>
    /// Draws a picture again with twice as many pixels each way, with lines as crisp as before. Plain numbers only, so it can
    /// work on a thread of its own while the match goes on.
    /// </summary>
    internal static unsafe class Redraw
    {
        private const int Strip = 96, Margin = 10;
        /// <summary>How far a pixel looks away from the nearest line. More makes lines crisper and thinner.</summary>
        private const float Pull = 1.55f;

        // Between two pixels, a quarter of the way from the second one: a curve through four neighbors.
        private const float A = -0.0703125f, B = 0.8671875f, C = 0.2265625f, D = -0.0234375f;

        /// <summary>Both pictures are plain rows of red, green, blue and opacity. "to" needs room for four times as many pixels.</summary>
        internal static void Twice(byte* from, int width, int height, byte* to)
        {
            int w = width * 2, h = height * 2, tall = Strip + 2 * Margin, plane = w * tall;
            // Everything in one block outside of the game's managed memory, so the game never has to stop and tidy up because of it.
            IntPtr block = Marshal.AllocHGlobal((plane * 7 + width * 20 + w * 3) * sizeof(float));
            try
            {
                float* large = (float*)block, edge = large + plane * 4, soft = edge + plane, step = soft + plane, rows = step + plane, light = rows + width * 20;
                for (int top = 0; top < h; top += Strip)
                {
                    int first = top - Margin;
                    for (int y = 0; y < tall; y++) Row(from, width, height, first + y, rows, large + y * w, plane);
                    Lines(large, plane, light, edge, w, tall);
                    Blur(edge, step, soft, w, tall);
                    Blur(soft, step, edge, w, tall);
                    int rowsHere = Math.Min(Strip, h - top);
                    for (int y = 0; y < rowsHere; y++) Draw(from, large, plane, edge, to, w, y + Margin, top + y);
                }
            }
            finally { Marshal.FreeHGlobal(block); }
        }

        /// <summary>One row of the larger picture. Colors are weighted with their opacity, so nothing bleeds in from the see-through parts.</summary>
        private static void Row(byte* from, int width, int height, int y, float* rows, float* into, int plane)
        {
            y = Math.Max(0, Math.Min(height * 2 - 1, y));
            int near = y >> 1, way = (y & 1) == 0 ? -1 : 1;
            for (int k = 0; k < 4; k++)
            {
                // the pixel itself, the next one on this side, the one after it, and the one on the other side
                int source = Math.Max(0, Math.Min(height - 1, near + (k == 0 ? -way : (k - 1) * way))) * width * 4;
                float* r = rows, g = rows + width * 5, b = rows + width * 10, a = rows + width * 15;
                for (int x = 0, at = k * width; x < width; x++, at++, source += 4)
                {
                    float alpha = from[source + 3] * (1f / 255f);
                    r[at] = from[source] * alpha; g[at] = from[source + 1] * alpha; b[at] = from[source + 2] * alpha; a[at] = from[source + 3];
                }
            }
            for (int c = 0; c < 4; c++)
            {
                float* row = rows + c * width * 5, line = into + c * plane;
                // up and down first, into the last part of the row buffer
                int free = width * 4;
                for (int x = 0; x < width; x++)
                {
                    float other = row[x], here = row[width + x], next = row[2 * width + x], far = row[3 * width + x];
                    float v = A * other + B * here + C * next + D * far;
                    float least = Math.Min(here, next), most = Math.Max(here, next);
                    row[free + x] = v < least ? least : v > most ? most : v;
                }
                for (int x = 0; x < width; x++)
                {
                    float left2 = row[free + Math.Max(0, x - 2)], left = row[free + Math.Max(0, x - 1)], here = row[free + x], right = row[free + Math.Min(width - 1, x + 1)], right2 = row[free + Math.Min(width - 1, x + 2)];
                    float v = A * right + B * here + C * left + D * left2, least = Math.Min(here, left), most = Math.Max(here, left);
                    line[2 * x] = v < least ? least : v > most ? most : v;
                    v = A * left + B * here + C * right + D * right2; least = Math.Min(here, right); most = Math.Max(here, right);
                    line[2 * x + 1] = v < least ? least : v > most ? most : v;
                }
            }
        }

        /// <summary>Where the picture changes quickly: 1 on a strong line, 0 inside a plain area.</summary>
        private static void Lines(float* large, int plane, float* light, float* edge, int w, int tall)
        {
            float* r = large, g = large + plane, b = large + 2 * plane, a = large + 3 * plane;
            for (int y = 0; y < tall; y++)
            {
                int up = Math.Max(0, y - 1) * w, mid = y * w, down = Math.Min(tall - 1, y + 1) * w;
                for (int x = 0; x < w; x++)
                {
                    // half opacity in it, so the outer rim of a black line counts too
                    light[x] = 0.3f * r[up + x] + 0.59f * g[up + x] + 0.11f * b[up + x] + 0.6f * a[up + x];
                    light[w + x] = 0.3f * r[mid + x] + 0.59f * g[mid + x] + 0.11f * b[mid + x] + 0.6f * a[mid + x];
                    light[2 * w + x] = 0.3f * r[down + x] + 0.59f * g[down + x] + 0.11f * b[down + x] + 0.6f * a[down + x];
                }
                for (int x = 0; x < w; x++)
                {
                    int l = Math.Max(0, x - 1), n = Math.Min(w - 1, x + 1);
                    float dx = light[n] - light[l] + 2f * (light[w + n] - light[w + l]) + light[2 * w + n] - light[2 * w + l];
                    float dy = light[2 * w + l] - light[l] + 2f * (light[2 * w + x] - light[x]) + light[2 * w + n] - light[n];
                    float strong = (float)Math.Sqrt(dx * dx + dy * dy) * (1f / 230f);
                    edge[mid + x] = strong > 1f ? 1f : strong;
                }
            }
        }

        private static void Blur(float* from, float* step, float* to, int w, int tall)
        {
            for (int y = 0; y < tall; y++)
                for (int x = 0, at = y * w; x < w; x++, at++)
                {
                    int l = x > 0 ? at - 1 : at, l2 = x > 1 ? at - 2 : l, n = x < w - 1 ? at + 1 : at, n2 = x < w - 2 ? at + 2 : n;
                    step[at] = 0.375f * from[at] + 0.25f * (from[l] + from[n]) + 0.0625f * (from[l2] + from[n2]);
                }
            for (int y = 0; y < tall; y++)
            {
                int mid = y * w, l = Math.Max(0, y - 1) * w, l2 = Math.Max(0, y - 2) * w, n = Math.Min(tall - 1, y + 1) * w, n2 = Math.Min(tall - 1, y + 2) * w;
                for (int x = 0; x < w; x++) to[mid + x] = 0.375f * step[mid + x] + 0.25f * (step[l + x] + step[n + x]) + 0.0625f * (step[l2 + x] + step[n2 + x]);
            }
        }

        /// <summary>Every pixel takes its color from a bit further away from the line next to it, which leaves less in between.</summary>
        private static void Draw(byte* from, float* large, int plane, float* edge, byte* to, int w, int y, int row)
        {
            float* r = large, g = large + plane, b = large + 2 * plane, a = large + 3 * plane;
            int mid = y * w, target = row * w * 4;
            for (int x = 0; x < w; x++, target += 4)
            {
                float dx = edge[mid + Math.Min(w - 1, x + 1)] - edge[mid + Math.Max(0, x - 1)], dy = edge[mid + w + x] - edge[mid - w + x];
                dx *= -Pull * 6f; dy *= -Pull * 6f;
                float far = dx * dx + dy * dy;
                if (far > Pull * Pull) { far = Pull / (float)Math.Sqrt(far); dx *= far; dy *= far; }
                float px = x + dx, py = y + dy;
                if (px < 0f) px = 0f; else if (px > w - 1.001f) px = w - 1.001f;
                int ix = (int)px, iy = (int)py;
                float fx = px - ix, fy = py - iy, p = (1f - fx) * (1f - fy), q = fx * (1f - fy), s = (1f - fx) * fy, t = fx * fy;
                int at = iy * w + ix;
                float alpha = p * a[at] + q * a[at + 1] + s * a[at + w] + t * a[at + w + 1];
                if (alpha < 0.5f)
                {
                    // see-through, but its color still counts for the smooth edge next to it
                    int first = ((row >> 1) * (w >> 1) + (x >> 1)) * 4;
                    to[target] = from[first]; to[target + 1] = from[first + 1]; to[target + 2] = from[first + 2]; to[target + 3] = 0;
                    continue;
                }
                float back = 255f / alpha;
                to[target] = Byte((p * r[at] + q * r[at + 1] + s * r[at + w] + t * r[at + w + 1]) * back);
                to[target + 1] = Byte((p * g[at] + q * g[at + 1] + s * g[at + w] + t * g[at + w + 1]) * back);
                to[target + 2] = Byte((p * b[at] + q * b[at + 1] + s * b[at + w] + t * b[at + w + 1]) * back);
                to[target + 3] = Byte(alpha);
            }
        }

        private static byte Byte(float value) => value <= 0f ? (byte)0 : value >= 254.5f ? (byte)255 : (byte)(value + 0.5f);
    }
}
