using System;
using System.Collections.Generic;
using System.Linq;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace AbilityWorkshop.Play
{
    /// <summary>Boom and Shock: a real explosion and a real gust of the game, only smaller.</summary>
    internal static class Blasts
    {
        private sealed class Blast
        {
            internal Vec2 At;
            internal Fix Size;
            internal int Owner, Left;
            internal string From = "";
            internal GameObject? Mark;
        }

        private static readonly Fix BoomSize = (Fix)0.62, GustSize = (Fix)0.7;
        private static readonly List<Blast> waiting = new List<Blast>();
        private static Explosion? explosion;
        private static GameObject? wave;
        private static ParticleSystem? dust;
        private static string sound = "";

        private static float usual = 5f; // radius of the game's explosion at its normal size, measured at the first one

        internal static void Clear() => waiting.Clear();

        internal static void Read(Action<string, int, Vector2, float, float> each)
        {
            foreach (Blast blast in waiting) each(blast.From + " blast", blast.Owner, (Vector2)blast.At, usual * (float)blast.Size, blast.Left / 60f);
        }

        internal static void Add(Fitted by, Vec2 at, Fix scale, int owner, int ticks) =>
            waiting.Add(new Blast { At = at, Size = BoomSize * scale, Owner = owner, Left = ticks, From = by.Build.Ability, Mark = EchoMark.Show((Vector2)at, ticks / 60f, by.Build.Color) });

        internal static void Tick()
        {
            if (waiting.Count == 0 || GameTime.IsTimeStopped()) return;
            for (int i = 0; i < waiting.Count; i++)
            {
                Blast blast = waiting[i];
                if (--blast.Left > 0) continue;
                waiting.RemoveAt(i--);
                if (blast.Mark != null) UnityEngine.Object.Destroy(blast.Mark);
                if (explosion == null) explosion = Resources.FindObjectsOfTypeAll<Explosion>().First(e => !e.gameObject.scene.IsValid() && e.name == "XGunExplosion");
                Explosion now = FixTransform.InstantiateFixed(explosion, blast.At);
                now.GetComponent<IPhysicsCollider>().Scale = blast.Size;
                if (now.GetComponent<DPhysicsCircle>() is { } circle && circle != null && (float)circle.radius > 0.5f) usual = (float)(circle.radius / blast.Size);
                now.PlayerOwnerId = blast.Owner;
                now.name = blast.From + " blast"; // so a kill feed knows where it came from
            }
        }

        internal static void Gust(Vec2 at, Fix scale, int owner)
        {
            if (wave == null)
            {
                var spell = SteamManager.instance.abilityIcons.sprites.First(s => s.name == "Gust").associatedGameObject.GetComponent<QuickSpell>();
                wave = AccessTools.FieldRefAccess<QuickSpell, GameObject>("spell")(spell);
                dust = AccessTools.FieldRefAccess<QuickSpell, ParticleSystem>("ParticleCastPrefab")(spell);
                sound = AccessTools.FieldRefAccess<QuickSpell, string>("AudioToPlayOnCast")(spell);
            }
            Fix size = GustSize * scale;
            GameObject one = FixTransform.InstantiateFixed(wave, at);
            one.GetComponent<IPlayerIdHolder>()?.SetPlayerId(owner);
            if (one.GetComponent<IPhysicsCollider>() is { } body) body.Scale = size;
            one.GetComponent<Shockwave>().SetScale(size);
            if (dust != null) UnityEngine.Object.Instantiate(dust, (Vector3)at, Quaternion.identity).transform.localScale = dust.transform.localScale * (float)size;
            if (!string.IsNullOrEmpty(sound)) AudioManager.Get().Play(sound);
        }
    }
}
