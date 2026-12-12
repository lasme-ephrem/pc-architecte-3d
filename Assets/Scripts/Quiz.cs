using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum DifficulteQuestion { Facile, Intermediaire, Expert }

    public enum GradeExamen { NonCertifie, Bronze, Argent, Or, Maitre }

    public class Question
    {
        public string texte;
        public string[] reponses;
        public int bonne;
        public string explication;
        public DifficulteQuestion difficulte;
        public string theme;
    }

    // Trois questions par scenario du mode Comprendre (16 scenarios) + Examen d'Architecte certifiant (15 questions).
    public static class BibliothequeQuiz
    {
        public const int NombreScenarios = 16;
        public const int QuestionsExamen = 15;

        static Question Q(string texte, string a, string b, string c, int bonne, string explication,
            DifficulteQuestion diff = DifficulteQuestion.Facile, string theme = "") =>
            new Question
            {
                texte = Tr.T(texte),
                reponses = new[] { Tr.T(a), Tr.T(b), Tr.T(c) },
                bonne = bonne,
                explication = Tr.T(explication),
                difficulte = diff,
                theme = string.IsNullOrEmpty(theme) ? "" : Tr.T(theme)
            };

        public static List<Question> Pour(int scenario)
        {
            switch (scenario)
            {
                case 0: return new List<Question> {
                    Q("Quelle pièce le processeur lit-il en tout premier au démarrage ?", "Le SSD", "Le micrologiciel de la carte mère", "La carte graphique", 1,
                      "Le micrologiciel (UEFI) est sur une puce de la carte mère : il vérifie les pièces avant de lancer le système."),
                    Q("Pourquoi le système est-il copié du SSD vers la mémoire vive ?", "Parce que la mémoire vive est bien plus rapide", "Pour libérer de la place sur le SSD", "Pour le protéger des virus", 0,
                      "Le processeur lit ses instructions des milliards de fois par seconde : seule la mémoire vive suit ce rythme."),
                    Q("Que fait l'alimentation ?", "Elle stocke l'électricité", "Elle refroidit les pièces", "Elle transforme le courant de la prise en basses tensions", 2,
                      "Elle convertit le 230 V de la prise en 12 V, 5 V et 3,3 V pour les composants.") };
                case 1: return new List<Question> {
                    Q("Qu'est-ce qui fixe surtout la durée de chargement d'un niveau ?", "L'écran", "Le SSD", "L'alimentation", 1,
                      "Les fichiers du niveau doivent être lus sur le SSD : plus il est rapide, plus le chargement est court."),
                    Q("Où vont les textures d'un jeu ?", "Dans la mémoire vidéo de la carte graphique", "Dans le cache du processeur", "Sur le disque dur", 0,
                      "La carte graphique doit les avoir sous la main pour dessiner chaque image."),
                    Q("Que signifie « goulot d'étranglement » ?", "Un câble trop court", "Une pièce trop lente qui retient les autres", "Un boîtier trop petit", 1,
                      "Un processeur trop lent fait attendre une carte graphique puissante, et inversement.") };
                case 2: return new List<Question> {
                    Q("Qui décide de ce qui doit être dessiné dans l'image ?", "L'écran", "Le SSD", "Le processeur", 2,
                      "Le processeur met à jour le monde du jeu, puis envoie ses ordres de dessin à la carte graphique."),
                    Q("Pourquoi la carte graphique est-elle si rapide pour les images ?", "Elle a des milliers de petits cœurs qui calculent en même temps", "Elle a plus de mémoire que le processeur", "Elle est plus près de l'écran", 0,
                      "Chaque pixel peut être calculé séparément : c'est un travail idéal pour des milliers de cœurs en parallèle."),
                    Q("Un écran 60 Hz peut-il montrer 120 images par seconde ?", "Oui, si la carte graphique est puissante", "Oui, avec un bon câble", "Non, jamais plus de 60", 2,
                      "La fréquence de l'écran est un plafond : au-delà, les images calculées ne sont pas affichées.") };
                case 3: return new List<Question> {
                    Q("Qu'est-ce qu'un modèle d'IA, pour l'ordinateur ?", "Un énorme tableau de nombres", "Un programme classique", "Une base de phrases toutes faites", 0,
                      "Ces nombres ont été réglés pendant l'entraînement ; répondre, c'est les parcourir."),
                    Q("Que se passe-t-il si le modèle ne tient pas dans la mémoire vidéo ?", "Il ne peut pas démarrer du tout", "Une partie reste en mémoire vive et tout ralentit", "La carte graphique chauffe moins", 1,
                      "Les données font alors l'aller-retour entre mémoire vive et carte graphique à chaque mot."),
                    Q("Pourquoi la réponse apparaît-elle mot à mot ?", "Pour faire joli", "Parce que le modèle calcule un morceau de mot à la fois", "Parce que l'écran est lent", 1,
                      "Chaque jeton demande de parcourir tout le modèle : ils sortent donc l'un après l'autre.") };
                case 4: return new List<Question> {
                    Q("Quelle pièce travaille le plus pour décoder une vidéo ?", "Le processeur, avec tous ses cœurs", "L'alimentation", "L'écran", 0,
                      "Reconstruire les images compressées se partage très bien entre les cœurs."),
                    Q("À quoi sert la carte graphique pendant un export ?", "À rien", "Aux effets et à la compression finale", "À stocker le film", 1,
                      "Elle applique les effets sur les pixels et dispose d'une puce dédiée à la compression vidéo."),
                    Q("Pourquoi un second disque est-il utile en montage vidéo ?", "Il accélère le processeur", "Il refroidit le SSD", "Il offre beaucoup de place pour archiver", 2,
                      "Les vidéos sont volumineuses : un disque dur les garde pour peu d'argent.") };
                case 5: return new List<Question> {
                    Q("Naviguer sur Internet demande-t-il un PC puissant ?", "Non, presque tout le PC dort", "Oui, surtout la carte graphique", "Oui, il faut 64 Go de mémoire", 0,
                      "Une page web n'occupe qu'un ou deux cœurs et quelques Go de mémoire."),
                    Q("Que consomme chaque onglet ouvert ?", "De la mémoire vidéo", "De la mémoire vive", "De la place sur le SSD", 1,
                      "Chaque page reste en mémoire vive tant que son onglet est ouvert."),
                    Q("Par où arrive une page web dans le PC ?", "Par la carte graphique", "Par l'alimentation", "Par le réseau de la carte mère", 2,
                      "La prise réseau ou le Wi-Fi de la carte mère reçoivent la page par petits paquets.") };
                case 6: return new List<Question> {
                    Q("Entraîner un modèle demande-t-il plus de mémoire vidéo que de le faire répondre ?", "Non, autant", "Oui, il faut garder les calculs intermédiaires", "Non, moins", 1,
                      "Pour corriger ses erreurs, la carte graphique doit conserver toutes les étapes de son calcul."),
                    Q("Pourquoi envoie-t-on les exemples par lots ?", "Parce que tout ne tient pas en mémoire vidéo d'un coup", "Pour économiser le SSD", "Pour reposer le processeur", 0,
                      "Plus la mémoire vidéo est grande, plus les lots sont gros et l'entraînement rapide."),
                    Q("Qu'est-ce qui est mis à rude épreuve pendant des heures d'entraînement ?", "L'écran", "Le boîtier", "Le refroidissement et l'alimentation", 2,
                      "La carte graphique tire sa pleine puissance sans interruption.") };
                case 7: return new List<Question> {
                    Q("En veille, qu'est-ce qui reste alimenté ?", "La mémoire vive", "La carte graphique", "Les ventilateurs", 0,
                      "Elle doit garder son contenu : quelques watts suffisent."),
                    Q("Que fait la veille prolongée ?", "Elle ralentit le processeur", "Elle copie la mémoire vive sur le SSD puis coupe tout", "Elle éteint seulement l'écran", 1,
                      "Le SSD garde les données sans courant : le PC ne consomme plus rien."),
                    Q("Pourquoi le réveil est-il plus rapide qu'un démarrage ?", "Le processeur tourne plus vite", "L'alimentation est déjà chaude", "Les programmes sont déjà en mémoire", 2,
                      "Rien n'est à recharger : le processeur reprend là où il s'était arrêté.") };
                case 8: return new List<Question> {
                    Q("Qui compresse la vidéo d'une diffusion en direct sur un PC récent ?", "Le SSD", "Une puce dédiée de la carte graphique", "La mémoire vive", 1,
                      "Les cartes graphiques ont une puce d'encodage vidéo à part : le jeu garde presque toute sa puissance."),
                    Q("Pourquoi un processeur à 6 cœurs peut-il peiner en diffusant ?", "Il doit faire vivre le jeu et préparer la diffusion à la fois", "Il chauffe l'écran", "Il n'a pas de Wi-Fi", 0,
                      "Le jeu occupe déjà plusieurs cœurs ; la diffusion en demande d'autres."),
                    Q("Par où la vidéo part-elle vers Internet ?", "Par la carte graphique", "Par l'alimentation", "Par la puce réseau de la carte mère", 2,
                      "La carte mère porte la puce réseau (filaire ou Wi-Fi) qui envoie les paquets.") };
                case 9: return new List<Question> {
                    Q("Qu'est-ce qui fixe la vitesse d'une copie entre deux disques ?", "Le processeur", "Le disque le plus lent des deux", "La carte graphique", 1,
                      "Les données ne peuvent pas arriver plus vite que le disque d'arrivée ne sait les écrire."),
                    Q("Pourquoi un disque dur est-il lent ?", "Ses plateaux tournent et sa tête de lecture se déplace", "Il n'a pas de mémoire vive", "Il est branché sur l'écran", 0,
                      "Des pièces mécaniques : environ 250 Mo/s, contre plusieurs milliers pour un SSD NVMe."),
                    Q("Pendant une copie, le processeur...", "travaille à fond", "se met en veille", "travaille très peu", 2,
                      "Il organise la copie, mais ce sont les disques qui font le travail.") };
                case 10: return new List<Question> {
                    Q("Pourquoi beaucoup de cœurs accélèrent-ils la compilation ?", "Chaque fichier de code peut être traduit à part, en même temps", "Les cœurs refroidissent le SSD", "Ils écrivent plus vite sur l'écran", 0,
                      "C'est un travail qui se découpe bien : chaque cœur prend un fichier."),
                    Q("Quelle étape n'utilise qu'un seul cœur ?", "La lecture des fichiers", "L'assemblage final des morceaux", "La traduction des fichiers", 1,
                      "Relier les morceaux en un seul programme ne se partage pas."),
                    Q("Pourquoi faut-il assez de mémoire vive pour compiler ?", "Pour afficher le code en couleur", "Pour garder le SSD au frais", "Chaque cœur au travail occupe de la mémoire", 2,
                      "Compter environ 1 à 2 Go par cœur qui compile en même temps.") };

                // ================= 5 NOUVEAUX QUIZ SCENARIOS V5 (INDICES 11..15) =================
                case 11: return new List<Question> {
                    Q("À quoi sert l'arbre géométrique BVH en Ray Tracing ?", "À refroidir la carte graphique", "À trouver très vite quel objet 3D chaque rayon lumineux touche", "À compresser les sauvegardes", 1,
                      "Sans BVH, le GPU devrait tester chaque rayon contre des millions de triangles un par un."),
                    Q("Pourquoi faut-il un débruitage (denoiser) en Path Tracing temps réel ?", "Parce qu'on ne lance que quelques rayons par pixel, ce qui crée du grain", "Pour réduire le bruit des ventilateurs", "Pour augmenter le volume sonore", 0,
                      "L'IA reconstruit une image lisse et précise à partir d'un petit nombre d'échantillons lumineux par pixel."),
                    Q("Quelle ressource souffre le plus lorsque le Path Tracing est activé en 4K ?", "Le disque dur SATA", "La carte Wi-Fi", "Les cœurs RT et la mémoire vidéo de la carte graphique", 2,
                      "Le Path Tracing multiplie les calculs d'intersection et demande une VRAM généreuse.") };
                case 12: return new List<Question> {
                    Q("Comment l'upscaling (DLSS / FSR / XeSS) augmente-t-il les images par seconde ?", "En survoltant l'écran", "En rendant une image interne plus petite puis en la reconstruisant en haute définition", "En coupant les sons du jeu", 1,
                      "Calculer moins de pixels bruts soulage massivement le GPU tout en préservant la netteté finale."),
                    Q("Que crée la génération d'images (Frame Generation) ?", "Des images intermédiaires calculées par IA entre deux images réelles", "De nouveaux niveaux de jeu", "Des fichiers vidéo sur le SSD", 0,
                      "Elle prédit le mouvement entre deux images pour doubler ou tripler la fluidité affichée."),
                    Q("Quel écran tire vraiment parti de la génération d'images ?", "Un écran de bureau 60 Hz", "Un vieux câble VGA", "Un écran rapide de 144 Hz, 240 Hz ou plus", 2,
                      "Avec un plafond à 60 Hz, les images supplémentaires générées ne peuvent pas s'afficher.") };
                case 13: return new List<Question> {
                    Q("Quel est le principe central de DirectStorage ?", "Envoyer les textures compressées du SSD NVMe vers le GPU qui les décompresse lui-même", "Stockage des jeux dans le BIOS", "Remplacer la RAM par un disque dur", 0,
                      "Le GPU décompresse massivement en parallèle et libère le processeur pendant les chargements."),
                    Q("Pourquoi transférer des données encore compressées sur le bus PCIe est-il malin ?", "Elles chauffent moins les câbles", "Elles prennent moins de bande passante et arrivent plus vite en VRAM", "Elles augmentent la capacité du SSD", 1,
                      "À débit égal, un flux compressé transporte environ deux fois plus d'informations utiles par seconde."),
                    Q("Quel composant est indispensable pour profiter pleinement de DirectStorage ?", "Un disque dur mécanique 7200 tr/min", "Une carte réseau 10 Gbit/s", "Un SSD NVMe rapide relié en PCIe", 2,
                      "DirectStorage exploite les milliers de files d'attente parallèles propres au protocole NVMe.") };
                case 14: return new List<Question> {
                    Q("Que devient presque toute la puissance électrique consommée par un processeur ?", "De la lumière", "De la chaleur qu'il faut évacuer", "De la mémoire cache", 1,
                      "Un processeur de 170 W dissipe quasiment 170 W de chaleur thermique."),
                    Q("Pourquoi faut-il des ventilateurs à forte pression statique sur un radiateur de watercooling ?", "Pour forcer l'air à travers les ailettes très serrées du radiateur", "Pour réduire la taille du boîtier", "Pour accélérer la mémoire vive", 0,
                      "Les ailettes denses créent une résistance à l'air que seule une bonne pression statique traverse efficacement."),
                    Q("Quel est le rôle principal de la pâte thermique ?", "Coller définitivement le refroidisseur", "Alimenter la pompe en courant", "Combler les micro-aspérités pour conduire la chaleur entre CPU et radiateur", 2,
                      "L'air est un très mauvais conducteur thermique : la pâte chasse ces micro-poches d'air.") };
                case 15: return new List<Question> {
                    Q("Que font les étages VRM d'une carte mère ?", "Ils abaissent le 12 V de l'alimentation vers la basse tension stable du processeur", "Ils stockent les fichiers Windows", "Ils affichent les images sur l'écran", 0,
                      "Des VRM solides et bien refroidis fournissent un courant propre même sous forte charge ou overclocking."),
                    Q("Pourquoi l'undervolting réduit-il nettement la chaleur sans sacrifier les performances ?", "Il désactive la moitié des cœurs", "La puissance dépend du carré de la tension : un peu moins de volts fait chuter watts et degrés", "Il éteint les ventilateurs", 1,
                      "Moins de chaleur laisse souvent plus de marge de boost automatique, offrant même parfois un léger gain !"),
                    Q("Que désigne la « loterie du silicium » ?", "Le tirage au sort d'un écran gratuit", "Le prix aléatoire des SSD", "Les petites variations entre deux puces identiques face à la fréquence et à la tension", 2,
                      "Même sur un modèle identique, certaines puces encaissent un meilleur undervolt ou un overclock plus haut.") };
                default: return Pour(7);
            }
        }

        // ================= EXAMEN D'ARCHITECTE (15 QUESTIONS MIXTES + CERTIFICATION) =================

        public static string NomGrade(GradeExamen g)
        {
            switch (g)
            {
                case GradeExamen.Maitre: return Tr.T("Maître Architecte");
                case GradeExamen.Or: return Tr.T("Certification Or");
                case GradeExamen.Argent: return Tr.T("Certification Argent");
                case GradeExamen.Bronze: return Tr.T("Certification Bronze");
                default: return Tr.T("Non certifié");
            }
        }

        public static string DescriptionGrade(GradeExamen g)
        {
            switch (g)
            {
                case GradeExamen.Maitre: return Tr.T("Maîtrise exceptionnelle de l'architecture PC, de la thermique, de l'IA locale et de l'optimisation !");
                case GradeExamen.Or: return Tr.T("Très haut niveau technique : tu conçois des machines équilibrées sans tomber dans les pièges matériels.");
                case GradeExamen.Argent: return Tr.T("Solides fondamentaux : tu sais choisir des pièces compatibles et adaptées à chaque usage.");
                case GradeExamen.Bronze: return Tr.T("Bases acquises ! Révise quelques notions de l'Académie pour viser l'Or ou le rang Maître.");
                default: return Tr.T("Continue d'explorer le glossaire et les scénarios Comprendre, puis retente l'examen !");
            }
        }

        public static Color CouleurGrade(GradeExamen g)
        {
            switch (g)
            {
                case GradeExamen.Maitre: return Palette.Accent;
                case GradeExamen.Or: return Palette.Or;
                case GradeExamen.Argent: return Palette.Aluminium;
                case GradeExamen.Bronze: return Palette.Attention;
                default: return Palette.Erreur;
            }
        }

        public static string NomDifficulte(DifficulteQuestion d)
        {
            switch (d)
            {
                case DifficulteQuestion.Expert: return Tr.T("Expert");
                case DifficulteQuestion.Intermediaire: return Tr.T("Intermédiaire");
                default: return Tr.T("Fondamental");
            }
        }

        public static GradeExamen EvaluerGrade(int bonnes, int total)
        {
            if (total <= 0) return GradeExamen.NonCertifie;
            float ratio = bonnes / (float)total;
            if (ratio >= 14f / 15f - 0.001f) return GradeExamen.Maitre;
            if (ratio >= 12f / 15f - 0.001f) return GradeExamen.Or;
            if (ratio >= 10f / 15f - 0.001f) return GradeExamen.Argent;
            if (ratio >= 8f / 15f - 0.001f) return GradeExamen.Bronze;
            return GradeExamen.NonCertifie;
        }

        // Banque complete de 24 questions calibrees (8 Fondamentales, 8 Intermediaires, 8 Expertes).
        public static List<Question> BanqueExamen() => new List<Question>
        {
            // ---- Fondamentales (8)
            Q("Pourquoi faut-il vérifier le socket avant d'acheter un processeur et une carte mère ?",
              "Pour assortir leur couleur", "Parce que le socket impose la compatibilité physique et électrique du processeur", "Pour choisir la taille de l'écran",
              1, "Un processeur AMD AM5 ne rentre physiquement pas dans un socket Intel LGA1851.", DifficulteQuestion.Facile, "Architecture"),
            Q("Peut-on installer des barrettes DDR4 sur une carte mère prévue pour de la DDR5 ?",
              "Non : l'encoche détrompeur et les tensions sont différentes", "Oui, mais elles tournent deux fois plus vite", "Oui, en mettant à jour Windows",
              0, "Chaque génération DDR a un détrompeur mécanique distinct pour empêcher toute erreur.", DifficulteQuestion.Facile, "Mémoire"),
            Q("Pourquoi recommande-t-on deux barrettes (2 × 16 Go) plutôt qu'une seule de 32 Go ?",
              "C'est plus joli dans le boîtier", "Une barrette seule ne démarre pas", "Pour activer le double canal et doubler la bande passante mémoire",
              2, "Le double canal permet au contrôleur mémoire de lire deux barrettes simultanément.", DifficulteQuestion.Facile, "Mémoire"),
            Q("Quelle est la règle de marge conseillée pour choisir la puissance d'une alimentation ?",
              "Exactement la somme CPU + GPU", "Au moins 20 % de marge au-dessus de la consommation en charge", "Toujours 1 600 W minimum",
              1, "Garder 20 % de marge protège contre les pics de courant et place l'alimentation dans sa meilleure zone de rendement.", DifficulteQuestion.Facile, "Alimentation"),
            Q("Quel geste indispensable doit impérativement être fait AVANT de poser le refroidisseur ?",
              "Visser la carte graphique", "Appliquer la pâte thermique sur le processeur", "Installer Windows",
              1, "Une fois le refroidisseur posé, le processeur est recouvert : sans pâte thermique, il surchauffe en quelques secondes.", DifficulteQuestion.Facile, "Refroidissement"),
            Q("À quoi sert principalement la mémoire vidéo (VRAM) d'une carte graphique ?",
              "Stocker les textures haute définition et les poids des modèles d'IA", "Conserver les fichiers quand le PC est éteint", "Remplacer le Wi-Fi",
              0, "La VRAM est la mémoire ultra-rapide directement soudée autour de la puce graphique.", DifficulteQuestion.Facile, "Graphique"),
            Q("Quelle différence majeure distingue un SSD NVMe d'un disque dur mécanique ?",
              "Le SSD est plus bruyant", "Le SSD n'a aucune pièce mobile et transfère 20 à 50 fois plus vite", "Le disque dur ne fonctionne que sous Linux",
              1, "Les SSD NVMe exploitent la mémoire flash et les lignes PCIe, sans plateaux ni têtes mobiles.", DifficulteQuestion.Facile, "Stockage"),
            Q("Quel est le plafond d'images visibles sur un écran 144 Hz ?",
              "60 images par seconde", "360 images par seconde", "144 images par seconde",
              2, "Un écran ne peut jamais rafraîchir son image plus vite que sa fréquence en Hertz.", DifficulteQuestion.Facile, "Écrans"),

            // ---- Intermediaires (8)
            Q("Que se passe-t-il si tu oublies d'activer le profil EXPO ou XMP dans le BIOS avec de la DDR5-6000 ?",
              "Le PC ne démarre pas", "La mémoire tourne souvent à une fréquence de base réduite (ex. 4800 MHz)", "La capacité est divisée par deux",
              1, "Sans profil EXPO/XMP activé, la carte mère applique la fréquence JEDEC de sécurité.", DifficulteQuestion.Intermediaire, "BIOS"),
            Q("Pourquoi un SSD PCIe 5.0 installé sur une carte mère PCIe 4.0 est-il moins intéressant ?",
              "Il ne sera pas reconnu du tout", "Il risque de surchauffer le processeur", "Son débit maximal est bridé au plafond du PCIe 4.0 (~7 Go/s)",
              2, "Le PCIe est rétrocompatible, mais le débit s'aligne toujours sur la génération la plus basse des deux.", DifficulteQuestion.Intermediaire, "Stockage"),
            Q("Quel est le grand avantage du 3D V-Cache (ex. Ryzen 7 9800X3D) dans les jeux vidéo ?",
              "Une énorme mémoire cache L3 empilée qui réduit les attentes vers la RAM et dope les FPS", "Il ajoute 32 Go de VRAM à la carte graphique", "Il rend le Wi-Fi 7 deux fois plus rapide",
              0, "Les jeux accèdent sans cesse aux mêmes données de scène : un grand cache L3 élimine les latences.", DifficulteQuestion.Intermediaire, "Architecture"),
            Q("Que révèle la mesure « 1 % Low » dans un benchmark de jeu ?",
              "Le prix le plus bas d'une pièce", "La régularité de l'image en mesurant les chutes de FPS et micro-saccades", "La consommation en veille",
              1, "Un 1 % Low proche de la moyenne garantit une sensation parfaitement fluide sans à-coups.", DifficulteQuestion.Intermediaire, "Graphique"),
            Q("En acoustique PC, que signifie une hausse de +3 dB (par exemple de 34 à 37 dB) ?",
              "Un bruit négligeable de 3 %", "Un doublement de l'énergie sonore émise", "Une vitesse de ventilateur divisée par deux",
              1, "Le décibel suit une échelle logarithmique : +3 dB correspond à deux fois plus d'énergie acoustique.", DifficulteQuestion.Intermediaire, "Refroidissement"),
            Q("Pourquoi faut-il une carte mère x8/x8 pour exploiter deux cartes graphiques en IA locale ?",
              "Pour relier directement les deux cartes au processeur avec une bonne bande passante PCIe", "Pour doubler la taille de l'écran", "Pour remplacer l'alimentation",
              0, "Les cartes mères classiques n'ont qu'un seul port x16 relié au CPU ; les modèles x8/x8 partagent ses lignes entre les deux GPU.", DifficulteQuestion.Intermediaire, "IA & VRAM"),
            Q("Quel avantage concret apporte une alimentation certifiée ATX 3.1 avec câble 12V-2x6 ?",
              "Elle ajoute du Bluetooth au PC", "Elle refroidit automatiquement le SSD", "Elle absorbe les pics de puissance brefs des GPU récents via un seul câble sécurisé",
              2, "La norme ATX 3.1 garantit la tenue aux pics transitoires et fiabilise le connecteur 16 broches 12V-2x6.", DifficulteQuestion.Intermediaire, "Alimentation"),
            Q("Dans un montage, quand le goulot d'étranglement vient-il le plus souvent du processeur ?",
              "En 1080p compétitif avec une très grosse carte graphique et un CPU modeste", "En 4K Path Tracing avec un écran 60 Hz", "Lors d'une copie entre deux disques durs",
              0, "En basse définition, le GPU dessine très vite et attend que le CPU prépare la logique et les ordres de dessin.", DifficulteQuestion.Intermediaire, "Graphique"),

            // ---- Expertes (8)
            Q("En IA locale, qu'est-ce qui fait exploser l'usage VRAM quand on passe d'un contexte de 4K à 128K jetons ?",
              "Le système d'exploitation", "Le KV-Cache qui mémorise l'attention de toute la conversation en cours", "La vitesse du câble Ethernet",
              1, "Le KV-Cache grandit proportionnellement à la longueur de la fenêtre de contexte et s'ajoute aux poids du modèle.", DifficulteQuestion.Expert, "IA & VRAM"),
            Q("Pourquoi la quantification 4 bits rend-elle un modèle 70B accessible sur un PC de bureau ?",
              "Elle divise par quatre la taille mémoire des poids (~40 Go au lieu de ~140 Go) avec peu de perte", "Elle multiplie le nombre de cœurs du CPU par quatre", "Elle supprime le besoin de carte graphique",
              0, "Passer de 16 bits à 4 bits par paramètre réduit drastiquement la VRAM requise et accélère la lecture mémoire.", DifficulteQuestion.Expert, "IA & VRAM"),
            Q("Quelle composante limite principalement la vitesse de génération (jetons/s) d'un LLM qui tient en VRAM ?",
              "La fréquence de l'écran", "La capacité du disque dur secondaire", "La bande passante de la mémoire vidéo (VRAM)",
              2, "Chaque jeton généré oblige le GPU à relire l'intégralité des poids du modèle depuis la VRAM.", DifficulteQuestion.Expert, "Overclocking"),
            Q("Pourquoi un undervolt CPU bien réglé (-20 mV) peut-il parfois AUGMENTER légèrement les performances ?",
              "Il abaisse la chaleur, ce qui permet à l'algorithme de boost de tenir une fréquence plus haute plus longtemps", "Il augmente la consommation électrique", "Il ajoute des cœurs supplémentaires",
              0, "Les CPU modernes régulent leur boost selon leur marge thermique et énergétique : moins de chaleur = boost plus soutenu.", DifficulteQuestion.Expert, "Overclocking"),
            Q("Pourquoi les puces à 3D V-Cache sont-elles généralement plus sensibles au survoltage manuel ?",
              "Elles n'ont pas de pâte thermique", "La couche de cache empilée rend la puce plus sensible thermiquement aux hautes tensions", "Elles fonctionnent uniquement sur batterie",
              1, "La couche de cache additionnelle impose des limites de tension et de température plus strictes que les puces classiques.", DifficulteQuestion.Expert, "Overclocking"),
            Q("Dans un boîtier compact (SFF) équipé d'un watercooling 240 mm, pourquoi privilégier un GPU compact et un bon flux d'air ?",
              "Pour éviter les interférences Wi-Fi", "Parce que le volume réduit réchauffe vite l'air interne si l'évacuation est bouchée", "Parce que les mini-tours refusent les SSD NVMe",
              1, "La chaleur dégagée par le GPU fait grimper la température ambiante interne, qui impacte directement le radiateur du CPU.", DifficulteQuestion.Expert, "Refroidissement"),
            Q("Pourquoi une alimentation 80 Plus Titanium de 1200 W consomme-t-elle MOINS à la prise qu'une Bronze à charge égale ?",
              "Parce qu'elle limite la puissance de la carte graphique", "Parce qu'elle fonctionne sans ventilateur", "Parce que son rendement (~94 % contre ~85 %) gaspille beaucoup moins d'électricité en chaleur",
              2, "Pour fournir 600 W aux composants, une Bronze tire ~706 W à la prise contre ~638 W pour une Titanium.", DifficulteQuestion.Expert, "Alimentation"),
            Q("Qu'est-ce qui distingue fondamentalement une dalle QD-OLED d'une dalle IPS classique ?",
              "Chaque pixel OLED est auto-émissif et s'éteint totalement (noir infini, 0,03 ms), sans rétroéclairage global", "Une dalle OLED n'a besoin d'aucune carte graphique", "Une dalle IPS est toujours limitée à 60 Hz",
              0, "L'absence de rétroéclairage supprime les fuites de lumière et offre une réactivité quasi instantanée.", DifficulteQuestion.Expert, "Écrans")
        };

        // Selectionne 15 questions equilibrees (5 Fondamentales + 5 Intermediaires + 5 Expertes).
        // graine <= 0 : selection deterministe stable ; graine > 0 : tirage aleatoire reproductible.
        public static List<Question> PourExamen(int graine = 0)
        {
            var banque = BanqueExamen();
            var faciles = banque.FindAll(q => q.difficulte == DifficulteQuestion.Facile);
            var inter = banque.FindAll(q => q.difficulte == DifficulteQuestion.Intermediaire);
            var experts = banque.FindAll(q => q.difficulte == DifficulteQuestion.Expert);

            var rng = graine > 0 ? new System.Random(graine) : null;
            void Melanger(List<Question> l)
            {
                if (rng == null) return;
                for (int i = l.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (l[i], l[j]) = (l[j], l[i]);
                }
            }

            Melanger(faciles);
            Melanger(inter);
            Melanger(experts);

            var resultat = new List<Question>(QuestionsExamen);
            for (int i = 0; i < 5 && i < faciles.Count; i++) resultat.Add(faciles[i]);
            for (int i = 0; i < 5 && i < inter.Count; i++) resultat.Add(inter[i]);
            for (int i = 0; i < 5 && i < experts.Count; i++) resultat.Add(experts[i]);
            return resultat;
        }
    }

    // Deroulement d'un quiz de scenario ou d'un Examen d'Architecte : une question a la fois, explication immediate.
    public class Quiz
    {
        public readonly List<Question> questions;
        public readonly int scenario;          // -1 pour l'Examen d'Architecte
        public readonly bool estExamen;
        public int index;
        public int bonnes;
        public int reponse = -1;               // reponse donnee a la question en cours (-1 : pas encore)

        public Quiz(int scenario)
        {
            this.scenario = scenario;
            estExamen = false;
            questions = BibliothequeQuiz.Pour(scenario);
        }

        Quiz(List<Question> questionsExamen)
        {
            scenario = -1;
            estExamen = true;
            questions = questionsExamen;
        }

        public static Quiz CreerExamen(int graine = 0) => new Quiz(BibliothequeQuiz.PourExamen(graine));

        public Question Courante => index < questions.Count ? questions[index] : null;
        public bool Termine => index >= questions.Count;
        public int Pourcentage => questions.Count > 0 ? Mathf.RoundToInt(bonnes * 100f / questions.Count) : 0;
        public GradeExamen Grade => BibliothequeQuiz.EvaluerGrade(bonnes, questions.Count);
        public bool Certifie => Grade != GradeExamen.NonCertifie;

        public void Repondre(int choix)
        {
            if (Termine || reponse >= 0) return;
            reponse = choix;
            if (choix == Courante.bonne) bonnes++;
        }

        public void Suivante()
        {
            if (reponse < 0) return;
            reponse = -1;
            index++;
        }
    }
}
