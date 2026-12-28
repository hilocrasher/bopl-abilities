using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace GameImprovements.Extras
{
    /// <summary>Who got whom, and with what. Small pills at the top right that leave by themselves.</summary>
    internal static class Feed
    {
        private const float Stays = 5f, Slides = 0.22f, Height = 62f;
        private const int Most = 5;

        private static readonly Dictionary<string, string> made = new Dictionary<string, string>
        {
            ["Arrow"] = "Bow", ["Explosive arrow"] = "Hawkeye's Bow", ["Fire arrow"] = "Hawkeye's Bow", ["Gravity arrow"] = "Hawkeye's Bow", ["XGunExplosion"] = "Grenade", ["Boulder"] = "Throw",
            ["RocketEngine"] = "Engine", ["l_Dummy"] = "Engine", ["Lightning"] = "Mjolnir", ["GroundShock"] = "Hulk Smash", ["Hulk"] = "Hulk Smash", ["SmokeExplosion"] = "Smoke", ["Bouncy"] = "Rock", ["Chain_Lightning"] = "Tesla coil", ["Tesla"] = "Tesla coil", ["simple_SparkNode"] = "Tesla coil", ["Strike"] = "Batons",
        };

        private sealed class Line { internal RectTransform Root = null!; internal float Born, Place; internal Out Hit = null!; }

        private static readonly List<Line> lines = new List<Line>();
        private static readonly List<(int victim, int killer, CauseOfDeath cause, string thing, Fall fall, NamedSprite? tool, float when)> news = new List<(int, int, CauseOfDeath, string, Fall, NamedSprite?, float)>();
        private static readonly Dictionary<int, (string name, float at)> busy = new Dictionary<int, (string, float)>();
        private static GameObject? hitBy;
        /// <summary>Mines and missiles leave the same nameless explosion, so this keeps where they were and whose they are.</summary>
        private static readonly Dictionary<int, (string name, int player, Vector2 at, float seen)> bombs = new Dictionary<int, (string, int, Vector2, float)>();
        private static RectTransform? home;
        private static Sprite? fill, edge, body, drop, moon, away, cross;
        private static HandleAbilitySelectUI? faces;
        private static readonly AccessTools.FieldRef<HandleAbilitySelectUI, Sprite[]> proud = AccessTools.FieldRefAccess<HandleAbilitySelectUI, Sprite[]>("WinnerCharacters"), sad = AccessTools.FieldRefAccess<HandleAbilitySelectUI, Sprite[]>("LoserCharacters");

        /// <summary>How somebody left the map without being hit.</summary>
        internal enum Fall { No, Water, Space, Away }

        /// <summary>The last one who got out, for the final kill.</summary>
        internal sealed class Out { internal int Victim, Killer; internal Fall Fall; internal float At; internal CauseOfDeath Cause; internal Sprite? Tool; internal readonly List<(int who, CauseOfDeath how)> Also = new List<(int, CauseOfDeath)>(); }
        internal static Out? Last { get; private set; }

        internal static readonly List<string> Told = new List<string>(); // for tests

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Hit));
            harmony.PatchAll(typeof(Death));
            harmony.PatchAll(typeof(Thrown));
            harmony.PatchAll(typeof(Dropped));
            harmony.PatchAll(typeof(Blinked));
            Stage.Every("feed", Tick);
        }

        [HarmonyPatch(typeof(PlayerCollision), nameof(PlayerCollision.KillPlayerOnCollision))]
        private static class Hit
        {
            private static void Prefix(CollisionInformation collision) => hitBy = collision.colliderPP.fixTrans == null ? null : collision.colliderPP.fixTrans.gameObject;
            private static void Finalizer() => hitBy = null;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.Kill))]
        private static class Death
        {
            private static void Prefix(Player __instance, int idOfKiller, CauseOfDeath causeOfDeath)
            {
                try { Note(__instance, idOfKiller, causeOfDeath); }
                catch (Exception e) { Plugin.Once("feed", e); } // whatever happens here, the match goes on as usual
            }

            private static void Note(Player victim, int killer, CauseOfDeath cause)
            {
                if (victim.WonThisRound || GameSession.inMenus) return;
                bool known = PlayerHandler.Get().GetPlayer(killer) != null;
                if (!known) { killer = Behind(hitBy); known = PlayerHandler.Get().GetPlayer(killer) != null; }
                Vector2 at = Eyes.V(victim.Position);
                NamedSprite? tool = null;
                bool wet = cause == CauseOfDeath.Accident || cause == CauseOfDeath.Other && (float)victim.Position.y < (float)SceneBounds.WaterHeight + 2f;
                if (!known && hitBy == null && wet && Pulled(victim.Id) is var who && who != 0) { killer = who; tool = Icon("Blink gun"); }
                Fall fall = tool == null && hitBy == null && (cause == CauseOfDeath.Accident || at.y < (float)SceneBounds.WaterHeight + 2f) ? Where(at) : Fall.No;
                if (fall != Fall.No && (!known || killer == victim.Id) && Shover(victim.Id) is { player: not 0 } by) { killer = by.player; tool = Icon(by.name); }
                // Now, not when it is shown: whatever hit them may be gone by then.
                if (fall == Fall.No && tool == null) tool = Weapon(PlayerHandler.Get().GetPlayer(killer) ?? victim, cause, hitBy);
                news.Add((victim.Id, killer, cause, hitBy == null ? "-" : Eyes.Plain(hitBy.name), fall, tool, Time.time));
            }

            /// <summary>There is no water on the moon maps. Everywhere else one can also fly out at the top and the sides.</summary>
            private static Fall Where(Vector2 at) =>
                Constants.isSpaceLevel ? Fall.Space :
                at.y > (float)SceneBounds.WaterHeight + 2f && (at.y > (float)SceneBounds.BlastZone_YMax - 4f || Mathf.Abs(at.x) > (float)SceneBounds.BlastZone_XMax - 4f) ? Fall.Away : Fall.Water;
        }

        // The game says nobody did it when a thrown boulder squashes somebody, so remember who threw it.
        private static readonly Dictionary<int, (int player, float at)> threw = new Dictionary<int, (int, float)>();
        private static int thrower;

        [HarmonyPatch(typeof(MachoThrow2), "Fire")]
        private static class Thrown
        {
            private static void Prefix(MachoThrow2 __instance) => thrower = __instance.GetComponent<IPlayerIdHolder>() is { } holder ? holder.GetPlayerId() : 0;
            private static void Finalizer() => thrower = 0;
        }

        [HarmonyPatch(typeof(Boulder), nameof(Boulder.Drop))]
        private static class Dropped
        {
            private static void Postfix(Boulder __instance) { if (thrower != 0) threw[__instance.gameObject.GetInstanceID()] = (thrower, Time.time); }
        }

        // Somebody who is shoved and never stands again until the water has them didn't just fall.
        private const float Hard = 9f;
        private static readonly Dictionary<int, (Vector2 push, float at)> pushed = new Dictionary<int, (Vector2, float)>();
        private static readonly Dictionary<int, (int player, string name, float at)> shoved = new Dictionary<int, (int, string, float)>();

        private static void Watch(SlimeController slime)
        {
            if (!slime.TryGetComponent(out PlayerBody body)) return;
            int me = slime.playerNumber;
            Vector2 push = Eyes.V(body.externalVelocity);
            // Gust pushes a little in every step, so it's compared with what was usual a moment ago. Coming out of an ability isn't a shove.
            bool same = pushed.TryGetValue(me, out var before) && Time.time - before.at < 0.12f;
            bool hard = same && (push - before.push).magnitude > Hard && push.magnitude > before.push.magnitude + Hard * 0.5f;
            pushed[me] = (same && !hard ? Vector2.Lerp(push, before.push, Mathf.Exp(-5f * (Time.time - before.at))) : push, Time.time);
            if (!hard) return;
            float mine = busy.TryGetValue(me, out var own) ? own.at : -99f;
            var others = busy.Where(b => b.Key != me && Time.time - b.Value.at < 1.3f && b.Value.at >= mine).ToList();
            if (others.Count == 1) shoved[me] = (others[0].Key, others[0].Value.name, Time.time); // with two it could have been either
        }

        private static (int player, string name) Shover(int victim) =>
            shoved.TryGetValue(victim, out var by) && Time.time - by.at < 4.5f && (!stood.TryGetValue(victim, out var last) || last.at < by.at + 0.5f) ? (by.player, by.name) : (0, "");

        // Somebody whose platform was blinked away and who fell into the water: that is the Blink gun's work.
        private static readonly Dictionary<int, (int player, float at)> gone = new Dictionary<int, (int, float)>();
        private static readonly Dictionary<int, (int ground, float at)> stood = new Dictionary<int, (int, float)>();

        [HarmonyPatch(typeof(ShootQuantum), nameof(ShootQuantum.BlinkObject))]
        private static class Blinked
        {
            private static void Prefix(RaycastInformation hit, int playerId)
            {
                try { if (hit.pp.fixTrans != null) gone[hit.pp.fixTrans.gameObject.GetInstanceID()] = (playerId, Time.time); }
                catch (Exception e) { Plugin.Once("feed blink", e); } // the shot itself has to go on
            }
        }

        /// <summary>Who took the platform away from under this player's feet just before the fall, or 0.</summary>
        private static int Pulled(int victim) =>
            stood.TryGetValue(victim, out var last) && Time.time - last.at < 5f && gone.TryGetValue(last.ground, out var by) && Mathf.Abs(by.at - last.at) < 0.8f ? by.player : 0;

        /// <summary>The mine or missile that was last seen where this went off.</summary>
        private static (string name, int player) Bomb(GameObject blast)
        {
            var best = (name: "Mine", player: 0);
            float near = 8f;
            foreach (var bomb in bombs.Values)
            {
                float away = (bomb.at - (Vector2)blast.transform.position).magnitude;
                if (Time.time - bomb.seen > 0.7f || away >= near) continue;
                near = away;
                best = (bomb.name, bomb.player);
            }
            return best;
        }

        /// <summary>Whose thing it was, when the game doesn't say.</summary>
        private static int Behind(GameObject? thing)
        {
            if (thing == null) return 0;
            if (threw.TryGetValue(thing.GetInstanceID(), out var by) && Time.time - by.at < 6f) return by.player;
            if (thing.GetComponent<Explosion>() is { } blast && blast != null && PlayerHandler.Get().GetPlayer(blast.PlayerOwnerId) != null) return blast.PlayerOwnerId;
            string name = Eyes.Plain(thing.name);
            if (name == "MineExplosion") return Bomb(thing).player;
            if (name.StartsWith("Spike", StringComparison.Ordinal))
            {
                int last = 0;
                float when = Time.time - 5f;
                foreach (var pair in busy) if (pair.Value.name == "Spike" && pair.Value.at > when) { when = pair.Value.at; last = pair.Key; }
                return last;
            }
            if (thing.GetComponent<PlayerCollision>() != null) return 0;
            return thing.GetComponent<IPlayerIdHolder>() is { } holder && holder != null ? holder.GetPlayerId() : 0;
        }

        internal static void Tick()
        {
            if (GameSession.inMenus) { news.Clear(); threw.Clear(); bombs.Clear(); gone.Clear(); stood.Clear(); pushed.Clear(); shoved.Clear(); busy.Clear(); Clear(); return; }
            List<MonoUpdatable> all = Updater.updatables;
            for (int i = 0; i < all.Count; i++)
            {
                if ((all[i] is Missile || all[i] is Mine) && all[i] != null)
                {
                    Item item = all[i].GetComponent<Item>();
                    bombs[all[i].GetInstanceID()] = (all[i] is Mine ? "Mine" : "Missile", item == null ? 0 : item.OwnerId, all[i].transform.position, Time.time);
                }
                if (!(all[i] is SlimeController slime) || slime == null) continue;
                if (slime.gameObject.activeInHierarchy)
                {
                    Watch(slime);
                    if (slime.GetComponent<PlayerPhysics>() is { } legs && legs != null && legs.IsGrounded() && legs.getAttachedGround() is { } ground && ground != null)
                        stood[slime.playerNumber] = (ground.gameObject.GetInstanceID(), Time.time);
                    continue;
                }
                for (int k = 0; k < slime.abilities.Count; k++)
                    if (slime.abilities[k] is { } ability && ability != null && ability.gameObject.activeInHierarchy) busy[slime.playerNumber] = (Eyes.Plain(ability.gameObject.name), Time.time);
            }
            foreach (var (victim, killer, cause, thing, fall, tool, when) in news) Tell(victim, killer, cause, thing, fall, tool, when);
            news.Clear();

            float now = Time.unscaledTime;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                Line line = lines[i];
                float age = now - line.Born;
                if (age > Stays || line.Root == null) { if (line.Root != null) UnityEngine.Object.Destroy(line.Root.gameObject); lines.RemoveAt(i); continue; }
                float want = (lines.Count - 1 - i) * (Height + 10f), come = Mathf.Clamp01(age / Slides);
                line.Place = age < 0.05f ? want : Mathf.Lerp(line.Place, want, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                float over = 1f - (1f - come) * (1f - come) * (1f - come);
                float go = Mathf.Clamp01((age - Stays + Slides) / Slides);
                line.Root.anchoredPosition = new Vector2(Mathf.Lerp(320f, -26f, over) + 346f * go * go, -26f - line.Place);
            }
        }

        private static void Clear()
        {
            foreach (Line line in lines) if (line.Root != null) UnityEngine.Object.Destroy(line.Root.gameObject);
            lines.Clear();
        }

        /// <summary>The ability behind it, as well as one can tell.</summary>
        private static NamedSprite? Weapon(Player? killer, CauseOfDeath cause, GameObject? thing)
        {
            List<NamedSprite> icons = SteamManager.instance.abilityIcons.sprites;
            NamedSprite? Named(string name) => Icon(name);
            if (cause == CauseOfDeath.Squished && (thing == null || !thing.name.StartsWith("Boulder", StringComparison.Ordinal))) return Named("Platform");
            if (thing != null)
            {
                foreach (string name in new[] { Eyes.Plain(thing.name), Eyes.Plain(thing.transform.root.name) })
                {
                    if (name == "MineExplosion") return Named(Bomb(thing).name);
                    foreach (var pair in made) if (name.StartsWith(pair.Key, StringComparison.Ordinal)) return Named(pair.Value);
                    string plain = Letters(name);
                    if (plain.Length < 3) continue;
                    // Rocket Rain and Rock begin alike. First whatever it is named after, the longest name first; only then a name that was cut short.
                    var known = icons.Where(i => i.associatedGameObject != null).Select(i => (icon: i, name: Letters(i.name))).Where(i => i.name.Length > 2).OrderByDescending(i => i.name.Length).ToList();
                    foreach (var one in known) if (plain.StartsWith(one.name, StringComparison.Ordinal)) return one.icon;
                    for (int i = known.Count - 1; i >= 0; i--) if (known[i].name.StartsWith(plain, StringComparison.Ordinal)) return known[i].icon;
                }
            }
            if (killer == null) return null;
            if (busy.TryGetValue(killer.Id, out var last) && Time.time - last.at < 2.5f) return Named(last.name);
            return null;
        }

        private static NamedSprite? Icon(string name)
        {
            List<NamedSprite> icons = SteamManager.instance.abilityIcons.sprites;
            int i = icons.FindIndex(s => s.name == name);
            return i < 0 ? null : (NamedSprite?)icons[i];
        }

        private static string Letters(string s) => new string(s.ToLowerInvariant().Where(char.IsLetter).ToArray());

        private static void Tell(int victimId, int killerId, CauseOfDeath cause, string thing, Fall fall, NamedSprite? weapon, float when)
        {
            Player victim = PlayerHandler.Get().GetPlayer(victimId), killer = PlayerHandler.Get().GetPlayer(killerId);
            if (victim == null) return;
            if (killer == victim) killer = null!;
            Told.Add($"{(killer == null ? "" : "P" + killer.Id + " ")}[{(fall != Fall.No && killer != null ? weapon?.name + " > " : "")}{(fall != Fall.No ? fall.ToString().ToLowerInvariant() : weapon?.name ?? "?")}] P{victim.Id}  ({cause}, {thing})");

            Last = new Out { Victim = victim.Id, Killer = killer == null ? 0 : killer.Id, Fall = fall, At = when, Cause = cause, Tool = weapon?.sprite };
            Board.Heard(Last, weapon?.name);
            if (!Options.Feed) return;
            if (home == null) Build();
            // Two or more with the same shot share one line.
            if (killer != null && fall == Fall.No && lines.LastOrDefault() is { } before && before.Hit.Killer == killer.Id && before.Hit.Fall == Fall.No && before.Hit.Tool == weapon?.sprite && when - before.Hit.At < 1.2f && before.Hit.Also.Count < 3)
            {
                before.Hit.Also.Add((victim.Id, cause));
                RectTransform wider = Pill(home!, before.Hit);
                wider.anchorMin = wider.anchorMax = wider.pivot = new Vector2(1f, 1f);
                wider.anchoredPosition = before.Root.anchoredPosition;
                UnityEngine.Object.Destroy(before.Root.gameObject);
                before.Root = wider;
                before.Born = Mathf.Max(before.Born, Time.unscaledTime - Slides); // it stays as long as a new one, without sliding in again
                return;
            }
            var line = new Line { Born = Time.unscaledTime, Root = Pill(home!, Last), Hit = Last };
            line.Root.anchoredPosition = new Vector2(400f, 0f);
            line.Root.anchorMin = line.Root.anchorMax = line.Root.pivot = new Vector2(1f, 1f);
            lines.Add(line);
            while (lines.Count > Most) { UnityEngine.Object.Destroy(lines[0].Root.gameObject); lines.RemoveAt(0); }
        }

        /// <summary>Who got whom, and with what, as one small pill.</summary>
        internal static RectTransform Pill(Transform parent, Out hit)
        {
            if (home == null) Build();
            Player victim = PlayerHandler.Get().GetPlayer(hit.Victim), killer = PlayerHandler.Get().GetPlayer(hit.Killer);
            float x = 14f;
            RectTransform root = Box(parent, "line", Vector2.zero);
            Image back = Draw(root, fill!, new Color(0.16f, 0.22f, 0.42f, 0.88f), 0f, 0f, 0f), rim = Draw(root, edge!, Tint(killer ?? victim), 0f, 0f, 0f);
            if (killer != null) { Slime(root, killer, x, null); x += 62f; }
            bool pushed = hit.Fall != Fall.No && killer != null && hit.Tool != null, fell = hit.Fall != Fall.No && !pushed;
            Sprite sign = pushed ? hit.Tool! : hit.Fall switch { Fall.Water => drop!, Fall.Space => moon!, Fall.Away => away!, _ => hit.Tool ?? cross! };
            Color tint = pushed ? Color.white : hit.Fall switch { Fall.Water => new Color(0.45f, 0.8f, 1f), Fall.Space => new Color(1f, 0.89f, 0.5f), _ => Color.white };
            Image what = Draw(root, sign, tint, fell ? x + 3f : x - 6f, fell ? 44f : 62f, fell ? 44f : 62f);
            what.preserveAspect = true;
            x += 58f;
            if (pushed) { Draw(root, hit.Fall switch { Fall.Water => drop!, Fall.Space => moon!, _ => away! }, hit.Fall switch { Fall.Water => new Color(0.45f, 0.8f, 1f), Fall.Space => new Color(1f, 0.89f, 0.5f), _ => Color.white }, x, 40f, 40f); x += 44f; }
            Slime(root, victim, x, hit.Cause);
            foreach (var (who, how) in hit.Also) if (PlayerHandler.Get().GetPlayer(who) is { } next) { x += 50f; Slime(root, next, x, how); }
            x += 56f + 14f;
            root.sizeDelta = new Vector2(x, Height);
            foreach (Image whole in new[] { back, rim })
            {
                whole.type = Image.Type.Sliced;
                whole.rectTransform.anchorMin = Vector2.zero; whole.rectTransform.anchorMax = Vector2.one;
                whole.rectTransform.offsetMin = whole.rectTransform.offsetMax = Vector2.zero;
            }
            return root;
        }

        internal static void Face(RectTransform parent, Player player) { if (home == null) Build(); Slime(parent, player, 0f, null); }

        private static Color Tint(Player player) => player.Color != null && player.Color.HasProperty("_ShadowColor") ? player.Color.GetColor("_ShadowColor") : Color.white;

        /// <summary>The faces the game shows at the end of a round: a proud one, or a sad one that fits what happened.</summary>
        private static void Slime(RectTransform parent, Player player, float x, CauseOfDeath? cause)
        {
            if (faces == null) faces = Resources.FindObjectsOfTypeAll<HandleAbilitySelectUI>().FirstOrDefault(f => proud(f) is { Length: > 0 } && proud(f)[0] != null);
            Sprite? one = null;
            if (faces != null)
            {
                Sprite[] from = cause == null ? proud(faces) : sad(faces);
                int index = cause == null ? Mathf.Clamp(player.Kills - player.KillsAtStartOfRound - 1, 0, from.Length - 1) : Mathf.Clamp((int)cause.Value, 0, from.Length - 1);
                if (index < from.Length) one = from[index];
            }
            Image face = Draw(parent, one == null ? body! : Shapes.Small(one, player.Color, 128), one == null ? Tint(player) : Color.white, x, 56f, 56f);
            if (one == null) return;
            float wide = one.textureRect.width / one.textureRect.height; // the copy is square, the face is not
            face.rectTransform.localScale = new Vector3(Mathf.Min(1f, wide), Mathf.Min(1f, 1f / wide), 1f);
            face.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            face.rectTransform.anchoredPosition = new Vector2(x + 28f, 0f);
        }

        private static RectTransform Box(Transform parent, string name, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Draw(RectTransform parent, Sprite sprite, Color color, float x, float width, float height)
        {
            RectTransform rect = Box(parent, sprite.name, new Vector2(width, height));
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Build()
        {
            var made = new GameObject("kill feed", typeof(Canvas), typeof(CanvasScaler));
            UnityEngine.Object.DontDestroyOnLoad(made);
            Canvas canvas = made.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            CanvasScaler scale = made.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1920f, 1080f);
            scale.matchWidthOrHeight = 1f;
            home = (RectTransform)made.transform;
            Shapes.Capsule(192, 128, 9f, out Sprite inside, out Sprite outside);
            Sprite Stretch(Sprite s) => Sprite.Create(s.texture, new Rect(0f, 0f, 192f, 128f), new Vector2(0.5f, 0.5f), 100f * 128f / Height, 0, SpriteMeshType.FullRect, new Vector4(64f, 0f, 64f, 0f));
            fill = Stretch(inside);
            edge = Stretch(outside);
            body = Shapes.Disc(96, 0f, 0.14f);
            drop = Paint((x, y) => y > 0.05f ? Mathf.Max(Mathf.Abs(x) * 1.05f - (0.62f - y) * 0.62f, -9f) : new Vector2(x, y + 0.2f).magnitude - 0.52f, 0.13f);
            moon = Paint((x, y) => Mathf.Max(new Vector2(x + 0.04f, y).magnitude - 0.78f, 0.62f - new Vector2(x - 0.34f, y - 0.2f).magnitude), 0.13f);
            away = Paint((x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(x - y) * 0.7071f - 0.16f, Mathf.Abs(x + y) * 0.7071f - 0.72f), Mathf.Max(Mathf.Max(x, y) - 0.7f, 0.25f - x - y)), 0.13f);
            cross = Paint((x, y) => Mathf.Min(Bar(x, y, 1f), Bar(x, y, -1f)), 0.13f);
        }

        private static float Bar(float x, float y, float side)
        {
            float along = (x + side * y) * 0.7071f, across = (x - side * y) * 0.7071f;
            return Mathf.Max(Mathf.Abs(along) - 0.7f, Mathf.Abs(across) - 0.15f);
        }

        /// <summary>White with a black outline. The function says how far a point is outside, on a field from -1 to 1.</summary>
        private static Sprite Paint(Func<float, float, float> outside, float outline)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = outside((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f) * size / 2f;
                    byte light = (byte)(255 * Mathf.Clamp01(0.5f - d));
                    pixels[y * size + x] = new Color32(light, light, light, (byte)(255 * Mathf.Clamp01(0.5f - d + outline * size / 2f)));
                }
            return Shapes.Make(pixels, size, size);
        }
    }
}
