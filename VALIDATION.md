# PC Architecte 5.0.0 · Rapport de validation (14 décembre 2026)

La version Windows **5.0.0 « Édition Ultime »** a été consolidée sur `main` avec Unity `6000.7.0f1` (URP `17.7`, **Direct3D 11**), Unity CLI `1.3.0` et Blender `5.2`.

Le projet regroupe **216 produits commerciaux réels**, **124 modèles 3D**, **102 articles Mon setup**, **6 visuels studio HD**, **117 pictogrammes vectoriels**, un **Guide Masterclass de 20 étapes**, **30 défis**, **46 succès**, **16 commandes Carrière**, **10 configurations Galerie 2026**, **16 scénarios animés**, **65 termes d'encyclopédie**, **17 modèles IA locaux**, **4 thèmes UI** et **10 palettes audio**.

## Résultats automatisés

- **Tests EditMode** : **153 / 153 réussis** (`0` échec, `0` ignoré, `31,30 s`) :
  - 80 tests de non-régression (catalogue, règles de compatibilité, 30 défis solubles à 3 étoiles, 16 scénarios, 16 quiz, rétrocompatibilité `PCA1`/`PCA2` et sauvegardes V4).
  - **73 tests V5** (`Assets/Editor/Tests/TestsVersion5.cs`) couvrant les 216 pièces, les 12 jeux + 4 benchmarks créatifs + goulot + TCO/CO₂ + températures par composant, les 17 modèles IA + KV-Cache + ROI Cloud, les 16 commandes Carrière + 7 rangs, la physique Overclock/Undervolt + crash + courbe stress test, les **10/10 presets 2026** (`Pret == true`), les **5/5 vitrines d'accueil** (`Pret == true`), le **Guide Masterclass 20 étapes** (résolution catalogue dynamique, 0 libellé obsolète, traduction EN 100 %), la Panne mystère Dual-GPU, les 46 succès, les 65 termes, l'Examen d'Architecte, la Vision Thermique, le Studio RGB, les 102 articles Setup, les 10 palettes audio, les 4 thèmes, les 6 visuels `Resources/Visuels/`, le verrouillage **Direct3D 11** Windows (`V5_RenduWindows_Direct3D11ActifSansBugD3D12`) et les **polices open-source embarquées `Inter` (SIL OFL 1.1) et `Roboto Mono` (Apache 2.0)** en `FontAsset` `Dynamic` natif Unity 6.7 ATG sur atlas unique `2048×2048` (`V5_PolicesUi_AtlasUniqueSansDebordement`).
- **Localisation bilingue FR / EN** : **3 494 entrées** compilées dans `Assets/Scripts/TextesAnglais.cs` depuis `Outils/traductions/anglais.tsv` (`0` chaîne non traduite sur tout le contenu V5 et le Guide).
- **Exécutable portable & Installateur Windows (v5.0.0)** :
  - Exécutable Win64 autonome (`Build/PC Architecte/PC Architecte.exe`) : **150 Mo**, Direct3D 11 par défaut, 0 erreur de compilation.
  - Installateur Windows autonome sans droits admin (`Build/Installer PC Architecte.exe`) : **55 Mo**, version `5.0.0`.
  - Empreinte SHA-256 de l'installateur : `0B6B8547BB8193D2F30C0089FE616298D74CD782AC6D6212C334550CA5EB427C`.

## Vérification visuelle réelle & correctifs validés

- **Campagne automatisée 22 vues V5 + lancement réel sur écran maximisé (`2578×1398`)** :
  - Toutes les vues V5 (`v5-titre`, `v5-guide`, `v5-montage`, `v5-thermique`, `v5-rgb`, `v5-overclock`, `v5-carriere`, `v5-galerie`, `v5-academie`, `v5-diagnostic`, `v5-ia`, `v5-systeme`, `v5-setup`, 4 thèmes, etc.) inspectées visuellement : typographie `Inter` nette sans aucune lettre manquante, mise en avant dorée catalogue du Guide, barre caméra/IR/RGB visible.
  - `Player.log` confirme `Direct3D 11.0 [level 11.1]`, `pages=1, multiAtlas=False` (`2048×2048`) et **zéro exception / zéro avertissement**.
- **Principaux correctifs QA intégrés sur `main`** :
  1. **Stabilité texte & rendu Windows (`Construction.cs`, `ProjectSettings.asset`, `GenerateurPolices.cs`, `Ui.cs`, `VueBios.cs`)** : verrouillage de `StandaloneWindows64` sur Direct3D 11 (contournant le bug moteur Unity `6000.7.0f1` D3D12 qui corrompait l'atlas SDF au redimensionnement / maximisation) et embarquement de deux `FontAsset` `Dynamic` natifs Unity 6.7 ATG (`Inter-SDF.asset` + `RobotoMono-SDF.asset` avec `.ttf` source embarqués sur atlas unique `2048×2048`, éliminant toute dépendance police système et tout risque de glyphe manquant).
  2. **Refonte totale du Guide (`Tutoriel.cs`, `VueMontage.cs`, `InterfaceAtelier.cs`)** : remplacement complet de l'ancien guide V2/V3 (qui citait encore « Tour moyenne aérée ») par 20 étapes V5 sur de vrais produits 2026 résolus dynamiquement depuis le catalogue.
  3. **Alignement transversal & hygiène** : intégration de l'overclocking et du throttling dans `Banc.cs`, support Dual-GPU dans `PanneMystere.cs`, mise à jour de `VueExport.cs` / `Export.cs`, suppression du code mort (`Flottement.cs`), ajout de `.gitattributes`, `.editorconfig` et `docs/DESIGN_V5.md`.
