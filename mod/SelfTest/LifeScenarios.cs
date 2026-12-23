using System.Collections;
using System.Linq;
using BoplAbilities.Abilities;
using BoplAbilities.Abilities.Extras;
using BoplAbilities.Arena;
using BoplAbilities.Core;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The rows that hold for every ability: dying, Revival, clones, teammates, platforms, Sudden Death, round end.</summary>
    internal static class LifeScenarios
    {
        private static readonly Vec2 Middle = At(-1, -3), Away = At(-0.4, 14), High = At(-4, 14), Near = At(2.5, 14), Left = At(-12, -3);
        internal static readonly string[] All = { Repulsor.Name, Shield.Name, Batons.Name, HawkeyeBow.Name, Mjolnir.Name, Hulk.Name, WebShot.Name, Snap.Name, SlingRing.Name };
        private static float F(Fix x) => (float)x;

        /// <summary>Gets into the middle of the ability. The button stays down for the ones that aim.</summary>
        private static IEnumerator Begin(string name)
        {
            Aim = Vec2.up; Button = 1; yield return name == Batons.Name ? 4 : name == Mjolnir.Name ? 25 : 12;
            if (name == Hulk.Name || name == Batons.Name) Button = 0;
        }

        private static SlimeController[] MySlimes => Object.FindObjectsOfType<SlimeController>(true).Where(s => s.playerNumber == Me.Id && !s.IsDestroyed).ToArray();
        private static bool Healthy(SlimeController s) => Fix.Abs(s.GetComponent<PlayerPhysics>().radius - (Fix)0.76 * s.GetComponent<FixTransform>().Scale) < (Fix)0.03;
        private static string Leftovers => $"{Count<Strike>()} strikes";

        internal static IEnumerator Revival()
        {
            Say("-- Revival, clones, teammates");
            foreach (string name in All)
            {
                MyAbility = name; TestArena.ComeBack = false;
                yield return Stage(High, Left);
                Button = 3; yield return 5; Button = 0; yield return 90;
                bool ready = Me.ExtraLife == ReviveStatus.willReviveOnDeath || Me.RespawnPositions.Count > 0;
                yield return Begin(name); bool using_ = !IsSlime(Me); Kill(); yield return 5; Button = 0; yield return 200;
                Check(ready && using_ && Me.IsAlive && IsSlime(Me) && Healthy(Slime(Me)!) && Count<Strike>() == 0, $"{name}: killed while using it, Revival brings me back normal (cast {ready}, in use {using_}, alive {Me.IsAlive}, {Leftovers})");
                TestArena.ComeBack = true; yield return 60;

                // Two Revival marks bring back two of me, who do everything together.
                TestArena.ComeBack = false;
                yield return Stage(High, At(2.8, 14));
                TestArena.Do(() => { Mark(At(-12, -3)); Mark(At(1, -3)); }); yield return 5; Kill(); yield return 200;
                int twins = MySlimes.Length; yield return Begin(name); int busy = MySlimes.Count(s => !s.gameObject.activeSelf); yield return 30; Button = 0; yield return 60; bool alive = Me.IsAlive;
                yield return WaitFor(() => MySlimes.All(s => s.gameObject.activeSelf), 400); yield return 10;
                Check(twins == 2 && busy == 2 && alive && MySlimes.Length == 2 && MySlimes.All(s => s.gameObject.activeSelf && Healthy(s)), $"{name}: two clones both use it and turn back ({twins} clones, {busy} at once, {MySlimes.Length} left, alive {alive} {Me.IsAlive}, foe {Foe.IsAlive}, {string.Join(" ", MySlimes.Select(s => $"{s.gameObject.activeSelf}/{F(s.GetComponent<PlayerPhysics>().radius):0.00}"))})");
                TestArena.ComeBack = true;
            }
            TestArena.ComeBack = true;
        }

        private static void Mark(Vec2 at)
        {
            RevivePositionIndicator mark = FixTransform.InstantiateFixed(Resources.FindObjectsOfTypeAll<RevivePositionIndicator>().First(r => !r.gameObject.scene.IsValid()), at);
            mark.SetPlayerId(Me.Id);
            Me.RespawnPositions.Add(mark);
            Me.ExtraLife = ReviveStatus.willReviveOnDeath;
        }

        private static void Kill() => TestArena.Do(() =>
        {
            if (Form(Me) is not { } form) return;
            if (form.GetComponent<PlayerCollision>() is { } body) body.killPlayer(Foe.Id, true, true);
            else form.GetComponent<Ability>().ExitAbility(new AbilityExitInfo { position = form.position, isDead = true, killerId = Foe.Id }); // Rock and Shield
        });

        internal static IEnumerator Friends()
        {
            Say("-- teammates");
            foreach (string name in All.Take(6)) // the extras don't kill
            {
                MyAbility = name; bool dead = false;
                Vec2 spot = Near; yield return Stage(High, Near); if (!Dummy.Friendly) TestArena.Do(Dummy.SwitchTeam); yield return 130;
                for (int i = 0; i < 5 && !dead; i++)
                {
                    if (i > 0) { spot = At(2.5 - i, 14); yield return Stage(High, spot); }
                    if (name == Hulk.Name) { Button = 1; yield return 5; Button = 0; Walk = 1; yield return 40; Walk = 0; }
                    else if (name == Batons.Name) { Slimes.Respawn(Foe, At(-6, -3)); Slimes.Respawn(Me, Left); yield return 130; Aim = Vec2.right; Button = 1; yield return 3; Button = 0; yield return 40; }
                    else { Aim = Vec2.right; Button = 1; yield return name == Mjolnir.Name ? 50 : name == HawkeyeBow.Name ? 40 : 20; Button = 0; yield return 45; }
                    dead = !Foe.IsAlive; yield return 30;
                }
                bool same = Foe.Team == Me.Team;
                Check(dead && same, $"{name}: hits a teammate, like the game's own abilities (same team {same})");
            }
            if (Dummy.Friendly) TestArena.Do(Dummy.SwitchTeam);
            yield return 130;
        }

        /// <summary>A Fire arrow's trail is real smoke, so our own electricity and blasts must set it off.</summary>
        internal static IEnumerator Trail()
        {
            Say("-- lighting a Fire arrow's trail");
            foreach (string name in new[] { Repulsor.Name, Batons.Name, Mjolnir.Name })
            {
                MyAbility = HawkeyeBow.Name;
                yield return Stage(High, Left); yield return BowScenarios.Fire(Tip.Fire, At(1, 0.12)); yield return 25;
                TestArena.Do(() => { Take(name); Slimes.Respawn(Me, High); }); yield return 115;
                int before = Count<FlammableSmoke>();
                Aim = Vec2.right; Button = 1; yield return name == Mjolnir.Name ? 50 : name == Batons.Name ? 3 : 15; Button = 0; yield return 20; bool safe = Me.IsAlive; yield return WaitFor(() => Count<FlammableSmoke>() == 0, 400); safe &= Me.IsAlive;
                int after = Count<FlammableSmoke>();
                Check(before >= 4 && after == 0 && (safe || name == Batons.Name), $"{name} sets the trail off ({before} clouds, then {after}, still standing {safe}{(after == 0 ? "" : ": " + string.Join(" ", Object.FindObjectsOfType<FlammableSmoke>().Select(c => c.GetComponent<FixTransform>().position)))})"); yield return 90;
            }
        }

        internal static IEnumerator Platforms()
        {
            Say("-- platforms");
            foreach (string name in new[] { Batons.Name, HawkeyeBow.Name, Mjolnir.Name, Hulk.Name, Shield.Name, WebShot.Name, Snap.Name, SlingRing.Name })
            {
                MyAbility = name;
                yield return Stage(High, Left); yield return Begin(name);
                StickyRoundedRectangle ground = Object.FindObjectsOfType<StickyRoundedRectangle>().OrderBy(g => F(Vec2.Distance(g.GetClosestPoint(Form(Me)!.position), Form(Me)!.position))).First();
                var platform = ground.GetComponent<BoplBody>(); Vec2 apart = Form(Me)!.position - platform.position;
                if (name != Batons.Name)
                {
                    TestArena.Do(() => platform.velocity = At(14, -6)); yield return 12; Vec2 now = Form(Me)!.position - platform.position;
                    Check(!IsSlime(Me) && Vec2.Distance(now, apart) < (Fix)0.8, $"{name}: rides along when the platform moves ({F(Vec2.Distance(now, apart)):0.00} off)");
                }
                TestArena.Do(() => Updater.DestroyFix(ground.gameObject)); yield return 12;
                bool ok = Me.IsAlive && (IsSlime(Me) || Form(Me) != null); Button = 0; yield return WaitFor(() => IsSlime(Me) || !Me.IsAlive, 420);
                Check(ok, $"{name}: carries on when the platform is destroyed (afterwards alive {Me.IsAlive}, slime {IsSlime(Me)})");
                yield return Fresh();
            }
        }

        internal static IEnumerator SuddenDeath()
        {
            Say("-- Sudden Death");
            foreach (string name in All)
            {
                MyAbility = name;
                yield return Stage(Middle, Away);
                TestArena.Do(() => AccessTools.Method(typeof(GameSessionHandler), "ActivateSuddenDeath").Invoke(TestArena.Session, new object[] { true })); yield return 60;
                int uses = 0;
                for (int i = 0; i < 9 && Me.IsAlive; i++) { yield return Begin(name); if (!IsSlime(Me)) uses++; yield return name == Mjolnir.Name ? 30 : 10; Button = 0; yield return WaitFor(() => IsSlime(Me) || !Me.IsAlive, 330); yield return 10; }
                Check(uses >= 1 && GameSessionHandler.SuddenDeathInProgress, $"{name}: works while the platforms sink ({uses} uses, platform at {F(Object.FindObjectsOfType<StickyRoundedRectangle>().Min(g => g.GetComponent<FixTransform>().position.y)):0.0})");
                TestArena.Do(() => AccessTools.Method(typeof(GameSessionHandler), "ActivateSuddenDeath").Invoke(TestArena.Session, new object[] { false })); yield return 2;
                yield return Fresh();
            }
        }

        internal static IEnumerator RoundEnds()
        {
            Say("-- the round ends while I'm using it");
            foreach (string name in All)
            {
                MyAbility = name;
                yield return Stage(High, Left); yield return Begin(name); bool using_ = !IsSlime(Me);
                TestArena.ComeBack = false;
                TestArena.Do(() => Slime(Foe)!.GetComponent<PlayerCollision>().killPlayer(Me.Id, true, true)); yield return 40;
                bool won = !TestArena.InMatch || Me.WonThisRound; Button = 0; yield return 150;
                bool ok = !Me.IsAlive || Form(Me) != null;
                TestArena.ComeBack = true; yield return Fresh(); yield return 30;
                Check(using_ && won && ok && Me.IsAlive && IsSlime(Me) && Healthy(Slime(Me)!), $"{name}: I win mid-use, and the next round starts normally (in use {using_}, won {won})");
            }
        }

        /// <summary>The dummy uses every ability in the game on me, ours too, while I'm in the middle of each of ours.</summary>
        internal static IEnumerator Clash(int from, int to)
        {
            NamedSprite[] others = SteamManager.instance.abilityIcons.sprites.Skip(2).ToArray();
            for (int a = from; a < to; a++)
            {
                MyAbility = All[a]; int stuck = 0, wrong = 0;
                foreach (NamedSprite other in others)
                {
                    yield return Stage(Middle, At(6, -3), other.name);
                    Dummy.UseAbility(); if (other.name is "Mjolnir" or "Shield" or "Magnet gun") Dummy.Holding = true;
                    yield return Begin(All[a]); yield return 34; Button = 0; Dummy.Holding = false; yield return 30;
                    if (All[a] != Hulk.Name) yield return WaitFor(() => IsSlime(Me) || !Me.IsAlive || GameTime.IsTimeStopped(), 200);
                    if (All[a] != Hulk.Name && Me.IsAlive && !IsSlime(Me) && !GameTime.IsTimeStopped()) { stuck++; Say($"  {All[a]} against {other.name}: still not a slime"); }
                    if (Me.IsAlive && IsSlime(Me) && !Healthy(Slime(Me)!)) { wrong++; Say($"  {All[a]} against {other.name}: standing at {F(Slime(Me)!.GetComponent<PlayerPhysics>().radius):0.00} with size {F(Me.Scale):0.00}"); }
                }
                Check(stuck == 0 && wrong == 0, $"{All[a]} against all {others.Length} abilities: I always end up normal");
            }
        }
    }
}
