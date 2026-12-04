using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace ChatSpotlight.Core;

/// <summary>Accès aux joueurs présents autour de soi.</summary>
public sealed class Players
{
    public sealed record Nearby(string Name, string World, IPlayerCharacter Character, float Distance);

    public static string MyName()
    {
        try
        {
            return Plugin.PlayerState.IsLoaded ? Plugin.PlayerState.CharacterName : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public static string MyWorld()
    {
        try
        {
            return Plugin.PlayerState.IsLoaded ? Plugin.PlayerState.HomeWorld.Value.Name.ExtractText() : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public static uint MyWorldId()
    {
        try
        {
            return Plugin.PlayerState.IsLoaded ? Plugin.PlayerState.HomeWorld.RowId : 0;
        }
        catch
        {
            return 0;
        }
    }

    public static string WorldOf(IPlayerCharacter pc)
    {
        try
        {
            return pc.HomeWorld.RowId == 0 ? string.Empty : pc.HomeWorld.Value.Name.ExtractText();
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>Joueurs chargés autour de soi (hors soi-même), du plus proche au plus loin.</summary>
    public List<Nearby> AllNearby()
    {
        var result = new List<Nearby>();
        var me = Plugin.ObjectTable.LocalPlayer;
        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is not IPlayerCharacter pc || (me != null && pc.Address == me.Address))
                continue;
            var name = pc.Name.TextValue;
            if (string.IsNullOrEmpty(name))
                continue;
            var distance = me == null ? 0f : (pc.Position - me.Position).Length();
            result.Add(new Nearby(name, WorldOf(pc), pc, distance));
        }

        return result.OrderBy(p => p.Distance).ToList();
    }

    private int cacheFrame = -1;
    private readonly Dictionary<string, List<(string World, IPlayerCharacter Character)>> byName =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Le personnage d'un membre s'il est chargé autour de soi.</summary>
    public IPlayerCharacter? FindCharacter(Member member) => FindCharacter(member.Name, member.World);

    /// <summary>Un personnage chargé autour de soi, par nom (et monde, si connu).</summary>
    public IPlayerCharacter? FindCharacter(string name, string world)
    {
        RefreshCache();
        if (!byName.TryGetValue(name, out var list))
            return null;
        foreach (var (w, pc) in list)
        {
            if (string.IsNullOrEmpty(world) || string.IsNullOrEmpty(w)
                || string.Equals(w, world, StringComparison.OrdinalIgnoreCase))
                return pc;
        }

        return null;
    }

    /// <summary>
    /// Distance (yalms) entre moi et ce joueur, ou null s'il n'est pas chargé autour de moi.
    /// Lit directement la table des objets : utilisable pendant la réception d'un message.
    /// </summary>
    public static float? DistanceToPlayer(string name, string world)
    {
        var me = Plugin.ObjectTable.LocalPlayer;
        if (me == null)
            return null;

        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is not IPlayerCharacter pc
                || !string.Equals(pc.Name.TextValue, name, StringComparison.OrdinalIgnoreCase))
                continue;

            var w = WorldOf(pc);
            if (!string.IsNullOrEmpty(world) && !string.IsNullOrEmpty(w)
                && !string.Equals(w, world, StringComparison.OrdinalIgnoreCase))
                continue;

            return (pc.Position - me.Position).Length();
        }

        return null;
    }

    /// <summary>Nombre de joueurs (hors moi) à moins de <paramref name="range"/> yalms.</summary>
    public static int CountInRange(float range)
    {
        var me = Plugin.ObjectTable.LocalPlayer;
        if (me == null)
            return 0;

        var count = 0;
        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is IPlayerCharacter pc && pc.Address != me.Address
                && (pc.Position - me.Position).Length() <= range)
                count++;
        }

        return count;
    }

    /// <summary>Index des joueurs par nom, reconstruit une seule fois par image.</summary>
    private void RefreshCache()
    {
        var frame = ImGui.GetFrameCount();
        if (frame == cacheFrame)
            return;
        cacheFrame = frame;
        byName.Clear();

        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is not IPlayerCharacter pc)
                continue;
            var name = pc.Name.TextValue;
            if (string.IsNullOrEmpty(name))
                continue;
            if (!byName.TryGetValue(name, out var list))
                byName[name] = list = new List<(string, IPlayerCharacter)>();
            list.Add((WorldOf(pc), pc));
        }
    }

    public static float DistanceTo(IPlayerCharacter pc)
    {
        var me = Plugin.ObjectTable.LocalPlayer;
        return me == null ? 0f : (pc.Position - me.Position).Length();
    }

    /// <summary>Découpe « Prénom Nom@Monde » (ou « Prénom Nom Monde » comme le copie le jeu).</summary>
    public static (string Name, string World) ParseInput(string input)
    {
        input = input.Trim();
        var at = input.IndexOf('@');
        if (at >= 0)
            return (input[..at].Trim(), input[(at + 1)..].Trim());

        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3)
            return ($"{parts[0]} {parts[1]}", parts[2]);
        return (string.Join(' ', parts), string.Empty);
    }
}
