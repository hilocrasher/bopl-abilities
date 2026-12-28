using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BoplFixedMath;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    /// <summary>
    /// Lets bots play each other in the real game, fast and silent, and writes down how every round went.
    /// plugins/BotLab/orders.txt says what to run, as key=value lines.
    /// </summary>
    [BepInPlugin("gameimprovements.botlab", "Bot lab", "0.0.1")]
    [BepInDependency(Plugin.Id)]
    public sealed class BotLab : BaseUnityPlugin
    {
        internal static string Folder = "";
        private static StreamWriter log = null!;
        private static readonly Dictionary<string, string> orders = new Dictionary<string, string>();
        private static readonly HashSet<string> seen = new HashSet<string>();
        private static int errors;

        internal static string Order(string key, string otherwise) => orders.TryGetValue(key, out string value) ? value : otherwise;
        internal static void Say(string text) => log.WriteLine(text);

        private void Awake()
        {
            AudioListener.volume = 0f; // silent, and not saved anywhere
            string run = Environment.GetEnvironmentVariable("BOTLAB_RUN") ?? ""; // several games can play at once
            Application.runInBackground = true;
            Folder = Path.Combine(Paths.BepInExRootPath, "botlab" + run);
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
            Directory.CreateDirectory(Folder);
            log = new StreamWriter(Path.Combine(Folder, "results.txt")) { AutoFlush = true };
            string file = Path.Combine(Paths.PluginPath, "BotLab", "orders" + run + ".txt");
            if (File.Exists(file))
                foreach (string line in File.ReadAllLines(file))
                    if (line.IndexOf('=') is var at && at > 0) orders[line.Substring(0, at).Trim()] = line.Substring(at + 1).Trim();
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type != LogType.Exception && type != LogType.Error) return;
                errors++;
                if (seen.Count < 12 && seen.Add(text + stack)) Say($"GAME {type}: {text}\n{string.Join("\n", stack.Split('\n').Take(6))}");
            };
            var harmony = new Harmony("gameimprovements.botlab");
            harmony.PatchAll(typeof(Deaths));
            harmony.PatchAll(typeof(Touches));
            harmony.PatchAll(typeof(LetsGo));
            harmony.PatchAll(typeof(CoilStart));
            harmony.PatchAll(typeof(CoilFire));
            BotMatch.CheerFor = int.Parse(Order("cheer", "108"));
            Rounds.Hook(harmony);
            if (Order("net", "") != "") NetLab.Install(harmony, int.Parse(run));
            SceneManager.sceneLoaded += Begin;
        }

        private static void Begin(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu") return;
            SceneManager.sceneLoaded -= Begin;
            var runner = Order("night", "") != "" ? new GameObject("night lab").AddComponent<NightLab>() : Order("net", "") != "" ? (MonoBehaviour)new GameObject("net lab").AddComponent<NetLab>() : Order("net", "") != "" ? new GameObject("net lab").AddComponent<NetLab>() : Order("look", "") != "" ? (MonoBehaviour)new GameObject("look lab").AddComponent<LookLab>() : Order("mouse", "") != "" ? (MonoBehaviour) new GameObject("mouse lab").AddComponent<MouseLab>() : Order("standin", "") != "" ? (MonoBehaviour)new GameObject("pad lab").AddComponent<PadLab>() : Order("invites", "") != "" ? (MonoBehaviour)new GameObject("invite lab").AddComponent<InviteLab>() : Order("screen", "") != "" ? (MonoBehaviour)new GameObject("seat lab").AddComponent<SeatLab>() : new GameObject("bot lab").AddComponent<Rounds>();
            DontDestroyOnLoad(runner.gameObject);
            runner.gameObject.AddComponent<Watchdog>();
            Watchdog.Install(Folder);
            if (Order("stress", "") != "") runner.gameObject.AddComponent<Stress>();
        }

        internal static void Finish()
        {
            foreach (string line in Extras.Feed.Told) Say("feed " + line);
            Say($"fast forward {Extras.Hurry.Times} times, time now runs at {Time.timeScale}x");
            CharacterSelectHandler_online.CheckForMods();
            Say("public matchmaking " + (CharacterSelectHandler_online.hasMods ? "stays off" : "IS ON"));
            Rounds.Report();
            Say($"DONE game errors {errors}");
            Application.Quit();
        }
    }

    /// <summary>Who made a slime let go of its platform the last time.</summary>
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.UnGround))]
    internal static class LetsGo
    {
        internal static readonly Dictionary<int, string> Why = new Dictionary<int, string>();
        internal static readonly Dictionary<int, StickyRoundedRectangle> Last = new Dictionary<int, StickyRoundedRectangle>();
        private static void Prefix(PlayerPhysics __instance)
        {
            if (!__instance.IsGrounded() || __instance.GetComponent<IPlayerIdHolder>() is not { } holder) return;
            var ground = __instance.getAttachedGround();
            string calls = string.Join("<", new System.Diagnostics.StackTrace().GetFrames().Skip(2).Take(4).Select(f => f.GetMethod()?.DeclaringType?.Name + "." + f.GetMethod()?.Name));
            Last[holder.GetPlayerId()] = ground;
            string where = ground == null || ground.IsDestroyed ? "" : $" [{ground.name} half {Eyes.V(ground.rr.CalcExtents())} round {(float)ground.rr.radius:0.0} at {Eyes.V(ground.rr.position)} v {Eyes.V(ground.rr.velocity)}, slime at {Eyes.V(__instance.GetComponent<PlayerBody>().position)}, normal {Eyes.V(ground.currentNormal(__instance.GetComponent<PlayerBody>()))}]";
            Why[holder.GetPlayerId()] = where + $"{(ground == null ? "platform is null" : ground.IsDestroyed ? "platform destroyed" : !ground.gameObject.activeSelf ? "platform inactive" : "platform there")} {calls}";
        }
    }

    [HarmonyPatch(typeof(SimpleSparkNode), "ConnectToPartner")]
    internal static class CoilStart
    {
        internal static readonly Dictionary<int, int> At = new Dictionary<int, int>();
        private static void Postfix(SimpleSparkNode __instance) => At[__instance.GetInstanceID()] = Updater.SimulationTicks;
    }

    [HarmonyPatch(typeof(SimpleSparkNode), nameof(SimpleSparkNode.ActivateLightning))]
    internal static class CoilFire
    {
        private static int told;
        private static void Postfix(SimpleSparkNode __instance)
        {
            if (told++ < 6 && CoilStart.At.TryGetValue(__instance.GetInstanceID(), out int at)) BotLab.Say($"COIL loads for {Updater.SimulationTicks - at} ticks, ball radius {(float)__instance.GetComponent<DPhysicsCircle>().radius:0.00}");
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Kill))]
    internal static class Deaths
    {
        internal static int After;
        internal static readonly List<(int victim, int killer, CauseOfDeath cause, string by)> Now = new List<(int, int, CauseOfDeath, string)>();

        private static void Prefix(Player __instance, int idOfKiller, CauseOfDeath causeOfDeath)
        {
            if (__instance.WonThisRound) After++;
            else Now.Add((__instance.Id, idOfKiller, causeOfDeath, causeOfDeath == CauseOfDeath.Accident && idOfKiller != __instance.Id ? "" : Touches.Last));
        }
    }

    [HarmonyPatch(typeof(PlayerCollision), nameof(PlayerCollision.KillPlayerOnCollision))]
    internal static class Touches
    {
        internal static string Last = "";

        private static void Prefix(CollisionInformation collision, out string __state)
        {
            GameObject thing = collision.colliderPP.fixTrans == null ? null! : collision.colliderPP.fixTrans.gameObject;
            __state = thing == null ? "?" : Eyes.Plain(thing.name) + "/" + LayerMask.LayerToName(thing.layer);
            Last = __state;
        }
    }

    internal sealed class Rounds : MonoBehaviour
    {
        private static readonly Dictionary<string, int> causes = new Dictionary<string, int>(), used = new Dictionary<string, int>(), kills = new Dictionary<string, int>(), held = new Dictionary<string, int>(), wins = new Dictionary<string, int>();
        private static readonly Dictionary<string, float> time = new Dictionary<string, float>();
        private static int played, draws, suicides, falls, killed, lives;
        private static float seconds, moving, standing, air, total;
        private static readonly System.Diagnostics.Stopwatch thinking = new System.Diagnostics.Stopwatch();

        private readonly Dictionary<int, int> idle = new Dictionary<int, int>();
        private readonly Dictionary<(int, int), int> pressed = new Dictionary<(int, int), int>();
        private readonly Dictionary<int, string> lastUsed = new Dictionary<int, string>();
        private readonly Dictionary<int, string> lastDoing = new Dictionary<int, string>();
        private readonly Dictionary<int, Vector2> lastAt = new Dictionary<int, Vector2>();
        private int wanted, speed, bots, ticks;
        private float waited, limit;
        private bool running, shooting, begun;
        private static int pushed;
        private readonly System.Diagnostics.Stopwatch frameTime = new System.Diagnostics.Stopwatch();
        private static Rounds self = null!;

        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
        private static class AfterTick
        {
            private static bool stumbled;

            private static void Postfix()
            {
                if (self == null || !self.begun || !self.running) return;
                try { self.Watch(); }
                catch (IndexOutOfRangeException e) { if (!stumbled) { stumbled = true; BotLab.Say("the lab's own counter stumbled: " + e.StackTrace.Split('\n')[0]); } }
                if (self.ticks % 7 == 0 && BotLab.Order("paints", "") != "") Paints();
            }

            private static readonly HashSet<string> seen = new HashSet<string>();

            private static void Paints()
            {
                foreach (Renderer r in FindObjectsOfType<Renderer>())
                {
                    if (!r.enabled || r.sharedMaterial == null) continue;
                    Transform t = r.transform;
                    string line = $"paint {r.sharedMaterial.shader.name} | {r.sharedMaterial.name.Replace(" (Instance)", "")} | {LayerMask.LayerToName(r.gameObject.layer)} | {r.GetType().Name} | {Eyes.Plain(t.root.name)}/{Eyes.Plain(t.name)}";
                    if (seen.Add(line)) BotLab.Say(line);
                }
            }
        }

        internal static void Hook(Harmony harmony) => harmony.PatchAll(typeof(AfterTick));

        private readonly List<string> story = new List<string>();
        private int shots, shotEvery, shotRound;

        private void Start()
        {
            self = this;
            Application.runInBackground = true;
            wanted = int.Parse(BotLab.Order("rounds", "10"));
            speed = int.Parse(BotLab.Order("speed", "8"));
            bots = int.Parse(BotLab.Order("bots", "4"));
            limit = float.Parse(BotLab.Order("limit", "50"));
            shotEvery = int.Parse(BotLab.Order("shotevery", "0"));
            shotRound = int.Parse(BotLab.Order("shotround", "1"));
            shooting = shotEvery > 0;
            lean = BotLab.Order("lean", "") != "";
        }

        private void Update()
        {
            AudioListener.volume = 0f;
            Host.recordReplay = false; // these rounds aren't worth keeping
            waited += Time.unscaledDeltaTime;
            if (!running)
            {
                if (waited > 1.5f) { running = true; NewMatch(); }
                return;
            }
            if (waited > limit) { running = false; enabled = false; BotLab.Say("(time is up)"); BotLab.Finish(); return; }
            if (!begun)
            {
                // The next level arrives a frame after it was asked for.
                begun = !GameSessionHandler.HasGameEnded() && !GameSession.inMenus && FindObjectOfType<GameSessionHandler>() != null && Time.frameCount > loadedAt + 1;
                if (!begun) return;
                if (BotLab.Order("only", "") != "" && Constants.isSpaceLevel != (BotLab.Order("only", "") == "space"))
                {
                    begun = false;
                    GameSession.SetCurrentLevel((byte)UnityEngine.Random.Range(0, SceneManager.sceneCountInBuildSettings - 6));
                    Load();
                    return;
                }
            }
            bool photo = shooting && played + 1 == shotRound;
            if (BotLab.Order("fps", "") != "")
            {
                // The game runs as it does for a player; only the frames are counted.
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                if (ticks > 200) frames.Add(Time.unscaledDeltaTime * 1000f);
                if (GameSessionHandler.HasGameEnded() || ticks > 6000) RoundOver();
                return;
            }
            if (BotLab.Order("film", "") != "") { Film(); return; }
            if (!photo)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                if (Camera.main != null) Camera.main.cullingMask = 0; // nobody is watching these
                frameTime.Restart();
                while (frameTime.ElapsedMilliseconds < speed && (!GameSessionHandler.HasGameEnded() || after < int.Parse(BotLab.Order("after", "0"))))
                {
                    thinking.Start();
                    Updater.TickSimulation(GameTime.FixedTimeStep);
                    thinking.Stop();
                    pushed++;
                    if (GameSessionHandler.HasGameEnded()) after++;
                }
            }
            if (photo) Time.captureDeltaTime = 1f / 60f;
            if (photo && GameSessionHandler.HasGameEnded()) after++;
            if (photo && ticks > 60 && ticks % shotEvery == 0 && shots < int.Parse(BotLab.Order("shots", "24")))
                ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"r{played + 1}-{shots++:00}.png"));
            if (GameSessionHandler.HasGameEnded() && after >= int.Parse(BotLab.Order("after", "0")) || ticks > 60 * 100) { after = 0; RoundOver(); }
        }

        private readonly List<float> filmFrames = new List<float>(), playFrames = new List<float>(), offFrames = new List<float>();
        private float overAt = -1f, filmFrom;
        private bool filmed;
        private int filmPicture;

        private void Rates()
        {
            foreach (var (name, list) in new[] { ("playing", playFrames), ("playing without recording", offFrames), ("film", filmFrames) })
            {
                list.Sort();
                if (list.Count > 20) BotLab.Say($"{name}: {list.Count} pictures, half under {list[list.Count / 2]:0.0} ms, 99 of 100 under {list[list.Count * 99 / 100]:0.0} ms, worst {list[list.Count - 1]:0.0} ms, average {list.Average():0.0} ms");
            }
        }

        private int swapAt;

        /// <summary>The game at its own speed, on through the final kill replay until the score screen is there.</summary>
        private void Film()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = int.Parse(BotLab.Order("rate", "60"));
            float now = Time.unscaledTime;
            if (BotLab.Order("swap", "") != "" && ticks > 200 && ticks >= swapAt)
            {
                // Recording goes on and off every five seconds in the same place; the first half second after a change doesn't count.
                if (ticks > 3300) { Rates(); BotLab.Finish(); return; }
                if (swapAt > 0) NightLab.Entry<bool>("Again").Value = !Options.Again;
                swapAt = ticks + 300;
            }
            if (ticks > 200 && Time.unscaledDeltaTime > 0.06f) BotLab.Say($"  hitch {Time.unscaledDeltaTime * 1000f:0} ms at tick {ticks}, {(Options.Again ? "recording" : "not recording")}, tidied {GC.CollectionCount(0)} times, focus {Application.isFocused}");
            if (BotLab.Order("swap", "") != "" && swapAt - ticks > 270) return;
            if (!GameSessionHandler.HasGameEnded()) { overAt = -1f; filmed = false; filmPicture = 0; if (ticks > 200) (Options.Again ? playFrames : offFrames).Add(Time.unscaledDeltaTime * 1000f); if (ticks > 6000) RoundOver(); return; }
            if (overAt < 0f) BotLab.Say($"  scene {SceneManager.GetSceneAt(0).name} {SceneManager.GetSceneAt(0).buildIndex - 6}");
            if (shotEvery > 0 && !filmed && BotLab.Order("live", "") != "" && filmPicture++ % 3 == 0 && filmPicture < 22) ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"r{played + 1}-{shots++:000}-live.png"));
            if (overAt < 0f) { overAt = now; BotLab.Say($"round {played + 1} over, tick {ticks}, level {GameSession.CurrentLevel()}"); }
            if (Extras.FinalKill.Playing)
            {
                if (!filmed) { filmed = true; filmFrom = now; BotLab.Say($"  film starts {now - overAt:0.00} s after the end: {Extras.FinalKill.State}"); }
                else filmFrames.Add(Time.unscaledDeltaTime * 1000f);
                if (shotEvery > 0 && filmPicture++ % shotEvery == 0) ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"r{played + 1}-{shots++:000}.png"));
                return;
            }
            if (filmed && filmFrom > 0f)
            {
                BotLab.Say($"  film ends {now - overAt:0.00} s after the end, {now - filmFrom:0.00} s long: {Extras.FinalKill.State}");
                filmFrom = 0f;
                if (shotEvery > 0) ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"r{played + 1}-{shots++:000}-after.png"));
            }
            if (now - overAt < (filmed ? 4.6f : 3f)) return;
            if (!filmed) BotLab.Say($"  no film: {Extras.FinalKill.State}");
            overAt = -1f;
            BotLab.Say($"  {Looks.Grown.State}");
            if (played + 1 >= wanted)
            {
                Rates();
                BotLab.Say($"films shown {Extras.FinalKill.Shown}, graphics memory {SystemInfo.graphicsMemorySize} MB, screen {Screen.width}x{Screen.height}");
            }
            RoundOver();
        }

        private void NewMatch()
        {
            GameLobby.isOnlineGame = false;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            BotMatch.Clear();
            NamedSpriteList icons = SteamManager.instance.abilityIcons;
            string[] fixedKit = BotLab.Order("kit", "").Split(',').Where(s => s != "").ToArray();
            string[] pool = BotLab.Order("pool", "").Split(',').Where(s => s != "").ToArray();
            var usable = icons.sprites.Where(a => a.associatedGameObject != null && a.name != "NullAbility" && a.name != "Random" && (pool.Length == 0 || pool.Contains(a.name))).ToList();
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            string[] levels = BotLab.Order("levels", "Normal").Split(',');
            Worn.Sure = null;
            if (BotLab.Order("sharp", "") != "") Brain.OnlyOne = played % 2 + 1; // one of the two reads the other one's abilities, in turns
            for (int i = 0; i < bots; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true };
                var bag = usable.OrderBy(_ => UnityEngine.Random.value).Take(3).ToList();
                // "focus": one side always has one of these, the sides take turns.
                string[] focus = BotLab.Order("focus", "").Replace('_', ' ').Split(',').Where(s => s != "").ToArray();
                if (focus.Length > 0 && i == played % 2 && focus[(played / 2 + int.Parse(BotLab.Order("first", "0"))) % focus.Length].Split('+') is var both && usable.FirstOrDefault(a => a.name == both[0]) is { name: not null } wantedOne)
                {
                    if (both.Length > 1) Worn.Sure = (player.Id, both[0], both.Skip(1).ToArray()); // "Bow+Echo": always with this part
                    bag.RemoveAll(a => a.name == wantedOne.name);
                    bag.Insert(UnityEngine.Random.Range(0, 3), wantedOne);
                }
                for (int k = 0; k < 3; k++)
                {
                    NamedSprite pick = k < fixedKit.Length ? icons.sprites.First(a => a.name == fixedKit[k]) : bag[k % bag.Count];
                    player.Abilities.Add(pick.associatedGameObject);
                    player.AbilityIcons.Add(pick.sprite);
                    Add(held, pick.name);
                }
                players.Add(player);
                string level = levels[i % levels.Length];
                if (i < int.Parse(BotLab.Order("dummy", "0"))) { player.IsLocalPlayer = false; player.UsesKeyboardAndMouse = true; continue; } // just stands there
                BotMatch.Add(player, Level.All.First(l => l.Name == level), Persona.All[UnityEngine.Random.Range(0, Persona.All.Length)]);
            }
            if (BotLab.Order("parts", "") != "") Worn.NewMatch(players);
            GameSession.Init();
            string levelNumber = BotLab.Order("level", "");
            GameSession.SetCurrentLevel((byte)(levelNumber != "" ? int.Parse(levelNumber) : UnityEngine.Random.Range(0, SceneManager.sceneCountInBuildSettings - 6)));
            Watchdog.Doing = $"duel {played + 1}, level {GameSession.CurrentLevel()}: " + string.Join(" vs ", players.Select(p => string.Join(", ", p.Abilities.Select(a => a.name))));
            Load();
            if (!WinnerTriangleCanvas.HasBeenSpawned) SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
        }

        private int loadedAt;
        private static int toldBefore;
        private bool lean; // only who wins with what, as many rounds as possible

        private void Load()
        {
            loadedAt = Time.frameCount;
            Deaths.Now.Clear(); lastDoing.Clear(); lastAt.Clear(); story.Clear();
            ticks = 0; begun = false; roundsSeen++; rocks.Clear(); past.Clear(); trail.Clear(); flying.Clear();
            GameSessionHandler.LoadNextLevelScene();
            Updater.InitSeed((uint)Environment.TickCount);
        }

        // Every jump of its own: did it count on landing, and what came in between?
        private sealed class Leap { internal int Since, LandsAfter, Block; internal bool Lands; internal Vector2 From, Where, Middle, Speed; internal string Used = ""; internal float Push, Off; internal int Seen; internal string Trail = ""; }
        private readonly Dictionary<int, Leap> leaps = new Dictionary<int, Leap>();
        private readonly Dictionary<int, bool> stoodBefore = new Dictionary<int, bool>();
        private static int leapsAll, leapsKnown;

        private void CheckLeap(Brain brain)
        {
            int id = brain.Player.Id;
            stoodBefore.TryGetValue(id, out bool stood);
            stoodBefore[id] = brain.Me.Ground && !brain.Me.Transformed;
            if (brain.Me.Ground) { leaps.Remove(id); return; }
            if (stood && brain.Hands.Jumping && !brain.Me.Transformed)
            {
                Legs legs = Legs.From(brain.View, brain.Me);
                var leap = new Leap { Since = ticks, From = brain.Me.At };
                int t = 0;
                for (; t < 260 && !legs.Ground && !legs.Dead; t++) legs.Step(brain.View, t < brain.Move.TurnAt ? brain.Move.Steer : brain.Move.Steer2, false, t / 60f);
                leap.Lands = legs.Ground; leap.LandsAfter = t; leap.Where = legs.At;
                if (legs.Ground) { ref Block block = ref brain.View.Blocks[legs.Block]; leap.Block = block.Id; leap.Middle = block.Middle; leap.Speed = block.Speed; }
                leaps[id] = leap; leapsAll++; if (leap.Lands) leapsKnown++;
                leap.Trail = $"{brain.Plan}";
            }
            if (!leaps.TryGetValue(id, out var now)) return;
            if (!string.IsNullOrEmpty(brain.Me.Doing) && !now.Used.Contains(brain.Me.Doing)) now.Used += brain.Me.Doing + $"@{(ticks - now.Since) / 60f:0.0} ";
            now.Push = Mathf.Max(now.Push, brain.Me.Push.magnitude);
            if ((ticks - now.Since) % 12 == 0 && now.Trail.Length < 1500) now.Trail += $" | {(ticks - now.Since) / 60f:0.0} {brain.Me.At} best {brain.Best:0.0}{(brain.Doomed ? " doomed" : "")}";
        }

        private static string What(Block block)
        {
            GameObject thing = block.Rect.gameObject;
            return $"{thing.name} layer {LayerMask.LayerToName(thing.layer)} active {thing.activeInHierarchy} half {block.Half} round {block.Round:0.0} boulder {block.Boulder} collider {block.Rect.rr.enabled} on {DetPhysics.IsActive(block.Rect.rr.pp)}";
        }

        private string LeapOf(int id, View view)
        {
            if (!leaps.TryGetValue(id, out var leap)) return "";
            int index = leap.Lands ? view.BlockIndex(leap.Block) : -1;
            string target = !leap.Lands ? "expected NO landing" : index < 0 ? $"wanted to land after {leap.LandsAfter / 60f:0.0} s, that platform is GONE" : $"wanted to land after {leap.LandsAfter / 60f:0.0} s at {leap.Where}, that platform moved {view.Blocks[index].Middle - leap.Middle} (was going {leap.Speed}), {What(view.Blocks[index])}";
            return $"LEAP {(ticks - leap.Since) / 60f:0.0} s ago from {leap.From}, {target}, push {leap.Push:0}, used {leap.Used} :: {leap.Trail}";
        }

        // What the fingers do: people hold a key for a while, a machine flickers.
        private static readonly List<int> holds = new List<int>();
        private readonly Dictionary<int, (int way, int since, bool ground, List<int> swaps)> fingers = new Dictionary<int, (int, int, bool, List<int>)>();
        private static readonly List<float> frames = new List<float>();
        private static int after, garbage, coilsTold;
        private static readonly int[] slow = new int[5];
        private static readonly List<string> slowest = new List<string>();
        private static void Stopwatch(int tick)
        {
            float ms = (float)BotMatch.LastTick;
            int now = GC.CollectionCount(0);
            for (int i = 0; i < 5; i++) if (ms > new[] { 2f, 4f, 8f, 12f, 16f }[i]) slow[i]++;
            if (ms > 8f) slowest.Add($"{ms:0} ms round {played + 1} tick {tick}{(now != garbage ? " while tidying memory" : "")}: " + string.Join(", ", BotMatch.Brains.Where(b => b.Player.IsAlive).Select(b => b.Using?.Name ?? "-")));
            garbage = now;
        }
        private static int wrongCheer, wonTicks, wonHops, fingerTicks, swaps, hops, stood, bursts;

        private void CheckFingers(Brain brain)
        {
            int id = brain.Player.Id, way = brain.Me.Transformed ? 0 : brain.Hands.Way;
            if (!fingers.TryGetValue(id, out var was)) was = (0, ticks, false, new List<int>());
            if (ticks < was.since) was.since = ticks; // a new round
            if (brain.Me.Transformed) { fingers[id] = (0, ticks, false, was.swaps); return; }
            if (GameSessionHandler.HasGameEnded()) { wonTicks++; if (was.ground && !brain.Me.Ground && brain.Hands.Jumping) wonHops++; }
            if (brain.Cheering && !GameSessionHandler.HasGameEnded()) wrongCheer++;
            fingerTicks++;
            if (way == 0) stood++;
            if (was.ground && !brain.Me.Ground && brain.Hands.Jumping) hops++;
            if (way != was.way)
            {
                if (was.way != 0) holds.Add(ticks - was.since);
                if (was.way != 0 && way == -was.way)
                {
                    swaps++; was.swaps.Add(ticks); was.swaps.RemoveAll(t => t > ticks || t < ticks - 60);
                    if (was.swaps.Count == 4) { bursts++; if (bursts < 9) story.Add($"FIDGET level {GameSession.CurrentLevel()} {ticks / 60f:0.0} P{id} {(brain.Me.Ground ? "ground" : "air")} {brain.Me.At} '{brain.Doing}' {brain.Plan}"); was.swaps.Clear(); }
                }
                was.way = way; was.since = ticks;
            }
            fingers[id] = (was.way, was.since, brain.Me.Ground, was.swaps);
        }

        /// <summary>Where it would land if it went on like this, in its own head.</summary>
        private static string Expects(Brain brain)
        {
            if (brain.Me.Ground || brain.Me.Transformed) return "";
            Legs legs = Legs.From(brain.View, brain.Me);
            int t = 0;
            for (; t < 260 && !legs.Ground && !legs.Dead; t++) legs.Step(brain.View, t < brain.Move.TurnAt ? brain.Move.Steer : brain.Move.Steer2, false, t / 60f);
            if (!legs.Ground) return "<dies>";
            ref Block block = ref brain.View.Blocks[legs.Block];
            return $"<lands in {t} on {(block.Rect == null ? "?" : block.Rect.name)} at {legs.At}, middle {block.Middle} then {block.MiddleAt(t / 60f)}{(block.Path == null ? "" : " path")}, brushed {legs.Brushed:0.0}>";
        }
        private readonly Dictionary<int, List<string>> trail = new Dictionary<int, List<string>>();
        private static int trails, owns;
        private readonly Dictionary<int, int> still = new Dictionary<int, int>();
        private static readonly List<float> stands = new List<float>();

        private struct Past { internal Body Me; internal View View; internal int Way; internal bool Jump; internal int Tick; }
        private readonly Dictionary<int, List<Past>> past = new Dictionary<int, List<Past>>();
        private static readonly float[] missSum = new float[6], missWorst = new float[6];
        private static readonly int[] missCount = new int[6];
        private static readonly List<string> bad = new List<string>(), landings = new List<string>();
        private static int landRight, landFalse, landMissed;
        private static readonly int[] lengths = { 1, 12, 40 };

        /// <summary>Replays what the bot did with its own idea of the physics and compares that with what really happened.</summary>
        private void CheckLegs(Brain brain) => CheckLegs2(brain);

        private static string Rays(Past start, Brain brain, int i)
        {
            if (i < 0) return ", platform not in its view";
            Block b = start.View.Blocks[i];
            Vector2 v = start.Me.Speed + start.Me.Push, w = v / 60f, a = v.normalized, s = new Vector2(-a.y, a.x) * 0.76f * start.Me.Size, at = start.Me.At; a *= 0.76f * start.Me.Size;
            string R(Vector2 p) => $"{b.Distance(p):0.00}>{b.Distance(p + w):0.00}>{b.Distance(p + w * 2f):0.00}";
            Body me = brain.Me;
            return $", {b.Rect?.name} half {b.Half} v {b.Speed} ({b.Speed.magnitude:0.0}), middle {b.Distance(at):0.00}, front {R(at + a)}, left {R(at - s)}, right {R(at + s)}, now at {me.At}, size {start.Me.Size:0.0}";
        }

        private void CheckLegs2(Brain brain)
        {
            int id = brain.Player.Id;
            if (!past.TryGetValue(id, out var list)) past[id] = list = new List<Past>();
            if (brain.Me.Doing != "" || brain.Me.Slime.body.ropeBody != null || GameTime.IsTimeStopped()) { list.Clear(); return; }
            for (int k = 0; k < lengths.Length; k++)
            {
                int n = lengths[k];
                if (list.Count < n) continue;
                Past start = list[list.Count - n];
                Legs legs = Legs.From(start.View, start.Me);
                bool ground = legs.Ground;
                for (int i = 0; i < n; i++)
                {
                    Past p = list[list.Count - n + i];
                    bool jump = p.Jump && (list.Count - n + i == 0 || !list[list.Count - n + i - 1].Jump);
                    legs.Step(start.View, p.Way, jump, (i + 1) / 60f);
                }
                float off = (legs.At - brain.Me.At).magnitude;
                int slot = k * 2 + (ground ? 0 : 1);
                missSum[slot] += off; missCount[slot]++;
                if (k == 0 && !ground && (!brain.Me.Ground || start.View.BlockIndex(brain.Me.BlockId) >= 0))
                {
                    if (legs.Landed && brain.Me.Ground) landRight++;
                    else if (legs.Landed || brain.Me.Ground)
                    {
                        if (legs.Landed) landFalse++; else landMissed++;
                        Vector2 face = legs.Landed ? start.View.Blocks[legs.Block].Normal(start.Me.At, 0f) : brain.Me.Up;
                        if (landings.Count < 40) landings.Add($"LANDING {(legs.Landed ? "only in its head" : "not expected")}: steepness {Vector2.Dot((start.Me.Speed + start.Me.Push).normalized, face):0.00}, speed {(start.Me.Speed + start.Me.Push).magnitude:0} push {start.Me.Push.magnitude:0}, normal {face}, at {start.Me.At}{Rays(start, brain, legs.Landed ? legs.Block : start.View.BlockIndex(brain.Me.BlockId))}");
                    }
                }
                missWorst[slot] = Mathf.Max(missWorst[slot], off);
                if (k == 0 && off > 0.25f && bad.Count < 25) bad.Add($"{ticks} P{id} ground {start.Me.Ground}->{brain.Me.Ground} way {start.Way} jump {start.Jump} from {start.Me.At} v {start.Me.Speed} up {start.Me.Up} real {brain.Me.At} v {brain.Me.Speed} guess {legs.At} v {legs.Speed}");
            }
            list.Add(new Past { Me = brain.Me, View = brain.View, Way = brain.Hands.Way, Jump = brain.Hands.Jumping, Tick = ticks });
            if (list.Count > 45) list.RemoveAt(0);
        }

        private readonly Dictionary<int, (string what, Vector2[] path, int tick, Vector2 from, Vector2 speed, float fall)> flying = new Dictionary<int, (string, Vector2[], int, Vector2, Vector2, float)>();
        private static readonly Dictionary<string, (float sum, int n)> flights = new Dictionary<string, (float, int)>();
        private static readonly List<string> flightLog = new List<string>();

        /// <summary>Does the bots' idea of where a flying thing goes match where it went?</summary>
        private void CheckFlights()
        {
            View view = Eyes.Now;
            for (int i = 0; i < view.Threats.Count; i++)
            {
                Threat t = view.Threats[i];
                if (t.Kind != Danger.Ball || t.Speed.magnitude < 6f) continue;
                if (!flying.TryGetValue(t.Id, out var known))
                {
                    flying[t.Id] = (t.What, new[] { view.Guess.At(i, 9), view.Guess.At(i, 24), view.Guess.At(i, 48) }, ticks, t.At, t.Speed, t.Fall);
                    continue;
                }
                int slot = Array.IndexOf(new[] { 9, 24, 48 }, ticks - known.tick);
                if (slot < 0) continue;
                float off = (known.path[slot] - t.At).magnitude;
                string key = $"{t.What} {ticks - known.tick}";
                flights.TryGetValue(key, out var sum);
                flights[key] = (sum.sum + off, sum.n + 1);
                if (slot == 1 && off > 1.5f && flightLog.Count < 14) flightLog.Add($"{t.What} from {known.from} v {known.speed} fall {known.fall:0.0}: after 24 at {t.At} v {t.Speed}, guessed {known.path[slot]}");
            }
        }

        /// <summary>stones=1: the first bot gets all six after three seconds, to see it snap.</summary>
        private void Gift()
        {
            var type = Type.GetType("BoplAbilities.Stones.StoneRound, BoplAbilities");
            object now = type?.GetProperty("Current", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null)!;
            if (now == null) { story.Add("no stone round"); return; }
            type!.GetMethod("GiveAll", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(now, new object[] { PlayerHandler.Get().PlayerList()[0] });
            story.Add($"{ticks / 60f:0.0} P1 was given all six stones");
        }

        private int roundsSeen;
        private readonly Dictionary<int, (int since, List<Vector2> way, List<string> _)> rocks = new Dictionary<int, (int, List<Vector2>, List<string>)>();
        private readonly Dictionary<int, int> stonesHeld = new Dictionary<int, int>();

        private void Watch()
        {
            if (GameSession.inMenus) return;
            ticks++;
            Watchdog.Tick = ticks;
            if (ticks == 300 && BotLab.Order("freeze", "") != "") while (Watchdog.Tick == ticks) { }
            Stopwatch(ticks);
            if (ticks == 1) GuessLab.Forget();
            if (BotLab.Order("guess", "") != "" && Eyes.Now != null && !GameTime.IsTimeStopped()) GuessLab.Tick(ticks);
            if (ticks == 180 && BotLab.Order("stones", "") != "") Gift();
            if (ticks % 30 == 0 && coilsTold < 8)
                foreach (MonoUpdatable u in Updater.updatables)
                    if (u is SimpleSparkNode node && node != null && !node.IsDestroyed && node.gameObject.layer == LayerMask.NameToLayer("LethalTerrain") && coilsTold++ < 8)
                    {
                        DPhysicsCircle c = node.GetComponent<DPhysicsCircle>();
                        Vector2 at = Eyes.V(c.position);
                        BotLab.Say($"BALL at {at} radius {(float)c.radius:0.00} enabled {c.enabled} parts {string.Join(",", node.GetComponents<Component>().Select(k => k.GetType().Name))}; threats within 4: " + string.Join(", ", Enumerable.Range(0, Eyes.Now.Threats.Count).Select(q => Eyes.Now.Threats[q]).Where(t => (t.At - at).magnitude < 4f || (t.To - at).magnitude < 4f).Select(t => $"{t.What} {t.Kind} size {t.Size:0.0} at {t.At} v {t.Speed} from {t.From:0.0}")));
                    }
            if (ticks == 200 && played < 2 && BotMatch.Brains.FirstOrDefault(b => b.Player.IsAlive)?.Me.Slime is { } one && one != null)
            {
                List<MonoUpdatable> all = Updater.updatables;
                BotLab.Say("ORDER " + string.Join(", ", Enumerable.Range(0, all.Count).Where(i => all[i] != null && all[i].gameObject == one.gameObject).Select(i => $"{i} {all[i].GetType().Name}")) + "; first platform " + all.FindIndex(u => u is StickyRoundedRectangle) + ", last " + all.FindLastIndex(u => u is StickyRoundedRectangle) + ", bodies " + all.FindIndex(u => u is BoplBody) + " to " + all.FindLastIndex(u => u is BoplBody) + " of " + all.Count);
            }
            foreach (Brain brain in BotMatch.Brains)
            {
                int n = Stones.Of(brain.Player.Id), id = brain.Player.Id;
                stonesHeld.TryGetValue(id, out int had);
                if (n != had) { story.Add($"{ticks / 60f:0.0} P{id} has {n} stones"); if (n > had) Add(used, "(took a stone)"); if (had == 6 && brain.Player.IsAlive) Add(used, "(SNAP)"); }
                stonesHeld[id] = n;
            }
            if (Eyes.Now != null && BotMatch.Any && !GameTime.IsTimeStopped()) CheckFlights();
            foreach (Brain brain in BotMatch.Brains)
            {
                if (!brain.Player.IsAlive || brain.View == null) continue;
                int id = brain.Player.Id;
                if (!lean) { CheckLegs(brain); CheckFingers(brain); CheckLeap(brain); }
                if (brain.Me.Doing == "Rock" && !rocks.ContainsKey(id) && Skills.LastRoll.TryGetValue(id, out var way)) rocks[id] = (ticks, way, new List<string>());
                else if (brain.Me.Doing != "Rock") rocks.Remove(id);
                if (rocks.TryGetValue(id, out var rock))
                {
                    int n = ticks - rock.since;
                    if (n is 20 or 40 or 60 or 80 or 110 or 145) story.Add($"ROCK {n}: off {(brain.Me.At - rock.way[Mathf.Min(n, rock.way.Count - 1)]).magnitude:0.0} moved {(brain.Me.At - rock.way[0]).magnitude:0.0} real {brain.Me.At} v {brain.Me.Speed} guess {rock.way[Mathf.Min(n, rock.way.Count - 1)]} from {rock.way[0]}");
                    if (BotLab.Order("rocks", "") != "" && n < 150)
                    {
                        brain.View.NearestBlock(brain.Me.At, out float room);
                        int nb = brain.View.NearestBlock(brain.Me.At, out _);
                        Vector2 nn = nb < 0 ? Vector2.zero : brain.View.Blocks[nb].Normal(brain.Me.At);
                        story.Add($"RT {roundsSeen} {id} {rock.since} {n} {brain.Me.At.x:0.00} {brain.Me.At.y:0.00} {brain.Me.Speed.x:0.00} {brain.Me.Speed.y:0.00} {room:0.00} {nn.x:0.00} {nn.y:0.00} {(nb < 0 ? Vector2.zero : brain.View.Blocks[nb].Speed).magnitude:0.0} {rock.way[Mathf.Min(n, rock.way.Count - 1)].x:0.00} {rock.way[Mathf.Min(n, rock.way.Count - 1)].y:0.00}");
                    }
                }
                if (!trail.TryGetValue(id, out var steps)) trail[id] = steps = new List<string>();
                if (ticks % int.Parse(BotLab.Order("every", "6")) == 0)
                {
                    string around = "";
                    for (int b = 0; b < brain.View.Blocks.Count; b++)
                        if (brain.View.Blocks[b].Distance(brain.Me.At) is var room && room < 1.6f) around += $" [{room:0.0} v {brain.View.Blocks[b].Speed.x:0},{brain.View.Blocks[b].Speed.y:0} id {brain.View.Blocks[b].Id % 1000} at {brain.View.Blocks[b].Middle} half {brain.View.Blocks[b].Half} round {brain.View.Blocks[b].Round:0.0}]";
                    steps.Add($"{ticks} {Expects(brain)} {(brain.Cheering ? "CHEER " : "")}{(brain.Using == null ? "" : "using " + brain.Using.Name + " ")}{brain.Me.Doing} {(brain.Me.Ground ? "ground" : "air")} {brain.Me.At} v {brain.Me.Speed} push {brain.Me.Push} {brain.Plan} way {brain.Hands.Way}{around}");
                    if (steps.Count > 40) steps.RemoveAt(0);
                }
                string doing = brain.Me.Doing;
                if (doing != "") idle[id] = ticks;
                else if (idle.TryGetValue(id, out int since) ? ticks - since > 480 : ticks > 480) { idle[id] = ticks; story.Add($"{ticks / 60f:0.0} P{id} hasn't used anything for 8 s, away {brain.FoeAway:0} plan '{brain.Doing}':{Skills.Say(brain)} {brain.Plan} ROAD level {GameSession.CurrentLevel()} {brain.Road}"); }
                lastDoing.TryGetValue(id, out string before);
                for (int slot = 0; slot < 3; slot++) // these happen in one moment, so nobody is ever seen doing them
                {
                    pressed.TryGetValue((id, slot), out int known);
                    if (brain.Used[slot] > known && (brain.Has(slot) is "Grappling hook" or "Teleport" or "Invisibility")) { Add(used, brain.Has(slot)); lastUsed[id] = brain.Has(slot); }
                    pressed[(id, slot)] = brain.Used[slot];
                }
                if (doing != "" && doing != before) { Add(used, doing); lastUsed[id] = doing; story.Add($"{ticks / 60f:0.0} P{id} {doing} (away {brain.FoeAway:0}, fear {brain.Fear:0.0}, sizes {brain.Me.Size:0.0} {brain.Foe.Size:0.0})"); }
                lastDoing[id] = doing;
                if (doing != "") { still.Remove(id); continue; }
                total++;
                still.TryGetValue(id, out int for_);
                if (brain.Me.Ground && brain.Me.Speed.magnitude < 3f) still[id] = for_ + 1;
                else { if (for_ > 6) stands.Add(for_ / 60f); still[id] = 0; }
                if (for_ == 180) BotLab.Say($"IDLE round {played + 1} P{id} {brain.Persona.Name} for 3 s at {brain.Me.At} up {brain.Me.Up}, level {GameSession.CurrentLevel()}, tick {ticks}, {BotMatch.Brains.Count(b => b.Player.IsAlive)} alive, doing '{brain.Doing}', foe {(brain.HasFoe ? $"{(brain.Foe.At - brain.Me.At).magnitude:0} away" : "none")}, want {brain.Want:0}+-{brain.Give:0}, fear {brain.Fear:0.0}, best {brain.Best:0.00}, move {brain.Move.Walk}/{brain.Move.StopAt}/{brain.Move.JumpAt}, frozen {GameTime.IsTimeStopped()}, over {GameSessionHandler.HasGameEnded()}");
                if (!brain.Me.Ground) air++;
                else if (brain.Me.Speed.magnitude > 3f) moving++;
                else standing++;
            }
            foreach (var death in Deaths.Now)
            {
                killed++;
                Brain? killer = BotMatch.Brains.FirstOrDefault(b => b.Player.Id == death.killer);
                Brain? victim = BotMatch.Brains.FirstOrDefault(b => b.Player.Id == death.victim);
                string cause = death.cause.ToString();
                if (death.by != "") cause += " " + death.by;
                Add(causes, cause + (death.killer == death.victim ? " (own)" : killer == null ? " (nobody)" : ""));
                if (death.killer == death.victim) suicides++;
                if (killer == null) falls++;
                story.Add($"{ticks / 60f:0.0} P{death.victim} DIED {cause} by {(killer == null ? "nobody" : "P" + death.killer)} while '{victim?.Me.Doing}' at {victim?.Me.At} doomed {victim?.Doomed} fear {victim?.Fear:0.0} near: {Near(victim)} LEFT {(LetsGo.Why.TryGetValue(death.victim, out string why) ? why : "")}{(LetsGo.Last.TryGetValue(death.victim, out var left) && left != null && !left.IsDestroyed ? " NOW at " + Eyes.V(left.rr.position) : "")}");
                if (cause.Contains("Squished") && victim != null) Pressed(death.victim);
                if (cause.Contains("Accident") && killer == null && victim != null && LeapOf(death.victim, Eyes.Now) is { Length: > 0 } leap) story.Add("   " + leap);
                if (killer != null && killer != victim) Add(kills, lastUsed.TryGetValue(killer.Player.Id, out string with) ? with : "nothing");
                if (killer == victim && victim != null) story.Add("          last shot: " + victim.LastShot);
                if (killer == victim && victim != null && owns++ < 9)
                    for (int ago = 12; ago >= 0; ago--)
                    {
                        View then = Eyes.Ago(ago);
                        string line = $"          -{ago}:";
                        for (int b = 0; b < then.Bodies.Count; b++) if (then.Bodies[b].Player == victim.Player.Id) line += $" me {then.Bodies[b].At} aim {then.Bodies[b].Aim} own room {OwnRoom(then, then.Bodies[b])} {then.Bodies[b].Doing}{(then.Bodies[b].Ground ? " ground" : "")}, mouse {victim.Hands.Mouse}";
                        for (int i = 0; i < then.Threats.Count; i++)
                            if (then.Threats[i].Owner == victim.Player.Id && then.Threats[i].Kind == Danger.Ball)
                            {
                                then.NearestBlock(then.Threats[i].At, out float room);
                                line += $" | {then.Threats[i].What} {then.Threats[i].At} v {then.Threats[i].Speed} room {room:0.0}";
                            }
                        story.Add(line);
                    }
                if (BotLab.Order("trail", "") is var kind && kind != "" && cause.Contains(kind) && trails++ < 60 && trail.TryGetValue(death.victim, out var last)) story.AddRange(last.Select(l => "        " + l));
            }
            Deaths.Now.Clear();
        }

        /// <summary>The last two thirds of a second before a platform squashed somebody, the way bots saw it.</summary>
        private void Pressed(int id)
        {
            BotLab.Say($"PRESSED round {played + 1} level {GameSession.CurrentLevel()} tick {ticks} P{id}");
            for (int ago = 45; ago >= 0; ago -= 5)
            {
                View then = Eyes.Ago(ago);
                foreach (Body body in then.Bodies)
                {
                    if (body.Player != id || body.Clone) continue;
                    string line = $"   -{ago}: at {body.At} v {body.Speed} {body.Doing}{(body.Ground ? " ground" : " air")} size {body.Size:0.0}";
                    for (int i = 0; i < then.Blocks.Count; i++)
                        if (then.Blocks[i].Distance(body.At) is var d && (d < 5f || then.Blocks[i].Id == body.BlockId))
                            line += $" | {(then.Blocks[i].Id == body.BlockId ? "ON " : "")}{d:0.0} n {then.Blocks[i].Normal(body.At)} v {then.Blocks[i].Speed} mid {then.Blocks[i].Middle} half {then.Blocks[i].Half} r {then.Blocks[i].Round:0.0}{(then.Blocks[i].Boulder ? " boulder" : "")}";
                    BotLab.Say(line);
                }
            }
        }

        private static string OwnRoom(View view, Body body)
        {
            var near = new List<string>();
            for (int i = 0; i < view.Blocks.Count; i++) if (view.Blocks[i].Distance(body.At) is var d && d < 6f) near.Add($"{d:0.0}@{view.Blocks[i].Normal(body.At)}{(view.Blocks[i].Id == body.BlockId ? "*" : "")}");
            return string.Join(",", near);
        }

        private static string Near(Brain? victim)
        {
            if (victim == null) return "";
            var close = new List<string>();
            for (int ago = 0; ago < 12 && close.Count == 0; ago += 3)
                foreach (Threat t in Eyes.Ago(ago).Threats)
                {
                    float away = (t.Kind == Danger.Line ? Guess.ToLine(victim.Me.At, t.At, t.To) : (t.At - victim.Me.At).magnitude) - t.Size;
                    if (away < 4f) close.Add($"{t.What}({t.Owner}) {away:0.0}");
                }
            return close.Count == 0 ? "nothing seen" : string.Join(" ", close);
        }

        private void RoundOver()
        {
            played++;
            lives += bots;
            seconds += ticks / 60f;
            Brain? winner = BotMatch.Brains.FirstOrDefault(b => b.Player.IsAlive);
            bool dummyLeft = PlayerHandler.Get().PlayerList().Any(p => BotMatch.Of(p) == null && p.IsAlive);
            if (dummyLeft && winner != null) { Add(wins, "nobody in time"); draws++; }
            else if (dummyLeft) Add(wins, "the one who stood still");
            else if (winner == null || ticks > 6000) draws++;
            else { Add(wins, winner.Persona.Name); Add(wins, winner.Level.Name); }
            if (BotLab.Order("story", "") != "")
            {
                BotLab.Say($"-- round {played}, level {GameSession.CurrentLevel()}{(Constants.isSpaceLevel ? " SPACE" : "")}, {ticks / 60f:0} s, " + string.Join("; ", BotMatch.Brains.Select(b => $"P{b.Player.Id} {b.Persona.Name}: {string.Join("/", b.Player.Abilities.Select(a => a.name))}")));
                foreach (string line in story) BotLab.Say("   " + line);
            }
            // One line per round that a script can count: who won, what everybody had, and what the kill feed said.
            Extras.Feed.Tick();
            BotLab.Say($"DUEL {(Brain.OnlyOne == 0 || winner == null || dummyLeft || ticks > 6000 ? "" : winner.Player.Id == Brain.OnlyOne ? "SHARP " : "DULL ")}{GameSession.CurrentLevel()} {(Constants.isSpaceLevel ? 1 : 0)} {ticks} {(winner == null || dummyLeft || ticks > 6000 ? 0 : winner.Player.Id)} | {string.Join(" | ", BotMatch.Brains.Select(b => string.Join(",", b.Player.AbilityIcons.Select(i => SteamManager.instance.abilityIcons.sprites.First(s => s.sprite == i).name)) + ":" + string.Join(",", b.Used)))} | {string.Join("; ", Extras.Feed.Told.Skip(toldBefore))}{(BotLab.Order("parts", "") != "" ? " | PARTS " + Worn.Told : "")} | AGAIN {string.Join(",", BotMatch.Brains.Select(b => b.Presses))}");
            if (BotLab.Order("guess", "") != "" && played % 5 == 0) GuessLab.Tell();
            toldBefore = Extras.Feed.Told.Count;
            Time.captureDeltaTime = 0f;
            if (played >= wanted) { running = false; enabled = false; BotLab.Finish(); return; }
            idle.Clear();
            NewMatch();
        }

        internal static void Report()
        {
            string Table(Dictionary<string, int> d) => string.Join(", ", d.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value}"));
            BotLab.Say($"rounds {played}, average {seconds / Mathf.Max(1, played):0} s, draws {draws}");
            BotLab.Say($"deaths {killed} in {lives} lives, own fault {suicides}, nobody's kill {falls}");
            BotLab.Say($"time as a slime: standing {standing / total:P0}, walking {moving / total:P0}, in the air {air / total:P0}");
            stands.Sort();
            if (stands.Count > 4) BotLab.Say($"stood still {stands.Count} times: half under {stands[stands.Count / 2]:0.0} s, nine in ten under {stands[stands.Count * 9 / 10]:0.0} s, longest {stands[stands.Count - 1]:0.0} s");
            BotLab.Say("causes: " + Table(causes));
            BotLab.Say("used: " + Table(used));
            BotLab.Say($"after a win: {wonTicks / 60f / Mathf.Max(1, played):0.0} s and {wonHops / (float)Mathf.Max(1, played):0.0} hops per round, {Deaths.After} winners died cheering; cheering during the fight: {wrongCheer} of {fingerTicks} ticks");
            BotLab.Say($"jumps {leapsAll}, sure of landing {leapsKnown}");
            float minutes = fingerTicks / 3600f;
            BotLab.Say($"fingers per bot and second: direction keys {holds.Count / 60f / minutes:0.00}, left-right swaps {swaps / 60f / minutes:0.00}, jumps {hops / 60f / minutes:0.00}; standing still {100f * stood / Mathf.Max(1, fingerTicks):0}%");
            holds.Sort();
            if (holds.Count > 9) BotLab.Say($"a key stays down for {string.Join(" / ", new[] { 0.1f, 0.25f, 0.5f, 0.75f, 0.9f }.Select(q => (holds[(int)(q * (holds.Count - 1))] / 60f).ToString("0.00")))} s (10/25/50/75/90 percent); under 0.1 s: {100f * holds.Count(h => h < 6) / holds.Count:0}%, bursts of 4 swaps in a second: {bursts}");
            BotLab.Say("held: " + Table(held));
            BotLab.Say("last used before a kill: " + Table(kills));
            BotLab.Say("wins: " + Table(wins));
            BotLab.Say($"landings: {landRight} as expected, {landFalse} only in its head, {landMissed} not expected");
            foreach (string line in landings) BotLab.Say(line);
            for (int k = 0; k < 6; k++) if (missCount[k] > 0) BotLab.Say($"legs {lengths[k / 2]} ticks from {(k % 2 == 0 ? "ground" : "air")}: average miss {missSum[k] / missCount[k]:0.000}, worst {missWorst[k]:0.0}, {missCount[k]} times");
            BotLab.Say("flight miss: " + string.Join(", ", flights.OrderBy(f => f.Key).Select(f => $"{f.Key}: {f.Value.sum / f.Value.n:0.0} ({f.Value.n})")));
            foreach (string line in flightLog) BotLab.Say("  F " + line);
            foreach (string line in bad) BotLab.Say("  " + line);
            if (frames.Count > 0)
            {
                frames.Sort();
                float mean = frames.Sum() / frames.Count;
                BotLab.Say($"FRAMES {frames.Count} at {Screen.width}x{Screen.height}: average {mean:0.0} ms = {1000f / mean:0} per second, middle {frames[frames.Count / 2]:0.0}, slowest 1 % from {frames[frames.Count * 99 / 100]:0.0} ms, slowest {frames[frames.Count - 1]:0} ms, over 20 ms {100f * frames.Count(f => f > 20f) / frames.Count:0.00} %, picture size {GameImprovements.Looks.Lens.Size}");
            }
            BotLab.Say($"slow ticks of {BotMatch.Ticks}: over 2 ms {slow[0]}, 4 ms {slow[1]}, 8 ms {slow[2]}, 12 ms {slow[3]}, 16 ms {slow[4]}");
            foreach (string line in slowest.Take(40)) BotLab.Say("SLOW " + line);
            BotLab.Say($"bots alone {BotMatch.Cost.Elapsed.TotalMilliseconds / Mathf.Max(1, BotMatch.Ticks):0.00} ms per tick, worst {BotMatch.Worst:0.0}");
            BotLab.Say($"tick cost {thinking.Elapsed.TotalMilliseconds / Mathf.Max(1, pushed):0.00} ms per tick (game and bots)");
        }

        private static void Add(Dictionary<string, int> d, string key) { d.TryGetValue(key, out int n); d[key] = n + 1; }
    }
}
