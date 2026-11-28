using System;
using System.Collections.Generic;
using System.Numerics;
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
    private static readonly Vector4 EmoteColor = new(0.73f, 1.00f, 0.94f, 1f);
    private static readonly Vector4 TagColor = new(0.60f, 0.60f, 0.60f, 1f);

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
            var body = new ReadOnlySeString(message.Encode());
            var isEmote = Channels.IsEmote(type);

            if (groupTag && copy.Groups.Count > 0)
            {
                sb.PushColorRgba(TagColor);
                sb.Append("[" + string.Join(", ", copy.Groups) + "] ");
                sb.PopColor();
            }

            // Emote standard (« X salue Y. ») : le nom est déjà dans le message.
            if (type == XivChatType.StandardEmote && string.IsNullOrWhiteSpace(sender.TextValue))
            {
                sb.PushColorRgba(EmoteColor);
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

            if (isEmote)
                sb.PushColorRgba(EmoteColor);
            sb.Append(body);
            if (isEmote)
                sb.PopColor();

            Send(sb.ToArray());
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "ChatSpotlight : impossible de recopier le message dans le chat");
        }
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
