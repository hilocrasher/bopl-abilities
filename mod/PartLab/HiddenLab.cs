using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbilityWorkshop.Play;
using AbilityWorkshop.Shop;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbilityWorkshop.PartLab
{
    /// <summary>Makes a slime invisible at normal speed and writes down how much of its rings, bubble and trail can still be seen.</summary>
    internal sealed class HiddenLab : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<SlimeController, Fix[]> Timers = AccessTools.FieldRefAccess<SlimeController, Fix[]>("abilityCooldownTimers");
        private static readonly Dictionary<string, float> most = new Dictionary<string, float>();
        private static int frames;

        private static Player Me => PlayerHandler.Get().GetPlayer(1);

        private static void See(string what, float alpha) => most[what] = Mathf.Max(most.TryGetValue(what, out float a) ? a : 0f, alpha);

        /// <summary>After everything was drawn, so this is what was on the screen.</summary>
        private IEnumerator Look(string name, float seconds)
        {
            most.Clear();
            frames = 0;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return new WaitForEndOfFrame();
                frames++;
                SlimeController slime = FindObjectsOfType<SlimeController>(true).First(s => s.playerNumber == 1 && !s.IsDestroyed);
                See("slime", slime.gameObject.activeInHierarchy ? slime.GetPlayerSprite().color.a : 0f);
                foreach (AbilityReadyIndicator one in slime.AbilityReadyIndicators.Where(o => o.gameObject.activeInHierarchy)) See("circle", one.GetSpriteRen().color.a);
                foreach (PartRing ring in FindObjectsOfType<PartRing>()) if (ring.transform.parent.GetComponent<AbilityReadyIndicator>() is { } on && slime.AbilityReadyIndicators.Contains(on)) See("ring", ring.GetComponent<SpriteRenderer>().color.a);
                foreach (Glow glow in FindObjectsOfType<Glow>())
                {
                    foreach (SpriteRenderer part in glow.GetComponentsInChildren<SpriteRenderer>()) See(glow.name, part.color.a);
                    if (glow.TryGetComponent(out TrailRenderer trail) && trail.positionCount > 1) See("trail", trail.startColor.a);
                }
            }
            PartLab.Log.WriteLine($"LOOK {name}: {string.Join(", ", most.OrderBy(m => m.Key).Select(m => $"{m.Key} {m.Value:0.00}"))} ({frames} pictures)");
            ScreenCapture.CaptureScreenshot(Path.Combine(PartLab.Folder, name.Replace(' ', '-') + ".png"));
            yield return null;
            yield return null;
        }

        private static void Press(int slot) => Me.ForceSetInputProfile(false, false, false, slot == 0, slot == 1, slot == 2, Player.InputProfile.JoyStickAngleByteFromVector(new Vec2((Fix)1L, (Fix)0.3)), false, false, false, false);

        private IEnumerator Start()
        {
            new Harmony("abilityworkshop.partlab.hidden").PatchAll(typeof(Tick));
            yield return new WaitForSecondsRealtime(1f);
            Round.Choices = player => new[] { new Build("Gust", new[] { Part.Guard, Part.Rush }), new Build("Rock", new[] { Part.Quick }), new Build("Grenade", new[] { Part.Quick }) };
            GameLobby.isOnlineGame = false;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            for (int i = 0; i < 2; i++)
            {
                var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true, UsesKeyboardAndMouse = true, ignoreAllInputs = true };
                foreach (string name in new[] { "Gust", "Rock", "Grenade" })
                {
                    NamedSprite pick = SteamManager.instance.abilityIcons.sprites.First(a => a.name == name);
                    player.Abilities.Add(pick.associatedGameObject);
                    player.AbilityIcons.Add(pick.sprite);
                }
                players.Add(player);
            }
            GameSession.Init();
            Host.recordReplay = false;
            GameSession.SetCurrentLevel(2);
            GameSessionHandler.LoadNextLevelScene();
            SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
            yield return null; yield return null; yield return null;
            while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded() || FindObjectsOfType<SlimeController>().Length < 2) yield return null;
            yield return new WaitForSeconds(3.2f);
            Fix[] timers = Timers(FindObjectsOfType<SlimeController>().First(s => s.playerNumber == 1));
            for (int i = 0; i < timers.Length; i++) timers[i] = (Fix)100L;
            yield return Look("1 seen", 0.5f);
            Hide();
            yield return new WaitForSeconds(1.15f);
            yield return Look("2 hidden", 0.8f);
            held = 0; yield return new WaitForSeconds(0.15f); held = -1;
            // The game itself shows a slime again for a second when it uses something.
            yield return new WaitForSeconds(0.25f);
            Hide();
            Me.timeSinceEnteredAbility = (Fix)1.05;
            yield return new WaitForSeconds(0.05f);
            yield return Look("3 hidden with guard and rush", 0.5f);
            while (Me.isInvisible) yield return null;
            yield return new WaitForSeconds(0.3f);
            yield return Look("4 seen again", 0.4f);
            for (int i = 0; i < timers.Length; i++) timers[i] = (Fix)100L;
            held = 0; yield return new WaitForSeconds(0.15f); held = -1;
            yield return new WaitForSeconds(0.2f);
            yield return Look("5 seen with guard and rush", 0.4f);
            PartLab.Log.WriteLine($"DONE game errors {PartLab.Errors}");
            Application.Quit();
        }

        private static void Hide()
        {
            Me.isInvisible = true;
            Me.timeSpentInvisible = Me.timeSinceEnteredAbility = Fix.Zero;
        }

        private static int held = -1;

        private void Update() => AudioListener.volume = 0f;

        /// <summary>Last of all, because the game reads the real keyboard before.</summary>
        [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation)), HarmonyPriority(Priority.Last)]
        private static class Tick { private static void Prefix() { if (Me != null) Press(held); } }
    }
}
