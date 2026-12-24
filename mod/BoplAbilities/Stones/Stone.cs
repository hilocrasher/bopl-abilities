using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Stones
{
    /// <summary>The six stones. The number is also the order on the bar.</summary>
    internal enum Stone { Space, Mind, Reality, Power, Time, Soul }

    internal static class Six
    {
        internal const int Count = 6, All = (1 << Count) - 1;

        /// <summary>What each one does while you hold it, in a few words.</summary>
        internal static readonly string[] Gifts =
            { "Space: run faster", "Mind: see the next stone", "Reality: fall slower", "Power: jump higher", "Time: faster cooldowns", "Soul: longer reach" };

        internal static readonly Color[] Colors =
        {
            new Color32(0x3D, 0x8B, 0xFF, 0xFF), new Color32(0xFF, 0xD2, 0x3F, 0xFF), new Color32(0xF0, 0x40, 0x4A, 0xFF),
            new Color32(0xA4, 0x5B, 0xF0, 0xFF), new Color32(0x3F, 0xC8, 0x6B, 0xFF), new Color32(0xFF, 0x8F, 0x2E, 0xFF),
        };

        internal static int Bit(this Stone stone) => 1 << (int)stone;
    }

    /// <summary>
    /// One stone waiting to be picked up. It hangs in the air next to a platform and moves along with it.
    /// Nothing can hit, pull or break it. The round moves it and hands it out.
    /// </summary>
    internal sealed class LooseStone : MonoBehaviour
    {
        /// <summary>Seconds a dropped stone needs to fly to its place.</summary>
        internal static readonly Fix FlightTime = (Fix)0.55;
        private static LooseStone? template;

        private Vec2 from;
        private Anchor spot;
        private bool dropped;

        internal FixTransform Thing { get; private set; } = null!;
        internal Stone Kind { get; private set; }
        internal Fix Left { get; private set; }
        internal Fix Age { get; private set; }
        /// <summary>Lost by a player who died, so it comes on top of the usual ones.</summary>
        internal bool Dropped => dropped;
        internal bool Ready => !dropped || Age >= FlightTime;
        internal Vec2 Place => Thing.position;
        /// <summary>Where it's going, while it still flies.</summary>
        internal Vec2 Goal => spot.Gone ? Place : spot.Place;

        internal static LooseStone Appear(Stone kind, Anchor spot, Vec2? from = null)
        {
            if (template == null) template = CreateTemplate();
            LooseStone stone = FixTransform.InstantiateFixed(template, from ?? spot.Place);
            stone.Kind = kind;
            stone.spot = spot;
            stone.dropped = from != null;
            stone.from = from ?? spot.Place;
            stone.Left = Tuning.Stones.Lasts;
            return stone;
        }

        private static LooseStone CreateTemplate()
        {
            var thing = new GameObject("Stone");
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            StoneView.AddTo(thing);
            return thing.AddComponent<LooseStone>();
        }

        private void Awake() => Thing = GetComponent<FixTransform>();

        /// <summary>False once it's been there for too long, or its platform took it under water.</summary>
        internal bool Wait(Fix dt)
        {
            Age += dt;
            Left -= dt;
            if (!spot.Gone)
            {
                Fix along = Ready ? Fix.One : Age / FlightTime;
                along = along * ((Fix)2L - along); // fast at first, then slower
                Thing.position = from + (spot.Place - from) * along;
                if (Ready) from = spot.Place;
            }
            return Left > 0L && (!Ready || Place.y > SceneBounds.WaterHeight);
        }
    }
}
