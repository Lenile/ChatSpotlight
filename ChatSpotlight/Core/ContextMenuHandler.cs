using System;
using System.Collections.Generic;
using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Game.Text.SeStringHandling;

namespace ChatSpotlight.Core;

/// <summary>Ajoute « ChatSpotlight » au clic droit sur un joueur (chat, cible, équipe, amis…).</summary>
public sealed class ContextMenuHandler : IDisposable
{
    private readonly Plugin plugin;

    public ContextMenuHandler(Plugin plugin)
    {
        this.plugin = plugin;
        Plugin.ContextMenu.OnMenuOpened += OnMenuOpened;
    }

    public void Dispose() => Plugin.ContextMenu.OnMenuOpened -= OnMenuOpened;

    private void OnMenuOpened(IMenuOpenedArgs args)
    {
        if (args.MenuType != ContextMenuType.Default || args.Target is not MenuTargetDefault target)
            return;

        // Un joueur a toujours un monde d'origine ; les PNJ non.
        var name = target.TargetName;
        if (string.IsNullOrEmpty(name) || target.TargetHomeWorld.RowId == 0)
            return;

        string world;
        try
        {
            world = target.TargetHomeWorld.Value.Name.ExtractText();
        }
        catch
        {
            world = string.Empty;
        }

        args.AddMenuItem(new MenuItem
        {
            Name = "ChatSpotlight",
            PrefixChar = 'C',
            PrefixColor = 37,
            IsSubmenu = true,
            OnClicked = clicked => clicked.OpenSubmenu(BuildSubmenu(name, world)),
        });
    }

    private List<IMenuItem> BuildSubmenu(string name, string world)
    {
        var items = new List<IMenuItem>();
        foreach (var group in plugin.Configuration.Groups)
        {
            var g = group;
            var isIn = g.Find(name, world) != null;
            items.Add(new MenuItem
            {
                Name = new SeStringBuilder()
                    .AddText(isIn ? Loc.T("menu_remove_from", g.Name) : Loc.T("menu_add_to", g.Name))
                    .Build(),
                OnClicked = _ =>
                {
                    if (isIn)
                        g.Remove(name, world);
                    else
                        g.Add(name, world);
                    plugin.SaveConfiguration();
                },
            });
        }

        items.Add(new MenuItem
        {
            Name = Loc.T("menu_new_group"),
            OnClicked = _ =>
            {
                var group = SpotlightGroup.CreateDefault(Loc.T("new_group_name", plugin.Configuration.Groups.Count + 1));
                group.Add(name, world);
                plugin.Configuration.Groups.Add(group);
                plugin.SaveConfiguration();
                plugin.SyncGroupWindows();
            },
        });

        return items;
    }
}
