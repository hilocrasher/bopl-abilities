using System;
using System.Collections.Generic;
using BoplFixedMath;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>Shots that go off a second time. The place is marked, so everyone can get out of the way.</summary>
    internal static class Echoes
    {
        private sealed class Echo
        {
            internal Fitted By = null!;
            internal int Owner, Left;
            internal Action GoOff = null!;
            internal GameObject? Mark;
        }

        private static readonly List<Echo> waiting = new List<Echo>();

        internal static void Clear() => waiting.Clear();

        internal static void Add(Fitted by, Vec2 at, int ticks, Action goOff)
        {
            int owner = by.GetComponent<AbilityMonoBehaviour>().GetSlimeController().GetPlayerId();
            waiting.Add(new Echo { By = by, Owner = owner, Left = ticks, GoOff = goOff, Mark = EchoMark.Show((Vector2)at, ticks / 60f, by.Build.Color) });
        }

        internal static void Tick()
        {
            if (waiting.Count == 0 || GameTime.IsTimeStopped()) return;
            for (int i = 0; i < waiting.Count; i++)
            {
                Echo echo = waiting[i];
                Player player = PlayerHandler.Get().GetPlayer(echo.Owner);
                bool gone = echo.By == null || player == null || !player.IsAlive;
                if (!gone && --echo.Left > 0) continue;
                waiting.RemoveAt(i--);
                if (echo.Mark != null) UnityEngine.Object.Destroy(echo.Mark);
                if (gone) continue;
                try { echo.GoOff(); }
                catch (Exception e) { Plugin.Once("echo", e); }
            }
        }
    }
}
