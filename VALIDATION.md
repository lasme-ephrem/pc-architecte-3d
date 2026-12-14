# PC Architecte 5.1.2 · Rapport de validation (14 décembre 2026)

La version Windows **5.1.2 « Montage 3D, Vue Câbles, Plein Écran Exclusif & Windows 11 »** a été consolidée sur `main` avec Unity `6000.7.0f1` (URP `17.7`, **Direct3D 11**, **ExclusiveFullScreen**), Unity CLI `1.3.0` et Blender `5.2`.

Le projet regroupe **216 produits commerciaux réels**, **124 modèles 3D**, **102 articles Mon setup**, **6 visuels studio HD**, **117 pictogrammes vectoriels**, un **Guide Masterclass de 20 étapes**, une **introduction cinématique**, un **assistant de création de compte & Passeport d'Architecte**, un **système de mises à jour automatiques GitHub Releases avec vérification SHA-256**, des **notifications toast globales**, **30 défis**, **46 succès**, **16 commandes Carrière**, **10 configurations Galerie 2026**, **16 scénarios animés**, **65 termes d'encyclopédie**, **17 modèles IA locaux**, **4 thèmes UI** et **14 palettes audio douces**.

## Résultats automatisés

- **Tests EditMode** : **160 / 160 réussis** (`0` échec, `0` ignoré) :
  - 80 tests de non-régression (catalogue, règles de compatibilité, 30 défis solubles à 3 étoiles, 16 scénarios, 16 quiz, bouclage stéréo sans couture des 14 musiques, rétrocompatibilité `PCA1`/`PCA2` et sauvegardes V4).
  - **80 tests V5/5.1.2** (`Assets/Editor/Tests/TestsVersion5.cs`) incluant :
    - `V5_DecorArriere_SepareMurEtMasqueEnVueCables` (séparation `MurArriere`, masquage automatique derrière le PC en vue `ArriereCables`, conservation de l'établi).
    - `V5_Finitions_ReperesPrecisLibellesCourtsEtVisuelRangerCables` (exactitude `PositionRepere` pâte thermique & vis GPU, géométrie 3D `RangerCables`, 13 `LibelleCourt` traduits en anglais).
    - `V5_PleinEcranExclusif_ActifDansProjetEtReglages` (`FullScreenMode.ExclusiveFullScreen` dans `ProjectSettings.asset` et `Reglages.cs`).
    - `V5_Installateur_SupporteModeMiseAJourSilencieuse` (support `/maj /pid /relancer`, génération `.sha256`, manifeste Windows 10/11 `{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}` et `asInvoker`).
- **Localisation bilingue FR / EN** : **3 677 entrées** compilées dans `Assets/Scripts/TextesAnglais.cs` depuis `Outils/traductions/anglais.tsv` (`0` chaîne non traduite).
- **Exécutable portable & Installateur Windows auto-update (v5.1.2)** :
  - Exécutable Win64 autonome (`Build/PC Architecte/PC Architecte.exe`) : **150 Mo**, Direct3D 11 + Plein écran exclusif natif, 0 erreur de compilation.
  - Installateur Windows autonome sans droits admin (`Build/Installer PC Architecte.exe`) : **55 Mo**, version `5.1.2.0`, manifeste Windows 10/11 + `PerMonitorV2` intégré (vérifié dans le binaire PE, test `/essai` réussi `EXIT=0`).
  - Empreinte SHA-256 (`Build/Installer PC Architecte.exe.sha256`) : `f186b748453e9b5cef73a42fc3eb1bfbbc28e62e78ecbf7b0df5b7461c1429ed`.

## Vérification visuelle (27 vues Direct3D 11)

- **Campagne automatisée 27 vues V5/5.1.2** (`CAP_EXIT=0`, `0` erreur, `0` avertissement) :
  - **Nouvelle vue `v5-cables-arriere.png`** : vue arrière `F5` lumineuse et dégagée sur le plateau arrière, les goulottes, les sangles velcro et le panneau I/O (mur arrière masqué, zéro occlusion noire).
  - **Nouvelle vue `v5-gestes.png`** : tous les gestes verts 3D (*Pâte thermique*, *Levier socket*, *Clips RAM*, *Vis SSD*, *Vis GPU*, *Câble 24 br.*, *Câble CPU*, *Câble GPU*, *Câble ventilos*) + étiquette de zone libre clairement lisibles, sans chevauchement ni masquage par les panneaux HUD.
  - **Vue `v5.png` et `v5-nouveautes.png`** : mur arrière intact en vue de face, modal Nouveautés 5.1.2 nette.
  - `Player.log` confirme `Direct3D 11.0 [level 11.1]`, `Police atlas debut : 2048×2048, pages=1, multiAtlas=False, glyphes=0` → `fin : pages=1, glyphes=117`.
