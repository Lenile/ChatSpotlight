using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;

namespace ChatSpotlight.Core;

/// <summary>
/// Zone au sol autour de son personnage, qui montre la portée du mode Proxi
/// pendant qu'on la règle, puis s'efface toute seule.
/// Chaque point du bord est posé sur le décor (sol, marches, objets), comme une marque au sol.
/// </summary>
public sealed class RangePreview
{
    /// <summary>Temps (secondes) pendant lequel la zone reste visible après le dernier réglage.</summary>
    private const double VisibleSeconds = 3.0;

    /// <summary>Durée du fondu à la fin.</summary>
    private const double FadeSeconds = 1.0;

    private const int Segments = 120;

    /// <summary>Hauteur (yalms) au-dessus des pieds d'où l'on cherche le sol, et profondeur max de la recherche.</summary>
    private const float ProbeAbove = 2f;
    private const float ProbeDepth = 8f;

    /// <summary>Petit décalage pour que le trait ne s'enfonce pas dans le sol.</summary>
    private const float Lift = 0.03f;

    private static readonly Vector4 Color = new(0.40f, 0.80f, 1.00f, 1f);

    private readonly Vector3[] ground = new Vector3[Segments + 1];
    private readonly Vector2[] screen = new Vector2[Segments + 1];
    private readonly bool[] visible = new bool[Segments + 1];

    private float range;
    private DateTime shownAt = DateTime.MinValue;

    // Cache : on ne recalcule le relief que si la portée change ou si l'on bouge.
    private float cachedRange = -1f;
    private Vector3 cachedCenter;
    private Vector3 groundCenter;

    /// <summary>Affiche (ou garde affichée) la zone pour cette portée.</summary>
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

        var center = me.Position;
        if (Math.Abs(range - cachedRange) > 0.01f || Vector3.DistanceSquared(center, cachedCenter) > 0.04f)
            UpdateGround(center);

        // Plein pendant le réglage, puis fondu sur la dernière seconde.
        var alpha = (float)Math.Clamp((VisibleSeconds - since) / FadeSeconds, 0.0, 1.0);
        var fill = ImGui.GetColorU32(Color with { W = 0.13f * alpha });
        var edge = ImGui.GetColorU32(Color with { W = 0.95f * alpha });
        var edgeShadow = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f * alpha));

        for (var i = 0; i <= Segments; i++)
            visible[i] = Plugin.GameGui.WorldToScreen(ground[i], out screen[i]);

        var drawList = ImGui.GetBackgroundDrawList();

        // Remplissage léger : un éventail de triangles depuis le centre, posé sur le sol.
        if (Plugin.GameGui.WorldToScreen(groundCenter, out var centerScreen))
        {
            for (var i = 1; i <= Segments; i++)
            {
                if (visible[i - 1] && visible[i])
                    drawList.AddTriangleFilled(centerScreen, screen[i - 1], screen[i], fill);
            }
        }

        // Bord : trait fin avec une ombre discrète, coupé là où il passe derrière la caméra.
        for (var i = 1; i <= Segments; i++)
        {
            if (!visible[i - 1] || !visible[i])
                continue;
            drawList.AddLine(screen[i - 1], screen[i], edgeShadow, 3.5f);
            drawList.AddLine(screen[i - 1], screen[i], edge, 1.8f);
        }

        // Étiquette, posée sur le bord le plus proche du bas de l'écran (en général côté caméra).
        var best = -1;
        for (var i = 0; i < Segments; i++)
        {
            if (visible[i] && (best < 0 || screen[i].Y > screen[best].Y))
                best = i;
        }

        if (best >= 0)
        {
            var text = Loc.T("proximity_range_label", range.ToString("0"));
            var size = ImGui.CalcTextSize(text);
            var pos = screen[best] - new Vector2(size.X / 2f, size.Y + 6f);
            drawList.AddText(pos + new Vector2(1, 1), edgeShadow, text);
            drawList.AddText(pos, edge, text);
        }
    }

    /// <summary>Cherche la hauteur du sol sous chaque point du cercle.</summary>
    private void UpdateGround(Vector3 center)
    {
        cachedRange = range;
        cachedCenter = center;
        groundCenter = GroundAt(center.X, center.Z, center.Y);

        for (var i = 0; i <= Segments; i++)
        {
            var angle = i * MathF.Tau / Segments;
            ground[i] = GroundAt(
                center.X + MathF.Cos(angle) * range,
                center.Z + MathF.Sin(angle) * range,
                center.Y);
        }
    }

    private static Vector3 GroundAt(float x, float z, float referenceY)
    {
        var origin = new Vector3(x, referenceY + ProbeAbove, z);
        try
        {
            if (BGCollisionModule.RaycastMaterialFilter(origin, -Vector3.UnitY, out var hit, ProbeAbove + ProbeDepth))
                return hit.Point + new Vector3(0f, Lift, 0f);
        }
        catch
        {
            // Pas de collision disponible (chargement de zone…) : on reste à hauteur des pieds.
        }

        return new Vector3(x, referenceY + Lift, z);
    }
}
