using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameImprovements.Core
{
    /// <summary>The one object of this mod that lives as long as the game. Other parts hang their work on it.</summary>
    internal sealed class Stage : MonoBehaviour
    {
        private static readonly List<(string name, Action act)> late = new List<(string, Action)>();
        private static Stage? self;

        internal static void Every(string name, Action act)
        {
            late.Add((name, act));
            SceneManager.sceneLoaded -= Rise;
            SceneManager.sceneLoaded += Rise;
        }

        private static void Rise(Scene scene, LoadSceneMode mode)
        {
            if (self != null) return;
            var home = new GameObject("Game Improvements");
            DontDestroyOnLoad(home);
            self = home.AddComponent<Stage>();
        }

        private void LateUpdate()
        {
            foreach (var (name, act) in late)
                try { act(); }
                catch (Exception e) { Plugin.Once(name, e); }
        }
    }
}
