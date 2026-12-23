using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BoplAbilities.Online;
using static BoplAbilities.SelfTest.Script;
using static BoplAbilities.SelfTest.SelfTestPlugin;

namespace BoplAbilities.SelfTest
{
    /// <summary>The parts of online play that one computer can test: comparing mods, and noticing that a match came apart.</summary>
    internal static class OnlineScenarios
    {
        internal static IEnumerator All()
        {
            Say("-- online checks");
            string mine = Fingerprint.Mine; string[] parts = mine.Split('|');
            Say($"  mine: {mine}");
            Check(parts.Length == 3 && parts.All(p => p.Length > 0) && Fingerprint.Mine == mine, "my mods have a short, steady description");
            ModMatch signs = ModMatch.Instance!;
            Check(signs != null && SteamManager.instance.checkForDesyncs == false, "the online check is running, the game's own strict one is still off");
            var friend = new List<(string, string, string)> { ("1", "Sam", mine) };
            bool menus = GameSession.inMenus; GameSession.inMenus = true;

            signs!.Pretend(mine, friend, false, 20f);
            Check(signs.Differences.Count == 0 && ModMatch.EveryoneMatches, "same mods: all good"); yield return 2; yield return Photo("o1-same"); yield return 20;
            friend[0] = ("1", "Sam", ""); signs.Pretend(mine, friend, false, 1f);
            Check(signs.Differences.Count == 0 && !ModMatch.EveryoneMatches, "a friend who just joined gets a moment");
            signs.Pretend(mine, friend, false, 20f);
            Check(signs.Differences.Single() == "Sam doesn't have BoplAbilities", "no mod: says so");
            friend = new List<(string, string, string)> { ("1", "Sam", ""), ("2", "Alex", $"0.1.0|{parts[1]}|{parts[2]}"), ("3", "Jo", $"{parts[0]}|00000000|{parts[2]}") };
            signs.Pretend(mine, friend, false, 20f);
            Check(signs.Differences.SequenceEqual(new[] { "Sam doesn't have BoplAbilities", $"Alex has version 0.1.0, you have {parts[0]}", "Jo has different ability settings" }), $"three friends, three reasons ({string.Join("; ", signs.Differences)})");
            yield return 2; yield return Photo("o2-different"); yield return 20;
            GameSession.inMenus = false; signs.Pretend(mine, friend, true, 20f); yield return 2; yield return Photo("o3-apart"); yield return 20;
            GameSession.inMenus = menus; signs.StopPretending(); yield return 80;
            Check(signs.Differences.Count == 0, "outside a lobby there is no sign");

            SyncCheck.Reset();
            var ours = new List<ChecksumPacket>(); var theirs = new List<ChecksumPacket>();
            bool Round(uint tick, ulong a, ulong b, byte level = 1) { ours.Add(new ChecksumPacket { seqNumber = tick, checkSum = a, level = level }); theirs.Add(new ChecksumPacket { seqNumber = tick, checkSum = b, level = level }); return SyncCheck.Compare(2, ours, theirs); }
            Check(Enumerable.Range(1, 50).All(i => !Round((uint)i * 30, (ulong)i, (ulong)i)) && ours.Count == 0 && theirs.Count == 0, "matching checksums: quiet, and nothing piles up");
            Check(!Round(2000, 1, 2) && !Round(2030, 1, 2) && Round(2060, 1, 2), "three different ones in a row: out of sync");
            SyncCheck.Reset();
            Check(!Round(3000, 1, 2) && !Round(3030, 1, 1) && !Round(3060, 1, 2) && !Round(3090, 1, 2), "a single hiccup doesn't raise the alarm");
            SyncCheck.Reset();
            for (uint i = 0; i < 200; i++) { ours.Add(new ChecksumPacket { seqNumber = i, checkSum = i, level = 1 }); if (i % 3 == 0) { theirs.Add(new ChecksumPacket { seqNumber = i, checkSum = i, level = 1 }); } SyncCheck.Compare(2, ours, theirs); }
            Check(ours.Count <= 40 && theirs.Count == 0, "lost messages don't pile up");
            SyncCheck.Reset();
        }
    }
}
