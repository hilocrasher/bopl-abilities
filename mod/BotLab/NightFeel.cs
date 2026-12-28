using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameImprovements.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GameImprovements.BotLab
{
    internal sealed partial class NightLab
    {
        /// <summary>night=feel: two controllers in a match, one from the launcher's helper, and what each of them is told to feel.</summary>
        private IEnumerator FeelPart()
        {
            Pads.InFront = () => true;
            Check(Settings.Get().Rumble != 0, $"the game's own setting for rumble: {Settings.Get().Rumble}");
            for (float t = 0f; t < 40f && !Gamepad.all.Any(Pads.IsStandIn); t += Time.unscaledDeltaTime) yield return null;
            Gamepad mac = Gamepad.all.FirstOrDefault(Pads.IsStandIn);
            Check(mac != null, "the helper's controller is here");
            if (mac == null) yield break;
            var most = new Dictionary<Gamepad, Vector2>();
            var pulls = new HashSet<string>();
            var lights = new Dictionary<Gamepad, Color>();
            var give = Feel.Give;
            Feel.Give = (p, t) =>
            {
                most.TryGetValue(p, out Vector2 m);
                most[p] = Vector2.Max(m, new Vector2(t.Low, t.High));
                lights[p] = t.Light;
                if (p == pad) pulls.Add(t.Right.ToString());
                give(p, t);
            };
            while (Time.realtimeSinceStartup < 1f) yield return null;
            yield return PadLab.Match(mac, pad);
            List<Player> players = PlayerHandler.Get().PlayerList();
            yield return For(6f);
            Check(lights[mac] != lights[pad], $"each light in its slime's color: {lights[mac]} and {lights[pad]}");
            IEnumerator Case(string name, System.Action act, System.Func<Vector2, Vector2, bool> good, float wait = 0.7f)
            {
                yield return For(0.8f);
                most.Clear();
                act(); yield return For(wait);
                most.TryGetValue(mac, out Vector2 a); most.TryGetValue(pad, out Vector2 b);
                Check(good(a, b), $"{name}: first {a.x:0.00}/{a.y:0.00}, second {b.x:0.00}/{b.y:0.00}");
            }
            yield return Case("nothing happens", () => { }, (a, b) => a == Vector2.zero && b == Vector2.zero, 0.5f);
            Camera.main.transform.parent.GetComponent<ShakableCamera>();
            yield return Case("the picture shakes", () => Camera.main.transform.parent.GetComponent<ShakableCamera>().AddTrauma(0.6f), (a, b) => a.x > 0.2f && b.x > 0.2f);
            yield return Case("second one jumps", () => InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South)), (a, b) => b.y > 0.1f && a == Vector2.zero, 0.25f);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return For(1.5f);
            Entry<float>("Haptics").Value = 0f;
            yield return Case("switched off", () => Camera.main.transform.parent.GetComponent<ShakableCamera>().AddTrauma(0.6f), (a, b) => a == Vector2.zero && b == Vector2.zero);
            Entry<float>("Haptics").Value = 1f;
            // right trigger as the button for the first ability: hold, let go, cool down
            yield return Case("loading and firing", () => InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.East) { leftStick = new Vector2(0f, 1f) }), (a, b) => b.y > 0.1f && a == Vector2.zero, 1.2f);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return For(0.6f);
            var other = FindObjectsOfType<PlayerCollision>().First(c => c.GetComponent<IPlayerIdHolder>().GetPlayerId() == players[1].Id);
            yield return Case("first one gets the second", () => other.killPlayer(players[0].Id, false, true, CauseOfDeath.Other), (a, b) => b.x > 0.6f && a.y > 0.5f, 0.6f);
            BotLab.Say("felt: " + string.Join(", ", Feel.Felt.Select(f => $"{f.Key} {f.Value}")) + "; triggers " + string.Join(" ", pulls));
            yield return For(1f);
        }
    }
}
