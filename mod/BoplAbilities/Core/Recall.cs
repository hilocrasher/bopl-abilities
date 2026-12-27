using BoplFixedMath;
using HarmonyLib;

namespace BoplAbilities.Core
{
    /// <summary>For things on the map that do something when their owner presses the button of the ability once more.</summary>
    internal static class Recall
    {
        /// <summary>How long each of the three has been getting ready.</summary>
        internal static readonly AccessTools.FieldRef<SlimeController, Fix[]> Timers = AccessTools.FieldRefAccess<SlimeController, Fix[]>("abilityCooldownTimers");

        /// <param name="letGo">Remembers that the button was up in between. The press that made the thing doesn't count.</param>
        internal static bool Pressed(int owner, int button, ref bool letGo, Vec2 near)
        {
            Player? player = PlayerHandler.Get().GetPlayer(owner);
            if (player == null || !player.IsAlive || button < 0) return false;
            if (!player.AbilityButtonIsDown(button)) { letGo = true; return false; }
            if (!letGo) return false;
            letGo = false;
            // Once the ability is ready again, the button starts a new one instead.
            FixTransform? body = Crowd.Body(owner, near);
            SlimeController? slime = body != null ? Crowd.SlimeOf(body) : null;
            return slime == null || button >= slime.abilities.Count || Timers(slime)[button] < slime.abilities[button].GetCooldown();
        }
    }
}
