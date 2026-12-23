using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>Hangs our drawings on the game's objects, in their own colours and sorted with the slime they belong to.</summary>
    internal static class Parts
    {
        internal static SpriteRenderer Picture(GameObject parent, string name, Sprite picture, SpriteRenderer like, int order)
        {
            var drawing = Child(parent, name).AddComponent<SpriteRenderer>();
            drawing.sprite = picture;
            Blend(drawing, like, order);
            return drawing;
        }

        /// <summary>A line in the world that doesn't move along with its parent.</summary>
        internal static LineRenderer Line(GameObject parent, string name, int points, AnimationCurve width, SpriteRenderer like, int order)
        {
            var line = Child(parent, name).AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points;
            line.widthCurve = width;
            line.numCornerVertices = line.numCapVertices = 6;
            Blend(line, like, order);
            return line;
        }

        internal static GameObject Child(GameObject parent, string name)
        {
            var child = new GameObject(name) { layer = parent.layer };
            child.transform.SetParent(parent.transform, worldPositionStays: false);
            return child;
        }

        internal static void Blend(Renderer drawing, SpriteRenderer like, int order)
        {
            drawing.sharedMaterial = Artwork.Plain;
            drawing.sortingLayerID = like.sortingLayerID;
            drawing.sortingOrder = like.sortingOrder + order;
        }
    }
}
