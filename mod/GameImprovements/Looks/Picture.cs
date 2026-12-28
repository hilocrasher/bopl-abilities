using GameImprovements.Core;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Looks
{
    /// <summary>The better graphics. Everything here only looks at the match, so it can be on for one player and off for another.</summary>
    internal static class Picture
    {
        internal static void Install(Harmony harmony)
        {
            Grown.Install(harmony);
            harmony.PatchAll(typeof(FullSize));
            harmony.PatchAll(typeof(CleanIcons));
            Options.Changed += (section, key) => { if (section == "Graphics") Renew(key); };
            Stage.Every("picture", Tick);
        }

        [HarmonyPatch(typeof(SettingsInitializer), nameof(SettingsInitializer.UpdateQualityLevelBasedOnResolution))]
        private static class FullSize
        {
            private static void Postfix() { if (Options.Graphics && Options.Sharp) Sharpen(); }
        }

        private static void Sharpen()
        {
            if (QualitySettings.globalTextureMipmapLimit != 0) QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        }

        private static Camera? seen;

        /// <summary>Somebody changed the graphics: the camera gets its extras again.</summary>
        private static void Renew(string key)
        {
            if (key is "Enabled" or "SmoothEdges") Lens.Again();
            if (seen != null && seen.GetComponent<Lens>() is { } old) UnityEngine.Object.DestroyImmediate(old);
            seen = null;
            if (!Options.Graphics || !Options.Sharp) SettingsInitializer.UpdateQualityLevelBasedOnResolution(Screen.height);
        }


        private static void Tick()
        {
            Camera main = Camera.main;
            if (main == null || main == seen) return;
            seen = main;
            if (Options.Graphics && Options.Sharp) Sharpen();
            main.gameObject.AddComponent<Lens>();
        }

        internal static Material? Paint(string shader)
        {
            Shader found = Shader.Find(shader);
            if (found == null) foreach (Shader s in Resources.FindObjectsOfTypeAll<Shader>()) if (s.name == shader) found = s;
            return found == null ? null : new Material(found);
        }

        internal static RenderTexture Sheet(int width, int height, int depth, bool fine)
        {
            RenderTextureFormat format = fine && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
            return new RenderTexture(Mathf.Max(1, width), Mathf.Max(1, height), depth, format) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        }
    }
}
