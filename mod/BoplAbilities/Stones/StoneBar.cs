using System.Collections.Generic;
using BoplAbilities.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoplAbilities.Stones
{
    /// <summary>
    /// The strip at the bottom of the screen: for every player which stones they have, and the Snap that they are
    /// working towards. Everybody can see everybody's, so you know when to worry. Only for show.
    /// </summary>
    internal sealed class StoneBar : MonoBehaviour
    {
        private const float DesignHeight = 900f, High = 46f, Gem = 29f, Badge = 60f, Gap = 14f, FromBottom = 12f, PopTime = 0.35f, NoteTime = 2.2f;
        private static readonly Color Back = new Color32(0x1B, 0x1F, 0x3B, 0xD8), Empty = new Color(0f, 0f, 0f, 0.42f), Gold = new Color32(0xFF, 0xC2, 0x3A, 0xFF);

        private static readonly Dictionary<(int player, Stone stone), float> Got_ = new Dictionary<(int, Stone), float>();
        private static readonly Dictionary<int, (string text, float at)> Notes = new Dictionary<int, (string, float)>();

        private Texture2D rounded = null!;
        private GUIStyle box = null!, words = null!;

        internal static void Install() => SceneManager.sceneLoaded += Create;

        private static void Create(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Create;
            var holder = new GameObject("BoplAbilities stone bar", typeof(StoneBar));
            DontDestroyOnLoad(holder);
        }

        internal static void Got(StoneRound.Hand hand, Stone stone)
        {
            Got_[(hand.Player.Id, stone)] = Time.time;
            if (hand.Player.IsLocalPlayer) Notes[hand.Player.Id] = (Six.Gifts[(int)stone], Time.time);
        }

        private void OnGUI()
        {
            StoneRound? round = StoneRound.Current;
            if (Event.current.type != EventType.Repaint || round == null || round.IsDestroyed || GameSession.inMenus || GameSessionHandler.HasGameEnded()) return;
            PrepareStyles();
            float zoom = Screen.height / DesignHeight, wide = 20f + Six.Count * Gem + Badge + 8f;
            int count = round.Hands.Count;
            float all = count * wide + (count - 1) * Gap, room = Screen.width / zoom - 24f;
            if (all > room) { zoom *= room / all; }
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            float x = (Screen.width / zoom - all) / 2f, y = Screen.height / zoom - High - FromBottom;
            foreach (StoneRound.Hand hand in round.Hands)
            {
                Strip(hand, new Rect(x, y, wide, High));
                x += wide + Gap;
            }
            GUI.matrix = before;
        }

        private void Strip(StoneRound.Hand hand, Rect area)
        {
            float shown = hand.Player.IsAlive ? 1f : 0.4f, charge = Mathf.Clamp01((float)(hand.Charge / Tuning.Snap.WindUp));
            float beat = hand.Full ? 0.5f + 0.5f * Mathf.Sin(Time.time * 7f) : 0f;
            // A rim in the player's colour, which turns gold when the Snap is ready.
            var rim = new Rect(area.x - 3f, area.y - 3f, area.width + 6f, area.height + 6f);
            Fill(rim, Fade(hand.Full ? Color.Lerp(hand.Color, Gold, 0.45f + 0.55f * beat) : hand.Color, shown));
            Fill(area, Fade(Back, 1f));
            if (charge > 0f) Fill(new Rect(area.x, area.y, Mathf.Max(28f, area.width * charge), area.height), Fade(Gold, 0.55f));

            for (int i = 0; i < Six.Count; i++)
            {
                float size = Gem;
                bool has = hand.Has((Stone)i);
                if (has && Got_.TryGetValue((hand.Player.Id, (Stone)i), out float at)) size *= 1f + 0.8f * Mathf.Max(0f, 1f - (Time.time - at) / PopTime);
                var middle = new Vector2(area.x + 10f + (i + 0.5f) * Gem, area.center.y);
                Draw(Artwork.Gems[i], middle, size, has ? new Color(1f, 1f, 1f, shown) : Empty);
            }
            var badge = new Vector2(area.xMax - Badge / 2f - 4f, area.center.y);
            Draw(Artwork.SnapBadge, badge, Badge * (hand.Full ? 1.1f + 0.1f * beat : 0.86f), hand.Full ? Color.white : new Color(0.45f, 0.47f, 0.6f, 0.6f * shown));

            if (!hand.Player.IsLocalPlayer || !hand.Player.IsAlive) return;
            if (hand.Full) Note(area, $"Hold {SnapKey.Label(hand.Player)} to snap", 1f);
            else if (hand.Stones != 0 && Notes.TryGetValue(hand.Player.Id, out var note) && Time.time - note.at < NoteTime) Note(area, note.text, Mathf.Clamp01((NoteTime - (Time.time - note.at)) * 4f));
        }

        private void Note(Rect strip, string text, float shown)
        {
            float wide = words.CalcSize(new GUIContent(text)).x + 26f;
            var area = new Rect(strip.center.x - wide / 2f, strip.y - 40f, wide, 30f);
            Fill(area, Fade(Back, shown));
            GUI.color = new Color(1f, 1f, 1f, shown);
            GUI.Label(area, text, words);
            GUI.color = Color.white;
        }

        private static void Draw(Sprite picture, Vector2 middle, float wide, Color color)
        {
            Texture2D texture = picture.texture;
            float high = wide * texture.height / texture.width;
            GUI.color = color;
            GUI.DrawTexture(new Rect(middle.x - wide / 2f, middle.y - high / 2f, wide, high), texture);
            GUI.color = Color.white;
        }

        private static Color Fade(Color color, float shown) => new Color(color.r, color.g, color.b, color.a * shown);

        private void Fill(Rect area, Color color)
        {
            GUI.backgroundColor = color;
            box.Draw(area, GUIContent.none, false, false, false, false);
            GUI.backgroundColor = Color.white;
        }

        private void PrepareStyles()
        {
            if (rounded != null) return;
            rounded = RoundedBox.Create(48, 14f);
            box = new GUIStyle { normal = { background = rounded }, border = new RectOffset(15, 15, 15, 15) };
            words = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        }
    }
}
