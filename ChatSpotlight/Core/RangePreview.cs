using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ChatSpotlight.Core;

/// <summary>
/// Cercle au sol autour de son personnage, qui montre la portée du mode Proxi
/// pendant qu'on la règle, puis s'efface tout seul.
/// </summary>
public sealed class RangePreview
{
    /// <summary>Temps (secondes) pendant lequel le cercle reste visible après le dernier réglage.</summary>
    private const double VisibleSeconds = 3.0;

    /// <summary>Durée du fondu à la fin.</summary>
    private const double FadeSeconds = 1.0;

    private const int Segments = 96;

    private static readonly Vector4 Color = new(0.40f, 0.80f, 1.00f, 1f);

    private readonly List<Vector2> points = new(Segments + 1);
    private float range;
    private DateTime shownAt = DateTime.MinValue;

    /// <summary>Affiche (ou garde affiché) le cercle pour cette portée.</summary>
    public void Show(float yalms)
    {
        range = yalms;
        shownAt = DateTime.Now;
    }

    public void Draw()
    {
        var since = (DateTime.Now - shownAt).TotalSeconds;
        if (since > VisibleSeconds)
            return;

        var me = Plugin.ObjectTable.LocalPlayer;
        if (me == null)
            return;

        // Plein pendant le réglage, puis fondu sur la dernière seconde.
        var alpha = (float)Math.Clamp((VisibleSeconds - since) / FadeSeconds, 0.0, 1.0);
        var line = ImGui.GetColorU32(Color with { W = 0.9f * alpha });
        var shadow = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f * alpha));

        var drawList = ImGui.GetBackgroundDrawList();
        var center = me.Position;

        // Le cercle est tracé par morceaux : les points derrière la caméra coupent la ligne.
        points.Clear();
        for (var i = 0; i <= Segments; i++)
        {
            var angle = i * MathF.Tau / Segments;
            var world = center + new Vector3(MathF.Cos(angle) * range, 0f, MathF.Sin(angle) * range);

            if (Plugin.GameGui.WorldToScreen(world, out var screen))
            {
                points.Add(screen);
            }
            else
            {
                Flush(drawList, line, shadow);
            }
        }

        Flush(drawList, line, shadow);

        // Étiquette au bord du cercle, côté caméra si possible.
        var labelWorld = center + new Vector3(0f, 0f, range);
        if (Plugin.GameGui.WorldToScreen(labelWorld, out var labelPos))
        {
            var text = Loc.T("proximity_range_label", range.ToString("0"));
            var size = ImGui.CalcTextSize(text);
            var pos = labelPos - new Vector2(size.X / 2f, size.Y + 4f);
            drawList.AddText(pos + new Vector2(1, 1), shadow, text);
            drawList.AddText(pos, line, text);
        }
    }

    private void Flush(ImDrawListPtr drawList, uint line, uint shadow)
    {
        for (var i = 1; i < points.Count; i++)
        {
            drawList.AddLine(points[i - 1], points[i], shadow, 5f);
            drawList.AddLine(points[i - 1], points[i], line, 2.5f);
        }

        points.Clear();
    }
}
