using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// One bot. Every fraction of a second it imagines a few dozen things it could do (stand, walk, jump now or later,
    /// steer), plays each one forward in its head, and does the one that keeps it alive and gets it where it wants to be.
    /// On top of that it has a mood, a favorite distance, a target, and an ability it is itching to use.
    /// </summary>
    internal sealed class Brain
    {
        internal struct Step
        {
            internal int Walk, StopAt, JumpAt, Steer, TurnAt, Steer2;
        }

        private static readonly AccessTools.FieldRef<SlimeController, Fix[]> timers = AccessTools.FieldRefAccess<SlimeController, Fix[]>("abilityCooldownTimers");

        internal readonly Player Player;
        internal readonly Level Level;
        internal readonly Persona Persona;
        internal readonly Hands Hands;

        internal View View = null!, Old = null!;
        internal Body Me, Foe;
        internal bool HasFoe;
        internal float FoeAway;
        private Guess guess = null!;

        private Step plan;
        private int planAge, nextThink, nextLook, nextTarget, nextMood, nextSpot;
        private bool wasGround;
        private float planRisk;
        private readonly Dictionary<int, float> noticed = new Dictionary<int, float>();
        private readonly float[] readySince = new float[3];
        internal readonly int[] Used = new int[3];
        private readonly string[] names = { "", "", "" };

        // The mood: what it is trying to do for the next few seconds.
        internal float Want = 14f, Give = 6f, Sight = 0.1f, Eager;
        private int weapon = -1;
        private Vector2 spot;
        private bool strolling;

        internal Use? Using;
        private int alive;

        internal Brain(Player player, Level level, Persona persona)
        {
            Player = player;
            Level = level;
            Persona = persona;
            Hands = new Hands(player, level);
        }

        internal string LastShot = "";
        internal Step Move => plan; // for tests
        internal float Best => best;
        internal string Plan => $"walk {plan.Walk} until {plan.StopAt} jump {plan.JumpAt} steer {plan.Steer}/{plan.TurnAt}/{plan.Steer2} age {planAge} best {best:0.00} risk {planRisk:0.0}{(Doomed ? " doomed" : "")}";
        internal string Road => $"me {Me.At} up {Me.Up} foe {Foe.At} want {Want:0}+-{Give:0} sight {Sight:0.0} eager {Eager:0.0} " + roads?.Say(View, View.BlockIndex(Me.BlockId), foeBlock);
        internal string Doing => Using == null ? "" : Using.Name;
        internal float Now => alive / 60f;
        internal string Has(int slot) => names[slot];

        /// <summary>Online a button counts some ticks later. The bot plans from where it will be by then, like people who are used to it.</summary>
        internal int Late;
        private int Behind => BotMatch.Reckons ? Late : 0;

        private int wins, lost;

        /// <summary>Called before every round. True when it has lost so often that it wants another ability.</summary>
        internal bool Loses()
        {
            lost = Player.GamesWon > wins ? 0 : lost + 1;
            wins = Player.GamesWon;
            if (lost < 4 || Random.value > 0.5f) return false; // the first round counts as one
            lost = 1;
            return true;
        }

        internal void NewRound()
        {
            Using = null;
            again = -1;
            Presses = 0;
            noticed.Clear();
            Used[0] = Used[1] = Used[2] = 0;
            options.Clear();
            tried = 0;
            plan = default;
            Opening = 0f; nextPeek = 0;
            alive = planAge = nextLook = nextTarget = nextMood = nextSpot = 0;
            nextThink = Random.Range(0, 14); // not everybody at once: four plans in one tick are a hitch
            HasFoe = false;
            Gear.Forget();
            held = heading = headingFor = cheerAt = 0; restless = bored = 0f;
            weapon = -1;
            Hands.LetGo();
        }

        internal void Tick()
        {
            View = Eyes.Now;
            if (!FindMe()) { Hands.LetGo(); Hands.Apply(); Using = null; return; }
            if (alive++ == 0) Hands.Rest(Me.At + Random.insideUnitCircle * 6f);
            Old = Eyes.Ago(Level.React);
            guess = Old.Guess;
            Worry();
            FindFoe();
            if (cheerAt == 0 && GameSessionHandler.HasGameEnded()) cheerAt = alive + Random.Range(8, 30);
            Ready();
            Peek();
            Mood();

            if (Using != null && !Using.Go()) { Using = null; nextLook = alive + Random.Range(6, 16); }
            if (cheerAt == 0 && !Snap() && Using == null && !Me.Transformed && alive >= nextLook && alive > 40 + Level.React)
            {
                nextLook = alive + 4;
                Using = Skills.Choose(this);
            }

            Again();

            bool moves = !Me.Transformed || Using == null || Using.Walks;
            if (Using is { Steady: true } && !Me.Transformed) { } // the fingers stay where they are
            else if (moves)
            {
                if (Me.Ground != wasGround) Think(Mathf.Min(4, ++BotMatch.Landed)); // at the start everybody lands at once
                else if (planRisk < 0.3f && slices > 1 && Sudden()) Think(1);
                else if (alive >= nextThink && tried >= options.Count) Think(4);
                Weigh();
                Follow();
            }
            else if (Using!.Drive == null) Hands.Walk(Me.Ground ? 0 : Home(), Vector2.up, Me.Ground);
            if (!moves && alive % 3 == 0) planRisk = Exposed();
            wasGround = Me.Ground;
            Feel();
            if (Using == null) Gaze();
            Hands.Apply();
        }

        private int again = -1, againFor;

        /// <summary>A second press for something that's already out there: a short tap, after the moment a person needs to see it.</summary>
        private void Again()
        {
            if (again >= 0)
            {
                againFor++;
                if (againFor > 0) Hands.Ability(again, againFor < 5);
                if (againFor >= 5) again = -1;
                return;
            }
            if (Using != null || Me.Transformed || alive % 3 != 0) return;
            string what = Recalls.Now(this);
            if (what == "") return;
            for (int i = 0; i < 3; i++)
                if (names[i] == what && !IsReady(i)) { again = i; againFor = -Random.Range(1, 6); Presses++; return; }
        }

        internal int Presses; // for tests

        private bool FindMe()
        {
            bool found = false;
            for (int i = 0; i < View.Bodies.Count; i++)
            {
                if (View.Bodies[i].Player != Player.Id || found && View.Bodies[i].Clone) continue;
                Me = View.Bodies[i];
                found = true;
                if (!Me.Clone) break;
            }
            return found;
        }

        // ---- the enemy

        private void FindFoe()
        {
            float best = float.MaxValue;
            int keep = HasFoe && alive < nextTarget ? Foe.Player : -1;
            bool found = false;
            foreach (Body other in Old.Bodies)
            {
                if (other.Team == Me.Team || other.Player == Player.Id) continue;
                if (other.Hidden && (other.At - Me.At).sqrMagnitude > 25f) continue;
                float away = (other.At - Me.At).magnitude;
                float cost = away + (other.Player == keep ? -30f : 0f) + (View.Clear(Me.At, other.At) ? -8f : 0f) + (other.Clone ? 6f : 0f) - Stones.Of(other.Player) * (Stones.Of(other.Player) == 6 ? 8f : 1.5f); // whoever is about to snap comes first
                if (cost >= best) continue;
                best = cost;
                Foe = other;
                found = true;
            }
            HasFoe = found;
            if (alive >= nextTarget) nextTarget = alive + Random.Range(80, 200);
            FoeAway = found ? (Ahead(0f) - Me.At).magnitude : 99f;
        }

        /// <summary>Where the enemy will probably be in this many seconds, as far as a person could tell.</summary>
        internal Vector2 Ahead(float seconds)
        {
            float time = seconds * Level.Lead + (Level.React + Behind) / 60f;
            Vector2 at = Foe.At, speed = Foe.Speed;
            if (Foe.Ground || Foe.Transformed && Foe.Doing != "Rock") return at + speed * Mathf.Min(time, 0.45f);
            float pull = Foe.Can.Fall * Old.Pull;
            for (float t = 0f; t < time && t < 1.2f; t += 1f / 30f)
            {
                speed.y -= 2f * (pull + pull / Foe.Can.FallSpeed * speed.y);
                Vector2 next = at + speed / 30f;
                if (Old.NearestBlock(next, out float room) >= 0 && room < 0.76f * Foe.Size) break;
                at = next;
            }
            return at;
        }

        internal bool Sees(float width = 0.35f) => HasFoe && View.Clear(Me.At, Ahead(0f), width);

        // ---- mood

        private void Ready()
        {
            Fix[] times = timers(Me.Slime);
            for (int i = 0; i < 3; i++)
            {
                bool ready = false;
                names[i] = "";
                if (i < Me.Slime.abilities.Count && Me.Slime.abilities[i] is { } ability && ability != null && !ability.IsDestroyed)
                {
                    names[i] = Eyes.Plain(ability.gameObject.name);
                    ready = times[i] > ability.GetCooldown() && Player.CanUseAbilities && ability.IsCastable(Player);
                }
                if (!ready) readySince[i] = -1f;
                else if (readySince[i] < 0f) readySince[i] = Now;
            }
        }

        /// <summary>Is there an ability that was used between so and so many seconds ago, and still has a while to wait?</summary>
        internal bool JustUsed(float least, float most)
        {
            Fix[] times = timers(Me.Slime);
            for (int i = 0; i < 3 && i < Me.Slime.abilities.Count; i++)
                if (names[i] != "" && names[i] != "Rewind" && !IsReady(i) && (float)times[i] is var ago && ago > least && ago < most && (float)Me.Slime.abilities[i].GetCooldown() - ago > 1.5f && alive > 200) return true;
            return false;
        }

        /// <summary>For tests: only this player's bot reads the other side's abilities. 0 is everybody.</summary>
        internal static int OnlyOne;

        /// <summary>
        /// Everybody sees the three signs around a player's head. From 1 (they have nothing left, go!) to -1 (they have
        /// everything ready and I have nothing, stay away). Better bots look more often.
        /// </summary>
        internal float Opening { get; private set; }
        private int nextPeek;

        private void Peek()
        {
            if (alive < nextPeek) return;
            nextPeek = alive + Level.React + Random.Range(6, 24);
            float was = Opening;
            Opening = 0f;
            if (!HasFoe || Foe.Slime == null || Foe.Hidden || Foe.Transformed || OnlyOne != 0 && OnlyOne != Player.Id) return;
            Fix[] times = timers(Foe.Slime);
            float theirs = 0f, mine = 0f;
            for (int i = 0; i < Foe.Slime.abilities.Count && i < 3; i++)
                if (Foe.Slime.abilities[i] is { } ability && ability != null && !ability.IsDestroyed && (float)(ability.GetCooldown() - times[i]) < 0.8f) theirs += Skills.Reach(Eyes.Plain(ability.gameObject.name)).Hunger;
            for (int i = 0; i < 3; i++) if (IsReady(i)) mine += Skills.Reach(names[i]).Hunger;
            Opening = Mathf.Clamp((mine - theirs) / 1.4f, -1f, 1f) * Level.Wisdom;
            if (Mathf.Abs(Opening - was) > 0.6f) nextMood = Mathf.Min(nextMood, alive + Random.Range(2, 12));
        }

        internal bool IsReady(int slot) => readySince[slot] >= 0f;
        internal float Waiting(int slot) => IsReady(slot) ? Now - readySince[slot] : 0f;
        internal bool CanUse(int slot) => IsReady(slot) && slot < Me.Slime.abilities.Count && (Me.Ground || !Me.Slime.abilities[slot].OnlyCastableOnGround);

        private void Mood()
        {
            if (alive < nextMood && (weapon < 0 || IsReady(weapon))) return;
            nextMood = alive + Random.Range(90, 260);
            float best = 0f;
            weapon = -1;
            for (int i = 0; i < 3; i++)
            {
                if (!IsReady(i)) continue;
                float likes = Skills.Reach(names[i]).Hunger * Random.Range(0.6f, 1.4f);
                if (likes <= best) continue;
                best = likes;
                weapon = i;
            }
            if (Me.Doing == "Hulk Smash" || HasFoe && Me.Size - Foe.Size > 0.68f) { Want = 0f; Give = 1f; Sight = 0.1f; Eager = 1f; return; }
            if (weapon < 0)
            {
                // Nothing to shoot with: hang back, and out of sight if it's that kind of bot.
                Want = Mathf.Lerp(26f, 12f, Persona.Bold) - 7f * Opening;
                Give = 9f;
                Sight = Mathf.Lerp(-0.14f, 0f, Persona.Bold) * Level.Wisdom;
                Eager = 0.25f;
                return;
            }
            Reach reach = Skills.Reach(names[weapon]);
            Want = Mathf.Lerp(reach.Far, reach.Near, Mathf.Clamp01(Persona.Bold * 0.7f + Random.value * 0.3f + 0.35f * Opening));
            Give = Mathf.Max(1.5f, (reach.Far - reach.Near) * 0.35f);
            Sight = reach.NeedsSight ? 0.16f : 0f;
            Eager = Mathf.Lerp(0.55f, 1.1f, Persona.Bold) + 0.35f * Mathf.Max(0f, Opening);
        }

        /// <summary>With no target in the hands, the mouse drifts around the enemy like it does for a person.</summary>
        private void Gaze()
        {
            if (!HasFoe) return;
            if (alive % 24 == Player.Id * 5 % 24) lookOff = Random.insideUnitCircle * 3.5f;
            Hands.Point(Ahead(0f) + lookOff);
        }

        private Vector2 lookOff;

        /// <summary>How close the nearest platform is that this bot isn't standing on.</summary>
        internal float Squeeze()
        {
            float room = 99f;
            for (int i = 0; i < View.Blocks.Count; i++)
                if (View.Blocks[i].Id != Me.BlockId) room = Mathf.Min(room, View.Blocks[i].Distance(Me.At, 0.1f));
            return room;
        }

        /// <summary>Busy with something in the air: which way to lean so there is ground below afterwards.</summary>
        private int Home()
        {
            if (alive % 5 != 0) return home;
            float closest = 999f;
            home = 0;
            Body slime = Me;
            slime.Can = Physique.Slime;
            for (int way = 0; way <= 2; way++)
            {
                int lean = way == 2 ? -1 : way;
                Legs legs = Legs.Flying(slime, Me.At, Me.Speed);
                for (int t = 0; t < 130 && !legs.Dead && !legs.Ground; t++) legs.Step(View, lean, false, t / 60f);
                if (legs.Ground) { home = lean; return home; }
            }
            for (int i = 0; i < View.Blocks.Count; i++)
            {
                float side = View.Blocks[i].Middle.x - Me.At.x;
                if (View.Blocks[i].Middle.y > Me.At.y + 3f || Mathf.Abs(side) >= closest) continue;
                closest = Mathf.Abs(side);
                home = side > 0f ? 1 : -1;
            }
            return home;
        }

        private int home;

        // ---- moving

        /// <summary>Nobody overlooks these, and everybody remembers their own.</summary>
        private static readonly HashSet<string> Bright = new HashSet<string> { "Coils loading", "Tesla coil", "Coil", "Black hole", "Beam" };

        private bool Notices(int threat)
        {
            int id = guess[threat].Id;
            if (guess[threat].Owner == Player.Id || Bright.Contains(guess[threat].What)) return true;
            if (!noticed.TryGetValue(id, out float roll)) noticed[id] = roll = Random.value;
            return roll >= Level.Overlook;
        }

        private float RiskAt(Vector2 at, float radius, int ticks)
        {
            float safe = 1f;
            for (int i = 0; i < worries.Count; i++)
            {
                float risk = guess.Risk(worries[i], at, radius, ticks + Level.React, 1.6f);
                if (risk > 0f && guess[worries[i]].What == "Mine" && SameTeam(guess[worries[i]].Owner)) risk *= 0.3f; // it only goes off for others, but it does go off
                if (risk > 0f) safe *= 1f - risk;
            }
            return 1f - safe;
        }

        /// <summary>Busy with an ability it still keeps an eye out: how likely is it to be hit if it just stays like this?</summary>
        private float Exposed()
        {
            float worst = 0f;
            for (int t = 0; t <= 33; t += 3) worst = Mathf.Max(worst, RiskAt(Me.Ground ? Me.At : Me.At + Me.Speed * (t / 60f), 0.76f * Me.Size, t));
            return worst;
        }

        private readonly List<int> worries = new List<int>();

        /// <summary>Which of the dangerous things on screen this bot has noticed and has to care about.</summary>
        private void Worry()
        {
            worries.Clear();
            for (int i = 0; i < guess.Count; i++)
            {
                ref Threat threat = ref guess[i];
                if (threat.Owner == Player.Id && (threat.SparesOwner || Me.Transformed)) continue;
                if (threat.What == "Mouth" && (SameTeam(threat.Owner) || threat.Scale - Me.Size < 0.6f)) continue;
                if (threat.What == "Boulder" && threat.Id == Me.BlockId) continue; // standing on it
                if (Notices(i)) worries.Add(i);
            }
        }

        private bool SameTeam(int id)
        {
            Player other = PlayerHandler.Get().GetPlayer(id);
            return other != null && other.Team == Me.Team;
        }

        private bool Sudden() => alive % 3 == 0 && RiskAt(Me.At, 0.76f * Me.Size, 14) > 0.5f;

        private const int Never = 9999;
        private Roads roads = null!;
        private int foeBlock = -1;
        private readonly List<int> prizeBlocks = new List<int>();
        private bool snapping;

        /// <summary>All six stones: hold the snap, away from trouble if possible. It takes a moment, so not while something is flying at it.</summary>
        private bool Snap()
        {
            if (Stones.Of(Player.Id) < 6 || Me.Transformed) { snapping = false; Hands.Snap(false); return false; }
            if (!snapping && (Fear > 0.4f || !Me.Ground || alive % 7 != 0)) return Using == null;
            if (Using != null) return false;
            snapping = true;
            Hands.Snap(true);
            return true;
        }
        private readonly List<Step> options = new List<Step>();
        private Legs from;
        private int tried, commitAt, slices;
        private float best, bestRisk;
        private Step pick;

        /// <summary>
        /// Starts weighing up what to do next. That takes a few ticks, like for anybody, so it judges from where it
        /// will be by then.
        /// </summary>
        private void Think(int ticks)
        {
            nextThink = alive + Level.ThinkEvery + Random.Range(-2, 3);
            if (tried >= options.Count) Stroll();
            slices = ticks;
            commitAt = alive + ticks;
            tried = 0;
            best = float.MinValue;
            options.Clear();
            roads = Roads.Of(View);
            foeBlock = !HasFoe ? -1 : Foe.Ground ? View.BlockIndex(Foe.BlockId) : View.NearestBlock(Ahead(0.3f), out _);
            prizeBlocks.Clear();
            foreach (Prize prize in Old.Prizes) prizeBlocks.Add(View.NearestBlock(prize.At, out _));
            from = Legs.From(View, Me);
            for (int t = Behind; t > 0 && !from.Dead; t--)
            {
                (int way, bool jump) = Hands.Did(t); // already on its way
                from.Step(View, way, jump && from.Ground, (Behind - t) / 60f);
            }
            bool ground = Behind > 0 ? from.Ground : Me.Ground;
            for (int t = 0; t < ticks && !from.Dead; t++)
            {
                int at = planAge + t;
                from.Step(View, ground ? at < plan.StopAt ? plan.Walk : 0 : Steering(at), ground && at == plan.JumpAt, (Behind + t) / 60f);
            }
            if (from.Ground)
            {
                options.Add(new Step { JumpAt = Never });
                for (int way = -1; way <= 1; way += 2)
                {
                    options.Add(new Step { Walk = way, StopAt = 12, JumpAt = Never });
                    options.Add(new Step { Walk = way, StopAt = 30, JumpAt = Never });
                    options.Add(new Step { Walk = way, StopAt = 70, JumpAt = Never });
                }
                for (int way = -1; way <= 1; way++)
                    for (int wait = 0; wait <= 36; wait += way == 0 ? 40 : 9)
                        for (int steer = -1; steer <= 1; steer++)
                            options.Add(new Step { Walk = way, StopAt = Never, JumpAt = wait, Steer = steer, TurnAt = Never });
            }
            else
            {
                for (int first = -1; first <= 1; first++)
                {
                    options.Add(new Step { JumpAt = Never, Steer = first, TurnAt = Never });
                    for (int turn = 10; turn <= 34; turn += 12)
                        for (int second = -1; second <= 1; second++)
                            if (second != first) options.Add(new Step { JumpAt = Never, Steer = first, TurnAt = turn, Steer2 = second });
                }
            }
        }

        private int Steering(int at)
        {
            int air = plan.JumpAt < 900 ? at - plan.JumpAt : at;
            return air < plan.TurnAt ? plan.Steer : plan.Steer2;
        }

        private void Weigh()
        {
            if (tried >= options.Count) return;
            int left = Mathf.Max(1, commitAt - alive), some = alive >= commitAt ? options.Count : (options.Count - tried + left - 1) / left;
            for (; some > 0 && tried < options.Count; some--, tried++)
            {
                Step step = options[tried];
                float score = Judge(from, step, out float risk);
                bool same = step.Walk == plan.Walk && step.Steer == plan.Steer && step.JumpAt < 900 == plan.JumpAt < 900;
                score += (same ? 0.05f : 0f) + Random.Range(-0.03f, 0.03f) * (2f - Level.Wisdom) - (Cheering ? 0f : Fidget(from.Ground ? step.Walk : step.Steer));
                if (Cheering && step.JumpAt < 20) score += 0.12f + 0.3f * Persona.Hops + Random.Range(-0.1f, 0.1f);
                if (from.Ground && step.Walk == 0 && step.JumpAt > 900) score -= 0.55f * Mathf.Clamp01((bored - Mathf.Lerp(110f, 60f, Persona.Roam)) / 80f);
                if (score <= best) continue;
                best = score; bestRisk = risk; pick = step;
            }
            if (tried < options.Count) return;
            plan = pick;
            planAge = 0;
            planRisk = bestRisk;
            Doomed = best < -2.5f;
        }

        /// <summary>It has won the round, and hops around for joy.</summary>
        internal bool Cheering => cheerAt > 0 && alive > cheerAt;
        private int cheerAt;

        private int held, heading, headingFor;
        private float restless, bored; // bored: ticks it has been standing around with nothing to do

        /// <summary>Fingers don't like to go back and forth. Next to real danger this hardly counts.</summary>
        private float Fidget(int way)
        {
            if (way == held) return 0f;
            if (way == -heading) return 0.03f + 0.1f * restless + 0.1f * Mathf.Clamp01(1f - headingFor / 30f);
            return held != 0 && headingFor < 12 ? 0.06f : 0f; // let go again right away
        }

        private void Feel()
        {
            restless *= 0.985f;
            bored = Me.Ground && Using == null && Me.Speed.sqrMagnitude < 9f ? bored + 1f : Mathf.Max(0f, bored - 4f);
            int way = Me.Transformed ? 0 : Hands.Way;
            headingFor++;
            if (way != 0 && way != heading)
            {
                if (way == -heading) restless++;
                heading = way;
                headingFor = 0;
            }
            else if (way != 0 && held == 0) headingFor = 0;
            held = way;
        }

        /// <summary>Every way it can think of ends in the water. Time for an emergency.</summary>
        internal bool Doomed { get; private set; }
        internal float Fear => planRisk;

        private float Judge(Legs legs, Step step, out float risk)
        {
            int horizon = Level.Foresight, airborne = 0;
            float safe = 1f, place = 0f, weight = 0f, close = 0f;
            bool jumped = !legs.Ground;
            int longest = horizon + (View.Space ? 160 : 60); // jumps take twice as long out there
            for (int t = 0; t < longest; t++)
            {
                if (t >= horizon && legs.Ground) break;
                int move = legs.Ground ? (jumped ? 0 : t < step.StopAt ? step.Walk : 0) : airborne < step.TurnAt ? step.Steer : step.Steer2;
                bool jump = legs.Ground && !jumped && t == step.JumpAt;
                if (jump) jumped = true;
                if (!legs.Ground) airborne++;
                legs.Step(View, move, jump, (t + Behind) / 60f);
                if (legs.Dead) { risk = 1f; return -4f + t * 0.004f; }
                // The longer the jump, the less a landing that only just works is worth.
                if (legs.Landed && close == 0f) close = Mathf.Clamp01((legs.Brushed - 0.45f) * 2f) * Mathf.Clamp01(airborne / 45f);
                if (t % 3 == 0 && t < 84)
                {
                    float r = RiskAt(legs.At, legs.Radius, t + Behind);
                    if (r > 0.01f) safe *= 1f - r * (1f - t / 120f);
                }
                if (t == 30 || t == horizon - 1) { float w = t == 30 ? 0.4f : 0.6f; place += Place(legs, t) * w; weight += w; }
            }
            risk = 1f - safe;
            float score = place / Mathf.Max(0.4f, weight) - risk * 2.2f;
            if (step.JumpAt < 900) score -= Mathf.Lerp(0.1f, 0.01f, Persona.Hops);
            if (!legs.Ground) score -= 0.3f;
            score -= Mathf.Min(1.5f, legs.Tight * 0.025f) + close * 0.6f;
            return score;
        }

        /// <summary>How much it would like to be here.</summary>
        private float Place(Legs legs, int ticks)
        {
            Vector2 at = legs.At;
            float value = 0f, high = at.y - View.Water;
            value -= 0.45f * Mathf.Clamp01(1f - high / 5f);
            value -= Mathf.Clamp01((Mathf.Abs(at.x) - 84f) / 14f);
            if (View.Sinking) value += Mathf.Clamp(high, 0f, 40f) * 0.012f;
            if (legs.Ground)
            {
                Block block = View.Blocks[legs.Block];
                Vector2 up = block.Normal(at, ticks / 60f);
                value += 0.12f * up.y;
                float edge = block.Around(legs.Radius);
                if (edge < 14f) value -= 0.1f;
                if (block.Boulder) value -= 0.08f;
                if (strolling && Me.Ground && block.Id == Me.BlockId) value -= Mathf.Min(0.2f, (at - spot).magnitude * 0.022f);
            }
            if (HasFoe)
            {
                Vector2 foe = Ahead(Mathf.Min(0.5f, ticks / 60f));
                float away = (at - foe).magnitude;
                bool clear = away < Want + Give + 6f && View.Clear(at, foe, 0.4f);
                // Out of sight the way there counts, not the distance through the wall.
                float off = clear ? Mathf.Abs(away - Want) - Give : Mathf.Max(roads.Way(View, at, legs.Ground ? legs.Block : -1, foe, foeBlock), away) - Want - Give * 0.5f;
                if (off > 0f) value -= Mathf.Min(off * 0.02f, 1.6f) * (0.35f + Eager);
                if (away < 5f && Want > 6f) value -= 0.18f * (1.3f - Persona.Bold);
                if (Sight != 0f && clear) value += Sight;
            }
            for (int i = 0; i < Old.Prizes.Count && i < prizeBlocks.Count; i++)
            {
                float away = roads.Way(View, at, legs.Ground ? legs.Block : -1, Old.Prizes[i].At, prizeBlocks[i]);
                if (away < 45f) value += Old.Prizes[i].Worth * (1f + 0.15f * Stones.Of(Player.Id)) * (1f - away / 45f);
            }
            return value;
        }

        /// <summary>Nobody stands still forever: now and then it picks a spot nearby and wanders over.</summary>
        private void Stroll()
        {
            bool there = strolling && (Me.At - spot).sqrMagnitude < 1.5f;
            if (alive < nextSpot && !there || !Me.Ground) return;
            // Walk a bit, stand a bit. Nervous ones hardly stand.
            strolling = !strolling && Random.value < 0.55f + 0.45f * Persona.Roam;
            nextSpot = alive + (strolling ? Random.Range(25, 70) : (int)(Random.Range(12, 75) * (1.35f - 0.7f * Persona.Roam)));
            if (!strolling) { if (Random.value < Persona.Hops * 0.2f) Hands.Jump(); return; }
            int index = View.BlockIndex(Me.BlockId);
            if (index < 0) return;
            Block block = View.Blocks[index];
            float radius = 0.76f * Me.Size;
            spot = block.PointAt(block.Along(Me.At, radius) + Random.Range(3f, 9f) * (Random.value < 0.5f ? -1f : 1f), radius);
            if (Random.value < Persona.Hops * 0.35f) Hands.Jump();
        }

        private void Follow()
        {
            int t = planAge++;
            // It has jumped by its own reckoning, only the eyes don't show it yet.
            bool off = Behind > 0 && plan.JumpAt < 900 && t > plan.JumpAt + 2 && t <= plan.JumpAt + Behind + 3;
            if (Me.Ground && !off)
            {
                if (t == plan.JumpAt || t > plan.JumpAt && t < plan.JumpAt + 2) Hands.Jump();
                Hands.Walk(t < plan.StopAt ? plan.Walk : 0, Me.Up, true);
                return;
            }
            Hands.Walk(Steering(t), Vector2.up, false);
        }
    }
}
