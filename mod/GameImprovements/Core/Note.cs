using System.Linq;
using TMPro;
using UnityEngine;

namespace GameImprovements.Core
{
    /// <summary>A few words near the top of the screen that go away by themselves.</summary>
    internal static class Note
    {
        private const float Fades = 0.4f;
        private static TextMeshPro? words;
        private static float until;

        internal static void Install() => Stage.Every("note", Tick);

        internal static void Show(string text, float stays = 1.6f)
        {
            if (words == null)
            {
                var made = new GameObject("note");
                Object.DontDestroyOnLoad(made);
                words = made.AddComponent<TextMeshPro>();
                TMP_FontAsset? font = Font();
                if (font != null) words.font = font;
                words.alignment = TextAlignmentOptions.Center;
                words.enableWordWrapping = false;
                words.fontSize = 34f;
                words.sortingOrder = 32000;
            }
            words.text = text.ToLower();
            until = Time.unscaledTime + stays;
        }

        /// <summary>The game's own letters.</summary>
        internal static TMP_FontAsset? Font()
        {
            TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            return fonts.FirstOrDefault(f => f.name.StartsWith("en_se_de_fr_it_es") && f.name.ToLower().Contains("stroke")) ?? fonts.FirstOrDefault(f => f.name.StartsWith("en_se_de_fr_it_es"));
        }

        /// <summary>The same letters without an outline, as on the game's own buttons.</summary>
        internal static TMP_FontAsset? Plain()
        {
            TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Where(f => f.name.StartsWith("en_se_de_fr_it_es")).ToArray();
            return fonts.FirstOrDefault(f => !f.name.ToLower().Contains("stroke")) ?? fonts.FirstOrDefault();
        }

        private static void Tick()
        {
            if (words == null) return;
            float left = until - Time.unscaledTime;
            Camera camera = Camera.main;
            words.enabled = left > 0f && camera != null;
            if (!words.enabled) return;
            float size = camera!.orthographicSize;
            words.transform.position = (Vector2)camera.transform.position + Vector2.up * size * 0.78f;
            words.transform.localScale = Vector3.one * size / 34f;
            words.alpha = Mathf.Clamp01(left / Fades);
        }
    }
}
