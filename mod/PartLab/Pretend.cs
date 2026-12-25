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

        /// <summary>Many rounds in a row, while people change parts all the time, leave, come back, and the owner goes.</summary>
        private static (int rounds, int bad, int stale, int stuck, int moved) Evening(int seed)
        {
            var lobby = new Pretend(4, seed, 1 + seed % 12);
            var random = lobby.random;
            var sharing = lobby.seats.ToDictionary(s => s.Me, s => new Sharing(s, "0.1.0"));
            var builds = lobby.seats.ToDictionary(s => s.Me, _ => new List<Build>());
            var doing = lobby.seats.ToDictionary(s => s.Me, _ => Doing.Looking);
            var between = lobby.seats.ToDictionary(s => s.Me, _ => true);
            var got = new Dictionary<ulong, string>();
            int rounds = 0, bad = 0, stale = 0, stuck = 0, moved = 0, since = 0, startAt = -1, endAt = -1;
            string started = "";
            string All(Dictionary<ulong, List<Build>> list) => string.Join("|", list.OrderBy(l => l.Key).Select(l => l.Key + "=" + Build.Write(l.Value)));
            for (lobby.now = 0; lobby.now < 2500; lobby.now++)
            {
                lobby.Deliver();
                bool playing = startAt >= 0;
                if (!playing && random.Next(150) == 0)
                {
                    // Somebody goes or comes back. If it was the owner, Steam picks another one.
                    ulong who = (ulong)random.Next(1, 5);
                    if (lobby.members.Contains(who)) { if (lobby.members.Count > 2) { lobby.members.Remove(who); if (lobby.owner == who) { lobby.owner = lobby.members[0]; moved++; } } }
                    else { lobby.members.Add(who); sharing[who] = new Sharing(lobby.seats[(int)who - 1], "0.1.0"); between[who] = true; doing[who] = Doing.Looking; }
                }
                foreach (ulong me in lobby.members.ToList())
                {
                    // Until the start arrives, a person still sits in the shop and can press things.
                    if (between[me])
                    {
                        if (random.Next(12) == 0) { doing[me] = Doing.Busy; }
                        if (doing[me] == Doing.Busy && random.Next(3) == 0) builds[me] = new List<Build> { new Build("Bow", new[] { (Part)(1 + random.Next(8)) }), new Build("Grenade", new[] { (Part)(1 + random.Next(8)), (Part)(1 + random.Next(8)) }) };
                        if (doing[me] == Doing.Busy && random.Next(10) == 0 || lobby.now - since > 120) doing[me] = Doing.Ready;
                    }
                    else doing[me] = Doing.Looking;
                    sharing[me].Look(between[me]);
                    sharing[me].Tell(builds[me], doing[me]);
                    sharing[me].Tick();
                }
                Sharing host = sharing[lobby.owner];
                if (!playing && host.AllReady && host.Settled && !host.Busy.Any())
                {
                    host.Freeze();
                    startAt = lobby.now;
                    started = All(host.Read());
                    got.Clear();
                }
                if (startAt >= 0 && endAt < 0)
                {
                    // Everyone gets the start at another time, and reads the list a little later, when the level is there.
                    foreach (ulong me in lobby.members)
                        if (!got.ContainsKey(me) && lobby.now >= startAt + 4 + (int)me * 3 % 11) { got[me] = All(sharing[me].Read()); between[me] = false; }
                    if (got.Count == lobby.members.Count)
                    {
                        rounds++;
                        if (got.Values.Distinct().Count() != 1) bad++;
                        if (got.Values.Any(g => g != started)) stale++;
                        endAt = lobby.now + 20 + random.Next(40);
                    }
                }
                if (endAt >= 0 && lobby.now >= endAt) { startAt = endAt = -1; since = lobby.now; foreach (ulong me in between.Keys.ToList()) between[me] = true; }
                if (startAt < 0 && lobby.now - since > 400) { stuck++; since = lobby.now; }
            }
            return (rounds, bad, stale, stuck, moved);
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

            var evenings = Enumerable.Range(0, 60).Select(Evening).ToList();
            yield return Mark(evenings.All(e => e.bad == 0 && e.stale == 0 && e.stuck == 0 && e.rounds > 3)) + $"60 evenings with people coming and going: {evenings.Sum(e => e.rounds)} rounds, {evenings.Sum(e => e.moved)} times another owner, {evenings.Sum(e => e.bad)} with different lists, {evenings.Sum(e => e.stale)} changed after the start, {evenings.Sum(e => e.stuck)} times stuck";

            // Everything has a long name, in letters that need three bytes each.
            var long1 = new Pretend(2, 8, 3);
            var talk = long1.seats.Select(s => new Sharing(s, "0.1.0")).ToList();
            List<Build> much = Fits.Abilities.Select(a => new Build(a, Fits.For(a).Take(2), new string('\u6f22', 24), 4)).ToList();
            for (long1.now = 0; long1.now < 40; long1.now++) { long1.Deliver(); foreach (Sharing one in talk) { one.Tell(much, Doing.Ready); one.Tick(); } }
            int bytes = System.Text.Encoding.UTF8.GetByteCount(long1.seats[1].Shared("abilityworkshop_list"));
            yield return Mark(bytes * 2 < 8192 && talk[1].Read()[1].Count == much.Count && talk[1].Read()[1][3].Parts.SequenceEqual(much[3].Parts)) + $"{much.Count} builds with the longest names: {bytes} bytes for two people, Steam takes 8192 for four";

            // Someone has another version.
            var old = new Pretend(2, 6, 4);
            var mixed = new List<Sharing> { new Sharing(old.seats[0], "0.1.0"), new Sharing(old.seats[1], "0.2.0") };
            for (old.now = 0; old.now < 80; old.now++) { old.Deliver(); foreach (Sharing one in mixed) { one.Tell(new[] { Of("Bow", Part.Big) }, Doing.Ready); one.Tick(); } }
            yield return Mark(mixed.All(s => s.Without.Count() == 1) && mixed.All(s => s.Read().Values.All(b => b.Count == 0) || s.Read().Count == 0)) + "different versions: no parts for anyone";
        }
    }
}
