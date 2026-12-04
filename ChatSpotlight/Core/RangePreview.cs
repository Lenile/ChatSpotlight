using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;

namespace ChatSpotlight.Core;

/// <summary>
/// Zone au sol autour de son personnage, qui montre la portée du mode Proxi
/// pendant qu'on la règle, puis s'efface toute seule.
/// Le bord suit le sol à hauteur de pieds (marches, pentes douces), sans grimper sur les meubles.
/// </summary>
public sealed class RangePreview
{
    /// <summary>Temps (secondes) pendant lequel la zone reste visible après le dernier réglage.</summary>
    private const double VisibleSeconds = 3.0;

    /// <summary>Durée du fondu à la fin.</summary>
    private const double FadeSeconds = 1.0;

    private const int Segments = 120;

    /// <summary>On cherche le sol entre 1 yalm au-dessus et 2 yalms en dessous des pieds.</summary>
    private const float ProbeAbove = 1f;
    private const float ProbeBelow = 2f;

    /// <summary>Un sol trouvé à plus de 1,5 yalm de la hauteur des pieds est ignoré (meuble, autre étage…).</summary>
    private const float MaxHeightGap = 1.5f;

    /// <summary>Petit décalage pour que le trait ne s'enfonce pas dans le sol.</summary>
    private const float Lift = 0.03f;

    private static readonly Vector4 Color = new(0.40f, 0.80f, 1.00f, 1f);

    private readonly float[] rawHeights = new float[Segments];
    private readonly float[] heights = new float[Segments];
    private readonly float[] window = new float[5];

    private readonly Vector2[] outer = new Vector2[Segments + 1];
    private readonly Vector2[] inner = new Vector2[Segments + 1];
    private readonly bool[] outerVisible = new bool[Segments + 1];
    private readonly bool[] innerVisible = new bool[Segments + 1];

    private float range;
    private DateTime shownAt = DateTime.MinValue;

    // Cache : on ne recalcule le relief que si la portée change ou si l'on bouge.
    private float cachedRange = -1f;
    private Vector3 cachedCenter;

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
            UpdateHeights(center);

        // Plein pendant le réglage, puis fondu sur la dernière seconde.
        var alpha = (float)Math.Clamp((VisibleSeconds - since) / FadeSeconds, 0.0, 1.0);
        var band = ImGui.GetColorU32(Color with { W = 0.22f * alpha });
        var edge = ImGui.GetColorU32(Color with { W = 0.95f * alpha });
        var edgeShadow = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f * alpha));

        // Bande colorée le long du bord, côté intérieur : on voit la limite posée au sol.
        var bandWidth = Math.Clamp(range * 0.12f, 0.25f, 0.8f);

        for (var i = 0; i <= Segments; i++)
        {
            var k = i % Segments;
            var angle = k * MathF.Tau / Segments;
            var dir = new Vector3(MathF.Cos(angle), 0f, MathF.Sin(angle));
            var y = heights[k] + Lift;

            var outerWorld = new Vector3(center.X, y, center.Z) + dir * range;
            var innerWorld = new Vector3(center.X, y, center.Z) + dir * Math.Max(0.1f, range - bandWidth);

            outerVisible[i] = Plugin.GameGui.WorldToScreen(outerWorld, out outer[i]);
            innerVisible[i] = Plugin.GameGui.WorldToScreen(innerWorld, out inner[i]);
        }

        // Au-delà de cette longueur à l'écran, un morceau est forcément mal projeté (trop près de la caméra) : on le saute.
        var display = ImGui.GetIO().DisplaySize;
        var maxSegment = Math.Max(display.X, display.Y) * 0.2f;

        var drawList = ImGui.GetBackgroundDrawList();

        for (var i = 1; i <= Segments; i++)
        {
            if (!outerVisible[i - 1] || !outerVisible[i])
                continue;
            if (Vector2.Distance(outer[i - 1], outer[i]) > maxSegment)
                continue;

            if (innerVisible[i - 1] && innerVisible[i]
                && Vector2.Distance(inner[i - 1], inner[i]) <= maxSegment
                && Vector2.Distance(outer[i], inner[i]) <= maxSegment)
            {
                drawList.AddQuadFilled(outer[i - 1], outer[i], inner[i], inner[i - 1], band);
            }

            drawList.AddLine(outer[i - 1], outer[i], edgeShadow, 3.5f);
            drawList.AddLine(outer[i - 1], outer[i], edge, 1.8f);
        }

        // Étiquette, posée sur le bord visible le plus bas de l'écran (en général côté caméra),
        // en restant dans l'écran.
        var best = -1;
        for (var i = 0; i < Segments; i++)
        {
            if (!outerVisible[i] || outer[i].Y > display.Y - 40f || outer[i].X < 60f || outer[i].X > display.X - 60f)
                continue;
            if (best < 0 || outer[i].Y > outer[best].Y)
                best = i;
        }

        if (best >= 0)
        {
            var text = Loc.T("proximity_range_label", range.ToString("0"));
            var size = ImGui.CalcTextSize(text);
            var pos = outer[best] - new Vector2(size.X / 2f, size.Y + 6f);
            drawList.AddText(pos + new Vector2(1, 1), edgeShadow, text);
            drawList.AddText(pos, edge, text);
        }
    }

    /// <summary>Cherche la hauteur du sol sous chaque point du bord, puis lisse pour éviter les pics.</summary>
    private void UpdateHeights(Vector3 center)
    {
        cachedRange = range;
        cachedCenter = center;

        for (var i = 0; i < Segments; i++)
        {
            var angle = i * MathF.Tau / Segments;
            rawHeights[i] = GroundHeight(
                center.X + MathF.Cos(angle) * range,
                center.Z + MathF.Sin(angle) * range,
                center.Y);
        }

        // Médiane sur 5 voisins : un objet isolé (caisse, pied de table) ne crée pas de pic.
        for (var i = 0; i < Segments; i++)
        {
            for (var j = 0; j < window.Length; j++)
                window[j] = rawHeights[(i + j - 2 + Segments) % Segments];
            Array.Sort(window);
            heights[i] = window[2];
        }
    }

    private static float GroundHeight(float x, float z, float feetY)
    {
        var origin = new Vector3(x, feetY + ProbeAbove, z);
        try
        {
            if (BGCollisionModule.RaycastMaterialFilter(origin, -Vector3.UnitY, out var hit, ProbeAbove + ProbeBelow)
                && Math.Abs(hit.Point.Y - feetY) <= MaxHeightGap)
                return hit.Point.Y;
        }
        catch
        {
            // Pas de collision disponible (chargement de zone…) : on reste à hauteur des pieds.
        }

        return feetY;
    }
}
