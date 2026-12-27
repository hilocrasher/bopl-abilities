using System;
using System.Collections.Generic;
using BoplFixedMath;
using GameImprovements.Bots;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Mouse
{
    /// <summary>What would leave a player's hands if they let go right now.</summary>
    internal struct Shot
    {
        internal string Name;
        internal Vector2 From, Extra;
        internal float Speed, Full, Fall, Range, Size;
        internal int Bounces;

        private static readonly AccessTools.FieldRef<BowTransform, int> drawn = AccessTools.FieldRefAccess<BowTransform, int>("loadingFrame");
        private static readonly AccessTools.FieldRef<BowTransform, bool> bowFired = AccessTools.FieldRefAccess<BowTransform, bool>("hasFired");
        private static readonly AccessTools.FieldRef<ThrowItem2, Fix> held = AccessTools.FieldRefAccess<ThrowItem2, Fix>("timePassed");
        private static readonly AccessTools.FieldRef<ThrowItem2, bool> thrown = AccessTools.FieldRefAccess<ThrowItem2, bool>("hasFired"), letGo = AccessTools.FieldRefAccess<ThrowItem2, bool>("hasInputtedFire"), onGround = AccessTools.FieldRefAccess<ThrowItem2, bool>("isGroundedThrow");
        private static readonly AccessTools.FieldRef<GunTransform, bool> gunFired = AccessTools.FieldRefAccess<GunTransform, bool>("hasFired");
        private static readonly Dictionary<string, float> theirs = new Dictionary<string, float>();

        private static float Gravity => -(float)DetPhysics.Get().gravityAccel;

        /// <summary>A number from the settings of BoplAbilities, or the usual one if that mod isn't there.</summary>
        private static float Theirs(string ability, string number, float usual)
        {
            string key = ability + "." + number;
            if (theirs.TryGetValue(key, out float known)) return known;
            object? value = Type.GetType($"BoplAbilities.Core.Tuning+{ability}, BoplAbilities")?.GetField(number, AccessTools.all)?.GetValue(null);
            return theirs[key] = value is Fix fix ? (float)fix : value is int whole ? whole : usual;
        }

        internal static bool Read(Player player, SlimeController slime, out Shot shot)
        {
            shot = default;
            AbilityMonoBehaviour? active = null;
            for (int i = 0; i < slime.abilities.Count; i++)
                if (slime.abilities[i] is { } one && one != null && !one.IsDestroyed && one.gameObject.activeInHierarchy) active = one;
            if (active == null) return false;
            PlayerBody body = active.GetComponent<PlayerBody>();
            if (body == null) return false;
            float size = (float)player.Scale, stretch = 1f + (size - 1f) / 2f;
            shot.Name = Eyes.Plain(active.gameObject.name);
            shot.From = Eyes.V(body.position);
            shot.Range = 90f;
            shot.Size = 0.5f * size;
            if (active.GetComponent<BowTransform>() is { } bow && bow != null)
            {
                if (bowFired(bow)) return false;
                shot.Speed = 15f * (Mathf.Clamp(drawn(bow), 0, 4) + 1) * stretch;
                shot.Full = 75f * stretch;
                shot.Extra = Eyes.V(body.selfImposedVelocity);
                shot.Fall = Gravity;
                return true;
            }
            if (active.GetComponent<ThrowItem2>() is { } item && item != null)
            {
                if (thrown(item) || letGo(item)) return false;
                float mass = item.ItemPrefab != null ? (float)item.ItemPrefab.StartingMass : 3f, least = (float)item.minThrowForce / mass, most = (float)item.maxThrowForce / mass;
                shot.Speed = Mathf.Lerp(least, most, (float)held(item) * (float)item.ThrowForceGainSpeed);
                shot.Full = most;
                shot.Fall = Gravity;
                shot.Size = 0.93f * size;
                shot.Bounces = item.isExplosiveGrenade ? 1 : 0;
                float side = item.transform.localScale.x < 0f ? -1f : 1f, turn = (float)body.rotation;
                Vector2 hand = Eyes.V(onGround(item) ? item.gThrowPosition : item.aThrowPosition) * size * side;
                shot.From += new Vector2(hand.x * Mathf.Cos(turn) - hand.y * Mathf.Sin(turn), hand.x * Mathf.Sin(turn) + hand.y * Mathf.Cos(turn));
                return true;
            }
            if (active.GetComponent<GunTransform>() is { } gun && gun != null) { shot.Speed = shot.Full = 1000f; shot.Range = 100f; return !gunFired(gun); }
            switch (shot.Name)
            {
                case "Repulsor": shot.Speed = shot.Full = 1000f; shot.Range = Theirs("Repulsor", "Range", 22f); return true;
                case "Mjolnir": shot.Speed = shot.Full = 1000f; shot.Range = Theirs("Mjolnir", "Range", 30f); return true;
                case "Sling Ring": shot.Speed = shot.Full = 1000f; shot.Range = Theirs("SlingRing", "Range", 26f); return true;
                case "Shield": shot.Speed = shot.Full = Theirs("Shield", "Speed", 50f); shot.Range = 60f; shot.Bounces = Mathf.Min(2, (int)Theirs("Shield", "Bounces", 4f)); shot.Size = 1f; return true;
                case "Web Shot": shot.Speed = shot.Full = Theirs("WebShot", "Speed", 52f); shot.Fall = Gravity * 0.28f; shot.Size = 0.8f; return true;
                case "Swap Shot": shot.Speed = shot.Full = Theirs("SwapShot", "Speed", 52f); shot.Fall = Gravity * 0.35f; shot.Size = 0.6f; shot.Bounces = 1; return true;
                case "Charged Card": shot.Speed = shot.Full = Theirs("ChargedCard", "Speed", 56f); shot.Fall = Gravity * 0.2f; shot.Size = 0.55f; return true;
                case "Beam": shot.Speed = shot.Full = 1000f; return true;
                case "Smart Missiles": shot.Speed = shot.Full = 1000f; shot.Range = Theirs("SmartMissiles", "Range", 34f); return true;
                case "Rocket Fist": shot.Speed = shot.Full = Theirs("RocketFist", "Speed", 48f); shot.Range = Theirs("RocketFist", "Range", 26f); shot.Size = 0.95f; return true;
                case "Unibeam": shot.Speed = shot.Full = 1000f; shot.Range = Theirs("Unibeam", "Range", 45f); return true;
                case "Arc Reactor": shot.Speed = shot.Full = 36f; shot.Fall = Gravity; shot.Size = 0.6f; return true;
                case "Sticky Charge": shot.Speed = shot.Full = Theirs("StickyCharge", "Speed", 38f); shot.Fall = Gravity * 0.8f; shot.Size = 0.55f; return true;
                case "Airstrike": shot.Speed = shot.Full = Theirs("Airstrike", "ThrowSpeed", 34f); shot.Fall = Gravity * 0.9f; shot.Size = 0.45f; return true;
                case "Flashbang": shot.Speed = shot.Full = Theirs("Flashbang", "Speed", 36f); shot.Fall = Gravity; shot.Size = 0.45f; shot.Bounces = 1; return true;
                case "Tank": shot.Speed = shot.Full = Theirs("Tank", "ShellSpeed", 46f); shot.Fall = Gravity * 0.7f; shot.Size = 0.55f; return true;
            }
            return false;
        }

        /// <summary>Which way to aim so it flies through this point.</summary>
        internal Vector2 Toward(Vector2 goal)
        {
            Vector2 d = goal - From, straight = d.normalized;
            if (Fall < 0.01f || d.magnitude < 2f) return straight;
            if (Solve(d, Speed, out Vector2 way)) return way;
            return Solve(d, Full, out way) ? way : straight; // not strong enough yet
        }

        private bool Solve(Vector2 d, float speed, out Vector2 way)
        {
            way = d.normalized;
            Vector2 goal = d;
            for (int i = 0; i < 4; i++) // the slime's own speed is added on top
            {
                float x = Mathf.Abs(goal.x), v = speed * speed, under = v * v - Fall * (Fall * x * x + 2f * goal.y * v);
                if (under < 0f) return false;
                if (x < 0.2f) return true;
                way = new Vector2(Mathf.Sign(goal.x), (v - Mathf.Sqrt(under)) / (Fall * x)).normalized;
                if (Extra.sqrMagnitude < 0.01f) return true;
                float time = Mathf.Abs(goal.x / (way.x * speed));
                goal = d - Extra * Mathf.Min(time, 1.5f);
            }
            return true;
        }

        /// <summary>The way it will fly, up to the first thing it hits, or a bit further if it bounces.</summary>
        internal void Path(View view, Vector2 way, List<Vector2> path, out Vector2 end, out bool hit)
        {
            path.Clear();
            hit = false;
            Vector2 at = From, speed = way * Mathf.Min(Speed, 200f) + Extra;
            float gone = 0f;
            int left = Bounces;
            path.Add(at);
            for (int step = 0; step < 900 && gone < Range; step++)
            {
                float dt = 0.35f / Mathf.Max(8f, speed.magnitude);
                speed.y -= Fall * dt;
                Vector2 next = at + speed * dt;
                gone += (next - at).magnitude;
                if (next.y < view.Water || Mathf.Abs(next.x) > 106f || next.y > 75f) break;
                int block = view.NearestBlock(next, out float room);
                if (block >= 0 && room < Size && gone > 1.2f)
                {
                    Vector2 n = view.Blocks[block].Normal(next);
                    if (Vector2.Dot(speed, n) < 0f)
                    {
                        hit = true;
                        if (left-- <= 0) { at = next; break; }
                        speed = Name == "Shield" ? Vector2.Reflect(speed, n) : (speed - 1.6f * Vector2.Dot(speed, n) * n) * 0.93f;
                        path.Add(at);
                        continue;
                    }
                }
                at = next;
                path.Add(at);
            }
            end = at;
        }
    }
}
