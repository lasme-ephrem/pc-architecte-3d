# PC Architecte 5.0 · Édition Ultime

Un atelier 3D de nouvelle génération pour concevoir, monter, overclocker, scanner en infrarouge et livrer des ordinateurs de 2026 — pour le jeu 4K/esport, la création ou l'IA locale — avec **216 références commerciales réelles** et leurs prix datés.
Le jeu est intégralement bilingue **français et anglais** (3 397 entrées). Consulte les [notes de version](NOTES_DE_VERSION.md) et le [rapport de validation](VALIDATION.md).

## Installer et lancer le jeu

- **Avec l'installateur** : double-clique sur `Build/Installer PC Architecte.exe`. Le jeu s'installe pour ton compte Windows seulement (sans droits d'administrateur), dans `%LOCALAPPDATA%\Programs\PC Architecte`, avec un raccourci sur le bureau et dans le menu Démarrer. Désinstallation propre depuis Paramètres > Applications > Applications installées.
- **Sans installer (version portable)** : double-clique sur `Build/PC Architecte/PC Architecte.exe`.
- Le dossier `Build` est exclu de git. Pour reconstruire le jeu dans Unity 6.7 LTS (`6000.7.0f1`) : menu **PC Architecte > Construire pour Windows** (ou `unity build . --target StandaloneWindows64 --execute-method PCArchitecte.EditorOutils.Construction.Windows --output-path "Build/PC Architecte/PC Architecte.exe"`), puis fabrique l'installateur :

```bash
powershell -ExecutionPolicy Bypass -File Outils/installateur/creer_installateur.ps1
```

- Pour jouer dans l'éditeur : ouvre `Assets/Scenes/Atelier.unity` et appuie sur Lecture.

## Ce qu'on peut faire en version 5.0

| Partie | À quoi elle sert |
|---|---|
| Accueil 5.0 | Carrousel 3D de **5 machines d'exposition 2026** (Gaming 4K Panoramique, Station IA Dual-GPU 72 Go, Vitrine Glacier Blanche, Studio Silencieux, Compact SFF), rang d'architecte XP, tuiles rapides et import de codes `PCA1`/`PCA2`. |
| Guide | 16 étapes guidées pour monter un premier PC pièce par pièce jusqu'à l'installation du système. |
| Montage libre | **216 produits réels 2026** (RTX 5090/5080/5070 Ti/5070, RX 9070 XT, RTX PRO Blackwell, Ryzen 9 9950X3D/9800X3D, Core Ultra 200, ATX 3.1/12V-2x6, DDR5-8000 CUDIMM, NVMe PCIe 5.0 4–8 To, boîtiers panoramiques/SFF/blancs, OLED 240–480 Hz). Gestes animés + bouton « Tout finaliser » en mode libre. |
| Catalogue intelligent | Recherche instantanée, filtres par compatibilité, budget et profil esthétique (Blanc, Compact, Silencieux, Panoramique), tri par rapport qualité/prix, fiche détaillée avec architecture/gravure/atouts et **aperçu en direct ΔFPS / ΔW / Δ°C avant installation**. |
| Mode Carrière (Clients) | **16 commandes clients** sur 4 paliers (Débutant, Confirmé, Expert, Légende), cahier des charges dynamique, notation sur 3 étoiles avec bonus d'excellence, XP et **7 rangs d'architecte** (d'Apprenti Monteur à Légende PC Architecte). |
| Vision Thermique 3D (T) | Mode caméra infrarouge FLIR en temps réel colorant chaque pièce selon sa température exacte (CPU, GPU, GPU 2, VRM, RAM, SSD, alim, boîtier) avec pastilles flottantes °C et légende thermique. |
| Studio Esthétique RGB (G) | Contrôle en direct sur 6 zones LED (6 effets : Fixe, Respiration, Arc-en-ciel, Thermique, Impulsion, Éteint), 6 presets d'ambiance et vitre latérale (Claire, Fumée, Retirée). |
| Laboratoire Overclocking (O) | Loterie du silicium (Bronze à Platine), réglage fin CPU MHz, Curve Optimizer Undervolt mV, Power Limit GPU, fréquences Cœur/VRAM, courbes de ventilation, 4 profils 1 clic et **banc de stress test animé 20 secondes** avec télémétrie live et détection de throttle / écran bleu. |
| Galerie 2026 (Presets) | **10 configurations de référence 2026** commentées pièce par pièce, chargeables en 1 clic ou comparables à ton montage. |
| Diagnostic & Mesures V5 | 5 onglets : Compatibilité & Optimisations 1 clic (ATX 3.1, double canal, harmonie esthétique), **Analyseur de goulot CPU/GPU**, **12 jeux (1080p/1440p/4K + 1 % Low + DLSS 4/FSR 4/XeSS 2) & 4 benchmarks créatifs** (Blender, Vidéo 4K, Compilation, Flux IA), Thermique & Bruit, et **Énergie / TCO 5 ans / CO₂ (FR/UE)**. |
| Studio IA Locale | **17 modèles IA 2026** (Llama 4, Qwen 3, DeepSeek-R1, Gemma 3, Mistral, Flux.1, SDXL, Whisper v3, Wan Video), curseur de contexte KV-Cache (4K à 128K), jauge empilée VRAM (Poids + KV-Cache + Surcharge + RAM), Prefill / TTFT, streaming en direct et **calculateur ROI Cloud API vs PC Local**. |
| Laboratoire d'ingénierie | Simule températures ambiantes (18–32 °C), durée de charge, définitions, upscaling et profils BIOS sans modifier ton PC, avec lecture locale du PC hôte. |
| Bureau Virtuel OS 2.0 | Allume ton PC et ouvre un vrai bureau virtuel avec **4 fonds d'écran studio haute définition**, barre des tâches, dock et **10 applications interactives** (Matériel & pilotes, Moniteur live, Jeux 12 titres, Assistant IA local, Test d'affichage HDR/Hz, SpeedTest Disques, Réseau & Latence, Studio Créatif, Énergie & Carbone, Personnalisation). |
| Académie Matériel | Encyclopédie technique recherchable de **65 notions** sur 8 catégories + **Examen de Certification d'Architecte** en 15 questions progressives (Bronze, Argent, Or, Maître). |
| Comprendre | **16 scénarios animés en 3D** (dont Ray Tracing/Path Tracing, DLSS/Frame Gen, DirectStorage, Watercooling et Overclocking/VRM), intérieur de 6 pièces et quiz dédié par scénario. |
| Défis & Succès | **30 défis** filtrables par catégorie (90 étoiles) et **45 succès** catégorisés. |
| Mon setup | Pièce 3D autour du PC avec **102 articles réels** (dont écran ultralarge, Stream Deck, bras micro XLR, hexagones LED, interface audio), **5 ambiances lumineuses**, ergonomie notée sur 100 et mode photo. |
| Conseiller de budget V5 | **8 profils d'usage**, génération de **3 gammes** (Économe -15 %, Équilibré, Performance Max) et optimisation 1 clic de ton montage actuel. |
| Réglages & Thèmes | **4 thèmes d'interface** en direct (Atelier Sombre, Studio Clair, Carbone Néon, Blueprint Ingénieur), **10 palettes audio procédurales** (ajout de Studio Synth et Pluie Nocturne), français/anglais, taille du texte jusqu'à 125 %, accessibilité. |

## Commandes

| Clavier et souris | Manette | Effet |
|---|---|---|
| Glisser une fiche du catalogue vers le boîtier ou cliquer « Installer » | Croix + A | Poser une pièce |
| Clic sur une étiquette dorée ou verte | LB / RB | Choisir un emplacement / faire le geste |
| Glisser dans le vide, flèches, molette | Stick droit / Gâchettes | Tourner autour du PC / zoomer |
| `F1` à `F6` | — | Angles de caméra rapides (3/4, Face, CPU/RAM, GPU, Câbles, Dessus) |
| `T` | — | Basculer la Vision Thermique infrarouge 3D |
| `G` | — | Ouvrir le Studio Esthétique RGB & Vitre |
| `O` | — | Ouvrir le Laboratoire Overclocking & Undervolting |
| `1` / `2` | Vue | Passer de Monter à Comprendre |
| `Ctrl+Z` / `Ctrl+Y` | — | Annuler / rétablir |
| `E` | X | Vue éclatée |
| `L` | — | Ma configuration (liste d'achats) |
| `P`, puis `Entrée` | — (puis A) | Mode photo, puis enregistrer l'image |
| `R` (dans Mon setup) | — | Tourner l'objet sélectionné |
| `Suppr` (au démarrage écran) | — | Entrer dans le BIOS |
| `Échap` | Menu | Pause / fermer un mode |

## Sauvegarde et compatibilité

Les sauvegardes sont stockées dans `%USERPROFILE%\AppData\LocalLow\PC Architecte\PC Architecte` (sous-dossier `Editeur` dans Unity) avec écriture atomique et copie `.bak` automatique. Les sauvegardes V1–V4 et tous les codes de partage historiques `PCA1-...` et `PCA2-...` restent 100 % compatibles.

## Pour modifier le jeu

| Dossier | Contenu |
|---|---|
| `Assets/Scripts` | Code C# modulaire (simulation `Catalogue*`, `Mesures`, `IA`, `Diagnostic`, `Conseiller`, `Bios`; gameplay `Carriere`, `Overclock`, `Presets`, `Defis`, `Succes`, `Glossaire`, `BibliothequeScenarios`, `Quiz`; 3D/audio `VisionThermique`, `StudioEsthetique`, `FluxAir`, `CameraOrbite`, `Ambiance`, `Setup`, `Sons`, `Musique`; UI Toolkit `Palette`, `Ui`, `Pictos`, `Interface*`, `Vue*`). |
| `Assets/Resources/Modeles` | **124 modèles 3D** générés avec Blender 5.2 via `Outils/generer_modeles.py`. |
| `Assets/Resources/Visuels` | **6 visuels haute définition** (4 fonds d'écran OS 2.0, affiche encadrée d'atelier, emblème d'architecte). |
| `Outils/prix` | Relevés TSV des 216 produits (`python Outils/prix/assembler.py` génère `Assets/Resources/Donnees`). |
| `Outils/traductions` | `anglais.tsv` -> `python Outils/generer_anglais.py` (3 397 traductions) ; `python Outils/extraire_textes.py` vérifie la couverture. |
| `Assets/Editor/Tests` | **149 tests EditMode** automatisés (`unity test . --mode EditMode`). |
| `Outils/installateur` | Installateur Windows autonome C# (sans droits admin) et désinstalleur propre. |
