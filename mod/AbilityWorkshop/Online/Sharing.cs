using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbilityWorkshop.Shop;

namespace AbilityWorkshop.Online
{
    /// <summary>The few things of a Steam lobby this mod needs. The lab plays with a pretend one.</summary>
    internal interface IRoom
    {
        ulong Me { get; }
        ulong Owner { get; }
        IReadOnlyList<ulong> Members { get; }
        /// <summary>Texts can arrive late, but the newest one always arrives in the end.</summary>
        string Theirs(ulong member, string key);
        void SetMine(string key, string value);
        string Shared(string key);
        /// <summary>Only the owner can do this.</summary>
        void SetShared(string key, string value);
    }

    /// <summary>What somebody is doing between two rounds.</summary>
    internal enum Doing { Looking, Busy, Ready }

    /// <summary>
    /// Makes sure everyone plays with the same list of parts. Everyone tells the lobby about their own builds, the owner
    /// puts them together into one list, and everyone answers with a checksum of the list they see. The owner starts a
    /// round only once every answer fits, and doesn't touch the list again until the round is over.
    /// </summary>
    internal sealed class Sharing
    {
        private const string MineKey = "abilityworkshop", ListKey = "abilityworkshop_list", SeenKey = "abilityworkshop_seen";
        private const string Off = "off";
        /// <summary>In bytes and in ticks. Steam takes 8192 bytes, for up to four people.</summary>
        private const int LongestText = 1900, LongestStart = 100;

        private readonly IRoom room;
        private readonly string version;
        /// <summary>The bots of the match with their builds. Only the owner is asked.</summary>
        internal Func<IEnumerable<(ulong id, List<Build> builds)>> Bots = () => Array.Empty<(ulong, List<Build>)>();
        private string builds = "";
        private Doing doing;
        private bool frozen, away;
        private int waited;

        internal Sharing(IRoom room, string version)
        {
            this.room = room;
            this.version = version;
        }

        internal bool Hosting => room.Owner == room.Me;

        internal void Tell(IEnumerable<Build> mine, Doing now)
        {
            List<Build> list = mine.ToList();
            builds = Build.Write(list);
            // Steam cuts long texts off, and everyone's builds have to fit into one. The names are only for show.
            if (Encoding.UTF8.GetByteCount(builds) > LongestText) builds = Build.Write(list.Select(b => b.With(named: "")));
            doing = now;
        }

        /// <summary>Call this a few times a second.</summary>
        internal void Tick()
        {
            Put(MineKey, $"{version}|{(int)doing}|{builds}");
            if (Hosting && !frozen && room.Shared(ListKey) != List()) room.SetShared(ListKey, List());
            Put(SeenKey, Sum(room.Shared(ListKey)));
        }

        private void Put(string key, string value) { if (room.Theirs(room.Me, key) != value) room.SetMine(key, value); }

        /// <summary>The owner's list: every member with their builds, or "off" and who is missing the mod.</summary>
        private string List()
        {
            List<ulong> members = room.Members.OrderBy(m => m).ToList();
            List<ulong> without = members.Where(m => Of(m) == null).ToList();
            return without.Count > 0
                ? $"{version}|{Off}|{string.Join(",", without)}"
                : version + "|" + string.Join("|", members.Select(m => m + "=" + Of(m)!.Value.builds).Concat(Bots().Select(b => b.id + "=" + Build.Write(b.builds))));
        }

        /// <summary>What a member said about themselves, or nothing if they don't have the same version of this mod.</summary>
        private (Doing doing, string builds)? Of(ulong member)
        {
            if (member == room.Me) return (doing, builds);
            string[] said = room.Theirs(member, MineKey).Split('|');
            return said.Length == 3 && said[0] == version && int.TryParse(said[1], out int what) ? ((Doing)what, said[2]) : ((Doing, string)?)null;
        }

        private IEnumerable<ulong> WithMod => room.Members.Where(m => Of(m) != null);

        /// <summary>For the owner: everyone has seen the newest list.</summary>
        internal bool Settled
        {
            get
            {
                string list = List();
                if (room.Shared(ListKey) != list) return false;
                string sum = Sum(list);
                return WithMod.All(m => room.Theirs(m, SeenKey) == sum);
            }
        }

        /// <summary>Who is still in the workshop.</summary>
        internal IEnumerable<ulong> Busy => WithMod.Where(m => Of(m)!.Value.doing == Doing.Busy);
        internal List<Build> Told(ulong member) => Build.ReadAll(Of(member)?.builds ?? "");
        internal bool IsReady(ulong member) => Of(member)?.doing == Doing.Ready;
        /// <summary>Everyone pressed the button, so there's nothing left to wait for. Whoever doesn't have the mod can't say so, and the game itself knows about them.</summary>
        internal bool AllReady => room.Members.Count > 1 && IsReady(room.Me) && WithMod.All(IsReady);
        /// <summary>Who doesn't have this mod, or has another version of it.</summary>
        internal IEnumerable<ulong> Without => room.Members.Where(m => Of(m) == null);

        /// <summary>From the moment a round starts until its score screen, the list stays as it is.</summary>
        internal void Freeze() { frozen = true; away = false; waited = 0; }

        /// <summary>Call this before every Tick. The score screen stays for a moment after the start, and until it's really gone the list has to stay too.</summary>
        internal void Look(bool betweenRounds)
        {
            if (!frozen) return;
            if (!betweenRounds) away = true;
            else if (away || ++waited > LongestStart) frozen = false;
        }
        internal void Unfreeze() => frozen = false;
        /// <summary>Somebody never answered, so this round is played without parts.</summary>
        internal void GiveUp() => room.SetShared(ListKey, $"{version}|{Off}|");

        /// <summary>Everyone's builds for this round. Empty if somebody can't play with parts.</summary>
        internal Dictionary<ulong, List<Build>> Read() => Read(room.Shared(ListKey), version);

        internal static Dictionary<ulong, List<Build>> Read(string list, string version)
        {
            var all = new Dictionary<ulong, List<Build>>();
            string[] rows = list.Split('|');
            if (rows.Length < 2 || rows[0] != version || rows[1] == Off) return all;
            foreach (string row in rows.Skip(1))
            {
                int cut = row.IndexOf('=');
                if (cut > 0 && ulong.TryParse(row.Substring(0, cut), out ulong member)) all[member] = Build.ReadAll(row.Substring(cut + 1));
            }
            return all;
        }

        /// <summary>The same on every computer, unlike string.GetHashCode.</summary>
        internal static string Sum(string text)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char c in text) hash = unchecked((hash ^ c) * 1099511628211UL);
            return hash.ToString("x16");
        }
    }
}
