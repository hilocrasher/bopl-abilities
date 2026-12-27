using System;
using System.Collections.Generic;
using System.Linq;
using BoplShared;
using GameImprovements.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameImprovements.Bots
{
    /// <summary>
    /// Bots on the online select screen. They sit in the same boxes as friends. The owner of the lobby gets a button for
    /// the next free place, and on every bot one for its level, one to send it away, and the box itself for its team.
    /// </summary>
    internal sealed class GuestSeats : MonoBehaviour
    {
        private sealed class Place
        {
            internal CSBox_online Box = null!;
            internal RectTransform Frame = null!;
            internal int Who = -1; // which character sits here. There is only one of each in a lobby.
            internal SteamConnection? Stand; // what the box takes for a friend
            internal Guest? Guest => Who < 0 ? null : Guests.All.FirstOrDefault(g => g.Persona == Who);
            internal bool Free => Who < 0 && !Box.isVisible && Box.connectedPlayer == null;
            internal Tap Team = null!, Level = null!, Remove = null!;
        }

        internal static CharacterSelectHandler_online? Screen { get; private set; }

        private CharacterSelectHandler_online screen = null!;
        private readonly List<Place> places = new List<Place>();
        private Tap add = null!;

        internal static void Install(Harmony harmony)
        {
            foreach (Type part in new[] { typeof(Open), typeof(NoPing), typeof(MayStart) }) harmony.PatchAll(part);
        }

        [HarmonyPatch(typeof(CharacterSelectHandler_online), "Start")]
        private static class Open
        {
            private static void Postfix(CharacterSelectHandler_online __instance)
            {
                Screen = __instance;
                try { __instance.gameObject.AddComponent<GuestSeats>().Build(__instance); }
                catch (Exception e) { Plugin.Once("online bot seats", e); }
            }
        }

        private void Build(CharacterSelectHandler_online handler)
        {
            screen = handler;
            Shapes.Capsule(384, 128, 15f, out Sprite pill, out Sprite pillEdge);
            Shapes.Capsule(128, 128, 15f, out Sprite dot, out Sprite dotEdge);
            foreach (CSBox_online box in screen.networkPlayerBoxes)
            {
                var place = new Place { Box = box, Frame = box.borderImages.Select(i => i.rectTransform).OrderByDescending(r => r.rect.width * r.rect.height).First() };
                Vector2 size = place.Frame.rect.size;
                float unit = size.x / 200f;
                TextMeshProUGUI like = box.playerNameText;
                place.Team = Tap.Make(place.Frame, "next team", null, null, Vector2.zero, size, null, 0f, () => { if (place.Guest is { } g) { Guests.NextTeam(g); Click(); } });
                place.Level = Tap.Make(place.Frame, "bot level", pill, pillEdge, new Vector2(0f, -size.y * 0.5f - 52f * unit), new Vector2(132f, 44f) * unit, like, 24f * unit, () => { if (place.Guest is { } g) { Guests.NextLevel(g); Click(); } });
                place.Remove = Tap.Make(place.Frame, "remove bot", dot, dotEdge, new Vector2(size.x * 0.5f - 8f * unit, size.y * 0.5f - 8f * unit), new Vector2(46f, 46f) * unit, like, 28f * unit, () => { if (place.Guest is { } g) { Guests.Remove(g); AudioManager.Get()?.Play("decline"); } });
                place.Remove.Text = "x";
                places.Add(place);
            }
            Vector2 first = places[0].Frame.rect.size;
            float one = first.x / 200f;
            add = Tap.Make(places[0].Box.transform.parent, "add bot", pill, pillEdge, Vector2.zero, new Vector2(180f, 60f) * one, places[0].Box.playerNameText, 32f * one, Add);
            add.transform.SetAsLastSibling();
            LateUpdate();
        }

        private static void Click() => AudioManager.Get()?.Play("navigateMenu2");
        private static void Add() { if (Guests.Add()) AudioManager.Get()?.Play("accept"); }

        private void OnDestroy() { if (Screen == screen) Screen = null; }

        /// <summary>How far the box still is from its place on the screen.</summary>
        private static Vector3 Away(CSBox_online box)
        {
            var slide = box.GetComponent<AnimateInOutUI>();
            var rect = slide.animatedTransforms[0];
            float home = ((float[])AccessTools.Field(typeof(AnimateInOutUI), "originalHeights").GetValue(slide))[0];
            Vector2 at = rect.anchoredPosition, there = slide.horizontalInstead ? new Vector2(home, at.y) : new Vector2(at.x, home);
            return rect.parent.TransformVector(there - at);
        }

        private void Update() { if (Guests.Mine) Pads(); }

        /// <summary>Like on the local screen: Y adds a bot, X sends the last one away, RB changes their level.</summary>
        private void Pads()
        {
            CharacterSelectBox me = screen.characterSelectBox;
            if (!(me.currentGamePad is { } pad) || me.menuState != CharSelectMenu.ready && me.menuState != CharSelectMenu.trueReady) return;
            if (pad.buttonNorth.wasPressedThisFrame) Add();
            if (pad.buttonWest.wasPressedThisFrame && Guests.All.Count > 0) { Guests.Remove(Guests.All.Last()); AudioManager.Get()?.Play("decline"); }
            if (pad.rightShoulder.wasPressedThisFrame && Guests.All.Count > 0)
            {
                Guests.NextLevel(Guests.All[0]);
                foreach (Guest guest in Guests.All) guest.Level = Guests.All[0].Level;
                Click();
            }
        }

        private void LateUpdate()
        {
            foreach (Place place in places)
            {
                if (place.Who < 0 || place.Guest != null) continue;
                if (place.Stand != null) place.Stand.Connected = false; // then the box slides away by itself
                place.Stand = null;
                place.Who = -1;
            }
            foreach (Guest guest in Guests.All)
            {
                if (places.Any(p => p.Who == guest.Persona) || !(places.FirstOrDefault(p => p.Free) is { } free)) continue;
                free.Who = guest.Persona;
                free.Stand = new SteamConnection { id = BotId.Make(0, guest.Level, guest.Persona), steamName = guest.Name, Connected = true, Connecting = false };
                free.Box.Init(free.Stand);
            }
            foreach (Place place in places)
            {
                Guest? guest = place.Guest;
                if (guest != null && place.Stand != null)
                {
                    place.Stand.lobby_team = (byte)guest.Team;
                    place.Stand.lobby_color = guest.Color;
                    place.Stand.lobby_isReady = true;
                    place.Box.playerNameText.text = guest.Name;
                    place.Box.pingText.text = Guests.Mine ? "" : Level.All[guest.Level].Name.ToLower();
                }
                bool mine = guest != null && Guests.Mine;
                place.Team.Show(mine);
                place.Level.Show(mine);
                place.Remove.Show(mine);
                if (!mine) continue;
                Color fill = place.Box.fillImages[0].color, edge = place.Box.borderImages[0].color;
                place.Level.Text = Level.All[guest!.Level].Name.ToLower();
                place.Level.Color(fill, edge, edge);
                place.Remove.Color(fill, edge, edge);
            }
            Place? next = Guests.Room ? places.FirstOrDefault(p => p.Free) : null;
            add.Show(next != null);
            if (next == null) return;
            add.transform.position = next.Frame.position + Away(next.Box);
            add.Text = screen.characterSelectBox.currentGamePad != null ? "bot (Y)" : "add bot";
            add.Color(screen.blue, screen.darkBlue, screen.darkBlue);
        }

        /// <summary>Bots don't answer to the box's questions about the connection.</summary>
        [HarmonyPatch(typeof(CSBox_online), "updatePing")]
        private static class NoPing { private static bool Prefix(CSBox_online __instance) => !BotId.Is(__instance.connectedPlayer.id); }

        /// <summary>The game wants everyone to be ready and two teams. For the teams, bots count too.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), "Update")]
        private static class MayStart
        {
            private static bool before;

            private static void Postfix(CharacterSelectHandler_online __instance, float ___timeSinceHoverStart, ref bool ___allReadyForMoreThanOneFrame)
            {
                bool was = before;
                before = false;
                if (CharacterSelectHandler_online.startButtonAvailable || Guests.All.Count == 0 || !Guests.InLobby) return;
                CharacterSelectBox me = __instance.characterSelectBox;
                List<SteamConnection> friends = SteamManager.instance.connectedPlayers;
                if (friends.Count == 0 || me.menuState != CharSelectMenu.ready && me.menuState != CharSelectMenu.trueReady || friends.Any(f => !f.lobby_isReady)) return;
                int team = me.playerInit.team;
                if (friends.All(f => f.lobby_team == team) && Guests.All.All(g => g.Team == team)) return;
                before = true;
                CharacterSelectHandler_online.startButtonAvailable = true;
                if (was) ___allReadyForMoreThanOneFrame = true;
                float over = ___timeSinceHoverStart * __instance.fadeSpeed;
                __instance.startText.color = Color.Lerp(__instance.darkBlue, Color.white, over);
                __instance.startBorder.color = Color.Lerp(__instance.blue, __instance.orange, over);
            }
        }
    }
}
