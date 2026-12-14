# PC Architecte 5.1 · Édition Ultime

![Unity](https://img.shields.io/badge/Unity-6.7%20LTS%20(6000.7.0f1)-000000?logo=unity)
![URP](https://img.shields.io/badge/URP-17.7%20%7C%20Direct3D%2011-0EA5E9)
![Catalog](https://img.shields.io/badge/Catalogue%202026-216%20produits%20r%C3%A9els-63F5D0)
![Tests](https://img.shields.io/badge/EditMode%20Tests-160%2F160-22C55E)
![Bilingual](https://img.shields.io/badge/Langues-FR%20%2F%20EN%20(3%20677%20entr%C3%A9es)-A855F7)

Un atelier 3D complet et pédagogique pour **concevoir, assembler, overclocker, scanner en infrarouge et livrer des ordinateurs de 2026** — pour le jeu 4K/esport, la création 3D/vidéo ou l'IA locale — avec **216 références commerciales réelles**, leurs caractéristiques techniques exactes et leurs prix relevés en France.

Intégralement bilingue **français et anglais** (`3 677` traductions vérifiées), en **vrai plein écran exclusif** Direct3D 11, avec **mises à jour automatiques via GitHub Releases** (vérification SHA-256 et redémarrage automatique).  
Voir aussi : [Notes de version](NOTES_DE_VERSION.md) · [Rapport de validation](VALIDATION.md) · [Architecture & Design System V5](docs/DESIGN_V5.md)

---

## Installer et lancer

- **Installateur Windows (sans droits administrateur)** : double-cliquez sur `Build/Installer PC Architecte.exe`. Installe dans `%LOCALAPPDATA%\Programs\PC Architecte` avec raccourcis Bureau et Menu Démarrer, désinstallation propre via *Paramètres > Applications*.
- **Version portable (sans installation)** : double-cliquez sur `Build/PC Architecte/PC Architecte.exe`.
- **Dans l'éditeur Unity** : ouvrez le projet dans **Unity 6.7 LTS (`6000.7.0f1`)**, scène `Assets/Scenes/Atelier.unity`, puis cliquez sur **Play**.

### Compiler depuis les sources

Le dossier `Build/` est exclu de Git. Pour compiler l'exécutable Windows (verrouillé sur **Direct3D 11**) puis l'installateur :

```powershell
# 1. Compiler l'exécutable Windows 64 bits (ou depuis Unity : PC Architecte > Construire pour Windows)
unity build . --target StandaloneWindows64 `
  --execute-method PCArchitecte.EditorOutils.Construction.Windows `
  --output-path "Build/PC Architecte/PC Architecte.exe"

# 2. Fabriquer l'installateur autonome Windows
powershell -ExecutionPolicy Bypass -File Outils/installateur/creer_installateur.ps1

# 3. Lancer la suite complète des 160 tests automatisés
unity test . --mode EditMode --output TestResults.xml
```

---

## Fonctionnalités de l'Édition Ultime 5.0

| Module | Contenu & capacités |
|---|---|
| **Intro cinématique & Compte** | Ouverture studio 3D avec travelling caméra, signature sonore et écran *Appuyer pour entrer* (passable en un clic), suivie à la première ouverture d'un **assistant de création de compte & Passeport d'Architecte** en 3 étapes (langue, thème en direct, ambiance sonore, pseudo, spécialité, emblème, point de départ). |
| **Mises à jour automatiques** | Client intégré connecté aux **GitHub Releases** (`lasme-ephrem/pc-architecte-3d`) : détection non-bloquante en arrière-plan, notes de version, téléchargement avec barre de progression, **contrôle cryptographique SHA-256** et installation automatique avec redémarrage sans perte de sauvegardes (`/maj /pid /relancer`). |
| **Accueil 5.1 & Expérience** | Carrousel 3D interactif de **5 machines d'exposition 2026**, salutation personnalisée selon l'heure, suivi du temps d'atelier, fenêtre **Nouveautés** après mise à jour, **notifications toast globales** (succès, rangs Carrière, mises à jour), renommage/spécialité du Passeport et import direct de codes `PCA1` / `PCA2`. |
| **Guide Masterclass (20 étapes)** | Parcours interactif en **4 phases** sur de **vraies pièces 2026** résolues dynamiquement depuis le catalogue (HYTE Y70, Seasonic ATX 3.1, Gigabyte X870E, Ryzen 7 9800X3D, Arctic Liquid Freezer III Pro, DDR5-6000, SN850X, RTX 5070 Ti) avec cadrage caméra automatique, astuces d'ingénieur, mise en avant dorée dans le catalogue et prise en main de l'infrarouge, du RGB, de l'overclocking, du banc et de l'OS 2.0. |
| **Montage libre & Catalogue 2026** | **216 produits commerciaux réels** (RTX 5090/5080/5070 Ti/5070, RX 9070 XT, RTX PRO Blackwell, Ryzen 9 9950X3D/9800X3D, Core Ultra 200, ATX 3.1/12V-2x6, DDR5-8000 CUDIMM, SSD PCIe 5.0 4–8 To, boîtiers panoramiques/SFF/blancs, OLED 240–480 Hz). Recherche instantanée, filtres par compatibilité/budget/style, tri `Perf/€` et **tiroir Inspecter avec prévisualisation live ΔScore / ΔFPS / ΔWatts / Δ°C avant installation**. |
| **Mode Carrière · Clients** | **16 commandes clients** sur 4 paliers (*Débutant*, *Confirmé*, *Expert*, *Légende*), cahiers des charges réalistes, notation 3 étoiles, bonus d'excellence, XP et **7 rangs d'Architecte**. |
| **Vision Thermique IR 3D (`T`)** | Mode caméra infrarouge FLIR temps réel colorant chaque composant (CPU, GPU, GPU 2, VRM, RAM, SSD, alim, boîtier) avec pastilles °C projetées en 3D et lignes de flux d'air 4 zones. |
| **Studio Esthétique RGB (`G`)** | Contrôle live sur 6 zones LED (6 effets animés dont *Spectre Thermique*), 6 presets d'ambiance et vitre latérale (*Claire*, *Fumée*, *Retirée*). |
| **Laboratoire Overclocking (`O`)** | Loterie du silicium (*Bronze* à *Platine*), réglage fin CPU MHz, Curve Optimizer Undervolt mV, Power Limit GPU, Cœur/VRAM, courbes de ventilation, 4 profils 1 clic et **banc de stress test animé 20 s** avec télémétrie `Painter2D` et détection de throttle / BSOD. |
| **Diagnostic & Benchmarks V5** | 5 onglets : Compatibilité & optimisations 1 clic, **Analyseur de goulot CPU/GPU**, **12 jeux (1080p/1440p/4K + 1 % Low + DLSS 4/FSR 4/XeSS 2) & 4 benchmarks créatifs** (Blender, Vidéo 4K, Compilation, Flux IA), Thermique & Bruit, et **Énergie / TCO 5 ans / CO₂ (FR/UE)**. |
| **Studio IA Locale** | **17 modèles IA 2026** (Llama 4, Qwen 3, DeepSeek-R1 14B–671B, Gemma 3, Mistral, Flux.1, SDXL, Whisper v3, Wan Vidéo), curseur **KV-Cache (4K–128K)**, répartition VRAM empilée, Prefill/TTFT et **calculateur ROI Cloud API vs PC Local**. |
| **Bureau Virtuel OS 2.0** | Après installation de Windows 11, Linux ou Dual-Boot : **4 fonds d'écran studio HD**, barre des tâches, dock et **10 applications interactives** (*Matériel & pilotes*, *Moniteur live*, *Jeux 12 titres*, *IA Locale*, *Affichage Hz/HDR*, *SpeedTest Disques*, *Réseau & Latence*, *Studio Créatif*, *Énergie & Carbone*, *Bureau*). |
| **Galerie 2026 & Conseiller V5** | **10 configurations phares 2026** documentées et chargeables en 1 clic ; conseiller sur **8 profils d'usage** avec génération en trio (*Économe*, *Équilibré*, *Performance Max*) et optimisation 1 clic. |
| **Académie & Comprendre** | Encyclopédie recherchable de **65 termes**, **Examen de Certification d'Architecte** (15 questions, Bronze à Maître), **16 scénarios 3D animés** (Ray Tracing, DLSS/Frame Gen, DirectStorage, Watercooling, Overclocking/VRM…), vue intérieure de 6 composants et quiz dédiés. |
| **Défis, Succès & Mini-jeux** | **30 défis** filtrables (90 étoiles), **46 succès** catégorisés, **Panne mystère** (y compris Dual-GPU), **Reconnais la pièce** et **Trois ans plus tard**. |
| **Mon Setup** | Pièce 3D autour de votre PC avec **102 articles réels** (écran ultralarge, Stream Deck, bras micro XLR, hexagones LED, interface audio…), **5 ambiances lumineuses**, score d'ergonomie sur 100 et mode photo. |
| **Thèmes, Audio & Confort** | **4 thèmes d'interface** en direct (*Atelier Sombre*, *Studio Clair*, *Carbone Néon*, *Blueprint*), **14 palettes sonores & musicales douces procédurales** (thème par défaut *Atelier* refondu en piano feutré & guitare douce + *Aurore Boréale*, *Brise d'Été*, *Nébuleuse Douce*, *Bibliothèque & Bois*), taille du texte jusqu'à 125 %, mode daltonien (formes de flux) et support manette complet. |

---

## Raccourcis clavier & manette

| Clavier / Souris | Manette | Action |
|---|---|---|
| Glisser une fiche du catalogue ou cliquer **Installer** | Croix + `A` | Installer un composant |
| Clic sur une pastille dorée ou verte | `LB` / `RB` | Choisir un emplacement / exécuter un geste |
| Glisser dans le vide, flèches, molette | Stick droit / Gâchettes | Orbiter autour du PC / zoomer |
| `F1` à `F6` | — | Angles caméra rapides (3/4, Face, CPU, GPU, Câbles, Dessus) |
| `T` | — | Basculer la Vision Thermique infrarouge 3D |
| `G` | — | Ouvrir le Studio Esthétique RGB & Vitre |
| `O` | — | Ouvrir le Laboratoire Overclocking & Undervolting |
| `K` / `A` | — | Ouvrir le Mode Carrière / l'Académie Matériel |
| `1` / `2` | Vue | Basculer entre **Monter** et **Comprendre** |
| `E` | `X` | Vue éclatée |
| `L` | — | Ma configuration (liste d'achats & export) |
| `P`, puis `Entrée` | — (puis `A`) | Mode photo et capture PNG |
| `R` (dans Mon setup) | — | Pivoter l'objet sélectionné |
| `Ctrl+Z` / `Ctrl+Y` | — | Annuler / rétablir |
| `Suppr` (au démarrage écran) | — | Entrer dans le BIOS / UEFI |
| `Échap` | Menu | Pause / fermer le panneau actif |

---

## Architecture du dépôt

| Dossier | Rôle |
|---|---|
| `Assets/Scripts/` | Code C# modulaire : catalogue & simulation (`Catalogue*`, `Piece`, `References`, `Configuration`, `Bios`, `Mesures`, `IA`, `Diagnostic`, `Conseiller`, `Export`), gameplay (`Tutoriel`, `Carriere`, `Overclock`, `Presets`, `Defis`, `Succes`, `Glossaire`, `BibliothequeScenarios`, `Quiz`, `Banc`, `PanneMystere`, `MiseANiveau`, `Reconnaissance`), rendu 3D & audio (`VisionThermique`, `StudioEsthetique`, `FluxAir`, `CameraOrbite`, `Ambiance`, `Decor`, `Modeles*`, `Setup`, `PieceSetup`, `Sons`, `Musique`) et UI Toolkit (`Palette`, `Ui`, `Pictos`, `Interface*`, `Vue*`). |
| `Assets/Resources/Modeles/` | **124 modèles 3D** générés avec Blender 5.2 via `Outils/generer_modeles.py`. |
| `Assets/Resources/Visuels/` | **6 visuels studio HD** (4 fonds d'écran OS 2.0, affiche technique encadrée, emblème Architecte). |
| `Assets/Resources/Polices/` | Polices open-source embarquées **Inter** (SIL OFL 1.1) et **Roboto Mono** (Apache 2.0) + `FontAsset` SDF natifs Unity 6.7 ATG (`2048×2048`, générés par `Assets/Editor/GenerateurPolices.cs`). |
| `Assets/Resources/Donnees/` | Table compilée `references.txt` des 216 références (`python Outils/prix/assembler.py`). |
| `Assets/Editor/Tests/` | **157 tests EditMode** automatisés couvrant catalogue, compatibilité, simulations, Guide, Carrière, Overclock, Auto-Updater, shell 5.1, direction musicale 14 palettes, rendu Windows, polices et traductions. |
| `Outils/prix/` | Relevés TSV sources (`releves/*.tsv`) et script d'assemblage Python. |
| `Outils/traductions/` | `anglais.tsv` + `Outils/generer_anglais.py` (3 653 entrées) + `extraire_textes.py`. |
| `Outils/installateur/` | Installateur autonome Windows en C# et désinstalleur sécurisé PowerShell. |
| `docs/` | Spécification visuelle & Design System ([DESIGN_V5.md](docs/DESIGN_V5.md)). |

---

## Sauvegardes & rétrocompatibilité

Toutes les données joueur sont enregistrées localement dans `%USERPROFILE%\AppData\LocalLow\PC Architecte\PC Architecte` (sous-dossier `Editeur` dans l'éditeur Unity) par écriture atomique avec sauvegarde `.bak` automatique. Les sauvegardes V1–V4 ainsi que tous les codes de partage `PCA1-...` et `PCA2-...` restent 100 % compatibles.
