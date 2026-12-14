# PC Architecte 5.1.0 · Rapport de validation (14 décembre 2026)

La version Windows **5.1.0 « Expérience Studio & Mises à jour automatiques »** a été consolidée sur `main` avec Unity `6000.7.0f1` (URP `17.7`, **Direct3D 11**), Unity CLI `1.3.0` et Blender `5.2`.

Le projet regroupe **216 produits commerciaux réels**, **124 modèles 3D**, **102 articles Mon setup**, **6 visuels studio HD**, **117 pictogrammes vectoriels**, un **Guide Masterclass de 20 étapes**, une **introduction cinématique**, un **assistant de création de compte & Passeport d'Architecte**, un **système de mises à jour automatiques GitHub Releases avec vérification SHA-256**, des **notifications toast globales**, **30 défis**, **46 succès**, **16 commandes Carrière**, **10 configurations Galerie 2026**, **16 scénarios animés**, **65 termes d'encyclopédie**, **17 modèles IA locaux**, **4 thèmes UI** et **10 palettes audio**.

## Résultats automatisés

- **Tests EditMode** : **156 / 156 réussis** (`0` échec, `0` ignoré, `28,48 s`) :
  - 80 tests de non-régression (catalogue, règles de compatibilité, 30 défis solubles à 3 étoiles, 16 scénarios, 16 quiz, rétrocompatibilité `PCA1`/`PCA2` et sauvegardes V4).
  - **76 tests V5/5.1** (`Assets/Editor/Tests/TestsVersion5.cs`) couvrant les 216 pièces, les 12 jeux + 4 benchmarks créatifs + goulot + TCO/CO₂ + températures par composant, les 17 modèles IA + KV-Cache + ROI Cloud, les 16 commandes Carrière + 7 rangs, la physique Overclock/Undervolt + crash + courbe stress test, les **10/10 presets 2026**, les **5/5 vitrines d'accueil**, le **Guide Masterclass 20 étapes**, la Panne mystère Dual-GPU, les 46 succès, les 65 termes, l'Examen d'Architecte, la Vision Thermique, le Studio RGB, les 102 articles Setup, les 10 palettes audio, les 4 thèmes, les 6 visuels `Resources/Visuels/`, le verrouillage **Direct3D 11** Windows, les **polices open-source embarquées `Inter` (SIL OFL 1.1) et `Roboto Mono` (Apache 2.0)** sur atlas unique `2048×2048`, ainsi que les **nouveaux tests 5.1** : SemVer + sécurité URL + analyse JSON + SHA-256 de `MiseAJour.cs`, shell Intro/Compte/Nouveautés + traduction EN et mode mise à jour silencieuse `/maj /pid /relancer` de `Installateur.cs`.
- **Localisation bilingue FR / EN** : **3 639 entrées** compilées dans `Assets/Scripts/TextesAnglais.cs` depuis `Outils/traductions/anglais.tsv` (`0` chaîne non traduite sur tout le contenu V5, Guide et 5.1).
- **Exécutable portable & Installateur Windows auto-update (v5.1.0)** :
  - Exécutable Win64 autonome (`Build/PC Architecte/PC Architecte.exe`) : **150 Mo**, Direct3D 11 par défaut, 0 erreur de compilation.
  - Installateur Windows autonome sans droits admin (`Build/Installer PC Architecte.exe`) : **55 Mo**, version `5.1.0`, testé en mode `/essai` (`exit 0`, déploiement complet vérifié).
  - Empreinte SHA-256 (`Build/Installer PC Architecte.exe.sha256`) : `773a41db3400fa6e32eabd52df94a6aa474db1d631ef220011563b1db2645ed0`.

## Vérification visuelle (25 vues Direct3D 11)

- **Campagne automatisée 25 vues V5/5.1** (`CAPTURE_EXIT=0`, `61` lignes de log, `0` erreur, `0` avertissement) :
  - Toutes les vues historiques + V5 + les **3 nouvelles vues 5.1** (`v5-intro`, `v5-compte`, `v5-nouveautes`) et l'accueil enrichi (`v5-titre`) inspectées visuellement.
  - Correctifs appliqués après la 1re passe d'inspection : hauteur mono-ligne `42 px` du champ pseudo dans `VueAccueilCompte` et écrin de verre studio derrière le titre dans `VueIntro` pour un contraste net sur toutes les vitrines.
  - `Player.log` confirme `Direct3D 11.0 [level 11.1]`, `Police atlas debut : 2048×2048, pages=1, multiAtlas=False, glyphes=0` → `fin : pages=1, glyphes=117`.
