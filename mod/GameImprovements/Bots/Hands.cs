using System.Collections.Generic;
using BoplFixedMath;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// A bot's hands: a mouse that has to travel, and fingers that take a moment. This is the only way a bot can
    /// touch the match, with the same buttons and the same 255 aim directions as a person.
    /// </summary>
    internal sealed class Hands
    {
        private readonly Player player;
        private readonly Level level;
        private Vector2 mouse, mouseSpeed, goal;
        private readonly bool[] abilities = new bool[3];
        private int jump, walk, walkFor;
        private Vector2 keys;
        private bool snap;
        private float wobble;
        private readonly Queue<InputPacket> late = new Queue<InputPacket>();
        private readonly (int way, bool jump)[] moves = new (int, bool)[32];
        private int moved;

        internal Hands(Player player, Level level)
        {
            this.player = player;
            this.level = level;
            wobble = Random.value * 100f;
        }

        internal Vector2 Mouse => mouse;
        internal int Way => walk;
        internal bool Jumping => jump > 0;
        /// <summary>What it holds down in this tick.</summary>
        internal InputPacket Pressed { get; private set; }
        /// <summary>For the lab: ticks until a button counts, as in an online match.</summary>
        internal static int Slow;
        /// <summary>What it did some ticks ago: which way it went and whether it started a jump.</summary>
        internal (int way, bool jump) Did(int ago) => moved < ago ? default : moves[(moved - ago) % moves.Length];

        internal void Point(Vector2 at) => goal = at;
        internal void Rest(Vector2 at) { mouse = goal = at; mouseSpeed = Vector2.zero; }
        internal void Jump() { if (jump <= -4) jump = 5; }
        internal void Ability(int slot, bool down) { if (slot >= 0 && slot < 3) abilities[slot] = down; }
        internal bool Held(int slot) => slot >= 0 && slot < 3 && abilities[slot];
        internal void Snap(bool down) => snap = down;
        internal void LetGo() { abilities[0] = abilities[1] = abilities[2] = snap = false; keys = Vector2.zero; walk = 0; jump = -10; }

        /// <summary>Walks along the edge (1 is clockwise), holding whichever of W, A, S and D point that way.</summary>
        internal void Walk(int way, Vector2 up, bool ground)
        {
            if (way != walk && walkFor < 4) way = walk;
            walkFor = way == walk ? walkFor + 1 : 0;
            walk = way;
            if (way == 0) { keys = Vector2.zero; return; }
            if (!ground) { keys = new Vector2(way, 0f); return; }
            Vector2 along = new Vector2(up.y, -up.x) * way;
            keys = new Vector2(Mathf.Abs(along.x) > 0.4f ? Mathf.Sign(along.x) : 0f, Mathf.Abs(along.y) > 0.4f ? Mathf.Sign(along.y) : 0f);
        }

        internal void Press(Vector2 direction) => keys = new Vector2(Mathf.Abs(direction.x) > 0.35f ? Mathf.Sign(direction.x) : 0f, Mathf.Abs(direction.y) > 0.35f ? Mathf.Sign(direction.y) : 0f);

        /// <summary>How far the mouse is off, as an angle seen from the slime.</summary>
        internal float Off(Vector2 from, Vector2 to) => Vector2.Angle(mouse - from, to - from) * Mathf.Deg2Rad;

        internal void Apply()
        {
            const float dt = 1f / 60f;
            // A springy arm: quick, a little past the goal, then settled. It trembles more the faster it goes.
            float stiff = level.CursorSpeed;
            wobble += dt * 3f;
            Vector2 tremble = new Vector2(Mathf.PerlinNoise(wobble, 0f) - 0.5f, Mathf.PerlinNoise(0f, wobble) - 0.5f) * (0.5f + mouseSpeed.magnitude * 0.012f);
            Vector2 pull = (goal + tremble - mouse) * stiff * stiff - mouseSpeed * 2f * 0.78f * stiff;
            mouseSpeed = Vector2.ClampMagnitude(mouseSpeed + pull * dt, 190f);
            mouse += mouseSpeed * dt;
            jump--;

            bool custom = player.InSparkShot || player.InPlatformTransform || player.InMachoThrow;
            Vector2 from = Eyes.V(custom ? player.CustomAimAbilityPosition : player.Position), aim = mouse - from;
            byte direction = aim.sqrMagnitude < 0.2f ? (byte)0 : Player.InputProfile.JoyStickAngleByteFromVector(Vec2.NormalizedSafe((Vec2)aim));
            moves[moved++ % moves.Length] = (walk, jump == 4);
            Pressed = new InputPacket { joystickAngle = direction, select = snap, jump = jump > 0, ab1 = abilities[0], ab2 = abilities[1], ab3 = abilities[2], w = keys.y > 0f, a = keys.x < 0f, s = keys.y < 0f, d = keys.x > 0f };
            if (GameLobby.isOnlineGame) return; // there the buttons go to everyone first, see Wire
            InputPacket now = Pressed;
            if (Slow > 0) { late.Enqueue(now); now = late.Count > Slow ? late.Dequeue() : default; }
            player.mouseWorldPos = mouse;
            player.ForceSetInputProfile(false, now.select, now.jump, now.ab1, now.ab2, now.ab3, now.joystickAngle, now.w, now.a, now.s, now.d);
        }
    }
}
