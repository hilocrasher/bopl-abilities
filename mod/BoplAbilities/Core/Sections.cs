using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BoplAbilities.Core
{
    internal enum Section { Shoot, Smash, Place, Escape, Tricks, Stark, Military }

    /// <summary>
    /// Which section of the ability picker everything is in, and one line about what it does. Only for menus:
    /// the place in the game's own list, which is what travels online, has nothing to do with this.
    /// </summary>
    internal static class Sections
    {
        internal static readonly Color[] Colors =
        {
            new Color32(0xFF, 0x9A, 0x2E, 255), new Color32(0xF0, 0x4F, 0x4F, 255), new Color32(0x4F, 0xC9, 0x5A, 255), new Color32(0x4F, 0xD8, 0xF0, 255), new Color32(0xB7, 0x7B, 0xF2, 255),
            new Color32(0xE8, 0xB5, 0x2C, 255), new Color32(0x8C, 0xA3, 0x4B, 255),
        };

        private static readonly Dictionary<string, (Section section, string about)> Table = new Dictionary<string, (Section, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Grenade"] = (Section.Shoot, "Hold to throw further. Goes off after a moment."),
            ["Bow"] = (Section.Shoot, "A fast arrow. Hold to aim, even in the air."),
            ["Missile"] = (Section.Shoot, "A rocket that you steer yourself."),
            ["Throw"] = (Section.Shoot, "Tear a rock out of the ground and throw it."),
            ["Beam"] = (Section.Shoot, "Charge up, then burn everything in a line."),
            ["Repulsor"] = (Section.Stark, "A short blast from the palm. It pushes you back."),
            ["Hawkeye's Bow"] = (Section.Shoot, "Three arrows in turn: explosive, fire, gravity."),
            ["Mjolnir"] = (Section.Shoot, "Call the lightning, then throw it where you aim."),
            ["Web Shot"] = (Section.Shoot, "Wraps up whoever it hits. Sticky on platforms."),

            ["Ant Swarm"] = (Section.Shoot, "Hungry ants. Shoot them before they bite."),
            ["Rocket Rain"] = (Section.Shoot, "Rockets from above. Hold to bring them closer."),

            ["Dash"] = (Section.Smash, "Cut through everyone in your way."),
            ["Rock"] = (Section.Smash, "Turn to stone and crush them. Rocks can't swim."),
            ["Roll"] = (Section.Smash, "Roll faster and faster, and run them over."),
            ["Meteor"] = (Section.Smash, "Fly up high, then crash down where you aim."),
            ["Drill"] = (Section.Smash, "Dig through platforms and come out under them."),
            ["Batons"] = (Section.Smash, "A short dash with a deadly swing at the end."),
            ["Shield"] = (Section.Smash, "Throw yourself as a shield. It bounces and comes back."),
            ["Hulk Smash"] = (Section.Smash, "Big, slow and angry. Jump on them, or pound the ground."),

            ["Engine"] = (Section.Place, "Put a rocket on a platform and fly it away."),
            ["Spike"] = (Section.Place, "A huge spike grows out of your platform."),
            ["Smoke"] = (Section.Place, "Hide in it. One spark and it all burns."),
            ["Platform"] = (Section.Place, "Turn into a platform of your own."),
            ["Black hole"] = (Section.Place, "Swallows everything, and grows with every bite."),
            ["Tesla coil"] = (Section.Place, "Place two. Lightning jumps from one to the other."),
            ["Mine"] = (Section.Place, "Waits until somebody comes close."),

            ["Sentry"] = (Section.Place, "A little turret that aims where you're going."),
            ["Force Dome"] = (Section.Place, "A bubble. Press again to burst it in their face."),
            ["Storm Cloud"] = (Section.Place, "Follows an enemy and drops lightning on them."),

            ["Teleport"] = (Section.Escape, "Mark a place, and swap it with where you are."),
            ["Grappling hook"] = (Section.Escape, "Swing from platforms on a rope."),
            ["Invisibility"] = (Section.Escape, "Nobody sees you for a while."),
            ["Revival"] = (Section.Escape, "Come back once, right where you put it."),
            ["Gust"] = (Section.Escape, "Blows everything around you away."),
            ["Push"] = (Section.Escape, "Shove the platform you stand on."),
            ["Sling Ring"] = (Section.Escape, "Two portals. In here, out over there."),

            ["Rewind"] = (Section.Escape, "Back in time, abilities too. Hold to pick how far."),
            ["Decoy"] = (Section.Escape, "You vanish, a copy hops on. Press again: boom."),
            ["Payback"] = (Section.Escape, "Take hits and give them back. More hits, more boom."),
            ["Phase"] = (Section.Escape, "Be a ghost. Come out under somebody to scare them."),

            ["Blink gun"] = (Section.Tricks, "What it hits is gone for a moment, even platforms."),
            ["Growth ray"] = (Section.Tricks, "Makes it bigger. Also works on you, off the water."),
            ["Shrink ray"] = (Section.Tricks, "Makes it smaller. Tiny slimes don't live long."),
            ["Time stop"] = (Section.Tricks, "Everything stands still, except you."),
            ["Duplicator"] = (Section.Tricks, "Makes another one of whatever it hits."),
            ["Magnet gun"] = (Section.Tricks, "Pull things in, then shoot them away."),

            ["Swap Shot"] = (Section.Tricks, "Change places with what it hits. Bounces once."),
            ["Sky Beam"] = (Section.Tricks, "Sweeps along, lifts everything, slams it down."),
            ["Upside Down"] = (Section.Tricks, "They fall up. Press again to drop them hard."),
            ["Charged Card"] = (Section.Tricks, "The longer you hold it, the harder it knocks away."),

            ["Suit Up"] = (Section.Stark, "Armor flies in. It takes one hit for you."),
            ["Rocket Boots"] = (Section.Stark, "Fly where you like, and burn whoever is below."),
            ["Smart Missiles"] = (Section.Stark, "Aim at them to mark them. Three marks, three hits."),
            ["Rocket Fist"] = (Section.Stark, "A flying fist that carries them off."),
            ["Unibeam"] = (Section.Stark, "Charge up, then a beam as thick as a slime."),
            ["Wrist Laser"] = (Section.Stark, "One quick cut, all the way around you."),
            ["Nano Blade"] = (Section.Stark, "Press up to three times. Sends shots back, too."),
            ["Nano Wall"] = (Section.Stark, "Stops shots and enemies. Press again to ram them."),
            ["Arc Reactor"] = (Section.Stark, "Faster abilities close to it. Press again: boom."),
            ["EMP"] = (Section.Stark, "Nobody around you can use abilities for a moment."),
            ["Tank"] = (Section.Military, "Run them over, or fire one big shell. Takes a hit."),
            ["Sticky Charge"] = (Section.Military, "Sticks to anything, even them. Press again: boom."),
            ["Sniper"] = (Section.Military, "Aim for long, shoot right across the map."),
            ["Airstrike"] = (Section.Military, "Throw a flare. A plane drops bombs along a line."),
            ["Shotgun"] = (Section.Military, "Two shots. Deadly up close, and it kicks you back."),
            ["Flamethrower"] = (Section.Military, "Hold to spray. The ground keeps burning."),
            ["Mortar"] = (Section.Military, "Hold to aim further. A big shell from above."),
            ["Tripwire"] = (Section.Military, "A wire they had better not touch."),
            ["Supply Drop"] = (Section.Military, "A crate with a surprise. First come, first served."),
            ["Flashbang"] = (Section.Military, "Blinds whoever sees it. They drop everything."),

            ["Random"] = (Section.Shoot, "Something else every round."),
        };

        internal static bool Knows(string ability) => Table.ContainsKey(ability);
        /// <summary>An ability from another mod goes to the tricks.</summary>
        internal static Section Of(string ability) => Table.TryGetValue(ability, out var row) ? row.section : Section.Tricks;
        /// <summary>One step left or right through the menus' order: Random, then section by section.</summary>
        internal static int Step(NamedSpriteList list, int from, int by)
        {
            List<int> order = Enumerable.Range(1, list.sprites.Count - 1).OrderBy(i => list.sprites[i].name == "Random" ? -1 : (int)Of(list.sprites[i].name)).ThenBy(i => i).ToList();
            return order[(Math.Max(0, order.IndexOf(from)) + by + order.Count) % order.Count];
        }

        internal static string NameOf(Section section) => section == Section.Stark ? "Stark Industries" : section.ToString();

        internal static string About(string ability) => Table.TryGetValue(ability, out var row) ? row.about : "";
    }
}
