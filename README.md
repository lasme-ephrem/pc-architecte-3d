# PC Architecte

Un atelier en 3D pour apprendre comment marche un ordinateur de 2026 et monter son PC, pour le jeu ou pour l'IA.
Le jeu est en français et en anglais.

## Lancer le jeu

- Double-clique sur `Build/PC Architecte/PC Architecte.exe` (Windows 64 bits).
- Ce dossier `Build` n'est pas gardé dans git. Pour le refaire : ouvre le projet dans Unity 6000.3.28f1, puis menu **PC Architecte > Construire pour Windows**.
- Pour jouer dans l'éditeur : ouvre la scène `Assets/Scenes/Atelier.unity` et appuie sur Lecture.

## Ce qu'on peut faire

| Partie | À quoi elle sert |
|---|---|
| Guide | 15 étapes qui apprennent à monter un premier PC, pièce par pièce. |
| Montage libre | 83 pièces à choisir, à glisser dans le boîtier, puis à fixer et à brancher (vis, clips, pâte thermique, câbles). |
| Catalogue | Filtres, tri, comparaison de deux pièces, budget à ne pas dépasser. |
| Diagnostic | Dit ce qui ne rentre pas, ce qui manque, ce qui est mal branché, et donne une note sur 100. |
| Mesures | Températures, bruit, électricité à la prise et coût par an, images par seconde en jeu, vitesse des modèles d'IA. |
| Banc d'essai | Allume le PC : démarrage, pannes à trouver, test de charge. |
| Comprendre | 8 scénarios animés (lancer un jeu, faire tourner une IA...), l'intérieur de 6 pièces, un glossaire de 36 mots et un quiz. |
| Défis | 12 défis notés de 1 à 3 étoiles, et 12 succès à débloquer. |
| Export | Fiche du montage en texte ou en image (dans `Documents/PC Architecte`) et code de partage `PCA1-...` à coller sur l'écran titre. |
| Réglages | Langue, taille du texte, qualité, plein écran, volumes, couleur de l'éclairage, formes en plus des couleurs. |

## Commandes

| Geste | Effet |
|---|---|
| Glisser une pièce de la liste vers le boîtier | La poser |
| Bouton « Installer » d'une pièce de la liste | La poser aussi |
| Clic sur une étiquette dorée (« + Mémoire vive ») | Choisir cet emplacement : la silhouette bleue montre où ira la pièce |
| Clic sur une étiquette verte (« Brancher », « Visser ») ou sur la forme verte | Faire le geste |
| Maintenir un bouton de la souris et bouger | Tourner autour du PC |
| Molette, ou Page haut / Page bas | Zoom |
| Flèches du clavier | Tourner autour du PC |
| 1 / 2 | Passer de Monter à Comprendre |
| Échap | Pause |

## Sauvegarde

Tout est gardé tout seul dans un seul fichier : `%USERPROFILE%\AppData\LocalLow\PC Architecte\PC Architecte\configurations.json`
(montage en cours, montages enregistrés, étoiles, succès, réglages). Efface ce fichier pour repartir de zéro.

## Ce qu'il faut savoir

- Les prix, les températures, les images par seconde et les vitesses d'IA sont des **ordres de grandeur** choisis pour apprendre, pas des relevés.
- Le réglage **Qualité de l'image** allège l'image sur une machine modeste : « Légère » coupe les ombres et les effets, « Belle » ajoute le flou d'arrière-plan.
- Les pièces portent des noms génériques proches du marché de 2026 ; ce ne sont pas des fiches de produits réels.

## Pour modifier le jeu

| Dossier | Contenu |
|---|---|
| `Assets/Scripts` | Tout le code du jeu. `Catalogue.cs` pour les pièces, `Diagnostic.cs` pour les règles, `Mesures.cs` pour les calculs, `Defis.cs` pour les défis. |
| `Assets/Resources/Modeles` | Les 53 modèles 3D, fabriqués par `Outils/generer_modeles.py` avec Blender. |
| `Assets/Resources/Textures` | Les textures de matière (grain, métal brossé, circuit, bois...), fabriquées par le menu **PC Architecte > Fabriquer les textures**. |
| `Assets/Editor/Tests` | 40 tests automatiques. Dans Unity : Window > General > Test Runner > EditMode > Run All. |
| `Outils/traductions/anglais.tsv` | Les textes anglais. Après un changement : `python Outils/generer_anglais.py`. `python Outils/extraire_textes.py` liste les textes sans traduction. |

Refaire les modèles 3D :

```bash
"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --factory-startup --disable-autoexec -b --python Outils/generer_modeles.py -- Assets/Resources/Modeles
```
