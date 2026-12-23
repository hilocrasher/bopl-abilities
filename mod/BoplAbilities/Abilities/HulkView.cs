using BoplAbilities.Core;
using UnityEngine;

namespace BoplAbilities.Abilities
{
    /// <summary>The big green slime with its fists, on top of a rim in the player's colour. Only for show.</summary>
    internal sealed class HulkView : MonoBehaviour
    {
        private const float PopTime = 0.28f, WarnTime = 1.3f;
        private static readonly Vector2 FistHome = new Vector2(2.85f, -1.45f);

        private Hulk hulk = null!;
        private SpriteRenderer look = null!, rim = null!, skin = null!;
        private readonly SpriteRenderer[] fistRims = new SpriteRenderer[2], fists = new SpriteRenderer[2];
        private Transform all = null!;
        private float shown, step, squash, squashSpeed, facing = 1f, lean;
        private int pounds, landings;
        private readonly System.Collections.Generic.List<Renderer> puddles = new System.Collections.Generic.List<Renderer>();

        internal static void AddTo(GameObject template)
        {
            var look = template.GetComponent<SpriteRenderer>();
            look.sprite = Artwork.HulkRim;
            look.enabled = false;
            GameObject all = Parts.Child(template, "Hulk");
            Parts.Picture(all, "Rim", Artwork.HulkRim, look, 0);
            Parts.Picture(all, "Skin", Artwork.HulkBody, look, 1);
            for (int i = 0; i < 2; i++)
            {
                GameObject fist = Parts.Child(all, "Fist " + i);
                Parts.Picture(fist, "Rim", Artwork.FistRim, look, 2);
                Parts.Picture(fist, "Skin", Artwork.Fist, look, 3);
            }
            AddPuddle(template);
            template.AddComponent<HulkView>();
        }

        /// <summary>The blob that paints the slime's colour onto platforms, so his trail follows him. Wider, and down at his feet.</summary>
        private static void AddPuddle(GameObject template)
        {
            Transform slime = GameAssets.Prefab<SlimeController>("Player").transform;
            foreach (Transform blob in slime.GetComponentsInChildren<Transform>(true))
            {
                if (!blob.CompareTag("SlimeTrailBlob")) continue;
                GameObject copy = Instantiate(blob.gameObject, template.transform);
                copy.name = "Puddle";
                copy.transform.localPosition = slime.InverseTransformPoint(blob.position) + Vector3.down * 1.34f;
                copy.transform.localScale = Vector3.Scale(blob.lossyScale, new Vector3(2f, 1f, 1f));
            }
        }

        private void Awake()
        {
            hulk = GetComponent<Hulk>();
            look = GetComponent<SpriteRenderer>();
            all = transform.Find("Hulk");
            rim = all.Find("Rim").GetComponent<SpriteRenderer>();
            skin = all.Find("Skin").GetComponent<SpriteRenderer>();
            foreach (Transform child in transform) if (child.name == "Puddle") puddles.Add(child.GetComponent<Renderer>());
            for (int i = 0; i < 2; i++)
            {
                fistRims[i] = all.Find("Fist " + i + "/Rim").GetComponent<SpriteRenderer>();
                fists[i] = all.Find("Fist " + i + "/Skin").GetComponent<SpriteRenderer>();
            }
        }

        private void OnEnable()
        {
            shown = step = squash = squashSpeed = lean = 0f;
            pounds = hulk.Pounds;
            landings = hulk.Landings;
        }

        private void LateUpdate()
        {
            foreach (SpriteRenderer edge in new[] { rim, fistRims[0], fistRims[1] })
                if (edge.sharedMaterial != look.sharedMaterial) edge.sharedMaterial = look.sharedMaterial; // the player's colour

            foreach (Renderer puddle in puddles)
            {
                puddle.sharedMaterial = look.sharedMaterial;
                puddle.gameObject.SetActive(hulk.OnGround);
            }

            bool frozen = GameTime.IsTimeStoppedFor(GetComponent<Ability>().GetPlayerId());
            float dt = frozen ? 0f : Time.deltaTime, pace = (float)hulk.Pace, wait = (float)hulk.PhaseTime;
            shown += dt;
            step += dt * (3f + 9f * Mathf.Abs(pace));
            if (Mathf.Abs(pace) > 0.1f) facing = Mathf.Sign(pace);

            // Lands and pounds with a wobble.
            if (landings != hulk.Landings) { landings = hulk.Landings; squashSpeed -= 5f; }
            if (pounds != hulk.Pounds) { pounds = hulk.Pounds; squash = -0.32f; squashSpeed = 0f; }
            squashSpeed += (-squash * 260f - squashSpeed * 13f) * dt;
            squash = Mathf.Clamp(squash + squashSpeed * dt, -0.4f, 0.35f);

            float t = Mathf.Clamp01(shown / PopTime), pop = 0.35f + 0.65f * t + Mathf.Sin(t * Mathf.PI) * 0.3f;
            float walk = Mathf.Abs(pace), up = hulk.OnGround ? 0f : 0.07f;
            bool windUp = hulk.Now == Hulk.Phase.WindUp, dive = hulk.Now == Hulk.Phase.Diving;
            float reach = windUp ? Mathf.Clamp01(wait / 0.12f) : dive ? 1f : 0f;
            float breath = 0.018f * Mathf.Sin(step) + squash + up + reach * 0.08f;
            lean = Mathf.Lerp(lean, -pace * 5f + Mathf.Sin(step) * 3.5f * walk, 1f - Mathf.Exp(-14f * dt));

            // Grows and squashes from its feet, not its middle.
            float tall = pop * (1f + breath), wide = pop * (1f - breath * 0.7f);
            all.localScale = new Vector3(wide, tall, 1f);
            all.localPosition = new Vector3(0f, -2.1f * (1f - tall) + 0.12f * Mathf.Abs(Mathf.Sin(step)) * walk, 0f);
            all.localRotation = Quaternion.Euler(0f, 0f, lean);
            rim.flipX = skin.flipX = facing < 0f;

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, swing = Mathf.Sin(step + i * Mathf.PI) * walk;
                var place = new Vector2(FistHome.x * side + swing * 0.35f, FistHome.y + 0.25f * Mathf.Max(0f, swing));
                if (!hulk.OnGround && !dive) place += new Vector2(side * 0.15f, 0.9f);
                Vector2 raised = new Vector2(side * 1.9f, dive ? -1.9f : 2.3f);
                place = Vector2.Lerp(place, raised, reach);
                if (hulk.Now == Hulk.Phase.Recovering) place = new Vector2(side * 2.3f, -1.75f);
                Transform fist = fists[i].transform.parent;
                fist.localPosition = Vector3.Lerp(fist.localPosition, place, 1f - Mathf.Exp(-(hulk.Now == Hulk.Phase.Walking ? 18f : 45f) * dt));
                fists[i].flipX = fistRims[i].flipX = i == 1;
            }

            // Flashes back to the player's colour when the time is almost up.
            float left = (float)hulk.TimeLeft, alpha = look.color.a;
            float fade = left < WarnTime ? 0.55f + 0.45f * Mathf.Cos((WarnTime - left) * Mathf.PI * 2f * 4f) : 1f;
            rim.color = fistRims[0].color = fistRims[1].color = new Color(1f, 1f, 1f, alpha);
            skin.color = fists[0].color = fists[1].color = new Color(1f, 1f, 1f, alpha * fade);
        }
    }

    /// <summary>What's left of a slime that touched the Hulk: a pancake in its own colour, with a bang. Only for show.</summary>
    internal sealed class SquashView : MonoBehaviour
    {
        private const float Life = 0.75f;
        private SpriteRenderer pancake = null!, bang = null!;
        private Vector3 size;
        private float age;

        internal static void Show(PlayerCollision victim)
        {
            var slime = victim.GetComponent<SlimeController>();
            SpriteRenderer look = slime != null ? slime.GetPlayerSprite() : victim.GetComponent<SpriteRenderer>();
            SpriteRenderer plain = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>();
            if (look == null) return;

            var thing = new GameObject("Squash");
            thing.transform.position = victim.transform.position;
            thing.transform.rotation = victim.transform.rotation;
            var view = thing.AddComponent<SquashView>();
            view.size = Vector3.one * (float)victim.GetComponent<FixTransform>().Scale;
            view.pancake = Parts.Picture(thing, "Pancake", Artwork.Pancake, look, 4);
            view.pancake.sharedMaterial = victim.GetComponent<IPlayerIdHolder>().GetPlayerMaterial();
            view.bang = Parts.Picture(thing, "Bang", Artwork.Bang, look, 8);
            view.bang.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            view.LateUpdate();
            Object.FindObjectOfType<ShakableCamera>()?.AddTrauma(0.35f);
            AudioManager.Get().Play("slimeLand");
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            if (age >= Life) { Destroy(gameObject); return; }
            float hit = Mathf.Clamp01(age / 0.06f), settle = Mathf.Exp(-age * 9f) * Mathf.Cos(age * 38f);
            float left = Mathf.Clamp01((Life - age) / 0.25f);
            pancake.transform.localScale = new Vector3(size.x * (Mathf.Lerp(0.6f, 1.55f, hit) + settle * 0.35f), size.y * (Mathf.Lerp(1.4f, 0.6f, hit) - settle * 0.25f) * left, 1f);
            pancake.transform.localPosition = new Vector3(0f, (-0.55f - 0.3f * (1f - left)) * size.y, 0f); // melts into the ground
            float bangLeft = Mathf.Clamp01(1f - age / 0.22f);
            bang.transform.localScale = size * (0.7f + 1.1f * Mathf.Sqrt(1f - bangLeft));
            bang.color = new Color(1f, 1f, 1f, Mathf.Clamp01(bangLeft * 3f));
        }
    }

    /// <summary>Dust that rolls away to both sides of a pound, along the ground. Only for show.</summary>
    internal sealed class PoundView : MonoBehaviour
    {
        private const float Life = 0.5f;
        private const int Puffs = 10;
        private readonly SpriteRenderer[] puffs = new SpriteRenderer[Puffs];
        private readonly Vector2[] speeds = new Vector2[Puffs];
        private readonly float[] sizes = new float[Puffs];
        private float age;

        internal static void Show(Vector2 ground, Vector2 up, float size)
        {
            var like = GameAssets.Prefab<SlimeController>("Player").GetComponentInChildren<SpriteRenderer>(true);
            var thing = new GameObject("Pound");
            thing.transform.position = ground;
            thing.transform.rotation = Quaternion.FromToRotation(Vector3.up, up);
            thing.transform.localScale = Vector3.one * size;
            var view = thing.AddComponent<PoundView>();
            for (int i = 0; i < Puffs; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, far = (i / 2 + 1f) / (Puffs / 2f);
                view.puffs[i] = Parts.Picture(thing, "Puff", Artwork.Puff, like, 7);
                view.puffs[i].transform.localPosition = new Vector3(side * 1.6f, 0.25f, 0f);
                view.puffs[i].transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                view.speeds[i] = new Vector2(side * Mathf.Lerp(7f, 24f, far), Random.Range(1f, 6f) * (1.2f - far));
                view.sizes[i] = Random.Range(0.9f, 1.4f) * (1.25f - far * 0.5f);
            }
            view.LateUpdate();
            Object.FindObjectOfType<ShakableCamera>()?.AddTrauma(0.55f);
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            if (age >= Life) { Destroy(gameObject); return; }
            float t = age / Life;
            for (int i = 0; i < Puffs; i++)
            {
                puffs[i].transform.localPosition += (Vector3)(speeds[i] * (Mathf.Exp(-t * 3f) * Time.deltaTime));
                puffs[i].transform.localScale = Vector3.one * (sizes[i] * (0.5f + 0.7f * Mathf.Sqrt(t)) * (t > 0.6f ? Mathf.Clamp01((1f - t) / 0.4f) : 1f));
            }
        }
    }
}
