using System.Collections.Generic;

namespace PCArchitecte
{
    public class Question
    {
        public string texte;
        public string[] reponses;
        public int bonne;
        public string explication;
    }

    // Trois questions par scenario du mode Comprendre, posees a la fin.
    public static class BibliothequeQuiz
    {
        static Question Q(string texte, string a, string b, string c, int bonne, string explication) =>
            new Question { texte = Tr.T(texte), reponses = new[] { Tr.T(a), Tr.T(b), Tr.T(c) }, bonne = bonne, explication = Tr.T(explication) };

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
                default: return new List<Question> {
                    Q("En veille, qu'est-ce qui reste alimenté ?", "La mémoire vive", "La carte graphique", "Les ventilateurs", 0,
                      "Elle doit garder son contenu : quelques watts suffisent."),
                    Q("Que fait la veille prolongée ?", "Elle ralentit le processeur", "Elle copie la mémoire vive sur le SSD puis coupe tout", "Elle éteint seulement l'écran", 1,
                      "Le SSD garde les données sans courant : le PC ne consomme plus rien."),
                    Q("Pourquoi le réveil est-il plus rapide qu'un démarrage ?", "Le processeur tourne plus vite", "L'alimentation est déjà chaude", "Les programmes sont déjà en mémoire", 2,
                      "Rien n'est à recharger : le processeur reprend là où il s'était arrêté.") };
            }
        }
    }

    // Deroulement d'un quiz : une question a la fois, la bonne reponse expliquee ensuite.
    public class Quiz
    {
        public readonly List<Question> questions;
        public readonly int scenario;
        public int index;
        public int bonnes;
        public int reponse = -1;     // reponse donnee a la question en cours (-1 : pas encore)

        public Quiz(int scenario)
        {
            this.scenario = scenario;
            questions = BibliothequeQuiz.Pour(scenario);
        }

        public Question Courante => index < questions.Count ? questions[index] : null;
        public bool Termine => index >= questions.Count;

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
