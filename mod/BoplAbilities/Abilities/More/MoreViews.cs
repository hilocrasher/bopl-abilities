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
            untilDrop -= Time.deltaTime;
            if (drops.a <= 0f || untilDrop > 0f || speed.sqrMagnitude < 60f) return;
            untilDrop = 0.03f;
            float size = (float)thrown.Scale;
            Puffs.Begin("Drop", 0.32f).Add(Artwork.Dot, (Vector2)transform.position + Random.insideUnitCircle * 0.3f * size, speed * 0.1f, new Color(drops.r, drops.g, drops.b, 0.75f), 0.75f * size, 0f, look, 0);
        }
    }

    /// <summary>Two swirls and a line of light between two places that were swapped.</summary>
    internal sealed class SwapFlash : MonoBehaviour
    {
        private const float Life = 0.35f;
        private static readonly Color Violet = new Color32(0xB4, 0x6C, 0xFF, 255), Mint = new Color32(0x5C, 0xF0, 0xD0, 255);
        private readonly SpriteRenderer[] swirls = new SpriteRenderer[2];
        private LineRenderer line = null!;
        private float age, size;

        internal static void Show(Vector2 a, Vector2 b, float size, SpriteRenderer near)
        {
            var thing = new GameObject("Swap");
            var flash = thing.AddComponent<SwapFlash>();
            flash.size = size;
            for (int i = 0; i < 2; i++)
            {
                flash.swirls[i] = Parts.Picture(thing, "Swirl", Artwork.Swirl, near, 7);
                flash.swirls[i].transform.position = i == 0 ? a : b;
                flash.swirls[i].color = i == 0 ? Violet : Mint;
            }
            flash.line = Parts.Line(thing, "Line", 2, AnimationCurve.Constant(0f, 1f, 1f), near, 5);
            flash.line.SetPosition(0, a);
            flash.line.SetPosition(1, b);
            flash.LateUpdate();
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            float t = age / Life;
            if (t >= 1f) { Destroy(gameObject); return; }
            for (int i = 0; i < 2; i++)
            {
                swirls[i].transform.localScale = Vector3.one * size * Mathf.Lerp(0.5f, 1.7f, Mathf.Sqrt(t));
                swirls[i].transform.rotation = Quaternion.Euler(0f, 0f, (i == 0 ? 1f : -1f) * age * 900f);
                Color c = swirls[i].color; c.a = 1f - t * t; swirls[i].color = c;
            }
            line.widthMultiplier = 0.55f * size * (1f - t);
            line.startColor = new Color(Violet.r, Violet.g, Violet.b, 0.8f * (1f - t));
            line.endColor = new Color(Mint.r, Mint.g, Mint.b, 0.8f * (1f - t));
        }
    }

    /// <summary>While the button is held: dots along the way back and a clock where you'll be.</summary>
    internal sealed class RewindView : MonoBehaviour
    {
        private const int Dots = 40;
        private static readonly Color Green = new Color32(0x5D, 0xE8, 0x7E, 255);
        private Rewind rewind = null!;
        private SpriteRenderer clock = null!, hand = null!;
        private readonly SpriteRenderer[] dots = new SpriteRenderer[Dots];
        private readonly List<Vector2> way = new List<Vector2>();

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            GameObject holder = Parts.Child(template, "Way back");
            Parts.Picture(holder, "Clock", Artwork.Clock, look, 4).color = Green;
            Parts.Picture(holder, "Hand", Artwork.ClockHand, look, 5).color = Green;
            for (int i = 0; i < Dots; i++) Parts.Picture(holder, "Dot", Artwork.Dot, look, 3);
            holder.AddComponent<RewindView>();
        }

        private void Awake()
        {
            rewind = GetComponentInParent<Rewind>();
            clock = transform.GetChild(0).GetComponent<SpriteRenderer>();
            hand = transform.GetChild(1).GetComponent<SpriteRenderer>();
            for (int i = 0; i < Dots; i++) dots[i] = transform.GetChild(i + 2).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            transform.rotation = Quaternion.identity;
            Vector3 parent = transform.parent.lossyScale;
            transform.localScale = new Vector3(1f / parent.x, 1f / parent.y, 1f); // the slime may be mirrored or grown
            bool on = !rewind.Fired && Memory.Current != null;
            way.Clear();
            if (on) Memory.Current!.Way(rewind.Slime, way);
            on &= way.Count > 2;
            clock.enabled = hand.enabled = on;
            for (int i = 0; i < Dots; i++)
            {
                dots[i].enabled = on && i < way.Count - 1;
                if (!dots[i].enabled) continue;
                dots[i].transform.position = way[i];
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f - i * 0.7f);
                dots[i].transform.localScale = Vector3.one * (0.25f + 0.2f * wave);
                dots[i].color = new Color(Green.r, Green.g, Green.b, 0.35f + 0.45f * wave);
            }
            if (!on) return;
            clock.transform.position = hand.transform.position = way[way.Count - 1];
            clock.transform.localScale = hand.transform.localScale = Vector3.one * Mathf.Abs(parent.y);
            hand.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 520f);
        }

        /// <summary>Pale copies of the slime from where it left to where it is now.</summary>
        internal static void Leave(Vector2 from, Vector2 to, float size, SpriteRenderer slime)
        {
            Puffs trail = Puffs.Begin("Rewind", 0.45f);
            for (int i = 0; i < 6; i++) trail.Add(slime.sprite, Vector2.Lerp(from, to, i / 6f), Vector2.zero, new Color(Green.r, Green.g, Green.b, 0.7f - i * 0.08f), size, size * 0.8f, slime, 1);
            Puffs ring = Puffs.Begin("Snap shut", 0.35f);
            ring.Add(Artwork.Clock, from, Vector2.zero, Green, 0.6f * size, 3.2f * size, slime, 6);
            ring.Add(Artwork.Clock, to, Vector2.zero, Green, 2.2f * size, 0.7f * size, slime, 6);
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

    /// <summary>The turret: a foot on the platform, a barrel that follows, and a thin line while it takes aim.</summary>
    internal sealed class SentryView : MonoBehaviour
    {
        private SentryGun gun = null!;
        private Transform foot = null!, barrel = null!;
        private SpriteRenderer footLook = null!, barrelLook = null!, light = null!;
        private LineRenderer aim = null!;
        private float kick;
        private int shots;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Barrel", Artwork.SentryGun, like, -1);
            Parts.Picture(template, "Foot", Artwork.SentryFoot, like, -2);
            Parts.Picture(template, "Light", Artwork.Dot, like, 0);
            Parts.Line(template, "Aim", 2, AnimationCurve.Linear(0f, 1f, 1f, 0.4f), like, -3);
            template.AddComponent<SentryView>();
        }

        private void Awake()
        {
            gun = GetComponent<SentryGun>();
            barrel = transform.Find("Barrel"); foot = transform.Find("Foot");
            barrelLook = barrel.GetComponent<SpriteRenderer>(); footLook = foot.GetComponent<SpriteRenderer>();
            light = transform.Find("Light").GetComponent<SpriteRenderer>();
            aim = transform.Find("Aim").GetComponent<LineRenderer>();
            footLook.enabled = barrelLook.enabled = light.enabled = aim.enabled = false;
        }

        private void LateUpdate()
        {
            bool on = !gun.Hidden && gun.Age > 0f;
            footLook.enabled = barrelLook.enabled = light.enabled = on;
            float size = Mathf.Abs(transform.lossyScale.y), grow = Mathf.Min(1f, gun.Age / 0.18f);
            grow *= 1f + 0.25f * Mathf.Exp(-gun.Age * 7f) * Mathf.Sin(gun.Age * 30f);
            if (shots != gun.Shots) { shots = gun.Shots; kick = 1f; }
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 6f);
            Vector2 up = (Vector2)gun.Up, way = (Vector2)gun.Pointing;
            foot.rotation = Quaternion.FromToRotation(Vector3.up, up);
            foot.localScale = Vector3.one * grow;
            float turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, now = barrel.eulerAngles.z;
            barrel.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(now, turn, 1f - Mathf.Exp(-18f * Time.deltaTime)));
            barrel.localScale = new Vector3(1f, way.x < 0f ? -1f : 1f, 1f) * grow;
            barrel.position = transform.position - (Vector3)way * kick * 0.35f * size;
            // The lamp shows whose it is, and blinks when its time is nearly up.
            bool blink = gun.Left < 2f && Mathf.Repeat(gun.Left, 0.3f) < 0.13f;
            Color team = TeamColor(gun.Owner);
            light.color = blink ? Color.white : team;
            light.transform.position = barrel.position + (Vector3)up * 0.05f * size;
            light.transform.localScale = Vector3.one * 0.52f * grow;
            aim.enabled = on && gun.Locked > 0f;
            if (!aim.enabled) return;
            aim.SetPosition(0, transform.position + (Vector3)way * 1.4f * size);
            aim.SetPosition(1, transform.position + (Vector3)way * (float)Tuning.Sentry.Range * size);
            aim.widthMultiplier = 0.28f * gun.Locked * size;
            aim.startColor = new Color(1f, 0.3f, 0.25f, 0.95f * gun.Locked);
            aim.endColor = new Color(1f, 0.35f, 0.3f, 0f);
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

    /// <summary>Seven ants with flickering wings, buzzing around the middle of the swarm.</summary>
    internal sealed class SwarmView : MonoBehaviour
    {
        private const int Ants = 7;
        private Swarm swarm = null!;
        private readonly SpriteRenderer[] ants = new SpriteRenderer[Ants], wings = new SpriteRenderer[Ants];
        private readonly Vector2[] last = new Vector2[Ants];

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            look.sprite = Artwork.Ant;
            look.enabled = false;
            for (int i = 0; i < Ants; i++)
            {
                GameObject ant = Parts.Picture(template, "Ant", Artwork.Ant, look, 2).gameObject;
                Parts.Picture(ant, "Wings", Artwork.AntWings, look, 1);
            }
            template.AddComponent<SwarmView>();
        }

        private void Awake()
        {
            swarm = GetComponent<Swarm>();
            for (int i = 0; i < Ants; i++) { ants[i] = transform.GetChild(i).GetComponent<SpriteRenderer>(); wings[i] = ants[i].transform.GetChild(0).GetComponent<SpriteRenderer>(); }
        }

        private void LateUpdate()
        {
            var speed = (Vector2)swarm.Speed;
            float time = GameTime.IsTimeStopped() ? 0f : swarm.Age + 1f, size = (float)swarm.Scale, fade = Mathf.Clamp01(swarm.Left / 0.4f);
            for (int i = 0; i < Ants; i++)
            {
                float a = i * 2.4f;
                Vector2 off = new Vector2(Mathf.Sin(time * (5.1f + i * 0.7f) + a), Mathf.Cos(time * (6.3f + i * 0.5f) + a * 1.7f)) * (i == 0 ? 0.15f : 0.95f) * Mathf.Min(1f, swarm.Age * 5f);
                Vector2 at = (Vector2)transform.position + off * size;
                ants[i].transform.position = at;
                bool left = speed.x < 0f;
                float tilt = Mathf.Atan2(speed.y, Mathf.Abs(speed.x) + 4f) * Mathf.Rad2Deg * 0.6f;
                ants[i].transform.rotation = Quaternion.Euler(0f, 0f, (left ? -1f : 1f) * tilt + 8f * Mathf.Sin(time * 11f + a));
                ants[i].transform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f) * (0.85f + 0.15f * Mathf.Sin(a)) * Mathf.Lerp(0.4f, 1f, fade);
                wings[i].transform.localScale = new Vector3(1f, Mathf.Abs(Mathf.Sin(Time.time * 55f + a)) * 0.9f + 0.25f, 1f);
                last[i] = at;
            }
        }

        internal static void Scatter(Vector2 at, float size, SpriteRenderer near)
        {
            Puffs puffs = Puffs.Begin("Ants gone", 0.6f);
            for (int i = 0; i < Ants; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, i * 360f / Ants + Random.Range(-15f, 15f)) * Vector2.right;
                puffs.Add(Artwork.Ant, at + way * 0.4f * size, way * Random.Range(9f, 16f) * size, Color.white, 0.9f * size, 0.5f * size, near, 2);
            }
        }
    }

    /// <summary>A shimmering bubble that flashes where something bounces off.</summary>
    internal sealed class DomeView : MonoBehaviour
    {
        private Dome dome = null!;
        private SpriteRenderer bubble = null!, net = null!, flash = null!;
        private float hit;
        private int hits;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Bubble", Artwork.DomeBubble, like, -3);
            Parts.Picture(template, "Net", Artwork.DomeNet, like, -2);
            Parts.Picture(template, "Flash", Artwork.Orb, like, 5);
            template.AddComponent<DomeView>();
        }

        private void Awake()
        {
            dome = GetComponent<Dome>();
            bubble = transform.GetChild(0).GetComponent<SpriteRenderer>();
            net = transform.GetChild(1).GetComponent<SpriteRenderer>();
            flash = transform.GetChild(2).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (hits != dome.Hits) { hits = dome.Hits; hit = 1f; }
            hit = Mathf.MoveTowards(hit, 0f, Time.deltaTime * 4f);
            float open = Mathf.Min(1f, dome.Age / 0.12f), wobble = 1f + 0.12f * Mathf.Exp(-dome.Age * 8f) * Mathf.Sin(dome.Age * 34f) + 0.03f * hit;
            float fade = Mathf.Clamp01(dome.Left / 0.35f);
            if (dome.Left < 1f && Mathf.Repeat(dome.Left, 0.25f) < 0.08f) fade *= 0.45f;
            float size = dome.Size * open * wobble;
            bubble.transform.localScale = net.transform.localScale = Vector3.one * size;
            net.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 14f);
            bubble.color = new Color(1f, 1f, 1f, fade);
            net.color = new Color(1f, 1f, 1f, fade * (0.35f + 0.5f * hit));
            flash.enabled = hit > 0f;
            flash.transform.position = dome.HitAt;
            flash.transform.localScale = Vector3.one * (1.6f - hit);
            flash.color = new Color(1f, 1f, 1f, hit);
        }
    }

    /// <summary>The dark suit over the slime. Its lines light up once it has taken a hit.</summary>
    internal sealed class SuitView : MonoBehaviour
    {
        private Payback payback = null!;
        private SpriteRenderer slime = null!, suit = null!, lines = null!, ring = null!;
        private Sprite? idle;

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            Parts.Picture(template, "Suit", Artwork.Suit, look, 1);
            Parts.Picture(template, "Lines", Artwork.SuitLines, look, 2);
            Parts.Picture(template, "Ring", Artwork.Halo, look, 3);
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
            ring.color = new Color(0.78f, 0.56f, 1f, payback.Hit ? Mathf.Clamp01(1f - payback.SinceHit * 3f) : 0.25f + 0.5f * (1f - left));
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
            float seen = slime.color.a, blink = phase.Left < 0.3f && Mathf.Repeat(phase.Left, 0.12f) < 0.05f ? 0.8f : 0.38f;
            slime.color = new Color(1f, 1f, 1f, blink * seen);
            veil.color = new Color(1f, 1f, 1f, (0.75f + 0.15f * Mathf.Sin(Time.time * 20f)) * seen);
            untilCopy -= Time.deltaTime;
            if (untilCopy > 0f || seen < 0.5f) return;
            untilCopy = 0.05f;
            float size = Mathf.Abs(transform.lossyScale.y);
            Puffs.Begin("Ghost", 0.35f).Add(Artwork.Veil, transform.position, Vector2.zero, new Color(Pale.r, Pale.g, Pale.b, 0.4f), size, size * 0.6f, slime, -1);
        }
    }

    /// <summary>For forms that look like the slime itself instead of holding something.</summary>
    internal static class Pose
    {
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

    /// <summary>An angry little cloud. It swells and darkens before it strikes.</summary>
    internal sealed class CloudView : MonoBehaviour
    {
        private Cloud cloud = null!;
        private SpriteRenderer look = null!, dark = null!;
        private LineRenderer hint = null!;
        private float age, jolt;
        private int left = -1;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Cloud", Artwork.Cloud, like, 3);
            Parts.Picture(template, "Dark", Artwork.CloudDark, like, 4);
            Parts.Line(template, "Hint", 2, AnimationCurve.Constant(0f, 1f, 1f), like, 2);
            template.AddComponent<CloudView>();
        }

        private void Awake()
        {
            cloud = GetComponent<Cloud>();
            look = transform.GetChild(0).GetComponent<SpriteRenderer>();
            dark = transform.GetChild(1).GetComponent<SpriteRenderer>();
            hint = transform.GetChild(2).GetComponent<LineRenderer>();
            hint.enabled = false;
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            if (left != cloud.StrikesLeft) { if (left > 0) jolt = 1f; left = cloud.StrikesLeft; }
            jolt = Mathf.MoveTowards(jolt, 0f, Time.deltaTime * 5f);
            float grow = Mathf.Min(1f, age / 0.25f), charge = cloud.Charge, shake = charge > 0.55f ? Mathf.Sin(Time.time * 70f) * 0.06f * charge : 0f;
            float size = cloud.Size * grow * (left == 0 ? Mathf.Lerp(0.8f, 1f, jolt) : 1f);
            float puff = 0.05f * Mathf.Sin(age * 3f) + 0.08f * charge - 0.14f * jolt;
            look.transform.localScale = dark.transform.localScale = new Vector3(1f + puff, 1f - puff * 0.6f, 1f) * size;
            look.transform.localPosition = dark.transform.localPosition = new Vector3(shake, 0.12f * Mathf.Sin(age * 2.2f), 0f);
            float fade = left == 0 ? Mathf.Clamp01(jolt * 1.6f) : 1f;
            look.color = new Color(1f, 1f, 1f, fade);
            dark.color = new Color(1f, 1f, 1f, fade * charge);
            hint.enabled = charge > 0.05f;
            hint.SetPosition(0, transform.position);
            hint.SetPosition(1, (Vector2)cloud.Below);
            hint.widthMultiplier = 0.9f * cloud.Size;
            hint.startColor = new Color(0.75f, 0.92f, 1f, 0.1f + 0.22f * charge);
            hint.endColor = new Color(0.75f, 0.92f, 1f, 0.05f + 0.3f * charge);
        }
    }

    /// <summary>A rainbow from the sky to the water. First a thin line, then wide open, then it slams shut.</summary>
    internal sealed class ColumnView : MonoBehaviour
    {
        private const float High = 130f;
        private Column column = null!;
        private SpriteRenderer beam = null!;
        private readonly SpriteRenderer[] streaks = new SpriteRenderer[10];

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Beam", Artwork.Rainbow, like, -4);
            for (int i = 0; i < 10; i++) Parts.Picture(template, "Streak", Artwork.Dot, like, 4);
            template.AddComponent<ColumnView>();
        }

        private void Awake()
        {
            column = GetComponent<Column>();
            beam = transform.GetChild(0).GetComponent<SpriteRenderer>();
            for (int i = 0; i < streaks.Length; i++) streaks[i] = transform.GetChild(i + 1).GetComponent<SpriteRenderer>();
            beam.enabled = false;
        }

        private void LateUpdate()
        {
            float on = (float)Tuning.SkyBeam.Warning, age = column.Age, up = age - on;
            beam.enabled = age > 0f;
            float wide = up < 0f ? 0.1f + 0.04f * Mathf.Sin(age * 60f) : Mathf.Min(1f, up / 0.1f) * (1f + 0.04f * Mathf.Sin(age * 25f));
            beam.transform.localScale = new Vector3(column.Half * wide, High, 1f);
            beam.color = new Color(1f, 1f, 1f, up < 0f ? 0.55f : 0.62f);
            for (int i = 0; i < streaks.Length; i++)
            {
                streaks[i].enabled = up > 0f;
                float run = Mathf.Repeat(up * 1.5f + i * 0.37f, 1f), side = Mathf.Sin(i * 12.9f) * 0.8f;
                streaks[i].transform.position = new Vector3(transform.position.x + side * column.Half, Mathf.Lerp(-14f, 42f, run), 0f);
                streaks[i].transform.localScale = new Vector3(0.16f, 3.4f, 1f);
                streaks[i].color = new Color(1f, 1f, 1f, 0.75f * Mathf.Sin(run * Mathf.PI));
            }
        }
    }

    /// <summary>A ring with arrows that stream upwards inside it.</summary>
    internal sealed class FlipView : MonoBehaviour
    {
        private const int Arrows = 14;
        private static readonly Color Orange = new Color32(0xFF, 0x9B, 0x3D, 255);
        private FlipZone zone = null!;
        private SpriteRenderer ring = null!, field = null!;
        private readonly SpriteRenderer[] arrows = new SpriteRenderer[Arrows];

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Field", Artwork.Dot, like, -5);
            Parts.Picture(template, "Ring", Artwork.FlipRing, like, -4);
            for (int i = 0; i < Arrows; i++) Parts.Picture(template, "Arrow", Artwork.Chevron, like, -3);
            template.AddComponent<FlipView>();
        }

        private void Awake()
        {
            zone = GetComponent<FlipZone>();
            field = transform.GetChild(0).GetComponent<SpriteRenderer>();
            ring = transform.GetChild(1).GetComponent<SpriteRenderer>();
            for (int i = 0; i < Arrows; i++) arrows[i] = transform.GetChild(i + 2).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            float open = Mathf.SmoothStep(0f, 1f, zone.Age / 0.2f), fade = Mathf.Clamp01(zone.Left / 0.3f), size = zone.Size * open;
            if (zone.Left < 0.8f && Mathf.Repeat(zone.Left, 0.2f) < 0.07f) fade *= 0.5f;
            field.transform.localScale = Vector3.one * size * 2f;
            field.color = new Color(1f, 0.93f, 0.8f, 0.17f * fade); // orange over blue would be grey
            ring.transform.localScale = Vector3.one * size;
            ring.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 25f);
            ring.color = new Color(Orange.r, Orange.g, Orange.b, 0.85f * fade);
            for (int i = 0; i < Arrows; i++)
            {
                float side = Mathf.Sin(i * 7.3f + 0.6f) * 0.8f, half = Mathf.Sqrt(1f - side * side), run = Mathf.Repeat(zone.Age * 0.95f + i * 0.31f, 1f);
                arrows[i].transform.localPosition = new Vector3(side, Mathf.Lerp(-half, half, run) * 0.92f, 0f) * size;
                arrows[i].transform.localScale = Vector3.one * (0.75f + 0.3f * Mathf.Sin(i * 3f));
                arrows[i].color = new Color(1f, 0.86f, 0.62f, 0.8f * fade * Mathf.Sin(run * Mathf.PI));
            }
        }
    }

    /// <summary>Stripes that show where each rocket is going to land, and go out when it's on its way.</summary>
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
                int number = marks.Count;
                SpriteRenderer mark = Instantiate(like, transform);
                float x = volley.X(number);
                // Straight down from the top of the screen, like the rocket will.
                RaycastInformation hit = BoplAbilities.Core.Ray.First(new Vec2((BoplFixedMath.Fix)x, SceneBounds.Camera_YMax), Vec2.down, (BoplFixedMath.Fix)52L, 1 << LayerMask.NameToLayer("wall"), 0);
                mark.transform.position = new Vector3(x, hit ? (float)hit.nearPos.y : (float)SceneBounds.WaterHeight, 0f);
                marks.Add(mark);
            }
            for (int i = 0; i < marks.Count; i++)
            {
                float t = Mathf.Clamp01((volley.Age - i * 0.03f) / 0.15f);
                marks[i].enabled = i >= volley.Sent && t > 0f;
                marks[i].transform.localScale = Vector3.one * Mathf.Lerp(2f, 1f, t) * (1f + 0.08f * Mathf.Sin(Time.time * 22f + i));
                marks[i].color = new Color(1f, 0.32f, 0.26f, 0.9f * t);
            }
        }
    }

    /// <summary>A stubby rocket with a flame.</summary>
    internal sealed class RocketView : MonoBehaviour
    {
        private Rocket rocket = null!;
        private Transform look = null!, flame = null!;
        private float untilPuff;

        internal static void AddTo(GameObject template)
        {
            SpriteRenderer like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            Parts.Picture(template, "Rocket", Artwork.Rocket, like, 5);
            Parts.Picture(template, "Flame", Artwork.Flame, like, 4);
            template.AddComponent<RocketView>();
        }

        private void Awake() { rocket = GetComponent<Rocket>(); look = transform.GetChild(0); flame = transform.GetChild(1); }

        private void LateUpdate()
        {
            float size = rocket.Size;
            look.localScale = Vector3.one * size;
            flame.localPosition = new Vector3(0f, 1.05f * size, 0f);
            flame.localScale = new Vector3(1f, 1f + 0.35f * Mathf.Sin(Time.time * 50f), 1f) * size;
            untilPuff -= Time.deltaTime;
            if (untilPuff > 0f || GameTime.IsTimeStopped()) return;
            untilPuff = 0.025f;
            Puffs.Begin("Rocket smoke", 0.35f).Add(Artwork.Dot, (Vector2)transform.position + new Vector2(Random.Range(-0.2f, 0.2f), 1.8f) * size, Vector2.up * 2f, new Color(0.95f, 0.95f, 0.97f, 0.55f), 0.6f * size, 1.1f * size, look.GetComponent<SpriteRenderer>(), -3);
        }
    }
}
