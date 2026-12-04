using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Text;

namespace ChatSpotlight.Core;

/// <summary>Canaux de discussion proposés, regroupés comme dans les options du jeu.</summary>
public static class Channels
{
    public sealed record Channel(string Key, XivChatType[] Types);

    public static readonly Channel[] All =
    {
        new("say", new[] { XivChatType.Say }),
        new("emote", new[] { XivChatType.CustomEmote, XivChatType.StandardEmote }),
        new("yell", new[] { XivChatType.Yell }),
        new("shout", new[] { XivChatType.Shout }),
        new("tell", new[] { XivChatType.TellIncoming, XivChatType.TellOutgoing }),
        new("party", new[] { XivChatType.Party, XivChatType.CrossParty }),
        new("alliance", new[] { XivChatType.Alliance }),
        new("fc", new[] { XivChatType.FreeCompany }),
        new("ls", new[]
        {
            XivChatType.Ls1, XivChatType.Ls2, XivChatType.Ls3, XivChatType.Ls4,
            XivChatType.Ls5, XivChatType.Ls6, XivChatType.Ls7, XivChatType.Ls8,
        }),
        new("cwls", new[]
        {
            XivChatType.CrossLinkShell1, XivChatType.CrossLinkShell2, XivChatType.CrossLinkShell3,
            XivChatType.CrossLinkShell4, XivChatType.CrossLinkShell5, XivChatType.CrossLinkShell6,
            XivChatType.CrossLinkShell7, XivChatType.CrossLinkShell8,
        }),
        new("nn", new[] { XivChatType.NoviceNetwork }),
        new("pvp", new[] { XivChatType.PvPTeam }),
    };

    public static readonly string[] DefaultKeys = { "say", "emote", "yell", "shout", "tell", "party" };

    private static readonly Dictionary<XivChatType, string> KeyByType =
        All.SelectMany(c => c.Types.Select(t => (t, c.Key))).ToDictionary(x => x.t, x => x.Key);

    /// <summary>Clé du canal pour un type de message, ou null si le type n'est pas suivi.</summary>
    public static string? KeyOf(XivChatType type) => KeyByType.TryGetValue(type, out var key) ? key : null;

    /// <summary>Étiquette courte affichée devant les messages (« LS3 », « CWLS1 »…).</summary>
    public static string Tag(XivChatType type)
    {
        var key = KeyOf(type);
        return key switch
        {
            "ls" => "LS" + (1 + (int)type - (int)XivChatType.Ls1),
            "cwls" => "CWLS" + CwlsNumber(type),
            null => type.ToString(),
            _ => Loc.T("tag_" + key),
        };
    }

    private static int CwlsNumber(XivChatType type) => type switch
    {
        XivChatType.CrossLinkShell1 => 1,
        XivChatType.CrossLinkShell2 => 2,
        XivChatType.CrossLinkShell3 => 3,
        XivChatType.CrossLinkShell4 => 4,
        XivChatType.CrossLinkShell5 => 5,
        XivChatType.CrossLinkShell6 => 6,
        XivChatType.CrossLinkShell7 => 7,
        _ => 8,
    };

    /// <summary>Canaux « à voix haute », entendus par les gens autour : ceux du mode Proxi.</summary>
    public static bool IsLocal(XivChatType type) =>
        type is XivChatType.Say or XivChatType.CustomEmote or XivChatType.StandardEmote
            or XivChatType.Yell or XivChatType.Shout;

    public static bool IsEmote(XivChatType type) =>
        type is XivChatType.CustomEmote or XivChatType.StandardEmote;
}
