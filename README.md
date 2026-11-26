# ChatSpotlight

Plugin Dalamud (FFXIV) : on choisit un groupe de personnes, et leurs messages s'affichent dans une fenêtre à part. Pratique quand il y a trop de monde et que le chat défile trop vite.

Idée de Vidå.exe, codé par Lénile.

## Ce que ça fait

- **Groupes** : autant de groupes que tu veux, chacun avec sa propre fenêtre (déplaçable, verrouillable, opacité et taille de texte réglables).
- **Fenêtre de groupe** : seulement les messages des membres, avec l'heure et le canal. Clic droit sur un message pour le copier. Elle descend toute seule, sauf si tu remontes lire.
- **Qui parle** : en haut de la fenêtre, une pastille par membre qui s'allume quand il parle, grisée s'il n'est pas dans le coin. Clic sur une pastille = cibler la personne.
- **Repère au-dessus de la tête** : une pastille de la couleur du membre apparaît au-dessus de sa tête quand il vient de parler, pour le retrouver dans la foule (désactivable).
- **Canaux** au choix par groupe : Dire, Emotes, Crier, Hurler, MP, Équipe, Alliance, CL, LS, CWLS, Novices, JcJ.
- **Ajouter des gens** :
  - clic droit sur un joueur (nom dans le chat, cible, liste d'amis, équipe…) → *ChatSpotlight* → *Ajouter à « groupe »* ;
  - dans les réglages : ma cible, toute mon équipe, la liste des joueurs autour de moi, ou à la main (`Prénom Nom@Monde`).
- Interface en français et en anglais.

## Commandes

- `/csp` (ou `/chatspotlight`) : ouvre les réglages.
- `/csp <nom du groupe>` : affiche ou masque la fenêtre de ce groupe.

## Compiler et installer (plugin de dev)

1. Ouvrir le dossier dans Visual Studio / Rider (ou `dotnet build -c Release ChatSpotlight/ChatSpotlight.csproj`).
2. En jeu : `/xlsettings` → *Experimental* → *Dev Plugin Locations* → ajouter le chemin de `ChatSpotlight/bin/x64/Release/ChatSpotlight.dll`.
3. `/xlplugins` → *Dev Tools* → activer ChatSpotlight.

GitHub Actions compile aussi le plugin à chaque push : le `latest.zip` est dans les artefacts du run.
