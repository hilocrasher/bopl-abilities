using System.Collections.Generic;
using BoplFixedMath;

namespace AbilityWorkshop.Play
{
    /// <summary>
    /// A bigger or smaller ability works like the game's own growth ray: the player changes size while using it, and
    /// everything they shoot comes out in the same size. Afterwards they get their own size back.
    /// </summary>
    internal static class Sizes
    {
        private sealed class Change
        {
            internal Fitted By = null!;
            internal SlimeController Slime = null!;
            internal Fix Before, During;
        }

        private static readonly Dictionary<int, Change> now = new Dictionary<int, Change>();

        /// <summary>Players who are tiny for a while. The change of an ability goes on top of this one, and the other way round.</summary>
        private static readonly Dictionary<int, (Fix before, Fix during, int left)> tiny = new Dictionary<int, (Fix, Fix, int)>();
        private static readonly Fix TinySize = (Fix)0.55;

        internal static void Clear()
        {
            now.Clear();
            tiny.Clear();
        }

        internal static bool IsTiny(int player) => tiny.ContainsKey(player);

        internal static void Shrink(Player player, int ticks)
        {
            if (tiny.TryGetValue(player.Id, out var already)) { tiny[player.Id] = (already.before, already.during, ticks); return; }
            Fix before = player.Scale;
            player.Scale = before * TinySize;
            tiny[player.Id] = (before, player.Scale, ticks);
        }

        private static void Grow(Player player)
        {
            if (!tiny.TryGetValue(player.Id, out var change) || GameTime.IsTimeStoppedFor(player.Id)) return;
            if (change.left > 1) { tiny[player.Id] = (change.before, change.during, change.left - 1); return; }
            tiny.Remove(player.Id);
            player.Scale = player.Scale == change.during ? change.before : player.Scale * change.before / change.during;
        }

        internal static void Enter(Fitted by, Player player, SlimeController slime)
        {
            // Copies of the same player share one size, so only one of them can change it at a time.
            if (by.Size == Fix.One || now.ContainsKey(player.Id)) return;
            var change = new Change { By = by, Slime = slime, Before = player.Scale };
            player.Scale = change.Before * by.Size;
            change.During = player.Scale;
            now[player.Id] = change;
        }

        internal static void Leave(Player player, SlimeController slime)
        {
            if (now.TryGetValue(player.Id, out Change change) && change.Slime == slime) Undo(player, change);
        }

        /// <summary>For abilities that ended without telling the slime, for example because they got destroyed.</summary>
        internal static void Tick()
        {
            if (now.Count == 0 && tiny.Count == 0) return;
            foreach (Player player in PlayerHandler.Get().PlayerList())
            {
                Grow(player);
                if (now.TryGetValue(player.Id, out Change change) && (change.By == null || !change.By.gameObject.activeSelf)) Undo(player, change);
            }
        }

        private static void Undo(Player player, Change change)
        {
            now.Remove(player.Id);
            // A growth or shrink ray may have hit in the meantime. That stays.
            player.Scale = player.Scale == change.During ? change.Before : player.Scale * change.Before / change.During;
        }
    }
}
