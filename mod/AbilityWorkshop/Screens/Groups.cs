using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Screens
{
    /// <summary>The same sections as in the ability picker of BoplAbilities, found by name. Without that mod there's one section with everything.</summary>
    internal static class Groups
    {
        internal sealed class Group
        {
            internal string Name = "";
            internal Color Color;
            internal readonly List<NamedSprite> Abilities = new List<NamedSprite>();
        }

        private static bool looked;
        private static Func<string, string>? about;
        private static Func<string, object>? sectionOf;
        private static Color[] colors = Array.Empty<Color>();
        private static string[] names = Array.Empty<string>();

        private static void Look()
        {
            if (looked) return;
            looked = true;
            Type? table = AccessTools.TypeByName("BoplAbilities.Core.Sections"), section = AccessTools.TypeByName("BoplAbilities.Core.Section");
            if (table == null || section == null) return;
            var of = AccessTools.Method(table, "Of");
            var tell = AccessTools.Method(table, "About");
            if (of == null || tell == null || !(AccessTools.Field(table, "Colors")?.GetValue(null) is Color[] found)) return;
            sectionOf = name => of.Invoke(null, new object[] { name });
            about = name => (string)tell.Invoke(null, new object[] { name });
            colors = found;
            names = Enum.GetNames(section);
        }

        internal static List<Group> All()
        {
            Look();
            var groups = new List<Group>();
            List<NamedSprite> every = SteamManager.instance.abilityIcons.sprites.Skip(1).ToList(); // the first one is "nothing"
            if (sectionOf == null)
            {
                // Rows of eleven, so everything still fits.
                for (int i = 0; i < every.Count; i += 11)
                {
                    var row = new Group { Name = i == 0 ? "all" : "", Color = Draw.Same };
                    row.Abilities.AddRange(every.Skip(i).Take(11));
                    groups.Add(row);
                }
                return groups;
            }
            for (int i = 0; i < names.Length; i++) groups.Add(new Group { Name = names[i], Color = colors[Mathf.Min(i, colors.Length - 1)] });
            foreach (NamedSprite one in every.OrderBy(a => a.name == "Random" ? 1 : 0)) groups[Mathf.Clamp(Convert.ToInt32(sectionOf(one.name)), 0, groups.Count - 1)].Abilities.Add(one);
            return groups;
        }

        internal static string About(string ability)
        {
            Look();
            return about == null ? "" : about(ability);
        }
    }
}
