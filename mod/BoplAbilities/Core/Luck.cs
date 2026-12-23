using BoplFixedMath;

namespace BoplAbilities.Core
{
    /// <summary>Rolls the game's synced dice, so every computer gets the same result.</summary>
    internal static class Luck
    {
        /// <summary>
        /// Evenly between two numbers. The game's own RandomFix goes wrong when a range crosses a whole number:
        /// from -0.4 to 0.4 it only ever gives negative ones. From 0 to 1 it's right, so this scales that.
        /// </summary>
        internal static Fix Between(Fix from, Fix to) => from + (to - from) * Updater.RandomFix(Fix.Zero, Fix.One);

        internal static bool Coin() => Updater.RandomFix(Fix.Zero, Fix.One) >= (Fix)0.5;
    }
}
