using System;
using System.Collections.Generic;
using AbilityWorkshop.Online;
using HarmonyLib;
using Steamworks;
using UnityEngine;
using UnityEngine.UI;

namespace AbilityWorkshop.Screens
{
    /// <summary>What the pages show of a player: the slime in its color, its name, and pictures of abilities.</summary>
    internal static class Slimes
    {
        private static Sprite[]? happy, sad;

        /// <summary>After a round with Random the game shows what it turned into. For the next round it's Random again.</summary>
        internal static Sprite Icon(Player player, int slot)
        {
            int at = SteamManager.instance.abilityIcons.IndexOf(player.Abilities[slot].name);
            return at < 0 ? player.AbilityIcons[slot] : SteamManager.instance.abilityIcons.GetSprite(at);
        }

        internal static Image Show(Transform parent, float x, float y, float size, Player player, bool won = true)
        {
            if (happy == null || happy.Length == 0 || happy[0] == null)
            {
                HandleAbilitySelectUI ui = WinnerTriangleCanvas.instance.charStatsList.abilitySelectUi;
                happy = AccessTools.FieldRefAccess<HandleAbilitySelectUI, Sprite[]>("WinnerCharacters")(ui);
                sad = AccessTools.FieldRefAccess<HandleAbilitySelectUI, Sprite[]>("LoserCharacters")(ui);
            }
            Sprite face = won ? happy![0] : sad![0];
            Image picture = Draw.Picture(parent, x, y, size, size, Small(face, player.Color));
            float wide = face.textureRect.width / face.textureRect.height; // the copy is square, the face is not
            picture.preserveAspect = false;
            picture.rectTransform.sizeDelta = new Vector2(size * Mathf.Min(1f, wide), size * Mathf.Min(1f, 1f / wide));
            return picture;
        }

        private static readonly Dictionary<(Sprite, Material), Sprite> small = new Dictionary<(Sprite, Material), Sprite>();

        /// <summary>A copy of the game's big picture, already in its colors. Shrunk by halves, so nothing gets jagged.</summary>
        private static Sprite Small(Sprite from, Material colors)
        {
            const int Size = 256;
            if (small.TryGetValue((from, colors), out Sprite known) && known != null) return known;
            Rect part = from.textureRect;
            Texture2D sheet = from.texture;
            RenderTexture before = RenderTexture.active;
            RenderTexture big = RenderTexture.GetTemporary(Size * 8, Size * 8, 0, RenderTextureFormat.ARGB32), now = RenderTexture.GetTemporary(Size * 8, Size * 8, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(sheet, big, new Vector2(part.width / sheet.width, part.height / sheet.height), new Vector2(part.x / sheet.width, part.y / sheet.height));
            RenderTexture.active = now;
            GL.Clear(false, true, Color.clear);
            Graphics.Blit(big, now, colors);
            RenderTexture.ReleaseTemporary(big);
            while (now.width > Size)
            {
                RenderTexture half = RenderTexture.GetTemporary(now.width / 2, now.height / 2, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(now, half);
                RenderTexture.ReleaseTemporary(now);
                now = half;
            }
            RenderTexture.active = now;
            var made = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            made.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
            made.Apply(true, true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(now);
            return small[(from, colors)] = Sprite.Create(made, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        internal static string Name(Player player)
        {
            if (Seats.IsGuest(player)) return "guest";
            if (Seats.IsBot(player)) return "bot " + player.Id;
            if (GameLobby.isOnlineGame) return player.IsLocalPlayer ? "you" : new Friend(player.steamId).Name;
            return Seats.Here.Count == 1 ? "you" : "player " + player.Id;
        }

        /// <summary>An ability on its dark round plate.</summary>
        internal static void Ability(Transform parent, float x, float y, float size, Sprite icon)
        {
            Draw.Box(parent, x, y, size, size, size / 2f, Draw.Navy);
            Draw.Picture(parent, x + size * 0.1f, y + size * 0.1f, size * 0.8f, size * 0.8f, icon);
        }
    }
}
