# Notes de version

## 5.1.2 · Correctifs Montage 3D, Vue Câbles, Plein Écran Exclusif & Windows 11 (14 décembre 2026)

Passe complète de fiabilité sur les interactions 3D de montage, l'affichage plein écran et l'installateur Windows :

- **Vue arrière « Câbles » (`F5`) & Rangement des câbles corrigés (`Decor.cs`, `CameraOrbite.cs`, `ModelesFinitions.cs`)** :
  - Séparation automatique du mur arrière de l'atelier (`MurArriere`) : lorsque la caméra passe derrière le PC (`z > 3,4`), le mur s'efface sans masquer l'établi ni le boîtier — **plus aucun écran noir**.
  - Ajout d'un **éclairage studio arrière dédié** (plateau arrière + panneau I/O) qui s'intensifie automatiquement en vue arrière.
  - Ajout d'une véritable géométrie 3D (goulottes, sangles velcro et passe-câbles) pour le geste **Ranger les câbles derrière le plateau**.
- **Tous les gestes verts 3D & étiquettes vertes cliquables partout (`Atelier.cs`, `ModelesFinitions.cs`, `InterfaceAtelier.cs`, `Pointeur.cs`, `Tutoriel.cs`)** :
  - Ajout systématique de `MeshCollider` + zones sphériques généreuses sur **les 13 gestes verts 3D** (dont la **pâte thermique**, les **7 câbles** et les **vis SSD/GPU** dont les colliders étaient absents ou décalés de 60 à 140 cm).
  - Passage au `Physics.RaycastAll` avec priorité absolue sur `CibleFinition` pour qu'aucun montant de boîtier, radiateur ou GPU ne bloque le clic.
  - Étiquettes vertes 2D nommées explicitement (*Pâte thermique*, *Levier socket*, *Clips RAM*, *Vis SSD*, *Vis GPU*, *Câble 24 br.*, *Câble CPU*, *Câble GPU*…), contraintes dans la zone 3D libre sans chevauchement, masquées si derrière la caméra et stabilisées sous le curseur au survol.
- **Glisser-déposer (« Glisser ») dans les zones vertes corrigé (`InterfaceAtelier.cs`, `Atelier.cs`, `VueMontage.cs`)** :
  - Relâcher une pièce sur la vue 3D **ou directement sur l'étiquette flottante / zone verte** (`Relâche ici : …`) installe désormais la pièce immédiatement (l'étiquette de zone n'annule plus le dépôt).
  - Plan de suivi du fantôme orienté face caméra (fonctionne sous tous les angles), verrouillage de l'orbite caméra pendant le glisser et arrêt de propagation propre sur le `ScrollView` du catalogue.
- **Vrai plein écran exclusif (`ProjectSettings.asset`, `Reglages.cs`, `VueReglages.cs`)** : passage de `FullScreenWindow` (fenêtré sans bordure) à **`FullScreenMode.ExclusiveFullScreen`** natif appliqué dès le démarrage et au basculement dans les Réglages.
- **Suppression définitive de l'Assistant Compatibilité des programmes Windows (`Outils/installateur/installateur.manifest`, `creer_installateur.ps1`, `Installateur.cs`)** : embarquement d'un manifeste Windows 10/11 officiel (`supportedOS {8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}`, `asInvoker`, `PerMonitorV2`) et des métadonnées `AssemblyInfo` dans `Installer PC Architecte.exe`, plus lancement détaché `UseShellExecute = true`.
- **Qualité** : **160 / 160 tests EditMode**, **3 677 entrées FR/EN**, **27 captures visuelles Direct3D 11** (`v5-cables-arriere.png` et `v5-gestes.png` inspectées, `0` erreur).

## 5.1.1 · Direction Musicale Douce & 14 Ambiances (14 décembre 2026)

Refonte complète de la direction artistique sonore pour une atmosphère douce, chaleureuse et reposante dès l'ouverture :

- **Nouvelle musique par défaut « Atelier » (`Musique.cs`, `Sons.cs`)** : l'ancien thème marimba/claquements est entièrement remplacé par une composition sereine en **Fa majeur (68 BPM, boucle sans couture de 56,5 s)** mêlant **piano feutré, arpèges de guitare douce, nappes velours, Rhodes chaleureux et cloches cristallines en écho**, accompagnée d'une voix d'effets Rhodes douce et d'un clic studio feutré.
- **4 nouvelles ambiances originales calmes (14 palettes au total)** :
  - **Aurore Boréale** : piano nordique feutré, violoncelle doux et éclats de verre, sans batterie (`60 s`).
  - **Brise d'Été** : guitare acoustique arpégée, Rhodes chaleureux, flûte boisée et tambour cadre feutré (`52 s`).
  - **Nébuleuse Douce** : nappes spatiales velours et harpe céleste en apesanteur stéréo, sans percussions (`68,6 s`).
  - **Bibliothèque & Bois** : piano jazz feutré, contrebasse ronde, balais doux et vibraphone soyeux (`53,3 s`).
- **Interface & Qualité** : sélecteur d'onboarding mis à jour sur les nouvelles ambiances douces, badges *Par défaut* et *Nouveau* dans *Réglages > Son*, **157 / 157 tests EditMode** (contrôle des 14 boucles stéréo sans couture ni saturation) et **3 653 entrées FR/EN**.

## 5.1.0 · Expérience Studio & Mises à jour automatiques (14 décembre 2026)

Une mise à jour dédiée à l'expérience autour du jeu, à l'accueil des joueurs et à la pérennité de l'application desktop :

- **Introduction cinématique d'atelier (`VueIntro.cs`, `CameraOrbite.cs`, `Sons.cs`)** : ouverture progressive sur le PC vitrine 3D avec travelling caméra lent, signature sonore procédurale (`IntroSignature`), écrin translucide à contraste garanti et invite pulsante *« Appuyer sur une touche ou cliquer pour entrer »* (toujours passable dès 0,35 s, désactivable ou rejouable depuis *Réglages > Système & MàJ*).
- **Création de compte à la première ouverture (`VueAccueilCompte.cs`, `Sauvegardes.cs`)** : assistant interactif en 3 étapes pour les nouveaux joueurs (*1. Langue, Thème UI live & Ambiance sonore* → *2. Passeport d'Architecte* avec pseudo, spécialité, 16 emblèmes, 6 couleurs et aperçu temps réel → *3. Choix du point de départ* : Guide Masterclass 20 étapes, Menu Principal ou PC Vitrine). Les joueurs existants conservent intacte toute leur progression sans interruption.
- **Mises à jour automatiques intégrées (`MiseAJour.cs`, `VueMiseAJour.cs`, `Installateur.cs`)** :
  - Vérification silencieuse non-bloquante sur **GitHub Releases** (`lasme-ephrem/pc-architecte-3d`) au lancement (fonctionnement 100 % hors ligne sans erreur).
  - Bannière discrète sur l'accueil, notification toast cliquable, fenêtre dédiée avec notes de version, barre de progression temps réel et **contrôle cryptographique SHA-256** avant lancement.
  - Installateur Windows enrichi (`/maj /pid /relancer`) qui attend la fermeture propre du jeu, met à jour les fichiers sans toucher aux sauvegardes, et **relance automatiquement la nouvelle version**.
- **Expérience autour du jeu (`NotificationsToast.cs`, `VueNouveautes.cs`, `InterfaceMenus.cs`)** :
  - **Notifications toast globales** animées en haut à droite pour les succès débloqués, les passages de rang Carrière, la création de compte et les nouvelles versions.
  - **Écran « Nouveautés »** affiché une seule fois après une mise à jour (et consultable à tout moment).
  - **Accueil personnalisé** (salutation *Bonjour/Bonsoir*, spécialité, temps passé à l'atelier) et **Passeport d'Architecte enrichi** (renommage inline, choix de spécialité, date d'arrivée, temps cumulé et nombre de sessions).
  - Nouvel onglet **Système & MàJ** dans le menu Réglages.
- **Qualité** : **156 / 156 tests EditMode**, **3 639 entrées FR/EN**, **25 captures visuelles Direct3D 11** inspectées (`0` erreur, `0` avertissement).

## 5.0.0 · Édition Ultime (14 décembre 2026)

La plus grande mise à jour de PC Architecte : refonte visuelle complète, catalogue 2026 massif, Guide Masterclass repensé de fond en comble, simulation matérielle approfondie, Mode Carrière, Laboratoire Overclocking, Vision Thermique 3D, Studio RGB et Bureau Virtuel OS 2.0.

### Guide Masterclass 20 étapes & Contenu aligné V5
- **Refonte totale du Guide (`Tutoriel.cs`)** : passe à **20 étapes structurées en 4 phases** (*Châssis & Énergie*, *Cœur Silicium*, *Graphique & Finitions*, *Maîtrise V5 & OS 2.0*) entièrement basées sur de **vrais produits 2026** résolus dynamiquement depuis le catalogue (`HYTE Y70 Pitch Black`, `Seasonic Focus GX-1000 ATX 3.1`, `Gigabyte X870E AORUS ELITE WIFI7`, `AMD Ryzen 7 9800X3D`, `Arctic Liquid Freezer III Pro 360 Black`, `Corsair Vengeance DDR5 32 Go`, `WD_BLACK SN850X 2 To`, `MSI GeForce RTX 5070 Ti`) — plus aucune référence générique obsolète.
- **Assistance interactive & pédagogie** : mise en avant dorée (« Conseillé par le Guide ») en haut du catalogue, bouton d'accès rapide « Trouver la pièce », encart *Astuce d'ingénieur* sur chaque étape, cadrage caméra automatique, navigation Retour/Passer/Réduire, barre caméra/IR/RGB accessible pendant le guide et nouveau succès **« Premiers pas d'Architecte »** (46 succès au total).
- **Alignement transversal V5** : le Banc d'essai annonce les profils OC/Undervolt au POST, détecte le thermal throttling et les crashs WHEA d'overclocking instable et affiche l'équilibre CPU/GPU dans son verdict ; la Panne mystère gère désormais le câble de seconde carte graphique (Dual-GPU) ; la fiche exportée inclut l'équilibre CPU/GPU et l'état OC.

### Catalogue matériel 2026 & Simulation approfondie
- **216 produits commerciaux réels** (+66 nouvelles références relevées en décembre 2026) : boîtiers panoramiques double vitre (HYTE Y70, Lian Li O11 Vision White), SFF compacts (Lian Li A3-mATX, ASUS AP201 White), éditions blanches intégrales, alimentations ATX 3.1 / 12V-2x6 (Corsair Shift, Seasonic Focus/Prime), cartes mères blanches AM5/LGA1851, DDR5-8000 CUDIMM, SSD PCIe 5.0 4–8 To, RTX 5090/5080 Flagship OC, gammes blanches RTX 5070–5080 / RX 9070 XT, RTX PRO 4000 Blackwell, écrans OLED 240–480 Hz et Mini-LED. Compatibilité totale avec tous les anciens codes `PCA1` et `PCA2`.
- **12 benchmarks jeux détaillés** (1080p, 1440p, 4K + **1 % Low** + upscaling DLSS 4 / FSR 4 / XeSS 2) et **4 benchmarks créatifs** chronométrés (Blender 3D, Montage 4K, Compilation Unreal, Flux IA).
- **Analyseur de goulot d'étranglement** (équilibre CPU/GPU %, RAM, PCIe, throttling thermique, courbe de rendement alimentation), **TCO 5 ans & empreinte carbone (FR / UE)**, carte des températures par composant et **aperçu ΔFPS / ΔW / Δ°C avant installation**.
- **Studio IA Locale élargi à 17 modèles 2026** (Llama 4 Scout/Maverick, Qwen 3, DeepSeek-R1 14B/70B/671B, Gemma 3, Mistral, Flux.1, SDXL, Whisper v3, Wan Video), calcul **KV-Cache (4K à 128K)**, vitesse Prefill/TTFT et **calculateur ROI Cloud API vs PC Local**.
- **Diagnostic V5 & Conseiller V5** : vérifications ATX 3.1, double canal, flux d'air, harmonie esthétique, optimisations 1 clic, 8 profils d'usage et génération de **3 gammes** (Économe, Équilibré, Performance Max).

### Nouveaux modes de jeu & pédagogie
- **Mode Carrière · Atelier Clients** : **16 commandes clients** sur 4 paliers avec cahier des charges strict, évaluation sur 3 étoiles, bonus d'excellence, XP et **7 rangs d'architecte**.
- **Laboratoire Overclocking & Undervolting** : loterie du silicium, réglages CPU/GPU/VRAM/Curve Optimizer/ventilation, 4 profils 1 clic et **banc de stress test 20 secondes** en temps réel avec graphique télémétrique.
- **Galerie 2026** : **10 configurations d'exposition** 100 % compatibles et documentées, chargeables ou comparables en 1 clic.
- **Académie Matériel & Certification** : encyclopédie recherchable de **65 termes** sur 8 catégories et **Examen d'Architecte** en 15 questions progressives avec diplôme (Bronze à Maître).
- **Contenu enrichi** : **30 défis** (+12 défis V5 filtrés par catégorie), **46 succès** (+21 succès V5), **16 scénarios animés** (+5 : Ray Tracing/Path Tracing, DLSS/Frame Gen, DirectStorage, Watercooling, Overclocking/VRM).

### Rendu 3D, Design System, Bureau OS 2.0 & Audio
- **Vision Thermique Infrarouge 3D (`T`)** : rendu FLIR en temps réel sur toutes les pièces installées avec pastilles de température projetées en 3D.
- **Studio Esthétique RGB & Vitre (`G`)** : 6 effets lumineux en temps réel sur 6 zones LED, 6 presets d'ambiance et contrôle de la vitre latérale (Claire / Fumée / Retirée).
- **24 modèles 3D Blender 5.2 nouveaux ou retravaillés** (124 au total) : tours panoramiques et SFF, GPU flagship, double tour pro, AIO à écran LCD, nouveaux accessoires de bureau, éclairage bi-zone corrigé sans zone d'ombre ni reflet parasite en bas du boîtier, 7 angles de caméra rapides (`F1`–`F6`) et flux d'air 4 zones.
- **Design System V5** : **4 thèmes d'interface** commutables en direct (Atelier Sombre, Studio Clair, Carbone Néon, Blueprint Ingénieur), 117 pictogrammes vectoriels, graphiques `Painter2D` temps réel et **6 visuels studio haute définition** (4 fonds d'écran OS, affiche encadrée d'atelier, emblème d'architecte).
- **Bureau Virtuel OS 2.0** : 4 fonds d'écran sélectionnables, barre des tâches, dock et **10 applications interactives** (ajout de Réseau & Latence, Studio Créatif, Énergie & Carbone et Personnalisation).
- **Mon setup élargi** : **102 articles 3D** (+33) et **5 ambiances lumineuses** (Jour Studio, Matin Nordique, Soir Chaleureux, Cyber Néon, Cinéma Sombre).
- **Audio** : **10 palettes procédurales** (ajout de *Studio Synth* et *Pluie Nocturne*) + 6 nouveaux effets sonores (Thermique, Overclock, Fanfare Carrière, RGB).

### Qualité, Stabilité Windows & Localisation
- **Rendu Windows verrouillé sur Direct3D 11** (`Construction.cs` + `ProjectSettings.asset`) + **polices open-source embarquées `Inter` (SIL OFL 1.1) et `Roboto Mono` (Apache 2.0)** en `FontAsset` `Dynamic` natifs Unity 6.7 ATG sur atlas unique `2048×2048` (`GenerateurPolices.cs`) : élimine définitivement toute corruption ou disparition de glyphes SDF lors du redimensionnement ou de la maximisation sous Windows.
- **Hygiène du dépôt** : suppression du code mort (`Flottement.cs`), ajout de `.gitattributes` et `.editorconfig`, documentation consolidée dans `README.md`, `VALIDATION.md` et `docs/DESIGN_V5.md`.
- **100 % bilingue français / anglais** (**3 494 entrées** traduites, validé automatiquement sans reste français).
- **153 tests EditMode automatisés** (tous réussis) + campagne visuelle 22 vues Direct3D 11 (`0` erreur, `0` avertissement) et vérification sur écran maximisé (`2578×1398`).

## 4.0.0 (12 décembre 2026)

- Le jeu passe à Unity 6.7 LTS avec le rendu URP 17.7. L’accueil présente deux machines en 3D. Le catalogue permet de rechercher un modèle, une marque ou une référence.
- Les 37 modèles retravaillés ont des pales courbes, des grilles, des ouïes et de nouveaux détails de finition. Les couleurs des boîtiers suivent mieux les références du catalogue.
- Dans le **Labo**, compare les réglages de la tour simulée et consulte le matériel détecté localement. Le coût annuel tient compte de la durée quotidienne de charge. Le profil BIOS s’applique en mode libre lorsque la tour virtuelle est éteinte.
- Trois nouveaux défis portent le total à 18. Essaie « Canicule à 32 °C », « Sans changer une pièce » et « Chaque image compte ».
- **Mon setup** prête un établi au départ et permet d’équiper une pièce vide avec six articles au prix affiché. Chaque article peut être changé ou retiré.
- La seconde carte graphique nécessite son câble, compte dans les achats et réinitialise les pilotes. Les scénarios, le banc et la vue IA partagent le même calcul de mémoire. La panne mystère vérifie les modèles de pièces utilisés.
- Le partage PCA2 conserve les réglages BIOS, le budget exact, le système et les pilotes. Les anciens codes PCA1 restent lisibles.
- Les écritures de sauvegarde conservent la version précédente. L’installateur vérifie le dossier avant la mise à jour et la désinstallation s’appuie sur la liste des fichiers livrés.

## 3.2.0 (12 novembre 2026)

### Des ambiances calmes à la place d'Arcade et Néon
- Les palettes **Arcade** et **Néon** sont retirées. **Atelier** et **Détente** restent telles quelles.
- Six nouvelles palettes, toutes dans l'esprit de Détente, avec chacune sa musique, son clic et l'instrument de ses effets :
  - **Lo-fi** : piano feutré, batterie douce et basse ronde, pour se concentrer ;
  - **Café** : guitare nylon, contrebasse et flûte, façon bossa-nova ;
  - **Nuage** : nappes qui flottent et cloches de verre, sans batterie ;
  - **Jardin zen** : kalimba, flûte douce et carillon à vent ;
  - **Lagon** : steel-drum, ukulélé et percussions légères ;
  - **Veillée** : harpe et cordes en valse lente.
- Les nouvelles musiques résonnent dans une salle (un écho doux, plus ample pour Nuage et Veillée). Elles durent de 32 secondes à une minute et bouclent sans couture.
- Dans le menu, onglet **Son**, les palettes sont des cartes sur deux colonnes, chacune avec ce qu'on y entend. Un clic choisit une palette et la fait entendre tout de suite.
- Le choix fait en 3.1 est repris : Atelier reste Atelier, Détente reste Détente ; qui avait Arcade ou Néon passe à Détente.

### Pour les développeurs
- La palette est gardée par son nom (`ambianceSons`) et non plus par un numéro : ajouter ou retirer une palette ne décale plus le choix des joueurs.
- 68 tests automatiques.

## 3.1.0 (12 novembre 2026)

### Des sons plus gais, au choix
- Quatre palettes de sons, à choisir dans le menu, onglet **Son** : **Atelier** (marimba, basse qui rebondit, claquements de doigts), **Arcade** (bips et mélodies de console), **Détente** (piano électrique sur un rythme tranquille), **Néon** (synthétiseurs des années 80). Chacune change ensemble la musique, le clic et l'instrument des effets.
- Quatre nouvelles musiques, rythmées et en majeur, à la place de la nappe lente d'avant. On passe d'une palette à l'autre en fondu enchaîné.
- Nouveaux clics : un par palette, dont la hauteur change un peu d'un clic à l'autre. Les onglets, les fermetures de fenêtre et les ajouts ont leur propre son.
- Les gestes du montage s'entendent : la vis qui tourne, le clip qui se ferme, la prise qui s'enfonce, la seringue de pâte, le levier du socket. Saisir et lâcher une pièce, ouvrir une fenêtre, prendre une photo ont aussi leur son.

### Un pointeur qui dit ce qu'on peut faire
- Le pointeur de la souris est dessiné aux couleurs du jeu : flèche partout, doigt sur ce qui se clique, **main ouverte** sur ce qui s'attrape, **main fermée** tant qu'on tient quelque chose, deux flèches en rond quand on tourne la vue, barre dans un champ de texte.
- Il s'agrandit sur les écrans très haute définition.

### Des poignées pour saisir
- Chaque fiche du catalogue porte une poignée **Glisser** : on l'attrape (ou toute la fiche) pour emporter la pièce vers le PC.
- Mon setup : un anneau lumineux entoure l'objet sous le pointeur, et une pastille à quatre flèches flotte au-dessus de l'objet choisi ; on l'attrape pour le déplacer sans avoir à viser un petit objet. Les petits objets (souris, manette) se saisissent plus facilement.

### Souris refaite
- La souris en 3D a une vraie coque bombée, deux boutons séparés par une rainure, une molette et deux boutons sous le pouce, dans Mon setup comme sur l'établi de l'atelier.

### Pour les développeurs
- L'éditeur Unity garde ses sauvegardes dans un sous-dossier `Editeur` : les essais ne touchent plus à la partie du joueur.
- `generer_modeles.py` peut ne refaire que quelques modèles (leurs noms après le dossier).
- 67 tests automatiques.

## 3.0.0 (11 novembre 2026)

La version « comme en vrai » : de vrais produits à leurs vrais prix, une interface refaite, et trois nouveaux lieux (la liste d'achats, l'écran du PC, la pièce où il vit).

### De vrais produits, de vrais prix
- Les 150 pièces du catalogue sont des produits réels, avec leur marque, leur nom commercial et leur référence exacte.
- Les prix ont été relevés en France le 11 novembre 2026 sur des sites de marchands et des comparateurs (LDLC, Amazon.fr, comparateur-gamer.fr, IKEA...). Chaque fiche dit d'où vient son prix et à quelle date.
- « Voir les prix en ligne » ouvre une recherche du produit dans le navigateur, depuis la fiche d'une pièce ou depuis la liste d'achats.
- Mettre les prix à jour soi-même : menu, onglet **Prix**. Le jeu lit le fichier `Documents/PC Architecte/prix.tsv`, qu'on modifie avec un tableur ou le Bloc-notes.
- Les cotes qui comptent (longueur des cartes graphiques, hauteur des refroidisseurs, places dans les boîtiers) sont celles des vrais produits.

### Ma configuration : la liste d'achats
- Bouton **Ma configuration** en haut de l'atelier (ou touche L) : toutes les pièces du montage dans une seule fenêtre, avec image, nom exact, référence, prix, marchand et date.
- Total, reste du budget, consommation et alimentation conseillée.
- Copier la liste, l'enregistrer en texte ou en tableau (.csv), fiche en image, code de partage.
- La licence Windows et les articles du setup s'ajoutent à la liste quand on les a choisis.

### Des gestes qui se voient
- Pâte thermique : la seringue dépose une noisette, visible sur le processeur ; elle s'étale quand on pose le refroidisseur.
- Tournevis pour les vis, levier du socket qui se rabat, clips de mémoire qui se ferment, prises qui s'enfoncent, câbles qui se rangent.
- Chaque pièce arrive à sa manière : elle glisse, descend, s'enfiche ou bascule en place.

### Watercooling et ventilateurs refaits
- Tuyaux souples et arrondis, pompe ronde, radiateur à ailettes ; le modèle haut de gamme a un petit écran sur la pompe.
- Ventilateurs à cadre arrondi, câbles en courbes souples.

### Interface refaite
- Nouveau style dans tout le jeu : bandeau en haut, panneaux nets, boutons à pictogrammes, animations douces.
- Près de 90 pictogrammes dessinés pour le jeu : un par famille de pièces, par outil, par réglage.
- Étapes du montage : une ligne par famille avec son pictogramme, la pièce choisie et une coche ; les gestes à faire sont surlignés en vert.
- Catalogue : une fiche par produit avec son image en 3D, ses caractéristiques essentielles, tri « Conseillé / Prix / Performance », filtres « Compatibles » et « Dans mon budget ».
- Écran titre en tuiles, menu de pause, défis et écran de fin refaits.
- Profils : chaque joueur choisit un emblème (12 au choix) et une couleur.

### Plus loin dans l'IA
- **Vue IA** : choisis la taille du modèle, sa précision et l'usage (discuter, ajuster, entraîner). Le jeu montre où le modèle se range (mémoire vidéo de chaque carte, mémoire vive), sa vitesse en jetons par seconde, la consommation et le coût par mois. Une réponse s'écrit à la vitesse calculée.
- **Deux cartes graphiques** : nouvel emplacement « Seconde carte graphique », avec son câble et ses règles (carte mère à deux ports reliés au processeur, tour assez haute, alimentation suffisante). Les mémoires vidéo s'additionnent.
- Sept pièces pour l'IA : deux cartes mères à deux ports, RTX 3090 d'occasion, Intel Arc Pro B60, Radeon AI PRO R9700, RTX PRO 5000 et RTX PRO 6000.
- Comparaison avec d'autres machines : Mac mini et Mac Studio, DGX Spark, Framework Desktop, mini-PC à mémoire unifiée, station à quatre cartes d'occasion.
- Encadré sur le NPU, et trois défis IA : « Deux cartes, un modèle », « Un géant pour 3 500 € », « L'IA qui chuchote ».

### L'écran du PC
- Une fois le PC allumé, **Voir l'écran** fait passer devant son moniteur.
- Premier démarrage : la carte mère liste le matériel, puis annonce qu'aucun système n'est installé. Suppr ouvre le BIOS.
- Installation en trois temps : choix du système (Windows 11, Linux, ou les deux en double démarrage), découpage du disque, copie des fichiers.
- Un bureau avec six applications qui lisent le PC monté : Matériel (et installation des pilotes), Moniteur (températures, bruit, watts), Jeux (une scène animée au nombre d'images par seconde du montage), Assistant IA, Affichage (30, 60 Hz et la fréquence de l'écran côte à côte), Disques.

### Mon setup
- Une pièce en 3D autour du PC monté : bureau, chaise, écran, et 69 articles réels à leurs prix (claviers, souris, tapis, casques, micros, webcams, enceintes, manettes, bras d'écran, éclairage, accessoires, décoration).
- Les objets du plateau se déplacent à la souris et se tournent (touche R).
- Trois ambiances (Jour, Soir, Néon), couleurs du mur et du sol.
- Posture notée sur 100, avec des conseils : hauteur de l'assise, du plateau et de l'écran, distance des yeux, soutien du dos, éclairage.
- Photo de la pièce, total du setup, articles ajoutés à la liste d'achats.

### En plus
- Guide : 16 étapes, dont une nouvelle pour installer le système ; textes accordés à la nouvelle interface.
- 15 défis (3 nouveaux), recalés sur les prix réels ; 25 succès (7 nouveaux).
- Conseiller de budget recalé sur les prix réels (pièces neuves seulement).
- Anglais : tous les nouveaux textes sont traduits ; les nombres à virgule et les unités (Go, To) suivent la langue du jeu.
- 65 tests automatiques (15 nouveaux).

### Corrections
- Le montage en cours pouvait être perdu si on quittait le jeu juste après l'avoir lancé, sans rien modifier.
- La pâte thermique était dessinée à l'intérieur du capot du processeur : on ne la voyait pas.
- Les étiquettes de la vue 3D ne passent plus par-dessus les panneaux.

### À savoir
- Les prix de fin 2026 sont hauts, surtout la mémoire et les cartes graphiques : un montage pensé avec les anciens prix du jeu coûte plus cher ici, comme en magasin.
- Deux prix sont des estimations (RTX 4090, introuvable neuve, et RTX 3090 d'occasion) et quelques-uns sont un « dernier prix connu » : la fiche le dit à chaque fois.
- Les noms et les couleurs des produits sont ceux des fiches des marchands français, même quand le jeu est en anglais.

## 2.0.0 (11 novembre 2026)

### Nouveautés
- Catalogue élargi : 145 pièces au lieu de 83 (62 de plus dans toutes les familles : boîtiers, alimentations, cartes mères, processeurs, refroidissements, mémoire, SSD, cartes graphiques, disques, ventilateurs, cartes réseau, écrans). Les anciens codes de partage restent valables.
- Panne mystère : un geste est défait en secret, il faut allumer le PC, observer le symptôme et trouver la cause.
- BIOS : profil mémoire (EXPO/XMP), courbe des ventilateurs, disque de démarrage, mode économie du processeur, avec leur effet sur les mesures et au démarrage.
- Comparer deux montages côte à côte.
- Conseiller de budget : propose le montage le plus apte pour un budget et un usage, et explique chaque choix.
- Vue éclatée avec le nom de chaque pièce.
- Rangement des câbles derrière le plateau (geste facultatif, meilleure aération).
- Trois nouveaux scénarios dans Comprendre : diffuser sa partie en direct, copier un gros dossier, compiler un programme, avec leurs quiz.
- Trois ans plus tard : faire vieillir son PC avec une cagnotte annuelle.
- Manette (croix, A/B, sticks, gâchettes, LB/RB, Y, X, Vue, Menu) et nouveaux raccourcis clavier.
- Mode photo.
- Profils de joueur, avec leurs chiffres sur l'écran titre.
- Installateur Windows (sans droits d'administrateur) et désinstallation propre.

### En plus
- Annuler / rétablir (Ctrl+Z, Ctrl+Y, ou les boutons de la barre d'outils).
- Reconnais la pièce : un jeu en dix manches.
- Six nouveaux succès (18 au total).
- Barre d'outils sous la vue 3D pour tout atteindre en un clic.

### Corrections
- Les noms longs des pièces ne se coupent plus en plein mot dans le catalogue.
- Les listes à puces sur plusieurs lignes ne se chevauchent plus.

## 1.4.0 (11 novembre 2026)

- Écran titre refait : un volet sombre à gauche avec le logo, le nom du jeu et des entrées de menu qui disent chacune ce qu'elles font ; l'atelier reste visible à droite. Numéro de version en bas.
- Menu de pause refait : cinq onglets à gauche (Partie, Son, Image, Confort, Clavier), un réglage par rangée avec son explication, touches du clavier dessinées.
- Défis : barre de progression des étoiles sous le titre.
- Champs de saisie accordés au nouveau style.

## 1.3.0 (11 novembre 2026)

- Sons refaits, doux et modernes : notes de cloche feutrées pour choisir, poser, retirer et réussir ; erreur grave et ronde au lieu d'un signal carré ; bips arrondis.
- Clic feutré sur tous les boutons de l'interface, à la souris comme au clavier.
- Musique d'ambiance plus chaude : nappe de quatre accords, basse douce et quelques notes de cloche éparses (boucle de 40 secondes).
- Atelier : panneau perforé clair dans son cadre, outils refaits et accrochés à leurs crochets (tournevis, pince à becs longs, clé mixte, tournevis de précision, bracelet antistatique), multimètre, bacs à visserie, affiche encadrée, multiprise murale, lisse de bois, tiroirs sous l'établi, mur plus clair.

## 1.2.0 (11 novembre 2026)

- Gestes à faire : la sphère verte est remplacée par la forme de ce qui sera posé (câble, vis, levier, pâte), en vert transparent à sa place, avec une étiquette « Brancher », « Visser »... Un clic sur l'une ou l'autre fait le geste.
- Interface redessinée : panneaux en verre sombre bordés d'un trait clair, cartes et boutons plus doux, survols animés.
- Polices : Bahnschrift pour les titres, Segoe UI pour le texte (polices de Windows, lues sur la machine).
- Icône du jeu : un boîtier vitré avec sa carte mère et ses trois ventilateurs. Elle sert aussi de logo sur l'écran titre.
- Réalisme : les LED et bandeaux éclairent vraiment, l'écran allumé affiche un bureau, poussière dans la lumière de la lampe, léger grain de pellicule.

## 1.1.0 (11 novembre 2026)

Passe « réalisme » : le jeu garde ses règles, l'image change.

- Matières : aluminium brossé, peinture et plastique à grain, circuit imprimé avec ses pistes, établi en bois, mur crépi.
- Pièces plus détaillées : pales de ventilateur courbes, grille et étiquette de l'alimentation, condensateurs, puces, vis et sérigraphie de la carte mère, contacts dorés et caloducs de la carte graphique, étiquettes des disques.
- Lumière : reflets de l'atelier sur le métal et le verre, ombres de contact plus marquées dans les recoins.
- Vitre latérale en verre fumé : elle se referme toute seule quand le PC est complet, fixé et branché, et s'efface en mode Comprendre.
- Câbles à gaine tressée, en courbes souples, avec leur prise.
- Gestes animés : la vis tourne et s'enfonce, le levier se rabat, les clips se referment, la pâte se dépose, le câble se déroule.
- Léger flou d'arrière-plan (qualité « Belle » seulement).
- Atelier : carton de pièce, sachet antistatique.
- Correction : dans la liste des étapes, les gestes écrits sur deux lignes ne se chevauchent plus.
- Contrôle : `"PC Architecte.exe" -capture image.png` monte un PC de démonstration, écrit une image de l'écran et quitte, sans toucher aux sauvegardes.

## 1.0.1 (11 novembre 2026)

- Les cubes flottants des emplacements libres sont remplacés par des étiquettes au nom de la pièce attendue.
- L'emplacement choisi montre la silhouette transparente de la pièce, à sa vraie place et à sa vraie taille.

## 1.0.0 (11 novembre 2026)

Première version complète.

### Monter
- Glisser-déposer des pièces dans le boîtier, avec refus expliqué quand une pièce ne rentre pas.
- Finitions à faire à la main : levier du socket, pâte thermique, clips de mémoire, vis, six câbles.
- Catalogue de 83 pièces : boîtiers, alimentations, cartes mères, processeurs, refroidisseurs, mémoire, SSD, cartes graphiques, disques, ventilateurs, cartes réseau, écrans.
- Filtres, tri, comparaison de deux pièces, budget.

### Vérifier
- Diagnostic en quatre onglets : compatibilité, performances, chaleur et bruit, électricité, avec une note sur 100.
- Mesures : aération, températures, bruit, consommation à la prise, coût par an, images par seconde dans trois jeux, vitesse de quatre tailles de modèles d'IA.
- Banc d'essai : démarrage du PC, pannes à diagnostiquer, test de charge.

### Comprendre
- 8 scénarios animés qui suivent les données entre les pièces, adaptés au montage en cours.
- Vue de l'intérieur de 6 pièces.
- Glossaire de 36 mots et quiz de 24 questions.

### Jouer
- Guide de 15 étapes pour le premier montage.
- 12 défis notés sur 3 étoiles, 12 succès.
- Écran titre, pause, sauvegarde automatique, montages enregistrés.

### Confort
- Français et anglais.
- Taille du texte, qualité d'image, plein écran, volumes, couleur de l'éclairage du boîtier, formes en plus des couleurs.
- Musique et sons fabriqués par le jeu, ventilateurs qui tournent, flux d'air visible.

### Partager
- Fiche du montage en texte ou en image, code de partage à coller sur l'écran titre.

### Qualité
- 40 tests automatiques sur les règles de compatibilité, les calculs, les défis, l'export et la traduction.

### Limites connues
- Les prix et les performances sont des ordres de grandeur.
- Les formes vertes des gestes restants apparaissent sur la fiche en image.
- Clavier et souris seulement, pas de manette.
