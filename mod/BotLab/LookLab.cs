using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameImprovements.Bots;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GameImprovements.BotLab
{
    /// <summary>Lists what the renderer has to offer, and takes the same photos with and without the better graphics.</summary>
    internal sealed class LookLab : MonoBehaviour
    {
        private IEnumerator Start()
        {
            if (BotLab.Order("size", "") is { Length: > 0 } size)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                int[] want = System.Array.ConvertAll(size.Split('x'), int.Parse);
                Screen.SetResolution(want[0], want[1], FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(1f);
                BotLab.Say($"screen is now {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            }
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(1.5f);
            if (BotLab.Order("mix", "") != "") { Mix(); BotLab.Finish(); yield break; }
            NamedSpriteList icons = SteamManager.instance.abilityIcons;
            var colors = Resources.FindObjectsOfTypeAll<PlayerColors>().First().playerColors;
            List<Player> players = PlayerHandler.Get().PlayerList();
            string[] kit = BotLab.Order("kit", "Grenade,Beam,Bow").Split(',');
            foreach (string level in BotLab.Order("levels", "2").Split(','))
            {
                players.Clear();
                for (int i = 0; i < 4; i++)
                {
                    var player = new Player(i + 1, i) { Color = colors[i + 1].playerMaterial, CanUseAbilities = true };
                    foreach (string name in kit) { NamedSprite pick = icons.sprites.First(a => a.name == name); player.Abilities.Add(pick.associatedGameObject); player.AbilityIcons.Add(pick.sprite); }
                    players.Add(player);
                }
                GameSession.Init();
                GameSession.SetCurrentLevel((byte)int.Parse(level));
                GameSessionHandler.LoadNextLevelScene();
                SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
                yield return null; yield return null; yield return null;
                while (FindObjectOfType<GameSessionHandler>() == null || GameSessionHandler.HasGameEnded()) yield return null;
                yield return new WaitForSecondsRealtime(2.5f);
                if (BotLab.Order("list", "") != "") List();
                BotLab.Say($"level {level}: {1f / Time.smoothDeltaTime:0} pictures per second");
                ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"level{level}.png"));
                yield return null; yield return null;
                if (BotLab.Order("boom", "") != "")
                {
                    Vector2 at = Eyes.V(players[1].Position);
                    GameObject blast = Resources.FindObjectsOfTypeAll<Explosion>().First(e => e.name == BotLab.Order("boom", "") && !e.gameObject.scene.IsValid()).gameObject;
                    FixTransform.InstantiateFixed<Explosion>(blast.GetComponent<Explosion>(), (Vec2)(at + new Vector2(6f, 7f)));
                    for (int t = 0; t < 9; t++) yield return new WaitForFixedUpdate();
                    ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"level{level}-boom.png"));
                }
                yield return null; yield return null;
            }
            if (BotLab.Order("slow", "") != "")
            {
                Looks.Lens.WatchAlways = true;
                foreach (int rate in new[] { 60, 40 })
                {
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = rate;
                    yield return new WaitForSecondsRealtime(9.5f);
                    BotLab.Say($"at {1f / Time.smoothDeltaTime:0} pictures per second it draws at {Looks.Lens.Size}x");
                    ScreenCapture.CaptureScreenshot(Path.Combine(BotLab.Folder, $"rate{rate}.png"));
                    yield return null; yield return null;
                }
            }
            BotLab.Finish();
        }

        /// <summary>What does the game's channel shader do with its numbers?</summary>
        private static void Mix()
        {
            foreach (string name in new[] { "Unlit/ColorChannelsSeparetely", "Custom/ColorSingleChannel", "Custom/WhiteToColA8", "Custom/CustomColourShader", "Custom/GrabInvert", "Hidden/BlitCopy", "Sprites/Default", "Legacy Shaders/Particles/Additive (Soft)", "Particles/Standard Unlit" })
                foreach (float a in new[] { 0f, 0.5f, 1f, 20f })
                {
                    Material m = new Material(Resources.FindObjectsOfTypeAll<Shader>().First(s => s.name == name));
                    foreach (string p in new[] { "_RedChannel", "_ColorMask", "_MainColor" }) m.SetVector(p, new Vector4(1f, -0.25f, 0f, a));
                    foreach (string p in new[] { "_GreenChannel", "_ShadowColor" }) m.SetVector(p, new Vector4(0f, 1f, 0f, a));
                    foreach (string p in new[] { "_BlueChannel", "_ReflectionColour" }) m.SetVector(p, new Vector4(0f, 0f, 1f, a));
                    var line = new List<string>();
                    foreach (Color c in new[] { new Color(0.8f, 0.4f, 0.2f, 1f), new Color(0.8f, 0.4f, 0.2f, 0.5f), new Color(0.1f, 0.1f, 0.1f, 1f) })
                        foreach (Color under in new[] { Color.black, new Color(0f, 0f, 1f, 1f) })
                        {
                            var dot = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                            dot.SetPixels(Enumerable.Repeat(c, 16).ToArray()); dot.Apply();
                            RenderTexture to = RenderTexture.GetTemporary(4, 4, 0, RenderTextureFormat.ARGB32);
                            RenderTexture.active = to; GL.Clear(false, true, under);
                            Graphics.Blit(dot, to, m);
                            RenderTexture.active = to;
                            var read = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                            read.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
                            Color got = read.GetPixel(1, 1);
                            line.Add($"({got.r:0.00} {got.g:0.00} {got.b:0.00} {got.a:0.00})");
                            RenderTexture.active = null; RenderTexture.ReleaseTemporary(to);
                        }
                    BotLab.Say($"mix {name} a{a}: {string.Join(" ", line)}");
                }
        }

        private static void List()
        {
            for (int q = 0; q < QualitySettings.names.Length; q++) { int now = QualitySettings.GetQualityLevel(); QualitySettings.SetQualityLevel(q); BotLab.Say($"quality {QualitySettings.names[q]}: mip {QualitySettings.globalTextureMipmapLimit} aa {QualitySettings.antiAliasing} aniso {QualitySettings.anisotropicFiltering} vsync {QualitySettings.vSyncCount} lod {QualitySettings.lodBias} soft {QualitySettings.softParticles}"); QualitySettings.SetQualityLevel(now); }
            BotLab.Say($"device {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceVersion}, color {QualitySettings.activeColorSpace}, pipeline {GraphicsSettings.currentRenderPipeline}, aa {QualitySettings.antiAliasing}, level {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync {QualitySettings.vSyncCount}, aniso {QualitySettings.anisotropicFiltering}, mip {QualitySettings.globalTextureMipmapLimit}, target {Application.targetFrameRate}, screen {Screen.width}x{Screen.height}");
            foreach (Camera c in Camera.allCameras.OrderBy(c => c.depth))
                BotLab.Say($"camera {c.name} depth {c.depth} mask {c.cullingMask:x} clear {c.clearFlags} hdr {c.allowHDR} msaa {c.allowMSAA} to {(c.targetTexture == null ? "screen" : c.targetTexture.name + " " + c.targetTexture.width + "x" + c.targetTexture.height + " " + c.targetTexture.format)} size {c.orthographicSize} parts {string.Join(",", c.GetComponents<Component>().Select(p => p.GetType().Name))}");
            foreach (Shader s in Resources.FindObjectsOfTypeAll<Shader>().OrderBy(s => s.name))
                BotLab.Say($"shader {s.name} ok {s.isSupported} queue {s.renderQueue} passes {s.passCount} props {string.Join(" ", Enumerable.Range(0, s.GetPropertyCount()).Select(i => s.GetPropertyName(i) + ":" + s.GetPropertyType(i).ToString().Substring(0, 1)))}");
            foreach (var group in FindObjectsOfType<Renderer>().Where(r => r.enabled).GroupBy(r => (r.sharedMaterial == null ? "none" : r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name) + " layer " + LayerMask.LayerToName(r.gameObject.layer) + " sort " + r.sortingLayerName + "/" + r.sortingOrder))
                BotLab.Say($"drawn {group.Key} x{group.Count()}: {string.Join(", ", group.Take(4).Select(r => r.name + " z" + r.transform.position.z.ToString("0")))}");
        }
    }
}
