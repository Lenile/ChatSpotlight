using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using ChatSpotlight.Core;

namespace ChatSpotlight.Windows;

/// <summary>Fenêtre latérale d'un groupe : qui parle, et ce qu'ils disent.</summary>
public sealed class GroupWindow : Window
{
    private static readonly Vector4 Grey = new(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Vector4 Dim = new(0.45f, 0.45f, 0.45f, 1f);
    private static readonly Vector4 EmoteColor = new(0.95f, 0.85f, 0.6f, 1f);

    private readonly Plugin plugin;
    private readonly SpotlightGroup group;
    private int lastLineCount;
    private bool lastConfigOpen;

    public GroupWindow(Plugin plugin, SpotlightGroup group)
        : base(Title(group), ImGuiWindowFlags.NoFocusOnAppearing)
    {
        this.plugin = plugin;
        this.group = group;
        lastConfigOpen = !group.WindowOpen; // force l'application du réglage à la première image
        RespectCloseHotkey = false;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(220, 120),
            MaximumSize = new Vector2(4000, 4000),
        };
        Size = new Vector2(380, 420);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    private static string Title(SpotlightGroup g) => $"{g.Name}##ChatSpotlight{g.Id}";

    /// <summary>Appelé à chaque image par le plugin, que la fenêtre soit ouverte ou non.</summary>
    public void Sync()
    {
        // Le réglage a changé (case à cocher, commande, menu) → on suit le réglage.
        // Sinon c'est la fenêtre qui a changé (croix) → on met le réglage à jour.
        if (group.WindowOpen != lastConfigOpen)
        {
            IsOpen = group.WindowOpen;
            lastConfigOpen = group.WindowOpen;
        }
        else if (IsOpen != group.WindowOpen)
        {
            group.WindowOpen = IsOpen;
            lastConfigOpen = IsOpen;
            plugin.SaveConfiguration();
        }

        WindowName = Title(group);
        BgAlpha = Math.Clamp(group.Opacity, 0.05f, 1f);

        var flags = ImGuiWindowFlags.NoFocusOnAppearing;
        if (group.LockWindow)
            flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;
        Flags = flags;
    }

    public override void Draw()
    {
        ImGui.SetWindowFontScale(Math.Clamp(group.FontScale, 0.6f, 2.5f));

        if (!group.IsActive)
        {
            ImGui.TextColored(Grey, Loc.T("window_empty"));
            if (ImGui.Button(Loc.T("open_settings")))
                plugin.ToggleMainUi();
            return;
        }

        if (group.ShowMemberBar && group.Members.Count > 0)
            DrawMemberBar();

        if (group.ProximityMode)
        {
            ImGui.TextColored(Grey, Loc.T(
                "proxi_status",
                group.ProximityRange.ToString("0"),
                Players.CountInRange(group.ProximityRange)));
        }

        if ((group.ShowMemberBar && group.Members.Count > 0) || group.ProximityMode)
            ImGui.Separator();

        DrawLines();
    }

    /// <summary>Une pastille par membre : allumée s'il vient de parler, grisée s'il n'est pas dans le coin.</summary>
    private void DrawMemberBar()
    {
        var available = ImGui.GetContentRegionAvail().X;
        var x = 0f;

        for (var i = 0; i < group.Members.Count; i++)
        {
            var member = group.Members[i];
            var since = plugin.Watcher.SecondsSinceSpoke(group.Id, member);
            var speaking = since != null && since <= group.SpeakingSeconds;
            var character = plugin.Players.FindCharacter(member);

            var dot = speaking ? "● " : "○ ";
            var label = dot + member.Name;
            var width = ImGui.CalcTextSize(label).X + ImGui.GetStyle().FramePadding.X * 2;

            if (i > 0)
            {
                if (x + width + ImGui.GetStyle().ItemSpacing.X < available)
                    ImGui.SameLine();
                else
                    x = 0;
            }

            var color = member.Color;
            if (!speaking)
                color = character == null ? Dim : color * new Vector4(0.75f, 0.75f, 0.75f, 1f);

            using (ImRaii.PushColor(ImGuiCol.Text, color))
            using (ImRaii.PushColor(ImGuiCol.Button, speaking ? member.Color with { W = 0.25f } : Vector4.Zero))
            {
                if (ImGui.SmallButton($"{label}##m{i}") && character != null)
                    Plugin.TargetManager.Target = character;
            }

            if (ImGui.IsItemHovered())
            {
                using var tip = ImRaii.Tooltip();
                ImGui.Text(member.Display);
                if (character != null)
                    ImGui.TextColored(Grey, Loc.T("tooltip_nearby", Players.DistanceTo(character).ToString("0")));
                else
                    ImGui.TextColored(Grey, Loc.T("tooltip_not_nearby"));
                ImGui.TextColored(Grey, since == null
                    ? Loc.T("tooltip_never_spoke")
                    : Loc.T("tooltip_last_spoke", FormatAgo(since.Value)));
            }

            x += width + ImGui.GetStyle().ItemSpacing.X;
        }
    }

    private void DrawLines()
    {
        var lines = plugin.Watcher.Lines(group.Id);

        using var child = ImRaii.Child("##lines", Vector2.Zero, false);
        if (!child)
            return;

        if (lines.Count == 0)
        {
            ImGui.TextColored(Grey, Loc.T("window_waiting"));
            return;
        }

        var stickToBottom = ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 4f;

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var member = group.Find(line.SenderName, line.SenderWorld);
            var nameColor = line.IsMine ? Grey
                : member?.Color ?? (line.IsProximity ? SpotlightGroup.ColorFor(line.SenderName) : Grey);

            if (group.ShowTimestamps)
            {
                ImGui.TextColored(Dim, line.Time.ToString("HH:mm"));
                ImGui.SameLine();
            }

            if (group.ShowChannel)
            {
                ImGui.TextColored(Dim, $"[{Channels.Tag(line.Type)}]");
                ImGui.SameLine();
            }

            var isEmote = Channels.IsEmote(line.Type);
            var name = line.Type == Dalamud.Game.Text.XivChatType.TellOutgoing
                ? "» " + line.SenderName
                : line.SenderName;

            ImGui.TextColored(nameColor, isEmote ? name : name + " :");
            ImGui.SameLine();

            using (ImRaii.PushColor(ImGuiCol.Text, EmoteColor, isEmote))
                ImGui.TextWrapped(line.Text);

            // Clic droit sur un message = le copier.
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
                ImGui.SetClipboardText($"{line.SenderName} : {line.Text}");
        }

        // Défile tout seul vers le bas, sauf si on est remonté lire l'historique.
        if (lines.Count != lastLineCount && stickToBottom)
            ImGui.SetScrollHereY(1f);
        lastLineCount = lines.Count;
    }

    private static string FormatAgo(double seconds) => seconds switch
    {
        < 60 => Loc.T("ago_seconds", (int)seconds),
        < 3600 => Loc.T("ago_minutes", (int)(seconds / 60)),
        _ => Loc.T("ago_hours", (int)(seconds / 3600)),
    };
}
