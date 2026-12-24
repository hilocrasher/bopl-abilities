namespace BoplAbilities.Core
{
    internal static class Colliders
    {
        /// <summary>
        /// Is this really on the map right now? Some things lose their collider while they're still there, and the
        /// physics lists only drop it at the end of the tick. The game's own check breaks on those.
        /// </summary>
        internal static bool Active(PhysicsParent thing) =>
            thing.monobehaviourCollider != null && !thing.monobehaviourCollider.IsDestroyed && DetPhysics.IsActive(thing);
    }
}
