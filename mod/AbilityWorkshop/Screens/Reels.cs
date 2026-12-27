using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using AbilityWorkshop.Shop;
using UnityEngine;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// Real moves, written down while the game played them: which picture was where, not the pictures themselves. They are
    /// drawn with what the game has loaded, so the film in the shop looks like the match.
    /// </summary>
    internal sealed class Reel
    {
        private struct Piece { internal ushort Id, Name; internal byte Who; internal float X, Y, Turn, Wide, High; internal Color Tone; }

        private static Dictionary<string, (int at, int size)>? index;
        private static byte[] file = System.Array.Empty<byte>();
        private static readonly Dictionary<string, Reel?> open = new Dictionary<string, Reel?>();
        private const string Mine = "bopl abilities ";

        private readonly string[] names;
        private readonly Piece[][] frames;
        private readonly int perSecond;
        internal readonly float Foe;
        /// <summary>What has to be in the picture: from where to where, and how high.</summary>
        internal readonly float Left, Right, Top;
        private static readonly string[] Small = { "dot", "smoke", "spark", "puff", "glow", "drop", "leaf", "halo", "ring", "star", "drip", "streak" };
        internal float Seconds => frames.Length / (float)perSecond;

        /// <summary>The film of this ability with this part, or nothing if there is none.</summary>
        internal static Reel? Of(string ability, Part part)
        {
            string key = ability + "__" + (part == Part.None ? "" : part.ToString());
            if (open.TryGetValue(key, out Reel? known)) return known;
            if (index == null) Open();
            if (open.Count > 40) open.Clear();
            Reel? reel = null;
            if (index!.TryGetValue(key, out var place)) reel = new Reel(new MemoryStream(file, place.at, place.size));
            return open[key] = reel;
        }

        private static void Open()
        {
            index = new Dictionary<string, (int, int)>();
            using Stream? all = typeof(Reel).Assembly.GetManifestResourceStream("films.bin");
            if (all == null) return;
            var copy = new MemoryStream();
            all.CopyTo(copy);
            file = copy.ToArray();
            using var from = new BinaryReader(new MemoryStream(file));
            int count = from.ReadUInt16();
            var sizes = new List<(string key, int size)>();
            for (int i = 0; i < count; i++) sizes.Add((from.ReadString(), from.ReadInt32()));
            int at = (int)from.BaseStream.Position;
            foreach (var (key, size) in sizes) { index[key] = (at, size); at += size; }
        }

        private Reel(Stream packed)
        {
            using var from = new BinaryReader(new DeflateStream(packed, CompressionMode.Decompress));
            Foe = from.ReadSingle();
            perSecond = from.ReadByte();
            names = new string[from.ReadUInt16()];
            for (int i = 0; i < names.Length; i++) names[i] = from.ReadString();
            var counts = new int[from.ReadUInt16()];
            for (int i = 0; i < counts.Length; i++) counts[i] = from.ReadUInt16();
            var all = new Piece[counts.Sum()];
            for (int i = 0; i < all.Length; i++) all[i].Id = from.ReadUInt16();
            for (int i = 0; i < all.Length; i++) all[i].Name = from.ReadUInt16();
            for (int i = 0; i < all.Length; i++) all[i].Who = from.ReadByte();
            for (int i = 0; i < all.Length; i++) all[i].X = from.ReadInt16() / 100f;
            for (int i = 0; i < all.Length; i++) all[i].Y = from.ReadInt16() / 100f;
            for (int i = 0; i < all.Length; i++) all[i].Turn = from.ReadByte() * 360f / 256f;
            for (int i = 0; i < all.Length; i++) all[i].Wide = from.ReadInt16() / 200f;
            for (int i = 0; i < all.Length; i++) all[i].High = from.ReadInt16() / 200f;
            for (int i = 0; i < all.Length; i++) { int c = from.ReadUInt16(); all[i].Tone = new Color((c >> 12) / 15f, (c >> 8 & 15) / 15f, (c >> 4 & 15) / 15f, (c & 15) / 15f); }
            frames = new Piece[counts.Length][];
            int start = 0;
            for (int i = 0; i < counts.Length; i++) { frames[i] = new System.ArraySegment<Piece>(all, start, counts[i]).ToArray(); start += counts[i]; }

            var tops = new List<float>();
            Right = Foe;
            foreach (Piece[] frame in frames)
            {
                float top = 2.5f;
                foreach (Piece piece in frame)
                {
                    if (piece.Id == 65535) continue;
                    string name = names[piece.Name];
                    bool slime = piece.Who != 0 && !name.StartsWith("bgEffect") && !name.StartsWith("death"), thing = piece.Who == 0 && name.StartsWith(Mine) && !System.Array.Exists(Small, name.Contains);
                    if (slime) { Left = Mathf.Min(Left, piece.X); Right = Mathf.Max(Right, piece.X); }
                    if ((slime || thing) && piece.X > -4f && piece.X < Foe + 5f) top = Mathf.Max(top, piece.Y + 1.2f);
                }
                tops.Add(Mathf.Min(top, 9f));
            }
            Left = Mathf.Max(Left, -4f);
            Right = Mathf.Min(Right, Foe + 7f);
            tops.Sort();
            Top = tops[(int)(tops.Count * 0.86f)];
        }

        /// <summary>One moment of it. Between two pictures everything glides on, so it's as smooth as the match.</summary>
        internal void Draw(Pen pen, float time, Material you, Material them)
        {
            float place = Mathf.Clamp(time * perSecond, 0f, frames.Length - 1.001f);
            int number = (int)place;
            float on = place - number;
            Piece[] now = frames[number], next = frames[Mathf.Min(number + 1, frames.Length - 1)];
            foreach (Piece piece in now)
            {
                Piece p = piece;
                if (p.Id == 65535) { pen.Bar(p.X, p.Y, p.Wide + 0.04f, p.High, p.Turn, p.Tone); continue; }
                foreach (Piece later in next)
                {
                    if (later.Id != p.Id) continue;
                    if ((later.X - p.X) * (later.X - p.X) + (later.Y - p.Y) * (later.Y - p.Y) > 36f) break;
                    p.X = Mathf.Lerp(p.X, later.X, on);
                    p.Y = Mathf.Lerp(p.Y, later.Y, on);
                    p.Turn = Mathf.LerpAngle(p.Turn, later.Turn, on);
                    if (p.Wide * later.Wide > 0f) p.Wide = Mathf.Lerp(p.Wide, later.Wide, on);
                    if (p.High * later.High > 0f) p.High = Mathf.Lerp(p.High, later.High, on);
                    p.Tone = Color.Lerp(p.Tone, later.Tone, on);
                    break;
                }
                string name = names[p.Name];
                Material? colors = p.Who == 1 ? you : p.Who == 2 ? them : null;
                Sprite? sprite = name.StartsWith(Mine) ? Props.Ours(name.Substring(Mine.Length), colors) : Props.Game(name, colors);
                pen.Stretch(sprite, p.X, p.Y, p.Wide, p.High, p.Turn, p.Tone);
            }
        }
    }
}
