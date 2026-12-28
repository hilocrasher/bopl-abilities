using GameImprovements.Extras;
using GameImprovements.Online;
using HarmonyLib;

namespace GameImprovements.Core
{
    /// <summary>While one of the mod's pages is open, the screen behind it hears no keys and no controller.</summary>
    internal static class Front
    {
        private static bool menuOff;

        internal static bool Busy => FriendList.Busy || SettingsPage.Busy;

        internal static void Install(Harmony harmony)
        {
            foreach (System.Type part in new[] { typeof(NoSelecting), typeof(NoJoining), typeof(NoStarting), typeof(NoLeaving), typeof(NoExitMenu) }) harmony.PatchAll(part);
            Stage.Every("front", Tick);
        }

        private static void Tick()
        {
            if (Busy == menuOff) return;
            menuOff = Busy;
            if (menuOff) MenuInputHandler.Disable(); else MenuInputHandler.Enable();
        }

        [HarmonyPatch(typeof(CharacterSelectBox), "Update")]
        private static class NoSelecting { private static bool Prefix() => !Busy; }

        [HarmonyPatch(typeof(CharSelectClickToJoin), "LateUpdate")]
        private static class NoJoining { private static bool Prefix() => !Busy; }

        [HarmonyPatch(typeof(CharacterSelectHandler), "Update")]
        private static class NoStarting { private static bool Prefix() => !Busy; }

        [HarmonyPatch(typeof(ExitGameMenu), "Update")]
        private static class NoExitMenu { private static bool Prefix() => !Busy; }

        /// <summary>That screen has to keep running for the others in the lobby, it just mustn't hear Escape. It only listens while nobody uses the keyboard.</summary>
        [HarmonyPatch(typeof(CharacterSelectHandler_online), "Update")]
        private static class NoLeaving
        {
            private static void Prefix(out bool? __state)
            {
                __state = Busy ? CharacterSelectBox.keyboardMouseIsOccupied : (bool?)null;
                if (Busy) CharacterSelectBox.keyboardMouseIsOccupied = true;
            }
            private static void Finalizer(bool? __state) { if (__state is { } before) CharacterSelectBox.keyboardMouseIsOccupied = before; }
        }
    }
}
