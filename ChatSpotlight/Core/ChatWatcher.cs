using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace ChatSpotlight.Core;

/// <summary>Une ligne affichée dans une fenêtre de groupe.</summary>
public sealed record SpotlightLine(
    DateTime Time,
    XivChatType Type,
    string SenderName,
    string SenderWorld,
    string Text,
    bool IsMine,
    bool IsProximity);

/// <summary>Quelqu'un hors du groupe qui vient de parler à portée (mode Proxi).</summary>
public sealed record ProximitySpeaker(string Name, string World, DateTime Time);

/// <summary>Écoute le chat et range les messages des membres suivis dans leurs groupes.</summary>
public sealed class ChatWatcher : IDisposable
{
    private readonly Plugin plugin;
    private readonly Dictionary<Guid, List<SpotlightLine>> lines = new();
    private readonly Dictionary<Guid, Dictionary<string, DateTime>> lastSpoke = new();
    private readonly Dictionary<Guid, Dictionary<string, ProximitySpeaker>> proximitySpeakers = new();
    private static readonly Vector4 MyColor = new(0.75f, 0.75f, 0.75f, 1f);

    public ChatWatcher(Plugin plugin)
    {
        this.plugin = plugin;
        Plugin.ChatGui.ChatMessage += OnChatMessage;
    }

    public void Dispose() => Plugin.ChatGui.ChatMessage -= OnChatMessage;

    public IReadOnlyList<SpotlightLine> Lines(Guid groupId) =>
        lines.TryGetValue(groupId, out var list) ? list : Array.Empty<SpotlightLine>();

    public void Clear(Guid groupId) => lines.Remove(groupId);

    public void Forget(Guid groupId)
    {
        lines.Remove(groupId);
        lastSpoke.Remove(groupId);
        proximitySpeakers.Remove(groupId);
    }

    /// <summary>Personnes hors du groupe qui ont parlé à portée récemment (mode Proxi).</summary>
    public IEnumerable<ProximitySpeaker> RecentProximitySpeakers(Guid groupId, double seconds)
    {
        if (!proximitySpeakers.TryGetValue(groupId, out var map))
            yield break;
        var now = DateTime.Now;
        foreach (var speaker in map.Values)
        {
            if ((now - speaker.Time).TotalSeconds <= seconds)
                yield return speaker;
        }
    }

    /// <summary>Secondes écoulées depuis le dernier message de ce membre (null s'il n'a rien dit).</summary>
    public double? SecondsSinceSpoke(Guid groupId, Member member)
    {
        if (!lastSpoke.TryGetValue(groupId, out var map) || !map.TryGetValue(Key(member), out var t))
            return null;
        return (DateTime.Now - t).TotalSeconds;
    }

    private static string Key(Member m) => m.Display.ToLowerInvariant();

    private void OnChatMessage(IHandleableChatMessage message)
    {
        try
        {
            Handle(message.LogKind, message.Sender, message.Message);
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "ChatSpotlight : erreur en lisant un message");
        }
    }

    private void Handle(XivChatType type, SeString sender, SeString message)
    {
        var channel = Channels.KeyOf(type);
        if (channel == null)
            return;

        var groups = plugin.Configuration.Groups;
        if (groups.Count == 0 || groups.All(g => !g.EnabledChannels.Contains(channel)))
            return;

        var (name, world, worldId) = SenderParser.Parse(type, sender, message);
        if (string.IsNullOrEmpty(name))
            return;

        var me = Players.MyName();
        var isMine = type != XivChatType.TellOutgoing
            && !string.IsNullOrEmpty(me)
            && string.Equals(name, me, StringComparison.OrdinalIgnoreCase)
            && (string.IsNullOrEmpty(world) || string.Equals(world, Players.MyWorld(), StringComparison.OrdinalIgnoreCase));

        var text = MessageText(type, sender, message);
        var now = DateTime.Now;
        GameChatCopy? copy = null;

        // Distance de l'auteur, calculée une seule fois et seulement si un groupe en mode Proxi en a besoin.
        float? distance = null;
        var distanceKnown = false;

        foreach (var group in groups)
        {
            if (!group.EnabledChannels.Contains(channel))
                continue;

            var member = group.Find(name, world);

            var inRange = false;
            if (member == null && !isMine && group.ProximityMode && Channels.IsLocal(type))
            {
                if (!distanceKnown)
                {
                    distance = Players.DistanceToPlayer(name, world);
                    distanceKnown = true;
                }

                inRange = distance != null && distance <= group.ProximityRange;
            }

            if (member == null && !inRange
                && !(isMine && plugin.Configuration.IncludeMyMessages && group.IsActive))
                continue;

            if (!lines.TryGetValue(group.Id, out var list))
                lines[group.Id] = list = new List<SpotlightLine>();

            list.Add(new SpotlightLine(now, type, name, world, text, isMine, inRange));

            // Un seul exemplaire dans le chat du jeu, même si la personne est dans plusieurs groupes.
            if (group.CopyToGameChat)
            {
                var nameColor = isMine ? MyColor : member?.Color ?? SpotlightGroup.ColorFor(name);
                copy ??= new GameChatCopy(nameColor);
                copy.Groups.Add(group.Name);
            }

            if (inRange)
                RememberProximitySpeaker(group.Id, name, world, now);

            var overflow = list.Count - Math.Max(20, group.MaxLines);
            if (overflow > 0)
                list.RemoveRange(0, overflow);

            // Un message qu'on envoie soi-même en /tell ne veut pas dire que l'autre parle.
            if (member != null && type != XivChatType.TellOutgoing)
            {
                if (!lastSpoke.TryGetValue(group.Id, out var map))
                    lastSpoke[group.Id] = map = new Dictionary<string, DateTime>();
                map[Key(member)] = now;
            }
        }

        if (copy != null)
            GameChat.Print(type, name, worldId, sender, message, copy, plugin.Configuration.GameChatGroupTag);
    }

    private void RememberProximitySpeaker(Guid groupId, string name, string world, DateTime now)
    {
        if (!proximitySpeakers.TryGetValue(groupId, out var map))
            proximitySpeakers[groupId] = map = new Dictionary<string, ProximitySpeaker>();

        map[$"{name}@{world}".ToLowerInvariant()] = new ProximitySpeaker(name, world, now);

        // On oublie ceux qui n'ont rien dit depuis longtemps.
        if (map.Count > 50)
        {
            foreach (var key in map.Where(kv => (now - kv.Value.Time).TotalMinutes > 2).Select(kv => kv.Key).ToList())
                map.Remove(key);
        }
    }

    /// <summary>
    /// Texte du message. Pour les emotes standard, le jeu met déjà le nom dans le message :
    /// on retire ce nom pour l'afficher une seule fois.
    /// </summary>
    private static string MessageText(XivChatType type, SeString sender, SeString message)
    {
        var text = SenderParser.Clean(message.TextValue);
        if (type == XivChatType.StandardEmote && string.IsNullOrWhiteSpace(sender.TextValue))
        {
            var first = message.Payloads.OfType<PlayerPayload>().FirstOrDefault();
            if (first != null)
            {
                var displayed = SenderParser.Clean(first.DisplayedName);
                foreach (var candidate in new[] { displayed, first.PlayerName })
                {
                    if (!string.IsNullOrEmpty(candidate) && text.StartsWith(candidate, StringComparison.Ordinal))
                        return text[candidate.Length..].TrimStart();
                }
            }
        }

        return text;
    }
}

/// <summary>Retrouve le nom et le monde de l'auteur d'un message.</summary>
public static class SenderParser
{
    public static (string Name, string World, uint WorldId) Parse(XivChatType type, SeString sender, SeString message)
    {
        var payload = sender.Payloads.OfType<PlayerPayload>().FirstOrDefault();

        // Emotes standard (« X salue Y. ») : le nom est dans le message, pas dans l'expéditeur.
        if (payload == null && Channels.IsEmote(type) && string.IsNullOrWhiteSpace(sender.TextValue))
            payload = message.Payloads.OfType<PlayerPayload>().FirstOrDefault();

        if (payload != null)
            return (payload.PlayerName, WorldName(payload), payload.World.RowId);

        // Pas de lien joueur : en général c'est soi-même.
        var text = Clean(sender.TextValue);
        var me = Players.MyName();
        if (!string.IsNullOrEmpty(me) && text.EndsWith(me, StringComparison.OrdinalIgnoreCase))
            return (me, Players.MyWorld(), Players.MyWorldId());

        return (text, string.Empty, 0);
    }

    private static string WorldName(PlayerPayload payload)
    {
        try
        {
            return payload.World.RowId == 0 ? string.Empty : payload.World.Value.Name.ExtractText();
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>Retire les icônes du jeu (numéros d'équipe, symbole multi-monde…) d'un texte.</summary>
    public static string Clean(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is >= '' and <= '')
                continue;
            if (char.IsControl(c))
                continue;
            sb.Append(c);
        }

        return sb.ToString().Trim();
    }
}
