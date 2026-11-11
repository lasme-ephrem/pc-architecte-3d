# PC Architecte

Un atelier en 3D pour apprendre comment marche un ordinateur de 2026 et monter son PC, pour le jeu ou pour l'IA.
Le jeu est en français et en anglais.

## Installer et lancer le jeu

- **Avec l'installateur** : double-clique sur `Build/Installer PC Architecte.exe`. Le jeu s'installe pour ton compte Windows seulement (pas besoin de droits d'administrateur), dans `%LOCALAPPDATA%\Programs\PC Architecte`, avec un raccourci sur le bureau et dans le menu Démarrer. On le désinstalle depuis Paramètres > Applications > Applications installées.
- **Sans installer** : double-clique sur `Build/PC Architecte/PC Architecte.exe`.
- Le dossier `Build` n'est pas gardé dans git. Pour le refaire : ouvre le projet dans Unity 6000.3.28f1, menu **PC Architecte > Construire pour Windows**, puis fabrique l'installateur :

```bash
powershell -ExecutionPolicy Bypass -File Outils/installateur/creer_installateur.ps1
```

- Pour jouer dans l'éditeur : ouvre la scène `Assets/Scenes/Atelier.unity` et appuie sur Lecture.

## Ce qu'on peut faire

| Partie | À quoi elle sert |
|---|---|
| Guide | 15 étapes qui apprennent à monter un premier PC, pièce par pièce. |
| Montage libre | 145 pièces à choisir, à glisser dans le boîtier, puis à fixer, brancher et ranger (vis, clips, pâte thermique, câbles). |
| Catalogue | Filtres, tri, comparaison de deux pièces, budget à ne pas dépasser. |
| Diagnostic | Dit ce qui ne rentre pas, ce qui manque, ce qui est mal branché, et donne une note sur 100. |
| Mesures | Températures, bruit, électricité à la prise et coût par an, images par seconde en jeu, vitesse des modèles d'IA. |
| Banc d'essai | Allume le PC : démarrage, pannes, test de charge. |
| BIOS | Profil mémoire, courbe des ventilateurs, disque de démarrage, mode économie du processeur, avec leur effet sur les mesures. |
| Panne mystère | Le jeu défait un geste en secret : allume le PC, observe le symptôme, trouve la cause. |
| Vue éclatée | Les pièces s'écartent du boîtier, chacune avec son nom. |
| Comparer | Deux montages côte à côte : prix, images par seconde, IA, chaleur, bruit, électricité, pièces. |
| Conseiller de budget | Un budget et un usage (1080p, 1440p, 4K, IA) : il propose le montage le plus apte et explique chaque choix. |
| Trois ans plus tard | Garde ton PC trois ans : les jeux s'alourdissent, une cagnotte annuelle permet de l'améliorer. |
| Reconnais la pièce | Une pièce brille en doré : laquelle est-ce ? Dix manches. |
| Mode photo | Interface cachée, caméra libre, image enregistrée dans `Documents/PC Architecte`. |
| Comprendre | 11 scénarios animés (lancer un jeu, faire tourner une IA, diffuser en direct, copier un dossier, compiler...), l'intérieur de 6 pièces, un glossaire et un quiz par scénario. |
| Défis | 12 défis notés de 1 à 3 étoiles, et 18 succès à débloquer. |
| Profils | Plusieurs joueurs sur le même PC, chacun avec ses montages, ses étoiles et ses réglages. |
| Export | Fiche du montage en texte ou en image et code de partage `PCA1-...` à coller sur l'écran titre. |
| Réglages | Langue, taille du texte, qualité, plein écran, volumes, couleur de l'éclairage, formes en plus des couleurs. |

## Commandes

| Clavier et souris | Manette | Effet |
|---|---|---|
| Glisser une pièce de la liste vers le boîtier, ou bouton « Installer » | Croix + A sur « Installer » | Poser une pièce |
| Clic sur une étiquette dorée (« + Mémoire vive ») | LB / RB | Choisir un emplacement |
| Clic sur une étiquette ou une forme verte (« Brancher », « Visser ») | — | Faire le geste |
| Glisser dans le vide, flèches | Stick droit | Tourner autour du PC |
| Molette, Page haut / Page bas | Gâchettes | Zoomer |
| 1 / 2 | Vue | Passer de Monter à Comprendre |
| Ctrl+Z / Ctrl+Y | — | Annuler / rétablir |
| E | X | Vue éclatée |
| P, puis Entrée | — (puis A) | Mode photo, puis enregistrer l'image |
| — | Y | Allumer ou éteindre le PC |
| Échap | Menu | Pause (ou sortir du mode photo, de la vue éclatée) |

## Sauvegarde

Tout est gardé tout seul dans `%USERPROFILE%\AppData\LocalLow\PC Architecte\PC Architecte` :
`configurations.json` pour le premier profil, `profil-2.json`, `profil-3.json`... pour les suivants, et `profils.json` pour la liste.
La désinstallation ne les efface pas : une réinstallation retrouve tout.

## Ce qu'il faut savoir

- Les prix, les températures, les images par seconde et les vitesses d'IA sont des **ordres de grandeur** choisis pour apprendre, pas des relevés.
- Le réglage **Qualité de l'image** allège l'image sur une machine modeste : « Légère » coupe les ombres et les effets, « Belle » ajoute le flou d'arrière-plan.
- Processeurs, cartes graphiques et cartes mères portent les noms de produits réels de 2025-2026 ; boîtiers, alimentations et accessoires sont génériques. Les caractéristiques sont simplifiées.

## Pour modifier le jeu

| Dossier | Contenu |
|---|---|
| `Assets/Scripts` | Tout le code du jeu. `Catalogue.cs` et `CatalogueEtendu.cs` pour les pièces, `Diagnostic.cs` pour les règles, `Mesures.cs` pour les calculs, `Defis.cs` pour les défis, `Conseiller.cs` pour le conseiller de budget. |
| `Assets/Resources/Modeles` | Les 53 modèles 3D, fabriqués par `Outils/generer_modeles.py` avec Blender. |
| `Assets/Resources/Textures` | Les textures de matière, fabriquées par le menu **PC Architecte > Fabriquer les textures**. |
| `Assets/Editor/Tests` | 50 tests automatiques. Dans Unity : Window > General > Test Runner > EditMode > Run All. |
| `Outils/traductions/anglais.tsv` | Les textes anglais. Après un changement : `python Outils/generer_anglais.py`. `python Outils/extraire_textes.py` liste les textes sans traduction. |
| `Outils/installateur` | L'installateur (fabriqué avec IExpress, fourni avec Windows) et ses scripts d'installation et de désinstallation. |

Les nouvelles pièces doivent être ajoutées **à la fin** de `CatalogueEtendu.cs` : les codes de partage numérotent les pièces dans l'ordre du catalogue.

Refaire les modèles 3D :

```bash
"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --factory-startup --disable-autoexec -b --python Outils/generer_modeles.py -- Assets/Resources/Modeles
```
