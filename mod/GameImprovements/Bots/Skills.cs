using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>The distance a weapon works at, and how much a bot likes to go and use it.</summary>
    internal struct Reach
    {
        internal float Near, Far, Hunger;
        internal bool NeedsSight;

        internal Reach(float near, float far, bool sight, float hunger) { Near = near; Far = far; NeedsSight = sight; Hunger = hunger; }
    }

    /// <summary>
    /// What a bot knows about every ability: when it's worth it, where to aim, how long to hold.
    /// The tricks come from watching people play and from the game's own numbers.
    /// </summary>
    internal static class Skills
    {
        internal static Reach Reach(string name)
        {
            switch (name)
            {
                case "Bow": case "Hawkeye's Bow": return new Reach(7f, 28f, true, 1f);
                case "Repulsor": return new Reach(6f, 15f, true, 1f);
                case "Shield": return new Reach(5f, 22f, true, 0.9f);
                case "Shrink ray": return new Reach(8f, 30f, true, 0.7f);
                case "Blink gun": return new Reach(10f, 35f, false, 0.5f);
                case "Grenade": return new Reach(9f, 24f, false, 0.9f);
                case "Web Shot": return new Reach(6f, 22f, false, 0.8f);
                case "Smoke": return new Reach(8f, 20f, false, 0.2f);
                case "Missile": return new Reach(18f, 45f, false, 0.9f);
                case "Beam": return new Reach(12f, 45f, true, 1f);
                case "Dash": return new Reach(5f, 10f, true, 0.8f);
                case "Batons": return new Reach(5f, 10.5f, true, 1f);
                case "Rock": return new Reach(2f, 9f, false, 0.7f);
                case "Meteor": return new Reach(0f, 5f, false, 0.9f);
                case "Roll": return new Reach(3f, 16f, false, 0.7f);
                case "Spike": return new Reach(4f, 12f, false, 0.5f);
                case "Throw": return new Reach(8f, 28f, true, 0.7f);
                case "Push": return new Reach(6f, 18f, false, 0.3f);
                case "Drill": return new Reach(6f, 18f, false, 1f);
                case "Black hole": return new Reach(8f, 18f, false, 0.8f);
                case "Mine": return new Reach(6f, 16f, false, 0.5f);
                case "Tesla coil": return new Reach(8f, 20f, false, 0.5f);
                case "Magnet gun": return new Reach(5f, 13f, true, 0.6f);
                case "Gust": return new Reach(4f, 11f, false, 0.5f);
                case "Mjolnir": return new Reach(8f, 24f, true, 1f);
                case "Hulk Smash": return new Reach(3f, 14f, false, 1f);
                case "Sling Ring": return new Reach(14f, 24f, true, 0.3f);
                case "Swap Shot": return new Reach(8f, 26f, true, 0.4f);
                case "Charged Card": return new Reach(8f, 24f, true, 0.8f);
                case "Rewind": return new Reach(4f, 20f, false, 0.1f);
                case "Decoy": return new Reach(5f, 18f, false, 0.5f);
                case "Sentry": return new Reach(8f, 22f, true, 0.8f);
                case "Ant Swarm": return new Reach(8f, 28f, false, 0.9f);
                case "Force Dome": return new Reach(2f, 10f, false, 0.5f);
                case "Payback": return new Reach(2f, 7f, false, 0.6f);
                case "Storm Cloud": return new Reach(6f, 18f, false, 0.9f);
                case "Sky Beam": return new Reach(5f, 21f, false, 0.5f);
                case "Phase": return new Reach(6f, 20f, false, 0.1f);
                case "Upside Down": return new Reach(2f, 9f, false, 0.7f);
                case "Rocket Rain": return new Reach(9f, 24f, false, 0.9f);
                case "Suit Up": return new Reach(4f, 16f, false, 0.5f);
                case "Rocket Boots": return new Reach(4f, 16f, false, 0.7f);
                case "Smart Missiles": return new Reach(8f, 28f, true, 0.9f);
                case "Rocket Fist": return new Reach(6f, 20f, true, 0.9f);
                case "Unibeam": return new Reach(8f, 36f, true, 0.9f);
                case "Wrist Laser": return new Reach(3f, 7f, true, 1f);
                case "Nano Blade": return new Reach(2f, 5.5f, true, 1f);
                case "Nano Wall": return new Reach(5f, 11f, true, 0.5f);
                case "Arc Reactor": return new Reach(5f, 14f, false, 0.4f);
                case "EMP": return new Reach(5f, 12f, false, 0.6f);
                case "Tank": return new Reach(6f, 22f, false, 1f);
                case "Sticky Charge": return new Reach(8f, 22f, false, 0.8f);
                case "Sniper": return new Reach(16f, 50f, true, 1f);
                case "Airstrike": return new Reach(12f, 30f, false, 0.8f);
                case "Shotgun": return new Reach(2f, 5f, true, 1f);
                case "Flamethrower": return new Reach(3f, 6.5f, true, 1f);
                case "Mortar": return new Reach(10f, 30f, false, 0.8f);
                case "Tripwire": return new Reach(8f, 18f, false, 0.5f);
                case "Supply Drop": return new Reach(14f, 28f, false, 0.2f);
                case "Flashbang": return new Reach(7f, 18f, false, 0.6f);
                default: return new Reach(12f, 24f, false, 0.05f);
            }
        }

        /// <summary>Goes through what is ready and picks the best, if anything is good enough right now.</summary>
        internal static Use? Choose(Brain me)
        {
            Use? best = null;
            float most = 0f;
            bool footing = me.Me.Ground || Landing(me, me.Me.At, me.Me.Speed * 0.5f);
            for (int slot = 0; slot < 3; slot++)
            {
                if (!me.CanUse(slot)) continue;
                var use = new Use(me, slot);
                use.Score = Think(me, use);
                Equip(me, use);
                if (use.Score < 0.85f && me.HasFoe && me.FoeAway < 30f && (me.Foe.Doing == "Phase" || me.Foe.Doing == "Payback" && me.Foe.DoingFor < 0.7f)) use.Score *= 0.3f; // nothing can hurt them now
                if ((me.Doomed && !me.Me.Ground || !footing) && use.Score < 0.85f) continue;
                if (use.Score > 0f && use.Score < 0.9f && !Stays(me, use.Name)) continue;
                if (!me.Me.Ground && use.Score < 0.85f)
                {
                    if (!Hangs(me)) continue;
                    System.Func<bool>? good = use.StillGood;
                    use.StillGood = () => (good == null || good()) && Hangs(me);
                }
                if (use.Name == "Gust" || use.Name == "Time stop" || use.Name == "Revival") use.StillGood ??= () => Stays(me, use.Name); // it has moved on a bit by the time the button goes down
                if (use.Name == "Duplicator" || use.Name == "Growth ray" || use.Name == "Smoke" || use.Name == "Engine" || use.Name == "Tesla coil") use.Score -= 0.1f * me.Used[slot];
                float needed = Mathf.Lerp(0.62f, 0.36f, me.Persona.Trigger) - Mathf.Min(0.3f, me.Waiting(slot) * 0.08f) - 0.07f * me.Opening;
                if (use.Score < needed || use.Score + Random.value * 0.12f <= most) continue;
                most = use.Score;
                best = use;
            }
            return best;
        }

        /// <summary>Over in a moment, also in the middle of a fall, and harmless for whoever uses them.</summary>
        private static readonly HashSet<string> Short = new HashSet<string> { "Bow", "Smoke", "Web Shot", "Repulsor", "Shrink ray", "Growth ray", "Duplicator", "Blink gun", "Push", "Swap Shot", "Charged Card", "Shield", "Rocket Fist", "Shotgun", "EMP", "Sticky Charge", "Airstrike", "Flashbang", "Tripwire", "Supply Drop", "Arc Reactor", "Nano Wall", "Suit Up", "Invisibility", "Storm Cloud", "Rocket Rain", "Sky Beam", "Sentry", "Ant Swarm", "Hawkeye's Bow" };
        private const float KickBack = 38f, KickUp = 12f, HopUp = 60f;

        /// <summary>What the parts from the Ability Workshop change about an ability: some are worth more than the ability itself for a moment.</summary>
        private static void Equip(Brain me, Use use)
        {
            Gear gear = Gear.Of(me, use.Name);
            if (!gear.Any) return;
            Body my = me.Me;
            bool lost = me.Doomed && !my.Ground, quick = Short.Contains(use.Name);

            // Off right away, no matter where it goes.
            void Now(float score, Vector2 way, float close)
            {
                use.Aim = () => me.Me.At + way * 12f;
                use.AimFirst = close < 1f; use.Close = close; use.HoldMin = 2; use.HoldMax = 5;
                use.LetGo = () => true; use.StillGood = null; use.Drive = null; use.Shot = null; use.Steady = false;
                use.Score = score;
            }

            if (lost && quick && use.Score < 0.97f)
            {
                if (gear.Has("Hop") && Landing(me, my.At, new Vector2(my.Speed.x, HopUp))) { Now(0.97f, Vector2.up, 4f); return; }
                if (gear.Has("Kick"))
                    for (int i = 0; i < 12; i++)
                    {
                        float angle = i * Mathf.PI / 6f;
                        var way = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)); // straight down first
                        if (!Landing(me, my.At, my.Speed + my.Push - way * KickBack + Vector2.up * KickUp)) continue;
                        Now(0.96f, way, 0.3f);
                        return;
                    }
                if (gear.Has("Float")) { Now(0.9f, Vector2.up, 4f); return; }
            }
            if (quick && gear.Has("Guard") && use.Score < 0.8f && me.Fear > 0.45f && Coming(me)) { Now(0.8f, me.HasFoe ? (me.Ahead(0f) - my.At).normalized : Vector2.up, 4f); return; }
            if (quick && gear.Has("Shock") && use.Score < 0.55f && me.HasFoe && me.FoeAway < 6.5f) { Now(0.55f, (me.Ahead(0f) - my.At).normalized, 1.2f); return; }
            if (use.Score <= 0f) return;

            if (gear.Has("Guard") || gear.Has("Ghost") || gear.Has("Tiny")) use.Score += 0.15f * me.Fear;
            if (gear.Has("Shock") && me.FoeAway < 9f) use.Score += 0.12f;
            if (gear.Has("Boom") && me.FoeAway < 6f) use.Score += 0.12f;
            if (gear.Has("Seeker")) { use.Close *= 1.5f; use.Score += 0.04f; }
            if (gear.Has("Combo")) for (int i = 0; i < 3; i++) if (i != use.Slot && !me.IsReady(i) && me.Has(i) != "") use.Score += 0.05f;
            // These send the slime flying, so there has to be somewhere to come down.
            if (lost || use.Score >= 0.95f) return;
            Vector2 speed = my.Ground ? Vector2.zero : my.Speed + my.Push;
            bool lands = true;
            if (gear.Has("Kick") && use.Aim != null) lands = Landing(me, my.At + my.Up * 0.1f, speed - (use.Aim() - my.At).normalized * KickBack + Vector2.up * KickUp);
            if (lands && gear.Has("Hop")) lands = Landing(me, my.At + my.Up * 0.1f, new Vector2(speed.x, HopUp));
            if (!lands) use.Score *= 0.3f;
        }

        /// <summary>
        /// Gust, Time stop and Revival let go of the ground and take all the speed away, so there has to be ground right below.
        /// A gust also blows a small platform away from under its own feet.
        /// </summary>
        private static bool Stays(Brain me, string name)
        {
            if (name != "Gust" && name != "Time stop" && name != "Revival") return true;
            Body my = me.Me;
            if (my.Ground && my.Up.y < 0.6f) return false; // hanging on the side: the gust pushes the platform away, and down it goes
            bool lands = false;
            for (int steer = -1; steer <= 1 && !lands; steer++)
            {
                Legs legs = Legs.Flying(my, my.At + (my.Ground ? my.Up * 0.05f : Vector2.zero), Vector2.zero);
                for (int t = 0; t < 110 && !legs.Dead && !legs.Ground; t++) legs.Step(me.View, steer, false, Mathf.Min(t, 40) / 60f);
                lands = legs.Ground;
            }
            if (!lands) return false;
            int index = name == "Gust" ? me.View.BlockIndex(my.BlockId) : -1;
            if (index < 0 || me.View.Blocks[index].Half.magnitude + me.View.Blocks[index].Round > 4.5f) return true;
            foreach (int way in new[] { -1, 1 })
            {
                Legs legs = Legs.Flying(my, my.At + my.Up * 2f, new Vector2(way * 8f, 0f));
                for (int t = 0; t < 110 && !legs.Dead && !(legs.Ground && legs.Block != index); t++) { if (legs.Ground) break; legs.Step(me.View, way, false, 0f); }
                if (legs.Ground && legs.Block != index) return true;
            }
            return false;
        }

        private static float Think(Brain me, Use use)
        {
            Body my = me.Me;
            float away = me.FoeAway;
            bool foe = me.HasFoe, sees = foe && away < 70f && me.Sees();
            bool lost = me.Doomed && !my.Ground;
            float calm = 1f - me.Fear;
            Vector2 Target() => me.Ahead(0.04f);

            switch (use.Name)
            {
                case "Bow":
                case "Hawkeye's Bow":
                {
                    if (!foe || away > 48f) return 0f;
                    bool close = away < 6.5f;
                    if (use.Name != "Bow" && away < 9f) return 0f; // those explode
                    float quick = Gear.Of(me, use.Name).Speed, speed = (close ? 32f : 72f) * quick, fall = Fall(1f);
                    if (!Lob(me, my.At, speed, fall, out Vector2 way, 0.6f)) return 0f;
                    use.Aim = () => my.At + (Lob(me, me.Me.At, speed, fall, out Vector2 now) ? now : way) * Mathf.Max(6f, me.FoeAway) + (me.Me.At - my.At);
                    use.HoldMin = close ? 5 : 20; use.HoldMax = close ? 40 : 150; use.Close = close ? 0.25f : 0.07f;
                    use.LetGo = () => (close || Drawn(me) >= 4) && me.Hands.Off(use.From, use.Goal) < use.Close;
                    if (!close && use.Name != "Bow") { use.Shot = () => 15f * quick * (Drawn(me) + 1f); use.ShotFall = fall; }
                    return (close ? 0.85f : 0.72f) * Range(away, 0f, 34f, 14f);
                }
                case "Repulsor":
                    if (!sees || away > 25f) return 0f;
                    use.Aim = Target; use.HoldMin = 31; use.HoldMax = 75; use.Close = 0.12f; // it takes half a second to charge
                    use.LetGo = () => me.Hands.Off(use.From, me.Ahead(0.04f)) < 0.14f && me.FoeAway < 25f;
                    use.Shot = () => 120f; use.ShotLasts = 0.2f;
                    return 0.75f * (away < 4f ? 0.5f : 1f);
                case "Shrink ray":
                    if (!sees || away > 50f) return 0f;
                    use.Aim = Target; use.HoldMin = 12; use.HoldMax = 60; use.Close = 0.05f;
                    return my.Size - me.Foe.Size > 0.66f ? 0.1f : me.Foe.Size < 0.8f ? 0.75f : 0.64f; // finish what you started
                case "Growth ray":
                    // A bigger platform under your own feet.
                    if (!my.Ground || calm < 0.8f || away < 12f) return 0f;
                    use.Aim = () => me.Me.At - me.Me.Up * 3f + new Vector2(me.Me.Up.y, -me.Me.Up.x) * 1.5f; use.HoldMin = 12; use.Close = 0.3f;
                    return 0.3f + me.Persona.Tricky * 0.15f;
                case "Duplicator":
                    if (!my.Ground || calm < 0.8f || away < 10f) return 0f;
                    use.Aim = () => me.Me.At - me.Me.Up * 3f + new Vector2(me.Me.Up.y, -me.Me.Up.x) * 1.5f; use.HoldMin = 14; use.Close = 0.3f;
                    return 0.26f + me.Persona.Tricky * 0.2f;
                case "Blink gun":
                {
                    if (!foe || away > 55f) return 0f;
                    // Take the ground away under an enemy, or remove the enemy itself.
                    int under = me.Foe.Ground ? me.View.BlockIndex(me.Foe.BlockId) : -1;
                    if (under >= 0 && me.Foe.BlockId != my.BlockId)
                    {
                        int id = me.Foe.BlockId;
                        Vector2 spot = me.View.Blocks[under].Middle;
                        if (!me.View.Clear(my.At, spot + (my.At - spot).normalized * me.View.Blocks[under].Reach)) return 0f;
                        use.Aim = () => { int i = me.View.BlockIndex(id); return i < 0 ? spot : me.View.Blocks[i].Middle; };
                        use.HoldMin = 12; use.Close = 0.12f;
                        return 0.62f;
                    }
                    if (!sees) return 0f;
                    use.Aim = Target; use.HoldMin = 12; use.Close = 0.06f;
                    return 0.35f;
                }
                case "Grenade":
                case "Smoke":
                case "Web Shot":
                {
                    if (!foe || away > 36f || use.Name == "Grenade" && (away < 9f || Meeting(me) < 9f)) return 0f;
                    bool web = use.Name == "Web Shot", smoke = use.Name == "Smoke";
                    float strong = web ? 1f : Mathf.Clamp01((away - 6f) / 20f);
                    float quick = Gear.Of(me, use.Name).Speed, speed = quick * (web ? 52f : Mathf.Lerp(18f, smoke ? 50f : 52f, strong)), fall = Fall(1f);
                    if (!Lob(me, my.At + Vector2.up * 0.7f, speed, fall, out Vector2 way, 0.6f)) return 0f;
                    use.Aim = () => me.Me.At + (Lob(me, me.Me.At + Vector2.up * 0.7f, speed, fall, out Vector2 now, 0.6f) ? now : way) * 12f;
                    use.HoldMin = web ? 8 : Mathf.Max(8, (int)(strong * 40f)); use.HoldMax = use.HoldMin + 14; use.Close = 0.12f;
                    if (use.Name == "Grenade") { use.Shot = () => quick * Mathf.Lerp(18f, 52f, use.Time / 40f); use.ShotFall = fall; use.ShotLasts = 2.6f; use.ShotBounces = true; }
                    return smoke ? 0.34f + 0.15f * me.Persona.Tricky : web ? 0.6f : 0.68f;
                }
                case "Missile":
                    if (!foe || away < 13f || calm < 0.75f || !my.Ground && lost || !Launches(me)) return 0f;
                    use.Aim = () => Fly(me, use.From);
                    use.HoldMin = 40; use.HoldMax = 230;
                    use.LetGo = () => (me.Ahead(0.1f) - use.From).magnitude < 14f && me.Hands.Off(use.From, me.Ahead(0.1f)) < 0.15f && use.Time > 70 || me.Fear > 0.6f;
                    return my.Ground ? 0.62f : 0.3f;
                case "Beam":
                    if (!foe || away < 5f || away > 90f || !me.View.Clear(my.At, me.Ahead(0.3f), 0.8f)) return 0f;
                    use.Aim = () => me.Ahead(0.15f); use.AimFirst = true; use.Close = 0.12f; use.HoldMin = 60; use.HoldMax = 240;
                    use.LetGo = () => use.Time > 95 && (Guess.ToLine(me.Ahead(0f), me.Me.At, me.Hands.Mouse) > 7f || !me.HasFoe) || me.Fear > 0.75f;
                    return my.Ground ? 0.7f : 0.5f;
                case "Dash":
                case "Batons":
                {
                    float reach = use.Name == "Dash" ? 12.6f : 14f;
                    if (lost)
                    {
                        if (!Refuge(me, reach, out Vector2 safe)) return 0f;
                        use.Aim = () => safe; use.AimFirst = true; use.Close = 0.35f;
                        return 1f;
                    }
                    if (sees && away < reach && away > 1.5f)
                    {
                        Vector2 end = my.At + (me.Ahead(0f) - my.At).normalized * reach;
                        if (!Landing(me, end, (end - my.At).normalized * 19f) || Crosses(me, my.At, end)) return 0f;
                        use.Aim = () => me.Ahead(0.03f); use.AimFirst = true; use.Close = 0.12f;
                        use.StillGood = () => me.FoeAway < reach + 1f;
                        return 0.82f;
                    }
                    if (me.Fear < 0.5f) return 0f;
                    if (!Refuge(me, reach, out Vector2 away2)) return 0f;
                    use.Aim = () => away2; use.AimFirst = true; use.Close = 0.4f;
                    return 0.5f + 0.4f * me.Fear;
                }
                case "Rock":
                {
                    use.Steady = true; use.StillGood = () => !me.Hands.Jumping && Rolls(me, out _);
                    if (me.Hands.Jumping) return 0f;
                    use.HoldMin = 2; use.HoldMax = 4; use.LetGo = () => true;
                    if (me.Fear > 0.55f && Rolls(me, out _)) return 0.55f + 0.35f * me.Fear;
                    if (!foe || away > 22f || !Rolls(me, out float near)) return 0f;
                    return near < 2.6f ? 0.85f : near < 5f ? 0.45f : 0f;
                }
                case "Shield":
                    if (!sees || away > 32f) return 0f;
                    use.Aim = () => me.Ahead(away / 50f); use.HoldMin = 8; use.HoldMax = 50; use.Close = 0.08f;
                    return 0.72f;
                case "Meteor":
                {
                    if (!foe) return 0f;
                    Vector2 at = me.Ahead(0.15f);
                    bool floor = me.View.Free(my.At, Vector2.down, 60f, 0.6f, -1) < 58f;
                    if (!my.Ground)
                    {
                        if (!floor || my.At.y - at.y < 2f) return 0f;
                        use.HoldMin = 3; use.HoldMax = 40;
                        use.LetGo = () => Mathf.Abs(me.Ahead(0f).x - me.Me.At.x) < 1.6f || use.Time > 26;
                        float side = Mathf.Abs(at.x + me.Foe.Speed.x * 0.1f - my.At.x);
                        return side < 1.8f && me.View.Clear(my.At, at) ? 0.95f : 0f;
                    }
                    if (my.Up.y < 0.8f || away > 13f || me.Foe.BlockId != my.BlockId || !me.Foe.Ground) return 0f;
                    use.HoldMin = 42; use.HoldMax = 50; use.LetGo = () => true; // held long enough, it throws everybody off
                    return 0.42f + 0.2f * me.Persona.Tricky;
                }
                case "Roll":
                {
                    if (!my.Ground || !foe || !me.Foe.Ground || me.Foe.BlockId != my.BlockId) return 0f;
                    int index = me.View.BlockIndex(my.BlockId);
                    if (index < 0) return 0f;
                    Block block = me.View.Blocks[index];
                    float around = block.Around(0.76f), gap = Mathf.Repeat(block.Along(me.Foe.At, 0.76f) - block.Along(my.At, 0.76f), around);
                    bool clockwise = gap < around * 0.5f;
                    if (my.Slime.isFacingRight() != clockwise) return 0f;
                    use.HoldMin = 63; use.HoldMax = 80; use.LetGo = () => true;
                    return 0.62f;
                }
                case "Spike":
                {
                    if (!my.Ground || !foe) return 0f;
                    int index = me.View.BlockIndex(my.BlockId);
                    if (index < 0) return 0f;
                    Vector2 inward = -my.Up;
                    float deep = 1f;
                    while (deep < 60f && me.View.Blocks[index].Distance(my.At + inward * deep) < 0.2f) deep += 0.5f;
                    Vector2 tip = my.At + inward * (deep + 2.5f);
                    use.HoldMin = 2; use.HoldMax = 4; use.LetGo = () => true;
                    float gap = (me.Ahead(0.25f) - tip).magnitude;
                    return gap < 3.6f ? 0.9f : gap < 8f ? 0.25f : 0f;
                }
                case "Throw":
                    if (!foe || away < 6f || away > 45f || calm < 0.6f) return 0f;
                    use.Aim = () => me.Ahead((me.Ahead(0f) - use.From).magnitude / 60f); use.HoldMin = 45; use.HoldMax = 150; use.Close = 0.1f;
                    use.LetGo = () => me.Hands.Off(use.From, me.Ahead(0.2f)) < 0.14f && me.View.Clear(use.From, me.Ahead(0.2f), 1.2f) || me.Fear > 0.7f;
                    return sees ? 0.6f : 0.3f;
                case "Push":
                {
                    if (!my.Ground) return 0f;
                    int index = me.View.BlockIndex(my.BlockId);
                    if (index < 0 || me.View.Blocks[index].Boulder) return 0f;
                    Block block = me.View.Blocks[index];
                    bool squash = foe && me.Foe.BlockId != my.BlockId && (me.Ahead(0f) - block.Middle).magnitude < block.Reach + 14f;
                    if (!squash && !me.View.Sinking || me.Squeeze() < 5f) return 0f;
                    use.HoldMin = 4; use.HoldMax = 110; use.LetGo = () => me.Fear > 0.6f || me.Squeeze() < 2.4f;
                    use.Drive = t =>
                    {
                        int i = me.View.BlockIndex(me.Me.BlockId);
                        Vector2 way = i < 0 || me.View.Sinking || !squash ? Vector2.up : me.Ahead(0.2f) - me.View.Blocks[i].Middle;
                        me.Hands.Press(way.normalized);
                    };
                    return squash ? 0.5f : 0.55f;
                }
                case "Engine":
                    if (!my.Ground || !foe || calm < 0.7f) return 0f;
                    use.HoldMin = 2; use.HoldMax = 5; use.LetGo = () => true;
                    return me.Foe.BlockId == my.BlockId ? 0.45f : 0.2f + me.Persona.Tricky * 0.2f;
                case "Platform":
                    if (!lost && !(calm > 0.9f && me.Persona.Tricky > 0.7f && away > 14f && !my.Ground)) return 0f;
                    use.Aim = () => use.From + new Vector2(6f, 0.4f); use.HoldMin = 35; use.HoldMax = 70; use.LetGo = () => use.Time > 45;
                    return lost ? 1f : 0.45f;
                case "Teleport":
                {
                    TeleportIndicator? portal = Portal(me.Player.Id);
                    use.HoldMin = 1; use.HoldMax = 3; use.LetGo = () => true;
                    if (portal == null) return my.Ground && calm > 0.8f && my.Up.y > 0.6f && my.At.y > me.View.Water + 7f ? 0.55f : 0f;
                    Vector2 there = portal.transform.position;
                    bool kept = me.View.NearestBlock(there, out float room) >= 0 && room < 5f && there.y > me.View.Water + 3f;
                    if (!kept) return lost ? 0.86f : 0f;
                    return lost ? 1f : me.Fear > 0.6f && (there - my.At).magnitude > 8f ? 0.8f : 0f;
                }
                case "Grappling hook":
                {
                    if (my.Slime.body.ropeBody != null) return 0f;
                    if (lost || !my.Ground && me.Persona.Tricky > 0.6f && away > 20f)
                    {
                        if (!Refuge(me, 55f, out Vector2 hold)) return 0f;
                        use.Aim = () => hold; use.AimFirst = true; use.Close = 0.2f; use.Drive = t => { };
                        return lost ? 1f : 0.42f;
                    }
                    if (!sees || away > 40f || away < 8f || !my.Ground) return 0f;
                    use.Aim = () => me.Ahead(away / 100f); use.AimFirst = true; use.Close = 0.07f; use.Drive = t => { };
                    return 0.3f + 0.15f * me.Persona.Tricky;
                }
                case "Black hole":
                {
                    if (!foe || away < 6f || away > 24f || calm < 0.6f) return 0f;
                    bool right = me.Ahead(0f).x > my.At.x;
                    if (my.Slime.isFacingRight() != right) return 0f;
                    use.HoldMin = 3; use.HoldMax = 6; use.LetGo = () => true;
                    return 0.62f;
                }
                case "Time stop":
                    if (!my.Ground || calm < 0.9f || foe && (away < 26f || sees && away < 45f)) return 0f;
                    use.HoldMin = 560; use.HoldMax = 580; use.LetGo = () => true;
                    use.Drive = t => { if (me.Fear > 0.6f || me.FoeAway < 9f) use.HoldMin = 0; };
                    return 0.5f + 0.15f * me.Persona.Patient;
                case "Invisibility":
                    use.HoldMin = 1; use.HoldMax = 3;
                    return foe ? 0.55f : 0f;
                case "Revival":
                    if (!my.Ground || calm < 0.85f || away < 7f || my.At.y < me.View.Water + 4f) return 0f;
                    use.HoldMin = 2; use.HoldMax = 5; use.LetGo = () => true;
                    return 0.85f;
                case "Tesla coil":
                    if (!my.Ground || calm < 0.6f || !foe || away > 45f) return 0f;
                    use.HoldMin = 2; use.HoldMax = 5; use.LetGo = () => true;
                    return 0.42f + (me.Foe.BlockId == my.BlockId ? 0.15f : 0f);
                case "Mine":
                    if (!foe || away > 26f || calm < 0.5f) return 0f;
                    use.HoldMin = 12; use.HoldMax = 20; use.LetGo = () => true;
                    use.Drive = t => { if (t < 1000) me.Hands.Press(new Vector2(Mathf.Sign(me.Ahead(0f).x - me.Me.At.x), 0f)); };
                    return away < 7f ? 0f : 0.52f;
                case "Magnet gun":
                {
                    Threat? grab = Grab(me);
                    if (grab == null && !(sees && away < 13f)) return 0f;
                    Vector2 at = grab?.At ?? me.Ahead(0.05f);
                    int id = grab?.Id ?? 0;
                    use.Aim = () => use.Time < 45 && grab != null ? Follow(me, id, at) : me.Ahead(0.1f);
                    use.HoldMin = 50; use.HoldMax = 110; use.Close = 0.12f;
                    return grab != null ? 0.7f : 0.5f;
                }
                case "Gust":
                {
                    use.HoldMin = 1; use.HoldMax = 3; use.LetGo = () => true;
                    if (me.Fear > 0.5f && Coming(me)) return 0.75f;
                    if (!foe || away > 12f) return 0f;
                    Vector2 thrown = me.Ahead(0f) + (me.Ahead(0f) - my.At).normalized * 14f;
                    bool over = me.View.Free(thrown, Vector2.down, 60f) > 55f || thrown.y < me.View.Water;
                    return over ? 0.68f : 0.4f;
                }
                case "Drill":
                    if (!foe || away > 30f && !lost) return 0f;
                    if (lost)
                    {
                        if (!Refuge(me, 24f, out Vector2 into)) return 0f;
                        use.Aim = () => into; use.HoldMin = 20; use.HoldMax = 90; use.LetGo = () => use.Time > 25 && me.View.NearestBlock(me.Me.At, out float deep) >= 0 && deep < -0.4f;
                        return 0.95f;
                    }
                    use.Aim = () => Dive(me);
                    use.HoldMin = 24; use.HoldMax = 160;
                    use.LetGo = () =>
                    {
                        me.View.NearestBlock(me.Me.At, out float deep);
                        bool inside = deep < -0.5f, low = me.Me.At.y < me.View.Water + 6f && me.Me.Speed.y < 0f;
                        return use.Time > 70 && inside && me.FoeAway > 7f || low && inside || use.Time > 130 && inside;
                    };
                    return Mathf.Lerp(0.78f, 0.5f, away / 30f);
                case "Mjolnir":
                    if (!sees || away > 28f) return 0f;
                    use.Aim = Target; use.HoldMin = 45; use.HoldMax = 150; use.Close = 0.16f;
                    use.LetGo = () => me.Hands.Off(use.From, me.Ahead(0.04f)) < 0.2f && me.Sees();
                    return 0.7f;
                case "Hulk Smash":
                    if (!foe || away > 32f || !my.Ground) return 0f;
                    use.HoldMin = 2; use.HoldMax = 5; use.LetGo = () => true; use.Walks = true;
                    return 0.72f;
                case "Sling Ring":
                    if (!sees || away < 12f || away > 27f) return 0f;
                    use.Aim = Target; use.HoldMin = 12; use.Close = 0.12f;
                    return 0.25f + 0.25f * me.Persona.Tricky;
                case "Swap Shot":
                {
                    if (!foe || away > 34f) return 0f;
                    float speed = 52f * Gear.Of(me, use.Name).Speed, fall = Fall(0.35f);
                    if (!Lob(me, my.At, speed, fall, out Vector2 way)) return 0f;
                    use.Aim = () => me.Me.At + (Lob(me, me.Me.At, speed, fall, out Vector2 now) ? now : way) * 12f;
                    use.HoldMin = 5; use.HoldMax = lost ? 14 : 40; use.Close = 0.09f;
                    if (lost) return 1f; // let them fall instead
                    // Above the water, or with something nasty on the way: a good moment to be somebody else.
                    bool bad = !my.Ground && me.View.Free(my.At, Vector2.down, 60f) > 55f, theirs = !me.Foe.Ground && me.View.Free(me.Foe.At, Vector2.down, 60f) > 55f;
                    if (theirs) return 0f;
                    return bad ? 0.8f : me.Fear > 0.6f ? 0.72f : 0.12f + 0.2f * me.Persona.Tricky;
                }
                case "Charged Card":
                {
                    if (!foe || away > 34f || away < 3f || lost) return 0f;
                    float speed = 56f * Gear.Of(me, use.Name).Speed, fall = Fall(0.2f);
                    if (!Lob(me, my.At, speed, fall, out Vector2 way)) return 0f;
                    use.Aim = () => me.Me.At + (Lob(me, me.Me.At, speed, fall, out Vector2 now) ? now : way) * 12f;
                    // The longer the better, but nobody stands still for that long with somebody close.
                    bool falling = !me.Foe.Ground && me.View.Free(me.Foe.At, Vector2.down, 60f) > 55f;
                    use.HoldMin = falling ? 12 : (int)Mathf.Lerp(26f, 84f, (away - 4f) / 12f * calm); use.HoldMax = use.HoldMin + 34; use.Close = 0.1f;
                    use.Shot = () => speed; use.ShotFall = fall; use.ShotLasts = 1f;
                    return falling ? 0.82f : 0.7f * (away < 5f ? 0.7f : 1f);
                }
                case "Rewind":
                    use.HoldMin = 1; use.HoldMax = 4; use.LetGo = () => true;
                    if (lost) return 1f;
                    if (me.Fear > 0.75f) return 0.6f;
                    // What was used just now is ready again afterwards, so that's a second shot for free.
                    if (foe && calm > 0.4f && me.JustUsed(0.35f, 2f)) return 0.66f;
                    return foe && away < 4.5f && my.Ground ? 0.45f : 0f;
                case "Decoy":
                    if (!foe || away > 32f || !my.Ground) return 0f;
                    use.Aim = Target; use.HoldMin = 2; use.HoldMax = 12; use.Close = 0.6f;
                    return 0.52f + 0.2f * me.Fear;
                case "Sentry":
                {
                    if (!foe || away > 30f || away < 5f || !my.Ground || calm < 0.5f) return 0f;
                    // Between us, on something it can stand on.
                    use.Aim = () => Vector2.Lerp(me.Me.At, me.Ahead(0f), 0.5f) + Vector2.up * 2f; use.HoldMin = 5; use.HoldMax = 30; use.Close = 0.25f;
                    return sees ? 0.68f : 0.42f;
                }
                case "Ant Swarm":
                    if (!foe || away > 34f || away < 3f) return 0f;
                    use.Aim = Target; use.HoldMin = 8; use.HoldMax = 30; use.Close = 0.4f;
                    return sees ? 0.72f : 0.45f;
                case "Force Dome":
                    use.HoldMin = 1; use.HoldMax = 3; use.LetGo = () => true;
                    if (me.Fear > 0.35f && Coming(me)) return 0.88f;
                    return foe && away < 8f && my.Ground && !me.Foe.Transformed ? 0.55f : 0f; // to burst it in their face
                case "Payback":
                    use.HoldMin = 1; use.HoldMax = 3; use.LetGo = () => true;
                    if (me.Fear > 0.6f && !lost) return 0.92f;
                    return foe && away < 7f && me.Foe.Transformed && me.Foe.Doing != "Payback" && me.Foe.Doing != "Phase" ? 0.7f : 0f;
                case "Storm Cloud":
                {
                    if (!foe || away > 30f || calm < 0.4f) return 0f;
                    // It flies 14 far, then goes after them slowly. So send it to a place above them.
                    Vector2 to = me.Ahead(1.1f);
                    float side = Mathf.Sign(to.x - my.At.x), over = to.x - my.At.x;
                    if (Mathf.Abs(over) > 16.5f) return 0f;
                    over = Mathf.Clamp(over, -13.6f, 13.6f);
                    Vector2 way = new Vector2(over, Mathf.Sqrt(Mathf.Max(4f, 196f - over * over)));
                    if (way.x * side < 0f) way.x = side * 0.3f;
                    float free = me.View.Free(my.At + way.normalized * 1.5f, way.normalized, 14f, 0.4f);
                    if (free < 6f) return 0f;
                    Vector2 cloud = my.At + way.normalized * Mathf.Min(14f, free);
                    if (cloud.y < to.y + 1f || !me.View.Clear(cloud, new Vector2(cloud.x, to.y + 0.8f), 0.3f)) return 0f;
                    use.Aim = () => me.Me.At + way; use.HoldMin = 7; use.HoldMax = 30; use.Close = 0.08f;
                    return 0.7f;
                }
                case "Sky Beam":
                {
                    if (lost) { use.Aim = () => use.From + Vector2.up * 20f; use.HoldMin = 8; use.HoldMax = 14; use.Close = 0.3f; return Refuge(me, 60f, out _) ? 0.88f : 0f; }
                    if (!foe || Mathf.Abs(me.Ahead(0.7f).x - my.At.x) > 21f || !sees) return 0f;
                    use.Aim = () => me.Ahead(0.6f); use.HoldMin = 7; use.HoldMax = 30; use.Close = 0.12f;
                    bool open = me.View.Free(me.Foe.At + Vector2.up * 1.5f, Vector2.up, 30f, 0.5f) > 20f;
                    return away < 4f ? 0.1f : open ? 0.55f : 0.35f;
                }
                case "Phase":
                {
                    if (!lost && me.Fear < 0.7f)
                    {
                        // Up through the floor under somebody's feet, to throw them into the air.
                        if (!foe || away > 16f || !me.Foe.Ground || !my.Ground || calm < 0.6f) return 0f;
                        use.Aim = () => me.Ahead(0.1f); use.HoldMin = 8; use.HoldMax = 60;
                        use.LetGo = () => (use.From - me.Ahead(0f)).magnitude < 2.6f;
                        return 0.3f + 0.3f * me.Persona.Tricky;
                    }
                    if (!Refuge(me, 24f, out Vector2 ghost, through: true)) return lost ? 0f : 0.3f;
                    use.Aim = () => ghost; use.HoldMin = 8; use.HoldMax = 64;
                    use.LetGo = () => (use.From - ghost).magnitude < 1.6f;
                    return lost ? 0.97f : 0.86f;
                }
                case "Upside Down":
                    if (!foe || away > 10.5f || !me.Foe.Ground || me.Foe.Up.y < 0.5f) return 0f;
                    use.HoldMin = 1; use.HoldMax = 3; use.LetGo = () => true;
                    return me.View.Free(me.Foe.At + Vector2.up * 1.5f, Vector2.up, 30f, 0.5f) > 20f ? 0.66f : 0.5f;
                case "Rocket Rain":
                {
                    if (!foe || away < 6.5f || calm < 0.4f) return 0f;
                    Vector2 to = me.Ahead(1f);
                    if (Mathf.Abs(to.x - my.At.x) > 23f || Mathf.Abs(to.x - my.At.x) < 6.4f) return 0f;
                    if (me.View.Free(to + Vector2.up * 1.5f, Vector2.up, 40f, 0.3f) < 36f - to.y) return 0.1f; // a roof
                    use.Aim = () => new Vector2(me.Ahead(1f).x, Mathf.Max(me.Ahead(1f).y, me.Me.At.y)); use.HoldMin = 7; use.HoldMax = 60; use.Close = 0.1f;
                    // Held for longer the rockets fall closer together: good against somebody who isn't going anywhere.
                    if (calm > 0.7f && (me.Foe.Transformed || me.Foe.Speed.sqrMagnitude < 16f || me.Persona.Tricky > 0.6f)) use.HoldMin = 44;
                    return sees ? 0.7f : 0.45f;
                }
                // ---- Stark
                case "Suit Up":
                    use.HoldMin = 1; use.HoldMax = 3; use.LetGo = () => true;
                    if (lost || !foe) return 0f;
                    if (me.Fear > 0.35f && Coming(me)) return 0.88f;
                    return away < 26f && away > 5f ? 0.6f : 0f;
                case "Rocket Boots":
                {
                    use.HoldMin = 1; use.HoldMax = 3; use.LetGo = () => true;
                    bool safe = Refuge(me, 45f, out Vector2 home, through: false);
                    if (lost && !safe) return 0f;
                    bool chase = !lost && me.Fear < 0.6f;
                    if (chase && (!foe || away > 17f || me.Foe.Doing == "Payback" || !me.View.Clear(my.At + Vector2.up * 2f, me.Ahead(0f) + Vector2.up * 3f, 0.5f))) return 0f;
                    use.Drive = t =>
                    {
                        if (t < 1000) return;
                        t -= 1000;
                        // The flame hangs below the boots, so the place to be is right above their head. The last bit of fuel is for the way home.
                        bool hunting = chase && me.HasFoe && t < 58;
                        if (!hunting && t % 12 == 0 && Refuge(me, 45f, out Vector2 near)) home = near;
                        Vector2 to = (hunting ? me.Ahead(0.1f) + Vector2.up * 2.9f : home + Vector2.up * (t < 70 ? 3f : 0f)) - me.Me.At;
                        me.Hands.Press(to.sqrMagnitude < 0.3f ? Vector2.zero : to.normalized);
                    };
                    return lost ? 0.98f : chase ? 0.68f : 0.45f + 0.4f * me.Fear;
                }
                case "Smart Missiles":
                    if (!sees || away > 32f || calm < 0.35f) return 0f;
                    use.Aim = Target; use.HoldMin = 58; use.HoldMax = 90; use.Close = 0.3f;
                    return 0.74f * (away < 5f ? 0.6f : 1f);
                case "Rocket Fist":
                {
                    if (!sees || away > 25f) return 0f;
                    float quick = Gear.Of(me, use.Name).Speed;
                    use.Aim = () => me.Ahead(me.FoeAway / (48f * quick)); use.HoldMin = 7; use.HoldMax = 40; use.Close = 0.09f;
                    Vector2 thrown = me.Ahead(0f) + (me.Ahead(0f) - my.At).normalized * 23f;
                    return me.View.Free(thrown, Vector2.down, 60f) > 55f || thrown.y < me.View.Water ? 0.8f : 0.6f;
                }
                case "Unibeam":
                    if (!sees || away > 42f || calm < 0.35f || !my.Ground) return 0f;
                    use.Aim = () => me.Ahead(0.08f); use.HoldMin = 53; use.HoldMax = 120; use.Close = 0.12f;
                    use.LetGo = () => me.Hands.Off(use.From, me.Ahead(0.05f)) < 0.13f && me.Sees();
                    return 0.72f * (away < 5f ? 0.6f : 1f);
                case "Wrist Laser":
                    if (!foe || away > 8f || !me.View.Clear(my.At, me.Ahead(0.1f), 0.2f)) return 0f;
                    use.Aim = Target; use.HoldMin = 7; use.HoldMax = 14; use.Close = 0.5f;
                    return 0.84f;
                case "Nano Blade":
                {
                    use.HoldMin = 2; use.HoldMax = 3; use.LetGo = () => true; use.AimFirst = true; use.Close = 0.3f;
                    use.Drive = t => { if (t > 1000) me.Hands.Ability(use.Slot, me.HasFoe && me.FoeAway < 8f && (t - 1000) % 9 > 4); };
                    if (me.Fear > 0.45f && Shots(me) is { } shot) { use.Aim = () => Follow(me, shot.Id, shot.At); return 0.88f; }
                    if (!foe || away > 6.6f || !me.View.Clear(my.At, me.Ahead(0.05f), 0.2f)) return 0f;
                    use.Aim = Target;
                    return Landing(me, my.At + (me.Ahead(0f) - my.At).normalized * 3f, (me.Ahead(0f) - my.At).normalized * 18f) ? 0.86f : 0f;
                }
                case "Nano Wall":
                    use.HoldMin = 5; use.HoldMax = 14; use.Close = 0.4f;
                    if (me.Fear > 0.4f && Shots(me) is { } coming) { use.Aim = () => Follow(me, coming.Id, coming.At); use.HoldMin = 2; return 0.84f; }
                    if (!sees || away > 13f || away < 4f || !my.Ground) return 0f;
                    use.Aim = Target;
                    return 0.55f;
                case "Arc Reactor":
                {
                    if (!my.Ground || my.Up.y < 0.6f || calm < 0.6f || !foe || away < 6f || away > 45f) return 0f;
                    float side = Mathf.Sign(me.Ahead(0f).x - my.At.x);
                    use.Aim = () => me.Me.At + new Vector2(side * 5f, away < 16f ? 1.5f : -4f); use.HoldMin = 4; use.HoldMax = 20; use.Close = 0.3f;
                    return 0.56f;
                }
                case "EMP":
                    use.HoldMin = 20; use.HoldMax = 26; use.LetGo = () => true;
                    if (!foe || away > 13f || lost) return 0f;
                    return me.Foe.Transformed && me.Foe.Doing != "Phase" ? 0.86f : 0.5f;

                // ---- Military
                case "Tank":
                {
                    if (!foe || away > 34f || !my.Ground) return 0f;
                    use.HoldMin = 2; use.HoldMax = 5; use.LetGo = () => true; use.Walks = true;
                    float speed = 46f * Gear.Of(me, use.Name).Speed, fall = Fall(0.7f);
                    bool can = false;
                    use.Aim = () =>
                    {
                        can = Lob(me, me.Me.At + me.Me.Up * 0.75f, speed, fall, out Vector2 way);
                        return can ? me.Me.At + way * 12f : me.Ahead(0f);
                    };
                    use.Drive = t => { if (t > 1000) me.Hands.Ability(use.Slot, t > 1022 && (t > 1270 || can && me.FoeAway > 6.5f && me.Hands.Off(use.From, use.Goal) < 0.09f) && t % 6 > 2); };
                    return 0.72f;
                }
                case "Sticky Charge":
                case "Airstrike":
                case "Flashbang":
                {
                    bool flash = use.Name == "Flashbang", raid = use.Name == "Airstrike";
                    if (!foe || lost || away > (raid ? 38f : flash ? 26f : 34f) || away < (raid ? 9f : flash ? 5f : 6.5f)) return 0f;
                    if (raid && me.View.Free(me.Ahead(0f) + Vector2.up * 1.5f, Vector2.up, 40f, 0.3f) < 36f - me.Ahead(0f).y) return 0f; // a roof
                    float speed = (raid ? 34f : flash ? 36f : 38f) * Gear.Of(me, use.Name).Speed, fall = Fall(raid ? 0.9f : flash ? 1f : 0.8f);
                    if (!Lob(me, my.At, speed, fall, out Vector2 way)) return 0f;
                    use.Aim = () => me.Me.At + (Lob(me, me.Me.At, speed, fall, out Vector2 now) ? now : way) * 12f;
                    use.HoldMin = 4; use.HoldMax = 34; use.Close = 0.1f;
                    return raid ? 0.7f : flash ? 0.56f + (me.Foe.Transformed ? 0.15f : 0f) : 0.68f;
                }
                case "Sniper":
                    if (!sees || away > 85f || calm < 0.45f) return 0f;
                    use.Aim = () => me.Ahead(0.05f); use.HoldMin = 56; use.HoldMax = 150; use.Close = 0.045f;
                    use.LetGo = () => me.Sees() && me.Hands.Off(use.From, me.Ahead(0.03f)) < Mathf.Min(0.07f, 0.9f / Mathf.Max(8f, me.FoeAway));
                    return 0.74f * (away < 7f ? 0.5f : 1f);
                case "Shotgun":
                {
                    if (lost)
                    {
                        // The kick is strong enough to get back up.
                        for (int i = 0; i < 12; i++)
                        {
                            var down = new Vector2(Mathf.Sin(i * Mathf.PI / 6f), -Mathf.Cos(i * Mathf.PI / 6f));
                            if (!Landing(me, my.At, (my.Speed + my.Push) * 0.4f - down * 27f)) continue;
                            use.Aim = () => use.From + down * 12f; use.HoldMin = 5; use.HoldMax = 12; use.Close = 0.3f;
                            return 0.93f;
                        }
                        return 0f;
                    }
                    if (!sees || away > 11f) return 0f;
                    use.Aim = Target; use.HoldMin = 5; use.HoldMax = 24; use.Close = 0.2f;
                    if (away < 6.2f) return 0.86f;
                    Vector2 thrown = me.Ahead(0f) + (me.Ahead(0f) - my.At).normalized * 12f;
                    return me.View.Free(thrown, Vector2.down, 60f) > 55f ? 0.66f : 0.2f;
                }
                case "Flamethrower":
                    if (!sees || away > 9.5f) return 0f;
                    use.Aim = () => me.Ahead(0.06f); use.HoldMin = 24; use.HoldMax = 90; use.Close = 3.2f;
                    use.LetGo = () => me.FoeAway > 12f || me.Me.Ground && Fires(me);
                    return away < 7.5f ? 0.82f : 0.45f;
                case "Mortar":
                {
                    if (!foe || calm < 0.4f || lost) return 0f;
                    const float near = 5f, far = 34f, hold = 1.1f, gone = 1.45f;
                    float quick = Gear.Of(me, use.Name).Speed;
                    float Off() => Mathf.Abs(me.Ahead(gone / quick).x - me.Me.At.x);
                    if (Off() < near + 1.5f || Off() > far - 2f || me.View.Free(me.Ahead(0f) + Vector2.up * 1.5f, Vector2.up, 40f, 0.3f) < 36f - me.Ahead(0f).y) return 0f;
                    use.Aim = () => new Vector2(me.Ahead(0.5f).x, me.Me.At.y + 2f); use.HoldMin = 8; use.HoldMax = 84;
                    use.LetGo = () => near + (far - near) * Mathf.Clamp01((use.Time / 60f - 0.1f) * quick / hold) > Off() - 0.6f;
                    return 0.7f;
                }
                case "Tripwire":
                {
                    if (!foe || !my.Ground || calm < 0.5f || away > 24f || away < 4f) return 0f;
                    // Somewhere they are about to be, with something behind it that holds the wire.
                    Vector2 to = me.Ahead(0.7f), way = (to - my.At).normalized;
                    if (!me.View.Clear(my.At, to, 0.2f) || me.View.Free(to + way, way, 20f, 0.1f) > 19f - away) return 0f;
                    use.Aim = () => me.Me.At + way * 12f; use.HoldMin = 4; use.HoldMax = 16; use.Close = 0.1f;
                    return 0.55f + 0.1f * me.Persona.Tricky;
                }
                case "Supply Drop":
                    if (!my.Ground || my.Up.y < 0.6f || calm < 0.55f || foe && away < 9f) return 0f;
                    if (me.View.Free(my.At + Vector2.up * 1.5f, Vector2.up, 40f, 0.5f) < 36f - my.At.y) return 0f;
                    use.Aim = () => me.Me.At + new Vector2(0.4f, 12f); use.HoldMin = 7; use.HoldMax = 24; use.Close = 0.2f;
                    return 0.58f;

                default:
                    if (use.Name == "") return 0f;
                    // Something from another mod: point at the enemy and press.
                    if (!sees || away > 25f) return 0f;
                    use.Aim = Target; use.HoldMin = 10; use.HoldMax = 40;
                    return 0.5f;
            }
        }

        // ---- helpers

        /// <summary>The direction with the most space, but not straight up, because what goes up comes down.</summary>
        internal static Vector2 Opening(Brain me, Vector2 from)
        {
            Vector2 best = Vector2.up;
            float most = 0f;
            for (int i = 0; i < 16; i++)
            {
                Vector2 way = new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f));
                if (Mathf.Abs(way.x) < 0.3f) continue;
                float room = me.View.Free(from + way * 1.2f, way, 40f, 0.8f);
                if (room <= most) continue;
                most = room;
                best = way;
            }
            return best;
        }

        private static readonly HarmonyLib.AccessTools.FieldRef<BowTransform, int> loadingFrame = HarmonyLib.AccessTools.FieldRefAccess<BowTransform, int>("loadingFrame");

        /// <summary>How far the bow is drawn, from 0 to 4, as anybody can see on screen.</summary>
        private static int Drawn(Brain me)
        {
            foreach (AbilityMonoBehaviour ability in me.Me.Slime.abilities)
                if (ability != null && ability.gameObject.activeInHierarchy && ability.GetComponent<BowTransform>() is { } bow && bow != null) return loadingFrame(bow);
            return 0;
        }

        /// <summary>How close the nearest enemy gets within the next half second if both keep moving like this.</summary>
        private static float Meeting(Brain me)
        {
            float least = 99f;
            foreach (Body body in me.View.Bodies)
                if (body.Player != me.Player.Id)
                    for (float t = 0f; t <= 0.5f; t += 0.1f) least = Mathf.Min(least, (body.At + body.Speed * t - me.Me.At - me.Me.Speed * t).magnitude);
            return least;
        }

        /// <summary>If it let go now, how far away would it go off?</summary>
        internal static float Boom(Use use)
        {
            Brain me = use.Me;
            Vector2 way = (me.Hands.Mouse - use.From).normalized, at = use.From + way * 1.3f, speed = way * use.Shot!();
            float dt = Mathf.Clamp(0.6f / speed.magnitude, 1f / 400f, 1f / 40f);
            for (float t = 0f; t < use.ShotLasts; t += dt)
            {
                speed.y -= use.ShotFall * dt;
                Vector2 next = at + speed * dt;
                if (next.y < me.View.Water) break;
                int block = me.View.NearestBlock(next, out float room);
                if (room < 0.65f)
                {
                    if (!use.ShotBounces) break;
                    Vector2 n = me.View.Blocks[block].Normal(at);
                    if (Vector2.Dot(speed, n) < 0f) speed = (speed - 1.6f * Vector2.Dot(speed, n) * n) * 0.93f;
                    next = at;
                }
                at = next;
                bool hit = false;
                for (int i = 0; i < me.View.Bodies.Count && !hit; i++) // they don't stand still, and close by they easily get in the way
                    hit = me.View.Bodies[i].Player != me.Player.Id && (me.View.Bodies[i].At + me.View.Bodies[i].Speed * Mathf.Min(t, 0.4f) - at).sqrMagnitude < (t < 0.3f ? 6.5f : 2.6f);
                if (hit) break;
            }
            return (at - me.Me.At).magnitude;
        }

        private static float Range(float away, float near, float far, float fade) => 1f - Mathf.Clamp01((away - far) / fade) - Mathf.Clamp01((near - away) / fade);

        private static float Fall(float scale) => -(float)DetPhysics.Get().gravityAccel * scale;

        /// <summary>The direction to throw something so it comes down on the enemy, if nothing is in the way.</summary>
        private static bool Lob(Brain me, Vector2 from, float speed, float fall, out Vector2 way, float width = 0.45f)
        {
            way = Vector2.up;
            Vector2 to = me.Ahead(0f);
            for (int high = 0; high < 2; high++)
            {
                float time = (to - from).magnitude / speed;
                bool found = false;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 d = me.Ahead(time) - from;
                    if (!Angle(d, speed, fall, high == 1, out way)) { found = false; break; }
                    time = Mathf.Abs(way.x) > 0.05f ? Mathf.Abs(d.x / (way.x * speed)) : d.magnitude / speed;
                    found = true;
                }
                if (found && time < 1.6f && Mathf.Abs(way.x) > 0.3f && Open(me.View, from, way * speed, fall, time, width)) return true;
                if (fall <= 0.01f) break;
            }
            return false;
        }

        private static bool Angle(Vector2 d, float speed, float fall, bool high, out Vector2 way)
        {
            way = d.normalized;
            if (fall < 0.01f) return true;
            float x = Mathf.Abs(d.x), v = speed * speed, under = v * v - fall * (fall * x * x + 2f * d.y * v);
            if (under < 0f) return false;
            if (x < 0.3f) return true;
            float tan = (v + (high ? 1f : -1f) * Mathf.Sqrt(under)) / (fall * x);
            way = new Vector2(Mathf.Sign(d.x), tan).normalized;
            return true;
        }

        private static bool Open(View view, Vector2 at, Vector2 speed, float fall, float time, float width)
        {
            float dt = Mathf.Clamp(0.7f / speed.magnitude, 1f / 400f, 1f / 40f);
            for (float t = 0f; t < time - 0.05f; t += dt)
            {
                speed.y -= fall * dt;
                at += speed * dt;
                if (at.y < view.Water) return false;
                float left = (time - t) * speed.magnitude;
                view.NearestBlock(at, out float room);
                if (room < width + Mathf.Min(0.6f, t * 1.5f) && left > 3f) return false; // room for a shaky hand too
            }
            return true;
        }

        /// <summary>Using something in the air ends the jump: it stops there for a moment and then drops. So there has to be ground from there too.</summary>
        private static bool Hangs(Brain me) => me.Me.Ground || Landing(me, me.Me.At + me.Me.Speed * 0.08f, Vector2.zero, 24);

        /// <summary>After being thrown off at this speed, is there ground to land on?</summary>
        private static bool Landing(Brain me, Vector2 at, Vector2 speed, int wait = 0)
        {
            for (int steer = -1; steer <= 1; steer++)
            {
                Legs legs = Legs.Flying(me.Me, at, speed);
                int most = me.View.Space ? 200 : 110;
                for (int t = 0; t < most && !legs.Dead && !legs.Ground; t++) legs.Step(me.View, steer, false, (t + wait) / 60f);
                if (legs.Ground) return true;
            }
            return false;
        }

        /// <summary>The nearest bit of platform in reach that isn't in danger.</summary>
        /// <summary>Is there something deadly in the way that stays where it is, like lightning, spikes or a black hole?</summary>
        private static bool Crosses(Brain me, Vector2 from, Vector2 to)
        {
            float size = 0.76f * me.Me.Size + 0.2f;
            foreach (Threat t in me.Old.Threats)
            {
                if (t.Weight < 0.9f || t.From > 0.35f || t.Until < 0.5f || t.Speed.sqrMagnitude > 25f || t.SparesOwner && t.Owner == me.Me.Player) continue;
                for (int i = 1; i <= 8; i++)
                {
                    Vector2 at = Vector2.Lerp(from, to, i / 8f);
                    if ((t.Kind == Danger.Line ? Guess.ToLine(at, t.At, t.To) : (t.At - at).magnitude) < t.Size + size) return true;
                }
            }
            return false;
        }

        private static bool Refuge(Brain me, float reach, out Vector2 at, bool through = false)
        {
            float best = reach;
            at = default;
            bool found = false;
            foreach (Block block in me.View.Blocks)
            {
                float around = block.Around(0f);
                for (float along = 0f; along < around; along += 2.5f)
                {
                    Vector2 p = block.PointAt(along, 0f);
                    float away = (p - me.Me.At).magnitude;
                    if (p.y < me.View.Water + 2f || away >= best || me.Me.Ground && block.Id == me.Me.BlockId && away < 5f) continue;
                    if (block.Normal(p).y < -0.3f && away > 6f) away += 6f;
                    if (away >= best || !through && !me.View.Clear(me.Me.At, p) || !through && Crosses(me, me.Me.At, p)) continue;
                    best = away;
                    at = p;
                    found = true;
                }
            }
            return found;
        }

        internal static readonly Dictionary<int, List<Vector2>> LastRoll = new Dictionary<int, List<Vector2>>(); // for tests
        private static Vector2 rollEnd;

        /// <summary>
        /// The way a rock takes from here, tick by tick, until it is a slime again. Same rules as the game (PhysTools):
        /// it starts spinning, every bounce turns some of the spin into speed, and light platforms swallow part of the bounce.
        /// </summary>
        private static List<Vector2> Roll(Brain me, float shove = 0f)
        {
            const float mass = 1f / 8f, twist = 1f / 25f, bouncy = 0.9f, rough = 0.3f;
            const int lasts = 162;
            var path = new List<Vector2>(lasts);
            float size = me.Me.Size, small = 0.95f, fall = Fall(1f); // it starts out about as big as the slime and grows
            Vector2 at = me.Me.Ground ? me.Me.At + me.Me.Up * (0.39f * size) : me.Me.At, speed = (me.Me.Speed + me.Me.Push) * (me.Me.Ground ? 0.667f : 1f);
            speed.x += shove;
            float spin = (me.Me.Speed + me.Me.Push).magnitude * (speed.x > 0f ? -0.42f : 0.42f) / size;
            Pile<Block> blocks = me.View.Blocks;
            for (int t = 0; t < lasts; t++)
            {
                speed.y -= fall / 60f;
                at += speed / 60f;
                spin *= 0.997f;
                float later = Mathf.Min(t, 40) / 60f, radius = (2.1f - small) * size;
                small *= 0.7f;
                Vector2 held = Vector2.zero;
                for (int i = 0; i < blocks.Count; i++)
                {
                    ref Block block = ref blocks[i];
                    if ((block.MiddleAt(later) - at).sqrMagnitude > (block.Reach + radius) * (block.Reach + radius)) continue;
                    float room = block.Distance(at, later);
                    if (room >= radius) continue;
                    Vector2 n = block.Normal(at, later), side = new Vector2(-n.y, n.x), arm = (at - n * room - block.MiddleAt(later)).normalized;
                    PhysicsBody body = block.Rect.rr.GetBody();
                    float across = arm.x * n.y - arm.y * n.x, give = 1f / (mass + (float)body.inverseMass + across * across * (float)body.inverseMomentOfInertia);
                    Vector2 slip = speed + spin * side * -1f - block.Speed; // at the point where they touch
                    float into = -Vector2.Dot(speed - block.Speed, n);
                    at += n * Mathf.Max(0f, radius - room - 0.01f);
                    // Between two platforms it pushes them apart and drops through.
                    if (held.x * n.x < 0f && held.y < 0.9f && n.y < 0.9f) { path.Add(new Vector2(at.x, me.View.Water - 9f)); return path; }
                    held = n;
                    if (into <= 0f) continue;
                    float hit = (1f + Mathf.Max(bouncy, (float)body.bounciness)) * into * give, slide = Vector2.Dot(slip, side);
                    float grip = Mathf.Min(Mathf.Abs(slide) * give, hit * Mathf.Max(rough, (float)body.dynamicFriction)) * -Mathf.Sign(slide);
                    speed += (n * hit + side * grip) * mass;
                    spin -= grip * twist;
                }
                path.Add(at);
                if (me.View.Dead(at)) break;
            }
            rollEnd = speed;
            return path;
        }

        /// <summary>Turning into a rock now: does it stay out of the water, also afterwards, and how near does it get to the enemy?</summary>
        private static bool Rolls(Brain me, out float near)
        {
            near = 99f;
            List<Vector2> path = LastRoll[me.Player.Id] = Roll(me);
            for (int t = 0; t < 78 && t < path.Count; t += 2)
                if (me.HasFoe) near = Mathf.Min(near, (me.Ahead(t / 60f) - path[t]).magnitude - 0.8f);
            if (!me.View.Dead(path[path.Count - 1]) && near > 6f && me.Fear < 0.5f || !Dry(me, path)) return false;
            // Nobody can work this out exactly, so it also has to end well when it goes a bit differently.
            return Dry(me, Roll(me, 5f)) && Dry(me, Roll(me, -5f));
        }

        private static bool Dry(Brain me, List<Vector2> path)
        {
            foreach (Vector2 at in path) if (at.y < me.View.Water + 1.5f) return false;
            return !me.View.Dead(path[path.Count - 1]) && Landing(me, path[path.Count - 1], rollEnd);
        }

        /// <summary>A missile leaves straight off the ground and turns slowly. Does it get clear of everything near before it hits?</summary>
        private static bool Launches(Brain me)
        {
            Vector2 way = me.Me.Ground ? me.Me.Up : Vector2.up, at = me.Me.At + way * 2f;
            for (float t = 0f; t < 1.4f; t += 1f / 30f)
            {
                Vector2 to = (Fly(me, at) - at).normalized;
                float turn = Mathf.Clamp(Vector2.SignedAngle(way, to) * Mathf.Deg2Rad, -2.5f / 30f, 2.5f / 30f);
                way = new Vector2(way.x * Mathf.Cos(turn) - way.y * Mathf.Sin(turn), way.x * Mathf.Sin(turn) + way.y * Mathf.Cos(turn));
                at += way * (18f / 30f);
                me.View.NearestBlock(at, out float room);
                if (room < 1.5f && (at - me.Me.At).magnitude < 11f && t > 0.05f || at.y < me.View.Water + 1f) return false;
            }
            return true;
        }

        /// <summary>For tests: what it thinks of everything it holds.</summary>
        internal static string Say(Brain me)
        {
            string all = "";
            for (int slot = 0; slot < 3; slot++) all += $" {me.Has(slot)}: ready {me.IsReady(slot)} can {me.CanUse(slot)} score {(me.Has(slot) == "" ? 0f : Think(me, new Use(me, slot))):0.00};";
            return all;
        }

        /// <summary>Flying a missile: straight at the enemy when the way is free, else round the corner that's in the way.</summary>
        private static Vector2 Fly(Brain me, Vector2 from)
        {
            Vector2 to = me.Ahead(0.25f), way = (to - from).normalized;
            float far = (to - from).magnitude;
            if (me.View.Free(from, way, Mathf.Min(far, 22f), 1.2f) >= Mathf.Min(far, 22f) - 1f) return to;
            for (float turn = 0.35f; turn < 2.2f; turn += 0.35f)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 bent = Quaternion.Euler(0f, 0f, turn * side * Mathf.Rad2Deg) * way;
                    if (me.View.Free(from, bent, 14f, 1.2f) >= 13f && from.y + bent.y * 10f > me.View.Water + 2f) return from + bent * 12f;
                }
            return from + Vector2.up * 12f;
        }

        /// <summary>Drilling: at the enemy, but up again before it gets wet.</summary>
        private static Vector2 Dive(Brain me)
        {
            Vector2 to = me.Ahead(0.15f), at = me.Me.At;
            me.View.NearestBlock(at, out float deep);
            if (at.y < me.View.Water + 5f) return at + new Vector2(Mathf.Sign(to.x - at.x) * 3f, 8f);
            if (deep > 1f && me.View.Free(at, Vector2.down, 40f, 0.8f) > 38f && me.FoeAway > 6f)
            {
                int near = me.View.NearestBlock(at, out _);
                if (near >= 0) return me.View.Blocks[near].Middle;
            }
            return to;
        }

        private static Threat? Grab(Brain me)
        {
            foreach (Threat threat in me.Old.Threats)
            {
                if (threat.What != "Grenade" && threat.What != "Bow" && threat.What != "Missile" && threat.What != "Mine" && threat.What != "Black hole") continue;
                if ((threat.At - me.Me.At).magnitude < 15f && me.View.Clear(me.Me.At, threat.At)) return threat;
            }
            return null;
        }

        private static Vector2 Follow(Brain me, int id, Vector2 otherwise)
        {
            foreach (Threat threat in me.Old.Threats) if (threat.Id == id) return threat.At + threat.Speed * me.Level.React / 60f;
            return otherwise;
        }

        private static bool Coming(Brain me)
        {
            foreach (Threat threat in me.Old.Threats)
                if (threat.Kind != Danger.Line && threat.Owner != me.Player.Id && threat.What != "Black hole pull" && (threat.At - me.Me.At).magnitude < 14f && Vector2.Dot(threat.Speed, me.Me.At - threat.At) > 0f) return true;
            return false;
        }

        /// <summary>Something that flies and that a blade or a wall can send back, about to arrive.</summary>
        private static Threat? Shots(Brain me)
        {
            foreach (Threat threat in me.Old.Threats)
                if (threat.Kind != Danger.Line && threat.Owner != me.Player.Id && threat.Speed.sqrMagnitude > 100f && (threat.At - me.Me.At).magnitude < threat.Speed.magnitude * 0.3f + 2f && Vector2.Dot(threat.Speed.normalized, (me.Me.At - threat.At).normalized) > 0.8f) return threat;
            return null;
        }

        /// <summary>Fire on the ground close by, also its own.</summary>
        private static bool Fires(Brain me)
        {
            foreach (Threat threat in me.Old.Threats) if (threat.What == "Flamethrower" && threat.Kind != Danger.Line && (threat.At - me.Me.At).magnitude < 2.2f) return true;
            return false;
        }

        private static TeleportIndicator? Portal(int player)
        {
            foreach (MonoUpdatable thing in Updater.updatables)
                if (thing is TeleportIndicator portal && portal != null && !portal.IsDestroyed && portal.ownerId == player) return portal;
            return null;
        }
    }
}
