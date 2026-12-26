using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    /// <summary>
    /// Puts you back where you were a moment ago, also out of a fall. A tap takes you all the way. Hold, and the place slides along the way until you let go. Where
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

        /// <summary>Where it would go right now. For the picture.</summary>
        internal bool Target(out Vector2 at)
        {
            bool found = Memory.Current!.Back(Slime, physics.radius * (Fix)0.5, Held, out Vec2 to, out _);
            at = (Vector2)to;
            return found;
        }

        protected override void Fire()
        {
            Vec2 from = body.position;
            Fix scale = body.fixtrans.Scale;
            if (Memory.Current == null || !Memory.Current.Back(Slime, physics.radius * (Fix)0.5, Held, out Vec2 to, out int ago)) { AudioManager.Get().Play("smallError"); return; }
            var way = new List<Vector2>();
            Memory.Current.Way(Slime, way, ago);
            RewindView.Leave((Vector2)from, (Vector2)to, (float)scale, sprite, way);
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

        private static readonly Fix Patience = (Fix)0.25, Slide = (Fix)110L;
        private const int Nearest = 24;

        /// <summary>The oldest place, or a newer one if the button is held: it slides towards now and back again. It needs room for a slime.</summary>
        internal bool Back(SlimeController slime, Fix room, Fix held, out Vec2 place, out int ago)
        {
            Track? track = tracks.Find(t => t.Slime == slime);
            int oldest = (track?.Count ?? 0) - 1, span = Mathf.Max(oldest - Nearest, 1);
            int slid = held <= Patience ? 0 : (int)((held - Patience) * Slide) % (2 * span);
            for (ago = oldest - (slid < span ? slid : 2 * span - slid); ago > 6; ago -= 3)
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
        internal void Way(SlimeController slime, List<Vector2> into, int most = 9999)
        {
            into.Clear();
            Track? track = tracks.Find(t => t.Slime == slime);
            for (int ago = 0; track != null && ago < track.Count && ago <= most; ago += 8) into.Add((Vector2)track.Ago(ago));
        }
    }
}
