using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace BoplAbilities.Stones
{
    /// <summary>
    /// The race for the six stones during one round. Stones appear near the platforms, whoever touches one that
    /// they don't have yet gets it, and dying drops everything you had. Everybody collects their own set, so a
    /// round of two can be won this way too. With all six you can snap, which uses them up.
    /// All of this is part of the match and has to come out the same on every computer.
    /// </summary>
    internal sealed class StoneRound : MonoUpdatable
    {
        internal const string Name = "Infinity Stones";

        /// <summary>What the round remembers about one player.</summary>
        internal sealed class Hand
        {
            internal readonly Player Player;
            internal int Stones;
            /// <summary>Seconds the button has been held for a snap.</summary>
            internal Fix Charge;
            internal int Snaps;
            internal Color Color;
            internal int Deaths;
            internal Vec2 Last;
            internal bool LetGo;

            internal Hand(Player player, Color color) { Player = player; Color = color; Deaths = player.Deaths; }
            internal bool Has(Stone stone) => (Stones & stone.Bit()) != 0;
            internal bool Full => Stones == Six.All;
        }

        private static readonly Fix LowestAbove = (Fix)2L, HighestAbove = (Fix)5L, Room = (Fix)1.2, FromWater = (Fix)3L, FromEdge = (Fix)4L;
        private static readonly Fix FromStones = (Fix)5L, FromPlayers = (Fix)7L, SpillRange = (Fix)24L;
        /// <summary>Seconds before a stone appears that its place is known. The Mind stone shows it.</summary>
        private static readonly Fix Warning = (Fix)2L;
        private const int Tries = 24;
        private static StoneRound? template;

        private readonly List<Hand> hands = new List<Hand>();
        private readonly List<LooseStone> stones = new List<LooseStone>();
        private readonly List<(Hand hand, PhysicsParent body)> bodies = new List<(Hand, PhysicsParent)>();
        private readonly List<StickyRoundedRectangle> grounds = new List<StickyRoundedRectangle>();
        private readonly List<Stone> bag = new List<Stone>();
        private FixTransform place = null!;
        private Fix until;
        private bool known;
        private Stone nextKind;
        private Anchor nextSpot;

        internal static StoneRound? Current { get; private set; }

        /// <summary>For the test arena: no new stones for now.</summary>
        internal static bool Quiet;

        internal IReadOnlyList<Hand> Hands => hands;
        internal IReadOnlyList<LooseStone> Loose => stones;
        /// <summary>Where the next stone will appear and which one, once that's decided.</summary>
        internal (Stone kind, Vec2 at)? Next => known && !nextSpot.Gone ? (nextKind, nextSpot.Place) : ((Stone, Vec2)?)null;

        internal static bool Has(int playerId, Stone stone) => Current != null && !Current.IsDestroyed && Current.HandOf(playerId) is { } hand && hand.Has(stone);

        internal Hand? HandOf(int playerId)
        {
            foreach (Hand hand in hands) if (hand.Player.Id == playerId) return hand;
            return null;
        }

        /// <summary>Every round starts from nothing, at the moment the slimes are put on the map.</summary>
        [HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
        internal static class RoundStart
        {
            private static void Postfix(GameSessionHandler __instance)
            {
                if (TutorialGameHandler.isInTutorial) return;
                if (template == null) template = CreateTemplate();
                StoneRound round = FixTransform.InstantiateFixed(template, Vec2.zero);
                foreach (Player player in PlayerHandler.Get().PlayerList()) round.hands.Add(new Hand(player, player.Color != null ? player.Color.GetColor("_ShadowColor") : __instance.teamColors.teamColors[player.Team].fill));
                round.until = Tuning.Stones.First;
                Current = round;
            }
        }

        private static StoneRound CreateTemplate()
        {
            var thing = new GameObject("Stones");
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            var round = thing.AddComponent<StoneRound>();
            round.HierarchyNumber = 4;
            return round;
        }

        private void Awake()
        {
            Updater.RegisterUpdatable(this);
            place = GetComponent<FixTransform>();
            NextStoneView.For(this);
        }

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            if (GameSessionHandler.HasGameEnded()) { foreach (Hand hand in hands) hand.Charge = Fix.Zero; known = false; return; }
            FindBodies();
            foreach (Hand hand in hands) NoticeDeath(hand);
            if (!GameTime.IsTimeStopped())
            {
                for (int i = stones.Count - 1; i >= 0; i--) if (!stones[i].Wait(dt)) Remove(i);
                SendNext(dt);
            }
            for (int i = stones.Count - 1; i >= 0; i--) if (stones[i].Ready && Taker(stones[i]) is { } taker) Give(taker, i);
            foreach (Hand hand in hands) Charge(hand, dt);

            // The game's own online check adds up where everything is, so this makes it notice a different hand too.
            long held = 0;
            foreach (Hand hand in hands) held = held * 64 + hand.Stones;
            place.position = new Vec2(until, (Fix)held);
        }

        // ---- who is where

        private void FindBodies()
        {
            bodies.Clear();
            DetPhysics world = DetPhysics.Get();
            int players = LayerMask.NameToLayer("Player");
            for (int i = 0; i < world.circles.Length; i++) Look(world.circles.physicsParents[i], players);
            for (int i = 0; i < world.boxes.Length; i++) Look(world.boxes.physicsParents[i], players);
            for (int i = 0; i < world.roundedRects.Length; i++) Look(world.roundedRects.physicsParents[i], players);
        }

        /// <summary>Slimes and whatever they have turned into.</summary>
        private void Look(PhysicsParent thing, int players)
        {
            if (!DetPhysics.IsActive(thing) || thing.fixTrans == null || thing.fixTrans.IsDestroyed || thing.fixTrans.gameObject.layer != players) return;
            IPlayerIdHolder holder = thing.fixTrans.GetComponent<IPlayerIdHolder>();
            if (holder == null || !(HandOf(holder.GetPlayerId()) is { } hand)) return;
            foreach (var (_, body) in bodies) if (body.instanceId == thing.instanceId) return;
            hand.Last = thing.fixTrans.position;
            bodies.Add((hand, thing));
        }

        private bool IsAround(Hand hand)
        {
            foreach (var (owner, _) in bodies) if (owner == hand) return true;
            return false;
        }

        /// <summary>Dying drops your stones, also if Revival brings you back. Losing one of two clones doesn't.</summary>
        private void NoticeDeath(Hand hand)
        {
            if (hand.Deaths == hand.Player.Deaths) return;
            hand.Deaths = hand.Player.Deaths;
            if (IsAround(hand)) return;
            int had = hand.Stones;
            hand.Stones = 0;
            hand.Charge = Fix.Zero;
            for (int i = 0; i < Six.Count; i++)
                if ((had & 1 << i) != 0 && (FindSpot(hand.Last, out Anchor spot) || FindSpot(null, out spot))) stones.Add(LooseStone.Appear((Stone)i, spot, hand.Last));
        }

        // ---- new stones

        private void SendNext(Fix dt)
        {
            if (Quiet) { known = false; return; }
            int waiting = 0, alive = 0;
            foreach (LooseStone stone in stones) if (!stone.Dropped) waiting++;
            foreach (Hand hand in hands) if (hand.Player.IsAlive) alive++;
            if (waiting >= Tuning.Stones.AtOnce) return;
            until -= dt;
            if (!known && until <= Warning) known = Draw(out nextKind) && FindSpot(null, out nextSpot);
            if (until > 0L || !known) return;
            if (nextSpot.Gone || nextSpot.Hidden || Blocked(nextSpot.Place)) { known = false; return; } // try again elsewhere
            stones.Add(LooseStone.Appear(nextKind, nextSpot));
            known = false;
            // More players need more stones.
            until = Tuning.Stones.Every * (Fix)2L / (Fix)System.Math.Max(2, alive);
        }

        /// <summary>
        /// Takes the next stone out of a shuffled bag with one of each, so nobody has to wait forever for their last one.
        /// Stones that everybody alive already has, or that are lying around, stay in the bag.
        /// </summary>
        private bool Draw(out Stone kind)
        {
            int wanted = 0;
            foreach (Hand hand in hands) if (hand.Player.IsAlive) wanted |= Six.All & ~hand.Stones;
            foreach (LooseStone stone in stones) wanted &= ~stone.Kind.Bit();
            kind = default;
            if (wanted == 0) return false;
            for (int round = 0; round < 2; round++)
            {
                for (int i = 0; i < bag.Count; i++)
                {
                    if ((wanted & bag[i].Bit()) == 0) continue;
                    kind = bag[i];
                    bag.RemoveAt(i);
                    return true;
                }
                bag.Clear();
                for (int i = 0; i < Six.Count; i++) bag.Insert(Updater.RandomInt(0, i + 1), (Stone)i);
            }
            return false;
        }

        /// <summary>A free place in the air near a random platform.</summary>
        private bool FindSpot(Vec2? near, out Anchor spot)
        {
            spot = default;
            grounds.Clear();
            var platforms = DetPhysics.Get().roundedRects;
            for (int i = 0; i < platforms.Length; i++)
            {
                if (!DetPhysics.IsActive(platforms.physicsParents[i])) continue;
                GameObject thing = platforms.physicsParents[i].fixTrans.gameObject;
                if (thing.Is(Tag.Platform)) grounds.Add(thing.GetComponent<StickyRoundedRectangle>());
            }
            if (grounds.Count == 0) return false;
            for (int i = 0; i < Tries; i++)
            {
                StickyRoundedRectangle ground = grounds[Updater.RandomInt(0, grounds.Count)];
                Vec2 at = ground.PositionFromLocalPlayerPos(Luck.Between(Fix.Zero, Fix.One), Luck.Between(LowestAbove, HighestAbove));
                if (Blocked(at) || near != null && Vec2.Distance(at, near.Value) > SpillRange || Crowded(at, near == null)) continue;
                spot = new Anchor(ground.GetComponent<FixTransform>(), at);
                return true;
            }
            return false;
        }

        private static bool Blocked(Vec2 at) =>
            at.y < SceneBounds.WaterHeight + FromWater || at.y < SceneBounds.Camera_YMin + FromWater || at.y > SceneBounds.Camera_YMax - FromEdge
            || at.x < SceneBounds.Camera_XMin + FromEdge || at.x > SceneBounds.Camera_XMax - FromEdge || Landing.InTheWay(at, Room, null) != null;

        private bool Crowded(Vec2 at, bool alsoPlayers)
        {
            foreach (LooseStone stone in stones) if (Vec2.Distance(at, stone.Goal) < FromStones) return true;
            if (alsoPlayers) foreach (var (_, body) in bodies) if (Vec2.Distance(at, body.fixTrans.position) < FromPlayers) return true;
            return false;
        }

        // ---- picking up

        /// <summary>The nearest player who can reach it and doesn't have one like it.</summary>
        private Hand? Taker(LooseStone stone)
        {
            Hand? best = null;
            Fix closest = Fix.MaxValue;
            foreach (var (hand, body) in bodies)
            {
                if (hand.Has(stone.Kind) || GameTime.IsTimeStoppedFor(hand.Player.Id)) continue;
                Fix distance = Vec2.Distance(body.fixTrans.position, stone.Place);
                Fix reach = Tuning.Stones.Reach * Fix.Max(body.fixTrans.Scale, Fix.One) * (hand.Has(Stone.Soul) ? Tuning.Stones.LongerReach : Fix.One);
                if (distance > reach || distance >= closest) continue;
                best = hand;
                closest = distance;
            }
            return best;
        }

        private void Give(Hand hand, int index)
        {
            LooseStone stone = stones[index];
            hand.Stones |= stone.Kind.Bit();
            StoneView.Burst(stone.Kind, (Vector2)stone.Place);
            StoneBar.Got(hand, stone.Kind);
            AudioManager.Get().Play(hand.Full ? "rollReady" : "abilityPickup");
            Remove(index);
        }

        private void Remove(int index)
        {
            Updater.DestroyFix(stones[index].gameObject);
            stones.RemoveAt(index);
        }

        /// <summary>For the test arena: puts a stone somewhere.</summary>
        internal void Put(Stone kind, Vec2 at)
        {
            StickyRoundedRectangle? nearest = null;
            Fix closest = Fix.MaxValue;
            var platforms = DetPhysics.Get().roundedRects;
            for (int i = 0; i < platforms.Length; i++)
            {
                if (!DetPhysics.IsActive(platforms.physicsParents[i]) || !platforms.physicsParents[i].fixTrans.gameObject.Is(Tag.Platform)) continue;
                var ground = platforms.physicsParents[i].fixTrans.GetComponent<StickyRoundedRectangle>();
                Fix distance = Vec2.Distance(ground.GetClosestPoint(at), at);
                if (distance < closest) { nearest = ground; closest = distance; }
            }
            if (nearest != null) stones.Add(LooseStone.Appear(kind, new Anchor(nearest.GetComponent<FixTransform>(), at)));
        }

        /// <summary>For the test arena: back to the start of the round.</summary>
        internal void Clear()
        {
            for (int i = stones.Count - 1; i >= 0; i--) Remove(i);
            foreach (Hand hand in hands) { hand.Stones = 0; hand.Charge = Fix.Zero; }
            known = false;
            until = Tuning.Stones.First;
        }

        /// <summary>For the test arena.</summary>
        internal void GiveAll(Player player)
        {
            if (HandOf(player.Id) is { } hand) hand.Stones = Six.All;
        }

        // ---- the snap

        /// <summary>Hold the button with all six. You stay a slime and can keep moving, but you can't be in another ability.</summary>
        private void Charge(Hand hand, Fix dt)
        {
            bool held = hand.Player.SelectButton_isDown();
            if (!held) hand.LetGo = true;
            if (GameTime.IsTimeStoppedFor(hand.Player.Id)) return;
            PhysicsParent? slime = held && hand.Full && hand.LetGo ? FreeSlime(hand) : null;
            if (slime == null) { hand.Charge = Fix.Zero; return; }
            if (hand.Charge == 0L) SnapView.Raise(hand, slime.Value.fixTrans);
            hand.Charge += dt;
            if (hand.Charge < Tuning.Snap.WindUp) return;
            hand.Charge = Fix.Zero;
            hand.Stones = 0;
            hand.LetGo = false;
            hand.Snaps++;
            Snap.Fire(hand.Player.Id, slime.Value);
        }

        private PhysicsParent? FreeSlime(Hand hand)
        {
            foreach (var (owner, body) in bodies)
                if (owner == hand && body.fixTrans.TryGetComponent(out SlimeController slime) && slime.HasSpawned && !slime.suppressInput) return body;
            return null;
        }

        /// <summary>The Time stone. It never finishes a cooldown itself, so the game notices that moment as usual.</summary>
        [HarmonyPatch(typeof(SlimeController), nameof(SlimeController.UpdateSim))]
        internal static class FasterCooldowns
        {
            private static void Postfix(SlimeController __instance, Fix simDeltaTime, bool ___isInAbility, Fix[] ___abilityCooldownTimers)
            {
                if (___isInAbility || !Has(__instance.playerNumber, Stone.Time)) return;
                Fix extra = GameTime.FixedDeltaTime(__instance.playerNumber, simDeltaTime) * (Tuning.Stones.FasterCooldowns - Fix.One);
                for (int i = 0; i < __instance.abilities.Count && i < ___abilityCooldownTimers.Length; i++)
                {
                    AbilityMonoBehaviour ability = __instance.abilities[i];
                    if (ability == null || ability.IsDestroyed || GameTime.IsTimeStopped() && ability.CooldownStoppedDuringTimeStop) continue;
                    if (___abilityCooldownTimers[i] + extra < ability.GetCooldown()) ___abilityCooldownTimers[i] += extra;
                }
            }
        }
    }
}
