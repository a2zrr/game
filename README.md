# UniScape

Jeu d'infiltration en pixel art, fait avec **MonoGame** (DesktopGL) et **.NET 10**. Tu t'es endormi à la fac : sors des étages sans te faire attraper par les gardes et les caméras. Le score est ton temps (plus petit = mieux).

## Prérequis

- .NET 10 SDK (`dotnet --version` doit afficher 10.x).
- Les paquets MonoGame sont téléchargés automatiquement par `dotnet build` (NuGet).
- Linux ou Windows.

## Compiler

Depuis la racine du dépôt :

```bash
dotnet build UniScape
dotnet build ValidationUniScape
```

Si la construction du contenu (`Content.mgcb`) échoue avec un message « mgcb » ou « tool » : lance `dotnet tool restore` dans le dossier `UniScape/` (l'outil est déclaré dans `UniScape/.config/dotnet-tools.json`).

Les textes sont dessinés avec une police pixel intégrée au code (`UniScape/PolicePixel.cs`) : il n'y a aucun fichier de police à installer.

## Lancer le jeu

```bash
dotnet run --project UniScape
```

Le jeu trouve tout seul le dossier `xml/` (il remonte depuis le programme). Au démarrage, la validation des XML affiche les erreurs éventuelles dans la console.

Commandes : flèches ou Z Q S D pour bouger, P pause, Échap pour revenir au menu, Entrée pour valider, F3 pour afficher les zones de collision en rouge.

## Lancer le programme de test (sans graphismes)

```bash
dotnet run --project ValidationUniScape
```

Ce programme valide **tous** les fichiers XML (aucune ligne `ERROR` ne doit apparaître), génère les pages HTML et `xml/games.xml`, lit `assets.xml` avec XmlReader, fait des requêtes DOM + XPath et montre la sérialisation d'un profil.

## Où sont les fichiers

| Dossier | Contenu |
|---|---|
| `UniScape/` | Le jeu MonoGame (classes C#, `Content/` pour les images) |
| `ValidationUniScape/` | Le programme de test sans graphismes |
| `xml/` | Réglages (`game.xml`), images (`assets.xml`), étages (`floor_0.xml`, `floor_1.xml`), profils (`profiles/`), sauvegarde (`save.xml`), liste des parties (`games.xml`, généré) |
| `xsd/` | Les schémas de validation |
| `xslt/` | Les feuilles de transformation |
| `html/` | Les pages générées : une par joueur, et `highscores.html` |
| `css/` | Les styles des pages HTML |
| `uml/` | Diagrammes PlantUML (classes et séquence) |

## Documentation technique

Les classes et les méthodes ont des commentaires `//` en français, directement dans le code.

## Notes

- Une partie est enregistrée à la fin (gagnée ou perdue). Une partie abandonnée avec Échap n'est pas enregistrée.
- Le nom du joueur : 1 à 16 caractères (lettres sans accent, chiffres, `_`, `-`). Il sert de nom de fichier.