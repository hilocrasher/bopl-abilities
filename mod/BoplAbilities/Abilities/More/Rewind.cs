using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// Puts you back where you were a moment ago, also out of a fall. Hold to see the way back, let go to take it. Where
    /// you vanish, time snaps shut and shoves everybody away. Time goes back for your other abilities too: what you used
    /// in the meantime is ready again.
    /// </summary>
    internal sealed class Rewind : HandAbility
    {
        internal const string Name = "Rewind";

        protected override Fix WindUp => (Fix)0.12;
        protected override Fix Recover => (Fix)0.1;

        internal SlimeController Slime => ability.GetSlimeController();

        internal static GameObject CreateTemplate()
        {
            Rewind rewind = CreateTemplate<Rewind>(Name, Tuning.Rewind.Cooldown);
            GloveView.AddTo(rewind.gameObject, Artwork.Hands["rewind"], new Vector2(1.2f, 0f));
            RewindView.AddTo(rewind.gameObject);
            return rewind.gameObject;
        }

        protected override void Fire()
        {
            Vec2 from = body.position;
            Fix scale = body.fixtrans.Scale;
            if (Memory.Current == null || !Memory.Current.Back(Slime, physics.radius * (Fix)0.5, out Vec2 to, out int ago)) { AudioManager.Get().Play("smallError"); return; }
            RewindView.Leave((Vector2)from, (Vector2)to, (float)scale, sprite);
            Effects.Shock(from, Tuning.Rewind.ShockRange, Tuning.Rewind.ShockPush, Tuning.Rewind.ShockPush, scale, PlayerId);
            Crowd.Put(body.fixtrans, to, Vec2.zero);
            Memory.Current.Refresh(Slime, ago, ability);
            Memory.Current.Forget(Slime);
            AudioManager.Get().Play("reviveOnDeath");
        }
    }

    /// <summary>Remembers where every slime has been during the last seconds. One per round.</summary>
    internal sealed class Memory : MonoUpdatable
    {
        private sealed class Track
        {
            internal SlimeController Slime = null!;
            internal readonly Vec2[] Places = new Vec2[600];
            /// <summary>How long each of the three abilities had been waiting by then.</summary>
            internal readonly Fix[,] Waits = new Fix[600, 3];
            /// <summary>How many places are filled in, and where the next one goes.</summary>
            internal int Count, Next;
            internal int At(int ticksAgo) => ((Next - 1 - ticksAgo) % Places.Length + Places.Length) % Places.Length;
            internal Vec2 Ago(int ticks) => Places[At(ticks)];
        }

        private static readonly AccessTools.FieldRef<SlimeController, Fix[]> timers = AccessTools.FieldRefAccess<SlimeController, Fix[]>("abilityCooldownTimers");
        private static Memory? template;
        private readonly List<Track> tracks = new List<Track>();

        internal static Memory? Current { get; private set; }
        private static int Longest => Mathf.Clamp((int)(Tuning.Rewind.Back * (Fix)60L), 1, 599);

        [HarmonyPatch(typeof(GameSessionHandler), "Init")]
        internal static class RoundStart
        {
            private static void Postfix()
            {
                if (template == null)
                {
                    var thing = new GameObject("Memory");
                    thing.transform.SetParent(AbilityRegistry.Shelf);
                    thing.AddComponent<FixTransform>();
                    template = thing.AddComponent<Memory>();
                    template.HierarchyNumber = 3;
                }
                Current = FixTransform.InstantiateFixed(template, Vec2.zero);
            }
        }

        private void Awake() => Updater.RegisterUpdatable(this);

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            tracks.RemoveAll(t => t.Slime == null || t.Slime.IsDestroyed);
            foreach (FixTransform body in Crowd.Players())
            {
                SlimeController? slime = Crowd.SlimeOf(body);
                if (slime == null || !slime.HasSpawned || GameTime.IsTimeStoppedFor(slime.playerNumber)) continue;
                Track? track = tracks.Find(t => t.Slime == slime);
                if (track == null) tracks.Add(track = new Track { Slime = slime });
                track.Places[track.Next] = body.position;
                Fix[] waits = timers(slime);
                for (int i = 0; i < 3 && i < waits.Length; i++) track.Waits[track.Next, i] = waits[i];
                track.Next = (track.Next + 1) % track.Places.Length;
                track.Count = Mathf.Min(track.Count + 1, Longest + 1);
            }
        }

        /// <summary>The oldest place that still has room for a slime.</summary>
        internal bool Back(SlimeController slime, Fix room, out Vec2 place, out int ago)
        {
            Track? track = tracks.Find(t => t.Slime == slime);
            for (ago = (track?.Count ?? 0) - 1; ago > 6; ago -= 3)
            {
                place = track!.Ago(ago);
                if (Landing.InTheWay(place, room, null) == null) return true;
            }
            place = Vec2.zero;
            return false;
        }

        /// <summary>The other abilities are as ready as they were back then, if that's better than now.</summary>
        internal void Refresh(SlimeController slime, int ago, AbilityMonoBehaviour except)
        {
            Track? track = tracks.Find(t => t.Slime == slime);
            Fix[] waits = timers(slime);
            for (int i = 0; track != null && i < slime.abilities.Count && i < 3 && i < waits.Length; i++)
                if (slime.abilities[i] != except) waits[i] = Fix.Max(waits[i], track.Waits[track.At(ago), i]);
        }

        /// <summary>After going back there's nothing older to go back to.</summary>
        internal void Forget(SlimeController slime)
        {
            Track? track = tracks.Find(t => t.Slime == slime);
            if (track != null) track.Count = 0;
        }

        /// <summary>For the picture: every few places on the way back, newest first.</summary>
        internal void Way(SlimeController slime, List<Vector2> into)
        {
            into.Clear();
            Track? track = tracks.Find(t => t.Slime == slime);
            for (int ago = 0; track != null && ago < track.Count; ago += 8) into.Add((Vector2)track.Ago(ago));
        }
    }
}
