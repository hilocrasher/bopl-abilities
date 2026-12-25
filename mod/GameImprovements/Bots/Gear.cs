using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>The parts of the Ability Workshop on one ability of a bot, if that mod is there too. Only looked up by name.</summary>
    internal sealed class Gear
    {
        private static readonly Gear none = new Gear();
        private static readonly Dictionary<(int, string), Gear> known = new Dictionary<(int, string), Gear>();
        private static Func<int, string, string>? parts;
        private static Func<int, string, float>? speed;
        private static Action<Action<string, int, Vector2, float, float>>? blasts;
        private static bool looked;
        private static View view = null!;
        private static int number;

        private HashSet<string> on = new HashSet<string>();
        internal float Speed { get; private set; } = 1f;
        internal bool Has(string part) => on.Count > 0 && on.Contains(part);
        internal bool Any => on.Count > 0;

        internal static void Forget() => known.Clear();

        private static void Look()
        {
            looked = true;
            if (!Chainloader.PluginInfos.TryGetValue("abilityworkshop", out var mod) || mod == null) return;
            Type? told = Type.GetType("AbilityWorkshop.Play.Told, AbilityWorkshop");
            const BindingFlags any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            parts = (Func<int, string, string>?)told?.GetMethod("Parts", any)?.CreateDelegate(typeof(Func<int, string, string>));
            speed = (Func<int, string, float>?)told?.GetMethod("Speed", any)?.CreateDelegate(typeof(Func<int, string, float>));
            blasts = (Action<Action<string, int, Vector2, float, float>>?)told?.GetMethod("Blasts", any)?.CreateDelegate(typeof(Action<Action<string, int, Vector2, float, float>>));
        }

        internal static Gear Of(Brain me, string ability) => me.Plain ? none : Of(me.Player.Id, ability);

        private static Gear Of(int player, string ability)
        {
            if (!looked) Look();
            if (parts == null || ability == "") return none;
            if (known.TryGetValue((player, ability), out Gear gear)) return gear;
            string all = parts(player, ability);
            gear = all == "" ? none : new Gear { on = new HashSet<string>(all.Split(',')), Speed = speed?.Invoke(player, ability) ?? 1f };
            return known[(player, ability)] = gear;
        }

        /// <summary>The blasts that Boom leaves behind hurt everyone, also whoever left them.</summary>
        internal static void Warn(View into)
        {
            if (!looked) Look();
            if (blasts == null) return;
            view = into;
            number = 0;
            blasts(note);
        }

        private static readonly Action<string, int, Vector2, float, float> note = (what, owner, at, size, left) =>
            view.Threats.Add(new Threat { Id = 0x6160000 + number++, What = what, Owner = owner, At = at, To = at, Size = size, From = left, Until = left + 0.15f, Weight = 1f, Kind = Danger.Blast });
    }
}
