# PC Architecte 5.1.1 · Rapport de validation (14 décembre 2026)

La version Windows **5.1.1 « Direction Musicale Douce & Auto-Update »** a été consolidée sur `main` avec Unity `6000.7.0f1` (URP `17.7`, **Direct3D 11**), Unity CLI `1.3.0` et Blender `5.2`.

Le projet regroupe **216 produits commerciaux réels**, **124 modèles 3D**, **102 articles Mon setup**, **6 visuels studio HD**, **117 pictogrammes vectoriels**, un **Guide Masterclass de 20 étapes**, une **introduction cinématique**, un **assistant de création de compte & Passeport d'Architecte**, un **système de mises à jour automatiques GitHub Releases avec vérification SHA-256**, des **notifications toast globales**, **30 défis**, **46 succès**, **16 commandes Carrière**, **10 configurations Galerie 2026**, **16 scénarios animés**, **65 termes d'encyclopédie**, **17 modèles IA locaux**, **4 thèmes UI** et **14 palettes audio douces**.

## Résultats automatisés

- **Tests EditMode** : **157 / 157 réussis** (`0` échec, `0` ignoré, `75,62 s`) :
  - 80 tests de non-régression (catalogue, règles de compatibilité, 30 défis solubles à 3 étoiles, 16 scénarios, 16 quiz, bouclage stéréo sans couture des 14 musiques, rétrocompatibilité `PCA1`/`PCA2` et sauvegardes V4).
  - **77 tests V5/5.1** (`Assets/Editor/Tests/TestsVersion5.cs`) incluant `V5_DirectionMusicaleDouce_DefautEtQuatreNouvellesAmbiances` (durée `>= 50 s`, raccord gauche/droite `< 0,03`, 0 saturation sur le nouveau thème *Atelier* et les 4 nouvelles pistes *Aurore Boréale*, *Brise d'Été*, *Nébuleuse Douce*, *Bibliothèque & Bois*).
- **Localisation bilingue FR / EN** : **3 653 entrées** compilées dans `Assets/Scripts/TextesAnglais.cs` depuis `Outils/traductions/anglais.tsv` (`0` chaîne non traduite).
- **Exécutable portable & Installateur Windows auto-update (v5.1.1)** :
  - Exécutable Win64 autonome (`Build/PC Architecte/PC Architecte.exe`) : **150 Mo**, Direct3D 11 par défaut, 0 erreur de compilation.
  - Installateur Windows autonome sans droits admin (`Build/Installer PC Architecte.exe`) : **55 Mo**, version `5.1.1`.
  - Empreinte SHA-256 (`Build/Installer PC Architecte.exe.sha256`) : `3b25a9da1499858a0a12da513b294db3d3ee7462bc11f09099970fe4ad85b470`.

## Vérification visuelle (25 vues Direct3D 11)

- **Campagne automatisée 25 vues V5/5.1** (`CAPTURE_EXIT=0`, `61` lignes de log, `0` erreur, `0` avertissement) :
  - Toutes les vues historiques + V5 + les **3 nouvelles vues 5.1** (`v5-intro`, `v5-compte`, `v5-nouveautes`) et l'accueil enrichi (`v5-titre`) inspectées visuellement.
  - Correctifs appliqués après la 1re passe d'inspection : hauteur mono-ligne `42 px` du champ pseudo dans `VueAccueilCompte` et écrin de verre studio derrière le titre dans `VueIntro` pour un contraste net sur toutes les vitrines.
  - `Player.log` confirme `Direct3D 11.0 [level 11.1]`, `Police atlas debut : 2048×2048, pages=1, multiAtlas=False, glyphes=0` → `fin : pages=1, glyphes=117`.
