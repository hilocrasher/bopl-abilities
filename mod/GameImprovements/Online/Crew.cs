using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GameImprovements.Online
{
    internal enum Doing { Menu, Picking, Playing }

    /// <summary>Somebody on your own list of friends.</summary>
    internal sealed class Buddy
    {
        internal ulong Id, Room;
        internal string Name = "", Version = "";
        internal int Color = 0x7DE86B, Won, Lost;
        internal uint Key; // their secret, if they gave you their code
        internal long Seen; // when they were last around, in seconds since 1970, 0 for never
        internal bool Out; // taken off the list. Stays written down, so they don't come back by themselves
        internal Doing Doing;
        internal double Heard = -1e9, Called = -1e9;
        internal bool Asking; // you have their code, but they haven't answered yet
    }

    /// <summary>
    /// Your own list of friends. Everybody's game tells the others that it's there and what its player is doing, with
    /// nothing in between but the connection the game has anyway. This class only knows letters that come and go, so it
    /// can be tried out without writing to anybody.
    /// </summary>
    internal sealed class Crew
    {
        private const double Beat = 4, Gone = 14, Knock = 20;
        private const int Most = 60, NameLength = 18;
        private const char Cut = '\n';
        private const string Mark = "bopl friends 1";

        internal readonly ulong Me;
        private readonly string? file;
        private readonly Action<ulong, byte[]> send;
        private readonly Dictionary<ulong, Buddy> all = new Dictionary<ulong, Buddy>();
        private readonly Dictionary<ulong, int> wrong = new Dictionary<ulong, int>();
        private double now;

        internal uint Secret { get; private set; }
        internal string Name { get; private set; } = "";
        internal int Color { get; private set; } = 0x7DE86B;
        /// <summary>Has my code ever left this computer? Until then there's no reason to listen to strangers.</summary>
        internal bool Shared { get; private set; }
        internal ulong Room;
        internal Doing Doing;
        internal string Version = "";

        /// <summary>Friends of the game's own friend list and people in the same lobby need no code.</summary>
        internal Func<ulong, bool> Known = _ => false;
        internal Action<Buddy> Added = _ => { }, Waved = _ => { };
        internal Action<Buddy, ulong> Invited = (_, __) => { }, LetIn = (_, __) => { };
        /// <summary>A friend wants to come into my room. Says which room, 0 for none.</summary>
        internal Func<ulong, ulong> Welcome = _ => 0;

        internal Crew(ulong me, string name, string? file, Action<ulong, byte[]> send)
        {
            Me = me;
            Name = Tidy(name);
            this.file = file;
            this.send = send;
            Secret = (uint)new Random(Guid.NewGuid().GetHashCode()).Next(1 << Online.Code.SecretBits);
            Load();
        }

        internal string Code => Online.Code.Write(Me, Secret);
        internal IEnumerable<Buddy> Friends => all.Values.Where(b => !b.Out);
        internal Buddy? Find(ulong id) => all.TryGetValue(id, out Buddy b) && !b.Out ? b : null;
        internal bool Here(Buddy b) => now - b.Heard < Gone;

        /// <summary>Is this worth listening to? Only then does a connection get answered.</summary>
        internal bool Opens(ulong id) => id != Me && (all.TryGetValue(id, out Buddy b) ? !b.Out || Shared : Known(id) || Shared && (!wrong.TryGetValue(id, out int times) || times < 3));

        // ---- what the player does

        internal enum Reply { Typo, Own, Already, Added }

        internal Reply Add(string typed)
        {
            if (!Online.Code.Read(typed, out ulong id, out uint key)) return Reply.Typo;
            if (id == Me) return Reply.Own;
            Buddy? known = Find(id);
            if (known is { Asking: false } && known.Seen > 0) return Reply.Already;
            Buddy b = known ?? New(id);
            b.Key = key;
            b.Asking = true;
            Call(b, "add");
            Save();
            return Reply.Added;
        }

        internal void Remove(ulong id)
        {
            if (Find(id) is not { } b) return;
            if (b.Asking && b.Seen == 0) all.Remove(id); else { b.Out = true; b.Heard = -1e9; }
            Save();
        }

        internal void Wave(Buddy b) => Say(b.Id, "wave");
        internal void Invite(Buddy b, ulong room) => Say(b.Id, "come", room);
        internal void AskIn(Buddy b) => Say(b.Id, "knock");
        internal void Share() { if (!Shared) { Shared = true; Save(); } }
        internal void Rename(string name) { name = Tidy(name); if (name == "" || name == Name) return; Name = name; Save(); Tell(); }
        internal void Paint(int color) { if (color == Color) return; Color = color; Save(); Tell(); }

        /// <summary>A round against each other is over.</summary>
        internal void Score(ulong id, bool won)
        {
            if (Find(id) is not { } b) return;
            if (won) b.Won++; else b.Lost++;
            Save();
        }

        /// <summary>Somebody who is in the same lobby, or on the game's own list and in Bopl right now.</summary>
        internal void Meet(ulong id, string name)
        {
            if (id == Me || all.ContainsKey(id)) return;
            Buddy b = New(id);
            b.Name = Tidy(name);
            Added(b);
            Call(b, "hi");
            Save();
        }

        /// <summary>A quiet hello to somebody who isn't on the list. They only end up there if they answer.</summary>
        internal void Greet(ulong id) { if (id != Me && !all.ContainsKey(id)) Say(id, "hi"); }

        // ---- what goes back and forth

        internal void Tick(double time)
        {
            now = time;
            foreach (Buddy b in Friends) if (now - b.Called > (Here(b) ? Beat : Knock)) Call(b, b.Asking ? "add" : "hi");
        }

        /// <summary>Something about me changed, and everybody who is around should see it at once.</summary>
        internal void Tell() { foreach (Buddy b in Friends.Where(Here)) Call(b, "hi"); }
        internal void Bye() { foreach (Buddy b in Friends.Where(Here)) Say(b.Id, "bye"); }

        private void Call(Buddy b, string what) { b.Called = now; Say(b.Id, what); }

        private void Say(ulong id, string what, ulong room = 0) =>
            send(id, Encoding.UTF8.GetBytes(string.Join(Cut.ToString(), Mark, what, (all.TryGetValue(id, out Buddy b) ? b.Key : 0).ToString(), Name, Color.ToString("x6"), ((int)Doing).ToString(), (room != 0 ? room : Room).ToString(), Version)));

        internal void Hear(ulong from, byte[] letter, double time)
        {
            now = time;
            if (from == Me || letter.Length > 400) return;
            string[] said = Encoding.UTF8.GetString(letter).Split(Cut);
            if (said.Length < 8 || said[0] != Mark) return;
            string what = said[1];
            all.TryGetValue(from, out Buddy? b);
            bool hasCode = Shared && uint.TryParse(said[2], out uint key) && key == Secret && what == "add";
            if (b == null || b.Out)
            {
                // Whoever has the code is welcome, also after having been taken off the list. Anybody else only once.
                if (!hasCode && (b != null || !Known(from))) { if (b == null) wrong[from] = wrong.TryGetValue(from, out int times) ? times + 1 : 1; return; }
                if (all.Values.Count(x => !x.Out) >= Most) return;
                b = New(from);
                Read(b, said);
                Added(b);
                Save();
                Call(b, "hi");
                return;
            }
            bool wasHere = Here(b), wasAsking = b.Asking;
            string oldName = b.Name;
            if (what == "bye") { b.Heard = -1e9; b.Room = 0; Save(); return; }
            Read(b, said);
            if (wasAsking) { b.Asking = false; Added(b); }
            if (!wasHere) { Call(b, "hi"); Save(); } else if (wasAsking || oldName != b.Name) Save();
            if (what == "add" && !wasAsking) Call(b, "hi");
            switch (what)
            {
                case "wave": Waved(b); break;
                case "come": if (b.Room != 0) Invited(b, b.Room); break;
                case "knock": if (Welcome(b.Id) is var room && room != 0) Say(b.Id, "open", room); break;
                case "open": if (b.Room != 0) LetIn(b, b.Room); break;
            }
        }

        private void Read(Buddy b, string[] said)
        {
            string name = Tidy(said[3]);
            if (name != "") b.Name = name;
            if (int.TryParse(said[4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int color)) b.Color = color & 0xFFFFFF;
            b.Doing = int.TryParse(said[5], out int doing) && doing is >= 0 and <= 2 ? (Doing)doing : Doing.Menu;
            b.Room = ulong.TryParse(said[6], out ulong room) ? room : 0;
            b.Version = said[7].Length > 12 ? "" : said[7];
            b.Heard = now;
            b.Seen = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private Buddy New(ulong id) => all[id] = new Buddy { Id = id, Key = all.TryGetValue(id, out Buddy old) ? old.Key : 0, Won = old?.Won ?? 0, Lost = old?.Lost ?? 0 };

        /// <summary>Names come from other computers: one line, no odd signs, not too long.</summary>
        internal static string Tidy(string name)
        {
            string plain = new string(name.Where(c => !char.IsControl(c) && !char.IsSurrogate(c)).ToArray()).Trim();
            return plain.Length > NameLength ? plain.Substring(0, NameLength).Trim() : plain;
        }

        // ---- the file

        private void Load()
        {
            if (file == null || !File.Exists(file)) return;
            foreach (string line in File.ReadAllLines(file))
            {
                string[] w = line.Split('\t');
                if (w[0] == "me" && w.Length >= 5 && uint.TryParse(w[1], out uint secret))
                {
                    Secret = secret;
                    if (Tidy(w[2]) != "") Name = Tidy(w[2]);
                    if (int.TryParse(w[3], out int color)) Color = color;
                    Shared = w[4] == "1";
                }
                else if (w[0] is "friend" or "out" && w.Length >= 9 && ulong.TryParse(w[1], out ulong id) && id != Me)
                {
                    var b = new Buddy { Id = id, Out = w[0] == "out", Name = Tidy(w[2]), Asking = w[8] == "1" };
                    int.TryParse(w[3], out b.Color); uint.TryParse(w[4], out b.Key); long.TryParse(w[5], out b.Seen); int.TryParse(w[6], out b.Won); int.TryParse(w[7], out b.Lost);
                    all[id] = b;
                }
            }
        }

        private void Save()
        {
            if (file == null) return;
            string Plain(string s) => s.Replace('\t', ' ');
            var lines = new List<string> { string.Join("\t", "me", Secret, Plain(Name), Color, Shared ? 1 : 0) };
            lines.AddRange(all.Values.Select(b => string.Join("\t", b.Out ? "out" : "friend", b.Id, Plain(b.Name), b.Color, b.Key, b.Seen, b.Won, b.Lost, b.Asking ? 1 : 0)));
            File.WriteAllLines(file + ".new", lines);
            if (File.Exists(file)) File.Delete(file);
            File.Move(file + ".new", file);
        }
    }
}
