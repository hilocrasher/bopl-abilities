using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>Our own drawings, packed inside the DLL.</summary>
    internal static class Artwork
    {
        /// <summary>Name and picture. The last ones aren't abilities, they show which arrow comes next.</summary>
        private static readonly (string name, string file)[] IconFiles =
        {
            ("Repulsor", "repulsor"), ("Shield", "shield"), ("Batons", "batons"), ("Hawkeye's Bow", "bow_explosive"), ("Mjolnir", "mjolnir"), ("Hulk Smash", "hulk_smash"), ("Web Shot", "web_shot"), ("Sling Ring", "sling_ring"), ("bow_fire", "bow_fire"), ("bow_gravity", "bow_gravity"),
        };
        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
        private static Material? plain;

        internal static Sprite Glove { get; private set; } = null!;
        internal static Sprite Ring { get; private set; } = null!;
        internal static Sprite Orb { get; private set; } = null!;
        internal static Sprite Shield { get; private set; } = null!;
        internal static Sprite Pointer { get; private set; } = null!;
        internal static Sprite Baton { get; private set; } = null!;
        internal static Sprite Spark { get; private set; } = null!;
        internal static Sprite Well { get; private set; } = null!;
        internal static Sprite Hammer { get; private set; } = null!;
        internal static Sprite HammerHandle { get; private set; } = null!;
        internal static Sprite Pull { get; private set; } = null!;
        internal static Sprite HulkBody { get; private set; } = null!;
        internal static Sprite HulkRim { get; private set; } = null!;
        internal static Sprite Fist { get; private set; } = null!;
        internal static Sprite FistRim { get; private set; } = null!;
        internal static Sprite Pancake { get; private set; } = null!;
        internal static Sprite Bang { get; private set; } = null!;
        internal static Sprite Puff { get; private set; } = null!;
        internal static Sprite WebGlove { get; private set; } = null!;
        internal static Sprite SnapGlove { get; private set; } = null!;
        internal static Sprite RingHand { get; private set; } = null!;
        internal static Sprite WebBall { get; private set; } = null!;
        internal static Sprite WebPatch { get; private set; } = null!;
        internal static Sprite Cocoon { get; private set; } = null!;
        internal static Sprite Portal { get; private set; } = null!;
        internal static Sprite PortalSparks { get; private set; } = null!;
        internal static Sprite Dot { get; private set; } = null!;
        internal static Sprite Halo { get; private set; } = null!;
        /// <summary>In the order of the Stone list.</summary>
        internal static Sprite[] Gems { get; private set; } = null!;
        /// <summary>In the order of the Section list.</summary>
        internal static Sprite[] SectionSigns { get; private set; } = null!;
        internal static Sprite SnapBadge { get; private set; } = null!;
        /// <summary>In the order of the Tip list.</summary>
        internal static Sprite[] Tips { get; private set; } = null!;

        /// <summary>Draws a sprite as it is, without the player colour swap.</summary>
        internal static Material Plain => plain != null ? plain : plain = Keep(new Material(Shader.Find("Sprites/Default")));

        internal static Sprite Icon(string name) => Icons[name];

        internal static void Load(Sprite gameIcon)
        {
            LoadIcons(gameIcon);
            Glove = Picture("glove", new Vector2(40f / 240f, 80f / 240f), 114f);
            Ring = Picture("ring", new Vector2(0.5f, 0.5f), 114f, allWhite: true);
            Orb = Picture("orb", new Vector2(0.5f, 0.5f), 114f);
            Shield = Picture("shield", new Vector2(0.5f, 0.5f), 70.5f);
            Pointer = Picture("pointer", new Vector2(0.5f, 0.5f), 90f, allWhite: true);
            Baton = Picture("baton", new Vector2(0.5f, 0.215f), 72f); // held at the grip
            Spark = Picture("spark", new Vector2(0.5f, 0.5f), 90f);
            Pull = Picture("pull", new Vector2(0.5f, 0.5f), 90f, allWhite: true);
            Hammer = Picture("hammer", new Vector2(0.5f, 0.5f), 102f);
            HammerHandle = Picture("hammer_handle", new Vector2(0.5f, 0.5f), 102f);
            var middle = new Vector2(0.5f, 0.5f);
            HulkBody = Picture("hulk_body", new Vector2(0.5f, 238f / 440f), 75f);
            HulkRim = Picture("hulk_rim", new Vector2(0.5f, 238f / 440f), 75f);
            Fist = Picture("hulk_fist", middle, 75f);
            FistRim = Picture("hulk_fist_rim", middle, 75f);
            Pancake = Picture("pancake", middle, 90f);
            Bang = Picture("bang", middle, 60f);
            Puff = Picture("puff", middle, 90f, allWhite: true);
            Well = Picture("well", new Vector2(0.5f, 0.5f), 90f);
            var wrist = new Vector2(40f / 240f, 80f / 240f);
            WebGlove = Picture("web_glove", wrist, 114f);
            SnapGlove = Picture("snap_glove", wrist, 114f);
            RingHand = Picture("ring_hand", wrist, 114f);
            WebBall = Picture("web_ball", middle, 96f);
            WebPatch = Picture("web_patch", new Vector2(0.5f, 60f / 260f), 180f); // so the web reaches 1 from the ground up
            Cocoon = Picture("cocoon", middle, 90f);
            Portal = Picture("portal", middle, 142f); // so the inside of the ring has radius 1
            PortalSparks = Picture("portal_sparks", middle, 142f);
            Dot = Picture("dot", middle, 56f, allWhite: true); // 1 across
            Halo = Picture("halo", middle, 182f, allWhite: true); // 1 across, a round line
            Gems = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(new[] { "space", "mind", "reality", "power", "time", "soul" }, n => Picture("gem_" + n, middle, 90f)));
            SectionSigns = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(new[] { "shoot", "smash", "place", "escape", "tricks" }, n => Picture("sign_" + n, middle, 100f, allWhite: true)));
            SnapBadge = Picture("icon_snap", middle, 100f);
            var neck = new Vector2(0.5f, 30f / 140f);
            Tips = new[] { Picture("tip_explosive", neck, 100f), Picture("tip_fire", neck, 100f), Picture("tip_gravity", neck, 100f) };
        }

        /// <summary>
        /// The icons above a slime use a shader that expects the layout of the game's own icon sheet:
        /// the same size, the same cells, and a team-coloured disc in the top left one. So we build a
        /// sheet like that, filled with our own drawings from the bottom up.
        /// </summary>
        private static void LoadIcons(Sprite gameIcon)
        {
            Texture2D theirs = gameIcon.texture;
            var cell = gameIcon.rect.size;
            var sheet = Keep(new Texture2D(theirs.width, theirs.height, TextureFormat.RGBA32, mipChain: true));
            sheet.filterMode = theirs.filterMode;
            sheet.anisoLevel = theirs.anisoLevel;
            sheet.SetPixels32(new Color32[theirs.width * theirs.height]);
            DrawDisc(sheet, 169, theirs.height - 141);
            int perRow = theirs.width / (int)cell.x;
            for (int i = 0; i < IconFiles.Length; i++)
            {
                Texture2D icon = Decode("icon_" + IconFiles[i].file);
                if (icon.width != (int)cell.x || icon.height != (int)cell.y)
                    throw new InvalidDataException($"Icon {IconFiles[i].file} is {icon.width}x{icon.height}, expected {cell.x}x{cell.y}.");
                var area = new RectInt(i % perRow * icon.width, i / perRow * icon.height, icon.width, icon.height);
                sheet.SetPixels32(area.x, area.y, area.width, area.height, icon.GetPixels32());
                UnityEngine.Object.Destroy(icon);
                Icons[IconFiles[i].name] = Keep(Sprite.Create(sheet, new Rect(area.x, area.y, area.width, area.height),
                    new Vector2(0.5f, 0.5f), gameIcon.pixelsPerUnit, 0, SpriteMeshType.FullRect));
            }
            sheet.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        }

        /// <summary>The disc behind every icon. White and grey, because the game multiplies it by the team colour.</summary>
        private static void DrawDisc(Texture2D sheet, int x, int y)
        {
            const int radius = 104, rim = 14;
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float shade = Mathf.Lerp(1f, 0.565f, distance - (radius - rim) + 0.5f);
                sheet.SetPixel(x + dx, y + dy, new Color(shade, shade, shade, Mathf.Clamp01(radius + 0.5f - distance)));
            }
        }

        private static Sprite Picture(string name, Vector2 pivot, float pixelsPerUnit, bool allWhite = false)
        {
            Texture2D texture = Keep(Decode(name));
            if (allWhite)
            {
                // The see-through pixels are black, which would give white shapes a thin grey edge.
                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
                texture.SetPixels32(pixels);
                texture.Apply();
            }
            return Keep(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect));
        }

        private static Texture2D Decode(string name)
        {
            using Stream? stream = typeof(Artwork).Assembly.GetManifestResourceStream(name + ".png");
            if (stream == null) throw new FileNotFoundException($"Picture {name} is missing from the mod.");
            var bytes = new byte[stream.Length];
            int read = 0;
            while (read < bytes.Length) read += stream.Read(bytes, read, bytes.Length - read);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true);
            if (!texture.LoadImage(bytes)) throw new InvalidDataException($"Picture {name} could not be read.");
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        /// <summary>Stops Unity from clearing it away when a level loads.</summary>
        private static T Keep<T>(T asset) where T : UnityEngine.Object
        {
            asset.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return asset;
        }
    }
}
