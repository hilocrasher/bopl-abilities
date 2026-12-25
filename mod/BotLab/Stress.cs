using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
using GameImprovements.Looks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace GameImprovements.BotLab
{
    /// <summary>
    /// Provokes trouble between background threads and the memory clean-up. "stress=fresh" starts new threads all the time,
    /// "stress=one" gives the same work to a single thread that stays, "stress=none" only cleans up,
    /// "stress=gpu" keeps fetching pictures from the graphics card and sending them back. Only for the lab.
    /// </summary>
    internal sealed class Stress : MonoBehaviour
    {
        private static int side;
        private readonly BlockingCollection<Action> work = new BlockingCollection<Action>();
        private string way = "";
        private int frames, each;
        private static int done, started;

        private void Start()
        {
            way = BotLab.Order("stress", "");
            each = int.Parse(BotLab.Order("each", "4"));
            side = int.Parse(BotLab.Order("side", "32"));
            if (way == "one") new Thread(() => { foreach (Action job in work.GetConsumingEnumerable()) job(); }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        private void Update()
        {
            frames++;
            if (way == "gpu") { for (int i = 0; i < each; i++) Picture(); Tell(); return; }
            for (int turn = 0; turn < 4; turn++)
            {
                for (int i = 0; i < each && way != "none" && started - Volatile.Read(ref done) < 24; i++)
                {
                    started++;
                    if (way == "one") work.Add(Draw);
                    else new Thread(Draw) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
                }
                GC.Collect();
            }
            Tell();
        }

        private void Tell()
        {
            if (frames % 100 == 0) BotLab.Say($"stress {way}: {frames} frames, {started} started, {done} done, {GC.CollectionCount(0)} clean-ups");
        }

        /// <summary>The same steps as for a grown platform's picture, without the drawing.</summary>
        private void Picture()
        {
            if (started - done >= 24) return;
            started++;
            int size = 64 << (started % 5);
            RenderTexture sheet = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(Texture2D.whiteTexture, sheet);
            RenderTexture.active = before;
            AsyncGPUReadback.Request(sheet, 0, TextureFormat.RGBA32, answer =>
            {
                RenderTexture.ReleaseTemporary(sheet);
                done++;
                if (answer.hasError) { BotLab.Say("stress: no answer from the graphics card"); return; }
                var made = new Texture2D(size, size, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.DontInitializePixels | TextureCreationFlags.DontUploadUponCreate);
                var strip = new Texture2D(size, 32, TextureFormat.RGBA32, false);
                strip.LoadRawTextureData(answer.GetData<byte>().GetSubArray(0, size * 32 * 4));
                strip.Apply(false, false);
                for (int y = 0; y < size; y += 32) Graphics.CopyTexture(strip, 0, 0, 0, 0, size, 32, made, 0, 0, 0, y);
                Destroy(strip); Destroy(made);
            });
        }

        private static unsafe void Draw()
        {
            IntPtr from = Marshal.AllocHGlobal(side * side * 4), to = Marshal.AllocHGlobal(side * side * 16);
            new Span<byte>((void*)from, side * side * 4).Fill(200);
            Redraw.Twice((byte*)from, side, side, (byte*)to);
            Marshal.FreeHGlobal(from); Marshal.FreeHGlobal(to);
            Interlocked.Increment(ref done);
        }
    }
}
