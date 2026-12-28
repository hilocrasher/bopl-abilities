using System.Collections.Generic;
using System.Linq;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GameImprovements.Core.Paper;

namespace GameImprovements.Online
{
    /// <summary>How good the connection to every friend is, in the corner during an online match, and whom everybody is waiting for when it stops.</summary>
    internal static class Signal
    {
        private const float Gone = 10f; // after that the game itself gives up on somebody

        private sealed class Row { internal GameObject Whole = null!; internal Image Dot = null!; internal readonly Image[] Bars = new Image[4]; internal TextMeshProUGUI Ms = null!; internal float Smooth = -1f; }

        private static readonly AccessTools.FieldRef<Host, List<Client>> clients = AccessTools.FieldRefAccess<Host, List<Client>>("clients");
        private static readonly AccessTools.FieldRef<Host, float> halted = AccessTools.FieldRefAccess<Host, float>("timeSpentHalted");
        private static readonly List<Row> rows = new List<Row>();
        private static GameObject? canvas;
        private static GameObject wait = null!;
        private static TextMeshProUGUI whom = null!;
        private static Host? host;
        private static float looked;

        /// <summary>Tests bring their own: name, how long nothing came, ping in milliseconds.</summary>
        internal static System.Func<List<(int id, string name, float quiet, float ping)>> People = Real;
        internal static System.Func<float> Stopped = () => host == null ? 0f : halted(host);
        internal static string Says => wait != null && wait.activeSelf ? whom.text : "";
        internal static bool Visible => canvas != null && canvas.activeSelf;

        internal static void Install(Harmony harmony)
        {
            Stage.Every("signal", Tick);
            foreach (string news in new[] { "OnLobbyMemberLeaveCallback", "OnLobbyMemberDisconnectedCallback", "OnLobbyMemberJoinedCallback" })
                harmony.Patch(AccessTools.Method(typeof(SteamManager), news), prefix: new HarmonyMethod(typeof(Signal), news.Contains("Joined") ? nameof(Joined) : news.Contains("Leave") ? nameof(Left) : nameof(Dropped)));
        }

        internal static string Told { get; private set; } = ""; // for tests

        private static void Joined(Steamworks.Data.Lobby __0, Steamworks.Friend __1) => Tell(__0, __1, "joined");
        private static void Left(Steamworks.Data.Lobby __0, Steamworks.Friend __1) => Tell(__0, __1, "left");
        private static void Dropped(Steamworks.Data.Lobby __0, Steamworks.Friend __1) => Tell(__0, __1, "lost the connection");

        private static void Tell(Steamworks.Data.Lobby lobby, Steamworks.Friend friend, string what)
        {
            try
            {
                if (!Options.Signal || SteamManager.instance == null || SteamManager.instance.currentLobby.Id.Value != lobby.Id.Value) return;
                Told = $"{Named(friend.Name)} {what}";
                Note.Show(Told, 3f);
            }
            catch (System.Exception e) { Plugin.Once("signal news", e); } // only a message, so the lobby goes on either way
        }

        /// <summary>A name in the letters the game's font has.</summary>
        internal static string Named(string? name)
        {
            TMP_FontAsset? font = Note.Font();
            string kept = new string((name ?? "").ToLower().Where(c => c == ' ' || font == null || font.HasCharacter(c, true)).ToArray()).Trim();
            return kept.Length == 0 ? "a friend" : kept.Length > 18 ? kept.Substring(0, 18).Trim() : kept;
        }

        private static List<(int, string, float, float)> Real()
        {
            if (host == null && Time.unscaledTime - looked > 1f) { looked = Time.unscaledTime; host = Object.FindObjectOfType<Host>(); }
            var list = new List<(int, string, float, float)>();
            if (host == null || clients(host) is not { } all) return list;
            foreach (Client c in all) list.Add((c.PlayerId, c.steamConnection?.steamName ?? "", Time.unscaledTime - c.inputReceivedTimeStamp, (float)c.ping));
            return list;
        }

        /// <summary>Four bars: great, fine, noticeable, bad.</summary>
        internal static int Bars(float ping) => ping < 0f ? 0 : ping < 70f ? 4 : ping < 130f ? 3 : ping < 220f ? 2 : 1;

        private static void Tick()
        {
            bool playing = GameLobby.isOnlineGame && !GameSession.inMenus && !GameLobby.isPlayingAReplay;
            var people = playing ? People() : new List<(int id, string name, float quiet, float ping)>();
            bool show = people.Count > 0;
            if (canvas == null) { if (!show) return; Build(); }
            if (canvas!.activeSelf != show) canvas.SetActive(show);
            if (!show) return;
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                bool used = Options.Signal && i < people.Count && !Extras.Board.Visible && !Extras.Board.Shopping() && !Extras.FinalKill.Playing;
                if (row.Whole.activeSelf != used) row.Whole.SetActive(used);
                if (!used) continue;
                var (id, _, quiet, ping) = people[i];
                bool lost = quiet > 0.6f;
                row.Smooth = row.Smooth < 0f || ping < 0f ? ping : Mathf.Lerp(row.Smooth, ping, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
                int bars = lost ? 0 : Bars(row.Smooth);
                Color tint = bars >= 3 ? new Color32(126, 232, 107, 255) : bars == 2 ? new Color32(255, 200, 60, 255) : (Color)Rose;
                for (int b = 0; b < 4; b++) row.Bars[b].color = b < bars ? tint : new Color(1f, 1f, 1f, 0.28f);
                Player player = PlayerHandler.Get().GetPlayer(id);
                row.Dot.color = player?.Color != null && player.Color.HasProperty("_ShadowColor") ? player.Color.GetColor("_ShadowColor") : Color.white;
                string ms = lost ? "..." : ping < 0f ? "" : Mathf.RoundToInt(row.Smooth) + " ms";
                if (row.Ms.text != ms) row.Ms.text = ms;
            }
            var (_, name, slowest, _) = people.OrderByDescending(p => p.quiet).First();
            bool waiting = Stopped() > 0.8f && slowest > 0.8f;
            if (wait.activeSelf != waiting) wait.SetActive(waiting);
            if (!waiting) return;
            int left = Mathf.Max(0, Mathf.CeilToInt(Gone - slowest));
            string text = $"waiting for {Named(name)}... {left}";
            if (whom.text != text) whom.text = text;
        }

        private static void Build()
        {
            canvas = Page("bopl signal", 28000);
            Object.DontDestroyOnLoad(canvas);
            Shapes.Card(100, 8f, out Sprite pill, out Sprite pillEdge);
            Shapes.Capsule(128, 128, 15f, out Sprite dot, out Sprite dotEdge);
            var corner = (RectTransform)Put(canvas.transform, "corner", Vector2.zero, Vector2.zero).transform;
            corner.anchorMin = corner.anchorMax = new Vector2(0f, 1f);
            corner.anchoredPosition = new Vector2(98f, -14f); // next to the picture Steam has for you
            for (int i = 0; i < 3; i++)
            {
                var row = new Row { Whole = Put(corner, "friend " + i, new Vector2(0f, -22f - i * 44f), Vector2.zero) };
                row.Dot = Plate(row.Whole.transform, "slime", new Vector2(14f, 0f), new Vector2(26f, 26f), dot, Color.white);
                Plate(row.Whole.transform, "rim", new Vector2(14f, 0f), new Vector2(26f, 26f), dotEdge, Deep).raycastTarget = false;
                for (int b = 0; b < 4; b++)
                {
                    float tall = 9f + b * 6f;
                    Plate(row.Whole.transform, "shade", new Vector2(42f + b * 11f, -14f + tall / 2f), new Vector2(11f, tall + 4f), null, new Color(0.05f, 0.2f, 0.35f, 0.75f)).raycastTarget = false;
                    row.Bars[b] = Plate(row.Whole.transform, "bar", new Vector2(42f + b * 11f, -14f + tall / 2f), new Vector2(7f, tall), null, Color.white);
                    row.Bars[b].raycastTarget = false;
                }
                row.Dot.raycastTarget = false;
                row.Ms = Words(row.Whole.transform, "", new Vector2(158f, 0f), new Vector2(130f, 34f), 24f, TextAlignmentOptions.Left);
                row.Ms.color = Color.white;
                row.Ms.alpha = 0.85f;
                rows.Add(row);
            }
            var top = (RectTransform)Put(canvas.transform, "wait", Vector2.zero, Vector2.zero).transform;
            top.anchorMin = top.anchorMax = new Vector2(0.5f, 1f);
            top.anchoredPosition = new Vector2(0f, -190f);
            wait = top.gameObject;
            Plate(top, "back", Vector2.zero, new Vector2(760f, 104f), pill, Pale).raycastTarget = false;
            Plate(top, "edge", Vector2.zero, new Vector2(760f, 104f), pillEdge, Deep).raycastTarget = false;
            whom = Words(top, "", Vector2.zero, new Vector2(690f, 70f), 44f, TextAlignmentOptions.Center);
            wait.SetActive(false);
        }
    }
}
