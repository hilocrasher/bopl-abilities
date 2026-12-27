namespace BoplShared
{
    /// <summary>
    /// Bots in an online match have no Steam account. The number they get instead can't belong to a person and says how
    /// good the bot is and what it's like, so every computer in the lobby knows the same about it.
    /// </summary>
    internal static class BotId
    {
        private const ulong Mark = 0xB0;

        internal static bool Is(ulong id) => id >> 56 == Mark;
        internal static ulong Make(int seat, int level, int persona) => Mark << 56 | (ulong)seat << 16 | (ulong)level << 8 | (uint)persona;
        internal static int Level(ulong id) => (int)(id >> 8 & 0xFF);
        internal static int Persona(ulong id) => (int)(id & 0xFF);
    }
}
