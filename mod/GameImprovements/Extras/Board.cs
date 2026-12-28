using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using GameImprovements.Core;
using GameImprovements.Online;
using HarmonyLib;
using Steamworks.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GameImprovements.Core.Paper;
using Color = UnityEngine.Color;
using Image = UnityEngine.UI.Image;

namespace GameImprovements.Extras
{
    /// <summary>How the match is going: wins, kills, deaths, the best streak and everybody's favorite weapon. In the exit menu and after every round.</summary>
    internal static class Board
    {
        internal sealed class Tally
        {
            internal int Wins, Kills, Deaths, Streak, Best;
            internal readonly Dictionary<string, int> With = new Dictionary<string, int>();
            internal readonly Dictionary<string, Sprite> Look = new Dictionary<string, Sprite>();
            internal string? Favorite => With.Count == 0 ? null : With.OrderByDescending(w => w.Value).First().Key;
        }

        private sealed class Row { internal GameObject Whole = null!; internal RectTransform Face = null!; internal TextMeshProUGUI[] Numbers = new TextMeshProUGUI[4]; internal Image Tool = null!; internal int Shows = -1; }

        private const string FreshKey = "gameimprovements_fresh";
        private static readonly string[] heads = { "wins", "kills", "deaths", "streak" };
        private static readonly Dictionary<int, Tally> all = new Dictionary<int, Tally>();
        private static readonly List<int[]> rounds = new List<int[]>();
        private static readonly List<Row> rows = new List<Row>();
        private static GameObject? canvas;
        private static RectTransform card = null!;
        private static Image back = null!, edge = null!;
        private static int fresh;
        private static bool inMenus = true, over;
        private static float endedAt;

        internal static bool Visible => canvas != null && canvas.activeSelf;
        internal static Tally Of(int player) => all.TryGetValue(player, out Tally t) ? t : all[player] = new Tally();

        internal static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(Ended));
            Stage.Every("board", Tick);
        }

        /// <summary>Told by the kill feed.</summary>
        internal static void Heard(Feed.Out hit, string? tool)
        {
            Tally victim = Of(hit.Victim);
            victim.Deaths++;
            victim.Streak = 0;
            if (hit.Killer == 0 || hit.Killer == hit.Victim) return;
            Tally killer = Of(hit.Killer);
            killer.Kills++;
            killer.Best = Mathf.Max(killer.Best, ++killer.Streak);
            if (tool == null || hit.Tool == null) return;
            killer.With[tool] = killer.With.TryGetValue(tool, out int n) ? n + 1 : 1;
            killer.Look[tool] = hit.Tool;
        }

        [HarmonyPatch(typeof(GameSessionHandler), "prepareNextlevel")]
        private static class Ended
        {
            private static void Postfix()
            {
                rounds.Add(PlayerHandler.Get().PlayerList().Where(p => p.WonThisRound).Select(p => p.Id).ToArray());
                over = true;
                endedAt = Time.unscaledTime;
                Count();
                Write();
            }
        }

        // ---- starting over: everybody counts the same rounds, so it doesn't matter when a friend's computer hears of it

        internal static void StartOver()
        {
            fresh = rounds.Count;
            if (GameLobby.isOnlineGame && SteamManager.LocalPlayerIsLobbyOwner) SteamManager.instance.currentLobby.SetData(FreshKey, fresh.ToString());
            Count();
            if (GameSessionHandler.HasGameEnded()) Write();
            Note.Show("the score starts over", 2.5f);
        }

        private static void Count()
        {
            foreach (Player player in PlayerHandler.Get().PlayerList())
                Of(player.Id).Wins = rounds.Skip(fresh).Count(r => r.Contains(player.Id));
        }

        /// <summary>The game's own number only changes when a round is over, so every computer changes it in the same moment.</summary>
        private static void Write()
        {
            if (fresh == 0) return;
            foreach (Player player in PlayerHandler.Get().PlayerList())
                if (player.GamesWon != Of(player.Id).Wins) AccessTools.Property(typeof(Player), nameof(Player.GamesWon)).SetValue(player, Of(player.Id).Wins);
        }

        private static void Watch()
        {
            if (!GameLobby.isOnlineGame || SteamManager.instance == null || !Steamworks.SteamClient.IsValid) return;
            Lobby lobby = SteamManager.instance.currentLobby;
            if (lobby.MemberCount < 1) return;
            string said = lobby.GetData(FreshKey) ?? "";
            if (SteamManager.LocalPlayerIsLobbyOwner) { if (GameSession.inMenus && said != "") lobby.SetData(FreshKey, ""); return; }
            if (GameSession.inMenus || !int.TryParse(said, out int from) || from == fresh || from > rounds.Count + 1) return;
            fresh = from;
            Count();
            if (GameSessionHandler.HasGameEnded()) Write(); // it only got here after the round
            Note.Show("the score starts over", 2.5f);
        }

        // ---- the card

        private static Func<bool>? shopping;

        /// <summary>The Ability Workshop needs the whole screen while somebody builds.</summary>
        internal static bool Shopping()
        {
            if (shopping == null)
            {
                Type? pages = AccessTools.TypeByName("AbilityWorkshop.Screens.Pages");
                var busy = pages == null ? null : AccessTools.PropertyGetter(pages, "Busy");
                shopping = busy == null ? () => false : (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), busy);
            }
            return shopping();
        }

        private static void Tick()
        {
            Maps.Look();
            if (GameSession.inMenus != inMenus)
            {
                inMenus = GameSession.inMenus;
                if (!inMenus) { all.Clear(); rounds.Clear(); fresh = 0; } // a new match
            }
            if (Time.frameCount % 20 == 0) Watch();
            if (over && !GameSessionHandler.HasGameEnded()) over = false;
            bool menu = SettingsPage.ExitMenu && !Front.Busy;
            bool score = over && !inMenus && !Shopping() && Options.Stats && !FinalKill.Playing && Time.unscaledTime - endedAt > 1.2f && WinnerTriangleCanvas.HasBeenSpawned
                && WinnerTriangleCanvas.instance.gameObject.activeInHierarchy && !Front.Busy;
            bool show = !inMenus && !GameLobby.isPlayingAReplay && (menu || score);
            if (canvas == null) { if (!show) return; Build(); }
            if (canvas!.activeSelf != show) { canvas.SetActive(show); if (show) foreach (Row row in rows) row.Shows = -1; }
            if (!show) return;
            card.anchorMin = card.anchorMax = card.pivot = menu ? new Vector2(0.5f, 1f) : new Vector2(0f, 1f);
            card.anchoredPosition = menu ? new Vector2(0f, -34f) : new Vector2(18f, -16f); // the winner leaves that corner free
            card.localScale = Vector3.one * (menu ? 1f : 0.78f);
            Draw();
        }

        private static void Draw()
        {
            List<Player> people = PlayerHandler.Get().PlayerList().OrderByDescending(p => Of(p.Id).Wins).ThenByDescending(p => Of(p.Id).Kills).Take(4).ToList();
            float height = 70f + people.Count * 68f;
            card.sizeDelta = back.rectTransform.sizeDelta = edge.rectTransform.sizeDelta = new Vector2(620f, height);
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                bool used = i < people.Count;
                if (row.Whole.activeSelf != used) row.Whole.SetActive(used);
                if (!used) continue;
                Player player = people[i];
                Tally tally = Of(player.Id);
                if (row.Shows != player.Id)
                {
                    row.Shows = player.Id;
                    foreach (Transform old in row.Face) UnityEngine.Object.Destroy(old.gameObject);
                    Feed.Face(row.Face, player);
                }
                int[] numbers = { tally.Wins, tally.Kills, tally.Deaths, tally.Best };
                for (int j = 0; j < 4; j++) row.Numbers[j].text = numbers[j].ToString();
                string? favorite = tally.Favorite;
                row.Tool.enabled = favorite != null;
                if (favorite != null) row.Tool.sprite = tally.Look[favorite];
            }
        }

        private static void Build()
        {
            canvas = Page("bopl board", 29000);
            UnityEngine.Object.DontDestroyOnLoad(canvas);
            Shapes.Card(160, 10f, out Sprite panel, out Sprite panelEdge);
            card = (RectTransform)Put(canvas.transform, "card", Vector2.zero, new Vector2(620f, 300f)).transform;
            back = Plate(card, "panel", Vector2.zero, card.sizeDelta, panel, Sky);
            edge = Plate(card, "edge", Vector2.zero, card.sizeDelta, panelEdge, Deep);
            back.raycastTarget = edge.raycastTarget = false;
            RectTransform Top(string name, float y)
            {
                var made = (RectTransform)Put(card, name, new Vector2(0f, y), Vector2.zero).transform;
                made.anchorMin = made.anchorMax = new Vector2(0.5f, 1f);
                return made;
            }
            float[] at = { -170f, -55f, 60f, 175f };
            Transform head = Top("heads", -36f);
            for (int j = 0; j < 4; j++) Words(head, heads[j], new Vector2(at[j], 0f), new Vector2(120f, 40f), 26f, TextAlignmentOptions.Center);
            for (int i = 0; i < 4; i++)
            {
                var row = new Row { Whole = Top("player " + i, -84f - i * 68f).gameObject };
                row.Face = (RectTransform)Put(row.Whole.transform, "face", new Vector2(-255f, 0f), new Vector2(60f, 60f)).transform;
                for (int j = 0; j < 4; j++) row.Numbers[j] = Words(row.Whole.transform, "", new Vector2(at[j], 0f), new Vector2(110f, 60f), 44f, TextAlignmentOptions.Center);
                row.Tool = Plate(row.Whole.transform, "tool", new Vector2(262f, 0f), new Vector2(60f, 60f), null, Color.white);
                row.Tool.preserveAspect = true;
                row.Tool.raycastTarget = false;
                rows.Add(row);
            }
        }
    }
}
