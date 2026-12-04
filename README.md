# ChatSpotlight

Plugin Dalamud (FFXIV) : on choisit un groupe de personnes, et leurs messages s'affichent dans une fenêtre à part. Pratique quand il y a trop de monde et que le chat défile trop vite.

Idée de Vidå.exe, codé par Lénile.

## Ce que ça fait

- **Groupes** : autant de groupes que tu veux, chacun avec sa propre fenêtre (déplaçable, verrouillable, opacité et taille de texte réglables).
- **Fenêtre de groupe** : seulement les messages des membres, avec l'heure et le canal. Clic droit sur un message pour le copier. Elle descend toute seule, sauf si tu remontes lire.
- **Qui parle** : en haut de la fenêtre, une pastille par membre qui s'allume quand il parle, grisée s'il n'est pas dans le coin. Clic sur une pastille = cibler la personne.
- **Repère au-dessus de la tête** : une pastille de la couleur du membre apparaît au-dessus de sa tête quand il vient de parler, pour le retrouver dans la foule (désactivable).
- **Onglet dans le chat du jeu** : les messages du groupe sont aussi recopiés dans le canal *Écho*, avec le nom en couleur et cliquable. Un onglet du chat qui n'affiche que l'Écho devient l'onglet du groupe (voir plus bas).
- **Mode Proxi** : en plus des membres, le groupe reprend les messages de toute personne à moins de X yalms de toi (Dire, Emotes, Crier, Hurler). Chaque personne a sa propre couleur, et le repère au-dessus de la tête marche aussi pour elles.
- **Canaux** au choix par groupe : Dire, Emotes, Crier, Hurler, MP, Équipe, Alliance, CL, LS, CWLS, Novices, JcJ.
- **Ajouter des gens** :
  - clic droit sur un joueur (nom dans le chat, cible, liste d'amis, équipe…) → *ChatSpotlight* → *Ajouter à « groupe »* ;
  - dans les réglages : ma cible, toute mon équipe, la liste des joueurs autour de moi, ou à la main (`Prénom Nom@Monde`).
- Interface en français et en anglais.

## Commandes

- `/csp` (ou `/chatspotlight`) : ouvre les réglages.
- `/csp <nom du groupe>` : affiche ou masque la fenêtre de ce groupe.
- `/csp guide` : ouvre le guide de l'onglet du chat.

## Avoir le groupe dans un onglet du chat du jeu

Un guide pas à pas s'ouvre tout seul au premier lancement (et avec `/csp guide`), avec un bouton pour envoyer un message test.

1. Dans `/csp`, laisser cochée **Recopier dans le chat du jeu (Écho)** (cochée par défaut).
2. En jeu, sur la fenêtre de chat : bouton **+** → **Ajouter un onglet**, et le nommer (ex. « RP »).
3. Dans les réglages de ce nouvel onglet, décocher tous les canaux sauf **Écho**.
4. Dans les autres onglets (Général…), décocher **Écho** pour ne pas avoir les messages en double.

La fenêtre à part reste disponible ; on peut la masquer avec la case **Afficher la fenêtre**.

## Installer

Dans `/xlsettings` → *Experimental* → *Custom Plugin Repositories*, ajouter :

```
https://raw.githubusercontent.com/Lenile/ChatSpotlight/main/repo.json
```

puis installer **ChatSpotlight** depuis `/xlplugins`.

## Compiler et installer (plugin de dev)

1. Ouvrir le dossier dans Visual Studio / Rider (ou `dotnet build -c Release ChatSpotlight/ChatSpotlight.csproj`).
2. En jeu : `/xlsettings` → *Experimental* → *Dev Plugin Locations* → ajouter le chemin de `ChatSpotlight/bin/x64/Release/ChatSpotlight.dll`.
3. `/xlplugins` → *Dev Tools* → activer ChatSpotlight.

GitHub Actions compile aussi le plugin à chaque push : le `latest.zip` est dans les artefacts du run.
