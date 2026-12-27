using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameImprovements.Online
{
    /// <summary>
    /// Your friends and what they're up to, the page to add somebody, and the card for an invite that came in. Works
    /// with mouse, keys and controller.
    /// </summary>
    internal static class FriendList
    {
        private const int Rows = 5;
        private static readonly Color Sky = new Color32(92, 184, 255, 255), Deep = new Color32(16, 74, 120, 255), Sun = new Color32(255, 146, 43, 255), Pale = new Color32(222, 243, 255, 255), Rose = new Color32(255, 107, 107, 255);

        private sealed class Row { internal GameObject Whole = null!; internal TextMeshProUGUI Name = null!, State = null!; internal Image Body = null!, Face = null!; internal Tap Main = null!, Wave = null!; internal float Hop; }
        private sealed class Field { internal Image Back = null!; internal TextMeshProUGUI Words = null!; internal Tap Do = null!; }

        private static GameObject? canvas;
        private static GameObject list = null!, people = null!, adding = null!, card = null!;
        private static TextMeshProUGUI title = null!, empty = null!, asks = null!, news = null!;
        private static Tap close = null!, more = null!, yes = null!, no = null!, add = null!, edit = null!, back = null!;
        private static Image askBody = null!, askFace = null!;
        private static Field code = null!, theirs = null!, own = null!;
        private static Sprite slime = null!, awake = null!, asleep = null!;
        private static readonly Transform[] pair = new Transform[2];
        private static readonly List<Row> rows = new List<Row>();
        private static List<Buddy> friends = new List<Buddy>();
        private static float looked, newsUntil;
        private static int page, at, openedAt, closedAt = -10;
        private static bool keys, onWave, menuOff, editing, adds, naming, copied;
        private static string scene = "", typed = "", newName = "";
        private static Keyboard? hears;
        private static readonly Dictionary<ulong, float> waved = new Dictionary<ulong, float>();

        /// <summary>Tests bring their own, so they never touch what somebody copied.</summary>
        internal static System.Func<string> Paste = () => GUIUtility.systemCopyBuffer ?? "";
        internal static System.Action<string> Copy = text => GUIUtility.systemCopyBuffer = text;

        internal static bool IsOpen { get; private set; }
        /// <summary>The screen behind doesn't get keys while the list is open, nor the key that closes it.</summary>
        private static bool Busy => IsOpen || Time.frameCount <= closedAt + 1;

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(NoSelecting));
            harmony.PatchAll(typeof(NoJoining));
            harmony.PatchAll(typeof(NoLeaving));
            Stage.Every("friend list", Tick);
        }

        internal static void Open()
        {
            if (Busy || !Invites.InMenus) return;
            Build();
            IsOpen = true;
            openedAt = Time.frameCount;
            scene = SceneManager.GetActiveScene().name;
            page = at = 0;
            keys = onWave = editing = false;
            looked = -100f;
            Turn(false);
            AudioManager.Get()?.Play("navigateMenu2");
        }

        internal static void Close()
        {
            if (!IsOpen) return;
            Turn(false);
            IsOpen = false;
            closedAt = Time.frameCount;
        }

        /// <summary>From the list to the page for adding somebody, or back.</summary>
        private static void Turn(bool toAdding)
        {
            if (naming) Named();
            adds = toAdding;
            typed = "";
            copied = editing = false;
            newsUntil = 0f;
            if (hears != null) hears.onTextInput -= Type;
            hears = toAdding ? Keyboard.current : null;
            if (hears != null) hears.onTextInput += Type;
        }

        private static Buddy? At(int row) => page * Rows + row is var which && which < friends.Count ? friends[which] : null;

        private static void Tick()
        {
            if (IsOpen && (!Invites.InMenus || SceneManager.GetActiveScene().name != scene)) Close();
            if (Busy != menuOff)
            {
                menuOff = Busy;
                if (menuOff) MenuInputHandler.Disable(); else MenuInputHandler.Enable();
            }
            bool asked = Invites.Waiting != null && Invites.InMenus && !IsOpen;
            if (asked) Build();
            if (canvas == null) return;
            canvas.SetActive(IsOpen || asked);
            list.SetActive(IsOpen);
            card.SetActive(asked);
            if (asked)
            {
                asks.text = Invites.Waiting!.Value.Name + " wants to play!";
                askBody.color = Buddies.ToColor(Buddies.Mine?.Find(Invites.Waiting.Value.Id)?.Color ?? 0x7DE86B);
                askBody.transform.parent.localScale = Bounce(Time.unscaledTime * 1.6f);
                yes.Color(Sun, Deep, Color.white);
                no.Color(Pale, Deep, Deep);
            }
            if (!IsOpen) return;
            people.SetActive(!adds);
            adding.SetActive(adds);
            if (Time.unscaledTime - looked > 0.5f)
            {
                looked = Time.unscaledTime;
                ulong asking = Invites.Waiting?.Id ?? 0, marked = at < friends.Count ? friends[at].Id : 0;
                friends = Buddies.Mine is not { } mine ? new List<Buddy>() : mine.Friends.OrderByDescending(b => b.Id == asking).ThenByDescending(b => Invites.IsHere(b.Id)).ThenByDescending(mine.Here)
                    .ThenByDescending(b => b.Asking).ThenByDescending(b => mine.Here(b) ? 0 : b.Seen).ThenBy(b => b.Name, System.StringComparer.OrdinalIgnoreCase).ToList();
                if (keys && friends.FindIndex(b => b.Id == marked) is var now && now >= 0) { at = now; page = at / Rows; }
            }
            if (Time.frameCount > openedAt + 1) Keys();
            if (!IsOpen) return;
            if (adds) DrawAdding(); else Draw();
            close.Color(Pale, Deep, Deep);
        }

        private static int Pages => Mathf.Max(1, (friends.Count + Rows - 1) / Rows);
        private static bool Around(Buddy b) => Buddies.Mine!.Here(b) && !Invites.IsHere(b.Id);
        private static bool CanJoin(Buddy b) => Around(b) && b.Room != 0 && b.Room != Invites.MyRoom() && b.Doing == Doing.Picking;

        private static void Keys()
        {
            Keyboard k = Keyboard.current;
            bool Pad(System.Func<Gamepad, bool> what) => Gamepad.all.Any(what);
            if (k != null && k.escapeKey.wasPressedThisFrame || Pad(p => p.buttonEast.wasPressedThisFrame))
            {
                AudioManager.Get()?.Play("return");
                if (naming) naming = false; else if (adds) Turn(false); else if (editing) editing = false; else Close();
                return;
            }
            if (adds)
            {
                bool ctrl = k != null && (k.ctrlKey.isPressed || k.leftMetaKey.isPressed || k.rightMetaKey.isPressed);
                if (ctrl && k!.vKey.wasPressedThisFrame || Pad(p => p.buttonNorth.wasPressedThisFrame)) { if (!naming) TakePasted(); }
                else if (Pad(p => p.buttonWest.wasPressedThisFrame)) GiveCode();
                else if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) || Pad(p => p.buttonSouth.wasPressedThisFrame)) { if (naming) Named(); else if (typed != "") TryCode(); }
                return;
            }
            if (Pad(p => p.buttonNorth.wasPressedThisFrame)) { Turn(true); AudioManager.Get()?.Play("navigateMenu2"); return; }
            int step = (k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) || Pad(p => p.dpad.down.wasPressedThisFrame || p.leftStick.down.wasPressedThisFrame) ? 1 : 0)
                - (k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) || Pad(p => p.dpad.up.wasPressedThisFrame || p.leftStick.up.wasPressedThisFrame) ? 1 : 0);
            bool side = k != null && (k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)
                || Pad(p => p.dpad.left.wasPressedThisFrame || p.dpad.right.wasPressedThisFrame || p.leftStick.left.wasPressedThisFrame || p.leftStick.right.wasPressedThisFrame);
            bool press = k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || Pad(p => p.buttonSouth.wasPressedThisFrame);
            if (friends.Count == 0) { if (press) Turn(true); return; }
            if (step == 0 && !side && !press) return;
            if (!keys) { keys = true; at = page * Rows; if (!press) return; }
            else if (step != 0) { at = (at + step + friends.Count) % friends.Count; onWave = false; }
            else if (side) onWave = !onWave;
            AudioManager.Get()?.Play("navigateMenu");
            at = Mathf.Min(at, friends.Count - 1);
            page = at / Rows;
            if (press) { if (onWave && Around(friends[at])) Wave(friends[at]); else Main(friends[at]); }
        }

        private static void Main(Buddy b)
        {
            if (editing) { Buddies.Mine!.Remove(b.Id); looked = -100f; AudioManager.Get()?.Play("decline"); return; }
            if (!Around(b)) return;
            if (Invites.Waiting is { } w && w.Id == b.Id) Invites.Join(w.Room, w.Id);
            else if (CanJoin(b)) Invites.Knock(b);
            else if (b.Doing != Doing.Playing) Invites.Invite(b.Id);
        }

        private static void Wave(Buddy b)
        {
            if (waved.TryGetValue(b.Id, out float last) && Time.unscaledTime - last < 3f) return;
            waved[b.Id] = Time.unscaledTime;
            Buddies.Mine!.Wave(b);
            if (Enumerable.Range(0, Rows).FirstOrDefault(i => At(i) == b) is var which && At(which) == b) rows[which].Hop = 1f;
            AudioManager.Get()?.Play("navigateMenu2");
        }

        // ---- adding somebody

        private static void Type(char c)
        {
            if (!adds) return;
            Keyboard? k = Keyboard.current;
            if (k != null && (k.ctrlKey.isPressed || k.leftMetaKey.isPressed || k.rightMetaKey.isPressed)) return;
            if (naming) { newName = c == '\b' ? newName.Substring(0, Mathf.Max(0, newName.Length - 1)) : char.IsControl(c) || newName.Length >= 18 ? newName : newName + c; return; }
            newsUntil = 0f;
            if (c == '\b') { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); return; }
            typed = Code.Clean(typed + c);
            if (typed.Length > Code.Length) typed = typed.Substring(0, Code.Length);
        }

        private static void TakePasted()
        {
            typed = Code.Find(Paste());
            if (typed == "") { Say("nothing copied yet"); return; }
            TryCode();
        }

        private static void GiveCode()
        {
            if (Buddies.Mine is not { } mine) return;
            mine.Share();
            Copy(Code.Pretty(mine.Code));
            copied = true;
            Say("copied! send it to your friend");
            AudioManager.Get()?.Play("accept");
        }

        private static void TryCode()
        {
            if (Buddies.Mine is not { } mine) { Say("not connected yet, try again in a moment"); return; }
            Crew.Reply reply = mine.Add(typed);
            AudioManager.Get()?.Play(reply == Crew.Reply.Added ? "accept" : "decline");
            Say(reply switch
            {
                Crew.Reply.Added => "added! they show up as soon as they're in bopl",
                Crew.Reply.Already => "that friend is already on your list",
                Crew.Reply.Own => "that's your own code",
                _ => typed.Length < Code.Length ? "a code has 12 letters" : "there's a typo in that code",
            });
            if (reply != Crew.Reply.Typo) typed = "";
            looked = -100f;
        }

        private static void Named() { naming = false; Buddies.Mine?.Rename(newName); }
        private static void Say(string what) { news.text = what; newsUntil = Time.unscaledTime + 5f; }

        private static void DrawAdding()
        {
            Crew? mine = Buddies.Mine;
            title.text = "add a friend";
            back.Color(Pale, Deep, Deep);
            bool blink = Time.unscaledTime % 1f < 0.5f;
            code.Words.text = mine == null ? "connecting..." : Code.Pretty(mine.Code);
            code.Do.Text = copied ? "copied!" : "copy";
            code.Do.Color(copied ? Sky : Sun, Deep, copied ? Deep : Color.white);
            bool full = typed.Length == Code.Length;
            theirs.Words.text = typed == "" ? "type or paste it" : Code.Pretty(typed) + (blink && !full && !naming ? "_" : "");
            theirs.Words.alpha = typed == "" ? 0.5f : 1f;
            theirs.Do.Text = typed == "" ? "paste" : "add";
            theirs.Do.Color(full ? Sun : Pale, Deep, full ? Color.white : Deep);
            own.Words.text = naming ? newName + (blink ? "_" : "") : mine?.Name ?? "";
            own.Do.Text = naming ? "done" : "change";
            own.Do.Color(naming ? Sun : Pale, Deep, naming ? Color.white : Deep);
            news.alpha = Mathf.Clamp01((newsUntil - Time.unscaledTime) * 3f);
        }

        // ---- the list

        private static Vector3 Bounce(float t) { float s = Mathf.Sin(t * Mathf.PI * 2f) * 0.035f; return new Vector3(1f - s, 1f + s, 1f); }

        private static void Draw()
        {
            title.text = "friends";
            page = Mathf.Min(page, Pages - 1);
            for (int i = 0; i < Rows; i++)
            {
                Row row = rows[i];
                Buddy? b = At(i);
                row.Whole.SetActive(b != null);
                if (b == null) continue;
                Crew mine = Buddies.Mine!;
                bool here = Invites.IsHere(b.Id), on = here || mine.Here(b), around = Around(b), join = CanJoin(b) || Invites.Waiting?.Id == b.Id, sent = Invites.JustSent(b.Id), marked = keys && at == page * Rows + i;
                bool free = around && (join || b.Doing != Doing.Playing), hi = waved.TryGetValue(b.Id, out float last) && Time.unscaledTime - last < 3f;
                row.Name.text = b.Name == "" ? "new friend" : b.Name;
                row.State.text = Buddies.About(mine, b);
                row.Name.alpha = on || b.Asking ? 1f : 0.65f;
                row.State.alpha = on || b.Asking ? 1f : 0.65f;
                Color tint = Buddies.ToColor(b.Color);
                row.Body.color = on ? tint : Color.Lerp(tint, Sky, 0.55f);
                row.Face.sprite = on ? awake : asleep;
                row.Face.color = new Color(1f, 1f, 1f, on ? 1f : 0.6f);
                row.Hop = Mathf.MoveTowards(row.Hop, 0f, Time.unscaledDeltaTime * 2f);
                Transform whole = row.Body.transform.parent;
                whole.localScale = on ? Bounce(Time.unscaledTime * 0.7f + i * 0.23f) : Bounce(Time.unscaledTime * 0.2f + i * 0.23f);
                ((RectTransform)whole).anchoredPosition = new Vector2(-405f, -36f + Mathf.Abs(Mathf.Sin(row.Hop * Mathf.PI * 2f)) * 16f);
                row.Main.Show(editing || free);
                row.Wave.Show(!editing && around);
                bool onIt = marked && onWave && around;
                row.Wave.Marked = onIt;
                row.Main.Marked = marked && !onIt;
                row.Wave.Text = hi ? "hi!" : "wave";
                row.Main.Text = editing ? "remove" : join ? Invites.Knocking(b.Id) ? "..." : "join" : sent ? "sent!" : "invite";
                Color main = editing ? Rose : join ? Sun : sent ? Sky : row.Main.Marked ? Sun : Pale;
                row.Main.Color(main, Deep, main == Sun || main == Rose ? Color.white : Deep);
                row.Wave.Color(onIt ? Sun : hi ? Sky : Pale, Deep, onIt ? Color.white : Deep);
            }
            empty.gameObject.SetActive(friends.Count == 0);
            if (friends.Count == 0) empty.text = Buddies.Mine == null ? "connecting..." : "nobody here yet\nadd a friend, or play with somebody\nand they show up by themselves";
            for (int i = 0; i < 2; i++) pair[i].localScale = Vector3.Scale(Bounce(Time.unscaledTime * 0.7f + i * 0.4f), new Vector3(i == 0 ? 1f : -1f, 1f, 1f));
            more.Show(Pages > 1);
            more.Text = $"{page + 1}/{Pages}";
            more.Color(Pale, Deep, Deep);
            add.Color(Sun, Deep, Color.white);
            edit.Show(friends.Count > 0);
            edit.Text = editing ? "done" : "edit";
            edit.Color(editing ? Sky : Pale, Deep, Deep);
        }

        private static void Slime(Transform parent, Vector2 where, float size, out Image body, out Image face)
        {
            Transform whole = Put(parent, "slime", where, Vector2.one * size).transform;
            ((RectTransform)whole).pivot = new Vector2(0.5f, 0.1f); // it squashes towards the ground
            body = Plate(whole, "body", Vector2.zero, Vector2.one * size, slime, Color.white);
            face = Plate(whole, "face", Vector2.zero, Vector2.one * size, awake, Color.white);
            foreach (Image i in new[] { body, face })
            {
                i.type = Image.Type.Simple;
                i.raycastTarget = false;
                i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                i.rectTransform.anchoredPosition = Vector2.zero;
            }
        }

        private static Field Ask(string what, float y, Sprite pill, Sprite pillEdge, Sprite panel, Sprite panelEdge, System.Action act)
        {
            Words(adding.transform, what, new Vector2(-105f, y + 66f), new Vector2(620f, 44f), 32f, TextAlignmentOptions.Left);
            var made = new Field { Back = Plate(adding.transform, "back", new Vector2(-105f, y), new Vector2(640f, 88f), panel, Pale) };
            Plate(adding.transform, "back edge", new Vector2(-105f, y), new Vector2(640f, 88f), panelEdge, Deep).raycastTarget = false;
            made.Words = Words(adding.transform, "", new Vector2(-105f, 2f + y), new Vector2(570f, 70f), 46f, TextAlignmentOptions.Center);
            made.Do = Tap.Make(adding.transform, "do " + what, pill, pillEdge, new Vector2(330f, y), new Vector2(200f, 84f), title, 40f, act);
            return made;
        }

        private static void Build()
        {
            if (canvas != null) return;
            rows.Clear();
            canvas = new GameObject("friends in bopl", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.SetActive(false); // until the first time it's filled in
            Object.DontDestroyOnLoad(canvas);
            Canvas surface = canvas.GetComponent<Canvas>();
            surface.renderMode = RenderMode.ScreenSpaceOverlay;
            surface.sortingOrder = 31000;
            surface.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            Shapes.Capsule(384, 128, 15f, out Sprite pill, out Sprite pillEdge);
            Shapes.Capsule(128, 128, 15f, out Sprite dot, out Sprite dotEdge);
            Shapes.Card(160, 10f, out Sprite panel, out Sprite panelEdge);
            Shapes.Card(86, 7f, out Sprite box, out Sprite boxEdge);
            Shapes.Slime(192, false, out slime, out awake);
            Shapes.Slime(192, true, out _, out asleep);

            list = new GameObject("list", typeof(RectTransform));
            list.transform.SetParent(canvas.transform, false);
            Image shade = Plate(list.transform, "shade", Vector2.zero, new Vector2(6000f, 3000f), null, new Color(0f, 0.08f, 0.2f, 0.5f));
            shade.gameObject.AddComponent<Outside>();
            Plate(list.transform, "panel", Vector2.zero, new Vector2(1000f, 920f), panel, Sky);
            Plate(list.transform, "edge", Vector2.zero, new Vector2(1000f, 920f), panelEdge, Deep).raycastTarget = false;
            title = Words(list.transform, "friends", new Vector2(0f, 388f), new Vector2(560f, 90f), 62f, TextAlignmentOptions.Center);
            close = Tap.Make(list.transform, "close", dot, dotEdge, new Vector2(425f, 388f), new Vector2(76f, 76f), title, 46f, () => { AudioManager.Get()?.Play("return"); Close(); });
            close.Text = "x";

            people = Put(list.transform, "people", Vector2.zero, Vector2.zero);
            more = Tap.Make(people.transform, "more", pill, pillEdge, new Vector2(-388f, 388f), new Vector2(150f, 66f), title, 34f, () => { page = (page + 1) % Pages; at = page * Rows; AudioManager.Get()?.Play("navigateMenu"); });
            empty = Words(people.transform, "", new Vector2(0f, -40f), new Vector2(860f, 200f), 42f, TextAlignmentOptions.Center);
            for (int i = 0; i < 2; i++)
            {
                Slime(empty.transform, new Vector2(-70f + i * 140f, 130f), 130f, out Image body, out Image face);
                body.color = Buddies.ToColor(i == 0 ? 0x7DE86B : 0xFF9AD5);
                if (i == 1) face.transform.parent.localScale = new Vector3(-1f, 1f, 1f);
                pair[i] = body.transform.parent;
            }
            for (int i = 0; i < Rows; i++)
            {
                int mine = i;
                var row = new Row { Whole = Put(people.transform, "friend " + i, new Vector2(0f, 268f - i * 122f), Vector2.zero) };
                Slime(row.Whole.transform, new Vector2(-405f, -36f), 92f, out row.Body, out row.Face);
                row.Name = Words(row.Whole.transform, "", new Vector2(-138f, 18f), new Vector2(400f, 58f), 42f, TextAlignmentOptions.Left);
                row.State = Words(row.Whole.transform, "", new Vector2(-138f, -28f), new Vector2(400f, 40f), 27f, TextAlignmentOptions.Left);
                row.Wave = Tap.Make(row.Whole.transform, "wave", pill, pillEdge, new Vector2(150f, 0f), new Vector2(152f, 74f), title, 34f, () => { if (At(mine) is { } b) Wave(b); });
                row.Main = Tap.Make(row.Whole.transform, "main", pill, pillEdge, new Vector2(346f, 0f), new Vector2(206f, 82f), title, 40f, () => { if (At(mine) is { } b) Main(b); });
                rows.Add(row);
            }
            add = Tap.Make(people.transform, "add", pill, pillEdge, new Vector2(0f, -378f), new Vector2(330f, 92f), title, 46f, () => { Turn(true); AudioManager.Get()?.Play("navigateMenu2"); });
            add.Text = "add friend";
            edit = Tap.Make(people.transform, "edit", pill, pillEdge, new Vector2(374f, -378f), new Vector2(150f, 70f), title, 34f, () => { editing = !editing; AudioManager.Get()?.Play("navigateMenu"); });

            adding = Put(list.transform, "adding", Vector2.zero, Vector2.zero);
            back = Tap.Make(adding.transform, "back", pill, pillEdge, new Vector2(-388f, 388f), new Vector2(150f, 66f), title, 34f, () => { Turn(false); AudioManager.Get()?.Play("return"); });
            back.Text = "back";
            code = Ask("your code, give it to a friend", 190f, pill, pillEdge, box, boxEdge, GiveCode);
            theirs = Ask("a friend's code", -10f, pill, pillEdge, box, boxEdge, () => { if (naming) Named(); if (typed == "") TakePasted(); else TryCode(); });
            own = Ask("your name", -210f, pill, pillEdge, box, boxEdge, () => { if (naming) { Named(); return; } newName = Buddies.Mine?.Name ?? ""; naming = Buddies.Mine != null; });
            news = Words(adding.transform, "", new Vector2(0f, -352f), new Vector2(900f, 70f), 38f, TextAlignmentOptions.Center);

            card = new GameObject("invite", typeof(RectTransform));
            card.transform.SetParent(canvas.transform, false);
            RectTransform place = (RectTransform)card.transform;
            place.anchorMin = place.anchorMax = new Vector2(0.5f, 0f);
            place.anchoredPosition = new Vector2(0f, 170f);
            Plate(card.transform, "panel", Vector2.zero, new Vector2(900f, 230f), panel, Sky);
            Plate(card.transform, "edge", Vector2.zero, new Vector2(900f, 230f), panelEdge, Deep).raycastTarget = false;
            Slime(card.transform, new Vector2(-330f, -62f), 150f, out askBody, out askFace);
            asks = Words(card.transform, "", new Vector2(80f, 48f), new Vector2(620f, 70f), 44f, TextAlignmentOptions.Center);
            yes = Tap.Make(card.transform, "yes", pill, pillEdge, new Vector2(-40f, -42f), new Vector2(230f, 84f), title, 44f, () => { if (Invites.Waiting is { } w) Invites.Join(w.Room, w.Id); });
            yes.Text = "join";
            no = Tap.Make(card.transform, "no", pill, pillEdge, new Vector2(210f, -42f), new Vector2(230f, 84f), title, 44f, Invites.Refuse);
            no.Text = "no";
        }

        private static Image Plate(Transform parent, string name, Vector2 at, Vector2 size, Sprite? look, Color color)
        {
            Image made = Put(parent, name, at, size).AddComponent<Image>();
            made.sprite = look;
            if (look != null) made.type = Image.Type.Sliced;
            made.color = color;
            return made;
        }

        private static TextMeshProUGUI Words(Transform parent, string text, Vector2 at, Vector2 size, float big, TextAlignmentOptions side)
        {
            TextMeshProUGUI made = Put(parent, "words", at, size).AddComponent<TextMeshProUGUI>();
            if (Note.Plain() is { } font) made.font = font;
            made.text = text;
            made.richText = false; // names may hold anything
            made.enableWordWrapping = false;
            made.enableAutoSizing = true;
            made.fontSizeMin = big * 0.6f;
            made.fontSizeMax = made.fontSize = big;
            made.overflowMode = TextOverflowModes.Ellipsis;
            made.alignment = side;
            made.color = Deep;
            made.raycastTarget = false;
            return made;
        }

        private static GameObject Put(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var made = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)made.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return made;
        }

        /// <summary>A click next to the list closes it.</summary>
        private sealed class Outside : MonoBehaviour, IPointerClickHandler { public void OnPointerClick(PointerEventData eventData) => Close(); }

        [HarmonyPatch(typeof(CharacterSelectBox), "Update")]
        private static class NoSelecting { private static bool Prefix() => !Busy; }

        [HarmonyPatch(typeof(CharSelectClickToJoin), "LateUpdate")]
        private static class NoJoining { private static bool Prefix() => !Busy; }

        /// <summary>That screen has to keep running for the others in the lobby, it just mustn't hear Escape. It only listens while nobody uses the keyboard.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), "Update")]
        private static class NoLeaving
        {
            private static void Prefix(out bool? __state)
            {
                __state = Busy ? CharacterSelectBox.keyboardMouseIsOccupied : (bool?)null;
                if (Busy) CharacterSelectBox.keyboardMouseIsOccupied = true;
            }
            private static void Finalizer(bool? __state) { if (__state is { } before) CharacterSelectBox.keyboardMouseIsOccupied = before; }
        }
    }
}
