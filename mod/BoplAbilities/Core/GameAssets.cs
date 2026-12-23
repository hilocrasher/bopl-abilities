using System.Linq;
using UnityEngine;

namespace BoplAbilities.Core
{
    /// <summary>Finds the game's own prefabs and data at runtime, so none of its files are ever copied into this mod.</summary>
    internal static class GameAssets
    {
        /// <summary>The prefab (not a copy placed in a level) that has this component, by name if there is more than one.</summary>
        internal static T Prefab<T>(string? name = null) where T : Component =>
            Resources.FindObjectsOfTypeAll<T>().First(c => !c.gameObject.scene.IsValid() && (name == null || c.gameObject.name == name));

        internal static AnimationData Animations(string name) =>
            Resources.FindObjectsOfTypeAll<AnimationData>().First(a => a.name == name);

        internal static NamedSprite Ability(string name) =>
            SteamManager.instance.abilityIcons.sprites.First(s => s.name == name);
    }
}
