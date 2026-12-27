using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AbilityWorkshop.Screens
{
    /// <summary>
    /// Finds the pictures for the little scene in the shop while the game runs: the ones the game has loaded anyway,
    /// and those of BoplAbilities, if it's there. None of the game's pictures are in this mod.
    /// </summary>
    internal static class Props
    {
        private const int Most = 240;
        private static readonly Dictionary<string, Sprite> all = new Dictionary<string, Sprite>();
        private static readonly Dictionary<(Sprite, Material?), Sprite> cuts = new Dictionary<(Sprite, Material?), Sprite>();
        private static readonly Dictionary<string, Texture2D> own = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> missing = new HashSet<string>();
        private static float searched = -99f;

        /// <summary>A picture of the game by its name, ready to draw at any size. With a player's colors for what the player turns into.</summary>
        internal static Sprite? Game(string name, Material? colors = null) => Find(name) is { } found ? Cut(found, colors) : null;

        /// <summary>A picture of BoplAbilities. It's sharp at any size already.</summary>
        internal static Sprite? Ours(string name, Material? colors = null) => Find("bopl abilities " + name) is { } found ? colors != null ? Cut(found, colors) : found : null;

        /// <summary>BoplAbilities loads the pictures of its newer weapons when somebody uses them first.</summary>
        private static Sprite? Fetch(string picture)
        {
            try { return HarmonyLib.AccessTools.Method("BoplAbilities.Core.Artwork:Gear")?.Invoke(null, new object[] { picture.Split('@')[0] }) as Sprite; }
            catch (System.Exception) { return null; }
        }

        private static Sprite? Find(string name)
        {
            if (all.TryGetValue(name, out Sprite known) && known != null) return known;
            // Looking through everything takes a moment, so not again and again for something that isn't there.
            if (missing.Contains(name) && Time.unscaledTime - searched < 10f) return null;
            searched = Time.unscaledTime;
            missing.Clear();
            foreach (Sprite sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                if (sprite.name.Length == 0) continue;
                if (!all.TryGetValue(sprite.name, out Sprite there) || there == null) all[sprite.name] = sprite;
                if (sprite.texture != null) all[sprite.name + "@" + sprite.texture.name] = sprite; // some names exist twice
            }
            if (all.TryGetValue(name, out known) && known != null) return known;
            if (name.StartsWith("bopl abilities ") && Fetch(name.Substring(15)) is { } fresh) return all[name] = fresh;
            missing.Add(name);
            return null;
        }

        /// <summary>A small copy that doesn't get jagged. It keeps the size in the world and the point it turns around.</summary>
        private static Sprite Cut(Sprite from, Material? colors)
        {
            if (cuts.TryGetValue((from, colors), out Sprite known) && known != null) return known;
            Rect part = from.textureRect;
            // Sharp enough for a big screen, and no bigger: hundreds of these add up.
            int side = Mathf.Clamp(Mathf.ClosestPowerOfTwo((int)(Mathf.Max(from.bounds.size.x, from.bounds.size.y) * 60f)), 64, 512);
            Texture2D sheet = from.texture;
            RenderTexture before = RenderTexture.active;
            RenderTexture now = RenderTexture.GetTemporary(side, side, 0, RenderTextureFormat.ARGB32);
            now.filterMode = FilterMode.Bilinear;
            RenderTexture.active = now;
            GL.Clear(false, true, Color.clear);
            // The game cuts away what's empty around a picture, so it goes back to its place in the whole one.
            Rect whole = from.rect;
            Vector2 gap = from.textureRectOffset;
            RenderTexture piece = RenderTexture.GetTemporary(Mathf.Max(8, (int)part.width), Mathf.Max(8, (int)part.height), 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(sheet, piece, new Vector2(part.width / sheet.width, part.height / sheet.height), new Vector2(part.x / sheet.width, part.y / sheet.height));
            RenderTexture colored = piece;
            if (colors != null)
            {
                colored = RenderTexture.GetTemporary(piece.width, piece.height, 0, RenderTextureFormat.ARGB32);
                RenderTexture.active = colored;
                GL.Clear(false, true, Color.clear);
                Graphics.Blit(piece, colored, colors);
            }
            RenderTexture.active = now;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, whole.width, whole.height, 0f);
            Graphics.DrawTexture(new Rect(gap.x, whole.height - gap.y - part.height, part.width, part.height), colored, Plain);
            GL.PopMatrix();
            var made = new Texture2D(side, side, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            made.ReadPixels(new Rect(0f, 0f, side, side), 0, 0);
            made.Apply(true, true);
            RenderTexture.active = before;
            if (colored != piece) RenderTexture.ReleaseTemporary(colored);
            RenderTexture.ReleaseTemporary(piece);
            RenderTexture.ReleaseTemporary(now);
            var pivot = new Vector2(from.pivot.x / whole.width, from.pivot.y / whole.height);
            Sprite small = Sprite.Create(made, new Rect(0f, 0f, side, side), pivot, 100f, 0, SpriteMeshType.FullRect);
            sizes[small] = from.bounds.size;
            return cuts[(from, colors)] = small;
        }

        /// <summary>Between two films, when nothing is being shown: lets go of the copies after somebody has looked at very many.</summary>
        internal static void Tidy()
        {
            if (cuts.Count < Most || Preview.Frozen != null) return;
            foreach (Sprite cut in cuts.Values)
            {
                if (cut == null) continue;
                Object.Destroy(cut.texture);
                Object.Destroy(cut);
            }
            cuts.Clear();
            sizes.Clear();
        }

        private static readonly Dictionary<Sprite, Vector2> sizes = new Dictionary<Sprite, Vector2>();
        private static Material? plain;
        /// <summary>Copies the pixels as they are, see-through ones too.</summary>
        private static Material Plain => plain != null ? plain : plain = new Material(Shader.Find("Hidden/BlitCopy"));

        /// <summary>How big it is in the game, in the game's own units.</summary>
        internal static Vector2 SizeOf(Sprite sprite) => sizes.TryGetValue(sprite, out Vector2 size) ? size : (Vector2)sprite.bounds.size;

        /// <summary>One of this mod's own pictures.</summary>
        internal static Texture2D Own(string name)
        {
            if (own.TryGetValue(name, out Texture2D known) && known != null) return known;
            using Stream file = typeof(Props).Assembly.GetManifestResourceStream(name + ".png")!;
            var bytes = new byte[file.Length];
            int read = 0;
            while (read < bytes.Length) read += file.Read(bytes, read, bytes.Length - read);
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            picture.LoadImage(bytes, true);
            return own[name] = picture;
        }
    }
}
