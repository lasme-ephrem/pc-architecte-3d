# PC Architecte 5.0.0 · Contrôle de validation du 12 décembre 2026

La version Windows 5.0.0 « Édition Ultime » a été construite sur la branche isolée `feat/v5-ultimate` avec Unity `6000.7.0f1`, URP `17.7`, Unity CLI `1.3.0` et Blender `5.2`. Le catalogue regroupe **216 produits commerciaux réels** (+66 en V5), **124 modèles 3D** (+24 nouveaux/retravaillés), **102 articles Mon setup**, **6 visuels studio haute définition**, **117 pictogrammes vectoriels**, **30 défis**, **45 succès**, **16 commandes Carrière**, **10 configurations Galerie 2026**, **16 scénarios animés**, **65 termes d'encyclopédie**, **17 modèles IA locaux**, **4 thèmes UI** et **10 palettes audio**.

## Résultats automatisés

- **Tests EditMode** : **149 / 149 réussis** (`0` échec, `0` ignoré, `28,28 s`) — incluant les 80 tests de non-régression mis à jour pour les nouveaux volumes (30 défis solubles à 3 étoiles, 16 scénarios, 16 quiz) et **69 nouveaux tests V5** (`Assets/Editor/Tests/TestsVersion5.cs`) couvrant les 216 pièces et `Export.IndexPartage` (`PCA1` + `PCA2`), les 12 jeux + 4 benchmarks créatifs + goulot + TCO/CO₂ + températures par composant, les 17 modèles IA + KV-Cache + ROI Cloud, les 16 commandes Carrière + 7 rangs, la physique Overclock/Undervolt + crash + courbe stress test, les **10/10 presets 2026** (`Pret == true`), les **5/5 vitrines d'accueil** (`Pret == true`), les 45 succès, les 65 termes, l'Examen d'Architecte, la Vision Thermique, le Studio RGB, les 102 articles Setup, les 10 palettes audio, les 4 thèmes, les 6 visuels `Resources/Visuels/`, l'**atlas police unique 2048×2048 `DynamicOS` (`atlasTextureCount == 1`, `isMultiAtlasTexturesEnabled == false`)**, la rétrocompatibilité des sauvegardes V4 et la traduction anglaise complète.
- **Localisation bilingue FR/EN** : **3 397 entrées** générées dans `Assets/Scripts/TextesAnglais.cs` depuis `Outils/traductions/anglais.tsv` (`0` chaîne `Tr.T(...)` française non traduite ; tests automatiques FR/EN 100 % verts).
- **Exécutable portable & Installateur Windows** :
  - Build Win64 autonome (`Build/PC Architecte/PC Architecte.exe`) : **151 Mo**, **195 fichiers livrés** (hors symboles de débogage), 0 erreur de compilation.
  - Installateur Windows autonome sans droits admin (`Build/Installer PC Architecte.exe`) : **55 Mo**, version `5.0.0`.
  - Empreinte SHA-256 : `5DBB3DEAE48271586B6F5C648DD39E9A2A52C2B8CD000A6C351482DDAF48FCD1`.
- **Parcours visuel Direct3D 12 (fenêtré en direct + sans fenêtre, 63 captures)** :
  - **21 vues en français fenêtré en direct** à `1 920 × 1 080` sous Direct3D 12 (lancement identique à l'utilisateur final) + **21 vues FR sans fenêtre** (Direct3D 12) + **21 vues EN à 125 % de texte** à `1 280 × 960` (Direct3D 12 et Direct3D 11).
  - **Atlas police vérifié en exécution** : `2048×2048, pages=1, multiAtlas=False, glyphes=154` du lancement jusqu'à la fin des 21 vues sur les trois parcours, `0` avertissement `FontAsset is invalid`.
  - **Zéro exception et zéro erreur** dans les journaux joueurs (`player-d3d12win.log`, `player-fr.log`, `player-en125.log`) ; le mode capture suspend strictement l'écriture de sauvegarde.

## Défauts détectés et corrigés pendant la QA

1. **Vitrine d'accueil IA Dual-GPU (`Atelier.cs`)** : corrigée vers `cm-x870e-creator` (double port x8/x8), `alim-1300-titanium` ATX 3.1, `gpu-pro-5000` + `gpu-pro-4000` (72 Go VRAM) et `refroid-aio420` -> les 5/5 vitrines démarrent sans erreur.
2. **Double rendu du Laboratoire Overclocking (`VueOverclock.cs` + `InterfaceAtelier.cs`)** : garde de réentrance + nettoyage de conteneur -> fenêtre unique parfaitement alignée.
3. **En-tête compressé sur Académie & Défis/Succès (`VueAcademie.cs`, `InterfaceMenus.cs`)** : ajout de `flexShrink = 0` et `minHeight = 0` sur les zones de défilement -> zéro chevauchement même en texte 125 % à 1280×960.
4. **Reflet lumineux excessif en bas des boîtiers panoramiques (`ModelesPieces.cs`, `StudioEsthetique.cs`, `Decor.cs`, `Ambiance.cs`)** : lampe basse déplacée derrière la vitre (`z = -0.32`) et intensités/seuil Bloom ajustés -> bas du boîtier clair et lisible sans halo blanc.
5. **Détails d'interface & bilingue (`InterfaceAtelier.cs`, `VueDiagnostic.cs`, `VueIA.cs`, `VueCarriere.cs`)** : pastille dédiée pour la ligne d'aide au-dessus du Diagnostic, suppression du doublon d'harmonie esthétique, unités `GB` et styles (`White` / `Compact`) entièrement traduits en anglais.
6. **Texte invisible sous Direct3D 12 fenêtré (`Ui.cs`)** : l'ajout des symboles V5 à 90 px avait fait déborder l'atlas `1024×1024` sur une 2e page dynamique (faisant disparaître la page 0 sous D3D12). Corrigé vers un **atlas unique `2048×2048` 64 px SDFAA en mode `DynamicOS`** (`isMultiAtlasTexturesEnabled = false`, 154 glyphes préchargés < 18 % d'occupation, test de non-régression EditMode + contrôle runtime `pages=1` au début et à la fin de la visite) -> texte 100 % net et visible sur Direct3D 12 fenêtré, batchmode FR et EN 125 %.

## Lecture visuelle (comparaison V4 → V5)

Notes d'appréciation sur 5 d'après l'inspection directe des 42 captures V5 (référence V4 : `VALIDATION.md` 4.0.0).

| Critère | V4 | V5 | Indice visible sur les captures V5 |
| --- | ---: | ---: | --- |
| Palette & Thèmes | 4 | 5 | Verre sombre à liseré supérieur fin, menthe studio, violet IA, ambre prix, 4 thèmes live et zéro surcharge visuelle. |
| Cohérence du style | 4 | 5 | Accueil 5 vitrines, affiche encadrée d'atelier, emblème Architecte, Bureau OS 2.0 (fond Obsidian studio) et 117 pictogrammes unifiés. |
| Éclairage 3D | 4 | 5 | Éclairage bi-zone interne propre : alimentation, câbles tressés et ventilateurs inférieurs nets sans zone noire ni reflet parasite sur la vitre. |
| Silhouette & Pièces 3D | 4 | 5 | Boîtiers panoramiques sans montant, vitrine glacier blanche avec AIO à écran LCD `34°`, GPU flagship, Vision Thermique IR avec pastilles °C. |
| Hiérarchie & Lisibilité | 4 | 5 | En-têtes, onglets, barres 12 jeux, courbes `Painter2D` et cartes lisibles à `1920×1080` FR comme à `1280×960` EN 125 % sans troncature gênante. |
| Richesse & Retour d'action | 4 | 5 | Aperçu ΔFPS/ΔW, optimisations 1 clic, banc OC 20 s, Carrière 16 clients, Studio IA 17 modèles + ROI, OS 2.0 à 10 applications. |

## Intégrité du dépôt source

- Dépôt original `C:\Users\lasme\Desktop\projects\pc-architecte-3d` vérifié strictement intact (`ORIG_UNTOUCHED` par rapport à l'instantané initial).
- Toutes les modifications V5 résident exclusivement dans le worktree isolé `C:\Users\lasme\Desktop\projects\pc-architecte-3d-ultimate` sur la branche `feat/v5-ultimate`.
