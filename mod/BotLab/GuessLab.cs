using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using UnityEngine;

namespace GameImprovements.BotLab
{
    /// <summary>Compares what the bots expect with what happens: where platforms go within a second, and where a flying slime ends up.</summary>
    internal static class GuessLab
    {
        private sealed class Sum { internal int Count; internal float New, Old, Moved; }
        private static readonly SortedDictionary<string, Sum> sums = new SortedDictionary<string, Sum>();
        private static readonly List<(int due, int id, string name, Vector2 from, Vector2 guess, Vector2 rough)> open = new List<(int, int, string, Vector2, Vector2, Vector2)>();
        private static readonly HashSet<string> told = new HashSet<string>();
        private sealed class Air { internal readonly List<(Body body, int way)> Past = new List<(Body, int)>(); }
        private static readonly Dictionary<int, Air> airs = new Dictionary<int, Air>();

        private static void Add(string name, float now, float old, float moved)
        {
            if (!sums.TryGetValue(name, out Sum sum)) sums[name] = sum = new Sum();
            sum.Count++; sum.New += now; sum.Old += old; sum.Moved += moved;
        }

        internal static void Forget() { open.Clear(); airs.Clear(); }

        internal static void Tick(int tick)
        {
            View view = Eyes.Now;
            for (int i = open.Count - 1; i >= 0; i--)
            {
                var one = open[i];
                if (one.due > tick) continue;
                open.RemoveAt(i);
                int at = one.due == tick ? view.BlockIndex(one.id) : -1;
                if (at < 0) continue;
                Vector2 real = view.Blocks[at].Middle;
                if ((real - one.from).magnitude > 1f || (one.guess - one.from).magnitude > 1f) Add(one.name, (real - one.guess).magnitude, (real - one.rough).magnitude, (real - one.from).magnitude);
            }
            if (tick % 20 == 0 && tick > 100)
                for (int i = 0; i < view.Blocks.Count; i++)
                {
                    ref Block block = ref view.Blocks[i];
                    if (block.Rect == null) continue;
                    string name = block.Rect.name.Split('(')[0].Trim() + (view.Sinking ? " (sinking)" : "") + (block.Boulder ? " (boulder)" : "");
                    if (block.Speed.magnitude > 2f && told.Add(name))
                        BotLab.Say($"MOVES {name} level {GameSession.CurrentLevel()} at {block.Middle} v {block.Speed}: " + string.Join(", ", block.Rect.GetComponents<MonoBehaviour>().Select(c => c.GetType().Name))
                            + (block.Rect.GetComponent<AnimateVelocity>() is { } home && home != null ? $"; home {home.HomePosition} speed {home.speed} mu {home.mu} on {home.enabled}" : "")
                            + (block.Rect.GetComponent<VectorFieldPlatform>() is { } field && field != null ? $"; centre {field.centerPoint} orbit {field.orbitSpeed} radius {field.targetRadius} on {field.enabled}" : "")
                            + (block.Rect.GetComponent<BoplBody>() is { } body && body != null ? $"; body v {body.velocity} friction {body.airFriction01} gravity {body.gravityScale}" : ""));
                    if (block.Speed.magnitude < 1f && block.Path == null) continue;
                    open.Add((tick + 60, block.Id, name, block.Middle, block.MiddleAt(1f), block.Middle + block.Speed * 0.667f));
                }
            foreach (Brain brain in BotMatch.Brains)
            {
                if (!airs.TryGetValue(brain.Player.Id, out Air air)) airs[brain.Player.Id] = air = new Air();
                Body me = brain.Me;
                if (!brain.Player.IsAlive || me.Ground || me.Transformed || me.Hidden || me.Push.magnitude > 0.5f || me.Slime == null) { air.Past.Clear(); continue; }
                air.Past.Add((me, brain.Hands.Way));
                if (air.Past.Count < 26) continue;
                for (int early = 0; early < 2; early++)
                {
                    float[] off = new float[2];
                    for (int rough = 0; rough < 2; rough++)
                    {
                        Legs.Rough = rough == 1;
                        Legs legs = Legs.Flying(air.Past[0].body, air.Past[0].body.At, air.Past[0].body.Speed);
                        for (int t = 0; t < 25; t++) legs.Step(view, air.Past[t + early].way, false, 0f);
                        off[rough] = (legs.At - me.At).magnitude;
                    }
                    Legs.Rough = false;
                    Add($"~ slime 25 ticks in the air, keys {early} later", off[0], off[1], (me.At - air.Past[0].body.At).magnitude);
                }
                air.Past.Clear();
            }
        }

        internal static void Tell()
        {
            foreach (var pair in sums) BotLab.Say($"GUESS {pair.Key}: {pair.Value.Count} times, off by {pair.Value.New / pair.Value.Count:0.00}, before {pair.Value.Old / pair.Value.Count:0.00}, moved {pair.Value.Moved / pair.Value.Count:0.0}");
        }
    }
}
