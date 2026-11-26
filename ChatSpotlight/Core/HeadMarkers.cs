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
            if (!group.HeadMarker || !group.WindowOpen)
                continue;

            foreach (var member in group.Members)
            {
                var since = plugin.Watcher.SecondsSinceSpoke(group.Id, member);
                if (since == null || since > group.SpeakingSeconds)
                    continue;

                var pc = plugin.Players.FindCharacter(member);
                if (pc == null)
                    continue;

                var head = pc.Position + new Vector3(0, 2.3f, 0);
                if (!Plugin.GameGui.WorldToScreen(head, out var screen))
                    continue;

                // Le repère s'estompe vers la fin de la durée.
                var fade = (float)Math.Clamp(1.0 - (since.Value / group.SpeakingSeconds), 0.15, 1.0);
                var color = member.Color with { W = fade };
                var outline = new Vector4(0f, 0f, 0f, 0.8f * fade);

                var pulse = 1f + 0.15f * MathF.Sin((float)since.Value * 6f);
                var radius = 9f * pulse;

                drawList.AddCircleFilled(screen, radius + 2f, ImGui.GetColorU32(outline));
                drawList.AddCircleFilled(screen, radius, ImGui.GetColorU32(color));

                var label = member.Name;
                var size = ImGui.CalcTextSize(label);
                var pos = new Vector2(screen.X - size.X / 2f, screen.Y - radius - size.Y - 4f);
                drawList.AddText(pos + new Vector2(1, 1), ImGui.GetColorU32(outline), label);
                drawList.AddText(pos, ImGui.GetColorU32(color), label);
            }
        }
    }
}
