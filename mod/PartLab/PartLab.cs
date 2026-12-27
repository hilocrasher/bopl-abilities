using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbilityWorkshop.Play;
using AbilityWorkshop.Shop;
using BepInEx;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbilityWorkshop.PartLab
{
    /// <summary>
    /// Test-only, never part of a release. Uses every ability with every part in the real game, silently, and writes down
    /// what came out of it: cooldown, size, what was shot and how fast, pushes, invisibility and falling speed.
    /// </summary>
    [BepInPlugin("abilityworkshop.partlab", "Part lab", "0.0.1")]
    [BepInDependency(Plugin.Id)]
    public sealed class PartLab : BaseUnityPlugin
    {
        internal static StreamWriter Log = null!;
        internal static string Folder = "";
        internal static readonly Dictionary<string, string> Orders = new Dictionary<string, string>();
        private static readonly HashSet<string> seen = new HashSet<string>();
        internal static int Errors;

        private void Awake()
        {
            AudioListener.volume = 0f; // silent, and not saved anywhere
            Application.runInBackground = true;
            string run = Environment.GetEnvironmentVariable("BOTLAB_RUN") ?? "";
            Folder = Path.Combine(Paths.BepInExRootPath, "botlab" + run);
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
            Directory.CreateDirectory(Folder);
            Log = new StreamWriter(Path.Combine(Folder, "results.txt")) { AutoFlush = true };
            string file = Path.Combine(Paths.PluginPath, "BotLab", "orders" + run + ".txt");
            if (File.Exists(file))
                foreach (string line in File.ReadAllLines(file))
                    if (line.IndexOf('=') is var at && at > 0) Orders[line.Substring(0, at).Trim()] = line.Substring(at + 1).Trim();
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type != LogType.Exception && type != LogType.Error) return;
                Errors++;
                if (seen.Count < 15 && seen.Add(text + stack)) Log.WriteLine($"GAME {type} during {Cases.Now}: {text}\n{string.Join("\n", stack.Split('\n').Take(6))}");
            };
            var harmony = new Harmony("abilityworkshop.partlab");
            harmony.PatchAll(typeof(Cases.EveryTick));
            SceneManager.sceneLoaded += Begin;
        }

        private static void Begin(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu") return;
            SceneManager.sceneLoaded -= Begin;
            MonoBehaviour lab = Orders.ContainsKey("record") ? new GameObject("recorder").AddComponent<Recorder>() : Orders.ContainsKey("hidden") ? new GameObject("hidden lab").AddComponent<HiddenLab>() : Orders.ContainsKey("shop") ? new GameObject("shop lab").AddComponent<ShopLab>() : (MonoBehaviour)new GameObject("part lab").AddComponent<Cases>();
            DontDestroyOnLoad(lab.gameObject);
        }
    }

    internal sealed class Cases : MonoBehaviour
    {
        private sealed class Case
        {
            internal string Ability = "";
            internal Part[] Parts = Array.Empty<Part>();
            internal int Tries;
            public override string ToString() => Ability + "|" + (Parts.Length == 0 ? "plain" : string.Join("+", Parts));
        }

        private static Cases? self;
        internal static string Now = "start";
        private readonly List<Case> todo = new List<Case>();
        private Case[] round = Array.Empty<Case>();
        private int slot, clock, ran;
        private uint hash;
        private float began;
        private bool playing;

        // What the case that is running did so far.
        private readonly List<string> made = new List<string>();
        private float biggest, push, slowest, far;
        private Vector2 from;
        private int ghost, exitAt, enterAt, guarded, rushed, tiny;
        private float highest, gained, bent;
        private readonly Dictionary<BoplBody, float> ways = new Dictionary<BoplBody, float>();

        private static Player Me => PlayerHandler.Get().GetPlayer(1);
        private static readonly AccessTools.FieldRef<List<MonoUpdatable>> New = AccessTools.StaticFieldRefAccess<List<MonoUpdatable>>(AccessTools.Field(typeof(Updater), "toBeAddedUpdatables"));

        private void Start()
        {
            self = this;
            string only = PartLab.Orders.TryGetValue("only", out string o) ? o.Replace("_", " ") : "";
            var perAbility = new List<List<Case>>();
            foreach (string name in Fits.Abilities.Where(a => only == "" || only.Split(',').Contains(a)))
            {
                if (SteamManager.instance.abilityIcons.IndexOf(name) < 0) { PartLab.Log.WriteLine("NOT IN THE GAME " + name); continue; }
                var list = new List<Case> { new Case { Ability = name } };
                Part[] fits = Fits.For(name);
                if (!PartLab.Orders.ContainsKey("pairs")) list.AddRange(fits.Select(p => new Case { Ability = name, Parts = new[] { p } }));
                else for (int i = 0; i < fits.Length; i++) for (int j = i + 1; j < fits.Length; j++) list.Add(new Case { Ability = name, Parts = new[] { fits[i], fits[j] } });
                perAbility.Add(list);
            }
            // Three different abilities next to each other, because one round tests three buttons.
            for (int i = 0; perAbility.Any(l => l.Count > i); i++) todo.AddRange(perAbility.Where(l => l.Count > i).Select(l => l[i]));
            string[] share = (PartLab.Orders.TryGetValue("share", out string s) ? s : "0/1").Split('/');
            int mine = int.Parse(share[0]), of = int.Parse(share[1]), all = todo.Count;
            var kept = todo.Where((_, i) => i % of == mine).ToList();
            todo.Clear();
            todo.AddRange(kept);
            PartLab.Log.WriteLine($"{kept.Count} of {all} cases");
            Round.Choices = player => player.Id == 1 ? round.Select(c => new Build(c.Ability, c.Parts)) : Array.Empty<Build>();
            began = Time.realtimeSinceStartup;
            SceneManager.sceneLoaded += (scene, _) => { if (scene.name == "Level1") loading = false; };
            Next();
        }

        private void Next()
        {
            var take = new List<Case>();
            if (todo.Count > 0) { take.Add(todo[0]); todo.RemoveAt(0); }
            if (take.Count == 0) { playing = false; PartLab.Log.WriteLine($"DONE game errors {PartLab.Errors}, {Time.realtimeSinceStartup - began:0} s"); Application.Quit(); return; }
            while (take.Count < 3) take.Add(new Case { Ability = new[] { "Dash", "Gust", "Rock", "Roll", "Drill" }.First(a => take.All(t => t.Ability != a)) });
            round = take.ToArray();
            slot = 0;
            clock = -1;
            hash = 2166136261;

            GameLobby.isOnlineGame = false;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            for (int i = 0; i < 2; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, UsesKeyboardAndMouse = true, ignoreAllInputs = true };
                foreach (Case one in round)
                {
                    NamedSprite pick = SteamManager.instance.abilityIcons.sprites.First(a => a.name == (i == 0 ? one.Ability : "Dash"));
                    player.Abilities.Add(pick.associatedGameObject);
                    player.AbilityIcons.Add(pick.sprite);
                }
                players.Add(player);
            }
            GameSession.Init();
            Host.recordReplay = false; // recording picks a random start of its own
            Updater.PreLevelLoad();
            Updater.InitSeed((uint)(77 + ran++));
            BlackHole.OnNewLevel();
            Rope.ropeNumber = 0u;
            SceneManager.LoadScene("Level1", LoadSceneMode.Single);
            Updater.PostLevelLoad();
            if (!WinnerTriangleCanvas.HasBeenSpawned) SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
            playing = loading = true;
        }

        private bool loading;
        private float others;

        private void Update()
        {
            AudioListener.volume = 0f;
            if (Time.realtimeSinceStartup - began > 70f) { PartLab.Log.WriteLine($"DONE out of time, {todo.Count} left, game errors {PartLab.Errors}"); began = 1e9f; playing = false; Application.Quit(); }
            if (!loading) for (int i = 0; i < 25 && playing; i++) Updater.TickSimulation(GameTime.FixedTimeStep);
        }

        private static SlimeController? Slime => FindObjectsOfType<SlimeController>(true).FirstOrDefault(s => s.playerNumber == 1 && !s.IsDestroyed);
        private SlimeController? slime;

        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
        [HarmonyPriority(Priority.Last)]
        internal static class EveryTick
        {
            /// <summary>Nothing may run between the seed and the new level, or two games wouldn't start the same.</summary>
            private static bool Prefix()
            {
                if (self == null) return true;
                if (self.loading || !self.playing) return false;
                try { self.Before(); }
                catch (Exception e) { PartLab.Log.WriteLine("LAB " + e); self.Next(); }
                return !self.loading;
            }
        }

        private static float F(Fix x) => (float)x;

        private void Before()
        {
            if (++waited > 900) { PartLab.Log.WriteLine($"STUCK at {Now}"); waited = 0; if (slot < 3) round[slot].Tries++; Leave(); return; }
            if (slime == null && (slime = Slime) != null && !seeded)
            {
                seeded = true;
                Updater.InitSeed((uint)(77 + ran));
                hash = 2166136261;
                steps = 0;
                trace = "";
            }
            if (Me != null && clock >= 0 && (slime == null || slime.IsDestroyed || !Me.IsAlive)) { Write("DIED "); return; }
            if (slime == null || Me == null) return;
            Case now = round[slot];
            Now = now.ToString();
            int hold = now.Ability.Contains("Bow") ? 45 : now.Ability == "Mjolnir" ? 60 : now.Ability == "Beam" || now.Ability == "Magnet gun" ? 80 : 25;
            var body = slime.gameObject.activeSelf ? slime.GetComponent<PlayerBody>() : slime.abilities.Where(a => a != null && a.gameObject.activeSelf).Select(a => a.GetComponent<PlayerBody>()).FirstOrDefault();
            if (seeded) hash = unchecked((hash ^ (uint)Updater.ComputeChecksum() ^ (uint)(Updater.ComputeChecksum() >> 32)) * 16777619);
            if (seeded && ran == 1 && steps < 121 && steps % 60 == 0) System.IO.File.WriteAllLines(Path.Combine(PartLab.Folder, $"state{steps}.txt"), FindObjectsOfType<FixTransform>().Where(f => !f.IsDestroyed).Select(f => $"{f.name} {f.position.x.m_rawValue} {f.position.y.m_rawValue} {f.rotation.m_rawValue} {f.ComputeCheckSum().m_rawValue}").OrderBy(l => l));
            if (seeded && ++steps % 40 == 1) trace += $" {hash:x8}";

            if (clock < 0)
            {
                // Wait until the slime stands and the button is ready.
                if (Updater.SimTimeSinceLevelLoaded < (Fix)1.2 || !slime.gameObject.activeSelf || !slime.GetComponent<PlayerPhysics>().IsGrounded() && waited < 400) { Press(false); return; }
                clock = 0;
                waited = 0;
                Timers(slime)[slot] = (Fix)100L; // no need to wait for the first cooldown
                made.Clear();
                biggest = push = slowest = far = 0f;
                from = (Vector2)slime.GetComponent<PlayerBody>().position;
                ghost = exitAt = enterAt = guarded = rushed = tiny = 0;
                highest = gained = bent = 0f;
                ways.Clear();
                Timers(slime)[1] = Timers(slime)[2] = Fix.Zero;
                others = 0f;
            }
            clock++;
            foreach (MonoUpdatable one in New())
            {
                if (one == null || one.IsDestroyed || one is BoplBody or DPhysicsBox or DPhysicsCircle or DPhysicsRoundedRect or DestroyIfOutsideSceneBounds or SpriteAnimator or PlayAnimation) continue;
                var thing = one.GetComponent<BoplBody>();
                string look = thing != null ? $"(v{F(Vec2.Magnitude(thing.StartVelocity)):0.0} s{F(thing.Scale):0.00} {Mathf.Atan2(F(thing.StartVelocity.y), F(thing.StartVelocity.x)) * 57.3f:0}deg)" : "";
                if (one is Shockwave wave) look = $"(r{F(wave.radius * WaveScale(wave)):0.0})";
                if (one is BlackHole hole) look = $"(m{F(hole.GetMass()):0.0})";
                made.Add($"{clock}:{one.name.Replace("(Clone)", "")}.{one.GetType().Name}{look}");
            }
            bool inside = !slime.gameObject.activeSelf;
            if (inside && enterAt == 0) enterAt = clock;
            if (inside) biggest = Mathf.Max(biggest, F(Me.Scale));
            if (!inside && enterAt > 0 && exitAt == 0) exitAt = clock;
            if (Me.isInvisible) ghost++;
            if (slime.TryGetComponent(out After after))
            {
                if (after.Guarded) guarded++;
                if (after.Rushing) rushed++;
                if (after.Tiny) tiny++;
            }
            if (!inside && clock > 2) highest = Mathf.Max(highest, F(slime.GetComponent<PlayerBody>().selfImposedVelocity.y));
            // More than a tick's worth at once is a gift from Combo.
            float ready = F(Timers(slime)[1]);
            if (ready - others > 0.1f) gained += ready - others;
            others = ready;
            if (body != null && (exitAt == 0 || clock <= exitAt + 1)) far = Mathf.Max(far, Vector2.Distance(from, (Vector2)body.position));
            else if (body == null && inside && slime.abilities[slot] != null) far = Mathf.Max(far, Vector2.Distance(from, slime.abilities[slot].transform.position));
            if (body != null && clock < 100) push = Mathf.Max(push, Mathf.Abs(F(body.externalVelocity.x)));
            Press(clock <= hold);

            // Right after coming out, lift the slime up and see how fast it falls.
            bool instant = slime.abilities[slot] != null && slime.abilities[slot].IsInstant();
            int over = instant ? hold : exitAt;
            if (over > 0 && clock == over + 2 && !inside)
            {
                slime.GetComponent<PlayerPhysics>().UnGround(true, false);
                slime.GetComponent<PlayerBody>().position += new Vec2(Fix.Zero, (Fix)14L);
                slime.GetComponent<PlayerBody>().selfImposedVelocity = Vec2.zero;
            }
            if (over > 0 && clock > over + 2 && clock < over + 40 && !inside) slowest = Mathf.Min(slowest, F(slime.GetComponent<PlayerBody>().selfImposedVelocity.y));

            if (clock < Mathf.Max(170, over + 85) || inside && clock < 700) return;
            Write(inside ? "STILL INSIDE " + Inside() : "");
        }

        private string Inside()
        {
            var ability = slime!.abilities[slot];
            if (ability == null || ability.IsDestroyed) return "destroyed ";
            string phase = ability.GetComponents<MonoBehaviour>().Select(c => c.GetType().Name + AccessTools.Property(c.GetType(), "Now")?.GetValue(c)).Aggregate((a, b) => a + "," + b);
            return $"active {ability.gameObject.activeInHierarchy} at {ability.transform.position} stopped {GameTime.IsTimeStopped()} {phase} ";
        }

        private void Write(string note)
        {
            Case now = round[slot];
            string cooldown = slime != null && slime.abilities.Count > slot && slime.abilities[slot] != null ? F(slime.abilities[slot].GetCooldown()).ToString("0.00") : "?";
            string all = string.Join(" ", made.Select(m => m.Split(new[] { ':' }, 2)).GroupBy(m => m[1]).Select(g => $"{g.Key}x{g.Count()}@{string.Join(",", g.Select(m => m[0]).Distinct())}"));
            PartLab.Log.WriteLine($"CASE {now} cd {cooldown} size {biggest:0.00} after {F(Me.Scale):0.00} in {enterAt} out {exitAt} push {push:0} ghost {ghost} guard {guarded} rush {rushed} tiny {tiny} up {highest:0} combo {gained:0.0} fall {slowest:0} far {far:0} {note}made {all}");
            slot++;
            clock = -1;
            waited = 0;
            if (slot < 1 && note != "DIED " && slime != null && Mathf.Abs(slime.transform.position.y) < 60f) return;
            Leave();
        }

        private static readonly AccessTools.FieldRef<Shockwave, Fix> WaveScale = AccessTools.FieldRefAccess<Shockwave, Fix>("scale");
        private int waited;
        private bool seeded;
        private int steps;
        private string trace = "";
        private static readonly AccessTools.FieldRef<SlimeController, Fix[]> Timers = AccessTools.FieldRefAccess<SlimeController, Fix[]>("abilityCooldownTimers");

        /// <summary>On to the next round. Whatever this one didn't get to is tried again later, but not forever.</summary>
        private void Leave()
        {
            for (int i = slot; i < 1; i++) if (round[i].Tries < 2 && round[i].Ability != "" && !(i > 0 && round[i].Parts.Length == 0 && todo.Count == 0)) todo.Add(round[i]);
            PartLab.Log.WriteLine($"HASH {string.Join(", ", round.Select(c => c.ToString()))}{trace}");
            playing = false;
            Invoke(nameof(Again), 0f);
        }


        private void Again()
        {
            slime = null;
            seeded = false;
            waited = 0;
            Next();
        }

        private void Press(bool down) =>
            Me.ForceSetInputProfile(false, false, false, down && slot == 0, down && slot == 1, down && slot == 2,
                Player.InputProfile.JoyStickAngleByteFromVector(new Vec2((Fix)1L, (Fix)0.3)), false, false, false, false);
    }
}
