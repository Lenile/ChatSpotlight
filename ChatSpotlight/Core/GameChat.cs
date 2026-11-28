using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.Config;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Utility;
using Lumina.Text.ReadOnly;

namespace ChatSpotlight.Core;

/// <summary>Ce qu'il faut savoir pour recopier un message dans le chat du jeu.</summary>
public sealed class GameChatCopy
{
    public GameChatCopy(Member? member, bool isMine)
    {
        Member = member;
        IsMine = isMine;
    }

    public Member? Member { get; }
    public bool IsMine { get; }
    public List<string> Groups { get; } = new();
}

/// <summary>
/// Recopie les messages du groupe dans le canal Écho du jeu.
/// Un onglet du chat qui n'affiche que l'Écho devient alors l'onglet du groupe.
/// </summary>
public static class GameChat
{
    /// <summary>Canal utilisé pour les copies. Le plugin ignore ce canal en lecture : pas de boucle.</summary>
    public const XivChatType CopyChannel = XivChatType.Echo;

    private static readonly Vector4 MyColor = new(0.75f, 0.75f, 0.75f, 1f);
    private static readonly Vector4 TagColor = new(0.60f, 0.60f, 0.60f, 1f);
    private static readonly Vector4 White = new(1f, 1f, 1f, 1f);

    public static void Print(
        XivChatType type,
        string name,
        uint worldId,
        SeString sender,
        SeString message,
        GameChatCopy copy,
        bool groupTag)
    {
        try
        {
            using var sb = new RentedSeStringBuilder();
            var nameColor = copy.IsMine ? MyColor : copy.Member?.Color ?? MyColor;
            var textColor = ChannelColor(type);
            var body = new ReadOnlySeString(message.Encode());

            if (groupTag && copy.Groups.Count > 0)
            {
                sb.PushColorRgba(TagColor);
                sb.Append("[" + string.Join(", ", copy.Groups) + "] ");
                sb.PopColor();
            }

            // Tout le message prend la couleur du canal d'origine, réglée dans le jeu.
            sb.PushColorRgba(textColor);

            // Emote standard (« X salue Y. », « Vous saluez Y. ») : le jeu met déjà tout dans le message.
            if (type == XivChatType.StandardEmote)
            {
                sb.Append(body);
                sb.PopColor();
                Send(sb.ToArray());
                return;
            }

            // Préfixe façon jeu selon le canal.
            var (before, after) = type switch
            {
                XivChatType.Say or XivChatType.Yell or XivChatType.Shout => (string.Empty, " : "),
                XivChatType.CustomEmote => (string.Empty, " "),
                XivChatType.TellIncoming => (string.Empty, " >> "),
                XivChatType.TellOutgoing => (">> ", " : "),
                XivChatType.Party or XivChatType.CrossParty or XivChatType.Alliance => ("(", ") "),
                _ => ($"[{Channels.Tag(type)}]<", "> "),
            };

            if (before.Length > 0)
                sb.Append(before);

            sb.PushColorRgba(nameColor);
            if (worldId != 0)
            {
                // Nom cliquable, comme dans le vrai chat (clic droit → menu du joueur).
                sb.PushLinkCharacter(name, worldId);
                sb.Append(name);
                sb.PopLink();
            }
            else
            {
                sb.Append(name);
            }

            sb.PopColor();
            sb.Append(after);
            sb.Append(body);
            sb.PopColor();

            Send(sb.ToArray());
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "ChatSpotlight : impossible de recopier le message dans le chat");
        }
    }

    /// <summary>Couleur choisie dans les réglages du chat du jeu pour ce canal (blanc par défaut).</summary>
    private static Vector4 ChannelColor(XivChatType type)
    {
        UiConfigOption? option = type switch
        {
            XivChatType.Say => UiConfigOption.ColorSay,
            XivChatType.Shout => UiConfigOption.ColorShout,
            XivChatType.Yell => UiConfigOption.ColorYell,
            XivChatType.TellIncoming or XivChatType.TellOutgoing => UiConfigOption.ColorTell,
            XivChatType.Party or XivChatType.CrossParty => UiConfigOption.ColorParty,
            XivChatType.Alliance => UiConfigOption.ColorAlliance,
            XivChatType.FreeCompany => UiConfigOption.ColorFCompany,
            XivChatType.NoviceNetwork => UiConfigOption.ColorBeginner,
            XivChatType.PvPTeam => UiConfigOption.ColorPvPGroup,
            XivChatType.CustomEmote => UiConfigOption.ColorEmoteUser,
            XivChatType.StandardEmote => UiConfigOption.ColorEmote,
            XivChatType.Ls1 => UiConfigOption.ColorLS1,
            XivChatType.Ls2 => UiConfigOption.ColorLS2,
            XivChatType.Ls3 => UiConfigOption.ColorLS3,
            XivChatType.Ls4 => UiConfigOption.ColorLS4,
            XivChatType.Ls5 => UiConfigOption.ColorLS5,
            XivChatType.Ls6 => UiConfigOption.ColorLS6,
            XivChatType.Ls7 => UiConfigOption.ColorLS7,
            XivChatType.Ls8 => UiConfigOption.ColorLS8,
            XivChatType.CrossLinkShell1 => UiConfigOption.ColorCWLS,
            XivChatType.CrossLinkShell2 => UiConfigOption.ColorCWLS2,
            XivChatType.CrossLinkShell3 => UiConfigOption.ColorCWLS3,
            XivChatType.CrossLinkShell4 => UiConfigOption.ColorCWLS4,
            XivChatType.CrossLinkShell5 => UiConfigOption.ColorCWLS5,
            XivChatType.CrossLinkShell6 => UiConfigOption.ColorCWLS6,
            XivChatType.CrossLinkShell7 => UiConfigOption.ColorCWLS7,
            XivChatType.CrossLinkShell8 => UiConfigOption.ColorCWLS8,
            _ => null,
        };

        if (option == null || !Plugin.GameConfig.TryGet(option.Value, out uint value))
            return White;

        // Le jeu stocke la couleur en 0xRRGGBB.
        return new Vector4(
            ((value >> 16) & 0xFF) / 255f,
            ((value >> 8) & 0xFF) / 255f,
            (value & 0xFF) / 255f,
            1f);
    }

    private static void Send(byte[] bytes)
    {
        Plugin.ChatGui.Print(new XivChatEntry
        {
            Type = CopyChannel,
            MessageBytes = bytes,
        });
    }
}
