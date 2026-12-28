using System.Collections.Generic;
using GameImprovements.Bots;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace GameImprovements.Extras
{
    /// <summary>How many seconds until an ability is back, on the small pictures above your own slime. Others never see it.</summary>
    internal static class Cooldowns
    {
        private static readonly AccessTools.FieldRef<SlimeController, BoplFixedMath.Fix[]> timers = AccessTools.FieldRefAccess<SlimeController, BoplFixedMath.Fix[]>("abilityCooldownTimers");
        private static readonly List<TextMeshPro> numbers = new List<TextMeshPro>();
        private static int used;
        internal static int Shown => used;

        internal static void Install() => Stage.Every("cooldowns", Tick);

        private static void Tick()
        {
            used = 0;
            if (Options.Cooldowns && !GameSession.inMenus && !GameLobby.isPlayingAReplay && !FinalKill.Playing)
                foreach (MonoUpdatable thing in Updater.updatables)
                    if (thing is SlimeController slime && slime != null && !slime.IsDestroyed && slime.gameObject.activeInHierarchy) One(slime);
            for (int i = used; i < numbers.Count; i++) if (numbers[i] != null && numbers[i].enabled) numbers[i].enabled = false;
        }

        private static void One(SlimeController slime)
        {
            Player player = PlayerHandler.Get().GetPlayer(slime.playerNumber);
            if (player == null || !player.IsLocalPlayer || !player.IsAlive || BotMatch.Of(player) != null) return;
            BoplFixedMath.Fix[] all = timers(slime);
            for (int i = 0; i < slime.abilities.Count && i < slime.AbilityReadyIndicators.Length && i < all.Length; i++)
            {
                AbilityReadyIndicator mark = slime.AbilityReadyIndicators[i];
                if (mark == null || !mark.gameObject.activeInHierarchy) continue;
                float whole = (float)slime.abilities[i].GetCooldown(), left = whole - (float)all[i];
                if (whole > 100f || left <= 0.95f || left > 100f) continue; // things that work only once have no time
                TextMeshPro number = Number(used++);
                int seconds = Mathf.CeilToInt(left);
                if (number.text != seconds.ToString()) number.text = seconds.ToString();
                number.transform.position = (Vector2)mark.transform.position;
                number.transform.localScale = Vector3.one * Mathf.Max(0.35f, Mathf.Abs(mark.transform.lossyScale.x)) * 0.62f;
                number.enabled = true;
                if (mark.TryGetComponent(out SpriteRenderer icon) && number.sortingLayerID != icon.sortingLayerID) number.sortingLayerID = icon.sortingLayerID; // or it hides behind its own picture
            }
        }

        private static TextMeshPro Number(int i)
        {
            while (numbers.Count <= i) numbers.Add(null!);
            if (numbers[i] != null) return numbers[i];
            var made = new GameObject("cooldown");
            Object.DontDestroyOnLoad(made);
            TextMeshPro words = made.AddComponent<TextMeshPro>();
            if (Note.Font() is { } font) words.font = font;
            words.alignment = TextAlignmentOptions.Center;
            words.enableWordWrapping = false;
            words.fontSize = 22f;
            words.sortingOrder = 30500;
            return numbers[i] = words;
        }
    }
}
