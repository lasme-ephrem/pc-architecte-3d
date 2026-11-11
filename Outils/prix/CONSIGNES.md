# Relevé de références et de prix réels — consignes communes

## But
Un simulateur éducatif de montage de PC (jeu Unity, en français) utilise aujourd'hui des pièces génériques
(« Tour moyenne aérée », « Alimentation 750 W Gold ») avec des prix approximatifs. On veut les remplacer par de
**vrais produits vendus en France en novembre 2026**, avec leur **référence exacte** et leur **prix réel constaté**.
Le marché a beaucoup monté en 2026 (mémoire, SSD, cartes graphiques) : ne te fie à aucun prix de mémoire, relève-le.

## Ce que tu dois produire
Un seul fichier TSV (tabulations, UTF-8, sans guillemets), au chemin indiqué dans ta mission.
Première ligne = en-tête exact :

```
id	marque	produit	reference	prix	date	marchand	url	fiabilite	specs
```

Une ligne par pièce :
- `id` : l'identifiant donné dans ta mission (pièce existante) ou un nouvel identifiant en minuscules-avec-tirets (pièce nouvelle).
- `marque` : fabricant (ASUS, Corsair, Samsung…).
- `produit` : nom commercial exact et complet, comme sur la fiche d'un marchand, sans la marque au début
  (ex. « Prime GeForce RTX 5070 Ti 16GB GDDR7 OC Edition »). 80 caractères au plus.
- `reference` : référence fabricant (part number, ex. `PVV532G640C32K`, `CMK32GX5M2B6000Z30`) ; vide si introuvable. Jamais inventée.
- `prix` : prix TTC en euros, nombre avec point décimal, sans symbole (ex. `1499.99`).
- `date` : date du relevé du prix, AAAA-MM-JJ (date affichée par la source si elle en donne une, sinon la date du jour : 2026-11-11).
- `marchand` : site où le prix a été vu (LDLC, Materiel.net, TopAchat, Amazon.fr, Cdiscount, comparateur-gamer.fr, idealo.fr, site du fabricant…).
- `url` : adresse de la page où le prix a été vu.
- `fiabilite` : `releve` (prix lu sur une page de marchand ou de comparateur, datée de septembre à novembre 2026),
  `ancien` (prix lu, mais daté d'avant septembre 2026) ou `estime` (aucun prix trouvé : estimation à partir de produits voisins — à éviter).
- `specs` : caractéristiques réelles du produit, sous la forme `cle=valeur; cle=valeur` (clés imposées dans ta mission, valeurs sans tabulation ni point-virgule).

## Règles
- Choisis des produits **réels, courants et encore en vente en France** ; privilégie les modèles populaires au prix « normal » de leur gamme,
  pas le plus exotique. Chaque produit doit correspondre au rôle de la pièce dans le jeu (décrit dans ta mission).
- Sources de prix à privilégier : comparateur-gamer.fr (donne la date de mise à jour), idealo.fr, ldlc.com, materiel.net, topachat.com, amazon.fr.
  Les caractéristiques techniques viennent de la fiche du fabricant ou d'un marchand.
- Si une page est bloquée, essaie une autre source ; ne reste pas coincé plus de 3 ou 4 tentatives sur une pièce : note-la `estime` et avance.
- N'invente rien : pas de référence, pas de prix, pas de caractéristique imaginés. Une case vide vaut mieux qu'une case fausse.
- Outils : WebSearch (mode « standard ») et WebFetch uniquement. N'utilise pas de navigateur. Ne modifie aucun fichier du projet :
  tu n'écris que ton fichier TSV. Aucune information personnelle dans les requêtes.
- Écris le fichier **au fur et à mesure** (réécris-le en entier toutes les 8 à 10 pièces) pour ne rien perdre.
- À la fin, réponds en 10 lignes au plus : nombre de lignes, combien de `releve` / `ancien` / `estime`, les pièces introuvables,
  et tout constat utile (ex. « la DDR5 a triplé »).
