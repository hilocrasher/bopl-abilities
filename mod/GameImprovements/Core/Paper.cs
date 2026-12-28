using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameImprovements.Core
{
    /// <summary>What the mod's own pages are drawn with, so they all look alike.</summary>
    internal static class Paper
    {
        internal static readonly Color Sky = new Color32(92, 184, 255, 255), Deep = new Color32(16, 74, 120, 255), Sun = new Color32(255, 146, 43, 255), Pale = new Color32(222, 243, 255, 255), Rose = new Color32(255, 107, 107, 255);

        /// <summary>An empty page over everything else, switched off until it's filled in.</summary>
        internal static GameObject Page(string name, int layer)
        {
            var page = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            page.SetActive(false);
            Canvas surface = page.GetComponent<Canvas>();
            surface.renderMode = RenderMode.ScreenSpaceOverlay;
            surface.sortingOrder = layer;
            surface.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            CanvasScaler scaler = page.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            return page;
        }

        internal static Image Plate(Transform parent, string name, Vector2 at, Vector2 size, Sprite? look, Color color)
        {
            Image made = Put(parent, name, at, size).AddComponent<Image>();
            made.sprite = look;
            if (look != null) made.type = Image.Type.Sliced;
            made.color = color;
            return made;
        }

        internal static TextMeshProUGUI Words(Transform parent, string text, Vector2 at, Vector2 size, float big, TextAlignmentOptions side)
        {
            TextMeshProUGUI made = Put(parent, "words", at, size).AddComponent<TextMeshProUGUI>();
            if (Note.Plain() is { } font) made.font = font;
            made.text = text;
            made.richText = false; // names may hold anything
            made.enableWordWrapping = false;
            made.enableAutoSizing = true;
            made.fontSizeMin = big * 0.6f;
            made.fontSizeMax = made.fontSize = big;
            made.overflowMode = TextOverflowModes.Ellipsis;
            made.alignment = side;
            made.color = Deep;
            made.raycastTarget = false;
            return made;
        }

        internal static GameObject Put(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var made = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)made.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return made;
        }
    }
}
