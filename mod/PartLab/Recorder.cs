using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using AbilityWorkshop.Play;
using AbilityWorkshop.Shop;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbilityWorkshop.PartLab
{
    /// <summary>
    /// Plays every ability, plain and with each part, on a wide empty platform and writes down which picture was where: only
    /// names, places and colors, never a picture itself. The shop plays these back with the pictures the game has loaded.
    /// Orders: record=1, only=Bow,Mine, plain=1, share=0/4.
    /// </summary>
    internal sealed class Recorder : MonoBehaviour
    {
        // foe: how far away. hold and again: ticks. aim: a direction, else at the other one. keys: from-to, then where. hit: when something hits me.
        private const string Usual = "foe 10 hold 14 len 2.6";
        private static readonly Dictionary<string, string> Scripts = new Dictionary<string, string>
        {
            ["Bow"] = "foe 12 hold 50 aim 1,.13", ["Hawkeye's Bow"] = "foe 12 hold 50 aim 1,.13", ["Grenade"] = "foe 11 hold 9 aim 1,.55 len 3.6", ["Smoke"] = "foe 11 hold 9 aim 1,.5 len 3.4", ["Mine"] = "foe 9 kills 1 hold 4 aim 1,-.3 foewalk 40 len 3",
            ["Missile"] = "foe 14 hold 150 len 3.2", ["Throw"] = "foe 12 hold 60 aim 1,-2 kills 1 len 2.6", ["Black hole"] = "foe 11 hold 4 len 3.4", ["Gust"] = "foe 5 hold 3", ["Growth ray"] = "foe 9 hold 16", ["Shrink ray"] = "foe 9 hold 16",
            ["Blink gun"] = "foe 9 hold 16 len 3", ["Duplicator"] = "foe 9 hold 16", ["Beam"] = "foe 11 hold 120 len 3.2", ["Dash"] = "foe 8 hold 4 len 2", ["Roll"] = "foe 11 hold 66 len 3", ["Rock"] = "foe 12 kills 1 hold 4 jump -20 keys -20-60,d len 2.6",
            ["Drill"] = "foe 10 hold 70 aim .45,-1 turn 30,1,.5 len 2.8", ["Meteor"] = "foe 5 hold 4 jump -22 keys -22-30,d len 2.2", ["Magnet gun"] = "foe 9 hold 80 len 2.8", ["Teleport"] = "foe 14 hold 3 keys 14-60,d again 75 len 2.4", ["Time stop"] = "foe 11 hold 150 len 3.4",
            ["Invisibility"] = "foe 11 hold 3 keys 20-60,d;60-100,a", ["Tesla coil"] = "foe 6 hold 3 keys 8-34,a uses Tesla_coil len 2.8", ["Spike"] = "foe 6 hold 3", ["Grappling hook"] = "foe 11 hold 4 len 2",
            ["Repulsor"] = "foe 9 hold 40", ["Shield"] = "foe 10 hold 12 len 3", ["Batons"] = "foe 9 hold 5 len 2", ["Mjolnir"] = "foe 9 hold 80 kills 1 len 2.8", ["Hulk Smash"] = "foe 8 hold 4 keys 30-60,d again 62 len 3", ["Web Shot"] = "foe 10 hold 12 len 3",
            ["Sling Ring"] = "foe 13 hold 20 aim 1,.12 keys 26-90,d len 2.6", ["Swap Shot"] = "foe 10 hold 10 aim 1,.12", ["Rewind"] = "foe 13 hold 3 keys -80-0,d len 2.2", ["Decoy"] = "foe 8 hold 4 keys 6-34,a again 88 len 2.6", ["Sentry"] = "foe 10 hold 10 aim 1,.6 len 3.2",
            ["Ant Swarm"] = "foe 10 hold 12", ["Force Dome"] = "foe 5 hold 3 again 75", ["Payback"] = "foe 4 hold 3 hit 25", ["Storm Cloud"] = "foe 9 hold 10 aim .75,1 len 3.6", ["Sky Beam"] = "foe 8 hold 12 aim 1,-.125 len 3", ["Phase"] = "foe 8 hold 40 aim .5,-1 turn 14,1,.3",
            ["Upside Down"] = "foe 6 hold 3 again 58 len 2.6", ["Charged Card"] = "foe 9 hold 88 aim 1,.05 len 3.2", ["Rocket Rain"] = "foe 12 kills 1 hold 12 aim 1,-.085 len 3.4",
            ["Suit Up"] = "foe 4.5 hold 3 hit 85 len 3", ["Rocket Boots"] = "foe 7 hold 3 aim 0,1 keys 4-12,w;12-70,d;70-90,s len 2.4", ["Smart Missiles"] = "foe 11 hold 62 len 3", ["Rocket Fist"] = "foe 6 hold 12 aim 1,.04 len 2.2", ["Unibeam"] = "foe 11 hold 60 len 2.8",
            ["Wrist Laser"] = "foe 5 hold 12 len 2", ["Nano Blade"] = "foe 4.6 hold 3 taps 10,20 len 1.8", ["Nano Wall"] = "foe 6.5 hold 5 again 55 len 2.4", ["Arc Reactor"] = "foe 7.5 hold 5 aim 1,-.12 again 120 len 3.2", ["EMP"] = "foe 7 hold 20 uses Hulk_Smash len 2.2",
            ["Tank"] = "foe 13 hold 4 keys 10-60,d again 62 aim 1,.1 len 2.6", ["Sticky Charge"] = "foe 9 hold 5 aim 1,.18 again 75 len 2.4", ["Sniper"] = "foe 14 hold 60 len 2.4", ["Airstrike"] = "foe 19 hold 5 aim 1,.22 len 3.4", ["Shotgun"] = "foe 4.6 hold 8 len 1.8",
            ["Flamethrower"] = "foe 5.5 hold 60 aim 1,-.1 len 2.8", ["Mortar"] = "foe 12 hold 22 len 3", ["Tripwire"] = "foe 13 hold 5 aim 1,-.12 foewalk 50 len 2.8", ["Supply Drop"] = "foe 14 hold 8 aim .2,1 keys 120-160,d len 4.2", ["Flashbang"] = "foe 9 hold 5 aim 1,.5 uses Hulk_Smash len 2.6",
        };

        private sealed class Script
        {
            internal float Foe, Seconds;
            internal bool Kills;
            internal int Hold, Again = 9999, Jump = 9999, Hit = 9999, Turn = 9999, FoeWalk = 9999;
            internal int[] Taps = Array.Empty<int>();
            internal Vector2 Aim, Then;
            internal string Uses = "Dash";
            internal (int from, int to, string way)[] Keys = Array.Empty<(int, int, string)>();

            internal Script(string text)
            {
                string[] words = (Usual + " " + text).Split(' ');
                for (int i = 0; i + 1 < words.Length; i += 2)
                {
                    string value = words[i + 1];
                    float[] n = words[i] is "keys" or "uses" ? Array.Empty<float>() : value.Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                    switch (words[i])
                    {
                        case "foe": Foe = n[0]; break;
                        case "kills": Kills = true; break;
                        case "hold": Hold = (int)n[0]; break;
                        case "len": Seconds = n[0]; break;
                        case "again": Again = (int)n[0]; break;
                        case "taps": Taps = n.Select(t => (int)t).ToArray(); break;
                        case "jump": Jump = (int)n[0]; break;
                        case "hit": Hit = (int)n[0]; break;
                        case "foewalk": FoeWalk = (int)n[0]; break;
                        case "aim": Aim = new Vector2(n[0], n[1]); break;
                        case "turn": Turn = (int)n[0]; Then = new Vector2(n[1], n[2]); break;
                        case "uses": Uses = value.Replace('_', ' '); break;
                        case "keys": Keys = value.Split(';').Select(k => { string[] two = k.Split(','); int dash = two[0].IndexOf('-', 1); return (int.Parse(two[0].Substring(0, dash)), int.Parse(two[0].Substring(dash + 1)), two[1]); }).ToArray(); break;
                    }
                }
            }
        }

        private const int Every = 3; // ticks between two pictures
        private static Player P(int id) => PlayerHandler.Get().GetPlayer(id);
        private static readonly AccessTools.FieldRef<SlimeController, Fix[]> Timers = AccessTools.FieldRefAccess<SlimeController, Fix[]>("abilityCooldownTimers");
        private static string Order(string key, string otherwise) => PartLab.Orders.TryGetValue(key, out string value) ? value : otherwise;
        private static SlimeController? Slime(int id) => FindObjectsOfType<SlimeController>(true).FirstOrDefault(s => s.playerNumber == id && !s.IsDestroyed);
        private static Vec2 At(float x, float y) => new Vec2((Fix)(double)x, (Fix)(double)y);
        private Build now = null!;
        private int seed = 7;
        private static readonly string[] Slimy = { "idle_final", "land_final", "fallLeft", "fallRight", "jump", "slimeTrail" };
        /// <summary>Names that more than one picture has. They get the name of their sheet, too.</summary>
        private static readonly HashSet<string> Twins = new HashSet<string>();
        /// <summary>Only the glow or the outline of something else that is drawn anyway.</summary>
        private static readonly HashSet<string> Extra = new HashSet<string> { "Custom/BeamGlow", "Custom/Distortion", "Custom/BlackHole2", "Custom/DrawOnlyBlack", "Custom/ColorSingleChannel" };
        private readonly HashSet<string> odd = new HashSet<string>();

        private IEnumerator Start()
        {
            string only = Order("only", "").Replace('_', ' ');
            var todo = new List<Build>();
            foreach (string name in Fits.Abilities.Where(a => only == "" || only.Split(',').Contains(a)))
            {
                todo.Add(new Build(name, Array.Empty<Part>()));
                if (!PartLab.Orders.ContainsKey("plain")) todo.AddRange(Fits.For(name).Select(p => new Build(name, new[] { p })));
            }
            // The rest of an earlier run in which one of four games stopped: rest=3/4,419
            if (Order("rest", "") is { Length: > 0 } rest)
            {
                int[] left = rest.Split('/', ',').Select(int.Parse).ToArray();
                todo = todo.Where((_, i) => i >= left[2] && i % left[1] == left[0]).ToList();
            }
            string[] share = Order("share", "0/1").Split('/');
            todo = todo.Where((_, i) => i % int.Parse(share[1]) == int.Parse(share[0])).ToList();
            Round.Choices = player => player.Id == 1 ? new[] { now } : Array.Empty<Build>();
            foreach (var same in Resources.FindObjectsOfTypeAll<Sprite>().Where(s => s.texture != null).GroupBy(s => s.name))
                if (same.Select(s => s.texture.name).Distinct().Count() > 1) Twins.Add(same.Key);
            Time.captureDeltaTime = 1f / 60f;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            float began = Time.realtimeSinceStartup;
            int done = 0;
            long bytes = 0;
            foreach (Build build in todo)
            {
                now = build;
                Cases.Now = build.Ability + "|" + string.Join("+", build.Parts);
                var film = new List<byte[]>();
                bool fine = true;
                seed = 7;
                again:
                IEnumerator run = One(build, film);
                while (true)
                {
                    try { if (!run.MoveNext()) break; }
                    catch (Exception e) { PartLab.Log.WriteLine($"FAIL {Cases.Now}: {e}"); fine = false; break; }
                    yield return run.Current;
                }
                // Some moves are partly luck. A film should show one that works.
                if (fine && seed < 14 && P(2).IsAlive && Scripts.TryGetValue(build.Ability, out string how) && how.Contains("kills")) { seed++; film.Clear(); goto again; }
                if (fine && seed > 7) PartLab.Log.WriteLine($"{Cases.Now}: worked at try {seed - 6}, foe alive {P(2).IsAlive}");
                if (!fine || film.Count == 0) { PartLab.Log.WriteLine($"NO FILM {Cases.Now}"); continue; }
                File.WriteAllBytes(Path.Combine(PartLab.Folder, build.Ability + "__" + (build.Parts.Length == 0 ? "" : build.Parts[0].ToString()) + ".film"), film[0]);
                bytes += film[0].Length;
                done++;
            }
            PartLab.Log.WriteLine($"{done} of {todo.Count} films, {bytes / 1024} KB, {Time.realtimeSinceStartup - began:0} s");
            foreach (string line in odd.OrderBy(o => o)) PartLab.Log.WriteLine("ODD " + line);
            PartLab.Log.WriteLine($"DONE game errors {PartLab.Errors}, failed {todo.Count - done}");
            Application.Quit();
        }

        private void Match(string mine, string theirs)
        {
            GameLobby.isOnlineGame = false;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            for (int i = 0; i < 3; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, UsesKeyboardAndMouse = true, ignoreAllInputs = true };
                foreach (string name in new[] { i == 0 ? mine : i == 1 ? theirs : "Dash", "Gust", "Rock" })
                {
                    NamedSprite pick = SteamManager.instance.abilityIcons.sprites.First(a => a.name == name);
                    player.Abilities.Add(pick.associatedGameObject);
                    player.AbilityIcons.Add(pick.sprite);
                }
                players.Add(player);
            }
            GameSession.Init();
            GameSession.inMenus = false;
            Host.recordReplay = false;
            Updater.PreLevelLoad();
            Updater.InitSeed((uint)seed);
            BlackHole.OnNewLevel();
            Rope.ropeNumber = 0u;
            SceneManager.LoadScene("Level1", LoadSceneMode.Single);
            Updater.PostLevelLoad();
            if (!WinnerTriangleCanvas.HasBeenSpawned) SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
        }

        private static void Put(int id, Vec2 at)
        {
            SlimeController slime = Slime(id)!;
            slime.GetComponent<PlayerPhysics>().UnGround(true, false);
            PlayerBody body = slime.GetComponent<PlayerBody>();
            body.position = at;
            body.selfImposedVelocity = body.externalVelocity = Vec2.zero;
        }

        private static void Press(int id, bool ability, Vector2 aim, string keys = "", bool jump = false) =>
            P(id).ForceSetInputProfile(false, false, jump, ability, false, false, Player.InputProfile.JoyStickAngleByteFromVector(Vec2.NormalizedSafe(At(aim.x, aim.y))), keys.Contains("w"), keys.Contains("a"), keys.Contains("s"), keys.Contains("d"));

        private IEnumerator One(Build build, List<byte[]> result)
        {
            var script = new Script(Scripts.TryGetValue(build.Ability, out string text) ? text : "");
            Match(build.Ability, script.Uses);
            for (int i = 0; i < 400 && (Slime(1) == null || Slime(2) == null || Slime(3) == null || Updater.SimTimeSinceLevelLoaded < (Fix)0.9); i++) yield return null;

            // One wide platform for the two, and one far away for the third, so nobody wins in the middle of a film.
            List<FixTransform> grounds = FindObjectsOfType<StickyRoundedRectangle>().Select(g => g.GetComponent<FixTransform>()).OrderBy(g => Vector2.Distance((Vector2)g.position, new Vector2(-0.4f, -7f))).ToList();
            FixTransform floor = grounds[0], island = grounds[1];
            foreach (FixTransform other in grounds.Skip(2)) Updater.DestroyFix(other.gameObject);
            floor.GetComponent<DPhysicsRoundedRect>().Scale = (Fix)1.7;
            island.position = At(-78f, 6f);
            // It would tip over with two at its ends, so both are held where they are.
            Vec2 floorHome = floor.position;
            void Hold()
            {
                foreach (var (ground, place) in new[] { (floor, floorHome), (island, At(-78f, 6f)) })
                {
                    if (ground == null || ground.IsDestroyed) continue;
                    BoplBody body = ground.GetComponent<BoplBody>();
                    body.velocity = Vec2.zero;
                    body.angularVelocity = Fix.Zero;
                    ground.position = body.position = place;
                    ground.rotation = body.rotation = Fix.Zero;
                }
            }
            yield return null; yield return null;
            var shape = floor.GetComponent<DPhysicsRoundedRect>();
            Vector2 middle = (Vector2)floor.position;
            float top = middle.y + (float)(shape.CalcExtents().y + shape.radius); // they fall the last bit
            float home = middle.x - script.Foe * 0.5f;
            Put(1, At(home, top + 1.4f));
            Put(2, At(home + script.Foe, top + 1.4f));
            Put(3, At(-78f, 14f));
            bool Stands(int id) => Slime(id) is { } s && s.gameObject.activeInHierarchy && s.GetComponent<PlayerPhysics>().IsGrounded();
            for (int i = 0, still = 0; i < 600 && still < 12; i++) { still = Stands(1) && Stands(2) ? still + 1 : 0; Press(1, false, Vector2.right); Press(2, false, Vector2.left); Press(3, false, Vector2.left); Hold(); yield return null; }
            Timers(Slime(1)!)[0] = Timers(Slime(2)!)[0] = (Fix)100L;
            // Where the ground is: right under a standing slime.
            Vector2 feet = (Vector2)Slime(1)!.GetComponent<PlayerBody>().position;
            Vector2 zero = new Vector2(feet.x, feet.y - 1.06f), was = (Vector2)floor.position;

            if (Mathf.Abs(feet.x - home) > 1.5f || Mathf.Abs(P(2).Position.y is var fy ? (float)fy - feet.y : 0f) > 1f) PartLab.Log.WriteLine($"CROOKED {Cases.Now}: feet {feet}, wanted x {home}, the other {(Vector2)P(2).Position}");
            var ours = new HashSet<Renderer>(FindObjectsOfType<SlimeController>().SelectMany(s => s.GetComponentsInChildren<Renderer>(true)));
            var scenery = new HashSet<Renderer>(FindObjectsOfType<Renderer>().Where(r => !ours.Contains(r)));
            var film = new Reel();
            int last = (int)(script.Seconds * 60f);
            Vector2 aim = Vector2.right;
            for (int t = -96; t < last; t++)
            {
                bool down = t >= 0 && t < script.Hold || t >= script.Again && t < script.Again + 4 || script.Taps.Any(tap => t >= tap && t < tap + 3);
                Vector2 me = (Vector2)P(1).Position, foe = (Vector2)P(2).Position;
                aim = t >= script.Turn ? script.Then : script.Aim != Vector2.zero ? script.Aim : t < script.Hold + 2 || build.Ability == "Missile" ? foe - (FindObjectOfType<Missile>() is { } rocket ? (Vector2)rocket.transform.position : me) : aim;
                string keys = string.Concat(script.Keys.Where(k => t >= k.from && t < k.to).Select(k => k.way));
                Press(1, down, aim, keys, t >= script.Jump && t < script.Jump + 14);
                Press(2, script.Uses != "Dash" && t >= -40 && t < -34, Vector2.left, t >= script.FoeWalk ? "a" : "");
                Press(3, false, Vector2.left);
                Hold();
                if (t == script.Hit && P(1).IsAlive) Hit();
                yield return null;
                if (t < -24 || (t + 96) % Every != 0) continue;
                yield return new WaitForEndOfFrame(); // hands and gear are only put in place after everything else has moved
                Vector2 moved = (Vector2)floor.position - was;
                film.Take(scenery, zero + moved, script.Foe, P(1).Color, P(2).Color, odd, build.Ability);
            }
            result.Add(film.Pack(script.Foe));
        }

        private static void Hit()
        {
            GameObject? form = Slime(1) is { } s && s.gameObject.activeSelf ? s.gameObject : Slime(1)?.abilities.FirstOrDefault(a => a != null && a.gameObject.activeSelf)?.gameObject;
            if (form != null) form.GetComponent<PlayerCollision>().killPlayer(2, true, false);
        }

        /// <summary>The film while it's being made. Screens/Reels.cs reads what this writes.</summary>
        private sealed class Reel
        {
            private struct Piece { internal int Id; internal string Name; internal byte Who; internal float X, Y, Turn, Wide, High; internal Color Tone; internal int Order; }
            private readonly List<List<Piece>> frames = new List<List<Piece>>();
            private readonly Dictionary<int, int> ids = new Dictionary<int, int>();

            internal void Take(HashSet<Renderer> scenery, Vector2 zero, float foe, Material mine, Material theirs, HashSet<string> odd, string ability)
            {
                var now = new List<Piece>();
                foreach (Renderer look in FindObjectsOfType<Renderer>())
                {
                    if (scenery.Contains(look) || !look.enabled) continue;
                    Vector2 at = (Vector2)look.transform.position - zero;
                    if (look is SpriteRenderer sprite)
                    {
                        if (sprite.sprite == null || sprite.color.a < 0.03f || at.x < -14f || at.x > foe + 20f || at.y < -9f || at.y > 26f) continue;
                        if (sprite.sprite.name.StartsWith("AbilityIconsSheet") || sprite.sprite.name.StartsWith("flare") || sprite.sprite.name.StartsWith("smoke_0") || look.GetComponentInParent<AbilityReadyIndicator>() != null) continue; // what's ready, above their heads
                        if (look.sharedMaterial != null && look.sharedMaterial.shader != null && Extra.Contains(look.sharedMaterial.shader.name)) continue;
                        string name = Twins.Contains(sprite.sprite.name) && sprite.sprite.texture != null ? sprite.sprite.name + "@" + sprite.sprite.texture.name : sprite.sprite.name;
                        Vector3 size = look.transform.lossyScale;
                        Vector2 grown = sprite.drawMode == SpriteDrawMode.Simple ? Vector2.one : new Vector2(sprite.size.x / Mathf.Max(0.01f, sprite.sprite.bounds.size.x), sprite.size.y / Mathf.Max(0.01f, sprite.sprite.bounds.size.y));
                        Material how = look.sharedMaterial;
                        byte who = (byte)(Same(how, mine) ? 1 : Same(how, theirs) ? 2 : 0);
                        if (who == 0 && Slimy.Any(sprite.sprite.name.StartsWith)) who = 1; // a ghost of me
                        if (who == 0 && how != null && how.shader != null && !how.shader.name.StartsWith("Sprites/")) odd.Add($"{ability}: {sprite.sprite.name} is drawn with {how.shader.name}");
                        now.Add(new Piece { Id = Number(look), Name = name, Who = who, X = at.x, Y = at.y, Turn = look.transform.eulerAngles.z, Wide = size.x * grown.x * (sprite.flipX ? -1f : 1f), High = size.y * grown.y * (sprite.flipY ? -1f : 1f), Tone = sprite.color, Order = Sort(look) });
                    }
                    else if (look is LineRenderer line)
                    {
                        if (line.positionCount < 2) continue;
                        var points = new Vector3[line.positionCount];
                        line.GetPositions(points);
                        if (!line.useWorldSpace) for (int i = 0; i < points.Length; i++) points[i] = line.transform.TransformPoint(points[i]);
                        // A straight one is one piece, or its ripples turn into steps.
                        Vector2 first = points[0], along = ((Vector2)points[points.Length - 1] - first).normalized;
                        bool straight = points.All(p => Mathf.Abs(along.x * (p.y - first.y) - along.y * (p.x - first.x)) < 0.05f);
                        int step = straight ? points.Length - 1 : Mathf.Max(1, points.Length / 14);
                        for (int i = 0; i + 1 < points.Length; i += step)
                        {
                            Vector2 a = (Vector2)points[i] - zero, b = (Vector2)points[Mathf.Min(points.Length - 1, i + step)] - zero;
                            float part = (i + step * 0.5f) / points.Length;
                            Color tone = line.colorGradient.Evaluate(part) * (line.sharedMaterial != null && line.sharedMaterial.HasProperty("_Color") ? line.sharedMaterial.color : Color.white);
                            if (tone.a < 0.03f || a.y > 40f && b.y > 40f) continue;
                            void Bar(float share, Color color) => now.Add(new Piece { Id = -1, Name = "", X = (a.x + b.x) / 2f, Y = (a.y + b.y) / 2f, Turn = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, Wide = (b - a).magnitude, High = line.widthMultiplier * line.widthCurve.Evaluate(part) * share, Tone = color, Order = Sort(look) });
                            // Our beams have their colors across the line: an edge and a core.
                            if (line.sharedMaterial != null && line.sharedMaterial.mainTexture is Texture2D { width: 1, isReadable: true } across)
                            {
                                Bar(0.95f, tone * across.GetPixel(0, across.height / 6));
                                Bar(0.54f, tone * across.GetPixel(0, across.height / 2));
                            }
                            else Bar(1f, tone);
                        }
                    }
                    else odd.Add($"{ability}: {look.name} is a {look.GetType().Name}");
                }
                frames.Add(now.OrderBy(p => p.Order).ToList());
            }

            private static int Sort(Renderer look) => SortingLayer.GetLayerValueFromID(look.sortingLayerID) * 100000 + look.sortingOrder;
            private int Number(Renderer look) { if (!ids.TryGetValue(look.GetInstanceID(), out int n)) ids[look.GetInstanceID()] = n = ids.Count % 65000; return n; }
            private static bool Same(Material a, Material b)
            {
                if (a == null || a == b) return a != null;
                return a.shader == b.shader && a.HasProperty("_ShadowColor") && b.HasProperty("_ShadowColor") && a.GetColor("_ShadowColor") == b.GetColor("_ShadowColor");
            }

            internal byte[] Pack(float foe)
            {
                List<string> names = frames.SelectMany(f => f).Select(p => p.Name).Distinct().ToList();
                using var packed = new MemoryStream();
                using (var deflate = new DeflateStream(packed, System.IO.Compression.CompressionLevel.Optimal, true))
                using (var to = new BinaryWriter(deflate))
                {
                    to.Write(foe);
                    to.Write((byte)(60 / Every));
                    to.Write((ushort)names.Count);
                    foreach (string name in names) to.Write(name);
                    to.Write((ushort)frames.Count);
                    foreach (List<Piece> frame in frames) to.Write((ushort)frame.Count);
                    // One kind of number after the other packs much smaller.
                    List<Piece> all = frames.SelectMany(f => f).ToList();
                    foreach (Piece p in all) to.Write((ushort)(p.Id < 0 ? 65535 : p.Id));
                    foreach (Piece p in all) to.Write((ushort)names.IndexOf(p.Name));
                    foreach (Piece p in all) to.Write(p.Who);
                    foreach (Piece p in all) to.Write(Small(p.X, 100f));
                    foreach (Piece p in all) to.Write(Small(p.Y, 100f));
                    foreach (Piece p in all) to.Write((byte)Mathf.RoundToInt(Mathf.Repeat(p.Turn, 360f) * 256f / 360f));
                    foreach (Piece p in all) to.Write(Small(p.Wide, 200f));
                    foreach (Piece p in all) to.Write(Small(p.High, 200f));
                    foreach (Piece p in all) { Color32 c = p.Tone; to.Write((ushort)(c.r >> 4 << 12 | c.g >> 4 << 8 | c.b >> 4 << 4 | c.a >> 4)); }
                }
                return packed.ToArray();
            }

            private static short Small(float n, float times) => (short)Mathf.Clamp(Mathf.RoundToInt(n * times), -32000, 32000);
        }
    }
}
