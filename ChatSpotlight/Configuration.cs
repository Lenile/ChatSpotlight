using System;
using System.Collections.Generic;
using Dalamud.Configuration;
using ChatSpotlight.Core;

namespace ChatSpotlight;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Langue de l'interface ("fr", "en"). Vide = langue de Dalamud.</summary>
    public string? Language { get; set; }

    /// <summary>Affiche aussi mes propres messages dans les fenêtres (pour suivre la conversation).</summary>
    public bool IncludeMyMessages { get; set; } = true;

    /// <summary>Dans l'onglet du jeu, ajoute le nom du groupe devant chaque message.</summary>
    public bool GameChatGroupTag { get; set; }

    /// <summary>Le guide de l'onglet du chat a été suivi (ou ignoré) : il ne s'ouvre plus tout seul.</summary>
    public bool ChatTabGuideDone { get; set; }

    /// <summary>Les groupes de personnes suivies.</summary>
    public List<SpotlightGroup> Groups { get; set; } = new();
}
