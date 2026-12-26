using System.Collections.Generic;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities
{
    /// <summary>
    /// Turns the player into a hammer that hovers in place. Lightning strikes it from the sky, and letting
    /// go sends that lightning out as a bolt. Letting go early, or having a roof overhead, fizzles.
    /// </summary>
    internal sealed class Mjolnir : CustomAbility, IBlinkable
    {
        internal const string Name = "Mjolnir";

        internal enum Phase { Charging, Charged, Fired }

        private static readonly Vec2 HalfBody = new Vec2((Fix)1.5, (Fix)1.3);
        private static readonly Fix StrikeTicks = (Fix)0.1;
        /// <summary>How fast the hammer comes to rest in the air.</summary>
        private static readonly Fix AirBrake = (Fix)0.85;

        private Strike? touch;
        private Fix timer, groundRadius, startScale;
        private bool blinked;

        internal Phase Now { get; private set; }
        /// <summary>0 to 1 until the lightning strikes.</summary>
        internal float Charge => Now == Phase.Charging ? Mathf.Clamp01((float)(timer / Tuning.Mjolnir.StrikeTime)) : 1f;

        internal static GameObject CreateTemplate()
        {
            Mjolnir hammer = CreateTemplate<Mjolnir>(Name, Tuning.Mjolnir.Cooldown);
            hammer.GetComponent<SpriteAnimator>().enabled = false;
            SetBody(hammer.gameObject, HalfBody);
            HammerView.AddTo(hammer.gameObject);
            return hammer.gameObject;
        }

        protected override Sprite? ExitPose => null;

        protected override void Enter()
        {
            Now = Phase.Charging;
            timer = Fix.Zero;
            blinked = false;
            touch = null;
            // It hovers above its platform but stays tied to it, so it rides along when the platform moves.
            groundRadius = physics.radius;
            startScale = body.fixtrans.Scale;
            if (physics.IsGrounded()) physics.radius += Tuning.Mjolnir.HoverHeight * startScale;
            StandWhereSlimeStood();
            AudioManager.Get().Play("transform1");
            AudioManager.Get().Play("loadLightning");
        }

        public override void ExitAbility(AbilityExitInfo exit)
        {
            touch?.End();
            physics.radius = body.fixtrans.Scale == startScale ? groundRadius : groundRadius * body.fixtrans.Scale / startScale;
            physics.UnGround(nullRotation: true, playSoundEffect: false);
            base.ExitAbility(exit);
        }

        public void OnBlinked() => blinked = true;

        public override void UpdateSim(Fix dt)
        {
            if (blinked) { Exit(); return; }
            if (GameTime.IsTimeStoppedFor(PlayerId)) { touch?.SetDeadly(false); return; }

            timer += dt;
            UpdateAim();
            if (!physics.IsGrounded()) body.selfImposedVelocity *= AirBrake;
            if (!StandOrFall(dt, Fix.Zero)) return;

            switch (Now)
            {
                case Phase.Charging:
                    if (!ButtonHeld) Exit();
                    else if (timer >= Tuning.Mjolnir.StrikeTime) CallLightning();
                    break;
                case Phase.Charged:
                    touch?.SetDeadly(true);
                    touch?.Place(body.position, Vec2.up, Vec2.up);
                    if (timer >= StrikeTicks) { touch?.End(); touch = null; }
                    if (!ButtonHeld || timer >= Tuning.Mjolnir.LongestAim) Fire();
                    break;
                case Phase.Fired:
                    if (timer >= Tuning.Mjolnir.Recover) Exit();
                    break;
            }
        }

        private void CallLightning()
        {
            Fix scale = body.fixtrans.Scale;
            var sky = new Vec2(body.position.x, SceneBounds.BlastZone_YMax);
            RaycastInformation roof = Ray.First(body.position, Vec2.up, sky.y - body.position.y, 1 << LayerMask.NameToLayer("wall"), shooter: 0);
            Vec2 end = roof ? roof.nearPos : body.position;
            LightningView.SkyStrike(sky, roof ? RoofTop(roof, sky) : end, (float)scale, sprite);
            AudioManager.Get().Play("lightning");
            if (roof) { Exit(); return; }

            Now = Phase.Charged;
            timer = Fix.Zero;
            Effects.LightSmoke(sky, end, Tuning.Mjolnir.BoltWidth * scale);
            More.Dome.Charge(sky, end);
            touch = Strike.Begin(this, Name, PlayerId, new Vec2(Tuning.Mjolnir.StrikeSize, Tuning.Mjolnir.StrikeSize), scale, Tuning.Mjolnir.PushSpeed);
            touch.Place(body.position, Vec2.up, Vec2.up);
        }

        /// <summary>For the picture: where the lightning lands on top of the platform that's in the way.</summary>
        private static Vec2 RoofTop(RaycastInformation roof, Vec2 sky)
        {
            RaycastInformation top = Ray.First(sky, Vec2.down, sky.y - roof.nearPos.y, 1 << LayerMask.NameToLayer("wall"), shooter: 0);
            return top ? top.nearPos : roof.nearPos;
        }

        private void Fire()
        {
            touch?.End();
            touch = null;
            Now = Phase.Fired;
            timer = Fix.Zero;
            Bolt.Fire(body.position, Aim, body.fixtrans.Scale, PlayerId, gameObject.GetInstanceID(), sprite);
            Encore.WentOff?.Invoke(this, body.position, Aim);
        }

        internal void Again(Vec2 at, Vec2 aim) => Bolt.Fire(at, aim, body.fixtrans.Scale, PlayerId, gameObject.GetInstanceID(), sprite);
    }

    /// <summary>
    /// Lightning that leaves the hammer. The path is worked out once, from the game's synced random, so every
    /// computer gets the same one. The boxes along it are the game's own kind of explosion, which decides
    /// what happens to slimes, smoke, grenades, mines and missiles.
    /// </summary>
    internal sealed class Bolt : MonoUpdatable
    {
        private static readonly Fix Step = (Fix)2.4, SmallestKink = (Fix)0.12, BiggestKink = (Fix)0.5;
        private static readonly Fix CoilReach = (Fix)2.5, LongestLink = (Fix)45L, WaterDepth = (Fix)0.8;
        private static Bolt? template;

        private readonly List<Strike> arc = new List<Strike>(), links = new List<Strike>();
        private SimpleSparkNode? coilA, coilB;
        private Strike? coilLine;
        private LightningView? coilLook;
        private Fix age;
        private int owner;

        internal static void Fire(Vec2 from, Vec2 aim, Fix scale, int owner, int shooter, SpriteRenderer near)
        {
            if (template == null) template = CreateTemplate();
            Bolt bolt = FixTransform.InstantiateFixed(template, from);
            bolt.owner = owner;

            Path path = Trace(from, aim, scale, shooter);
            for (int i = 1; i < path.Points.Count; i++)
            {
                bolt.arc.Add(bolt.Box(path.Points[i - 1], path.Points[i], Tuning.Mjolnir.BoltWidth, scale, hurtsOwner: i > path.Bounce));
                More.Dome.Charge(path.Points[i - 1], path.Points[i]);
            }
            LightningView.Along(path.Points, (float)scale, (float)Tuning.Mjolnir.BoltTime + 0.12f, owner, near);
            if (path.Hit && !path.Hit.pp.fixTrans.gameObject.Is(Tag.Platform)) Effects.Shove(path.Hit, path.Direction, Tuning.Mjolnir.PushSpeed * scale);

            if (path.InWater) bolt.SpreadOnWater(path.End, scale, near);
            bolt.PowerCoils(path.Points, scale, near);
            AudioManager.Get().Play("lightning");
        }

        private static Bolt CreateTemplate()
        {
            var thing = new GameObject("Bolt");
            thing.transform.SetParent(AbilityRegistry.Shelf);
            thing.AddComponent<FixTransform>();
            var bolt = thing.AddComponent<Bolt>();
            bolt.HierarchyNumber = 1;
            return bolt;
        }

        private void Awake() => Updater.RegisterUpdatable(this);

        public override void Init() { }

        public override void UpdateSim(Fix dt)
        {
            bool frozen = GameTime.IsTimeStoppedFor(owner);
            foreach (Strike box in arc) box.SetDeadly(!frozen);
            foreach (Strike box in links) box.SetDeadly(!frozen);
            if (frozen) return;

            FollowCoils();
            age += dt;
            if (age >= Tuning.Mjolnir.BoltTime) End(arc);
            if (age >= Tuning.Mjolnir.LinkTime) End(links);
            if (arc.Count == 0 && links.Count == 0) Updater.DestroyFix(gameObject);
        }

        private static void End(List<Strike> boxes)
        {
            foreach (Strike box in boxes) box.End();
            boxes.Clear();
        }

        private Strike Box(Vec2 a, Vec2 b, Fix halfWidth, Fix scale, bool hurtsOwner)
        {
            Vec2 along = b - a;
            Fix length = Vec2.Magnitude(along);
            along = length > (Fix)0.01 ? along / length : Vec2.up;
            Strike box = Strike.Begin(this, Mjolnir.Name, owner, new Vec2(halfWidth, length * (Fix)0.5 / scale + halfWidth * (Fix)0.5), scale, Tuning.Mjolnir.PushSpeed);
            if (hurtsOwner) box.HurtsOwnerToo();
            box.Place((a + b) * (Fix)0.5, along, along);
            return box;
        }

        private sealed class Path
        {
            internal readonly List<Vec2> Points = new List<Vec2>();
            /// <summary>From this point on the bolt has bounced off a Shield and can hit whoever fired it.</summary>
            internal int Bounce = int.MaxValue;
            internal RaycastInformation Hit = RaycastInformation.Empty();
            internal Vec2 Direction;
            internal bool InWater;
            internal Vec2 End => Points[Points.Count - 1];
        }

        private static Path Trace(Vec2 from, Vec2 aim, Fix scale, int shooter)
        {
            var path = new Path { Direction = aim };
            path.Points.Add(from);
            Fix range = Tuning.Mjolnir.Range * scale, step = Step * scale;
            int steps = Mathf.Max(2, (int)(range / step));
            Fix lean = Luck.Between(-Tuning.Mjolnir.Arc, Tuning.Mjolnir.Arc);
            // Lean over during the first half, so the far end is where the random says.
            Vec2 turn = new Vec2(lean / (Fix)(steps / 2));
            Fix side = Luck.Coin() ? Fix.One : -Fix.One;

            int walls = LayerMask.GetMask("wall", "RigidBodyAffector", "Player") | (Constants.isSpaceLevel ? 0 : LayerMask.GetMask("Water"));
            for (int i = 0; i < steps; i++)
            {
                if (i < steps / 2) path.Direction = Vec2.ComplexMul(path.Direction, turn);
                BendNearHoles(path);
                side = -side;
                Vec2 way = Vec2.ComplexMul(path.Direction, new Vec2(side * Luck.Between(SmallestKink, BiggestKink)));

                RaycastInformation hit = FirstStop(path.End, way, step, walls, shooter);
                path.Points.Add(hit ? hit.nearPos : path.End + way * step);
                if (!hit) continue;

                if (hit.pp.fixTrans.GetComponent<Shield>() != null && path.Bounce == int.MaxValue)
                {
                    Vec2 normal = Vec2.NormalizedSafe(hit.nearPos - hit.pp.fixTrans.position);
                    Vec2 back = path.Direction - normal * (Vec2.Dot(path.Direction, normal) * (Fix)2L);
                    path.Direction = Vec2.Dot(back, normal) > Fix.Zero ? back : normal;
                    path.Bounce = path.Points.Count - 1;
                    shooter = hit.pp.instanceId;
                    turn = Vec2.right;
                    continue;
                }
                path.Hit = hit;
                path.InWater = hit.layer == LayerMask.NameToLayer("Water");
                break;
            }
            return path;
        }

        /// <summary>The bolt goes through slimes and loose things. Platforms, water, Shields and black holes stop it.</summary>
        private static RaycastInformation FirstStop(Vec2 from, Vec2 way, Fix length, LayerMask mask, int shooter)
        {
            foreach (RaycastInformation hit in Ray.All(from, way, length, mask, shooter))
            {
                GameObject thing = hit.pp.fixTrans.gameObject;
                if (hit.layer == LayerMask.NameToLayer("Player") && thing.GetComponent<Shield>() == null) continue;
                if (hit.layer == LayerMask.NameToLayer("RigidBodyAffector") && (thing.GetComponent<BlackHole>() == null || thing.Is(Tag.PushesAway))) continue;
                return hit;
            }
            return RaycastInformation.Empty();
        }

        private static void BendNearHoles(Path path)
        {
            var circles = DetPhysics.Get().circles;
            int holes = LayerMask.NameToLayer("RigidBodyAffector");
            for (int i = 0; i < circles.Length; i++)
            {
                PhysicsParent parent = circles.physicsParents[i];
                if (circles.colliders[i].layer != holes || !Colliders.Active(parent)) continue;
                var hole = parent.fixTrans.GetComponent<BlackHole>();
                if (hole == null) continue;
                Vec2 way = circles.colliders[i].center - path.End;
                Fix distance = Vec2.Magnitude(way), reach = circles.colliders[i].radius * hole.influenceRadiusMultiplier;
                if (distance >= reach || distance < (Fix)0.05) continue;
                Fix pull = Tuning.Mjolnir.HoleBend * (Fix.One - distance / reach);
                if (hole.gameObject.Is(Tag.PushesAway)) pull = -pull;
                path.Direction = Vec2.NormalizedSafe(path.Direction + way * (pull / distance));
            }
        }

        private void SpreadOnWater(Vec2 at, Fix scale, SpriteRenderer near)
        {
            Fix half = Tuning.Mjolnir.WaterSpread * scale;
            Vec2 left = new Vec2(at.x - half, at.y), right = new Vec2(at.x + half, at.y);
            links.Add(Box(left, right, WaterDepth, scale, hurtsOwner: false));
            LightningView.Along(new List<Vec2> { left, at, right }, (float)scale * 0.8f, (float)Tuning.Mjolnir.LinkTime, owner, near);
            Effects.WaterRing(at);
        }

        /// <summary>A coil without a partner gets linked to the nearest other lone coil for a moment.</summary>
        private void PowerCoils(List<Vec2> points, Fix scale, SpriteRenderer near)
        {
            var circles = DetPhysics.Get().circles;
            SimpleSparkNode? first = null, second = null;
            Fix best = CoilReach * CoilReach;
            for (int i = 0; i < circles.Length; i++)
            {
                SimpleSparkNode? coil = LoneCoil(circles.physicsParents[i]);
                if (coil == null) continue;
                for (int p = 1; p < points.Count; p++)
                {
                    Fix distance = Effects.DistanceToLineSquared(Tip(coil), points[p - 1], points[p]);
                    if (distance < best) { best = distance; first = coil; }
                }
            }
            if (first == null) return;
            best = LongestLink * LongestLink;
            for (int i = 0; i < circles.Length; i++)
            {
                SimpleSparkNode? coil = LoneCoil(circles.physicsParents[i]);
                if (coil == null || coil == first) continue;
                Fix distance = Vec2.SqrMagnitude(Tip(coil) - Tip(first));
                if (distance < best) { best = distance; second = coil; }
            }
            if (second == null) return;
            coilA = first;
            coilB = second;
            coilLine = Box(Tip(first), Tip(second), Tuning.Mjolnir.BoltWidth, Fix.One, hurtsOwner: true); // a coil's line spares nobody
            links.Add(coilLine);
            coilLook = LightningView.Along(new List<Vec2> { Tip(first), Tip(second) }, 1f, (float)Tuning.Mjolnir.LinkTime, owner, near);
            AudioManager.Get().Play("loadLightning");
        }

        /// <summary>Coils ride on platforms, so their line has to keep up. It breaks when one of them goes.</summary>
        private void FollowCoils()
        {
            if (coilLine == null) return;
            if (coilA == null || coilB == null || coilA.IsDestroyed || coilB.IsDestroyed || !coilA.gameObject.activeInHierarchy || !coilB.gameObject.activeInHierarchy)
            {
                coilLine.End();
                links.Remove(coilLine);
                coilLine = null;
                if (coilLook != null) Destroy(coilLook.gameObject);
                return;
            }
            Vec2 a = Tip(coilA), b = Tip(coilB), along = Vec2.NormalizedSafe(b - a);
            coilLine.Place((a + b) * (Fix)0.5, along, along);
            if (coilLook != null) coilLook.Move((Vector2)a, (Vector2)b);
        }

        private static SimpleSparkNode? LoneCoil(PhysicsParent parent)
        {
            if (!Colliders.Active(parent) || parent.fixTrans == null || parent.fixTrans.gameObject.layer != LayerMask.NameToLayer("NonLethalTerrain")) return null;
            return parent.fixTrans.GetComponent<SimpleSparkNode>();
        }

        private static Vec2 Tip(SimpleSparkNode coil)
        {
            var place = coil.GetComponent<FixTransform>();
            return place.position + place.up * (coil.hitBoxOffsetY * place.Scale);
        }
    }
}
