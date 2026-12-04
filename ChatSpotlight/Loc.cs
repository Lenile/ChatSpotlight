using System.Collections.Generic;

namespace ChatSpotlight;

/// <summary>Traductions de l'interface : français, anglais.</summary>
public static class Loc
{
    public static readonly (string Code, string Name)[] Languages =
    {
        ("fr", "Français"),
        ("en", "English"),
    };

    /// <summary>Langue active ("fr", "en").</summary>
    public static string Current { get; set; } = "en";

    /// <summary>Langue par défaut : celle de Dalamud si elle est gérée, sinon l'anglais.</summary>
    public static string Default(string? dalamudLanguage)
    {
        foreach (var (code, _) in Languages)
            if (code == dalamudLanguage)
                return code;
        return "en";
    }

    public static string T(string key, params object[] args)
    {
        if (!Strings.TryGetValue(key, out var tr))
            return key;
        var text = Current == "fr" ? tr[0] : tr[1];
        return args.Length == 0 ? text : string.Format(text, args);
    }

    // Clé → { français, anglais }
    private static readonly Dictionary<string, string[]> Strings = new()
    {
        // --- Commandes ---
        ["command_help"] = new[]
        {
            "Ouvre les réglages. « /csp <groupe> » affiche ou masque la fenêtre d'un groupe. « /csp guide » ouvre le guide de l'onglet du chat.",
            "Opens the settings. \"/csp <group>\" shows or hides a group's window. \"/csp guide\" opens the chat tab guide.",
        },
        ["command_help_alias"] = new[] { "Alias de /csp.", "Alias of /csp." },
        ["command_unknown_group"] = new[] { "Aucun groupe nommé « {0} ».", "No group named \"{0}\"." },

        // --- Groupes ---
        ["default_group_name"] = new[] { "Mon groupe", "My group" },
        ["new_group_name"] = new[] { "Groupe {0}", "Group {0}" },
        ["new_group"] = new[] { "+ Nouveau groupe", "+ New group" },
        ["no_group_selected"] = new[] { "Choisis un groupe à gauche.", "Pick a group on the left." },
        ["group_name"] = new[] { "Nom du groupe", "Group name" },
        ["show_window"] = new[] { "Afficher la fenêtre", "Show window" },
        ["delete_group"] = new[] { "Supprimer le groupe", "Delete group" },
        ["delete_group_help"] = new[] { "Maintiens Ctrl pour supprimer.", "Hold Ctrl to delete." },
        ["clear_log"] = new[] { "Vider les messages", "Clear messages" },

        // --- Réglages généraux ---
        ["language"] = new[] { "Langue", "Language" },
        ["include_mine"] = new[] { "Inclure mes messages", "Include my messages" },
        ["include_mine_help"] = new[]
        {
            "Affiche aussi ce que tu dis dans les fenêtres, pour suivre la conversation.",
            "Also shows what you say in the windows, so you can follow the conversation.",
        },

        // --- Onglet du chat du jeu ---
        ["copy_to_game_chat"] = new[] { "Recopier dans le chat du jeu (Écho)", "Copy to the game chat (Echo)" },
        ["copy_to_game_chat_help"] = new[]
        {
            "Les messages du groupe sont recopiés dans le canal Écho.\nDans le jeu : clic droit sur les onglets du chat → Ajouter un onglet, puis dans ses réglages ne cocher que « Écho ».\nPense à décocher « Écho » dans tes autres onglets pour éviter les doublons.",
            "Group messages are copied to the Echo channel.\nIn game: add a chat tab, then in its settings tick only \"Echo\".\nUntick \"Echo\" in your other tabs to avoid duplicates.",
        },
        ["group_tag"] = new[] { "Nom du groupe dans le chat", "Group name in chat" },
        ["group_tag_help"] = new[]
        {
            "Ajoute [nom du groupe] devant les messages recopiés dans le chat du jeu (utile avec plusieurs groupes).",
            "Adds [group name] before messages copied to the game chat (useful with several groups).",
        },

        // --- Guide de l'onglet du chat ---
        ["guide_button"] = new[] { "Guide de l'onglet", "Tab guide" },
        ["guide_title"] = new[] { "ChatSpotlight — Onglet du chat", "ChatSpotlight — Chat tab" },
        ["guide_intro"] = new[]
        {
            "ChatSpotlight recopie les messages de tes groupes dans le canal Écho. Avec un onglet qui n'affiche que l'Écho, tu as ton groupe directement dans le chat du jeu. Ça se règle une seule fois, le jeu s'en souvient.",
            "ChatSpotlight copies your groups' messages to the Echo channel. With a tab that shows only Echo, you get your group right in the game chat. You only set it up once; the game remembers it.",
        },
        ["guide_step1"] = new[]
        {
            "Sur la fenêtre de chat du jeu, clique sur le + à côté des onglets, puis « Ajouter un onglet ». Donne-lui un nom (par exemple « RP »).",
            "On the game chat window, click the + next to the tabs, then \"Add tab\". Give it a name (for example \"RP\").",
        },
        ["guide_step2"] = new[]
        {
            "Ouvre les réglages du chat (roue dentée à côté du +), choisis ce nouvel onglet, décoche tout et ne coche que « Écho ».",
            "Open the chat settings (gear next to the +), pick the new tab, untick everything and tick only \"Echo\".",
        },
        ["guide_step3"] = new[]
        {
            "Toujours dans ces réglages, décoche « Écho » dans tes autres onglets (Général…), sinon les messages apparaîtront en double.",
            "Still in those settings, untick \"Echo\" in your other tabs (General…), or messages will show up twice.",
        },
        ["guide_step4"] = new[]
        {
            "Envoie un message test : il doit apparaître dans ton nouvel onglet, et seulement là.",
            "Send a test message: it should show up in your new tab, and only there.",
        },
        ["guide_send_test"] = new[] { "Envoyer un message test", "Send a test message" },
        ["guide_test_sent"] = new[] { "Envoyé, regarde ton chat !", "Sent, check your chat!" },
        ["guide_test_message"] = new[]
        {
            "Message test : si tu le vois dans ton onglet du groupe (et pas ailleurs), c'est réglé !",
            "Test message: if you see this in your group tab (and nowhere else), you're all set!",
        },
        ["guide_all_done"] = new[] { "Tout est prêt !", "All set!" },
        ["guide_finish"] = new[] { "Terminer", "Finish" },
        ["guide_already_done"] = new[] { "C'est déjà fait", "Already done" },
        ["guide_later"] = new[] { "Plus tard", "Later" },
        ["guide_reopen_hint"] = new[]
        {
            "Tu peux rouvrir ce guide avec « /csp guide » ou le bouton « Guide de l'onglet » dans les réglages.",
            "You can reopen this guide with \"/csp guide\" or the \"Tab guide\" button in the settings.",
        },

        // --- Mode Proxi ---
        ["proximity_mode"] = new[] { "Mode Proxi", "Proxi mode" },
        ["proximity_mode_help"] = new[]
        {
            "Ajoute aussi les messages de toute personne à portée (Dire, Emotes, Crier, Hurler), même hors du groupe.\nLes membres du groupe restent toujours affichés, peu importe la distance.",
            "Also adds messages from anyone in range (Say, Emotes, Yell, Shout), even outside the group.\nGroup members are always shown, whatever the distance.",
        },
        ["proximity_range"] = new[] { "Portée", "Range" },
        ["proximity_range_format"] = new[] { "%.0f yalms", "%.0f yalms" },
        ["proximity_range_label"] = new[] { "Proxi : {0} yalms", "Proxi: {0} yalms" },
        ["proxi_status"] = new[] { "Proxi : {0} yalms · {1} joueur(s) à portée", "Proxi: {0} yalms · {1} player(s) in range" },

        // --- Onglets ---
        ["tab_members"] = new[] { "Membres", "Members" },
        ["tab_channels"] = new[] { "Canaux", "Channels" },
        ["tab_display"] = new[] { "Affichage", "Display" },

        // --- Membres ---
        ["members_title"] = new[] { "Personnes suivies ({0})", "Followed people ({0})" },
        ["members_empty"] = new[] { "Personne pour l'instant.", "Nobody yet." },
        ["nearby_distance"] = new[] { "dans le coin ({0} m)", "nearby ({0} m)" },
        ["not_nearby"] = new[] { "pas dans le coin", "not nearby" },
        ["remove"] = new[] { "Retirer", "Remove" },
        ["add_title"] = new[] { "Ajouter quelqu'un", "Add someone" },
        ["add_target"] = new[] { "Ma cible", "My target" },
        ["add_party"] = new[] { "Mon équipe", "My party" },
        ["manual_hint"] = new[] { "Prénom Nom@Monde", "First Last@World" },
        ["add"] = new[] { "Ajouter", "Add" },
        ["context_menu_help"] = new[]
        {
            "Astuce : clic droit sur un joueur (nom dans le chat, cible, liste d'amis…) → ChatSpotlight.",
            "Tip: right-click a player (name in chat, target, friend list…) → ChatSpotlight.",
        },
        ["nearby_title"] = new[] { "Joueurs autour de moi ({0})", "Players around me ({0})" },
        ["nearby_filter"] = new[] { "Filtrer par nom ou monde…", "Filter by name or world…" },
        ["nearby_none"] = new[] { "Aucun joueur.", "No players." },
        ["no_player_target"] = new[] { "Ta cible n'est pas un joueur.", "Your target isn't a player." },
        ["party_added"] = new[] { "{0} membre(s) de l'équipe ajouté(s).", "{0} party member(s) added." },
        ["member_added"] = new[] { "{0} ajouté(e).", "{0} added." },
        ["member_exists"] = new[] { "{0} est déjà dans le groupe.", "{0} is already in the group." },

        // --- Menu contextuel ---
        ["menu_add_to"] = new[] { "Ajouter à « {0} »", "Add to \"{0}\"" },
        ["menu_remove_from"] = new[] { "Retirer de « {0} »", "Remove from \"{0}\"" },
        ["menu_new_group"] = new[] { "Nouveau groupe avec cette personne", "New group with this person" },

        // --- Canaux ---
        ["channels_help"] = new[]
        {
            "Les messages des personnes suivies sur ces canaux apparaissent dans la fenêtre du groupe.",
            "Messages from followed people on these channels appear in the group's window.",
        },
        ["channel_say"] = new[] { "Dire (/s)", "Say (/s)" },
        ["channel_emote"] = new[] { "Emotes (/em)", "Emotes (/em)" },
        ["channel_yell"] = new[] { "Crier (/y)", "Yell (/y)" },
        ["channel_shout"] = new[] { "Hurler (/sh)", "Shout (/sh)" },
        ["channel_tell"] = new[] { "Messages privés (/t)", "Tells (/t)" },
        ["channel_party"] = new[] { "Équipe (/p)", "Party (/p)" },
        ["channel_alliance"] = new[] { "Alliance (/a)", "Alliance (/a)" },
        ["channel_fc"] = new[] { "Compagnie libre (/fc)", "Free Company (/fc)" },
        ["channel_ls"] = new[] { "Linkshells (LS1-8)", "Linkshells (LS1-8)" },
        ["channel_cwls"] = new[] { "Linkshells inter-monde", "Cross-world linkshells" },
        ["channel_nn"] = new[] { "Réseau des novices", "Novice Network" },
        ["channel_pvp"] = new[] { "Équipe JcJ", "PvP Team" },

        ["tag_say"] = new[] { "Dire", "Say" },
        ["tag_emote"] = new[] { "Emote", "Emote" },
        ["tag_yell"] = new[] { "Crier", "Yell" },
        ["tag_shout"] = new[] { "Hurler", "Shout" },
        ["tag_tell"] = new[] { "MP", "Tell" },
        ["tag_party"] = new[] { "Équipe", "Party" },
        ["tag_alliance"] = new[] { "Alliance", "Alliance" },
        ["tag_fc"] = new[] { "CL", "FC" },
        ["tag_nn"] = new[] { "Novices", "NN" },
        ["tag_pvp"] = new[] { "JcJ", "PvP" },

        // --- Affichage ---
        ["speaking_seconds"] = new[] { "Durée « en train de parler »", "\"Speaking\" duration" },
        ["head_marker"] = new[] { "Repère au-dessus de la tête", "Marker above their head" },
        ["head_marker_help"] = new[]
        {
            "Affiche une pastille colorée au-dessus des membres qui viennent de parler, pour les repérer dans la foule.",
            "Shows a colored dot above members who just spoke, to spot them in a crowd.",
        },
        ["show_member_bar"] = new[] { "Barre des membres en haut de la fenêtre", "Member bar at the top of the window" },
        ["show_timestamps"] = new[] { "Afficher l'heure", "Show timestamps" },
        ["show_channel"] = new[] { "Afficher le canal", "Show channel" },
        ["lock_window"] = new[] { "Verrouiller la fenêtre (position et taille)", "Lock window (position and size)" },
        ["opacity"] = new[] { "Opacité du fond", "Background opacity" },
        ["font_scale"] = new[] { "Taille du texte", "Text size" },
        ["max_lines"] = new[] { "Messages gardés", "Messages kept" },

        // --- Fenêtre de groupe ---
        ["window_empty"] = new[]
        {
            "Ce groupe est vide. Ajoute des personnes dans les réglages ou par clic droit sur un joueur.",
            "This group is empty. Add people in the settings or by right-clicking a player.",
        },
        ["open_settings"] = new[] { "Ouvrir les réglages", "Open settings" },
        ["window_waiting"] = new[] { "En attente de messages…", "Waiting for messages…" },
        ["tooltip_nearby"] = new[] { "Dans le coin ({0} m) — clic pour cibler", "Nearby ({0} m) — click to target" },
        ["tooltip_not_nearby"] = new[] { "Pas dans le coin", "Not nearby" },
        ["tooltip_never_spoke"] = new[] { "N'a encore rien dit", "Hasn't said anything yet" },
        ["tooltip_last_spoke"] = new[] { "A parlé il y a {0}", "Spoke {0} ago" },
        ["tooltip_copy"] = new[] { "Clic droit pour copier", "Right-click to copy" },
        ["ago_seconds"] = new[] { "{0} s", "{0}s" },
        ["ago_minutes"] = new[] { "{0} min", "{0} min" },
        ["ago_hours"] = new[] { "{0} h", "{0} h" },
    };
}
