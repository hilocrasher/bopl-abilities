using System;
using System.Collections.Generic;
using System.Linq;
using AbilityWorkshop.Online;
using AbilityWorkshop.Shop;

namespace AbilityWorkshop.PartLab
{
    /// <summary>A lobby without Steam. News takes a while to arrive, and a different while for everybody.</summary>
    internal sealed class Pretend
    {
        private sealed class Seat : IRoom
        {
            internal Pretend Lobby = null!;
            internal readonly Dictionary<string, string> Seen = new Dictionary<string, string>();
            public ulong Me { get; internal set; }
            public ulong Owner => Lobby.owner;
            public IReadOnlyList<ulong> Members => Lobby.members;
            public string Theirs(ulong member, string key) => Seen.TryGetValue(member + key, out string value) ? value : "";
            public void SetMine(string key, string value) => Lobby.Send(Me + key, value, Me);
            public string Shared(string key) => Seen.TryGetValue("lobby" + key, out string value) ? value : "";
            public void SetShared(string key, string value) => Lobby.Send("lobby" + key, value, Me);
        }

        private readonly List<ulong> members = new List<ulong>();
        private readonly List<Seat> seats = new List<Seat>();
        private readonly List<(int at, Seat to, string key, string value)> post = new List<(int, Seat, string, string)>();
        private readonly Random random;
        private readonly int slowest;
        private ulong owner = 1;
        private int now;

        private Pretend(int people, int seed, int slowest)
        {
            random = new Random(seed);
            this.slowest = slowest;
            for (int i = 1; i <= people; i++) { members.Add((ulong)i); seats.Add(new Seat { Me = (ulong)i, Lobby = this }); }
        }

        private void Send(string key, string value, ulong by)
        {
            // Steam keeps the order of what one person sends, but not the time it takes.
            foreach (Seat to in seats)
            {
                int soonest = post.Where(p => p.to == to && p.key == key).Select(p => p.at).DefaultIfEmpty(0).Max();
                post.Add((to.Me == by ? now : Math.Max(soonest, now + 1 + random.Next(slowest)), to, key, value));
            }
            Deliver();
        }

        private void Deliver()
        {
            foreach (var letter in post.Where(p => p.at <= now).ToList()) { letter.to.Seen[letter.key] = letter.value; post.Remove(letter); }
        }

        internal static IEnumerable<string> Run()
        {
            string Mark(bool good) => good ? "ok   " : "FAIL ";
            Build Of(string ability, params Part[] parts) => new Build(ability, parts, "", parts.Length);
            string All(Dictionary<ulong, List<Build>> list) => string.Join("|", list.OrderBy(l => l.Key).Select(l => l.Key + "=" + Build.Write(l.Value)));

            // Two people, slow and jumpy connections, someone changing parts until the last moment.
            int bad = 0, longest = 0, wrong = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                var lobby = new Pretend(2 + seed % 3, seed, 1 + seed % 14);
                var sharing = lobby.seats.Select(s => new Sharing(s, "0.1.0")).ToList();
                var builds = lobby.seats.Select(_ => new List<Build>()).ToList();
                int calm = 20 + lobby.random.Next(30);
                bool started = false;
                for (lobby.now = 0; lobby.now < 400 && !started; lobby.now++)
                {
                    lobby.Deliver();
                    if (lobby.now < calm && lobby.random.Next(4) == 0)
                        builds[lobby.random.Next(builds.Count)] = new List<Build> { Of("Bow", (Part)(1 + lobby.random.Next(8))), Of("Grenade", (Part)(1 + lobby.random.Next(8)), (Part)(1 + lobby.random.Next(8))) };
                    for (int i = 0; i < sharing.Count; i++) { sharing[i].Tell(builds[i], lobby.now < calm ? Doing.Busy : Doing.Ready); sharing[i].Tick(); }
                    if (!sharing[0].Settled || sharing[0].Busy.Any() || !sharing[0].AllReady) continue;
                    started = true;
                    sharing[0].Freeze();
                    longest = Math.Max(longest, lobby.now - calm);
                    // The moment the host starts, everybody has to have the very same list, and it has to be what they picked.
                    var lists = sharing.Select(s => All(s.Read())).ToList();
                    if (lists.Distinct().Count() != 1) bad++;
                    if (lists[0] != All(lobby.seats.Select((s, i) => (s.Me, builds[i])).ToDictionary(b => b.Me, b => b.Item2))) wrong++;
                }
                if (!started) bad++;
            }
            yield return Mark(bad == 0 && wrong == 0) + $"400 pretend lobbies: {bad} without the same list for everyone, {wrong} with an old list, slowest start {longest} steps after the last change";

            // One of three doesn't have the mod.
            var some = new Pretend(3, 5, 4);
            var two = some.seats.Take(2).Select(s => new Sharing(s, "0.1.0")).ToList();
            for (some.now = 0; some.now < 80; some.now++) { some.Deliver(); foreach (Sharing one in two) { one.Tell(new[] { Of("Bow", Part.Big) }, Doing.Ready); one.Tick(); } }
            yield return Mark(two.All(s => s.Without.SequenceEqual(new ulong[] { 3 }))) + "knows who has no workshop: " + string.Join(",", two[0].Without);
            yield return Mark(two[0].Settled && two.All(s => s.Read().Values.All(b => b.Count == 0) || s.Read().Count == 0)) + "nobody gets parts then, and the round can still start";

            yield return Mark(two.All(s => s.AllReady)) + "nobody waits for somebody who can't say they're ready";

            // The guest presses the button while the owner is still building.
            var pair = new Pretend(2, 7, 4);
            var both = pair.seats.Select(s => new Sharing(s, "0.1.0")).ToList();
            int early = 0, start = -1;
            for (pair.now = 0; pair.now < 80 && start < 0; pair.now++)
            {
                pair.Deliver();
                both[0].Tell(new[] { Of("Bow", Part.Big) }, pair.now < 40 ? Doing.Busy : Doing.Ready);
                both[1].Tell(new[] { Of("Dash", Part.Quick) }, pair.now < 10 ? Doing.Looking : Doing.Ready);
                foreach (Sharing one in both) one.Tick();
                if (!both[0].AllReady || !both[0].Settled) continue;
                if (pair.now < 40) early++; else start = pair.now;
            }
            yield return Mark(early == 0 && start >= 40 && start < 45) + $"a guest who was ready first doesn't have to press again: starts {start - 40} steps after the owner is ready";

            // Someone has another version.
            var old = new Pretend(2, 6, 4);
            var mixed = new List<Sharing> { new Sharing(old.seats[0], "0.1.0"), new Sharing(old.seats[1], "0.2.0") };
            for (old.now = 0; old.now < 80; old.now++) { old.Deliver(); foreach (Sharing one in mixed) { one.Tell(new[] { Of("Bow", Part.Big) }, Doing.Ready); one.Tick(); } }
            yield return Mark(mixed.All(s => s.Without.Count() == 1) && mixed.All(s => s.Read().Values.All(b => b.Count == 0) || s.Read().Count == 0)) + "different versions: no parts for anyone";
        }
    }
}
