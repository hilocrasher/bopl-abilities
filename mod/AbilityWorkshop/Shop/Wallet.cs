using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbilityWorkshop.Core;
using BepInEx;

namespace AbilityWorkshop.Shop
{
    /// <summary>
    /// One player's coins, parts and builds. A part you own works on every ability it fits. The first player on this
    /// computer always gets the same wallet, others who play along here get the next ones.
    /// </summary>
    internal sealed class Wallet
    {
        internal const int ForWinning = 3, ForLosing = 2, MostSaved = 12;

        private static readonly Dictionary<int, Wallet> all = new Dictionary<int, Wallet>();
        private static bool read;

        private readonly HashSet<Part> owned = new HashSet<Part>();
        private readonly Dictionary<string, Build> active = new Dictionary<string, Build>();
        private readonly List<Build> saved = new List<Build>();

        internal int Coins { get; private set; }
        internal IReadOnlyList<Build> Saved => saved;
        internal IEnumerable<Build> Active => active.Values.OrderBy(b => b.Ability, StringComparer.Ordinal);

        private static string File => Path.Combine(Paths.ConfigPath, "abilityworkshop-coins.txt");

        /// <param name="seat">0 is the first person on this computer.</param>
        internal static Wallet Of(int seat)
        {
            if (!read) { read = true; if (Options.Keep) Load(); }
            if (!all.TryGetValue(seat, out Wallet wallet)) all[seat] = wallet = new Wallet();
            return wallet;
        }

        /// <summary>For matches where everyone starts with nothing.</summary>
        internal static void StartOver()
        {
            if (!Options.Keep) all.Clear();
        }

        internal bool Owns(Part part) => owned.Contains(part);
        internal Build For(string ability) => active.TryGetValue(ability, out Build build) ? build : new Build(ability, Array.Empty<Part>());

        internal void Earn(int coins)
        {
            Coins = Math.Min(Coins + coins, 9999);
            Save();
        }

        internal bool Buy(Part part)
        {
            int price = PartInfo.Of(part).Price;
            if (Owns(part) || Coins < price) return false;
            Coins -= price;
            owned.Add(part);
            Save();
            return true;
        }

        /// <summary>From now on this is what the ability is like for this player.</summary>
        internal void Use(Build build)
        {
            var allowed = new Build(build.Ability, build.Parts.Where(Owns), build.Named, build.Color);
            if (allowed.Plain && allowed.Named.Length == 0 && allowed.Color == 0) active.Remove(build.Ability); else active[build.Ability] = allowed;
            Save();
        }

        internal void Keep(Build build)
        {
            saved.RemoveAll(b => b.Ability == build.Ability && b.Name == build.Name);
            saved.Insert(0, build);
            if (saved.Count > MostSaved) saved.RemoveAt(saved.Count - 1);
            Save();
        }

        internal void Forget(Build build)
        {
            saved.Remove(build);
            Save();
        }

        private static void Load()
        {
            try
            {
                if (!System.IO.File.Exists(File)) return;
                Wallet? now = null;
                foreach (string line in System.IO.File.ReadAllLines(File))
                {
                    int cut = line.IndexOf('=');
                    if (cut < 0) continue;
                    string key = line.Substring(0, cut).Trim(), value = line.Substring(cut + 1).Trim();
                    if (key == "player" && int.TryParse(value, out int seat)) all[seat] = now = new Wallet();
                    else if (now == null) continue;
                    else if (key == "coins" && int.TryParse(value, out int coins)) now.Coins = Math.Max(0, coins);
                    else if (key == "parts") foreach (string name in value.Split(',')) { if (Enum.TryParse(name.Trim(), out Part part) && part != Part.None) now.owned.Add(part); }
                    else if (key == "active") foreach (Build build in Build.ReadAll(value)) now.active[build.Ability] = build;
                    else if (key == "saved") now.saved.AddRange(Build.ReadAll(value).Take(MostSaved));
                }
            }
            catch (Exception e) { Plugin.Once("reading the coins", e); }
        }

        /// <summary>Written next to the old file first, so a crash in between can't cost anybody their coins.</summary>
        private static void Save()
        {
            if (!Options.Keep) return;
            try
            {
                var lines = new List<string> { "# Coins and parts of the Ability Workshop. Delete this file to start over." };
                foreach (var (seat, wallet) in all.OrderBy(w => w.Key).Select(w => (w.Key, w.Value)))
                {
                    lines.Add("player = " + seat);
                    lines.Add("coins = " + wallet.Coins);
                    lines.Add("parts = " + string.Join(", ", wallet.owned.OrderBy(p => p)));
                    lines.Add("active = " + Build.Write(wallet.Active));
                    lines.Add("saved = " + Build.Write(wallet.saved));
                }
                string fresh = File + ".new";
                System.IO.File.WriteAllLines(fresh, lines);
                if (System.IO.File.Exists(File)) System.IO.File.Replace(fresh, File, null); else System.IO.File.Move(fresh, File);
            }
            catch (Exception e) { Plugin.Once("saving the coins", e); }
        }
    }
}
