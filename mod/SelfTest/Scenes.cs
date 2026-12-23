using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    internal static class Scenes
    {
        internal static IEnumerator Menus(Action whenInMatch)
        {
            yield return new WaitForSecondsRealtime(1f);
            NamedSpriteList list = SteamManager.instance.abilityIcons;
            Check(list.IndexOf("Repulsor") == 31 && list.sprites.Skip(31).All(a => AbilityRegistry.IsOurs(a.name)), $"our abilities follow the game's 31 ({string.Join(", ", list.sprites.Skip(31).Select(a => a.name))})");

            SceneManager.LoadScene("CharacterSelect");
            yield return new WaitForSecondsRealtime(1f);
            AbilityGrid grid = UnityEngine.Object.FindObjectsOfType<AbilityGrid>(true).First();
            grid.Init(true, null, 31);
            yield return new WaitForSecondsRealtime(1f);
            Check(string.Equals(grid.text.text, "repulsor", StringComparison.OrdinalIgnoreCase), $"picker shows its name ('{grid.text.text}')");
            Shot("01-picker");
            yield return new WaitForSecondsRealtime(0.5f);

            StartMatch("Repulsor", "Time stop", "Revival");
            yield return new WaitForSecondsRealtime(1f);
            whenInMatch();
        }

        internal static void StartMatch(params string[] abilities)
        {
            GameLobby.isOnlineGame = false;
            List<Player> players = PlayerHandler.Get().PlayerList();
            players.Clear();
            var me = new Player(1, 0)
            {
                UsesKeyboardAndMouse = true,
                ignoreAllInputs = true, // the script plays, not the real keyboard
                Color = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors[1].playerMaterial,
                Abilities = abilities.Select(a => GameAssets.Ability(a).associatedGameObject).ToList(),
                AbilityIcons = abilities.Select(a => GameAssets.Ability(a).sprite).ToList(),
            };
            players.Add(me);
            GameSession.Init();
            LoadLevel(7);
            if (!WinnerTriangleCanvas.HasBeenSpawned) SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
        }

        internal static void LoadLevel(uint seed)
        {
            Updater.PreLevelLoad();
            Updater.InitSeed(seed);
            BlackHole.OnNewLevel();
            Rope.ropeNumber = 0u;
            SceneManager.LoadScene("Level1", LoadSceneMode.Single);
            Updater.PostLevelLoad();
        }
    }
}
