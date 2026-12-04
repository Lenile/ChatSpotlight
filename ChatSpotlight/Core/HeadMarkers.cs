using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ChatSpotlight.Core;

/// <summary>
/// Dessine un repère coloré au-dessus de la tête des membres qui viennent de parler,
/// pour les retrouver dans la foule.
/// </summary>
public sealed class HeadMarkers
{
    private readonly Plugin plugin;

    public HeadMarkers(Plugin plugin) => this.plugin = plugin;

    public void Draw()
    {
        if (Plugin.ObjectTable.LocalPlayer == null)
            return;

        var drawList = ImGui.GetBackgroundDrawList();

        foreach (var group in plugin.Configuration.Groups)
        {
            if (!group.HeadMarker || !group.IsActive)
                continue;

            foreach (var member in group.Members)
            {
                var since = plugin.Watcher.SecondsSinceSpoke(group.Id, member);
                if (since == null || since > group.SpeakingSeconds)
                    continue;

                var pc = plugin.Players.FindCharacter(member);
                if (pc != null)
                    DrawMarker(drawList, pc.Position, member.Name, member.Color, since.Value, group.SpeakingSeconds);
            }

            // Mode Proxi : les gens hors du groupe qui viennent de parler à portée.
            if (!group.ProximityMode)
                continue;

            foreach (var speaker in plugin.Watcher.RecentProximitySpeakers(group.Id, group.SpeakingSeconds))
            {
                if (group.Find(speaker.Name, speaker.World) != null)
                    continue;

                var pc = plugin.Players.FindCharacter(speaker.Name, speaker.World);
                if (pc == null)
                    continue;

                var since = (DateTime.Now - speaker.Time).TotalSeconds;
                DrawMarker(drawList, pc.Position, speaker.Name, SpotlightGroup.ColorFor(speaker.Name), since, group.SpeakingSeconds);
            }
        }
    }

    private static void DrawMarker(ImDrawListPtr drawList, Vector3 position, string label, Vector4 baseColor, double since, float duration)
    {
        var head = position + new Vector3(0, 2.3f, 0);
        if (!Plugin.GameGui.WorldToScreen(head, out var screen))
            return;

        // Le repère s'estompe vers la fin de la durée.
        var fade = (float)Math.Clamp(1.0 - (since / duration), 0.15, 1.0);
        var color = baseColor with { W = fade };
        var outline = new Vector4(0f, 0f, 0f, 0.8f * fade);

        var pulse = 1f + 0.15f * MathF.Sin((float)since * 6f);
        var radius = 9f * pulse;

        drawList.AddCircleFilled(screen, radius + 2f, ImGui.GetColorU32(outline));
        drawList.AddCircleFilled(screen, radius, ImGui.GetColorU32(color));

        var size = ImGui.CalcTextSize(label);
        var pos = new Vector2(screen.X - size.X / 2f, screen.Y - radius - size.Y - 4f);
        drawList.AddText(pos + new Vector2(1, 1), ImGui.GetColorU32(outline), label);
        drawList.AddText(pos, ImGui.GetColorU32(color), label);
    }
}
