using System;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Bots;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace GameImprovements.Core
{
    /// <summary>
    /// What a controller feels like: a push when something blows up nearby, a knock when you get somebody, a tick when an
    /// ability is ready again. Every controller only feels its own slime. It listens to the match and changes nothing in it.
    /// </summary>
    internal static class Feel
    {
        private struct Push { internal float Low, High, From, Lasts; }

        private sealed class Hand
        {
            internal readonly List<Push> Pushes = new List<Push>();
            internal readonly bool[] Was = new bool[3];
            internal readonly float[] HeldSince = { -1f, -1f, -1f };
            internal readonly int[] Trigger = { -1, -1, -1 }; // which trigger plays which ability, found out by watching
            internal bool Ground = true;
            internal float LeftGround, Low, High, Sent;
            internal SlimeController? Slime;
            internal int Looked;
        }

        /// <summary>How a trigger resists: not at all, more and more, or like the trigger of a gun.</summary>
        internal enum Pull : byte { Free, Stiff, Click }

        internal struct Touch
        {
            internal float Low, High;
            internal Pull Left, Right;
            internal float LeftForce, RightForce;
            internal Color Light;
        }

        private static readonly Dictionary<Gamepad, Hand> hands = new Dictionary<Gamepad, Hand>();
        private static readonly AccessTools.FieldRef<SlimeController, BoplFixedMath.Fix[]> timers = AccessTools.FieldRefAccess<SlimeController, BoplFixedMath.Fix[]>("abilityCooldownTimers");
        private static readonly Color Nobody = new Color(0.1f, 0.35f, 0.8f);
        private static Vector2? boom;

        /// <summary>Tests listen here.</summary>
        internal static Action<Gamepad, Touch> Give = Hand_;
        internal static readonly Dictionary<string, int> Felt = new Dictionary<string, int>();

        internal static void Install(Harmony harmony)
        {
            foreach (Type part in new[] { typeof(Quiet), typeof(Quieter), typeof(Died), typeof(Boom), typeof(Shook), typeof(Jumped) }) harmony.PatchAll(part);
            Stage.Every("feel", Tick);
        }

        private static bool On => Options.Haptics > 0f && Settings.Get() is { } s && s.Rumble != 0;
        private static bool Playing => !GameSession.inMenus && !GameLobby.isPlayingAReplay && !GameSessionHandler.GameIsPaused;

        internal static void Tell(Gamepad pad, string what, float low, float high, float lasts, float later = 0f)
        {
            if (!hands.TryGetValue(pad, out Hand hand)) hands[pad] = hand = new Hand();
            if (hand.Pushes.Count < 24) hand.Pushes.Add(new Push { Low = low, High = high, From = Time.unscaledTime + later, Lasts = lasts });
            Felt[what] = Felt.TryGetValue(what, out int n) ? n + 1 : 1;
        }

        private static Gamepad? Of(Player? player) => player == null || !player.IsLocalPlayer || player.UsesKeyboardAndMouse || BotMatch.Of(player) != null ? null : player.inputDevice as Gamepad;
        private static IEnumerable<(Player player, Gamepad pad)> People() => PlayerHandler.Get().PlayerList().Select(p => (p, Of(p)!)).Where(p => p.Item2 != null);

        /// <summary>A short taste of everything, for the settings page.</summary>
        internal static void Sample()
        {
            foreach (Gamepad pad in Gamepad.all)
            {
                Tell(pad, "sample", 0f, 0.5f, 0.06f);
                Tell(pad, "sample", 0.4f, 0.9f, 0.12f, 0.3f);
                Tell(pad, "sample", 1f, 0.8f, 0.5f, 0.7f);
            }
        }

        // ---- what happens in the match

        /// <summary>The game's own three strengths make way.</summary>
        [HarmonyPatch(typeof(InputUpdater), "SetMotorSpeeds")]
        private static class Quiet { private static bool Prefix() => !On; }
        [HarmonyPatch(typeof(InputUpdater), "PauseMotorSpeeds")]
        private static class Quieter { private static bool Prefix() => !On; }

        [HarmonyPatch(typeof(Player), nameof(Player.Kill))]
        private static class Died
        {
            private static void Prefix(Player __instance, out bool __state) => __state = __instance.WonThisRound;
            private static void Postfix(Player __instance, int idOfKiller, bool __state)
            {
                if (__state) return;
                if (Of(__instance) is { } mine) Tell(mine, "out", 1f, 0.9f, 0.55f);
                if (idOfKiller == __instance.Id || !(Of(PlayerHandler.Get().GetPlayer(idOfKiller)) is { } theirs)) return;
                Tell(theirs, "got one", 0.4f, 1f, 0.09f);
                Tell(theirs, "got one", 0.7f, 0.8f, 0.2f, 0.13f);
            }
        }

        [HarmonyPatch(typeof(Explosion), "ActivateHitBox")]
        private static class Boom
        {
            private static void Prefix(Explosion __instance) => boom = __instance.transform.position;
            private static void Finalizer() => boom = null;
        }

        [HarmonyPatch(typeof(ShakableCamera), nameof(ShakableCamera.AddTrauma))]
        private static class Shook
        {
            private static void Postfix(float __0)
            {
                if (!Playing || __0 <= 0.02f) return;
                foreach (var (player, pad) in People())
                {
                    if (!player.IsAlive) continue;
                    float near = boom is { } at ? Mathf.Clamp01(1.15f - (at - Eyes.V(player.Position)).magnitude / 55f) : 0.55f;
                    float force = Mathf.Clamp01(__0 * 1.6f) * near;
                    if (force > 0.05f) Tell(pad, "shake", force, force * 0.6f, 0.16f + 0.3f * force);
                }
            }
        }

        [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.Jump))]
        private static class Jumped
        {
            private static void Postfix(PlayerPhysics __instance)
            {
                if (Playing && __instance.GetComponent<IPlayerIdHolder>() is { } holder && Of(PlayerHandler.Get().GetPlayer(holder.GetPlayerId())) is { } pad) Tell(pad, "jump", 0f, 0.28f, 0.05f);
            }
        }

        private static SlimeController? Find(Player player, Hand hand)
        {
            if (hand.Slime != null && !hand.Slime.IsDestroyed && Time.frameCount - hand.Looked < 20) return hand.Slime;
            hand.Looked = Time.frameCount;
            hand.Slime = null;
            foreach (MonoUpdatable thing in Updater.updatables)
                if (thing is SlimeController slime && slime != null && !slime.IsDestroyed && slime.playerNumber == player.Id && (hand.Slime == null || slime.gameObject.activeInHierarchy)) hand.Slime = slime;
            return hand.Slime;
        }

        /// <summary>Things that go on for a while: loading a shot, landing, abilities that come back.</summary>
        private static void Watch(Player player, Gamepad pad, Hand hand, ref Touch touch)
        {
            SlimeController? slime = Find(player, hand);
            if (slime == null || !player.IsAlive) { hand.Ground = true; for (int i = 0; i < 3; i++) { hand.Was[i] = true; hand.HeldSince[i] = -1f; } return; }
            float now = Time.unscaledTime;
            if (slime.gameObject.activeInHierarchy)
            {
                bool ground = slime.playerPhysics.IsGrounded();
                if (!ground && hand.Ground) hand.LeftGround = now;
                if (ground && !hand.Ground && now - hand.LeftGround > 0.2f) Tell(pad, "landing", Mathf.Clamp((now - hand.LeftGround) * 0.35f, 0.12f, 0.45f), 0.08f, 0.08f);
                hand.Ground = ground;
            }
            BoplFixedMath.Fix[] all = timers(slime);
            for (int i = 0; i < slime.abilities.Count && i < 3; i++)
            {
                float whole = (float)slime.abilities[i].GetCooldown();
                bool ready = (float)all[i] >= whole, down = player.AbilityButtonIsDown(i);
                if (ready && !hand.Was[i] && whole > 0.4f) Tell(pad, "ready", 0f, 0.24f, 0.05f);
                if (!ready && hand.Was[i]) Tell(pad, "used", 0.3f, 0.5f, 0.11f);
                hand.Was[i] = ready;
                if (down && hand.HeldSince[i] < 0f) hand.HeldSince[i] = now;
                if (!down) hand.HeldSince[i] = -1f;
                float held = down ? now - hand.HeldSince[i] : 0f, load = ready && held > 0.12f ? Mathf.Clamp01(held / 1.2f) : 0f;
                touch.High = Mathf.Max(touch.High, load * 0.22f);
                Learn(pad, hand, i, down);
                if (hand.Trigger[i] < 0) continue;
                Pull pull = !ready ? Pull.Free : load > 0f ? Pull.Stiff : Pull.Click;
                float force = pull == Pull.Stiff ? 0.35f + 0.5f * load : 0.6f;
                if (hand.Trigger[i] == 0) { touch.Left = pull; touch.LeftForce = force; } else { touch.Right = pull; touch.RightForce = force; }
            }
            if (player.RumbleState == Rumble.BuildTension) touch.Low = Mathf.Max(touch.Low, 0.28f);
        }

        /// <summary>Everybody can choose their own buttons, so it watches which trigger goes with which ability.</summary>
        private static void Learn(Gamepad pad, Hand hand, int ability, bool down)
        {
            bool left = pad.leftTrigger.isPressed, right = pad.rightTrigger.isPressed;
            if (left == right) return;
            int side = left ? 0 : 1;
            bool others = pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed || pad.buttonSouth.isPressed || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed;
            if (down && !others) hand.Trigger[ability] = side;
            else if (!down && hand.Trigger[ability] == side && (left ? pad.leftTrigger : pad.rightTrigger).ReadValue() > 0.9f) hand.Trigger[ability] = -1;
        }

        // ---- to the controller

        private static void Tick()
        {
            if (Gamepad.all.Count == 0) return;
            float now = Time.unscaledTime;
            bool playing = Playing;
            foreach (Gamepad pad in Gamepad.all)
            {
                if (!hands.TryGetValue(pad, out Hand hand)) hands[pad] = hand = new Hand();
                var touch = new Touch { Light = Nobody };
                Player? mine = playing ? People().Where(p => p.pad == pad).Select(p => p.player).FirstOrDefault() : null;
                if (mine != null)
                {
                    Color color = mine.Color != null && mine.Color.HasProperty("_ShadowColor") ? mine.Color.GetColor("_ShadowColor") : Nobody;
                    touch.Light = mine.IsAlive ? color : color * 0.12f;
                    Watch(mine, pad, hand, ref touch);
                }
                for (int i = hand.Pushes.Count - 1; i >= 0; i--)
                {
                    Push push = hand.Pushes[i];
                    float into = (now - push.From) / push.Lasts;
                    if (into >= 1f) { hand.Pushes.RemoveAt(i); continue; }
                    if (into < 0f) continue;
                    float left = 1f - into * into; // stays strong, then lets go
                    touch.Low = Mathf.Max(touch.Low, push.Low * left);
                    touch.High = Mathf.Max(touch.High, push.High * left);
                }
                bool allowed = On && Pads.InFront();
                float much = allowed ? Options.Haptics * (Settings.Get().Rumble == 2 ? 1.5f : 1f) : 0f;
                touch.Low = Mathf.Clamp01(touch.Low * much);
                touch.High = Mathf.Clamp01(touch.High * much);
                if (!Options.Triggers || !allowed) { touch.Left = touch.Right = Pull.Free; }
                if (!Options.Lights) touch.Light = Nobody;
                bool still = touch.Low == 0f && touch.High == 0f && hand.Low == 0f && hand.High == 0f;
                if (now - hand.Sent < (still ? 0.15f : 0.012f)) continue;
                hand.Sent = now; hand.Low = touch.Low; hand.High = touch.High;
                Give(pad, touch);
            }
            if (hands.Count > 8) foreach (Gamepad gone in hands.Keys.Where(p => !Gamepad.all.Contains(p)).ToArray()) hands.Remove(gone);
        }

        private static readonly Dictionary<Gamepad, (float low, float high, Color light)> told = new Dictionary<Gamepad, (float, float, Color)>();

        private static void Hand_(Gamepad pad, Touch touch)
        {
            if (Pads.Slot(pad) is var slot && slot >= 0) { MacPads.Touch(slot, touch); return; }
            var next = (touch.Low, touch.High, touch.Light);
            if (told.TryGetValue(pad, out var before) && before == next) return; // a real one keeps going until it hears something else
            told[pad] = next;
            pad.SetMotorSpeeds(touch.Low, touch.High);
            if (Options.Lights && pad is DualShockGamepad sony && before.light != touch.Light) sony.SetLightBarColor(touch.Light);
        }
    }
}
