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
        /// <summary>For things that leave the slime its legs, like the Hulk.</summary>
        internal bool Walks;
        internal float Score;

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
                    if (time < 7) return true;
                    Me.Used[Slot]++;
                    Me.Hands.Ability(Slot, false); // one of those that just happen, like the Grappling hook
                    To(Stage.Wait);
                    return Drive != null;
                case Stage.Hold:
                    if (!Me.Me.Transformed) { Me.Hands.Ability(Slot, false); return false; }
                    PointAt();
                    Drive?.Invoke(time);
                    bool done = time >= HoldMin && (LetGo != null ? LetGo() : Lined);
                    if (!done && time < HoldMax) return true;
                    Me.Hands.Ability(Slot, false);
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
