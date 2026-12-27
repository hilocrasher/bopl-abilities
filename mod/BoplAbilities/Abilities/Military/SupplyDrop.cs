using BoplAbilities.Abilities.Gear;
using BoplAbilities.Abilities.Stark;
using BoplAbilities.Core;
using BoplFixedMath;
using UnityEngine;
using Ray = BoplAbilities.Core.Ray;

namespace BoplAbilities.Abilities.Military
{
    /// <summary>Calls a crate on a parachute. Whoever touches it first gets what's inside, enemies too.</summary>
    internal sealed class SupplyDrop : HandAbility
    {
        internal const string Name = "Supply Drop";
        private SpriteRenderer mark = null!;

        protected override Fix WindUp => (Fix)0.1;
        protected override Fix Recover => (Fix)0.15;

        internal static GameObject CreateTemplate()
        {
            GameObject template = CreateTemplate<SupplyDrop>(Name, Tuning.SupplyDrop.Cooldown).gameObject;
            GloveView.AddTo(template, Artwork.Gear("hand_army"), new Vector2(1.2f, 0f));
            Parts.Picture(template, "mark", Artwork.Target, template.GetComponent<SpriteRenderer>(), 15);
            return template;
        }

        protected override void Awake()
        {
            base.Awake();
            mark = transform.Find("mark").GetComponent<SpriteRenderer>();
        }

        internal Fix Target
        {
            get
            {
                Fix range = Tuning.SupplyDrop.Range * body.fixtrans.Scale;
                RaycastInformation wall = Ray.First(body.position, Aim, range, 1 << LayerMask.NameToLayer("wall"), 0);
                return wall ? wall.nearPos.x : body.position.x + Aim.x * range;
            }
        }

        protected override void Fire()
        {
            Crate.Drop(Target, body.fixtrans.Scale, PlayerId);
            AudioManager.Get().Play("swapIndicator");
        }

        private void LateUpdate()
        {
            mark.enabled = !Fired && sprite.color.a > 0.3f;
            if (!mark.enabled) return;
            mark.transform.position = MortarFlight.Lands(Target);
            mark.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 80f);
            mark.transform.localScale = Vector3.one * 1.3f / Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));
            mark.color = new Color(0.45f, 1f, 0.5f, 0.9f);
        }
    }

    internal enum Supply { Armor, Ready, Missiles }

    internal sealed class Crate : Device, IListens
    {
        private static readonly Fix Half = (Fix)0.95;
        private Anchor anchor;
        private bool landed;
        private Fix since;
        private float squash;

        internal bool Landed => landed;
        internal static Supply? LastInside { get; private set; }

        internal static void Drop(Fix x, Fix scale, int owner)
        {
            Put<Crate>(new Vec2(x, SceneBounds.Camera_YMax + (Fix)2L), owner, scale, ("crate", 5), ("chute", 4));
        }

        void IListens.Tell(Signs signs) => signs.Mine(SupplyDrop.Name, owner, Spot, 0f, (float)(Tuning.SupplyDrop.Lasts - since));

        protected override void Tick(Fix dt)
        {
            if (landed)
            {
                if (anchor.Gone) { landed = false; return; }
                foreach (SpriteRenderer look in looks) look.enabled = !anchor.Hidden;
                if (anchor.Hidden) return;
                place.position = anchor.Place;
                since += dt;
                if (since >= Tuning.SupplyDrop.Lasts) { Break(new Color32(0xB9, 0x88, 0x4E, 255)); return; }
            }
            else
            {
                Fix step = Tuning.SupplyDrop.Speed * dt;
                RaycastInformation ground = Ray.First(place.position, Vec2.down, step + Half * scale, 1 << LayerMask.NameToLayer("wall"), 0);
                if (ground)
                {
                    place.position = ground.nearPos + Vec2.up * (Half * scale);
                    anchor = new Anchor(ground.pp.fixTrans, place.position);
                    landed = true;
                    squash = 1f;
                    AudioManager.Get().Play("slimeLand");
                }
                else place.position += Vec2.down * step;
                if (place.position.y < SceneBounds.WaterHeight)
                {
                    if (!Constants.isSpaceLevel) Effects.WaterRing(new Vec2(place.position.x, SceneBounds.WaterHeight));
                    Gone();
                    return;
                }
            }
            foreach (FixTransform body in Crowd.Players())
            {
                if (Vec2.Distance(body.position, place.position) > (Half + (Fix)0.35) * scale + (Fix)0.9 * body.Scale) continue;
                Open(body);
                return;
            }
        }

        private void Open(FixTransform who)
        {
            int id = Crowd.IdOf(who);
            var inside = (Supply)Updater.RandomInt(0, 3);
            LastInside = inside;
            switch (inside)
            {
                case Supply.Armor:
                    Armor.Wear(id, who.position, who.Scale);
                    break;
                case Supply.Ready:
                    if (Crowd.SlimeOf(who) is { } slime)
                    {
                        Fix[] ready = Recall.Timers(slime);
                        for (int i = 0; i < ready.Length && i < slime.abilities.Count; i++) ready[i] = Fix.Max(ready[i], slime.abilities[i].GetCooldown());
                    }
                    break;
                case Supply.Missiles:
                    FixTransform? foe = Crowd.Enemy(id, who.position, (Fix)500L, inSight: false);
                    for (int i = 0; i < SmartMissiles.Missiles; i++)
                        SmartMissiles.Launch(place.position + Vec2.up * (Fix)1.6, SmartMissiles.Turned(Vec2.up, (Fix)0.45 * (Fix)(i - 1)), scale, Fix.One, id, foe != null ? Crowd.IdOf(foe) : -1, SupplyDrop.Name);
                    break;
            }
            Puffs.Begin("Found", 0.9f).Add(Artwork.Gear("found_" + inside.ToString().ToLower()), Spot + Vector2.up * 1.6f * Size, new Vector2(0f, 4.5f), Color.white, 0.75f, 1.15f, Like, 14);
            AudioManager.Get().Play("transform1");
            Break(new Color32(0xB9, 0x88, 0x4E, 255));
        }

        private void Break(Color color)
        {
            Puffs.Splash("Crate gone", Spot, Size, color, 11, looks[0]);
            for (int i = 0; i < 4; i++)
                Puffs.Begin("Plank", 0.5f).Add(Artwork.Gear("plank"), Spot, (Random.insideUnitCircle + Vector2.up * 0.7f) * 13f, Color.white, 0.8f * Size, 0.3f, looks[0], 5);
            Gone();
        }

        private void LateUpdate()
        {
            squash = Mathf.Max(0f, squash - Time.deltaTime * 6f);
            float sway = landed ? 0f : 7f * Mathf.Sin(Age * 3.2f);
            looks[0].transform.rotation = looks[1].transform.rotation = Quaternion.Euler(0f, 0f, sway);
            looks[0].transform.localScale = new Vector3(1f + 0.25f * squash, 1f - 0.25f * squash, 1f) * Size * (1f + (landed ? 0.035f * Mathf.Sin(Time.time * 6f) : 0f));
            float open = landed ? Mathf.Clamp01(1f - (float)since * 3f) : Mathf.Clamp01(Age / 0.25f);
            looks[1].enabled = looks[0].enabled && open > 0f;
            looks[1].transform.localPosition = new Vector3(0f, 0.7f * Size, 0f);
            looks[1].transform.localScale = new Vector3(1f + 0.4f * (landed ? 1f - open : 0f), landed ? open : 1f, 1f) * Size;
            looks[1].color = Seen(open);
        }
    }
}
