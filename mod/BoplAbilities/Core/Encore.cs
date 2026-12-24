using System;
using BoplAbilities.Abilities;
using BoplFixedMath;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>
    /// A way in for another mod, the Ability Workshop: it hears when one of our abilities goes off, and can set one
    /// off again or make one faster. Without that mod nothing here ever runs. It looks these up by name.
    /// </summary>
    internal static class Encore
    {
        /// <summary>The ability, the place and the direction. Called in the same tick, on every computer.</summary>
        internal static Action<Component, Vec2, Vec2>? WentOff;

        /// <summary>True while a bow of ours is fired again: it keeps the arrow it just had.</summary>
        internal static bool Repeating;

        internal static void Again(Component ability, Vec2 at, Vec2 aim)
        {
            if (ability is HandAbility hand) hand.Again(at, aim);
            else if (ability is Mjolnir hammer) hammer.Again(at, aim);
        }

        internal static void Hurry(Component ability, Fix times)
        {
            if (ability is Shield shield) shield.Haste = times;
            else if (ability is CustomAbility ours) ours.Haste = times;
        }
    }
}
