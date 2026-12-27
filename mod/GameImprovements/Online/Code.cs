using System.Text;
using System.Text.RegularExpressions;

namespace GameImprovements.Online
{
    /// <summary>
    /// The twelve letters that friends give each other. Inside are who somebody is, a secret that only people with the
    /// code know, and a check, so a typo never adds a stranger.
    /// </summary>
    internal static class Code
    {
        private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no I, O, 0 or 1, they look too much alike
        internal const int Length = 12, SecretBits = 20;
        private const ulong People = 0x0110000100000000UL;

        private static uint Stir(ulong x)
        {
            x ^= x >> 33; x *= 0xFF51AFD7ED558CCDUL;
            x ^= x >> 33; x *= 0xC4CEB9FE1A85EC53UL;
            return (uint)(x ^ x >> 33);
        }

        internal static string Write(ulong id, uint secret)
        {
            secret &= (1u << SecretBits) - 1;
            ulong all = (ulong)((uint)id ^ Stir(secret + 77UL)) << SecretBits | secret;
            all = all << 8 | Stir(all) & 0xFF;
            var made = new StringBuilder();
            for (int i = Length - 1; i >= 0; i--) made.Append(Letters[(int)(all >> 5 * i & 31)]);
            return made.ToString();
        }

        /// <summary>What somebody typed or pasted, down to the letters that count.</summary>
        internal static string Clean(string typed)
        {
            var made = new StringBuilder();
            foreach (char c in typed.ToUpperInvariant())
            {
                char real = c == 'I' || c == '1' ? 'L' : c == 'O' || c == '0' ? 'Q' : c;
                if (Letters.IndexOf(real) >= 0 && made.Length < Length + 1) made.Append(real);
            }
            return made.ToString();
        }

        /// <summary>The code in the middle of a whole message, or just what's there without the odd signs.</summary>
        internal static string Find(string text)
        {
            if (text.Length > 2000) text = text.Substring(0, 2000);
            foreach (Match m in Regex.Matches(text, @"(?<![A-Za-z0-9])[A-Za-z0-9]{4}[- ]?[A-Za-z0-9]{4}[- ]?[A-Za-z0-9]{4}(?![A-Za-z0-9])"))
                if (Read(m.Value, out _, out _)) return Clean(m.Value);
            string rest = Clean(Regex.Match(text, @"[A-Za-z0-9]{4}-[A-Za-z0-9]{4}-[A-Za-z0-9]{4}") is { Success: true } close ? close.Value : text);
            return rest.Length > Length ? rest.Substring(0, Length) : rest;
        }

        /// <summary>In groups of four, easier to read out loud.</summary>
        internal static string Pretty(string code)
        {
            var made = new StringBuilder();
            for (int i = 0; i < code.Length; i++) { if (i > 0 && i % 4 == 0) made.Append('-'); made.Append(code[i]); }
            return made.ToString();
        }

        internal static bool Read(string typed, out ulong id, out uint secret)
        {
            string code = Clean(typed);
            id = 0;
            secret = 0;
            if (code.Length != Length) return false;
            ulong all = 0;
            foreach (char c in code) all = all << 5 | (uint)Letters.IndexOf(c);
            uint check = (uint)(all & 0xFF);
            all >>= 8;
            if ((Stir(all) & 0xFF) != check) return false;
            secret = (uint)(all & (1u << SecretBits) - 1);
            id = People | (uint)(all >> SecretBits) ^ Stir(secret + 77UL);
            return true;
        }
    }
}
