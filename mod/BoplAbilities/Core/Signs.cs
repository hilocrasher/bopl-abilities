using System;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>Something on the map that everybody can see will hurt soon.</summary>
    internal interface IWarns : IPlaced
    {
        void Warn(Signs signs);
    }

    /// <summary>Something on the map that does more when its owner presses the button again.</summary>
    internal interface IListens : IPlaced
    {
        void Tell(Signs signs);
    }

    /// <summary>
    /// What our things show about what they're going to do. Bots read it, by name and only through types that every mod
    /// knows, so neither mod needs the other. It's never used by the game itself, so plain floats are fine.
    /// </summary>
    internal sealed class Signs
    {
        // what, owner (-1 if it hurts them too), from, to, speed, half its width, seconds until it hurts, seconds until it stops, how certain
        private Action<string, int, Vector2, Vector2, Vector2, float, float, float, float> note = null!;
        private static readonly Signs only = new Signs();

        /// <summary>Found by GameImprovements.</summary>
        internal static void Read(Action<string, int, Vector2, Vector2, Vector2, float, float, float, float> note)
        {
            only.note = note;
            var all = Updater.updatables;
            for (int i = 0; i < all.Count; i++)
                if (all[i] is IWarns thing && all[i] != null && !all[i].IsDestroyed && all[i].gameObject.activeInHierarchy) thing.Warn(only);
        }

        // what, owner, where, how far the second press reaches, seconds left
        private Action<string, int, Vector2, float, float> mine = null!;

        /// <summary>Found by GameImprovements.</summary>
        internal static void Listening(Action<string, int, Vector2, float, float> mine)
        {
            only.mine = mine;
            var all = Updater.updatables;
            for (int i = 0; i < all.Count; i++)
                if (all[i] is IListens thing && all[i] != null && !all[i].IsDestroyed && all[i].gameObject.activeInHierarchy) thing.Tell(only);
        }

        internal void Mine(string what, int owner, Vector2 at, float reach, float left) => mine(what, owner, at, reach, left);

        internal void Spot(string what, int owner, Vector2 at, Vector2 speed, float size, float starts, float ends, float sure = 1f) => note(what, owner, at, at, speed, size, starts, ends, sure);
        internal void Line(string what, int owner, Vector2 from, Vector2 to, float size, float starts, float ends, float sure = 1f) => note(what, owner, from, to, Vector2.zero, size, starts, ends, sure);
    }
}
