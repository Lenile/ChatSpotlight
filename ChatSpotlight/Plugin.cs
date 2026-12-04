using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ChatSpotlight.Core;
using ChatSpotlight.Windows;

namespace ChatSpotlight;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IContextMenu ContextMenu { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;
    [PluginService] internal static ITargetManager TargetManager { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IGameConfig GameConfig { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private const string CommandName = "/chatspotlight";
    private const string ShortCommandName = "/csp";

    public Configuration Configuration { get; }
    public ChatWatcher Watcher { get; }
    public Players Players { get; }
    public RangePreview RangePreview { get; } = new();

    private readonly WindowSystem windowSystem = new("ChatSpotlight");
    private readonly MainWindow mainWindow;
    private readonly ChatTabGuide chatTabGuide;
    private readonly Dictionary<Guid, GroupWindow> groupWindows = new();
    private readonly ContextMenuHandler contextMenu;
    private readonly HeadMarkers headMarkers;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        Loc.Current = string.IsNullOrEmpty(Configuration.Language)
            ? Loc.Default(PluginInterface.UiLanguage)
            : Configuration.Language;

        Players = new Players();
        Watcher = new ChatWatcher(this);

        if (Configuration.Groups.Count == 0)
        {
            Configuration.Groups.Add(SpotlightGroup.CreateDefault(Loc.T("default_group_name")));
            SaveConfiguration();
        }

        mainWindow = new MainWindow(this);
        windowSystem.AddWindow(mainWindow);
        chatTabGuide = new ChatTabGuide(this);
        windowSystem.AddWindow(chatTabGuide);
        SyncGroupWindows();

        // Premier lancement : on montre comment créer l'onglet du chat du jeu.
        if (!Configuration.ChatTabGuideDone && Configuration.Groups.Exists(g => g.CopyToGameChat))
            chatTabGuide.IsOpen = true;

        contextMenu = new ContextMenuHandler(this);
        headMarkers = new HeadMarkers(this);

        CommandManager.AddHandler(ShortCommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = Loc.T("command_help"),
        });
        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = Loc.T("command_help_alias"),
        });

        PluginInterface.UiBuilder.Draw += OnDraw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleMainUi;
    }

    public void SaveConfiguration() => PluginInterface.SavePluginConfig(Configuration);

    /// <summary>Crée / supprime les fenêtres latérales pour coller à la liste des groupes.</summary>
    public void SyncGroupWindows()
    {
        foreach (var group in Configuration.Groups)
        {
            if (!groupWindows.ContainsKey(group.Id))
            {
                var window = new GroupWindow(this, group);
                groupWindows[group.Id] = window;
                windowSystem.AddWindow(window);
            }
        }

        foreach (var id in groupWindows.Keys.ToList())
        {
            if (Configuration.Groups.All(g => g.Id != id))
            {
                windowSystem.RemoveWindow(groupWindows[id]);
                groupWindows.Remove(id);
                Watcher.Forget(id);
            }
        }
    }

    public void ToggleMainUi() => mainWindow.Toggle();

    public void OpenChatTabGuide() => chatTabGuide.IsOpen = true;

    private void OnCommand(string command, string args)
    {
        var name = args.Trim();
        if (string.IsNullOrEmpty(name))
        {
            ToggleMainUi();
            return;
        }

        if (string.Equals(name, "guide", StringComparison.OrdinalIgnoreCase))
        {
            OpenChatTabGuide();
            return;
        }

        var group = Configuration.Groups.FirstOrDefault(
            g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
        if (group == null)
        {
            ChatGui.PrintError(Loc.T("command_unknown_group", name), "ChatSpotlight");
            return;
        }

        group.WindowOpen = !group.WindowOpen;
        SaveConfiguration();
    }

    private void OnDraw()
    {
        foreach (var window in groupWindows.Values)
            window.Sync();
        windowSystem.Draw();
        headMarkers.Draw();
        RangePreview.Draw();
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= OnDraw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleMainUi;
        CommandManager.RemoveHandler(ShortCommandName);
        CommandManager.RemoveHandler(CommandName);
        contextMenu.Dispose();
        Watcher.Dispose();
        windowSystem.RemoveAllWindows();
    }
}
