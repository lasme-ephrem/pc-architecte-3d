# PC Architecte

Un atelier en 3D pour apprendre comment marche un ordinateur de 2026 et monter son PC, pour le jeu ou pour l'IA, avec des références commerciales et des prix datés.
Le jeu est en français et en anglais. Consulte les [notes de version](NOTES_DE_VERSION.md) et le [rapport de validation](VALIDATION.md).

## Installer et lancer le jeu

- **Avec l'installateur** : double-clique sur `Build/Installer PC Architecte.exe`. Le jeu s'installe pour ton compte Windows seulement (pas besoin de droits d'administrateur), dans `%LOCALAPPDATA%\Programs\PC Architecte`, avec un raccourci sur le bureau et dans le menu Démarrer. On le désinstalle depuis Paramètres > Applications > Applications installées.
- **Sans installer** : double-clique sur `Build/PC Architecte/PC Architecte.exe`.
- Le dossier `Build` n'est pas gardé dans git. Pour le refaire : ouvre le projet dans Unity 6.7 LTS (6000.7.0f1), menu **PC Architecte > Construire pour Windows**, puis fabrique l'installateur :

```bash
powershell -ExecutionPolicy Bypass -File Outils/installateur/creer_installateur.ps1
```

- Pour jouer dans l'éditeur : ouvre la scène `Assets/Scenes/Atelier.unity` et appuie sur Lecture.

## Ce qu'on peut faire

| Partie | À quoi elle sert |
|---|---|
| Accueil | Alterne entre une tour de jeu et une station IA. Si aucun montage n’est en cours, « Explorer le PC exposé » ouvre une copie modifiable dans l’atelier. |
| Guide | 16 étapes qui apprennent à monter un premier PC, pièce par pièce, jusqu'à l'installation du système. |
| Montage libre | 150 produits réels à choisir, à glisser dans le boîtier, puis à fixer, brancher et ranger (vis, clips, pâte thermique, câbles). Les gestes sont animés. |
| Catalogue | Recherche par fabricant, modèle ou référence, filtres de compatibilité et de budget, comparaison et vignettes en 3D. |
| Ma configuration | La liste d'achats du montage : nom exact, référence, prix, marchand, total. À copier ou à enregistrer en texte, en tableau ou en image. |
| Diagnostic | Dit ce qui ne rentre pas, ce qui manque, ce qui est mal branché, et donne une note sur 100. |
| Mesures | Températures, bruit, électricité à la prise et coût par an, images par seconde en jeu, vitesse des modèles d'IA. |
| Labo | Compare trois températures ambiantes, quatre durées de charge, plusieurs écrans et profils BIOS. Les informations de l’ordinateur hôte sont lues localement. Seule l’application explicite du profil BIOS modifie le montage virtuel. |
| Banc d'essai | Allume le PC : démarrage, pannes, test de charge. |
| Vue écran | Passe devant le moniteur du PC allumé : installe Windows 11, Linux ou les deux, puis utilise un bureau avec six applications (matériel et pilotes, moniteur, jeux, assistant IA, affichage, disques). |
| BIOS | Profil mémoire, courbe des ventilateurs, disque de démarrage, mode économie du processeur, avec leur effet sur les mesures. |
| Panne mystère | Le jeu défait un geste en secret : allume le PC, observe le symptôme, trouve la cause. |
| Vue éclatée | Les pièces s'écartent du boîtier, chacune avec son nom. |
| Comparer | Deux montages côte à côte : prix, images par seconde, IA, chaleur, bruit, électricité, pièces. |
| Conseiller de budget | Un budget et un usage (1080p, 1440p, 4K, IA) : il propose le montage le plus apte et explique chaque choix. |
| Vue IA | Où un modèle de langage se range dans le PC (mémoire vidéo d'une ou deux cartes, mémoire vive), à quelle vitesse il répond, ce qu'il consomme, et la comparaison avec d'autres machines. |
| Trois ans plus tard | Garde ton PC trois ans : les jeux s'alourdissent, une cagnotte annuelle permet de l'améliorer. |
| Reconnais la pièce | Une pièce brille en doré : laquelle est-ce ? Dix manches. |
| Mode photo | Interface cachée, caméra libre, image enregistrée dans `Documents/PC Architecte`. |
| Comprendre | 11 scénarios animés (lancer un jeu, faire tourner une IA, diffuser en direct, copier un dossier, compiler...), l'intérieur de 6 pièces, un glossaire et un quiz par scénario. |
| Défis | 18 défis notés de 1 à 3 étoiles, et 25 succès à débloquer. |
| Mon setup | Une pièce en 3D autour du PC : bureau, chaise et 69 articles réels à placer, trois ambiances, posture notée sur 100, photo. |
| Profils | Plusieurs joueurs sur le même PC, chacun avec son emblème, sa couleur, ses montages, ses étoiles et ses réglages. |
| Export | Fiche du montage en texte ou en image et code de partage `PCA1-...` ou `PCA2-...` à coller sur l'écran titre. |
| Réglages | Langue, taille du texte, qualité, plein écran, volumes, palette de sons (Atelier, Détente, Lo-fi, Café, Nuage, Jardin zen, Lagon, Veillée), couleur de l'éclairage, formes en plus des couleurs. |

## Commandes

| Clavier et souris | Manette | Effet |
|---|---|---|
| Attraper une fiche du catalogue (ou sa poignée « Glisser ») et la lâcher sur le boîtier, ou bouton « Installer » | Croix + A sur « Installer » | Poser une pièce |
| Clic sur une étiquette dorée (« + Mémoire vive ») | LB / RB | Choisir un emplacement |
| Clic sur une étiquette ou une forme verte (« Brancher », « Visser ») | — | Faire le geste |
| Glisser dans le vide, flèches | Stick droit | Tourner autour du PC |
| Molette, Page haut / Page bas | Gâchettes | Zoomer |
| 1 / 2 | Vue | Passer de Monter à Comprendre |
| Ctrl+Z / Ctrl+Y | — | Annuler / rétablir |
| E | X | Vue éclatée |
| L | — | Ma configuration (liste d'achats) |
| Glisser un objet du plateau ou sa pastille à quatre flèches (dans Mon setup) | — | Déplacer l'objet |
| R (dans Mon setup) | — | Tourner l'objet choisi |
| Suppr (au démarrage, dans la vue écran) | — | Entrer dans le BIOS |
| P, puis Entrée | — (puis A) | Mode photo, puis enregistrer l'image |
| — | Y | Allumer ou éteindre le PC |
| Échap | Menu | Pause (ou sortir du mode photo, de la vue éclatée) |

## Sauvegarde

Tout est gardé tout seul dans `%USERPROFILE%\AppData\LocalLow\PC Architecte\PC Architecte` (l'éditeur Unity, lui, utilise le sous-dossier `Editeur`) :
`configurations.json` pour le premier profil, `profil-2.json`, `profil-3.json`... pour les suivants, et `profils.json` pour la liste.
Une écriture passe par un fichier temporaire et conserve la version précédente au format `.bak`. En cas de fichier illisible, le jeu essaie cette copie au lancement. Les sauvegardes restent en place après désinstallation.

Les anciens codes PCA1 gardent leur numérotation. Le jeu produit un code PCA2 si le budget exige une précision à l’euro, si le BIOS a été modifié ou si un système est installé. Les codes contiennent le montage seul, sans les articles du setup ni les prix personnalisés.

## Ce qu'il faut savoir

- Le catalogue français est daté du 11 novembre 2026. Sur 150 pièces, 147 prix sont marqués comme relevés, deux comme estimés et un comme ancien. Le marchand, la date et la source figurent dans la fiche lorsqu’ils sont disponibles. Tu peux modifier les prix dans `Documents/PC Architecte/prix.tsv`.
- Les estimations de performances, de consommation, de chaleur, de bruit et de vitesse en IA servent à comparer des choix dans un modèle simplifié. Le jeu ne lance pas de test de charge sur le PC hôte.
- Le réglage **Qualité de l'image** allège l'image sur une machine modeste : « Légère » coupe les ombres et les effets, « Belle » ajoute le flou d'arrière-plan.
- Les formes 3D sont partagées entre plusieurs références d’une même famille. La fiche commerciale permet d’identifier le produit. Pour 31 pièces, le code fabricant reste à renseigner. Vérifie le manuel du fabricant avant un achat réel.

## Pour modifier le jeu

| Dossier | Contenu |
|---|---|
| `Assets/Scripts` | Tout le code du jeu. `Catalogue.cs`, `CatalogueEtendu.cs` et `CatalogueIA.cs` pour les pièces, `Diagnostic.cs` pour les règles, `Mesures.cs` et `IA.cs` pour les calculs, `Defis.cs` pour les défis, `Conseiller.cs` pour le conseiller de budget, `VueEcran.cs` pour l'écran du PC, `Sons.cs` et `Musique.cs` pour les sons et les musiques (fabriqués par le code), `Pointeur.cs` pour le pointeur de la souris, `Setup.cs` et `PieceSetup.cs` pour le setup, `Pictos.cs` pour les pictogrammes. |
| `Outils/prix` | Les relevés de prix (`releves/*.tsv` : produit, référence, prix, date, marchand, lien, caractéristiques). Après un changement : `python Outils/prix/assembler.py`, qui écrit `Assets/Resources/Donnees`. `CONSIGNES.md` explique comment faire un relevé. |
| `Assets/Resources/Modeles` | Les 104 modèles 3D (pièces, mobilier et accessoires du setup), fabriqués par `Outils/generer_modeles.py` avec Blender. |
| `Assets/Resources/Textures` | Les textures de matière, fabriquées par le menu **PC Architecte > Fabriquer les textures**. |
| `Assets/Editor/Tests` | 80 tests automatiques. Dans Unity : Window > General > Test Runner > EditMode > Run All. |
| `Outils/traductions/anglais.tsv` | Les textes anglais. Après un changement : `python Outils/generer_anglais.py`. `python Outils/extraire_textes.py` liste les textes sans traduction. |
| `Outils/installateur` | L'installateur (un petit programme C# compilé avec le compilateur fourni avec Windows) et son script de désinstallation. |

Pour conserver les anciens codes de partage, ajoute l’identifiant de chaque nouvelle pièce à la fin du tableau `IndexPartage` de `Export.cs`. Garde les positions déjà utilisées. Chaque pièce a sa ligne dans les relevés de `Outils/prix`, avec le même identifiant.

Pour régénérer les modèles, lance Blender depuis la racine du projet avec `blender` accessible dans le terminal. Les 37 modèles révisés en version 4 ont été générés avec le module Python `bpy` 5.3.1.

```bash
blender --factory-startup --disable-autoexec -b --python Outils/generer_modeles.py -- Assets/Resources/Modeles
```

Ajouter des noms de modèles après le dossier (par exemple `setup-souris decor`) ne refait que ceux-là.
