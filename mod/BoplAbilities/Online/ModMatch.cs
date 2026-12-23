using System.Collections.Generic;
using System.Linq;
using Steamworks;
using Steamworks.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using Color = UnityEngine.Color;

namespace BoplAbilities.Online
{
    /// <summary>
    /// Compares mods with everyone in the Steam lobby and shows a sign if somebody's differ, and
    /// another one if a running match has come apart. It only informs. Nothing here touches the match.
    /// </summary>
    internal sealed class ModMatch : MonoBehaviour
    {
        private const string Key = "boplabilities", BrokenKey = "boplabilities_apart";
        private const float CheckEvery = 1f, PatienceWithNewcomers = 6f, DesignHeight = 900f;
        private static readonly Color Bad = new Color32(0xE8, 0x5D, 0x3A, 0xF5), Good = new Color32(0x2F, 0x9E, 0x5B, 0xF0);

        private readonly Dictionary<string, float> firstSeen = new Dictionary<string, float>();
        private readonly List<string> differences = new List<string>();
        private float sinceCheck;
        private ulong lobbyId;
        private bool everyoneMatches, comeApart;
        private Texture2D rounded = null!;
        private GUIStyle box = null!, title = null!, line = null!;

        internal static ModMatch? Instance { get; private set; }

        internal static void Install() => SceneManager.sceneLoaded += Create;

        private static void Create(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Create;
            var holder = new GameObject("BoplAbilities mod check");
            DontDestroyOnLoad(holder);
            Instance = holder.AddComponent<ModMatch>();
        }

        /// <summary>True once everyone in the lobby has the same mods, so checksums can be compared.</summary>
        internal static bool EveryoneMatches => Instance != null && Instance.everyoneMatches;

        /// <summary>Tells the whole lobby that the match no longer plays out the same for everyone.</summary>
        internal static void ReportApart(bool apart)
        {
            if (InLobby) SteamManager.instance.currentLobby.SetMemberData(BrokenKey, apart ? "1" : "");
        }

        private static bool InLobby => SteamManager.instance != null && SteamClient.IsValid && SteamManager.instance.currentLobby.Id.Value != 0;

        private void Update()
        {
            sinceCheck += Time.unscaledDeltaTime;
            if (sinceCheck < CheckEvery) return;
            sinceCheck = 0f;
            if (!InLobby) { Compare(Fingerprint.Mine, new List<(string, string, string)>()); comeApart = false; return; }

            Lobby lobby = SteamManager.instance.currentLobby;
            string mine = Fingerprint.Mine;
            if (lobbyId != lobby.Id.Value || lobby.GetMemberData(new Friend(SteamClient.SteamId), Key) != mine)
            {
                lobbyId = lobby.Id.Value;
                lobby.SetMemberData(Key, mine);
            }
            List<Friend> members = lobby.Members.ToList();
            Compare(mine, members.Where(m => !m.IsMe).Select(m => (m.Id.Value.ToString(), m.Name, lobby.GetMemberData(m, Key))).ToList());
            comeApart = members.Any(m => lobby.GetMemberData(m, BrokenKey) == "1");
        }

        /// <summary>Works out what to show. Somebody who just joined gets a moment for their text to arrive.</summary>
        internal void Compare(string mine, List<(string id, string name, string theirs)> others)
        {
            differences.Clear();
            foreach (string gone in firstSeen.Keys.Where(id => others.All(o => o.id != id)).ToList()) firstSeen.Remove(gone);
            bool waiting = false;
            foreach (var (id, name, theirs) in others)
            {
                if (!firstSeen.TryGetValue(id, out float since)) firstSeen[id] = since = Time.unscaledTime;
                if (string.IsNullOrEmpty(theirs) && Time.unscaledTime - since < PatienceWithNewcomers) { waiting = true; continue; }
                string? difference = Fingerprint.Difference(name, mine, theirs);
                if (difference == null) continue;
                differences.Add(difference);
            }
            everyoneMatches = others.Count > 0 && !waiting && differences.Count == 0;
        }

        /// <summary>For the self-test: pretends to be in a lobby.</summary>
        internal void Pretend(string mine, List<(string id, string name, string theirs)> others, bool apart, float waited)
        {
            foreach (var (id, _, _) in others) firstSeen[id] = Time.unscaledTime - waited;
            Compare(mine, others);
            comeApart = apart;
            sinceCheck = -1000f;
        }

        internal void StopPretending() => sinceCheck = CheckEvery;

        internal IReadOnlyList<string> Differences => differences;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (comeApart) Sign(Bad, "This match is out of sync", new[] { "You may be seeing different things. Start a new match." });
            else if (!GameSession.inMenus) return;
            else if (differences.Count > 0) Sign(Bad, "Your mods don't match", differences.Append("Share your friend code in the launcher to fix it."));
            else if (everyoneMatches) Sign(Good, "Everyone has the same mods", Enumerable.Empty<string>());
        }

        private void Sign(Color color, string heading, IEnumerable<string> lines)
        {
            PrepareStyles();
            float zoom = Screen.height / DesignHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            string[] all = lines.ToArray();
            float wide = Mathf.Max(title.CalcSize(new GUIContent(heading)).x, all.Select(l => line.CalcSize(new GUIContent(l)).x).DefaultIfEmpty(0f).Max()) + 48f;
            var area = new Rect((Screen.width / zoom - wide) / 2f, 14f, wide, 42f + 24f * all.Length + (all.Length > 0 ? 6f : 0f));
            GUI.backgroundColor = color;
            box.Draw(area, GUIContent.none, false, false, false, false);
            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(area.x, area.y + 5f, wide, 32f), heading, title);
            for (int i = 0; i < all.Length; i++) GUI.Label(new Rect(area.x, area.y + 38f + 24f * i, wide, 24f), all[i], line);
        }

        private void PrepareStyles()
        {
            if (rounded != null) return;
            rounded = Core.RoundedBox.Create(48, 16f);
            box = new GUIStyle { normal = { background = rounded }, border = new RectOffset(17, 17, 17, 17) };
            title = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            line = new GUIStyle(title) { fontSize = 15, fontStyle = FontStyle.Normal };
        }
    }
}
