using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using ChatSpotlight.Core;

namespace ChatSpotlight.Windows;

/// <summary>Fenêtre de réglages : groupes, membres, canaux et affichage.</summary>
public sealed class MainWindow : Window
{
    private static readonly Vector4 Grey = new(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Vector4 Green = new(0.5f, 0.9f, 0.5f, 1f);

    private readonly Plugin plugin;
    private int selected;
    private string manualInput = string.Empty;
    private string nearbyFilter = string.Empty;
    private string status = string.Empty;

    public MainWindow(Plugin plugin)
        : base("ChatSpotlight##Main")
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(640, 460),
            MaximumSize = new Vector2(4000, 4000),
        };
    }

    private Configuration Config => plugin.Configuration;

    public override void Draw()
    {
        DrawGlobalOptions();
        ImGui.Separator();

        using (var left = ImRaii.Child("##groups", new Vector2(180, 0), true))
        {
            if (left)
                DrawGroupList();
        }

        ImGui.SameLine();

        using var right = ImRaii.Child("##group", Vector2.Zero, false);
        if (!right)
            return;

        if (selected >= 0 && selected < Config.Groups.Count)
            DrawGroup(Config.Groups[selected]);
        else
            ImGui.TextColored(Grey, Loc.T("no_group_selected"));
    }

    private void DrawGlobalOptions()
    {
        ImGui.SetNextItemWidth(120);
        var currentName = Loc.Languages.First(l => l.Code == Loc.Current).Name;
        using (var combo = ImRaii.Combo(Loc.T("language"), currentName))
        {
            if (combo)
            {
                foreach (var (code, name) in Loc.Languages)
                {
                    if (ImGui.Selectable(name, code == Loc.Current))
                    {
                        Loc.Current = code;
                        Config.Language = code;
                        plugin.SaveConfiguration();
                    }
                }
            }
        }

        ImGui.SameLine();
        var includeMine = Config.IncludeMyMessages;
        if (ImGui.Checkbox(Loc.T("include_mine"), ref includeMine))
        {
            Config.IncludeMyMessages = includeMine;
            plugin.SaveConfiguration();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("include_mine_help"));

        ImGui.SameLine();
        var tag = Config.GameChatGroupTag;
        if (ImGui.Checkbox(Loc.T("group_tag"), ref tag))
        {
            Config.GameChatGroupTag = tag;
            plugin.SaveConfiguration();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("group_tag_help"));
    }

    private void DrawGroupList()
    {
        for (var i = 0; i < Config.Groups.Count; i++)
        {
            var g = Config.Groups[i];
            var label = $"{g.Name} ({g.Members.Count})##g{g.Id}";
            if (ImGui.Selectable(label, selected == i))
                selected = i;
        }

        ImGui.Spacing();
        if (ImGui.Button(Loc.T("new_group"), new Vector2(-1, 0)))
        {
            Config.Groups.Add(SpotlightGroup.CreateDefault(Loc.T("new_group_name", Config.Groups.Count + 1)));
            selected = Config.Groups.Count - 1;
            plugin.SaveConfiguration();
            plugin.SyncGroupWindows();
        }
    }

    private void DrawGroup(SpotlightGroup group)
    {
        using var tabs = ImRaii.TabBar("##tabs");
        if (!tabs)
            return;

        using (var tab = ImRaii.TabItem(Loc.T("tab_members")))
        {
            if (tab)
                DrawMembersTab(group);
        }

        using (var tab = ImRaii.TabItem(Loc.T("tab_channels")))
        {
            if (tab)
                DrawChannelsTab(group);
        }

        using (var tab = ImRaii.TabItem(Loc.T("tab_display")))
        {
            if (tab)
                DrawDisplayTab(group);
        }
    }

    // ---------------------------------------------------------------- Membres

    private void DrawMembersTab(SpotlightGroup group)
    {
        var name = group.Name;
        ImGui.SetNextItemWidth(200);
        if (ImGui.InputText(Loc.T("group_name"), ref name, 64) && !string.IsNullOrWhiteSpace(name))
        {
            group.Name = name;
            plugin.SaveConfiguration();
        }

        ImGui.SameLine();
        var open = group.WindowOpen;
        if (ImGui.Checkbox(Loc.T("show_window"), ref open))
        {
            group.WindowOpen = open;
            plugin.SaveConfiguration();
        }

        var copy = group.CopyToGameChat;
        if (ImGui.Checkbox(Loc.T("copy_to_game_chat"), ref copy))
        {
            group.CopyToGameChat = copy;
            plugin.SaveConfiguration();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("copy_to_game_chat_help"));

        ImGui.SameLine();
        if (ImGui.SmallButton(Loc.T("guide_button")))
            plugin.OpenChatTabGuide();

        var proximity = group.ProximityMode;
        if (ImGui.Checkbox(Loc.T("proximity_mode"), ref proximity))
        {
            group.ProximityMode = proximity;
            plugin.SaveConfiguration();

            // On montre tout de suite la zone couverte.
            if (proximity)
                plugin.RangePreview.Show(group.ProximityRange);
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("proximity_mode_help"));

        if (group.ProximityMode)
        {
            ImGui.SameLine();
            var range = group.ProximityRange;
            ImGui.SetNextItemWidth(180);
            if (ImGui.SliderFloat(Loc.T("proximity_range"), ref range, 1f, 50f, Loc.T("proximity_range_format")))
            {
                group.ProximityRange = range;
                plugin.SaveConfiguration();
            }

            // Cercle au sol tant qu'on règle la portée, puis il s'efface après quelques secondes.
            if (ImGui.IsItemActive())
                plugin.RangePreview.Show(group.ProximityRange);

            ImGui.TextColored(Grey, Loc.T(
                "proxi_status",
                group.ProximityRange.ToString("0"),
                Players.CountInRange(group.ProximityRange)));
        }

        ImGui.Spacing();
        ImGui.Text(Loc.T("members_title", group.Members.Count));

        if (group.Members.Count == 0)
            ImGui.TextColored(Grey, Loc.T("members_empty"));

        Member? toRemove = null;
        for (var i = 0; i < group.Members.Count; i++)
        {
            var member = group.Members[i];
            using var id = ImRaii.PushId(i);

            var color = member.Color;
            if (ImGui.ColorEdit4("##color", ref color, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha))
            {
                member.Color = color;
                plugin.SaveConfiguration();
            }

            ImGui.SameLine();
            ImGui.TextColored(member.Color, member.Display);

            var pc = plugin.Players.FindCharacter(member);
            ImGui.SameLine();
            if (pc != null)
                ImGui.TextColored(Green, Loc.T("nearby_distance", Players.DistanceTo(pc).ToString("0")));
            else
                ImGui.TextColored(Grey, Loc.T("not_nearby"));

            ImGui.SameLine();
            if (ImGui.SmallButton(Loc.T("remove")))
                toRemove = member;
        }

        if (toRemove != null)
        {
            group.Members.Remove(toRemove);
            plugin.SaveConfiguration();
        }

        ImGui.Separator();
        ImGui.Text(Loc.T("add_title"));

        if (ImGui.Button(Loc.T("add_target")))
            AddTarget(group);
        ImGui.SameLine();
        if (ImGui.Button(Loc.T("add_party")))
            AddParty(group);

        ImGui.SetNextItemWidth(260);
        ImGui.InputTextWithHint("##manual", Loc.T("manual_hint"), ref manualInput, 64);
        ImGui.SameLine();
        if (ImGui.Button(Loc.T("add")) && !string.IsNullOrWhiteSpace(manualInput))
        {
            var (n, w) = Players.ParseInput(manualInput);
            Report(group.Add(n, w), n);
            manualInput = string.Empty;
        }

        ImGui.TextColored(Grey, Loc.T("context_menu_help"));

        if (!string.IsNullOrEmpty(status))
            ImGui.TextColored(Green, status);

        ImGui.Separator();
        DrawNearby(group);
    }

    private void DrawNearby(SpotlightGroup group)
    {
        var nearby = plugin.Players.AllNearby();
        ImGui.Text(Loc.T("nearby_title", nearby.Count));
        ImGui.SetNextItemWidth(260);
        ImGui.InputTextWithHint("##filter", Loc.T("nearby_filter"), ref nearbyFilter, 64);

        using var list = ImRaii.Child("##nearby", new Vector2(0, 0), true);
        if (!list)
            return;

        var shown = 0;
        foreach (var p in nearby)
        {
            if (!string.IsNullOrEmpty(nearbyFilter)
                && !p.Name.Contains(nearbyFilter, StringComparison.OrdinalIgnoreCase)
                && !p.World.Contains(nearbyFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            shown++;
            using var id = ImRaii.PushId($"{p.Name}@{p.World}");
            var isIn = group.Find(p.Name, p.World) != null;

            if (isIn)
            {
                using (ImRaii.Disabled())
                    ImGui.SmallButton("+");
            }
            else if (ImGui.SmallButton("+"))
            {
                Report(group.Add(p.Name, p.World), p.Name);
            }

            ImGui.SameLine();
            ImGui.Text($"{p.Name}@{p.World}");
            ImGui.SameLine();
            ImGui.TextColored(Grey, $"{p.Distance:0} m");
        }

        if (shown == 0)
            ImGui.TextColored(Grey, Loc.T("nearby_none"));
    }

    private void AddTarget(SpotlightGroup group)
    {
        if (Plugin.TargetManager.Target is IPlayerCharacter pc)
            Report(group.Add(pc.Name.TextValue, Players.WorldOf(pc)), pc.Name.TextValue);
        else
            status = Loc.T("no_player_target");
    }

    private void AddParty(SpotlightGroup group)
    {
        var me = Players.MyName();
        var added = 0;
        foreach (var m in Plugin.PartyList)
        {
            var n = m.Name.TextValue;
            if (string.IsNullOrEmpty(n) || n == me)
                continue;
            string w;
            try
            {
                w = m.World.RowId == 0 ? string.Empty : m.World.Value.Name.ExtractText();
            }
            catch
            {
                w = string.Empty;
            }

            if (group.Add(n, w))
                added++;
        }

        status = Loc.T("party_added", added);
        plugin.SaveConfiguration();
    }

    private void Report(bool added, string name)
    {
        status = added ? Loc.T("member_added", name) : Loc.T("member_exists", name);
        if (added)
            plugin.SaveConfiguration();
    }

    // ---------------------------------------------------------------- Canaux

    private void DrawChannelsTab(SpotlightGroup group)
    {
        ImGui.TextWrapped(Loc.T("channels_help"));
        ImGui.Spacing();

        using var table = ImRaii.Table("##channels", 3);
        if (!table)
            return;

        foreach (var channel in Channels.All)
        {
            ImGui.TableNextColumn();
            var on = group.EnabledChannels.Contains(channel.Key);
            if (ImGui.Checkbox(Loc.T("channel_" + channel.Key), ref on))
            {
                if (on)
                    group.EnabledChannels.Add(channel.Key);
                else
                    group.EnabledChannels.Remove(channel.Key);
                plugin.SaveConfiguration();
            }
        }
    }

    // ---------------------------------------------------------------- Affichage

    private void DrawDisplayTab(SpotlightGroup group)
    {
        var changed = false;

        var speaking = group.SpeakingSeconds;
        ImGui.SetNextItemWidth(200);
        if (ImGui.SliderFloat(Loc.T("speaking_seconds"), ref speaking, 2f, 60f, "%.0f s"))
        {
            group.SpeakingSeconds = speaking;
            changed = true;
        }

        var head = group.HeadMarker;
        if (ImGui.Checkbox(Loc.T("head_marker"), ref head))
        {
            group.HeadMarker = head;
            changed = true;
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("head_marker_help"));

        var bar = group.ShowMemberBar;
        if (ImGui.Checkbox(Loc.T("show_member_bar"), ref bar))
        {
            group.ShowMemberBar = bar;
            changed = true;
        }

        var ts = group.ShowTimestamps;
        if (ImGui.Checkbox(Loc.T("show_timestamps"), ref ts))
        {
            group.ShowTimestamps = ts;
            changed = true;
        }

        var ch = group.ShowChannel;
        if (ImGui.Checkbox(Loc.T("show_channel"), ref ch))
        {
            group.ShowChannel = ch;
            changed = true;
        }

        var locked = group.LockWindow;
        if (ImGui.Checkbox(Loc.T("lock_window"), ref locked))
        {
            group.LockWindow = locked;
            changed = true;
        }

        var opacity = group.Opacity;
        ImGui.SetNextItemWidth(200);
        if (ImGui.SliderFloat(Loc.T("opacity"), ref opacity, 0.05f, 1f, "%.2f"))
        {
            group.Opacity = opacity;
            changed = true;
        }

        var scale = group.FontScale;
        ImGui.SetNextItemWidth(200);
        if (ImGui.SliderFloat(Loc.T("font_scale"), ref scale, 0.6f, 2.5f, "%.1fx"))
        {
            group.FontScale = scale;
            changed = true;
        }

        var max = group.MaxLines;
        ImGui.SetNextItemWidth(200);
        if (ImGui.SliderInt(Loc.T("max_lines"), ref max, 50, 2000))
        {
            group.MaxLines = max;
            changed = true;
        }

        if (changed)
            plugin.SaveConfiguration();

        ImGui.Spacing();
        ImGui.Separator();

        if (ImGui.Button(Loc.T("clear_log")))
            plugin.Watcher.Clear(group.Id);

        ImGui.SameLine();
        var ctrl = ImGui.GetIO().KeyCtrl;
        using (ImRaii.Disabled(!ctrl))
        {
            if (ImGui.Button(Loc.T("delete_group")))
            {
                Config.Groups.Remove(group);
                selected = Math.Max(0, selected - 1);
                plugin.SaveConfiguration();
                plugin.SyncGroupWindows();
            }
        }

        if (!ctrl && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(Loc.T("delete_group_help"));
    }
}
