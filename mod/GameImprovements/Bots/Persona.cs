using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>How good a bot is: how fast it notices things, how well it aims, how far it thinks ahead.</summary>
    internal sealed class Level
    {
        internal string Name = "";
        internal int React, ThinkEvery, Foresight;
        internal float Miss, CursorSpeed, Overlook, Wisdom, Lead;

        internal static readonly Level[] All =
        {
            new Level { Name = "Easy", React = 24, ThinkEvery = 17, Foresight = 48, Miss = 0.15f, CursorSpeed = 7f, Overlook = 0.42f, Wisdom = 0.35f, Lead = 0.3f },
            new Level { Name = "Normal", React = 16, ThinkEvery = 11, Foresight = 66, Miss = 0.075f, CursorSpeed = 11f, Overlook = 0.2f, Wisdom = 0.7f, Lead = 0.7f },
            new Level { Name = "Hard", React = 11, ThinkEvery = 7, Foresight = 84, Miss = 0.035f, CursorSpeed = 16f, Overlook = 0.07f, Wisdom = 1f, Lead = 0.95f },
        };
    }

    /// <summary>What a bot likes to do. Every number goes from 0 to 1.</summary>
    internal sealed class Persona
    {
        internal string Name = "";
        internal float Bold, Trigger, Hops, Roam, Patient, Tricky;

        internal static readonly Persona[] All =
        {
            new Persona { Name = "Rusher", Bold = 0.95f, Trigger = 0.75f, Hops = 0.5f, Roam = 0.8f, Patient = 0.1f, Tricky = 0.3f },
            new Persona { Name = "Sniper", Bold = 0.2f, Trigger = 0.35f, Hops = 0.25f, Roam = 0.35f, Patient = 0.8f, Tricky = 0.4f },
            new Persona { Name = "Trickster", Bold = 0.55f, Trigger = 0.55f, Hops = 0.6f, Roam = 0.6f, Patient = 0.4f, Tricky = 0.95f },
            new Persona { Name = "Jumper", Bold = 0.6f, Trigger = 0.6f, Hops = 0.95f, Roam = 0.7f, Patient = 0.3f, Tricky = 0.5f },
            new Persona { Name = "Careful", Bold = 0.1f, Trigger = 0.4f, Hops = 0.2f, Roam = 0.3f, Patient = 0.95f, Tricky = 0.5f },
            new Persona { Name = "All-rounder", Bold = 0.5f, Trigger = 0.5f, Hops = 0.4f, Roam = 0.5f, Patient = 0.5f, Tricky = 0.5f },
        };
    }
}
