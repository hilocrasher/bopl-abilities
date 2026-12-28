using BoplFixedMath;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Mouse;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Pointer = GameImprovements.Mouse.Pointer;

namespace GameImprovements.BotLab
{
    /// <summary>Plays as a person with a mouse: holds the cursor on a spot, shoots, and measures how far the shot misses it.</summary>
    internal sealed class MouseLab : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<InputUpdater, Vector2> cursor = AccessTools.FieldRefAccess<InputUpdater, Vector2>("mousePos");
        private static readonly AccessTools.FieldRef<InputUpdater, Player.InputProfile> keys = AccessTools.FieldRefAccess<InputUpdater, Player.InputProfile>("inputProfile");
        private InputUpdater input = null!;
        private Player me = null!;
        private int photo;

        /// <summary>Only watches: somebody else moves the computer's mouse meanwhile.</summary>
        private IEnumerator Real()
        {
            foreach (Core.AimStyle style in new[] { Core.AimStyle.Cursor, Core.AimStyle.Stick })
            {
                Core.Options.Style.Value = style;
                Vector2 moved = default, least = default, most = default;
                var ways = new HashSet<byte>();
                int events = 0;
                for (float t = 0f, next = 0f; t < 11f; t += Time.unscaledDeltaTime)
                {
                    Vector2 d = UnityEngine.InputSystem.Mouse.current.delta.ReadValue(), at = Pointer.At - Eyes.V(me.Position);
                    if (d != Vector2.zero) events++;
                    moved += new Vector2(Mathf.Abs(d.x), Mathf.Abs(d.y));
                    least = Vector2.Min(least, at); most = Vector2.Max(most, at);
                    ways.Add(keys(input).joystickAngleByte);
                    if (t >= next) { next += 1f; BotLab.Say($"{style} {t:0.0} s: cursor {UnityEngine.InputSystem.Mouse.current.position.ReadValue()} aim {at} lock {Cursor.lockState} visible {Cursor.visible} focus {Application.isFocused} screen {Screen.width}x{Screen.height}"); }
                    yield return null;
                }
                BotLab.Say($"REAL {style}: {events} moves, {moved} pixels in all, aim went from {least} to {most}, {ways.Count} directions");
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BotLab.Folder, $"real-{style}.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
        }

        [System.Runtime.InteropServices.DllImport("user32")] private static extern void keybd_event(byte key, byte scan, uint what, UIntPtr extra);
        [System.Runtime.InteropServices.DllImport("user32")] private static extern IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32")] private static extern bool SetForegroundWindow(IntPtr window);

        /// <summary>Presses the key for the aim style again and again: alive, in the exit menu, and when out. Once inside Unity, once through Windows.</summary>
        private IEnumerator Switch()
        {
            var board = UnityEngine.InputSystem.Keyboard.current;
            string state = "alive";
            foreach (bool windows in BotLab.Order("only", "") == "windows" ? new[] { true } : new[] { false, true })
                for (int i = 0; i < 9; i++)
                {
                    if (i == 0) { state = "alive"; if (windows) BotLab.Say($"front: {SetForegroundWindow(GetActiveWindow())}"); }
                    if (i == 3) { state = "exit menu"; me.ignoreAllInputs = true; }
                    if (i == 6) { me.ignoreAllInputs = false; state = windows ? "out" : "alive, key is one of mine"; if (windows) Pointer.Slime!.GetComponent<PlayerCollision>().killPlayer(-1, false, true, CauseOfDeath.Accident); else me.CustomKeyBinding = new UnityEngine.InputSystem.InputControl[] { board[Core.Options.StyleKey] }; }
                    yield return new WaitForSecondsRealtime(0.4f);
                    Core.AimStyle before = Core.Options.Style.Value;
                    if (windows) keybd_event((byte)Core.Options.StyleKey.ToString()[0], 0x22, 0, UIntPtr.Zero); else InputSystem.QueueStateEvent(board, new KeyboardState(Core.Options.StyleKey));
                    yield return new WaitForSecondsRealtime(0.12f);
                    if (windows) keybd_event((byte)Core.Options.StyleKey.ToString()[0], 0x22, 2, UIntPtr.Zero); else InputSystem.QueueStateEvent(board, new KeyboardState());
                    yield return new WaitForSecondsRealtime(0.2f);
                    BotLab.Say($"SWITCH {(windows ? "windows" : "unity")} {state}: {before} -> {Core.Options.Style.Value} lock {Cursor.lockState} focus {Application.isFocused}");
                    if (i < 2) yield return Shoot("switch");
                    if (i == 8) me.CustomKeyBinding = null;
                }
        }

        private static void Key(bool down) => InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, down ? new KeyboardState(UnityEngine.InputSystem.Key.Space) : new KeyboardState());

        /// <summary>The final kill as a person meets it: watched, skipped, with the exit menu, a draw, an own goal, and left in the middle.</summary>
        private IEnumerator Films()
        {
            if (BotLab.Order("off", "") != "") NightLab.Entry<bool>("Again").Value = false;
            foreach (string what in BotLab.Order("cases", "watch,hold,early,skip,menu,draw,oops,leave").Split(','))
            {
                while (GameSessionHandler.HasGameEnded() || GameSession.inMenus) yield return null;
                // "fall", "fallside" and "falltop" want an ordinary map, "fallspace" a moon map.
                while (what.StartsWith("fall", StringComparison.Ordinal) && Constants.isSpaceLevel != (what == "fallspace"))
                {
                    GameSession.SetCurrentLevel((byte)UnityEngine.Random.Range(0, SceneManager.sceneCountInBuildSettings - 6));
                    GameSessionHandler.LoadNextLevelScene();
                    yield return null; yield return null; yield return null;
                    while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded()) yield return null;
                }
                yield return new WaitForSeconds(2.6f);
                List<Player> players = PlayerHandler.Get().PlayerList();
                PlayerCollision Body(int id) => FindObjectsOfType<PlayerCollision>().First(c => c.GetComponent<IPlayerIdHolder>().GetPlayerId() == id);
                int shownBefore = Extras.FinalKill.Shown;
                string scene = SceneManager.GetSceneAt(0).name;
                if (what == "hold") { Key(true); yield return new WaitForSeconds(0.2f); }
                yield return new WaitForFixedUpdate();
                if (what == "draw") { Body(1).killPlayer(2, false, true, CauseOfDeath.Other); Body(2).killPlayer(1, false, true, CauseOfDeath.Other); }
                else if (what.StartsWith("fall", StringComparison.Ordinal))
                {
                    // Out for real: the slime is put just inside an edge and flies on by itself.
                    var body = Body(2).GetComponent<PlayerBody>();
                    Body(2).GetComponent<PlayerPhysics>().UnGround();
                    Vector2 way = what == "fallside" ? Vector2.right : what == "falltop" ? Vector2.up : Vector2.down;
                    body.position = what == "fallside" ? new Vec2((Fix)100L, (Fix)20L) : what == "falltop" ? new Vec2((Fix)0L, (Fix)52L) : new Vec2((Fix)(-90L), SceneBounds.Camera_YMin + (Constants.isSpaceLevel ? (Fix)8L : (Fix)22L));
                    body.selfImposedVelocity = (Vec2)way * (Fix)60L;
                    body.externalVelocity = (Vec2)way * (Fix)60L;
                    for (float wait = 0f; !GameSessionHandler.HasGameEnded() && wait < 4f; wait += Time.unscaledDeltaTime) yield return null;
                }
                else if (what == "oops") Body(2).killPlayer(2, false, true, CauseOfDeath.Other);
                else Body(2).killPlayer(1, false, true, CauseOfDeath.Other);
                float over = Time.unscaledTime, from = -1f, to = -1f;
                bool pressed = false, scoreSeen = false;
                string state = "";
                while (Time.unscaledTime - over < 4.35f)
                {
                    float t = Time.unscaledTime - over;
                    bool now = Extras.FinalKill.Playing;
                    if (now && from < 0f) from = t;
                    if (now) state = Extras.FinalKill.State;
                    if (from >= 0f && !now && to < 0f) to = t;
                    float into = from < 0f ? -1f : t - from;
                    if (what == "early" && into > 0.2f && !pressed) { pressed = true; Key(true); yield return new WaitForSeconds(0.1f); Key(false); }
                    if (what == "skip" && into > 1f && !pressed) { pressed = true; Key(true); yield return new WaitForSeconds(0.1f); Key(false); }
                    if (what == "menu" && into > 1f && !pressed) { pressed = true; me.ignoreAllInputs = true; }
                    if (what == "leave" && (into > 1f || (from < 0f && t > 1.7f)) && !pressed) 
                    {
                        // The ability screen wants to know what everybody plays with, so the second one gets a controller.
                        PlayerHandler.Get().PlayerList()[1].inputDevice ??= InputSystem.AddDevice<Gamepad>();
                        pressed = true; GameSessionHandler.InstantlyLoadAbilitySelectScene();
                    }
                    if (what != "leave" && into > 1.6f && into < 1.63f) ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"film-{what}.png"));
                    if (WinnerTriangleCanvas.HasBeenSpawned && WinnerTriangleCanvas.instance.gameObject.activeInHierarchy) scoreSeen = true;
                    yield return null;
                }
                if (to < 0f && from >= 0f && !Extras.FinalKill.Playing) to = Time.unscaledTime - over;
                BotLab.Say($"FILM {what}: space {Constants.isSpaceLevel}, feed {Extras.Feed.Told.LastOrDefault()}");
                BotLab.Say($"FILM {what}: shown {Extras.FinalKill.Shown - shownBefore}, from {from:0.00} to {to:0.00} s, score screen {scoreSeen}, still same round {SceneManager.GetSceneAt(0).name == scene}, menus {GameSession.inMenus}, {state}; now {Extras.FinalKill.State}");
                if (what == "hold") Key(false);
                me.ignoreAllInputs = false;
                if (what == "leave") { yield return new WaitForSeconds(0.6f); BotLab.Say($"FILM left: menus {GameSession.inMenus}, scene {SceneManager.GetSceneAt(0).name}, {Extras.FinalKill.State}"); yield break; }
                yield return new WaitForSeconds(0.1f);
                Key(true);
                yield return new WaitForSeconds(0.12f);
                Key(false);
                float asked = Time.unscaledTime;
                // The score screen ignores the first moment. Whoever pressed too early presses again, as a person would.
                var list = WinnerTriangleCanvas.instance.charStatsList;
                string early = $"{AccessTools.Field(typeof(CharacterStatsList), "timeSinceDisabled").GetValue(list):0.00} of {list.TimeBeforeInputsAreAllowed:0.00} s, focus {Application.isFocused}";
                int presses = 1;
                while (GameSessionHandler.HasGameEnded() && Time.unscaledTime - asked < 4f)
                {
                    if (Time.unscaledTime - asked < 1.2f * presses) { yield return null; continue; }
                    presses++;
                    Key(true); yield return new WaitForSeconds(0.12f); Key(false);
                }
                BotLab.Say($"FILM {what}: {presses} presses, the first ended at {early}");
                BotLab.Say($"FILM {what}: next round after a jump: {!GameSessionHandler.HasGameEnded()}, {Time.unscaledTime - asked:0.0} s, scene {scene} -> {SceneManager.GetSceneAt(0).name}, loading {AccessTools.Field(typeof(CharacterStatsList), "isLoading").GetValue(null)}, me jump {me.JumpButton_isDown_RAW()}, ability list open {me.HasAbilitySelectOpenend}");
                if (GameSessionHandler.HasGameEnded()) { yield return new WaitForSeconds(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"stuck-{what}.png")); yield return new WaitForSeconds(0.3f); yield break; }
            }
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            bool old = BotLab.Order("old", "") != "";
            if (old) new Harmony("lab").Unpatch(AccessTools.Method(typeof(InputUpdater), "Update"), HarmonyPatchType.Postfix, Plugin.Id);
            yield return new WaitForSecondsRealtime(1.5f);
            string[] kit = BotLab.Order("kit", "Bow,Grenade,Repulsor").Split(',');
            NamedSpriteList icons = SteamManager.instance.abilityIcons;
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            for (int i = 0; i < 2; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, UsesKeyboardAndMouse = i == 0, IsLocalPlayer = i == 0 };
                foreach (string name in kit)
                {
                    NamedSprite pick = icons.sprites.First(a => a.name == name);
                    player.Abilities.Add(pick.associatedGameObject);
                    player.AbilityIcons.Add(pick.sprite);
                }
                players.Add(player);
            }
            me = players[0];
            GameSession.Init();
            GameSession.SetCurrentLevel((byte)int.Parse(BotLab.Order("level", "2")));
            GameSessionHandler.LoadNextLevelScene();
            SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
            yield return null; yield return null; yield return null;
            while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded()) yield return null;
            yield return Run(150);
            input = FindObjectsOfType<InputUpdater>().First(u => u.GetClaimerId() == me.Id);
            if (BotLab.Order("mouse", "") == "real") { yield return Real(); BotLab.Finish(); yield break; }
            if (BotLab.Order("mouse", "") == "film") { yield return Films(); BotLab.Finish(); yield break; }
            if (BotLab.Order("mouse", "") == "switch") { yield return Switch(); BotLab.Finish(); yield break; }
            if (BotLab.Order("photos", "") != "") Time.captureDeltaTime = 1f / 60f;

            var misses = new Dictionary<string, List<float>>();
            var goals = new[] { new Vector2(20f, 5f), new Vector2(-17f, 9f), new Vector2(12f, 14f), new Vector2(-26f, 2f) };
            float started = Time.realtimeSinceStartup;
            for (int round = 0; round < goals.Length && me.IsAlive && Time.realtimeSinceStartup - started < 38f; round++)
            {
                for (int slot = 0; slot < 3 && me.IsAlive; slot++)
                {
                    Vector2 from = Eyes.V(me.Position), goal = from + goals[round];
                    Hold(slot, true);
                    for (int t = 0; t < 50; t++) { Aim(goal); if (t == 34 && round < 2) yield return Shoot($"{kit[slot]}-{round}"); yield return new WaitForFixedUpdate(); }
                    var before = new HashSet<int>(Updater.updatables.Where(u => u != null).Select(u => u.GetInstanceID()));
                    var held = new HashSet<int>(Updater.updatables.OfType<Grenade>().Select(g => g.GetInstanceID()));
                    bool has = Pointer.HasShot;
                    var guess = new List<Vector2>();
                    if (has) Guess(guess);
                    Shot at0 = Pointer.Shot;
                    Hold(slot, false);
                    var real = new List<string>();
                    float best = 999f, off = 0f;
                    MonoUpdatable? thing = null;
                    int ticks = 0;
                    for (int t = 0; t < 70; t++)
                    {
                        Aim(goal);
                        yield return new WaitForFixedUpdate();
                        if (thing == null) thing = Updater.updatables.FirstOrDefault(u => u != null && u.GetComponent<BoplBody>() != null && u.GetComponent<PlayerBody>() == null && (u is Grenade ? held.Contains(u.GetInstanceID()) && (u.transform.position - (Vector3)from).magnitude < 9f : u is Arrow && !before.Contains(u.GetInstanceID()) || !before.Contains(u.GetInstanceID()) && (u.transform.position - (Vector3)from).magnitude < 6f));
                        if (thing == null) continue;
                        if (thing.IsDestroyed) break;
                        Vector2 at = thing.transform.position;
                        ticks++;
                        var flying = thing.GetComponent<BoplBody>();
                        if (ticks < 14 && ticks % 3 == 1) real.Add($"t{t} {Eyes.V(flying.position) - from} v{Eyes.V(flying.velocity)}");
                        best = Mathf.Min(best, (at - goal).magnitude);
                        if (guess.Count > 3 && ticks < 26 && ticks > 1) off = Mathf.Max(off, guess.Min(g => (g - at).magnitude));
                    }
                    if (thing != null)
                    {
                        if (!misses.TryGetValue(kit[slot], out var list)) misses[kit[slot]] = list = new List<float>();
                        list.Add(best);
                        BotLab.Say($"{kit[slot]} at {goal - from}: passed the cursor {best:0.00} away, left the drawn line by {off:0.00} at most, guide {has}");
                        if (has) BotLab.Say($"   through {Core.Options.Through} toward {at0.Toward(goal)} at {Pointer.At-from} meant: from {at0.From - from} way {Pointer.Way} speed {at0.Speed:0.0} of {at0.Full:0.0} extra {at0.Extra} fall {at0.Fall:0.0}; real: {string.Join(" | ", real)}");
                    }
                    else BotLab.Say($"{kit[slot]}: no projectile, guide {has}, way {Pointer.Way} wanted {goals[round].normalized}");
                }
                yield return Run(260);
            }
            foreach (var m in misses) BotLab.Say($"{(old ? "OLD" : "NEW")} {m.Key}: average miss {m.Value.Average():0.00}, worst {m.Value.Max():0.00} ({m.Value.Count})");
            // Over your own slime, and in between two of the 255 directions.
            Aim(Eyes.V(me.Position) + new Vector2(10f, 4f)); yield return null; yield return null;
            byte byWay = Sent();
            Aim(Eyes.V(me.Position) + new Vector2(0.1f, 0.2f)); yield return null; yield return null;
            BotLab.Say($"cursor over the slime: direction {Sent()}, before {byWay}");
            float wrong = 0f;
            for (int i = 0; i < 400; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, i * 0.9f + 0.13f) * Vector2.right;
                byte sent = old ? Player.InputProfile.JoyStickAngleByteFromVector((Vec2)way) : Pointer.Nearest(way);
                wrong = Mathf.Max(wrong, Vector2.Angle(way, Pointer.Of(sent)));
            }
            BotLab.Say($"worst rounding {wrong:0.00} degrees; table matches {Vector2.Angle(Eyes.V(Player.InputProfile.inputVectorFromByte(77)), Pointer.Of(77)):0.000}");
            var arrow = AccessTools.Field(typeof(CursorUpdater), "CursorBufferTexture").GetValue(CursorUpdater.selfRef) as Texture2D;
            BotLab.Say($"the game's cursor is {arrow?.width}x{arrow?.height} {arrow?.format}");
            if (!old)
            {
                Core.Options.Style.Value = Core.AimStyle.Stick;
                Hold(0, true);
                for (int t = 0; t < 40; t++) yield return new WaitForFixedUpdate();
                yield return Shoot("stick");
                BotLab.Say($"stick: crosshair {Pointer.At - Eyes.V(me.Position)} away, lock {Cursor.lockState}");
                me.ignoreAllInputs = true; // what the exit menu does
                yield return new WaitForSecondsRealtime(0.3f);
                BotLab.Say($"exit menu: lock {Cursor.lockState}, crosshair {Pointer.Playing}, guide {Pointer.HasShot}");
                me.ignoreAllInputs = false;
                yield return new WaitForSecondsRealtime(0.3f);
                BotLab.Say($"menu closed: lock {Cursor.lockState}");
                Hold(0, false);
                Core.Options.Style.Value = Core.AimStyle.Cursor;
            }
            CursorUpdater.selfRef.SetCursor(me.Color.GetColor("_ShadowColor"));
            foreach (Texture2D t in Resources.FindObjectsOfTypeAll<Texture2D>()) if (t.width == 32 && t.height == 32 && t.name == "crosshair") File.WriteAllBytes(Path.Combine(BotLab.Folder, "cursor.png"), t.EncodeToPNG());
            var walked = new List<string>();
            float turned = 0f;
            Vector2 middle = me.IsAlive ? (Vector2)Pointer.Slime!.playerPhysics.getAttachedGround().transform.position : default, last = Eyes.V(me.Position) - middle;
            for (int t = 0; t < 200 && me.IsAlive; t++)
            {
                keys(input).d_IS_DOWN = true;
                yield return new WaitForFixedUpdate();
                Vector2 now = Eyes.V(me.Position) - middle;
                turned += Vector2.SignedAngle(last, now);
                last = now;
            }
            keys(input).d_IS_DOWN = false;
            BotLab.Say($"held D for 200 ticks: went {turned:0} degrees around the platform, alive {me.IsAlive}");
            BotLab.Finish();
        }

        private void Guess(List<Vector2> into)
        {
            var view = new View();
            Eyes.OnlyBlocks(view);
            Pointer.Shot.Path(view, Pointer.Way, into, out _, out _);
        }

        private static readonly AccessTools.FieldRef<Player, Player.InputProfile> local = AccessTools.FieldRefAccess<Player, Player.InputProfile>("localInputs");
        private byte Sent() => local(me).joystickAngleByte;

        private void Aim(Vector2 at) => cursor(input) = Camera.main.WorldToScreenPoint(at);

        private void Hold(int slot, bool down)
        {
            Player.InputProfile k = keys(input);
            if (slot == 0) k.firstAbilityButton_IS_DOWN = down;
            if (slot == 1) k.secondAbilityButton_IS_DOWN = down;
            if (slot == 2) k.thirdAbilityButton_IS_DOWN = down;
        }

        private IEnumerator Run(int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                Updater.TickSimulation(GameTime.FixedTimeStep);
                if (t % 12 == 0) yield return null;
            }
        }

        private IEnumerator Shoot(string name)
        {
            if (BotLab.Order("photos", "") == "") yield break;
            ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"{photo++:00}-{name}.png"));
            yield return null;
        }
    }
}
