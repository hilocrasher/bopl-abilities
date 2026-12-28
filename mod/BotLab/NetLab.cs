using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AbilityWorkshop.Online;
using AbilityWorkshop.Shop;
using GameImprovements.Bots;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace GameImprovements.BotLab
{
    /// <summary>
    /// Two copies of the game play an online match against each other over <see cref="PretendSteam"/>, with a bot at each
    /// keyboard. After every single tick both compare the whole state of the match.
    /// </summary>
    internal sealed class NetLab : MonoBehaviour
    {
        private static int round, tick, compared, apart, resets, givenUp, partRounds, menus, left, swaps, apartTicks;
        private static bool apartNow, told;
        private static readonly Dictionary<(int, int), ulong> mine = new Dictionary<(int, int), ulong>(), theirs = new Dictionary<(int, int), ulong>();
        private static readonly Dictionary<int, string> trail = new Dictionary<int, string>();
        private static readonly HashSet<string> usedAbilities = new HashSet<string>(), usedParts = new HashSet<string>();
        private static Brain? brain;
        private static bool mash;
        private static int longest = 60 * 75;
        private static byte stick;
        private static readonly bool[] held = new bool[9];
        private static bool Host => PretendSteam.Host;

        private int looking;
        private float sayAt, wait = 2.5f, limit, speed, sceneSince, pressAt, started, worstStop, lastTickAt;
        private int wanted, lastTick;
        private bool met, chosen, prepared, leaving, saidDone, heardDone;
        private string scene = "";

        internal static void Install(Harmony harmony, int run)
        {
            PretendSteam.Lag = int.Parse(BotLab.Order("lag", "40")); PretendSteam.Jitter = int.Parse(BotLab.Order("jitter", "15")); PretendSteam.LossPercent = int.Parse(BotLab.Order("loss", "3"));
            mash = BotLab.Order("mash", "") != "";
            longest = int.Parse(BotLab.Order("ticks", "4500"));
            PretendSteam.Install(harmony, run);
            foreach (Type type in new[] { typeof(AfterTick), typeof(Fingers), typeof(NoKeyboard), typeof(NewRound) }) harmony.PatchAll(type);
            Diary.Install(harmony);
        }

        private void Start()
        {
            if (BotLab.Order("nightnet", "") != "") gameObject.AddComponent<NightNet>().Host = Host;
            if (BotLab.Order("takesets", "") != "") gameObject.AddComponent<RowNet>();
            wanted = int.Parse(BotLab.Order("rounds", "20")); speed = float.Parse(BotLab.Order("speed", "3")); limit = float.Parse(BotLab.Order("limit", "100"));
            Random.InitState(Environment.TickCount * (Host ? 3 : 7));
            second = Host ? BotLab.Order("couch", "") : "";
            started = Time.unscaledTime;
            // "other=900x900x40": the second game has another window and frame rate, like another computer.
            int[] other = Host ? new int[0] : BotLab.Order("other", "").Split('x').Where(o => o != "").Select(int.Parse).ToArray();
            if (other.Length < 3) return;
            Screen.SetResolution(other[0], other[1], FullScreenMode.Windowed);
            rate = other[2];
            BotLab.Say($"I am the other computer: {string.Join("x", other)}, bots {Core.Options.Bots}, mouse {Core.Options.Mouse}, graphics {Core.Options.Graphics}, replay {Core.Options.Again}, corners {Core.Options.Corners}");
        }

        private static int rate;
        private bool pictured;
        private float shotAt;

        // ---- a second person at this computer ("couch=pad" or "couch=mouse")

        private static string second = "";
        private static Gamepad? pad;
        private static int pausedAt = int.MaxValue, apartLater, stopped;
        private static int couchStep, couchSwaps, listTries, listLeaks;
        private static readonly bool[] thumbs = new bool[5];
        private static Vector2 lean;
        private static float letGoAt;
        private static bool closing, scored;

        /// <summary>What the made-up controller does in a round: walk, jump and use everything.</summary>
        private static void Thumbs()
        {
            if (pad == null) return;
            for (int i = 0; i < thumbs.Length; i++) if (Random.value < (thumbs[i] ? 0.12f : 0.04f)) thumbs[i] = !thumbs[i];
            if (Random.value < 0.06f) lean = Random.insideUnitCircle.normalized * (Random.value < 0.2f ? 0f : 1f);
            var state = new GamepadState { leftStick = lean };
            if (thumbs[0]) state = state.WithButton(GamepadButton.South);
            if (thumbs[1]) state = state.WithButton(GamepadButton.West);
            if (thumbs[2]) state = state.WithButton(GamepadButton.North);
            if (thumbs[3]) state = state.WithButton(GamepadButton.East);
            if (thumbs[4]) state = state.WithButton(GamepadButton.RightShoulder);
            InputSystem.QueueStateEvent(pad, state);
        }

        private static void Photo(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, name + ".png"));

        /// <summary>The second person's way through the lobby. True once they're ready.</summary>
        private bool Second(float now)
        {
            if (!(CouchSeat.Current is { } seat)) { BotLab.Say("COUCH there is no second seat"); pressAt = now + 1f; return false; }
            CharacterSelectBox box = seat.Box;
            if (letGoAt > 0f && pad != null) { InputSystem.QueueStateEvent(pad, new GamepadState()); letGoAt = 0f; pressAt = now + 0.15f; return false; }
            if (couchStep == 0) { couchStep = 1; if (menus == 1) Photo("couch-1-free"); pressAt = now + (menus == 1 ? 1.5f : 0.1f); return false; }
            if (couchStep == 1 && !seat.Taken)
            {
                if (!box.gameObject.activeSelf) BotLab.Say($"COUCH the seat is hidden: mine {Guests.Mine}, room {Guests.Room}");
                if (second == "mouse")
                {
                    // A real click: whatever lies on top at that point gets it.
                    var click = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(box.GetComponentInParent<Canvas>().rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : box.GetComponentInParent<Canvas>().rootCanvas.worldCamera, box.joinBorder.position) };
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(click, hits);
                    GameObject? got = hits.Count == 0 ? null : ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, click, ExecuteEvents.pointerClickHandler);
                    BotLab.Say($"COUCH clicked at {click.position}: {(hits.Count == 0 ? "nothing there" : hits[0].gameObject.name)}, taken by {(got == null ? "nobody" : got.name)}, seated {seat.Taken}");
                }
                else { pad ??= InputSystem.AddDevice<Gamepad>(); InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South)); letGoAt = now; }
                pressAt = now + 0.15f;
                return false;
            }
            if (couchStep == 1)
            {
                couchStep = 2;
                BotLab.Say($"COUCH sat down in menu {menus}: {box.menuState}, controller {box.currentGamePad?.name ?? "none"}, mouse {box.UseskeyboardMouse}, team {box.playerInit.team}, color {box.playerInit.color}, abilities {box.playerInit.ability0} {box.playerInit.ability1} {box.playerInit.ability2}");
                pressAt = now + 1f;
                return false;
            }
            if (couchStep == 2)
            {
                couchStep = 3;
                if (menus == 1) Photo("couch-2-picking");
                int[] pick = Kit();
                for (int i = 0; i < 3; i++) box.selectables[2 + i].Select(pick[i]);
                if (Random.value < 0.5f) box.selectables[0].Select(seat.Owner.selectables.OfType<SelectColor>().First().selectedIndex); // the owner's color, on purpose
                if (BotLab.Order("coop", "") != "") box.selectables[1].Select(0);
                Shop(pick.Select(p => SteamManager.instance.abilityIcons.sprites[p].name), 1);
                CharacterSelectHandler_online.TryStartGame(false); // mustn't work yet
                BotLab.Say($"COUCH picking: may start {CharacterSelectHandler_online.startButtonAvailable}");
                pressAt = now + 0.8f;
                return false;
            }
            if (couchStep == 3)
            {
                couchStep = 4;
                box.OnEnterReady();
                BotLab.Say($"COUCH ready: color {box.playerInit.color}, the owner's {seat.Owner.playerInit.color}, guests {string.Join(";", Guests.All.Select(g => g.Name + " " + g.Ready + " " + g.Color))}");
                pressAt = now + 1f;
                return false;
            }
            if (couchStep == 4) { couchStep = 5; if (menus == 1) Photo("couch-3-ready"); pressAt = now + 0.4f; }
            return true;
        }

        private static int fingerTries, fingerStep, fingersOk, fingersTried;
        private static string before = "";

        /// <summary>The list between rounds with real buttons: up opens it, right takes the next ability, A closes it.</summary>
        private bool ByHand(CharacterStatsList list, float now)
        {
            if (pad == null || BotLab.Order("byhand", "") == "" || !(Couch.Player is { } person) || fingerStep > 6) return true;
            string Kit3() => string.Join(", ", person.Abilities.Select(a => a.name));
            void Press(GamepadState state) => InputSystem.QueueStateEvent(pad, state);
            pressAt = now + 0.35f;
            switch (fingerStep++)
            {
                case 0: before = Kit3(); Press(new GamepadState()); fingerTries = 0; pressAt = now + 0.3f; break;
                case 1: Press(new GamepadState(GamepadButton.DpadUp)); pressAt = now + 0.15f; break;
                case 2:
                    // The game takes no buttons at first, so press again until it does.
                    Press(new GamepadState());
                    pressAt = now + 0.15f;
                    if (!person.HasAbilitySelectOpenend && ++fingerTries < 25) fingerStep = 1; else pressAt = now + 0.8f;
                    break;
                case 3:
                    BotLab.Say($"COUCH up pressed: open {person.HasAbilitySelectOpenend}");
                    Photo($"couch-list-{round}");
                    int was = round;
                    list.OnClick_NextLevel();
                    if (round != was || (bool)AccessTools.Field(typeof(CharacterStatsList), "isLoading").GetValue(list)) BotLab.Say("COUCH the round started over an open list");
                    Press(new GamepadState(GamepadButton.DpadRight));
                    break;
                case 4: Press(new GamepadState()); break;
                case 5: Press(new GamepadState(GamepadButton.South)); break;
                case 6:
                    Press(new GamepadState());
                    fingersTried++;
                    if (Kit3() != before) fingersOk++;
                    BotLab.Say($"COUCH by hand: {before} -> {Kit3()}");
                    pressAt = now + 1.5f;
                    break;
            }
            return false;
        }

        /// <summary>Between rounds: sometimes other abilities, and sometimes an open list that has to hold up the next round.</summary>
        private bool Between(CharacterStatsList list, float now)
        {
            if (!(Couch.Player is { } person)) return true;
            if (pad != null && person.HasAbilitySelectOpenend && BotLab.Order("byhand", "") == "")
            {
                // The stick was up when the score came, which opens the list. Whoever holds the controller closes it again.
                closing = !closing;
                InputSystem.QueueStateEvent(pad, closing ? new GamepadState(GamepadButton.South) : new GamepadState());
                if (closing) BotLab.Say("COUCH closes the list");
                pressAt = now + 0.2f;
                return false;
            }
            if (couchStep == 0)
            {
                couchStep = 1;
                if (!person.WonThisRound && BotLab.Order("byhand", "") == "" && Random.value < 0.6f)
                {
                    NamedSpriteList icons = SteamManager.instance.abilityIcons;
                    int slot = Random.Range(0, 3), pick = Kit().First(k => person.Abilities.All(a => a.name != icons.sprites[k].name));
                    person.Abilities[slot] = icons.sprites[pick].associatedGameObject;
                    person.AbilityIcons[slot] = icons.sprites[pick].sprite;
                    couchSwaps++;
                }
                Shop(person.Abilities.Select(a => a.name), 1);
                bool Loading() => (bool)AccessTools.Field(typeof(CharacterStatsList), "isLoading").GetValue(list);
                if (!Loading() && Random.value < 0.4f)
                {
                    listTries++;
                    person.HasAbilitySelectOpenend = true;
                    int before = round;
                    list.OnClick_NextLevel();
                    if (Loading() || round != before) { listLeaks++; BotLab.Say("COUCH the round started over an open list"); }
                    person.HasAbilitySelectOpenend = false;
                }
            }
            return true;
        }

        // ---- the match itself

        [HarmonyPatch(typeof(GameSessionHandler), nameof(GameSessionHandler.Init))]
        private static class NewRound
        {
            private static void Prefix()
            {
                if (!GameLobby.isOnlineGame) return;
                round++; tick = 0; scored = false; pausedAt = int.MaxValue; apartNow = false; mine.Clear(); trail.Clear();
                foreach (var old in theirs.Keys.Where(k => k.Item1 < round).ToList()) theirs.Remove(old);
                Player? me = PlayerHandler.Get().PlayerList().FirstOrDefault(p => p.IsLocalPlayer);
                brain = me == null || mash || Random.value < 0.15f ? null : new Brain(me, Level.All[Random.Range(0, 3)], Persona.All[Random.Range(0, Persona.All.Length)]);
                Eyes.Forget(); Roads.Forget();
                brain?.NewRound();
            }

            private static void Postfix()
            {
                if (!GameLobby.isOnlineGame) return;
                var choices = PlayerHandler.Get().PlayerList().Select(p => AbilityWorkshop.Play.Round.Choices(p).ToList()).ToList();
                foreach (Player player in PlayerHandler.Get().PlayerList()) usedAbilities.UnionWith(player.Abilities.Select(a => a.name));
                if (choices.Any(c => c.Any(b => b.Parts.Any()))) partRounds++;
                foreach (Build build in choices.SelectMany(c => c)) usedParts.UnionWith(build.Parts.Select(p => p.ToString()));
                Watchdog.Doing = $"online round {round} level {GameSession.CurrentLevel()}";
                BotLab.Say($"round {round} level {GameSession.CurrentLevel()}: " + string.Join(" vs ", PlayerHandler.Get().PlayerList().OrderBy(p => p.Id).Select((p, i) => string.Join(", ", p.Abilities.Select(a => a.name + string.Concat(AbilityWorkshop.Play.Round.Choices(p).Where(b => b.Ability == a.name).SelectMany(b => b.Parts).Select(x => "+" + x)))))));
            }
        }

        /// <summary>The local buttons are asked for once for every tick, as with a real keyboard.</summary>
        [HarmonyPatch(typeof(Host), nameof(global::Host.CurrentInputAsPacket))]
        private static class Fingers
        {
            private static void Prefix(int hostPlayerId)
            {
                Player player = PlayerHandler.Get().GetPlayer(hostPlayerId);
                if (player == null || Couch.Is(player) && second != "mouse") return; // they really hold a controller
                if (GameSession.inMenus || GameSessionHandler.HasGameEnded()) { player.ForceSetInputProfile(false, false, false, false, false, false, 0, false, false, false, false); return; }
                try
                {
                    if (brain != null && !Couch.Is(player)) { Eyes.Look(); brain.Tick(); return; }
                }
                catch (Exception e) { BotLab.Say("bot stumbled " + e); brain = null; }
                for (int i = 0; i < held.Length; i++) if (Random.value < (held[i] ? 0.09f : i < 4 ? 0.03f : 0.05f)) held[i] = !held[i];
                if (Random.value < 0.1f) stick = (byte)Random.Range(0, 256);
                player.UsesKeyboardAndMouse = true;
                player.ForceSetInputProfile(false, false, held[0], held[1], held[2], held[3], stick, held[4], held[5], held[6], held[7]);
            }
        }

        [HarmonyPatch(typeof(InputUpdater), "Update")]
        private static class NoKeyboard { private static bool Prefix(Player ___linkedPlayer) => !GameLobby.isOnlineGame || Couch.Is(___linkedPlayer) && second != "mouse"; }

        private static readonly PropertyInfo Died = AccessTools.Property(typeof(Player), nameof(Player.TimestampWhenKilled));
        private static readonly FieldInfo Dice = AccessTools.Field(typeof(Updater), "random");

        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
        private static class AfterTick
        {
            private static void Postfix()
            {
                if (!GameLobby.isOnlineGame || GameSession.inMenus) return;
                Watchdog.Tick = ++tick;
                if (GameSessionHandler.GameIsPaused && tick < pausedAt) pausedAt = tick;
                if (BotLab.Order("stop", "") != "" && tick % 700 == 300 && !GameSessionHandler.HasGameEnded())
                {
                    // Player 1 or 2 stops the time, in the same tick on both computers. The second person stands still then.
                    var cast = SteamManager.instance.abilityIcons.sprites[SteamManager.instance.abilityIcons.IndexOf("Time stop")].associatedGameObject.GetComponent<CastSpell>();
                    var spell = (GameObject)AccessTools.Field(typeof(CastSpell), "spell").GetValue(cast);
                    FixTransform.InstantiateFixed(spell, Vec2.zero).GetComponent<TimeStop>().SetPlayerId(1 + round % 2);
                }
                if (GameTime.IsTimeStopped() && !GameSessionHandler.GameIsPaused) stopped++;
                ulong all = ((Unity.Mathematics.Random)Dice.GetValue(null)).state;
                var lines = new List<string>();
                foreach (FixTransform thing in FindObjectsOfType<FixTransform>())
                {
                    if (thing.IsDestroyed) continue;
                    ulong one = 14695981039346656037UL;
                    foreach (char c in thing.name) one = (one ^ c) * 1099511628211UL;
                    foreach (long raw in new[] { thing.position.x.m_rawValue, thing.position.y.m_rawValue, thing.rotation.m_rawValue, thing.Scale.m_rawValue }) one = (one ^ (ulong)raw) * 1099511628211UL;
                    all += one;
                    if (tick % 3 == 0 || apart < 6) lines.Add($"{thing.name} {(float)thing.position.x:0.####} {(float)thing.position.y:0.####} r{(float)thing.rotation:0.###} s{(float)thing.Scale:0.###}");
                }
                foreach (Player player in PlayerHandler.Get().PlayerList())
                {
                    // Outside a round this is left over from the last one, where everybody counts on for a while of their own.
                    bool alive = !GameSessionHandler.HasGameEnded() && player.IsAlive;
                    ulong one = (ulong)player.Id * 31UL + (alive ? 7UL : 3UL) + (ulong)player.Kills * 1009UL + (ulong)player.GamesWon * 65537UL + (ulong)player.Position.x.m_rawValue * 5UL + (ulong)player.Scale.m_rawValue * 11UL;
                    // Mixed for each player, or two players with swapped wins would look the same.
                    all += (one ^ (one >> 29)) * (1099511628211UL + 2UL * (ulong)player.Id);
                    lines.Add($"player {player.Id} alive {alive} kills {player.Kills} won {player.GamesWon} scale {(float)player.Scale:0.###}");
                }
                Bots();
                lines.Sort(StringComparer.Ordinal);
                trail[tick] = string.Join("\n", lines); trail.Remove(tick - 420);
                mine[(round, tick)] = all;
                var mail = new byte[16];
                BitConverter.GetBytes(round).CopyTo(mail, 0); BitConverter.GetBytes(tick).CopyTo(mail, 4); BitConverter.GetBytes(all).CopyTo(mail, 8);
                PretendSteam.SendState(mail);
                Compare(round, tick);
                // Nobody waits forever. Both copies do this in the same tick.
                if (tick == longest && !GameSessionHandler.HasGameEnded())
                {
                    givenUp++;
                    // The game lets the last one to die win, and these times are still from an older round.
                    foreach (Player player in PlayerHandler.Get().PlayerList()) Died.SetValue(player, (long)((player.Id + round) % 2));
                    GameSessionHandler.EndGameImmediately();
                }
            }
        }

        private static readonly Dictionary<int, bool> living = new Dictionary<int, bool>();
        private static int fell, died, botRounds, presses;

        /// <summary>What becomes of the bots: how they die, and whether they do anything at all.</summary>
        private static void Bots()
        {
            foreach (Player bot in PlayerHandler.Get().PlayerList().Where(Guests.Is))
            {
                if (tick == 1) { botRounds++; living[bot.Id] = true; }
                if (bot.AbilityButton_1_IsDown() || bot.AbilityButton_2_IsDown() || bot.AbilityButton_3_IsDown()) presses++;
                if (!living.TryGetValue(bot.Id, out bool was) || !was || bot.IsAlive) continue;
                living[bot.Id] = false; died++;
                if (bot.Position.y < SceneBounds.WaterHeight + (BoplFixedMath.Fix)3L) fell++;
            }
        }

        private static void Compare(int r, int t)
        {
            if (r != round || !mine.TryGetValue((r, t), out ulong a) || !theirs.TryGetValue((r, t), out ulong b)) return;
            mine.Remove((r, t)); theirs.Remove((r, t));
            compared++;
            // From the score screen on, the game itself doesn't keep anybody in step any more and doesn't check either.
            if (t >= pausedAt) { if (a != b) apartLater++; return; }
            if (a != b) apartTicks++;
            if (a == b || apartNow) return;
            apartNow = true; apart++;
            BotLab.Say($"APART in round {r} at tick {t}");
            for (int i = t - 2; i <= t + 1; i++) if (trail.TryGetValue(i, out string text)) File.WriteAllText(Path.Combine(BotLab.Folder, $"apart-{r}-{i}.txt"), text);
        }

        /// <summary>Who asked for the next round when. Only told if a match gets stuck.</summary>
        private static class Diary
        {
            private static readonly Queue<string> lines = new Queue<string>();
            internal static int Late;

            internal static void Install(Harmony harmony)
            {
                var note = new HarmonyMethod(typeof(Diary), nameof(Note)) { priority = Priority.First };
                foreach (MethodInfo one in new[] {
                    AccessTools.Method(typeof(SteamManager), nameof(SteamManager.HostNextLevel)), AccessTools.Method(typeof(SteamManager), nameof(SteamManager.ForceLoadNextLevel)),
                    AccessTools.Method(typeof(SteamManager), nameof(SteamManager.SendStartSuggest)), AccessTools.Method(typeof(CharacterStatsList), nameof(CharacterStatsList.OnNextLevelWasSuggested)),
                    AccessTools.Method(typeof(CharacterStatsList), nameof(CharacterStatsList.ForceNextLevelImmediately)), AccessTools.Method(typeof(GameSessionHandler), nameof(GameSessionHandler.LoadNextLevelScene)),
                    AccessTools.Method(typeof(GameSessionHandler), nameof(GameSessionHandler.Init)) }) harmony.Patch(one, note);
            }

            private static void Note(MethodBase __originalMethod)
            {
                Write(__originalMethod.Name);
                if (__originalMethod.Name == nameof(CharacterStatsList.OnNextLevelWasSuggested) && !GameSessionHandler.GameIsPaused) Late++;
            }

            internal static void Write(string what)
            {
                lines.Enqueue($"   {Time.unscaledTime:0.00} round {round} tick {tick}{(GameSessionHandler.GameIsPaused ? " (score)" : "")}: {what}");
                while (lines.Count > 40) lines.Dequeue();
            }

            internal static void Tell(string why) { BotLab.Say(why + "\n" + string.Join("\n", lines)); lines.Clear(); }
        }

        // ---- everything between two rounds

        private static readonly AccessTools.FieldRef<CharacterSelectHandler_online> Handler = AccessTools.StaticFieldRefAccess<CharacterSelectHandler_online>(AccessTools.Field(typeof(CharacterSelectHandler_online), "selfRef"));
        private static bool Scores => WinnerTriangleCanvas.instance != null && WinnerTriangleCanvas.instance.charStatsList.isActiveAndEnabled;
        private static readonly Type? Check = AccessTools.TypeByName("BoplAbilities.Online.SyncCheck"), Signs = AccessTools.TypeByName("BoplAbilities.Online.ModMatch");
        private static bool Alarm => Check != null && (bool)AccessTools.Property(Check, "Reported").GetValue(null);
        private static string Differences { get { object? signs = Signs == null ? null : AccessTools.Property(Signs, "Instance").GetValue(null); return signs == null ? "" : string.Join("; ", (IEnumerable<string>)AccessTools.Property(Signs, "Differences").GetValue(signs)); } }

        private void Update()
        {
            AudioListener.volume = 0f;
            global::Host.recordReplay = false;
            QualitySettings.vSyncCount = 0;
            if (rate > 0) Application.targetFrameRate = rate;
            while (PretendSteam.States.Count > 0)
            {
                byte[] mail = PretendSteam.States.Dequeue();
                int r = BitConverter.ToInt32(mail, 1), t = BitConverter.ToInt32(mail, 5);
                if (r < round) continue;
                theirs[(r, t)] = BitConverter.ToUInt64(mail, 9);
                Compare(r, t);
            }
            while (PretendSteam.Heard.Count > 0) Hear(PretendSteam.Heard.Dequeue());
            float now = Time.unscaledTime;
            if (now - started > limit || saidDone && heardDone) { End(); return; }
            if (!met) { if (now - started > wait && Time.frameCount % 10 == 0) PretendSteam.Say("hello"); return; }

            string here = GameSession.inMenus ? "menu" : Scores ? "scores" : "round";
            if (here != scene) { if (scene == "menu") BotLab.Say($"the menu took {now - sceneSince:0.0} s"); scene = here; sceneSince = now; chosen = prepared = false; couchStep = fingerStep = 0; pressAt = now + Random.Range(0.2f, 1.2f); lastTick = -1; }
            if (here == "round")
            {
                if (Time.timeScale > 0f) Time.timeScale = speed;
                Thumbs();
                if (GameSessionHandler.HasGameEnded()) scored = true; // the way to the next round is no stop
                if (tick != lastTick) { lastTick = tick; lastTickAt = now; } else if (tick > 0 && !scored && !GameSessionHandler.HasGameEnded()) worstStop = Mathf.Max(worstStop, now - lastTickAt);
                if (Alarm && !told) { told = true; BotLab.Say($"the sign says out of sync, round {round} tick {tick}"); }
                if (leaving && tick > 200) { leaving = false; left++; BotLab.Say($"I leave in round {round}"); PretendSteam.Say("left"); GameSessionHandler.LeaveGame(true); PretendSteam.Leave(); pressAt = now + 4f; StartCoroutine(Again(4f)); }
                return;
            }
            if (pad != null && letGoAt == 0f) InputSystem.QueueStateEvent(pad, new GamepadState());
            Time.timeScale = Mathf.Min(speed, 3f);
            if (!PretendSteam.Together) return;
            if (here == "scores" && now - sceneSince > 12f && now > sayAt)
            {
                sayAt = now + 60f;
                SteamConnection other = SteamManager.instance.connectedPlayers.FirstOrDefault();
                Diary.Tell($"stuck on the score screen for {now - sceneSince:0} s in round {round}: loading {AccessTools.Field(typeof(CharacterStatsList), "isLoading").GetValue(null)}, paused {GameSessionHandler.GameIsPaused}, the other ready {other?.lobby_isReady}, "
                    + $"open lists {string.Join(",", PlayerHandler.Get().PlayerList().Select(p => p.HasAbilitySelectOpenend))}, won {string.Join(",", PlayerHandler.Get().PlayerList().Select(p => p.WonThisRound))}, workshop {Workshop()}");
            }
            if (here == "menu") Menu(now); else ScoresShown(now);
        }

        private System.Collections.IEnumerator Again(float after)
        {
            yield return new WaitForSecondsRealtime(after);
            PretendSteam.Join(); PretendSteam.TellAgain();
            GameLobby.isOnlineGame = true;
            BotLab.Say("back in the lobby");
            SceneManager.LoadScene("ChSelect_online");
            scene = "";
        }

        private void Hear(string what)
        {
            if (what == "hello" && !met)
            {
                met = true;
                PretendSteam.Say("hello");
                PretendSteam.Join(); PretendSteam.TellAgain();
                GameLobby.isOnlineGame = true;
                SceneManager.LoadScene("ChSelect_online");
            }
            if (what == "done") heardDone = true;
            if (what == "left")
            {
                // What Steam tells everyone when somebody goes.
                SteamManager.instance.OnLobbyMemberDisconnectedCallback(SteamManager.instance.currentLobby, new Steamworks.Friend(PretendSteam.Other));
                BotLab.Say($"NET {(Online.Signal.Told.EndsWith("lost the connection") ? "ok" : "PROBLEM")}: told \"{Online.Signal.Told}\"");
                PretendSteam.Leave();
                StartCoroutine(Again(5f));
            }
        }

        private void Menu(float now)
        {
            CharacterSelectHandler_online handler = Handler();
            if (handler == null || now < pressAt) return;
            CharacterSelectBox box = handler.characterSelectBox;
            if (looking < 4 && BotLab.Order("look", "") != "")
            {
                // A picture of the ability list on the online screen, with a real player's steps.
                if (looking == 0) { if (box.menuState == CharSelectMenu.join) box.OnEnterSelect(); box.UseskeyboardMouse = true; pressAt = now + 1f; }
                if (looking == 1) { box.SetSelected(2); box.EnterAbilityGrid(); pressAt = now + 1.2f; }
                if (looking == 2)
                {
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BotLab.Folder, "online-list.png"));
                    BotLab.Say($"the ability list online shows {box.abilityGrid.GetComponentsInChildren<UnityEngine.UI.Image>(false).Length} pictures");
                    pressAt = now + 0.6f;
                }
                if (looking == 3) { box.CloseAbilityGrid(1); pressAt = now + 0.6f; }
                looking++;
                return;
            }
            int guests = int.Parse(BotLab.Order("guests", "0"));
            if (Host && guests > Guests.All.Count)
            {
                if (!Guests.Add()) { BotLab.Say($"no room for a bot yet: mine {Guests.Mine}, room {Guests.Room}, friends {SteamManager.instance.connectedPlayers.Count}"); pressAt = now + 0.5f; return; }
                Guest made = Guests.All.Last();
                made.Level = Random.Range(0, 3);
                if (BotLab.Order("coop", "") != "") made.Team = 1;
                BotLab.Say($"seated {made.Name}, level {made.Level}, team {made.Team}, color {made.Color}");
                pressAt = now + 0.2f;
                return;
            }
            if (guests > 0 && !pictured && Guests.All.Count == guests)
            {
                // Long enough for the boxes to slide in, on both computers.
                if (shotAt == 0f) { shotAt = now + 2.2f; }
                if (now < shotAt) return;
                pictured = true;
                ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, "bot-seats.png"));
                pressAt = now + 0.5f;
                return;
            }
            if (!chosen)
            {
                chosen = true; menus++;
                if (box.menuState == CharSelectMenu.join) box.OnEnterSelect();
                box.UseskeyboardMouse = true;
                box.selectables[0].Select(Host ? Random.Range(1, 4) : Random.Range(4, 8));
                box.selectables[1].Select(Host || BotLab.Order("coop", "") != "" ? 0 : 1);
                int[] pick = Kit();
                for (int i = 0; i < 3; i++) box.selectables[2 + i].Select(pick[i]);
                Shop(pick.Select(p => SteamManager.instance.abilityIcons.sprites[p].name));
                box.UpdatePlayerInit();
                box.OnEnterReady();
                pressAt = now + 0.6f;
                return;
            }
            if (second != "" && box.menuState != CharSelectMenu.select && !Second(now)) return;
            if (!Host && !pictured && Guests.All.Any(g => g.Person && g.Ready)) { pictured = true; Photo("couch-from-the-friend"); BotLab.Say("COUCH the friend sees " + string.Join(";", Guests.All.Select(g => g.Name + " " + g.Color + " " + g.Team))); pressAt = now + 0.3f; return; }
            if (now - sceneSince > 3f && now > sayAt)
            {
                sayAt = now + 1.5f;
                SteamConnection other = SteamManager.instance.connectedPlayers.FirstOrDefault();
                BotLab.Say($"stuck in the menu for {now - sceneSince:0} s: box {box.menuState}, start button {CharacterSelectHandler_online.startButtonAvailable}, the other ready {other?.lobby_isReady} team {other?.lobby_team} color {other?.lobby_color}, me team {box.playerInit.team} color {box.playerInit.color}, busy {Match.Doing}, other busy {Match.IsBusy(PretendSteam.Other)}, workshop {Workshop()}, without {string.Join(",", Match.Without)}");
            }
            if (box.menuState == CharSelectMenu.select) { chosen = false; pressAt = now + 0.3f; return; } // turned down, for example because of the color
            pressAt = now + 0.35f;
            if (!Host && BotLab.Order("couch", "") != "" && !Guests.All.Any(g => g.Person && g.Ready)) return; // three friends would wait for each other
            CharacterSelectHandler_online.TryStartGame(false);
        }

        private static int[] Kit()
        {
            NamedSpriteList all = SteamManager.instance.abilityIcons;
            string[] pool = BotLab.Order("pool", "").Replace('_', ' ').Split(',').Where(s => s != "").ToArray();
            return Enumerable.Range(1, all.sprites.Count - 1).Where(i => all.sprites[i].associatedGameObject != null && all.sprites[i].name != "Random" && all.sprites[i].name != "NullAbility" && (pool.Length == 0 || pool.Contains(all.sprites[i].name)))
                .OrderBy(i => (usedAbilities.Contains(all.sprites[i].name) ? 1f : 0f) + Random.value * 1.4f).Take(3).ToArray();
        }

        /// <summary>Buys and mounts parts the way the workshop's buttons do.</summary>
        private static void Shop(IEnumerable<string> abilities, int seat = 0)
        {
            if (BotLab.Order("parts", "1") == "0") return;
            Wallet wallet = Wallet.Of(seat);
            foreach (Build old in wallet.Active.ToList()) wallet.Use(new Build(old.Ability, Array.Empty<Part>()));
            foreach (string ability in abilities)
            {
                Part[] fits = Fits.For(ability).OrderBy(p => (usedParts.Contains(p.ToString()) ? 1f : 0f) + Random.value * 1.5f).Take(Random.Range(0, 3)).ToArray();
                foreach (Part part in fits) if (!wallet.Owns(part)) { wallet.Earn(20); wallet.Buy(part); }
                wallet.Use(new Build(ability, fits, Random.value < 0.3f ? "My " + ability : "", Random.Range(0, 4)));
            }
        }

        private static string Steam(string what, ulong who = 0) => who == 0 ? SteamManager.instance.currentLobby.GetData("abilityworkshop_" + what) : SteamManager.instance.currentLobby.GetMemberData(new Steamworks.Friend(who), "abilityworkshop_" + what);
        private static string Workshop()
        {
            object? Of(string name) => AccessTools.Field(typeof(Match), name)?.GetValue(null);
            var sharing = (Sharing)Of("sharing")!;
            return $"wish {Of("wish")}, doing {Match.Doing}, settled {sharing.Settled}, list {Steam("list")}, seen by them {Steam("seen", PretendSteam.Other)}, by me {Steam("seen", PretendSteam.Me)}, sum {Sharing.Sum(Steam("list"))}, busy {sharing.Busy.Count()}, all ready {sharing.AllReady}, frozen {AccessTools.Field(typeof(Sharing), "frozen").GetValue(sharing)}";
        }

        private void ScoresShown(float now)
        {
            if (now < pressAt || now - sceneSince < 0.4f) return;
            CharacterStatsList list = WinnerTriangleCanvas.instance.charStatsList;
            Player? me = PlayerHandler.Get().PlayerList().FirstOrDefault(p => p.IsLocalPlayer);
            if (me == null) return; // on the way back to the menu
            if (round >= wanted && !saidDone) { saidDone = true; PretendSteam.Say("done"); }
            if (saidDone) return;
            if (!prepared)
            {
                prepared = true;
                if (BotLab.Order("parts", "1") != "0") AbilityWorkshop.Screens.Pages.Tell(Doing.Busy);
                if (!me.WonThisRound && Random.value < 0.75f)
                {
                    swaps++;
                    NamedSpriteList icons = SteamManager.instance.abilityIcons;
                    int slot = Random.Range(BotLab.Order("stop", "") != "" ? 1 : 0, 3), pick = Kit().First(k => me.Abilities.All(a => a.name != icons.sprites[k].name));
                    me.Abilities[slot] = icons.sprites[pick].associatedGameObject;
                    me.AbilityIcons[slot] = icons.sprites[pick].sprite;
                }
                Shop(me.Abilities.Select(a => a.name));
                leaving = !Host && BotLab.Order("leave", "") != "" && round % int.Parse(BotLab.Order("leave", "5")) == 0;
                pressAt = now + Random.Range(0.1f, 1.1f);
                return;
            }
            if (!Host && BotLab.Order("byhand", "") != "" && now - sceneSince < 8f) return; // gives the second person time for their list
            if (!ByHand(list, now)) return;
            if (!Between(list, now)) return;
            AbilityWorkshop.Screens.Pages.Tell(Doing.Ready);
            NamedSpriteList all = SteamManager.instance.abilityIcons;
            SteamManager.instance.BroadcastAbilityChoiceUpdate(all.IndexOf(me.Abilities[0].name), all.IndexOf(me.Abilities[1].name), all.IndexOf(me.Abilities[2].name));
            pressAt = now + (!Host && BotLab.Order("hammer", "") != "" ? 0.05f : Random.Range(0.3f, 0.7f));
            if (Host && round % int.Parse(BotLab.Order("reset", "7")) == 0) { list.OnClick_AbilitySelect(); resets++; return; }
            list.OnClick_NextLevel();
        }

        private void End()
        {
            enabled = false;
            Time.timeScale = 1f;
            bool enough = round >= Mathf.Min(wanted, 3);
            BotLab.Say($"NET {(apart == 0 && enough && !told ? "ok" : "PROBLEM")}: {round} rounds, {compared} ticks compared, {apart} rounds came apart ({apartTicks} ticks), {apartLater} on the score screen, {stopped} with time stopped, sign {(told ? "ON" : "off")}, {partRounds} rounds with parts, {Diary.Late} late presses, {swaps} swaps, {menus} select screens, {left} times left, {givenUp} given up, longest stop {worstStop:0.00} s, lost {PretendSteam.Lost} of {PretendSteam.Sent}, now in {scene} for {Time.unscaledTime - sceneSince:0.0} s{(Differences == "" ? "" : ", the sign says: " + Differences)}");
            if (second != "") BotLab.Say($"GAME second player: {couchSwaps} swaps, {listTries} open lists, {listLeaks} of them didn't hold, {fingersOk} of {fingersTried} times picked by hand");
            if (botRounds > 0) BotLab.Say($"GAME bots: {botRounds} rounds, died {died}, of those {fell} in the water, {presses / botRounds} ticks of abilities a round, thinking {BotMatch.Cost.Elapsed.TotalMilliseconds / Mathf.Max(1, BotMatch.Ticks):0.00} ms a tick, late by {Wire.Late}");
            BotLab.Say($"abilities seen {usedAbilities.Count}: {string.Join(", ", usedAbilities.OrderBy(a => a))}");
            BotLab.Say($"parts seen {usedParts.Count}: {string.Join(", ", usedParts.OrderBy(a => a))}");
            BotLab.Finish();
        }
    }
}
