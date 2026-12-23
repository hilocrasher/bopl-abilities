using System.Collections.Generic;
using HarmonyLib;

namespace BoplAbilities.Online
{
    /// <summary>
    /// The game can compare checksums between players but ships with that off. Switched on as it is,
    /// it writes down the whole match on every tick and ends the match on the first difference. This
    /// keeps the game's own messages, compares twice a second, and only puts up a sign.
    /// </summary>
    internal static class SyncCheck
    {
        private const uint Every = 30;
        private const int InARow = 3;
        private const int Keep = 40;

        private static readonly Dictionary<int, int> Wrong = new Dictionary<int, int>();
        private static bool reported;

        internal static bool Reported => reported;

        internal static void Reset()
        {
            Wrong.Clear();
            if (reported) ModMatch.ReportApart(false);
            reported = false;
        }

        /// <summary>Compares what we have with what a friend sent, and forgets both. Returns true once it's sure something is off.</summary>
        internal static bool Compare(int playerId, List<ChecksumPacket> ours, List<ChecksumPacket> theirs)
        {
            for (int i = 0; i < theirs.Count; i++)
            {
                int match = ours.FindIndex(o => o.seqNumber == theirs[i].seqNumber && o.level == theirs[i].level);
                if (match < 0) continue; // we may not be there yet
                Wrong.TryGetValue(playerId, out int wrong);
                Wrong[playerId] = ours[match].checkSum == theirs[i].checkSum ? 0 : wrong + 1;
                ours.RemoveAt(match);
                theirs.RemoveAt(i--);
            }
            if (ours.Count > Keep) ours.RemoveRange(0, ours.Count - Keep);
            if (theirs.Count > Keep) theirs.RemoveRange(0, theirs.Count - Keep);
            return Wrong.TryGetValue(playerId, out int count) && count >= InARow;
        }

        [HarmonyPatch(typeof(Host), nameof(Host.Init), typeof(List<Client>), typeof(int), typeof(byte), typeof(int), typeof(bool))]
        internal static class Begin
        {
            private static void Prefix(ref bool checkForDesyncs)
            {
                Reset();
                checkForDesyncs = checkForDesyncs || ModMatch.EveryoneMatches;
            }
        }

        [HarmonyPatch(typeof(Host), "SendChecksumToPlayer1")]
        internal static class Send
        {
            private static bool Prefix(Host __instance, uint seqNum, byte ___level, int ___localPlayerId, List<Client> ___clients)
            {
                if (seqNum % Every != 0) return false;
                ulong sum = Updater.ComputeChecksum();
                foreach (Client client in ___clients)
                {
                    if (___localPlayerId == 1) client.localChecksums.Add(new ChecksumPacket { seqNumber = seqNum, checkSum = sum, level = ___level });
                    else if (client.PlayerId == 1) client.SendChecksum(seqNum, ___level, sum, (byte)___localPlayerId);
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(Client), nameof(Client.CheckForDesyncs))]
        internal static class Check
        {
            private static bool Prefix(Client __instance, List<ChecksumPacket> ___receivedCheckSumPackets)
            {
                if (!Compare(__instance.PlayerId, __instance.localChecksums, ___receivedCheckSumPackets) || reported) return false;
                reported = true;
                Plugin.Log.LogError($"The match is out of sync with player {__instance.PlayerId}.");
                ModMatch.ReportApart(true);
                return false;
            }
        }
    }
}
