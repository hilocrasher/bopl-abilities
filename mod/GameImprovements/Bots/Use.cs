using System;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>One use of one ability, from lining up to being a slime again.</summary>
    internal sealed class Use
    {
        private enum Stage { LineUp, Press, Hold, Wait }

        internal readonly Brain Me;
        internal readonly int Slot;
        internal readonly string Name;

        /// <summary>What the mouse goes for, in the world. Without it the mouse just wanders.</summary>
        internal Func<Vector2>? Aim;
        /// <summary>For abilities that go off on the press: the aim has to be right before the button goes down.</summary>
        internal bool AimFirst;
        internal float Close = 0.1f;
        internal int HoldMin = 6, HoldMax = 60;
        internal Func<bool>? LetGo, StillGood;
        internal Action<int>? Drive;
        /// <summary>It counts on the speed it has now, so nothing changes between the decision and the press.</summary>
        internal bool Steady;
        /// <summary>For things that leave the slime its legs, like the Hulk.</summary>
        internal bool Walks;
        internal float Score;
        /// <summary>For things that explode: how fast the shot would leave right now. It is never let go if it would go off too close.</summary>
        internal Func<float>? Shot;
        internal float ShotFall, ShotLasts = 2f;
        internal bool ShotBounces;

        private Stage stage;
        private int time;
        private float miss;
        private Vector2 target;

        internal Use(Brain me, int slot)
        {
            Me = me;
            Slot = slot;
            Name = me.Has(slot);
            // Two throws of the dice make small mistakes common and big ones rare, like with people.
            miss = (UnityEngine.Random.value - UnityEngine.Random.value) * 2.2f * me.Level.Miss;
        }

        internal int Time => time;
        internal Vector2 Goal => target;
        internal Vector2 From => Me.Player.InSparkShot || Me.Player.InMachoThrow || Me.Player.InPlatformTransform ? Eyes.V(Me.Player.CustomAimAbilityPosition) : Me.Me.At;

        private bool Lined => Aim == null || Me.Hands.Off(From, target) < Close;

        private void PointAt()
        {
            if (Aim == null) return;
            Vector2 from = From, to = Aim(), way = to - from;
            miss *= 0.985f; // looking at it for longer makes the aim better
            target = to;
            Me.Hands.Point(to + new Vector2(-way.y, way.x) * miss);
        }

        private void To(Stage next) { stage = next; time = 0; }

        /// <summary>One tick. False when it's over.</summary>
        internal bool Go()
        {
            time++;
            bool inside = Me.Me.Doing == Name;
            switch (stage)
            {
                case Stage.LineUp:
                    PointAt();
                    if (StillGood != null && !StillGood() || !Me.CanUse(Slot)) return false;
                    if (AimFirst && !Lined) return time < 40;
                    if (time < 2) return true;
                    To(Stage.Press);
                    goto case Stage.Press;
                case Stage.Press:
                    PointAt();
                    Me.Hands.Ability(Slot, true);
                    if (inside || Me.Me.Transformed) { Me.Used[Slot]++; To(Stage.Hold); return true; }
                    if (time < 7 + Me.Late) return true;
                    Me.Used[Slot]++;
                    Me.Hands.Ability(Slot, false); // one of those that just happen, like the Grappling hook
                    To(Stage.Wait);
                    return Drive != null;
                case Stage.Hold:
                    if (!Me.Me.Transformed) { Me.Hands.Ability(Slot, false); return false; }
                    PointAt();
                    Drive?.Invoke(time);
                    bool scared = Me.Fear > 0.75f && time > 6 && LetGo != null; // then it lets go early
                    bool done = (time >= HoldMin || scared) && (LetGo != null ? LetGo() : Lined);
                    if (Shot != null && done | time >= HoldMax && Skills.Boom(this) < 7.5f)
                    {
                        if (time < HoldMax && time < 240) return true;
                        Vector2 open = Skills.Opening(Me, From); // can't be helped: get rid of it somewhere harmless
                        Aim = () => From + open * 20f;
                        if (time < HoldMax + 30) return true;
                    }
                    else if (!done && time < HoldMax) return true;
                    Me.Hands.Ability(Slot, false);
                    if (Shot != null) Me.LastShot = $"{Name} held {time} boom {Skills.Boom(this):0.0} speed {Shot():0} mouse {Me.Hands.Mouse} from {From} goal {target}";
                    To(Stage.Wait);
                    return true;
                default:
                    if (!Me.Me.Transformed) return Drive != null && !inside && Name == "Grappling hook" && Rope();
                    PointAt();
                    Drive?.Invoke(time + 1000);
                    return time < 700;
            }
        }

        /// <summary>On a rope: reel in, then let go near the end.</summary>
        private bool Rope()
        {
            if (time < 14) return true;
            bool roped = Me.Me.Slime.body.ropeBody != null && !Me.Me.Ground;
            float room = 99f;
            if (roped) Me.View.NearestBlock(Me.Me.At, out room);
            bool pull = roped && time < 110 && room > 2.2f;
            Me.Hands.Ability(Slot, pull);
            if (pull) return true;
            if (roped) Me.Hands.Jump();
            return false;
        }
    }
}
