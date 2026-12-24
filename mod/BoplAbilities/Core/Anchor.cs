using BoplFixedMath;

namespace BoplAbilities.Core
{
    /// <summary>Remembers a spot on something and follows it when that moves, turns or grows.</summary>
    internal readonly struct Anchor
    {
        private readonly FixTransform? to;
        private readonly Vec2 offset;
        private readonly Fix scale;

        internal Anchor(FixTransform to, Vec2 at)
        {
            this.to = to;
            scale = to.Scale;
            offset = Vec2.ComplexMul(at - to.position, new Vec2(to.right.x, -to.right.y));
        }

        /// <summary>What it was on has been destroyed.</summary>
        internal bool Gone => to == null || to.IsDestroyed;
        /// <summary>What it's on was blinked away for a moment.</summary>
        internal bool Hidden => !to!.gameObject.activeInHierarchy;
        internal Vec2 Place => to!.position + Vec2.ComplexMul(offset, to.right) * (to.Scale / scale);
        internal bool Holds(FixTransform thing) => to == thing;
    }
}
