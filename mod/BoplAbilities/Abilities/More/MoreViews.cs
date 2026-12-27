using System.Collections.Generic;
using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities.More
{
    // Everything in this file is only for show.

    /// <summary>Draws something round that was thrown, with a few drops behind it.</summary>
    internal sealed class BallView : MonoBehaviour
    {
        internal enum Spin { Along, Round }

        public Spin spin;
        public Color drops;
        private Thrown thrown = null!;
        private SpriteRenderer look = null!;
        private Transform ball = null!;
        private float untilDrop, turned;
        private Vector2? last;

        internal static void AddTo(GameObject template, Sprite picture, Spin spin, Color? drops)
        {
            // The game's own picture is hidden, not empty: it says how to sort ours, and black holes break it into bits.
            var look = template.GetComponent<SpriteRenderer>();
            look.sprite = picture;
            look.enabled = false;
            Parts.Picture(template, "Ball", picture, look, 1);
            var view = template.AddComponent<BallView>();
            view.spin = spin;
            view.drops = drops ?? Color.clear;
        }

        private void Awake()
        {
            thrown = GetComponent<Thrown>();
            look = GetComponent<SpriteRenderer>();
            ball = transform.Find("Ball");
        }

        private void LateUpdate()
        {
            var speed = (Vector2)thrown.Speed;
            if (GameTime.IsTimeStopped()) return;
            if (spin == Spin.Along) ball.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(speed.y, speed.x) * Mathf.Rad2Deg);
            else ball.rotation = Quaternion.Euler(0f, 0f, turned -= speed.x * 9f * Time.deltaTime);
            Vector2 here = transform.position, from = last ?? here;
            last = here;
            if (drops.a <= 0f || speed.sqrMagnitude < 60f || (here - from).sqrMagnitude > 25f) return;
            // One drop after the other along the way, so it's a tail at any speed.
            float size = (float)thrown.Scale, gap = 0.62f * size, long_ = (here - from).magnitude;
            untilDrop -= long_;
            if (untilDrop > 0f) return;
            Puffs tail = Puffs.Begin("Drop", 0.3f);
            for (int i = 0; untilDrop <= 0f && i < 6; i++, untilDrop += gap)
                tail.Add(Artwork.Dot, Vector2.Lerp(here, from, Mathf.Clamp01(-untilDrop / Mathf.Max(0.001f, long_))) + Random.insideUnitCircle * 0.12f * size, speed * 0.06f, new Color(drops.r, drops.g, drops.b, 0.9f), Random.Range(0.8f, 1f) * size, 0f, look, 0);
            if (untilDrop <= 0f) untilDrop = gap;
        }
    }

    /// <summary>Two arrows that jump over each other from place to place, and a swirl at both ends.</summary>
    internal sealed class SwapFlash : MonoBehaviour
    {
        private const float Life = 0.45f;
        private const int Points = 18;
        private static readonly Color Violet = new Color32(0xB4, 0x6C, 0xFF, 255), Mint = new Color32(0x5C, 0xF0, 0xD0, 255);
        private readonly SpriteRenderer[] swirls = new SpriteRenderer[2], tips = new SpriteRenderer[2];
        private readonly LineRenderer[] edges = new LineRenderer[2], lines = new LineRenderer[2];
        private Vector2 a, b;
        private float age, size;

        internal static void Show(Vector2 a, Vector2 b, float size, SpriteRenderer near)
        {
            var thing = new GameObject("Swap");
            var flash = thing.AddComponent<SwapFlash>();
            flash.size = size; flash.a = a; flash.b = b;
            for (int i = 0; i < 2; i++)
            {
                Color tone = i == 0 ? Violet : Mint;
                flash.edges[i] = Parts.Line(thing, "Edge", Points, AnimationCurve.Linear(0f, 0.35f, 1f, 1f), near, 5);
                flash.edges[i].startColor = flash.edges[i].endColor = Color.black;
                flash.lines[i] = Parts.Line(thing, "Line", Points, AnimationCurve.Linear(0f, 0.35f, 1f, 1f), near, 6);
                flash.lines[i].startColor = flash.lines[i].endColor = tone;
                flash.tips[i] = Parts.Picture(thing, "Tip", Artwork.ArrowTip, near, 7);
                flash.swirls[i] = Parts.Picture(thing, "Swirl", Artwork.Swirl, near, 8);
                flash.swirls[i].transform.position = i == 0 ? a : b;
                flash.tips[i].color = flash.swirls[i].color = tone;
                Puffs.Begin("Swap puff", 0.4f).Add(Artwork.Smoke, i == 0 ? a : b, Vector2.zero, Color.Lerp(tone, Color.white, 0.55f), 2.2f * size, 4f * size, near, 4);
            }
            flash.LateUpdate();
        }

        /// <summary>Along a bow from one place to the other. The two bows bend to different sides.</summary>
        private Vector2 Bow(int which, float t)
        {
            Vector2 from = which == 0 ? a : b, to = which == 0 ? b : a, way = to - from;
            Vector2 side = new Vector2(-way.y, way.x) * 0.22f;
            return Vector2.Lerp(from, to, t) + side * (4f * t * (1f - t));
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            float t = age / Life;
            if (t >= 1f) { Destroy(gameObject); return; }
            float head = Mathf.Clamp01(t * 2.2f), tail = Mathf.Clamp01(t * 2.2f - 1f);
            for (int i = 0; i < 2; i++)
            {
                swirls[i].transform.localScale = Vector3.one * size * Mathf.Lerp(1.1f, 2.1f, Mathf.Sqrt(t));
                swirls[i].transform.rotation = Quaternion.Euler(0f, 0f, (i == 0 ? 1f : -1f) * age * 900f);
                Color c = swirls[i].color; c.a = 1f - t * t * t; swirls[i].color = c;
                for (int p = 0; p < Points; p++)
                {
                    Vector3 at = Bow(i, Mathf.Lerp(tail, head, p / (Points - 1f)));
                    lines[i].SetPosition(p, at);
                    edges[i].SetPosition(p, at);
                }
                lines[i].widthMultiplier = 0.5f * size;
                edges[i].widthMultiplier = 0.82f * size;
                Vector2 way = Bow(i, Mathf.Min(1f, head + 0.02f)) - Bow(i, head - 0.04f);
                tips[i].transform.position = Bow(i, head);
                tips[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                tips[i].transform.localScale = Vector3.one * 1.25f * size;
                lines[i].enabled = edges[i].enabled = tips[i].enabled = tail < 0.96f;
            }
        }
    }

    /// <summary>While the button is held: arrows along the way back, and where you'd be a pale you with a clock around it.</summary>
    internal sealed class RewindView : MonoBehaviour
    {
        private const int Dots = 24;
        private static readonly Color Green = new Color32(0x5D, 0xE8, 0x7E, 255);
        private Rewind rewind = null!;
        private SpriteRenderer clock = null!, hand = null!, self = null!;
        private readonly SpriteRenderer[] dots = new SpriteRenderer[Dots];
        private readonly List<Vector2> way = new List<Vector2>();

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            GameObject holder = Parts.Child(template, "Way back");
            Parts.Picture(holder, "Clock", Artwork.Clock, look, 4).color = Green;
            Parts.Picture(holder, "Hand", Artwork.ClockHand, look, 6);
            Parts.Picture(holder, "Self", Artwork.Dot, look, 5);
            for (int i = 0; i < Dots; i++) Parts.Picture(holder, "Arrow", Artwork.ArrowTip, look, 3);
            holder.AddComponent<RewindView>();
        }

        private void Awake()
        {
            rewind = GetComponentInParent<Rewind>();
            clock = transform.GetChild(0).GetComponent<SpriteRenderer>();
            hand = transform.GetChild(1).GetComponent<SpriteRenderer>();
            self = transform.GetChild(2).GetComponent<SpriteRenderer>();
            for (int i = 0; i < Dots; i++) dots[i] = transform.GetChild(i + 3).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            transform.rotation = Quaternion.identity;
            Vector3 parent = transform.parent.lossyScale;
            transform.localScale = new Vector3(1f / parent.x, 1f / parent.y, 1f); // the slime may be mirrored or grown
            float size = Mathf.Abs(parent.y);
            bool on = !rewind.Fired && Memory.Current != null;
            way.Clear();
            if (on) Memory.Current!.Way(rewind.Slime, way);
            on &= way.Count > 2;
            Vector2 pick = default;
            on = on && rewind.Target(out pick);
            clock.enabled = hand.enabled = self.enabled = on;
            for (int i = 0; i < Dots; i++)
            {
                // Evenly over the whole way, pointing to where it goes back to.
                float at = (i + 0.5f) / Dots * (way.Count - 1);
                int step = (int)at;
                dots[i].enabled = on && step + 1 < way.Count && (way[step + 1] - way[step]).sqrMagnitude > 0.05f;
                if (!dots[i].enabled) continue;
                Vector2 to = way[step + 1] - way[step];
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f - i * 0.8f);
                dots[i].transform.position = Vector2.Lerp(way[step], way[step + 1], at - step);
                dots[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
                dots[i].transform.localScale = Vector3.one * (0.5f + 0.25f * wave) * size;
                dots[i].color = new Color(Green.r, Green.g, Green.b, 0.55f + 0.45f * wave);
            }
            if (!on) return;
            if (Pose.Idle(rewind) is Sprite idle) { self.sprite = idle; self.sharedMaterial = rewind.GetComponent<SpriteRenderer>().sharedMaterial; }
            clock.transform.position = hand.transform.position = self.transform.position = pick;
            clock.transform.localScale = hand.transform.localScale = Vector3.one * (1.9f + 0.07f * Mathf.Sin(Time.time * 12f)) * size;
            self.transform.localScale = Vector3.one * size;
            self.color = new Color(1f, 1f, 1f, 0.75f);
            hand.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 520f);
        }

        /// <summary>Copies of the slime all along the way, and a clock that opens at one end and shuts at the other.</summary>
        internal static void Leave(Vector2 from, Vector2 to, float size, SpriteRenderer slime, List<Vector2> way)
        {
            Puffs trail = Puffs.Begin("Rewind", 0.6f);
            for (int i = 0; i < 7; i++)
            {
                Vector2 at = way.Count > 7 ? way[i * (way.Count - 1) / 7] : Vector2.Lerp(from, to, i / 7f);
                trail.Add(slime.sprite, at, Vector2.zero, new Color(Green.r, Green.g, Green.b, 0.35f + i * 0.09f), size, size * 0.85f, slime, 1);
            }
            Puffs ring = Puffs.Begin("Snap shut", 0.4f);
            ring.Add(Artwork.Clock, from, Vector2.zero, Green, 0.8f * size, 3.6f * size, slime, 6);
            ring.Add(Artwork.Clock, to, Vector2.zero, Green, 2.8f * size, 1f * size, slime, 6);
            for (int i = 0; i < 6; i++) ring.Add(Artwork.Star, to, Quaternion.Euler(0f, 0f, i * 60f + 15f) * Vector2.right * 9f * size, Color.white, 1f * size, 0.2f * size, slime, 7);
        }
    }

    /// <summary>Looks like the slime that made it, and squashes and stretches as it hops.</summary>
    internal sealed class DecoyView : MonoBehaviour
    {
        private DecoySlime decoy = null!;
        private SpriteRenderer look = null!;
        private Transform copy = null!;
        private float squash, lastY;

        internal static void AddTo(GameObject template)
        {
            template.GetComponent<SpriteRenderer>().enabled = false;
            Parts.Child(template, "Copy").AddComponent<SpriteRenderer>();
            template.AddComponent<DecoyView>();
        }

        private void Awake()
        {
            decoy = GetComponent<DecoySlime>();
            copy = transform.Find("Copy");
            look = copy.GetComponent<SpriteRenderer>();
        }

        internal void Wear(SlimeController slime)
        {
            SpriteRenderer body = slime.GetPlayerSprite();
            look.sprite = Pose.Idle(slime);
            look.sharedMaterial = body.sharedMaterial;
            look.sortingLayerID = body.sortingLayerID;
            look.sortingOrder = body.sortingOrder;
        }

        private void LateUpdate()
        {
            var speed = (Vector2)decoy.Speed;
            if (lastY < -4f && speed.y > 4f) squash = 1f;
            lastY = speed.y;
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 6f);
            float stretch = Mathf.Clamp(Mathf.Abs(speed.y) * 0.009f, 0f, 0.18f) - squash * 0.25f;
            copy.rotation = Quaternion.identity;
            copy.localPosition = new Vector3(0f, 0.12f, 0f);
            copy.localScale = new Vector3((speed.x < 0f ? 1f : -1f) * (1f - stretch), 1f + stretch, 1f);
        }
    }

    /// <summary>The turret: a foot on the platform and a head in its owner's colour, with an eye that never lets go of you.</summary>
    internal sealed class SentryView : MonoBehaviour
    {
        private const int Dashes = 14;
        private SentryGun gun = null!;
        private Transform foot = null!, barrel = null!, eye = null!, pupil = null!;
        private SpriteRenderer body = null!, white = null!;
        private Renderer[] parts = null!;
        private readonly SpriteRenderer[] dashes = new SpriteRenderer[Dashes];
        private float kick;
        private int shots;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Foot", Artwork.SentryFoot, like, -4);
            GameObject barrel = Parts.Picture(template, "Barrel", Artwork.SentryGun, like, -3).gameObject;
            Parts.Picture(barrel, "Body", Artwork.SentryBody, like, -2);
            Parts.Picture(barrel, "Shade", Artwork.SentryShade, like, -1);
            Parts.Picture(template, "Eye", Artwork.SentryEye, like, 0);
            Parts.Picture(template, "Pupil", Artwork.SentryPupil, like, 1);
            for (int i = 0; i < Dashes; i++) Parts.Picture(template, "Dash", i == Dashes - 1 ? Artwork.Ripple : Artwork.Dot, like, 2);
            template.AddComponent<SentryView>();
        }

        private void Awake()
        {
            gun = GetComponent<SentryGun>();
            foot = transform.Find("Foot"); barrel = transform.Find("Barrel"); eye = transform.Find("Eye"); pupil = transform.Find("Pupil");
            body = barrel.GetChild(0).GetComponent<SpriteRenderer>();
            white = eye.GetComponent<SpriteRenderer>();
            parts = new Renderer[] { foot.GetComponent<SpriteRenderer>(), barrel.GetComponent<SpriteRenderer>(), body, barrel.GetChild(1).GetComponent<SpriteRenderer>(), white, pupil.GetComponent<SpriteRenderer>() };
            for (int i = 0; i < Dashes; i++) (dashes[i] = transform.GetChild(4 + i).GetComponent<SpriteRenderer>()).enabled = false;
            foreach (Renderer part in parts) part.enabled = false;
        }

        private void LateUpdate()
        {
            bool on = !gun.Hidden && gun.Age > 0f;
            foreach (Renderer part in parts) part.enabled = on;
            float size = Mathf.Abs(transform.lossyScale.y), grow = Mathf.Min(1f, gun.Age / 0.18f);
            grow *= 1f + 0.25f * Mathf.Exp(-gun.Age * 7f) * Mathf.Sin(gun.Age * 30f);
            if (shots != gun.Shots) { shots = gun.Shots; kick = 1f; }
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 6f);
            Vector2 up = (Vector2)gun.Up, way = (Vector2)gun.Pointing;
            foot.rotation = Quaternion.FromToRotation(Vector3.up, up);
            foot.position = transform.position - (Vector3)up * 0.05f * size;
            foot.localScale = new Vector3(1f + 0.1f * kick, 1f - 0.14f * kick, 1f) * grow;
            float turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, now = barrel.eulerAngles.z;
            barrel.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(now, turn, 1f - Mathf.Exp(-18f * Time.deltaTime)));
            barrel.localScale = new Vector3(1f, way.x < 0f ? -1f : 1f, 1f) * grow;
            barrel.position = transform.position - (Vector3)way * kick * 0.4f * size;
            // It squints while it takes aim, and blinks when its time is nearly up.
            bool blink = gun.Left < 2f && Mathf.Repeat(gun.Left, 0.3f) < 0.13f;
            body.color = blink ? Color.white : TeamColor(gun.Owner);
            float open = Mathf.Lerp(1f, 0.62f, gun.Locked) * (Mathf.Repeat(gun.Age, 2.3f) < 0.1f ? 0.15f : 1f);
            eye.position = barrel.position + (Vector3)(way * 0.25f + up * 0.1f) * size;
            pupil.position = eye.position + (Vector3)way * 0.21f * size;
            eye.localScale = pupil.localScale = new Vector3(1f, open, 1f) * grow;
            white.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), gun.Locked);

            bool aims = on && gun.Locked > 0f;
            float far = aims ? (float)gun.Reach : 0f, from = 2.7f * size;
            for (int i = 0; i < Dashes; i++)
            {
                dashes[i].enabled = aims && far > from + 1f;
                if (!dashes[i].enabled) continue;
                bool end = i == Dashes - 1;
                float out_ = end ? far : from + (i + Mathf.Repeat(Time.time * 4f, 1f)) * 1.9f * size;
                if (!end && out_ > far - 1.2f * size) { dashes[i].enabled = false; continue; }
                dashes[i].transform.position = transform.position + (Vector3)way * out_;
                dashes[i].transform.localScale = Vector3.one * (end ? Mathf.Lerp(4.2f, 2.4f, gun.Locked) : 0.55f) * size;
                dashes[i].color = new Color(1f, 0.28f, 0.22f, (end ? 1f : 0.9f) * Mathf.Clamp01(gun.Locked * 3f));
            }
        }

        internal static Color TeamColor(int player)
        {
            Player? owner = PlayerHandler.Get().GetPlayer(player);
            return owner?.Color != null && owner.Color.HasProperty("_ShadowColor") ? owner.Color.GetColor("_ShadowColor") : Color.white;
        }
    }

    /// <summary>A glowing ball with a tail.</summary>
    internal sealed class BoltView : MonoBehaviour
    {
        private SentryBolt bolt = null!;
        private Transform glow = null!;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Glow", Artwork.Bolt, like, 4);
            template.AddComponent<BoltView>();
        }

        private void Awake() { bolt = GetComponent<SentryBolt>(); glow = transform.GetChild(0); }

        private void LateUpdate()
        {
            var way = (Vector2)bolt.Way;
            glow.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            float beat = 1f + 0.1f * Mathf.Sin(Time.time * 40f);
            glow.localScale = new Vector3(beat, 2f - beat, 1f);
        }
    }

    /// <summary>The dark suit over the slime. Its lines light up once it has taken a hit.</summary>
    internal sealed class SuitView : MonoBehaviour
    {
        private Payback payback = null!;
        private SpriteRenderer slime = null!, suit = null!, lines = null!, ring = null!;
        private Sprite? idle;
        private bool clawed;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            Parts.Picture(template, "Suit", Artwork.Suit, look, 1);
            Parts.Picture(template, "Lines", Artwork.SuitLines, look, 2);
            Parts.Picture(template, "Ring", Artwork.Ripple, look, 3);
            template.GetComponent<SpriteAnimator>().enabled = false;
            template.AddComponent<SuitView>();
        }

        private void Awake()
        {
            payback = GetComponent<Payback>();
            slime = GetComponent<SpriteRenderer>();
            suit = transform.Find("Suit").GetComponent<SpriteRenderer>();
            lines = transform.Find("Lines").GetComponent<SpriteRenderer>();
            ring = transform.Find("Ring").GetComponent<SpriteRenderer>();
        }


        private void LateUpdate()
        {
            float on = Mathf.Min(1f, payback.Age / 0.08f), hot = payback.Hit ? 1f : 0.35f + 0.25f * Mathf.Sin(Time.time * 12f);
            Pose.Face(payback, transform);
            if (idle == null) idle = Pose.Idle(payback);
            if (idle != null) slime.sprite = idle;
            suit.color = new Color(1f, 1f, 1f, on * slime.color.a);
            lines.color = Color.Lerp(new Color(0.72f, 0.48f, 1f, on), Color.white, payback.Hit ? 0.7f : 0f) * new Color(1f, 1f, 1f, hot);
            // A ring that closes in while you wait and bursts out when it's paid back.
            float left = Mathf.Clamp01(1f - payback.Age / (float)Tuning.Payback.Lasts);
            ring.transform.localScale = Vector3.one * (payback.Hit ? 3f + 22f * payback.SinceHit : 3f + 2.2f * left);
            ring.color = new Color(0.78f, 0.56f, 1f, payback.Hit ? Mathf.Clamp01(1.2f - payback.SinceHit * 3f) : 0.6f + 0.4f * (1f - left));
            bool now = payback.Hit && payback.SinceHit >= (float)Tuning.Payback.Delay;
            if (now && !clawed)
            {
                // Three scratches to both sides, as wide as the blast reaches.
                float size = Mathf.Abs(transform.lossyScale.y) * payback.Power;
                Puffs claws = Puffs.Begin("Claws", 0.38f);
                for (int side = -1; side <= 1; side += 2) claws.Add(Artwork.Claws, (Vector2)transform.position + new Vector2(side * 2.4f, 0.4f) * size, new Vector2(side * 9f, 0f) * size, new Color(0.88f, 0.76f, 1f), 1.3f * size, 1.9f * size, slime, 9);
            }
            clawed = now;
        }
    }

    /// <summary>A pale slime with a glow that leaves copies of itself behind.</summary>
    internal sealed class GhostView : MonoBehaviour
    {
        private static readonly Color Pale = new Color(0.62f, 0.95f, 1f, 1f);
        private Phase phase = null!;
        private SpriteRenderer slime = null!, veil = null!;
        private Sprite? idle;
        private float untilCopy;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            Parts.Picture(template, "Veil", Artwork.Veil, look, 1);
            template.GetComponent<SpriteAnimator>().enabled = false;
            template.AddComponent<GhostView>();
        }

        private void Awake()
        {
            phase = GetComponent<Phase>();
            slime = GetComponent<SpriteRenderer>();
            veil = transform.Find("Veil").GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => untilCopy = 0f;

        private void LateUpdate()
        {
            Pose.Face(phase, transform);
            if (idle == null) idle = Pose.Idle(phase);
            if (idle != null) slime.sprite = idle;
            float seen = slime.color.a, blink = phase.Left < 0.3f && Mathf.Repeat(phase.Left, 0.12f) < 0.05f ? 1f : 0.82f;
            slime.color = new Color(1f, 1f, 1f, blink * seen);
            veil.color = new Color(1f, 1f, 1f, seen);
            // The hem of a ghost is never still.
            veil.transform.localScale = new Vector3(1.24f + 0.05f * Mathf.Sin(Time.time * 13f), 1.26f + 0.08f * Mathf.Sin(Time.time * 9f), 1f);
            untilCopy -= Time.deltaTime;
            if (untilCopy > 0f || seen < 0.5f) return;
            untilCopy = 0.05f;
            float size = Mathf.Abs(transform.lossyScale.y);
            Puffs.Begin("Ghost", 0.35f).Add(Artwork.Veil, transform.position, Vector2.zero, new Color(Pale.r, Pale.g, Pale.b, 0.8f), size * 1.15f, size * 0.6f, slime, -1);
        }

        /// <summary>A big ghost that bursts out of the place, and a ring if it scared somebody.</summary>
        internal static void Boo(Vector2 at, float reach, bool scared, SpriteRenderer near)
        {
            Puffs.Begin("Boo", 0.3f).Add(Artwork.Veil, at, Vector2.up * 3f, new Color(1f, 1f, 1f, scared ? 1f : 0.7f), 0.9f, scared ? 2.1f : 1.4f, near, 5);
            if (scared) Puffs.Begin("Boo ring", 0.3f).Add(Artwork.Ripple, at, Vector2.zero, Pale, 1f, reach * 2f, near, 4);
        }
    }

    /// <summary>For forms that look like the slime itself instead of holding something.</summary>
    internal static class Pose
    {
        /// <summary>For abilities that keep the slime as it is. Without it they'd show the gun of the ability they are built from.</summary>
        internal static void Stay(CustomAbility form)
        {
            if (Idle(form) is Sprite idle) form.GetComponent<SpriteRenderer>().sprite = idle;
        }

        internal static Sprite? Idle(CustomAbility form)
        {
            SlimeController? slime = form.GetComponent<Ability>().GetSlimeController();
            return slime == null ? null : Idle(slime);
        }

        internal static Sprite Idle(SlimeController slime)
        {
            SpriteFrame[] frames = slime.animData.GetAnimation("idle");
            return frames.Length > 0 ? frames[0].sprite : slime.GetPlayerSprite().sprite;
        }

        /// <summary>The slime is drawn looking left.</summary>
        internal static void Face(CustomAbility form, Transform body)
        {
            Vector3 scale = body.localScale;
            scale.x = Mathf.Abs(scale.x) * (Vector2.Dot((Vector2)form.Aim, body.right) >= 0f ? -1f : 1f);
            body.localScale = scale;
        }
    }

    /// <summary>A big cloud with a bad temper. Rain falls out of it, and it goes dark and shakes before it strikes.</summary>
    internal sealed class CloudView : MonoBehaviour
    {
        private const int Drops = 12;
        private const float Big = 1.9f;
        private Cloud cloud = null!;
        private SpriteRenderer look = null!, dark = null!, ring = null!;
        private LineRenderer hint = null!;
        private readonly SpriteRenderer[] rain = new SpriteRenderer[Drops];
        private float age, jolt;
        private int left = -1;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Cloud", Artwork.Cloud, like, 30);
            Parts.Picture(template, "Dark", Artwork.CloudDark, like, 31);
            Parts.Line(template, "Hint", 2, AnimationCurve.Constant(0f, 1f, 1f), like, -4);
            Parts.Picture(template, "Ring", Artwork.GroundRing, like, -3);
            for (int i = 0; i < Drops; i++) Parts.Picture(template, "Rain", Artwork.RainDrop, like, 3);
            template.AddComponent<CloudView>();
        }

        private void Awake()
        {
            cloud = GetComponent<Cloud>();
            look = transform.GetChild(0).GetComponent<SpriteRenderer>();
            dark = transform.GetChild(1).GetComponent<SpriteRenderer>();
            hint = transform.GetChild(2).GetComponent<LineRenderer>();
            ring = transform.GetChild(3).GetComponent<SpriteRenderer>();
            for (int i = 0; i < Drops; i++) (rain[i] = transform.GetChild(4 + i).GetComponent<SpriteRenderer>()).enabled = false;
            hint.enabled = ring.enabled = false;
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            if (left != cloud.StrikesLeft) { if (left > 0) jolt = 1f; left = cloud.StrikesLeft; }
            jolt = Mathf.MoveTowards(jolt, 0f, Time.deltaTime * 5f);
            float grow = Mathf.Min(1f, age / 0.25f), charge = cloud.Charge, shake = charge > 0.55f ? Mathf.Sin(Time.time * 70f) * 0.09f * charge : 0f;
            float size = Big * cloud.Size * grow * (left == 0 ? Mathf.Lerp(0.8f, 1f, jolt) : 1f);
            float puff = 0.05f * Mathf.Sin(age * 3f) + 0.1f * charge - 0.16f * jolt;
            look.transform.localScale = dark.transform.localScale = new Vector3(1f + puff, 1f - puff * 0.6f, 1f) * size;
            look.transform.localPosition = dark.transform.localPosition = new Vector3(shake, 0.12f * Mathf.Sin(age * 2.2f) + 0.3f * size, 0f);
            float fade = left == 0 ? Mathf.Clamp01(jolt * 1.6f) : 1f;
            look.color = new Color(1f, 1f, 1f, fade);
            dark.color = new Color(1f, 1f, 1f, fade * charge);
            bool here = cloud.Waiting;
            var below = (Vector2)cloud.Below;
            hint.enabled = ring.enabled = here && charge > 0.05f;
            hint.SetPosition(0, transform.position);
            hint.SetPosition(1, below);
            hint.widthMultiplier = 1.3f * cloud.Size;
            hint.startColor = new Color(1f, 0.97f, 0.7f, 0.08f + 0.2f * charge);
            hint.endColor = new Color(1f, 0.97f, 0.7f, 0.1f + 0.4f * charge);
            ring.transform.position = below;
            ring.transform.localScale = new Vector3(1f, 0.8f, 1f) * Mathf.Lerp(2.6f, 1.1f, charge) * cloud.Size;
            ring.color = new Color(1f, 0.93f, 0.45f, charge);
            float deep = transform.position.y - below.y;
            for (int i = 0; i < Drops; i++)
            {
                float run = Mathf.Repeat(age * 26f / Mathf.Max(6f, deep) + i * 0.618f, 1f);
                rain[i].enabled = here && left > 0 && deep > 1.5f;
                rain[i].transform.position = new Vector3(transform.position.x + ((i + 0.5f) / Drops - 0.5f) * 3.5f * size, transform.position.y - run * deep, 0f);
                rain[i].transform.localScale = Vector3.one * 1.25f * cloud.Size;
                rain[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Sin(run * Mathf.PI) * 3f));
            }
        }
    }

    /// <summary>A target on the ground for each rocket, and a thin line down to it. It goes out when its rocket is on the way.</summary>
    internal sealed class MarksView : MonoBehaviour
    {
        private const int Most = 30;
        private Volley volley = null!;
        private readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
        private SpriteRenderer like = null!;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer near = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Mark", Artwork.Target, near, 2);
            template.AddComponent<MarksView>();
        }

        private void Awake()
        {
            volley = GetComponent<Volley>();
            like = transform.GetChild(0).GetComponent<SpriteRenderer>();
            like.enabled = false;
        }

        private void LateUpdate()
        {
            if (volley.Age <= 0f) return;
            int all = Mathf.Min(Tuning.RocketRain.Rockets, Most);
            while (marks.Count < all)
            {
                SpriteRenderer mark = Instantiate(like, transform);
                mark.transform.position = ColumnView.Lands(volley.X(marks.Count));
                marks.Add(mark);
            }
            for (int i = 0; i < marks.Count; i++)
            {
                float t = Mathf.Clamp01((volley.Age - i * 0.03f) / 0.15f), gone = i < volley.Sent ? 0.55f : 1f;
                marks[i].enabled = t > 0f;
                marks[i].transform.localScale = new Vector3(1f, 1f, 1f) * volley.Half * Mathf.Lerp(1.8f, 1f, t) * (1f + 0.07f * Mathf.Sin(Time.time * 22f + i));
                marks[i].color = new Color(1f, 1f, 1f, t * gone);
            }
        }
    }

    /// <summary>A stubby rocket with a flame and a thick trail of smoke.</summary>
    internal sealed class RocketView : MonoBehaviour
    {
        private const float Big = 1.7f;
        private Rocket rocket = null!;
        private Transform look = null!, flame = null!;
        private float untilPuff, born;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Rocket", Artwork.Rocket, like, 9);
            Parts.Picture(template, "Flame", Artwork.Flame, like, 8);
            template.AddComponent<RocketView>();
        }

        private void Awake() { rocket = GetComponent<Rocket>(); look = transform.GetChild(0); flame = transform.GetChild(1); born = Random.value * 6f; }

        private void LateUpdate()
        {
            float size = rocket.Size * Big, down = rocket.Rising ? -1f : 1f;
            Quaternion turn = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(Time.time * 30f + born) + (rocket.Rising ? 180f : 0f));
            look.rotation = flame.rotation = turn;
            // The nose is where the rocket is, so it doesn't stick in the ground.
            look.position = transform.position + turn * new Vector3(0f, 0.95f * size, 0f);
            look.localScale = Vector3.one * size;
            flame.position = look.position + turn * new Vector3(0f, 0.95f * size, 0f);
            flame.localScale = new Vector3(1.15f, 1.3f + 0.45f * Mathf.Sin(Time.time * 50f), 1f) * size;
            untilPuff -= Time.deltaTime;
            if (untilPuff > 0f || GameTime.IsTimeStopped()) return;
            untilPuff = 0.03f;
            Puffs.Begin("Rocket smoke", 0.5f).Add(Artwork.Smoke, (Vector2)transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 2.7f * down) * size, new Vector2(Random.Range(-1.5f, 1.5f), 2f * down), Color.white, 0.55f * size, 1.15f * size, look.GetComponent<SpriteRenderer>(), -3);
        }
    }

    /// <summary>While the button is held: where the rockets would come down. Only the player at this computer sees it.</summary>
    internal sealed class SpotsView : MonoBehaviour
    {
        private const int Most = 9;
        private RocketRain rain = null!;
        private readonly SpriteRenderer[] spots = new SpriteRenderer[Most];

        internal static void AddTo(GameObject template)
        {
            GameObject holder = Parts.Child(template, "Spots");
            for (int i = 0; i < Most; i++) Parts.Picture(holder, "Spot", Artwork.Target, template.GetComponent<SpriteRenderer>(), 2);
            holder.AddComponent<SpotsView>();
        }

        private void Awake()
        {
            rain = GetComponentInParent<RocketRain>();
            for (int i = 0; i < Most; i++) spots[i] = transform.GetChild(i).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            transform.rotation = Quaternion.identity;
            Vector3 parent = transform.parent.lossyScale;
            transform.localScale = new Vector3(1f / parent.x, 1f / parent.y, 1f);
            int all = Mathf.Min(Tuning.RocketRain.Rockets, Most);
            bool on = !rain.Fired && rain.Here;
            float middle = on ? (float)rain.Middle : 0f, gap = on ? (float)rain.Gap : 0f;
            for (int i = 0; i < Most; i++)
            {
                spots[i].enabled = on && i < all;
                if (!spots[i].enabled) continue;
                spots[i].transform.position = ColumnView.Lands(middle + (i - (all - 1) * 0.5f) * gap);
                spots[i].transform.localScale = Vector3.one * Mathf.Min(1.5f * Mathf.Abs(parent.y), gap * 0.55f);
                spots[i].color = new Color(1f, 1f, 1f, 0.75f);
            }
        }
    }
}
