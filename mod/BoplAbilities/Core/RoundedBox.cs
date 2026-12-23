using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>A white box with round corners, for the arena panel and the online signs.</summary>
    internal static class RoundedBox
    {
        internal static Texture2D Create(int size, float radius)
        {
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
            for (int i = 0; i < size * size; i++)
            {
                float dx = Mathf.Max(0f, radius - Mathf.Min(i % size + 0.5f, size - i % size - 0.5f));
                float dy = Mathf.Max(0f, radius - Mathf.Min(i / size + 0.5f, size - i / size - 0.5f));
                picture.SetPixel(i % size, i / size, new Color(1f, 1f, 1f, Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy))));
            }
            picture.Apply();
            return picture;
        }
    }
}
