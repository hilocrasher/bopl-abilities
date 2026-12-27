using System;
using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace GameImprovements.Bots
{
    /// <summary>
    /// Looks at the match once per tick and remembers the last second of it. Only things that are on everybody's
    /// screen go in here: no peeking at buttons, only at what a slime is visibly doing.
    /// </summary>
    internal static class Eyes
    {
        private const int Remember = 64;
        private static readonly View[] views = new View[Remember];
        private static int now = -1;
        private static readonly Dictionary<int, (string doing, int since)> doing = new Dictionary<int, (string, int)>();
        private static readonly Dictionary<int, (Vector2 at, int tick)> before = new Dictionary<int, (Vector2, int)>();

        private static readonly AccessTools.FieldRef<BlackHole, Fix> holeMass = AccessTools.FieldRefAccess<BlackHole, Fix>("mass");
        private static readonly AccessTools.FieldRef<Mine, Fix> mineAge = AccessTools.FieldRefAccess<Mine, Fix>("timeSinceSpawned");
        private static readonly AccessTools.FieldRef<Mine, Item> mineItem = AccessTools.FieldRefAccess<Mine, Item>("item");
        private static readonly AccessTools.FieldRef<Grenade, Item> grenadeItem = AccessTools.FieldRefAccess<Grenade, Item>("item");

        internal static View Now => views[now % Remember];

        internal static View Ago(int ticks)
        {
            int at = Mathf.Max(0, now - Mathf.Clamp(ticks, 0, Remember - 1));
            return views[at % Remember];
        }

        internal static void Forget()
        {
            now = -1;
            Stones.Forget();
            doing.Clear();
            before.Clear();
            charging.Clear();
            movers.Clear();
        }

        internal static void Look()
        {
            now++;
            others.Clear();
            if (now == 0) { projectiles = LayerMask.NameToLayer("Projectile"); explosions = LayerMask.NameToLayer("Explosion"); lethal = LayerMask.NameToLayer("LethalTerrain"); }
            View view = views[now % Remember] ??= new View();
            view.Clear();
            view.Tick = now;
            view.Space = Constants.isSpaceLevel;
            view.Water = (float)SceneBounds.WaterHeight;
            view.Pull = view.Space ? 0.5f : 1f;
            view.Sinking = GameSessionHandler.SuddenDeathInProgress;
            List<MonoUpdatable> all = Updater.updatables;
            for (int i = 0; i < all.Count; i++)
            {
                MonoUpdatable thing = all[i];
                if (thing == null || thing.IsDestroyed || !thing.gameObject.activeInHierarchy && !(thing is SlimeController)) continue;
                try { Note(view, thing); }
                catch (Exception e) { Plugin.Once("look " + thing.GetType().Name, e); }
            }
            try { Stones.Look(now, view.Bodies); }
            catch (Exception e) { Plugin.Once("stones", e); }
            try { Omens.Look(view); Gear.Warn(view); }
            catch (Exception e) { Plugin.Once("omens", e); }
            foreach (Vector2 stone in Stones.Lying) view.Prizes.Add(new Prize { At = stone, Worth = 0.55f });
            for (int i = 0; i < view.Threats.Count; i++)
            {
                // A grenade that is about to touch somebody goes off right there.
                ref Threat bomb = ref view.Threats[i];
                if (bomb.What != "Grenade" || bomb.Kind != Danger.Blast || bomb.From > 0f) continue;
                for (int b = 0; b < view.Bodies.Count; b++)
                    for (float t = 0f; t < 0.4f; t += 0.08f)
                        if (view.Bodies[b].Player != bomb.Owner && (bomb.At + bomb.Speed * t - view.Bodies[b].At - view.Bodies[b].Speed * t).sqrMagnitude < 5f) bomb.Weight = 0.9f;
            }
            for (int i = 0; i < view.Bodies.Count; i++) Warn(view, view.Bodies[i]);
        }

        private static void Note(View view, MonoUpdatable thing)
        {
            switch (thing)
            {
                case StickyRoundedRectangle rect: NoteBlock(view, rect); break;
                case SlimeController slime: NoteSlime(view, slime); break;
                case Grenade grenade: NoteGrenade(view, grenade); break;
                case Arrow arrow: NoteArrow(view, arrow); break;
                case Missile missile:
                    BoplBody flying = missile.GetComponent<BoplBody>();
                    view.Threats.Add(new Threat { Id = missile.GetInstanceID(), Kind = Danger.Ball, What = "Missile", At = V(flying.position), Speed = V(flying.velocity), Size = 2.6f, Until = 9f, Owner = Owner(missile.GetComponent<Item>()), Weight = 1f });
                    break;
                case Mine mine:
                    BoplBody lying = mine.GetComponent<BoplBody>();
                    bool armed = (float)mineAge(mine) > 1.7f;
                    view.Threats.Add(new Threat { Id = mine.GetInstanceID(), Kind = Danger.Blast, What = "Mine", At = V(lying.position), Speed = V(lying.velocity), Size = armed ? 6.6f : 5f, Until = 9f, From = armed ? 0f : 0.4f, Owner = Owner(mineItem(mine)), Weight = armed ? 0.8f : 0.3f });
                    break;
                case BlackHole hole:
                    float mass = (float)holeMass(hole);
                    if (mass <= 0f || hole.dCircle == null) break;
                    float radius = (float)hole.dCircle.radius;
                    Vector2 middle = V(hole.dCircle.position);
                    view.Threats.Add(new Threat { Id = hole.GetInstanceID(), Kind = Danger.Ball, What = "Black hole", At = middle, Speed = Moved(hole.GetInstanceID(), middle), Size = radius + 1f, Until = 9f, Owner = -1, Weight = 1f });
                    view.Threats.Add(new Threat { Id = hole.GetInstanceID() ^ 1, Kind = Danger.Blast, What = "Black hole pull", At = middle, Size = radius * 3.2f + 2f, Until = 9f, Owner = -1, Weight = 0.22f });
                    break;
                case Explosion blast: NoteBlast(view, blast); break;
                case DynamicAbilityPickup pickup:
                    view.Prizes.Add(new Prize { At = pickup.transform.position, Worth = 0.35f });
                    break;
                case SimpleSparkNode coil: NoteCoil(view, coil); NoteOther(view, thing); break;
                case Hitbox _: case Projectile _: case BoplBody _:
                    NoteOther(view, thing); break;
            }
        }

        /// <summary>
        /// Two coils that have just found each other light up for almost a second before the lightning comes: everybody can see where it will be.
        /// After that the balls at both ends are as deadly as the lightning between them, which is an explosion of its own.
        /// </summary>
        private static void NoteCoil(View view, SimpleSparkNode coil)
        {
            DPhysicsBox line = coilLine(coil);
            SimpleSparkNode other = coil.childNode;
            if (!coilOn(coil) || other == null || other.IsDestroyed || line == null) return;
            int id = coil.GetInstanceID();
            if (!charging.TryGetValue(id, out int since)) charging[id] = since = now;
            float left = line.gameObject.activeSelf ? 0f : Mathf.Max(0.02f, (Charge - (now - since)) / 60f);
            Vector2 a = NoteBall(view, coil, left), b = NoteBall(view, other, left);
            if (left > 0f) view.Threats.Add(new Threat { Id = id ^ 1, Kind = Danger.Line, What = "Coils loading", At = a, To = b, Size = 1f, From = left, Until = 9f, Owner = -1, Weight = 1f });
        }

        private static Vector2 NoteBall(View view, SimpleSparkNode coil, float left)
        {
            DPhysicsCircle ball = coil.GetComponent<DPhysicsCircle>();
            Vector2 at = V(ball.position);
            view.Threats.Add(new Threat { Id = coil.GetInstanceID(), Kind = Danger.Ball, What = "Coil", At = at, Speed = Moved(coil.GetInstanceID(), at), Size = (float)ball.radius, From = left, Until = 9f, Owner = -1, Weight = 1f });
            return at;
        }

        private const int Charge = 54; // ticks from the first glow to the lightning
        private static readonly Dictionary<int, int> charging = new Dictionary<int, int>();
        private static readonly AccessTools.FieldRef<SimpleSparkNode, bool> coilOn = AccessTools.FieldRefAccess<SimpleSparkNode, bool>("isConnected");
        private static readonly AccessTools.FieldRef<SimpleSparkNode, DPhysicsBox> coilLine = AccessTools.FieldRefAccess<SimpleSparkNode, DPhysicsBox>("lightningLine");

        /// <summary>Anything else that sits on one of the game's deadly layers, from whatever mod it comes.</summary>
        private static void NoteOther(View view, MonoUpdatable thing)
        {
            int layer = thing.gameObject.layer;
            if (layer != projectiles && layer != explosions && layer != lethal || !others.Add(thing.gameObject.GetInstanceID())) return;
            if (thing.GetComponent<Grenade>() != null || thing.GetComponent<Arrow>() != null || thing.GetComponent<Missile>() != null || thing.GetComponent<Mine>() != null || thing.GetComponent<Explosion>() != null || thing.GetComponent<BlackHole>() != null) return;
            BoplBody body = thing.GetComponent<BoplBody>();
            bool moves = body != null && body.HasBeenInitialized;
            int id = thing.GetInstanceID();
            var threat = new Threat { Id = id, What = Plain(thing.name), Owner = Owner(thing.GetComponent<IPlayerIdHolder>()), Until = 9f, Weight = 1f, SparesOwner = layer == projectiles, Fall = moves ? Fall(body!) : 0f, Bounces = true };
            if (thing.GetComponent<DPhysicsCircle>() is { } circle && circle != null && circle.enabled)
            {
                threat.Kind = Danger.Ball; threat.At = V(circle.position); threat.Size = (float)circle.radius;
                threat.Speed = moves ? V(body!.velocity) : Moved(id, threat.At);
            }
            else if (thing.GetComponent<DPhysicsBox>() is { } box && box != null && box.enabled && box.initHasBeenCalled)
            {
                Vector2 half = V(box.CalcExtents()), right = V(box.right), way = half.x >= half.y ? right * half.x : new Vector2(-right.y, right.x) * half.y;
                threat.At = V(box.position); threat.Size = Mathf.Min(half.x, half.y);
                if (half.magnitude < 3f) { threat.Kind = Danger.Ball; threat.Size = half.magnitude; threat.Speed = moves ? V(body!.velocity) : Moved(id, threat.At); }
                else { threat.Kind = Danger.Line; threat.To = threat.At + way; threat.At -= way; }
            }
            else return;
            view.Threats.Add(threat);
        }

        private static readonly HashSet<int> others = new HashSet<int>();
        private static int projectiles, explosions, lethal;

        /// <summary>Only the platforms, for things that don't need bots.</summary>
        internal static void OnlyBlocks(View view)
        {
            view.Clear();
            view.Water = (float)SceneBounds.WaterHeight;
            List<MonoUpdatable> all = Updater.updatables;
            for (int i = 0; i < all.Count; i++)
                if (all[i] is StickyRoundedRectangle rect && rect != null && !rect.IsDestroyed && rect.gameObject.activeInHierarchy) NoteBlock(view, rect, true);
        }

        private static void NoteBlock(View view, StickyRoundedRectangle rect, bool still = false)
        {
            DPhysicsRoundedRect box = rect.rr;
            if (box == null || !box.initHasBeenCalled) return;
            Vector2 half = V(box.CalcExtents());
            Boulder boulder = rect.GetComponent<Boulder>();
            if (boulder != null && !boulder.HasBeenDropped()) return;
            var block = new Block
            {
                Rect = rect, Id = rect.GetInstanceID(), Middle = V(box.position), Half = half, Right = V(box.right), Round = (float)box.radius,
                Speed = still ? Vector2.zero : Drift(rect.GetInstanceID(), V(box.position)), Ice = rect.isIcePlatform, Boulder = boulder != null,
            };
            block.Reach = half.magnitude + block.Round;
            if (block.Middle.y + block.Reach < view.Water) return;
            if (!still && !block.Boulder) block.Path = Course(view, rect, block);
            view.Blocks.Add(block);
            if (boulder == null || still) return;
            // A thrown boulder squashes whoever stands in its way.
            Vector2 speed = V(box.velocity);
            if (speed.sqrMagnitude > 49f)
                view.Threats.Add(new Threat { Id = block.Id, Kind = Danger.Ball, What = "Boulder", At = block.Middle, Speed = speed, Size = Mathf.Max(half.x, half.y) + block.Round - 0.3f, Fall = Fall(1f), Bounces = true, Until = 1.5f, Owner = -1, Weight = 0.9f });
        }

        private static void NoteSlime(View view, SlimeController slime)
        {
            Player player = PlayerHandler.Get().GetPlayer(slime.playerNumber);
            if (player == null || !player.IsAlive || !slime.HasSpawned) return;
            GameObject form = slime.gameObject;
            string name = "";
            if (!form.activeInHierarchy)
            {
                form = null!;
                for (int i = 0; i < slime.abilities.Count; i++)
                {
                    AbilityMonoBehaviour ability = slime.abilities[i];
                    if (ability == null || ability.IsDestroyed || !ability.gameObject.activeInHierarchy) continue;
                    form = ability.gameObject;
                    name = Plain(form.name);
                }
                if (form == null) return; // blinked away
            }
            var body = new Body
            {
                Player = player.Id, Team = player.Team, Slime = slime, Doing = name, Size = (float)player.Scale, Hidden = player.isInvisible,
                Aim = V(player.AimVector()), Up = Vector2.up, Clone = slime.abilities.Count == 0,
            };
            FixTransform where = form.GetComponent<FixTransform>();
            body.At = where != null ? V(where.position) : (Vector2)form.transform.position;
            PlayerBody moving = form.GetComponent<PlayerBody>();
            PlayerPhysics legs = form.GetComponent<PlayerPhysics>();
            body.Can = Physique.Slime;
            if (legs != null)
                body.Can = new Physique
                {
                    Run = (float)legs.Speed, Gain = (float)legs.accel / 60f, Jump = (float)legs.jumpStrength, Sideways = (float)legs.jumpExtraXStrength, Kept = (float)legs.jumpKeptMomentum,
                    Hop = (float)legs.extraJumpTeleportMultiplier, Steer = (float)legs.airAccel, Fall = (float)(legs.gravity_accel * legs.gravity_modifier), FallSpeed = (float)legs.gravity_maxFallSpeed,
                };
            if (moving != null) { body.Speed = V(moving.selfImposedVelocity); body.Push = V(moving.externalVelocity); body.Up = V(moving.up); }
            else if (form.GetComponent<BoplBody>() is { } rolling && rolling.HasBeenInitialized) body.Speed = V(rolling.velocity);
            if (legs != null && legs.IsGrounded() && legs.getAttachedGround() is { } ground && ground != null)
            {
                body.Ground = true;
                body.BlockId = ground.GetInstanceID();
                Vector2 up = V(ground.currentNormal(moving));
                body.Up = up;
                body.Speed = new Vector2(up.y, -up.x) * (float)legs.groundedSpeed + (ground.GetGroundBody() is { } g && g != null ? V(g.velocity) : Vector2.zero);
            }
            int key = slime.GetInstanceID();
            if (!doing.TryGetValue(key, out var last) || last.doing != name) doing[key] = last = (name, now);
            body.DoingFor = (now - last.since) / 60f;
            view.Bodies.Add(body);
        }

        private static void NoteGrenade(View view, Grenade grenade)
        {
            if (!grenade.hasBeenThrown || grenade.body == null) return;
            if (grenade.GetComponent<GrenadeExplode>() == null) return; // smoke and webs don't kill
            float fuse = Mathf.Max(0.05f, (float)grenade.selfDestructDelay);
            int owner = Owner(grenadeItem(grenade));
            Vector2 at = V(grenade.body.position), speed = V(grenade.body.velocity);
            float fall = Fall(grenade.body), size = (float)grenade.body.Scale;
            view.Threats.Add(new Threat { Id = grenade.GetInstanceID(), Kind = Danger.Ball, What = "Grenade", At = at, Speed = speed, Size = 1.4f * size, Fall = fall, Bounces = true, Until = fuse, Owner = owner, SparesOwner = !grenade.DetonatesOnOwner, Weight = 0.8f });
            view.Threats.Add(new Threat { Id = grenade.GetInstanceID() ^ 1, Kind = Danger.Blast, What = "Grenade", At = at, Speed = speed, Size = 5.4f * size, Fall = fall, Bounces = true, Until = fuse, Owner = owner, Weight = 0.3f }); // it goes off early when it touches somebody
            view.Threats.Add(new Threat { Id = grenade.GetInstanceID() ^ 2, Kind = Danger.Blast, What = "Grenade", At = at, Speed = speed, Size = 5.4f * size, Fall = fall, Bounces = true, From = fuse - 0.12f, Until = fuse + 0.15f, Owner = owner, Weight = 1f });
        }

        private static void NoteArrow(View view, Arrow arrow)
        {
            BoplBody body = arrow.GetComponent<BoplBody>();
            if (body == null || !body.HasBeenInitialized) return;
            Vector2 speed = V(body.velocity);
            if (speed.sqrMagnitude < 4f) return;
            view.Threats.Add(new Threat { Id = arrow.GetInstanceID(), Kind = Danger.Ball, What = "Bow", At = V(body.position), Speed = speed, Size = 0.75f * (float)body.Scale, Fall = Fall(body), Until = 9f, Owner = Owner(arrow.GetComponent<IPlayerIdHolder>()), SparesOwner = Age(arrow.GetInstanceID()) < 0.25f, Weight = 1f });
        }

        /// <summary>Beams, lightning, spikes: the ones whose hit box stays.</summary>
        private static void NoteBlast(View view, Explosion blast)
        {
            if (blast.hitBoxActiveOnlyFirstFrame) return;
            if (!(blast.GetComponent<DPhysicsBox>() is { } box) || box == null || !box.enabled || !box.initHasBeenCalled) return;
            Vector2 half = V(box.CalcExtents()), middle = V(box.position), right = V(box.right);
            if (Mathf.Max(half.x, half.y) < 1.4f && blast.GetComponent<SpikeAttack>() == null) // small and on its way, like a sentry's shot
            {
                view.Threats.Add(new Threat { Id = blast.GetInstanceID(), Kind = Danger.Ball, What = Plain(blast.name), At = middle, Speed = Moved(blast.GetInstanceID(), middle), Size = half.magnitude, Until = 9f, Owner = blast.PlayerOwnerId, SparesOwner = !blast.canHurtOwner, Weight = 1f });
                return;
            }
            Vector2 up = new Vector2(-right.y, right.x);
            bool wide = half.x >= half.y;
            Vector2 way = wide ? right * half.x : up * half.y;
            string what = blast.GetComponent<SpikeAttack>() != null ? "Spike" : blast.GetComponent<StretchableLightning>() != null ? "Tesla coil" : blast.GetComponent<BeamObject>() != null ? "Beam" : "Blast";
            view.Threats.Add(new Threat
            {
                Id = blast.GetInstanceID(), Kind = Danger.Line, What = what, At = middle - way, To = middle + way, Size = Mathf.Min(half.x, half.y) + 0.25f,
                Until = what == "Beam" ? 0.9f : 9f, Owner = blast.PlayerOwnerId, SparesOwner = what == "Beam", Weight = 1f,
            });
        }

        /// <summary>What a slime turned into can hurt too, and some forms show clearly what is about to happen.</summary>
        private static void Warn(View view, Body body)
        {
            // A slime that is much smaller gets eaten by touching this one.
            if (!body.Transformed && body.Size > 1.3f)
                view.Threats.Add(new Threat { Id = body.Slime.GetInstanceID() ^ 2, Owner = body.Player, What = "Mouth", At = body.At, Speed = body.Ground ? body.Speed : Vector2.zero, Until = 0.7f, Weight = 0.9f, SparesOwner = true, Kind = Danger.Ball, Size = 0.9f * body.Size, Scale = body.Size });
            Threat threat = new Threat { Id = body.Slime.GetInstanceID(), Owner = body.Player, What = body.Doing, At = body.At, Speed = body.Speed, Until = 1.2f, Weight = 1f, SparesOwner = true, Kind = Danger.Ball };
            switch (body.Doing)
            {
                case "Rock": case "Shield":
                    threat.Size = 2.3f * body.Size; threat.Fall = body.Doing == "Rock" ? 30f : 0f; threat.Bounces = true; break;
                case "Drill":
                    threat.Size = 1.7f * body.Size; threat.At += body.Speed.normalized * 2f; break;
                case "Roll":
                    if (body.DoingFor < 0.6f) return;
                    threat.Size = 2f * body.Size; threat.Until = 2.5f; break;
                case "Hulk Smash":
                    threat.Size = 3.2f * body.Size; break;
                case "Payback":
                    if (body.DoingFor > 0.8f) return;
                    threat.Kind = Danger.Blast; threat.Speed = Vector2.zero; threat.Size = 5f * body.Size; threat.Until = 0.4f; threat.Weight = 0.3f; break;
                case "Batons":
                    threat.Size = 3f * body.Size; threat.Until = 0.5f; break;
                case "Tank":
                    threat.Size = 2.4f * body.Size; break;
                case "Rocket Boots":
                    threat.Kind = Danger.Line; threat.Speed = Vector2.zero; threat.To = body.At + Vector2.down * 4.6f; threat.Size = 1.1f * body.Size; threat.Until = 0.5f; break;
                case "Nano Blade":
                    threat.Size = 4.6f * body.Size; threat.Until = 0.4f; break;
                case "Wrist Laser":
                    threat.Kind = Danger.Blast; threat.Speed = Vector2.zero; threat.Size = 8.5f * body.Size; threat.From = 0.05f; threat.Until = 0.6f; break;
                case "Shotgun": case "Flamethrower":
                    if (body.Aim == Vector2.zero) return;
                    threat.Kind = Danger.Line; threat.Speed = Vector2.zero; threat.To = body.At + body.Aim * 7f; threat.Size = 1.8f; threat.Until = 0.6f; threat.Weight = 0.9f; break;
                case "Meteor": case "Mjolnir":
                    threat.Kind = Danger.Line; threat.Speed = Vector2.zero; threat.To = body.At + Vector2.down * 45f; threat.Size = 1.5f * body.Size; threat.Until = 2f; threat.From = 0.05f; threat.Weight = 0.8f; break;
                case "Beam":
                    if (body.Aim == Vector2.zero || body.DoingFor > 6f) return;
                    threat.Kind = Danger.Line; threat.Speed = Vector2.zero; threat.To = body.At + body.Aim * view.Free(body.At + body.Aim * 3f, body.Aim, 120f); threat.Size = 0.9f; threat.From = 0.1f; threat.Until = 2f; threat.Weight = 0.7f; break;
                case "Bow": case "Hawkeye's Bow": case "Repulsor": case "Shrink ray": case "Charged Card": case "Smart Missiles": case "Rocket Fist": case "Unibeam":
                    // An aimed weapon: get off that line before it goes off.
                    if (body.Aim == Vector2.zero) return;
                    threat.Kind = Danger.Line; threat.Speed = Vector2.zero; threat.To = body.At + body.Aim * view.Free(body.At + body.Aim * 2f, body.Aim, 45f); threat.Size = 1f; threat.From = 0.15f; threat.Until = 1f; threat.Weight = 0.3f; break;
                default: return;
            }
            view.Threats.Add(threat);
        }

        private static float Fall(float scale) => -(float)DetPhysics.Get().gravityAccel * scale;
        internal static float Fall(BoplBody body) => -(float)(DetPhysics.Get().gravityAccel * body.gravityScale);
        internal static Vector2 V(Vec2 v) => new Vector2((float)v.x, (float)v.y);
        internal static string Plain(string name) { int at = name.IndexOf("(Clone)", StringComparison.Ordinal); return at < 0 ? name : name.Substring(0, at); }
        private static int Owner(Item item) => item == null ? -1 : item.OwnerId;
        private static int Owner(IPlayerIdHolder? holder) => holder == null ? -1 : holder.GetPlayerId();

        private static float Age(int key)
        {
            if (!doing.TryGetValue(key, out var first)) doing[key] = first = ("", now);
            return (now - first.since) / 60f;
        }

        /// <summary>A platform's speed without the shaking: what it covered over the last few ticks.</summary>
        private sealed class Mover
        {
            internal VectorFieldPlatform? Circle;
            internal AntiLockPlatform? Tour;
            internal AnimateVelocity? Home;
            internal BoplBody? Body;
            internal Vector2 LastHome;
            internal int LastSeen = -9;
        }
        private static readonly Dictionary<int, Mover> movers = new Dictionary<int, Mover>();
        private static readonly AccessTools.FieldRef<AntiLockPlatform, int> nextStop = AccessTools.FieldRefAccess<AntiLockPlatform, int>("currentTarget");

        /// <summary>
        /// Where a platform is going. Some asteroids go round in circles, and everything that got pushed swings back to its place.
        /// Anybody who has played for an evening knows that, so bots may know it too.
        /// </summary>
        private static Vector2[]? Course(View view, StickyRoundedRectangle rect, in Block block)
        {
            if (!movers.TryGetValue(block.Id, out Mover mover))
                movers[block.Id] = mover = new Mover { Circle = rect.GetComponent<VectorFieldPlatform>(), Tour = rect.GetComponent<AntiLockPlatform>(), Home = rect.GetComponent<AnimateVelocity>(), Body = rect.GetComponent<BoplBody>() };
            if (view.Sinking || mover.Home == null || mover.Body == null || !mover.Home.enabled) return null;
            Vector2 at = block.Middle, home = V(mover.Home.HomePosition), homeSpeed = mover.LastSeen == now - 1 ? (home - mover.LastHome) * 60f : Vector2.zero;
            mover.LastHome = home;
            mover.LastSeen = now;
            float played = (float)Updater.SimTimeSinceLevelLoaded;
            if (mover.Circle != null && mover.Circle.enabled && played >= (float)mover.Circle.DelaySeconds)
            {
                Vector2 middle = V(mover.Circle.centerPoint), arm = at - middle;
                float turn = (arm.x * block.Speed.y - arm.y * block.Speed.x) / Mathf.Max(1f, arm.sqrMagnitude) / 60f;
                if (Mathf.Abs(turn) < 0.0001f) return null;
                Vector2[] round = view.NewPath();
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                for (int i = 0; i < round.Length; i++)
                {
                    round[i] = middle + arm;
                    arm = new Vector2(arm.x * cos - arm.y * sin, arm.x * sin + arm.y * cos);
                }
                return round;
            }
            Vector2 speed = V(mover.Body.velocity);
            float spring = (float)mover.Home.speed / 60f, drag = (1f - (float)mover.Home.mu / 60f) * (float)mover.Body.airFriction01;
            if (mover.Tour != null && mover.Tour.enabled && mover.Tour.OrbitPath.Length > 1 && played >= (float)mover.Tour.DelaySeconds)
            {
                // From stop to stop: always pulled towards the next one.
                Vec2[] stops = mover.Tour.OrbitPath;
                int next = nextStop(mover.Tour) % stops.Length;
                float pull = (float)(mover.Tour.OrbitForce * mover.Body.InverseMass) / 60f;
                Vector2 to = V(stops[next]), leg = to - V(stops[(next + stops.Length - 1) % stops.Length]);
                Vector2[] tour = view.NewPath();
                for (int i = 0; i < tour.Length; i++)
                {
                    tour[i] = at;
                    speed = (speed + (to - at).normalized * pull) * drag;
                    at += speed / 60f;
                    if (Vector2.Dot(leg, at - to) <= 0f) continue;
                    next = (next + 1) % stops.Length;
                    leg = V(stops[next]) - to;
                    to += leg;
                }
                return tour;
            }
            // An engine or somebody steering takes its place along, and then it goes where they want.
            if (homeSpeed.sqrMagnitude > 0.25f) return null;
            // Standing still away from its place means that something holds it there.
            if (speed.sqrMagnitude < 0.25f) return null;
            Vector2[] path = view.NewPath();
            for (int i = 0; i < path.Length; i++)
            {
                path[i] = at;
                speed = speed * drag + (home - at) * spring;
                at += speed / 60f;
            }
            return path;
        }

        private static Vector2 Drift(int id, Vector2 at)
        {
            const int span = 8;
            if (now < span) return Vector2.zero;
            View old = views[(now - span) % Remember];
            int index = old.BlockIndex(id);
            return index < 0 ? Vector2.zero : Vector2.ClampMagnitude((at - old.Blocks[index].Middle) * 60f / span, 50f);
        }

        private static Vector2 Moved(int key, Vector2 at)
        {
            Vector2 speed = Vector2.zero;
            if (before.TryGetValue(key, out var last) && now > last.tick) speed = (at - last.at) * 60f / (now - last.tick);
            before[key] = (at, now);
            return speed;
        }
    }
}
