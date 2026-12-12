# PC Architecte 4.0.0 · Contrôle du 12 décembre 2026

La version Windows a été construite avec Unity 6000.7.0f1, URP 17.7 et Unity CLI 1.3.0. Le catalogue regroupe 150 produits. Les 37 formes retravaillées ont été exportées avec le module Blender `bpy` 5.3.1.

## Résultats

- Les [80 tests EditMode](Build/controle-installation-v4/tests.xml) ont réussi. Aucun test ignoré. Ils couvrent notamment la récupération de sauvegarde, les codes PCA1 et PCA2, la seconde carte graphique, le calcul du budget et les solutions aux défis.
- L’exécutable portable a parcouru 15 vues en français sous Direct3D 12 à 1 920 × 1 080. Le jeu installé a parcouru les mêmes vues en anglais sous Direct3D 11 à 1 280 × 960 avec le texte à 125 %. Le parcours simule une panne de câble, répare le montage, vérifie le démarrage et attend les résultats du banc. Les deux journaux ne signalent aucune exception.
- Le contrôle a détecté un défaut de police sous Direct3D 12. Après correction, les titres, chiffres et boutons apparaissent sur les captures des deux parcours. Le mode de capture suspend les écritures de sauvegarde.
- Dans un dossier de test, l’installation puis la mise à jour ont restitué les 204 fichiers attendus. La désinstallation a conservé le fichier personnel témoin. Cet essai local exclut les raccourcis et l’enregistrement Windows du produit.
- Empreinte SHA-256 de l’installateur livré  `e4739724af713c97c8f1ab7ae079a0b878e1e6980beeb53d055fe1694b7240f6`.

## Lecture visuelle

Notes d’appréciation sur 5 à partir des captures du jeu. Les fichiers du dossier `Build` sont locaux et exclus de Git. La référence de départ est [l’ancien atelier](Build/Apercus/Avant.png).

| Critère | Avant | Après | Indice visible |
| --- | ---: | ---: | --- |
| Palette | 3 | 4 | Dans [l’atelier](Build/Apercus/Atelier.png), le vert menthe identifie les actions et l’ambre le prix. |
| Cohérence du style | 3 | 4 | [Accueil](Build/Apercus/Accueil.png) et atelier reprennent la tour sur l’établi et les mêmes teintes. |
| Éclairage | 3 | 4 | Les contours lumineux des ventilateurs détachent la tour du décor. Le bas du boîtier reste sombre. |
| Silhouette et pièces | 3 | 4 | Les tubes du refroidisseur, les grilles et les pales sont lisibles sur la vue de trois quarts. Plusieurs produits partagent encore la même géométrie. |
| Hiérarchie de l’interface | 2 | 4 | Le premier montage ressort sur l’accueil. Recherche et vignettes facilitent le choix. Des noms longs sont abrégés dans la [vue à 125 %](Build/Apercus/Atelier-EN-125.png). |
| Retour sur les actions | 3 | 4 | Le [guide](Build/Apercus/Guide.png) matérialise le dépôt. Le [banc](Build/Apercus/Test.png) distingue un montage contrôlé d’un démarrage testé. |

## Portée

Le [laboratoire](Build/Apercus/Laboratoire.png) affiche le matériel détecté sur le PC hôte. Les performances, la chaleur, le bruit, les coûts et les débits IA de la tour assemblée sont des estimations pédagogiques. Les prix du catalogue sont datés du 11 novembre 2026. Les essais sur cette machine ne garantissent ni un débit d’images donné sur un autre PC ni le bon affichage de toutes les combinaisons d’écran, langue et taille de texte.
