using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Abilities.More;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The Charged Card: the longer it's held, the further everything flies.</summary>
    internal static class CardScenarios
    {
        private static readonly Vec2 Left = At(-12, -3), Middle = At(-1, -3), Right = At(8, -3), Away = At(-0.4, 14);
        private const int Full = 90;

        private static float F(Fix x) => (float)x;
        private static Vec2 Place => Form(Me)?.position ?? At(-99, -99);
        private static Vec2 FoeAt => Form(Foe)?.position ?? At(99, -99);
        private static FlyingCard? Card => Object.FindObjectsOfType<FlyingCard>().FirstOrDefault(c => !c.IsDestroyed);

        private static IEnumerator Press(Vec2 aim, int hold) { Aim = Vec2.NormalizedSafe(aim); Button = 1; yield return hold; Button = 0; }
        private static IEnumerator Lands() { yield return WaitFor(() => Card != null, 30); yield return WaitFor(() => Card == null, 120); }

        internal static IEnumerator Looks()
        {
            Time.captureDeltaTime = 1f / 60f;
            MyAbility = ChargedCard.Name;
            yield return Stage(Left, Right);
            Aim = Vec2.NormalizedSafe(FoeAt - Place); Button = 1; yield return 8; yield return Photo("c1-start"); yield return 36; yield return Photo("c1-half"); yield return 41; yield return Photo("c1-ready"); yield return 4; yield return Photo("c1-ready2"); yield return 20; yield return Photo("c1-full");
            Button = 0; yield return WaitFor(() => Card != null, 30); yield return 5; yield return Photo("c2-flying"); yield return 6; yield return Photo("c2-flying2"); yield return Lands(); yield return 1; yield return Photo("c3-hit1"); yield return 3; yield return Photo("c3-hit2"); yield return 5; yield return Photo("c3-hit3"); yield return 60;
            yield return Stage(Left, Right); yield return Press(FoeAt - Place, 6); yield return WaitFor(() => Card != null, 30); yield return 6; yield return Photo("c4-weak"); yield return Lands(); yield return 2; yield return Photo("c4-weakhit"); yield return 60;
            yield return Stage(Left, Away); Aim = Vec2.NormalizedSafe(At(-1, 0.4)); Button = 1; yield return 60; yield return Photo("c5-left"); Aim = Vec2.NormalizedSafe(FoeAt - Place + At(0, -2)); yield return Full; Button = 0; yield return Lands(); yield return 3; yield return Photo("c6-platform1"); yield return 10; yield return Photo("c6-platform2"); yield return 60;
            Time.captureDeltaTime = 0f;
        }

        internal static IEnumerator Table()
        {
            MyAbility = ChargedCard.Name; Say("-- charged card");
            var pushed = new List<float>(); var thrown = new List<float>();
            foreach (int hold in new[] { 6, 45, Full })
            {
                yield return Stage(Left, Right); Vec2 was = FoeAt; yield return Press(FoeAt - Place, hold); yield return WaitFor(() => Card != null, 30); float power = Card is { } c ? F(c.power) : -1f; yield return Lands();
                float far = 0f, fast = 0f, high = 0f; for (int i = 0; i < 50; i++) { yield return 1; if (Form(Foe) == null) break; far = Mathf.Max(far, F(FoeAt.x - was.x)); high = Mathf.Max(high, F(FoeAt.y - was.y)); if (Body(Foe) is { } b) fast = Mathf.Max(fast, F(Vec2.Magnitude(b.externalVelocity))); }
                pushed.Add(far); Say($"  held {hold}: power {power:0.00}, a player flies {far:0.0} far and {high:0.0} high, top push {fast:0}");
            }
            Check(pushed[0] > 1f && pushed[1] > pushed[0] * 1.5f && pushed[2] > pushed[1] * 1.3f, $"the longer the charge, the further a player flies ({string.Join(", ", pushed.Select(p => p.ToString("0.0")))})");

            foreach (int hold in new[] { 6, 45, Full })
            {
                yield return Stage(Left, Away); FixTransform? top = Slime(Foe)?.GetComponent<PlayerPhysics>() is { } legs && legs.IsGrounded() ? legs.getAttachedGround().GetComponent<FixTransform>() : null;
                if (top == null) { Check(false, "nobody stands up there"); yield break; }
                var homes = Object.FindObjectsOfType<StickyRoundedRectangle>().Select(g => g.GetComponent<FixTransform>()).ToDictionary(g => g, g => g.position);
                Vec2 was = top.position; float mass = F(Fix.One / top.GetComponent<IPhysicsCollider>().inverseMass);
                yield return Press(FoeAt - Place + At(0, -2.2), hold); yield return Lands();
                if (homes.Keys.FirstOrDefault(g => g != null && g.name == FlyingCard.LastHit) is { } real) { top = real; was = homes[real]; mass = F(Fix.One / real.GetComponent<IPhysicsCollider>().inverseMass); } // whichever is in the way
                yield return 1;
                AnimateVelocity? pull = top.GetComponent<AnimateVelocity>(); Say($"  right after: platform speed {F(Vec2.Magnitude(top.GetComponent<BoplBody>().velocity)):0.0}, its pull {(pull == null ? 0f : F(pull.speed)):0.0} and brake {(pull == null ? 0f : F(pull.mu)):0.0}, shot {FlyingCard.LastHit}");
                float far = 0f, turn = 0f; for (int i = 0; i < 90; i++) { yield return 1; far = Mathf.Max(far, F(Vec2.Distance(top.position, was))); turn = Mathf.Max(turn, Mathf.Abs(Mathf.DeltaAngle(0f, F(top.rotation) * Mathf.Rad2Deg))); }
                thrown.Add(far); Say($"  held {hold}: a platform of {mass:0} moves {far:0.0} and turns {turn:0} degrees, foe alive {Foe.IsAlive}");
                yield return 200; Check(Vec2.Distance(top.position, was) < (Fix)1.5, $"and it comes back ({F(Vec2.Distance(top.position, was)):0.0} off)");
            }
            Check(thrown[0] > 0.2f && thrown[1] > thrown[0] * 1.5f && thrown[2] > thrown[1] * 1.3f, $"the longer the charge, the further a platform moves ({string.Join(", ", thrown.Select(p => p.ToString("0.0")))})");
            foreach (var g in Object.FindObjectsOfType<StickyRoundedRectangle>()) if (g.GetComponent<IPhysicsCollider>() is { } s && s.inverseMass > 0L) Say($"  {g.name}: mass {F(Fix.One / s.inverseMass):0}");

            // At my own feet: I'm not knocked away by my own card.
            yield return Stage(Left, Right); Vec2 me = Place; yield return Press(At(0.3, -1), Full); yield return Lands(); yield return 5; Check(Me.IsAlive && Slime(Me)!.GetComponent<PlayerPhysics>().IsGrounded(), $"at my own feet it only moves the ground ({me} -> {Place})"); yield return 60;
            // Close to somebody is enough when it's charged.
            yield return Stage(Left, Right); Vec2 stood = FoeAt; Aim = Vec2.NormalizedSafe(stood + At(-3.2, -1.6) - Place); Button = 1; yield return Full; Button = 0; yield return Lands(); yield return 25; Check(Vec2.Distance(FoeAt, stood) > (Fix)3L, $"a charged card next to somebody knocks them away too ({stood} -> {FoeAt})"); yield return 60;

            // Loose things.
            foreach (string thing in new[] { "Boulder", "Grenade", "Mine" })
            {
                yield return Stage(Left, Away); Spawner.Place(thing, At(3, -2)); yield return 40;
                BoplBody? it = Crowd.Loose(new List<BoplBody>()).OrderBy(b => F(Vec2.Distance(b.position, At(3, -2)))).FirstOrDefault(); if (it == null) { Say($"  no loose {thing}"); continue; }
                Vec2 was = it.position; yield return Press(was - Place + At(0, 0.3), Full); yield return Lands(); yield return 2; Say($"  {thing} ({F(Fix.One / it.InverseMass):0}) flies with {F(Vec2.Magnitude(it.velocity)):0}"); yield return 15; Check(it == null || it.GetFixTransform().IsDestroyed || Vec2.Distance(it.position, was) > (Fix)2L, $"{thing} is knocked away"); yield return 60;
            }

            // A copy is as strong as the first one.
            yield return Stage(Left, Away); yield return Press(At(1, 1.4), 60); yield return WaitFor(() => Card != null, 30); FlyingCard? first = Card; Fix strong = first!.power; TestArena.Do(() => ShootDuplicator.DuplicateObject(first.GetComponent<FixTransform>().position + At(1.5, 0), first.gameObject)); yield return 2;
            Check(Object.FindObjectsOfType<FlyingCard>().Count(c => !c.IsDestroyed && c.power == strong && c.owner == Me.Id) == 2, $"a copy has the same power ({F(strong):0.00})"); yield return WaitFor(() => Card == null, 500); Check(Card == null, "and none of them stays in the air forever");

            // Two at once push no harder than one.
            yield return Stage(Left, Right); Vec2 before = FoeAt; TestArena.Do(() => { for (int i = 0; i < 2; i++) FlyingCard.Throw(before + At(-4, 0.6 * i), At(56, 0), Fix.One, Fix.One, Me.Id); }); yield return 1; float most = 0f; for (int i = 0; i < 20; i++) { yield return 1; if (Body(Foe) is { } b) most = Mathf.Max(most, F(Vec2.Magnitude(b.externalVelocity))); }
            Check(most > 40f && most < F(Tuning.ChargedCard.PushMax) * 1.35f, $"two at once don't add up (top push {most:0})"); yield return 60;

            // Interrupted while charging.
            yield return Stage(Left, Right); Aim = Vec2.right; Button = 1; yield return 40; TestArena.Do(() => Form(Me)!.GetComponent<PlayerCollision>().killPlayer(Foe.Id, true, true)); yield return 10; Button = 0; yield return 30; Check(Card == null && !Me.IsAlive, "dying while charging throws nothing"); yield return 120;
        }
    }
}
