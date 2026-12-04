using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ChatSpotlight.Core;

/// <summary>Une personne suivie.</summary>
[Serializable]
public class Member
{
    /// <summary>Nom complet du personnage (« Prénom Nom »).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Monde d'origine. Vide = n'importe quel monde.</summary>
    public string World { get; set; } = string.Empty;

    /// <summary>Couleur du nom dans la fenêtre.</summary>
    public Vector4 Color { get; set; } = new(1f, 1f, 1f, 1f);

    public string Display => string.IsNullOrEmpty(World) ? Name : $"{Name}@{World}";

    public bool Matches(string name, string world)
    {
        if (!string.Equals(Name, name, StringComparison.OrdinalIgnoreCase))
            return false;
        return string.IsNullOrEmpty(World)
            || string.IsNullOrEmpty(world)
            || string.Equals(World, world, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>Un groupe de personnes, affiché dans sa propre fenêtre.</summary>
[Serializable]
public class SpotlightGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public List<Member> Members { get; set; } = new();

    /// <summary>Canaux suivis (clés de <see cref="Channels"/>).</summary>
    public List<string> EnabledChannels { get; set; } = new();

    // --- Onglet du chat du jeu ---
    /// <summary>Recopie les messages du groupe dans le chat du jeu (canal Écho), pour un onglet dédié.</summary>
    public bool CopyToGameChat { get; set; } = true;

    // --- Mode Proxi ---
    /// <summary>Ajoute aussi les messages de toute personne proche (Dire, Emotes, Crier, Hurler).</summary>
    public bool ProximityMode { get; set; }

    /// <summary>Distance maximale en yalms pour le mode Proxi.</summary>
    public float ProximityRange { get; set; } = 20f;

    /// <summary>Le groupe a quelque chose à suivre : des membres, ou le mode Proxi.</summary>
    public bool IsActive => Members.Count > 0 || ProximityMode;

    // --- Fenêtre ---
    public bool WindowOpen { get; set; } = true;
    public bool LockWindow { get; set; }
    public float Opacity { get; set; } = 0.85f;
    public float FontScale { get; set; } = 1f;
    public bool ShowTimestamps { get; set; } = true;
    public bool ShowChannel { get; set; } = true;
    public bool ShowMemberBar { get; set; } = true;
    public int MaxLines { get; set; } = 300;

    // --- Indicateur « en train de parler » ---
    /// <summary>Durée (secondes) pendant laquelle quelqu'un est marqué comme « en train de parler ».</summary>
    public float SpeakingSeconds { get; set; } = 8f;

    /// <summary>Affiche un repère au-dessus de la tête des membres qui viennent de parler.</summary>
    public bool HeadMarker { get; set; } = true;

    public static readonly Vector4[] Palette =
    {
        new(0.40f, 0.80f, 1.00f, 1f), // bleu ciel
        new(1.00f, 0.60f, 0.80f, 1f), // rose
        new(0.55f, 0.95f, 0.55f, 1f), // vert
        new(1.00f, 0.80f, 0.40f, 1f), // orange
        new(0.80f, 0.65f, 1.00f, 1f), // lavande
        new(1.00f, 1.00f, 0.55f, 1f), // jaune
        new(0.45f, 1.00f, 0.90f, 1f), // turquoise
        new(1.00f, 0.50f, 0.50f, 1f), // corail
    };

    /// <summary>Couleur stable pour une personne hors du groupe (mode Proxi), tirée de son nom.</summary>
    public static Vector4 ColorFor(string name)
    {
        // FNV-1a : même nom → même couleur, d'une session à l'autre.
        var hash = 2166136261u;
        foreach (var c in name.ToLowerInvariant())
        {
            hash ^= c;
            hash *= 16777619u;
        }

        return Palette[hash % (uint)Palette.Length];
    }

    public static SpotlightGroup CreateDefault(string name) => new()
    {
        Name = name,
        EnabledChannels = Channels.DefaultKeys.ToList(),
    };

    public Member? Find(string name, string world) => Members.FirstOrDefault(m => m.Matches(name, world));

    /// <summary>Ajoute une personne si elle n'y est pas déjà. Renvoie false si elle y était.</summary>
    public bool Add(string name, string world)
    {
        name = name.Trim();
        world = world.Trim();
        if (string.IsNullOrEmpty(name) || Find(name, world) != null)
            return false;

        Members.Add(new Member
        {
            Name = name,
            World = world,
            Color = Palette[Members.Count % Palette.Length],
        });
        return true;
    }

    public bool Remove(string name, string world) => Members.RemoveAll(m => m.Matches(name, world)) > 0;
}
