using System;
using System.Collections;
using System.Linq;
using AbilityWorkshop.Screens;
using AbilityWorkshop.Shop;
using UnityEngine;

namespace AbilityWorkshop.PartLab
{
    internal sealed partial class ShopLab
    {
        /// <summary>Sheets with the little film of every ability at a few moments. Orders: shop=films, with=Big,Twin, only=Bow,Mine, times=0.3,0.9.</summary>
        private IEnumerator Films()
        {
            Match(new[] { "Bow", "Grenade", "Dash" }, new[] { "Bow", "Grenade", "Dash" }, false);
            float until = Time.realtimeSinceStartup + 12f;
            while ((Slime(Me) == null || WinnerTriangleCanvas.instance == null) && Time.realtimeSinceStartup < until) yield return null;
            yield return Wait(1f);
            float[] times = Order("times", "0.15,0.75,1.3,1.75,2.4").Split(',').Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Part[] with = Order("with", "").Split(',').Where(w => w.Length > 0).Select(w => (Part)Enum.Parse(typeof(Part), w)).ToArray();
            string only = Order("only", "").Replace("_", " ");
            string[] names = only.Length > 0 ? only.Split(',') : Fits.Abilities.ToArray();
            var board = new Board("films", 32000);
            const int Rows = 6;
            float scale = 1920f / (times.Length * 790f);
            for (int from = 0; from < names.Length; from += Rows)
            {
                board.Clear();
                board.Backdrop(Draw.Navy);
                for (int row = 0; row < Rows && from + row < names.Length; row++)
                    for (int column = 0; column < times.Length; column++)
                    {
                        string name = names[from + row];
                        RectTransform cell = Draw.At(board.Root, "cell", 0f, 0f, 772f, 356f);
                        cell.pivot = new Vector2(0f, 1f);
                        cell.localScale = Vector3.one * scale;
                        cell.anchoredPosition = new Vector2(column * 790f * scale + 4f, -(row * 372f * scale + 4f));
                        Preview.Frozen = times[column];
                        try { new Preview().Paint(cell, 0f, 0f, 772f, 356f, Me, new Build(name, with), SteamManager.instance.abilityIcons.sprites.First(s => s.name == name).sprite, new[] { Me.AbilityIcons[0], Me.AbilityIcons[1] }); }
                        catch (Exception e) { failed++; Say($"FAIL {name} at {times[column]}: {e}"); }
                        if (column == 0) Draw.Words(cell, 14f, 8f, 500f, 60f, name, 52f, Color.black);
                    }
                yield return Shoot("films");
            }
            Preview.Frozen = null;
            var last = new Preview();
            last.Paint(board.Root, 0f, 0f, 772f, 356f, Me, new Build(names[0], with), SteamManager.instance.abilityIcons.sprites[5].sprite, new[] { Me.AbilityIcons[0], Me.AbilityIcons[1] });
            int pictures = 0; float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 3f) { last.Tick(); pictures++; yield return null; }
            Say($"it runs at {pictures / 3f:0} pictures a second");
        }
    }
}
