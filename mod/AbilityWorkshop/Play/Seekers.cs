using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>Shots that bend towards the nearest enemy in front of them, a little on every tick. They don't look out for walls.</summary>
    internal static class Seekers
    {
        private sealed class Shot
        {
            internal BoplBody Body = null!;
            internal int Owner, Left;
        }

        private const int Ticks = 150;
        private static readonly Fix Sight = (Fix)34L, Slowest = (Fix)5L;
        /// <summary>About two degrees for each tick.</summary>
        private static readonly Fix Along = (Fix)0.99939, Across = (Fix)0.0349;

        private static readonly List<Shot> flying = new List<Shot>();

        internal static void Clear() => flying.Clear();

        /// <summary>Everything this player shot in this tick.</summary>
        internal static void Follow(Fitted by)
        {
            int owner = by.GetComponent<AbilityMonoBehaviour>().GetSlimeController().GetPlayerId();
            foreach (MonoUpdatable made in Shots.Newest())
            {
                if (made == null || made.IsDestroyed || !made.TryGetComponent(out BoplBody body) || !made.TryGetComponent(out Item item) || item.OwnerId != owner) continue;
                if (flying.Exists(s => s.Body == body)) continue;
                flying.Add(new Shot { Body = body, Owner = owner, Left = Ticks });
                SeekTail.On(body.transform, by.Build.Color);
            }
        }

        internal static void Tick()
        {
            if (flying.Count == 0 || GameTime.IsTimeStopped()) return;
            for (int i = 0; i < flying.Count; i++)
            {
                Shot shot = flying[i];
                BoplBody body = shot.Body;
                if (body == null || body.IsDestroyed || !body.gameObject.activeSelf || --shot.Left <= 0 || body.TryGetComponent(out Arrow arrow) && !arrow.IsEnabled()) { flying.RemoveAt(i--); continue; }
                if (!body.HasBeenInitialized || body.IsBeingHeld()) continue;
                Fix speed = Vec2.Magnitude(body.velocity);
                if (speed < Slowest || !Nearest(shot.Owner, body.position, body.velocity, out Vec2 to)) continue;
                Vec2 ahead = body.velocity / speed;
                Fix off = ahead.x * to.y - ahead.y * to.x;
                body.velocity = (Fix.Abs(off) <= Across ? to : Vec2.ComplexMul(ahead, new Vec2(Along, off > Fix.Zero ? Across : -Across))) * speed;
            }
        }

        /// <summary>The way to the closest enemy that isn't behind it already. Nobody finds invisible players.</summary>
        private static bool Nearest(int owner, Vec2 from, Vec2 moving, out Vec2 way)
        {
            way = Vec2.zero;
            Player me = PlayerHandler.Get().GetPlayer(owner);
            Fix closest = Sight;
            foreach (Player player in PlayerHandler.Get().PlayerList())
            {
                if (player.Id == owner || !player.IsAlive || player.isInvisible || me != null && player.Team == me.Team) continue;
                Vec2 to = player.Position - from;
                Fix distance = Vec2.Magnitude(to);
                if (distance >= closest || distance < (Fix)0.1 || Vec2.Dot(to, moving) <= Fix.Zero) continue;
                closest = distance;
                way = to / distance;
            }
            return closest < Sight;
        }
    }
}
