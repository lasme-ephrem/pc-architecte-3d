using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Ecrit les scenarios du mode Comprendre a partir des pieces reellement montees :
    // les textes citent leurs chiffres et les goulots dependent de la configuration.
    public static class BibliothequeScenarios
    {
        const float TailleModeleGo = 20f;

        static Color Energie => Palette.Or;
        static Color Donnees => Palette.Accent;
        static Color Image => Palette.Valide;

        public static List<Scenario> Construire(Configuration c)
        {
            var p = new Pieces
            {
                alim = c.Obtenir(Emplacement.Alimentation),
                carte = c.Obtenir(Emplacement.CarteMere),
                cpu = c.Obtenir(Emplacement.Processeur),
                ram = c.Obtenir(Emplacement.Memoire),
                ssd = c.Obtenir(Emplacement.Stockage),
                gpu = c.Obtenir(Emplacement.CarteGraphique),
                ia = IA.PourTaille(c, TailleModeleGo),
                disque = c.Obtenir(Emplacement.StockageSecondaire),
                ecran = c.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete,
            };
            // Un SSD plus recent que la carte mere est bride par elle.
            bool rapide = p.ssd.generationPcie >= 5 && p.carte.generationPcie >= 5;
            p.debitSsd = rapide ? 14 : Mathf.Min(7, Mathf.RoundToInt(p.ssd.debitMo / 1000f));
            p.vitesseSsd = rapide ? 1.5f : 0.9f;

            return new List<Scenario> { Demarrage(p), Jeu(p), UneImage(p), IALocale(p), MontageVideo(p), Navigation(p), Entrainement(p), Veille(p), Diffusion(p), Copie(p), Compilation(p) };
        }

        class Pieces
        {
            public Piece alim, carte, cpu, ram, ssd, gpu, disque, ecran;
            public BilanIA ia;
            public int debitSsd;
            public float vitesseSsd;
        }

        static Scenario Demarrage(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Démarrer le PC"), resume = Tr.T("De l'appui sur le bouton jusqu'au bureau affiché.") };

            var e = Ajouter(s, Tr.T("Le courant arrive"),
                Tr.T("L'alimentation ({0} W) transforme le courant de la prise en basses tensions. Chaque pièce reçoit la sienne par un câble.", p.alim.puissanceW));
            Relier(e, Noeud.Alimentation, Noeud.CarteMere, Energie);
            Relier(e, Noeud.Alimentation, Noeud.Processeur, Energie);
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie);

            e = Ajouter(s, Tr.T("Le micrologiciel se réveille"),
                Tr.T("Une petite puce de la carte mère contient le micrologiciel (UEFI). Le processeur le lit en premier : il vérifie que la mémoire, le SSD et la carte graphique répondent."));
            e.coeurs = 1;
            Relier(e, Noeud.CarteMere, Noeud.Processeur, Donnees);

            e = Ajouter(s, Tr.T("Le système est chargé"),
                Tr.T("Le système d'exploitation est copié du SSD vers la mémoire vive. Ton SSD lit jusqu'à environ {0} Go par seconde.", p.debitSsd));
            e.coeurs = 2;
            e.ramGo = 6;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, p.vitesseSsd);

            e = Ajouter(s, Tr.T("Le processeur exécute"),
                Tr.T("Le processeur va chercher ses instructions dans la mémoire vive, des milliards de fois par seconde. C'est pour cela qu'elle doit être rapide et tout près de lui."));
            e.coeurs = Mathf.Min(4, p.cpu.coeurs);
            e.ramGo = 6;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.6f);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees, 1.6f);

            e = Ajouter(s, Tr.T("Le bureau s'affiche"),
                Tr.T("Le processeur décrit le bureau à la carte graphique. Elle calcule la couleur de chaque pixel et envoie l'image à l'écran."));
            e.coeurs = 2;
            e.ramGo = 6;
            e.vramGo = 1;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image);
            return s;
        }

        static Scenario Jeu(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Charger un jeu"), resume = Tr.T("Du clic sur « Jouer » jusqu'aux images qui défilent.") };
            int coeursJeu = Mathf.Min(8, p.cpu.coeurs);
            const float ramJeu = 16f, vramJeu = 10f;

            var e = Ajouter(s, Tr.T("Lecture sur le SSD"),
                Tr.T("Un gros jeu pèse plus de 100 Go, mais seul le niveau en cours est lu. À environ {0} Go par seconde, c'est le SSD qui fixe la durée du chargement.", p.debitSsd));
            e.coeurs = 2;
            e.ramGo = 10;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, p.vitesseSsd);

            e = Ajouter(s, Tr.T("Le processeur prépare les données"),
                Tr.T("Les fichiers du jeu sont compressés. Le processeur les décompresse en mémoire vive : ses {0} cœurs se partagent le travail.", p.cpu.coeurs));
            e.coeurs = p.cpu.coeurs;
            e.ramGo = ramJeu;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.4f);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees, 1.4f);
            if (p.ram.capaciteGo < ramJeu)
                e.alerte = Tr.T("Le jeu demande {0} Go de mémoire vive, tu en as {1} : le surplus retourne sur le SSD, bien plus lent.", Mathf.RoundToInt(ramJeu), p.ram.capaciteGo);

            e = Ajouter(s, Tr.T("Les textures partent en mémoire vidéo"),
                Tr.T("Les images qui habillent les objets (textures) sont copiées dans la mémoire de la carte graphique, par le port PCIe de la carte mère."));
            e.coeurs = 4;
            e.ramGo = ramJeu;
            e.vramGo = vramJeu;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees);
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.3f, p.gpu.vramGo < vramJeu);
            if (p.gpu.vramGo < vramJeu)
                e.alerte = Tr.T("Les textures demandent {0} Go, la carte graphique n'en a que {1} : le jeu devra les afficher en moins bonne qualité.", Mathf.RoundToInt(vramJeu), p.gpu.vramGo);

            e = Ajouter(s, Tr.T("La boucle de jeu"),
                Tr.T("Des dizaines de fois par seconde : le processeur calcule ce qui se passe (déplacements, collisions), puis la carte graphique dessine l'image."));
            e.coeurs = coeursJeu;
            e.ramGo = ramJeu;
            e.vramGo = vramJeu;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.6f);
            bool processeurLimite = p.cpu.indiceJeu < p.gpu.indiceJeu - 15;
            bool carteLimite = p.gpu.indiceJeu < 50;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.6f, processeurLimite);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image, 1.6f, carteLimite && !processeurLimite);
            if (processeurLimite)
                e.alerte = Tr.T("Goulot : le {0} n'envoie pas ses ordres assez vite, la {1} attend. Les images par seconde sont limitées par le processeur.", p.cpu.nom, p.gpu.nom);
            else if (carteLimite)
                e.alerte = Tr.T("La {0} est la pièce qui limite : pour garder un jeu fluide, il faudra baisser la définition ou les détails.", p.gpu.nom);
            return s;
        }

        static Scenario UneImage(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Afficher une image"), resume = Tr.T("Le trajet d'une seule image, au ralenti.") };

            var e = Ajouter(s, Tr.T("Le processeur calcule la scène"),
                Tr.T("Où sont les personnages ? Qu'est-ce qui a bougé depuis l'image précédente ? Le processeur met à jour le monde du jeu."));
            e.coeurs = Mathf.Min(6, p.cpu.coeurs);
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees);

            e = Ajouter(s, Tr.T("Les ordres de dessin"),
                Tr.T("Il envoie à la carte graphique une liste d'ordres : « dessine cet objet ici, avec cette texture, éclairé ainsi »."));
            e.coeurs = 2;
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.4f);

            e = Ajouter(s, Tr.T("Des milliers de cœurs en parallèle"),
                Tr.T("La carte graphique calcule tous les pixels en même temps, chacun sur un de ses petits cœurs. C'est son moment le plus gourmand : jusqu'à {0} W.", p.gpu.watts));
            e.coeurs = 1;
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.8f);

            e = Ajouter(s, Tr.T("Vers l'écran"),
                Tr.T("L'image terminée part par le câble vidéo. Ton écran en affiche {0} par seconde : tout ce trajet doit tenir en {1} millièmes de seconde.", p.ecran.hertz, (1000f / p.ecran.hertz).ToString("0.#")));
            e.coeurs = 1;
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image, 1.6f);
            return s;
        }

        static Scenario IALocale(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Faire répondre une IA"), resume = Tr.T("Un modèle de langage de {0} Go tourne sur ta machine, sans Internet.", Mathf.RoundToInt(TailleModeleGo)) };
            s.calculReparti = true;
            var bilan = p.ia;
            bool tientEnVram = bilan.toutEnVideo;
            float ramChargement = Mathf.Min(p.ram.capaciteGo, TailleModeleGo + IA.ReserveSysteme);
            float ramEnCalcul = IA.ReserveSysteme + bilan.dansViveGo;

            var e = Ajouter(s, Tr.T("Le modèle est lu sur le SSD"),
                Tr.T("Le SSD fournit les poids du modèle de {0} Go. Le chargement peut se faire par blocs en mémoire vive.", Mathf.RoundToInt(TailleModeleGo)));
            e.coeurs = 2;
            e.ramGo = ramChargement;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, p.vitesseSsd);

            bool deux = bilan.parCarte.Count > 1 && bilan.parCarte[1] > 0;
            e = Ajouter(s, Tr.T("Copie en mémoire vidéo"), deux
                ? Tr.T("Le logiciel répartit le modèle entre les cartes. La première reçoit {0} Go et la seconde {1} Go.", bilan.parCarte[0], bilan.parCarte[1])
                : Tr.T("Le logiciel copie les poids dans la mémoire vidéo de la première carte."));
            e.coeurs = 2;
            e.ramGo = ramEnCalcul;
            e.vramGo = bilan.dansVideoGo;
            Relier(e, Noeud.Memoire, Noeud.CarteGraphique, Donnees, 1.2f, !tientEnVram);
            if (!bilan.seCharge)
            {
                e.alerte = Tr.T("Il manque {0} Go pour charger le modèle. Essaie un modèle plus petit ou ajoute de la mémoire.", bilan.horsMemoireGo);
                e = Ajouter(s, Tr.T("Chargement interrompu"), e.alerte);
                e.ramGo = ramEnCalcul;
                e.vramGo = bilan.dansVideoGo;
                Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 0.3f, true);
                Ajouter(s, Tr.T("Aucune réponse"), Tr.T("Le calcul ne peut pas commencer. Modifie le montage puis relance ce scénario."));
                Relier(s.etapes[s.etapes.Count - 1], Noeud.Processeur, Noeud.Ecran, Donnees);
                return s;
            }
            if (!tientEnVram)
                e.alerte = Tr.T("{0} Go de poids restent en mémoire vive. Le processeur prend cette partie du calcul.", bilan.dansViveGo);

            e = Ajouter(s, Tr.T("Ta question devient des nombres"),
                Tr.T("Le processeur découpe ta phrase en petits morceaux (des jetons) et remplace chacun par un nombre, puis les envoie à la carte graphique."));
            e.coeurs = 2;
            e.ramGo = ramEnCalcul;
            e.vramGo = bilan.dansVideoGo;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees);

            e = Ajouter(s, Tr.T("La carte graphique calcule"),
                Tr.T("Pour chaque mot de la réponse, tout le modèle est parcouru d'un bout à l'autre.") + " "
                + (tientEnVram ? Tr.T("Tout est en mémoire vidéo : la réponse arrive vite.")
                               : Tr.T("Une partie du modèle est restée en mémoire vive : les données font l'aller-retour à chaque mot.")));
            e.coeurs = tientEnVram ? 1 : Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = ramEnCalcul;
            e.vramGo = bilan.dansVideoGo;
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.8f);
            if (!tientEnVram)
            {
                Relier(e, Noeud.Memoire, Noeud.CarteGraphique, Donnees, 1f, true);
                Relier(e, Noeud.CarteGraphique, Noeud.Memoire, Donnees, 1f, true);
                e.alerte = Tr.T("Goulot : la mémoire vidéo est trop petite pour ce modèle. La réponse s'écrit plusieurs fois plus lentement.");
            }

            e = Ajouter(s, Tr.T("La réponse s'écrit"),
                Tr.T("Chaque mot calculé repart vers le processeur, qui le retransforme en texte et l'affiche. C'est pour cela que la réponse apparaît mot à mot."));
            e.coeurs = 2;
            e.ramGo = ramEnCalcul;
            e.vramGo = bilan.dansVideoGo;
            Relier(e, Noeud.CarteGraphique, Noeud.Processeur, Donnees, tientEnVram ? 1.5f : 0.5f, !tientEnVram);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image);
            return s;
        }

        static Scenario MontageVideo(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Exporter une vidéo"), resume = Tr.T("Un film de vacances en 4K passe du montage au fichier final.") };
            const float ramVideo = 24f;
            bool ramJuste = p.ram.capaciteGo < ramVideo;

            var e = Ajouter(s, Tr.T("Les séquences sont lues"),
                Tr.T("Chaque plan filmé pèse plusieurs Go. Le logiciel les lit sur le SSD à mesure que l'export avance."));
            e.coeurs = 2;
            e.ramGo = 12;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, p.vitesseSsd);

            e = Ajouter(s, Tr.T("Le processeur décode les images"),
                Tr.T("Une vidéo est compressée : il faut reconstruire chaque image. C'est un travail qui se partage bien : les {0} cœurs y passent tous.", p.cpu.coeurs));
            e.coeurs = p.cpu.coeurs;
            e.ramGo = ramVideo;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.5f, ramJuste);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees, 1.5f);
            if (ramJuste)
                e.alerte = Tr.T("Le montage 4K demande {0} Go de mémoire vive, tu en as {1} : le logiciel ralentit et décharge sans cesse sur le SSD.", Mathf.RoundToInt(ramVideo), p.ram.capaciteGo);

            e = Ajouter(s, Tr.T("La carte graphique applique les effets"),
                Tr.T("Couleurs, transitions, stabilisation : ces calculs sur des millions de pixels vont à la carte graphique."));
            e.coeurs = Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = ramVideo;
            e.vramGo = 8;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.4f);
            Relier(e, Noeud.CarteGraphique, Noeud.Processeur, Donnees, 1.4f);

            e = Ajouter(s, Tr.T("L'image est recompressée"),
                Tr.T("Chaque image finie est compressée pour le fichier final. La carte graphique a une puce dédiée à cela : c'est bien plus rapide que le processeur seul."));
            e.coeurs = Mathf.Min(6, p.cpu.coeurs);
            e.ramGo = ramVideo;
            e.vramGo = 8;
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.5f);
            Relier(e, Noeud.CarteGraphique, Noeud.Memoire, Donnees, 1.3f);

            e = Ajouter(s, Tr.T("Le fichier est écrit"),
                p.disque != null
                    ? Tr.T("Le film terminé est écrit sur le SSD. Ton second disque ({0}) pourra ensuite l'archiver : plus lent, mais bien plus de place.", p.disque.nom)
                    : Tr.T("Le film terminé est écrit sur le SSD. Sans second disque, les vidéos finiront par le remplir."));
            e.coeurs = 2;
            e.ramGo = 10;
            Relier(e, Noeud.Memoire, Noeud.Stockage, Donnees, p.vitesseSsd);
            return s;
        }

        static Scenario Navigation(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Naviguer sur Internet"), resume = Tr.T("Ouvrir une page web : la tâche la plus courante, et la plus légère.") };

            var e = Ajouter(s, Tr.T("La page arrive par le réseau"),
                Tr.T("La page voyage par petits paquets jusqu'à la prise réseau de la carte mère") + (p.carte.wifi ? Tr.T(" ou son antenne Wi-Fi.") : ".") + " "
                + Tr.T("Le processeur les remet dans l'ordre."));
            e.coeurs = 1;
            e.ramGo = 5;
            Relier(e, Noeud.CarteMere, Noeud.Processeur, Donnees, 0.8f);

            e = Ajouter(s, Tr.T("Le navigateur construit la page"),
                Tr.T("Texte, images, scripts : le processeur assemble la page en mémoire vive. Chaque onglet ouvert y garde sa place."));
            e.coeurs = 2;
            e.ramGo = 8;
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees);
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees);

            e = Ajouter(s, Tr.T("L'affichage"),
                Tr.T("La carte graphique dessine la page et fait défiler son contenu sans à-coups. Elle s'ennuie : une page web ne lui demande presque rien."));
            e.coeurs = 1;
            e.ramGo = 8;
            e.vramGo = 1;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 0.8f);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image, 0.8f);

            e = Ajouter(s, Tr.T("Ce qu'il faut en retenir"),
                Tr.T("Pour Internet et la bureautique, presque tout ce PC dort : {0} cœurs sur {1} au travail, {2} Go de mémoire sur {3}. La puissance ne sert que pour le jeu, la vidéo et l'IA.",
                    1, p.cpu.coeurs, 8, p.ram.capaciteGo));
            e.coeurs = 1;
            e.ramGo = 8;
            e.vramGo = 1;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 0.6f);
            return s;
        }

        static Scenario Entrainement(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Entraîner une IA"), resume = Tr.T("Ajuster un modèle sur tes propres exemples : bien plus lourd que de le faire répondre.") };
            const float vramEntrainement = 24f;
            s.calculReparti = true;
            bool vramJuste = p.ia.memoireVideoGo < vramEntrainement;

            var e = Ajouter(s, Tr.T("Les exemples sont chargés"),
                Tr.T("Des milliers de textes ou d'images d'exemple sont lus sur le SSD et préparés en mémoire vive."));
            e.coeurs = Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = 32;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, p.vitesseSsd, p.ram.capaciteGo < 32);
            if (p.ram.capaciteGo < 32)
                e.alerte = Tr.T("Préparer les exemples demande 32 Go de mémoire vive, tu en as {0}.", p.ram.capaciteGo);

            e = Ajouter(s, Tr.T("Un lot part vers la carte graphique"),
                Tr.T("Les exemples sont envoyés par petits lots. Plus la mémoire vidéo est grande, plus les lots sont gros et l'entraînement rapide."));
            e.coeurs = Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = 32;
            e.vramGo = vramEntrainement;
            Relier(e, Noeud.Memoire, Noeud.CarteGraphique, Donnees, 1.3f, vramJuste);
            if (vramJuste)
                e.alerte = Tr.T("L'entraînement demande {0} Go de mémoire vidéo, la carte graphique en a {1} : il faut réduire les lots, et tout va plus lentement.", Mathf.RoundToInt(vramEntrainement), p.ia.memoireVideoGo);

            e = Ajouter(s, Tr.T("Le modèle se trompe, puis se corrige"),
                Tr.T("La carte graphique fait répondre le modèle, mesure son erreur, puis retouche légèrement des milliards de nombres. Elle doit garder tous ses calculs intermédiaires : d'où le besoin de mémoire vidéo."));
            e.coeurs = 2;
            e.ramGo = 32;
            e.vramGo = vramEntrainement;
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.9f);

            e = Ajouter(s, Tr.T("Des heures à pleine puissance"),
                Tr.T("Ce cycle recommence des millions de fois. La carte graphique tire {0} W sans interruption : le refroidissement et l'alimentation sont mis à l'épreuve.", p.gpu.watts));
            e.coeurs = Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = 32;
            e.vramGo = vramEntrainement;
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.9f);
            Relier(e, Noeud.Memoire, Noeud.CarteGraphique, Donnees, 1.3f, vramJuste);

            e = Ajouter(s, Tr.T("Le modèle ajusté est enregistré"),
                Tr.T("Régulièrement, l'état du modèle est recopié sur le SSD : si l'entraînement s'interrompt, on repart de là."));
            e.coeurs = 2;
            e.ramGo = 32;
            e.vramGo = vramEntrainement;
            Relier(e, Noeud.CarteGraphique, Noeud.Memoire, Donnees);
            Relier(e, Noeud.Memoire, Noeud.Stockage, Donnees, p.vitesseSsd);
            return s;
        }

        static Scenario Veille(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Mettre en veille"), resume = Tr.T("Ce qui reste allumé quand le PC semble éteint.") };

            var e = Ajouter(s, Tr.T("Le système fige les programmes"),
                Tr.T("Tout ce qui tournait est laissé tel quel en mémoire vive : fenêtres, documents, onglets."));
            e.coeurs = 2;
            e.ramGo = 12;
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees);

            e = Ajouter(s, Tr.T("Presque tout s'éteint"),
                Tr.T("Processeur, carte graphique, ventilateurs et écran sont coupés. Seule la mémoire vive reste alimentée, pour ne rien oublier : quelques watts suffisent."));
            e.ramGo = 12;
            Relier(e, Noeud.Alimentation, Noeud.Memoire, Energie, 0.4f);

            e = Ajouter(s, Tr.T("La veille prolongée"),
                Tr.T("Pour ne plus rien consommer, le contenu de la mémoire vive est recopié sur le SSD, puis tout est coupé. Au réveil, il sera relu."));
            e.coeurs = 1;
            e.ramGo = 12;
            Relier(e, Noeud.Memoire, Noeud.Stockage, Donnees, p.vitesseSsd);

            e = Ajouter(s, Tr.T("Le réveil"),
                Tr.T("Un appui sur une touche : le courant revient partout, le processeur retrouve la mémoire telle qu'il l'avait laissée. Une seconde au lieu d'un démarrage complet."));
            e.coeurs = Mathf.Min(4, p.cpu.coeurs);
            e.ramGo = 12;
            e.vramGo = 1;
            Relier(e, Noeud.Alimentation, Noeud.Processeur, Energie);
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie);
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.6f);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image);
            return s;
        }

        static Scenario Diffusion(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Diffuser sa partie en direct"), resume = Tr.T("Jouer et envoyer l'image en même temps à des spectateurs.") };
            bool nvidia = p.gpu.marque == "Nvidia";

            var e = Ajouter(s, Tr.T("Le jeu tourne comme d'habitude"),
                Tr.T("Le processeur fait vivre le monde du jeu, la carte graphique dessine les images. Rien ne change pour l'instant."));
            e.coeurs = Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = 14;
            e.vramGo = Mathf.Min(10, p.gpu.vramGo);
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.4f);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image, 1.4f);

            e = Ajouter(s, Tr.T("Chaque image est recopiée"),
                Tr.T("Le logiciel de diffusion récupère une copie de chaque image affichée, avant même qu'elle parte vers l'écran."));
            e.coeurs = Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = 16;
            e.vramGo = Mathf.Min(11, p.gpu.vramGo);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image, 1.4f);
            Relier(e, Noeud.CarteGraphique, Noeud.Memoire, Image, 1.2f);

            e = Ajouter(s, Tr.T("La puce d'encodage compresse la vidéo"),
                nvidia ? Tr.T("Ta carte graphique a une puce réservée à la compression vidéo : elle travaille à côté du jeu sans lui voler de puissance.")
                       : Tr.T("Ta carte graphique a sa propre puce de compression vidéo : le jeu ne perd que quelques images par seconde."));
            e.coeurs = Mathf.Min(8, p.cpu.coeurs);
            e.ramGo = 16;
            e.vramGo = Mathf.Min(11, p.gpu.vramGo);
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.5f);
            Relier(e, Noeud.CarteGraphique, Noeud.Memoire, Donnees, 1.2f);

            e = Ajouter(s, Tr.T("La vidéo part sur Internet"),
                Tr.T("Le processeur découpe la vidéo en petits paquets. La puce réseau de la carte mère les envoie : environ 6 mégabits par seconde, une goutte d'eau pour une connexion moderne."));
            e.coeurs = Mathf.Min(10, p.cpu.coeurs);
            e.ramGo = 16;
            e.vramGo = Mathf.Min(11, p.gpu.vramGo);
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees);
            Relier(e, Noeud.Processeur, Noeud.CarteMere, Donnees);
            if (p.cpu.coeurs <= 6)
                e.alerte = Tr.T("Avec {0} cœurs, le processeur jongle entre le jeu et la diffusion : laisse bien la compression à la carte graphique.", p.cpu.coeurs);
            return s;
        }

        static Scenario Copie(Pieces p)
        {
            bool dur = p.disque != null && p.disque.EstDisqueDur;
            var s = new Scenario { nom = Tr.T("Copier un gros dossier"), resume = Tr.T("200 Go de vidéos changent de disque : qui fixe la vitesse ?") };

            var e = Ajouter(s, Tr.T("Le système prépare la copie"),
                Tr.T("Le processeur liste les fichiers et réserve la place à l'arrivée. Il ne travaille presque pas pendant une copie."));
            e.coeurs = 1;
            e.ramGo = 6;
            Relier(e, Noeud.Processeur, Noeud.Stockage, Donnees, 0.6f);

            e = Ajouter(s, Tr.T("Les données passent par la mémoire vive"),
                Tr.T("Les fichiers sont lus par gros morceaux sur le SSD (jusqu'à {0} Go par seconde) et posés un instant en mémoire vive, comme sur un quai.", p.debitSsd));
            e.coeurs = 1;
            e.ramGo = 10;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, p.vitesseSsd);

            e = Ajouter(s, Tr.T("Les données sont écrites à l'arrivée"),
                dur ? Tr.T("Le disque dur écrit à environ {0} Mo/s seulement : ses plateaux tournent et sa tête se déplace. C'est lui qui fixe la vitesse de toute la copie.", p.disque.debitMo)
                    : p.disque != null ? Tr.T("Le second SSD SATA écrit à environ {0} Mo/s : moins vite que le NVMe, mais sans pièce mobile.", p.disque.debitMo)
                    : Tr.T("Sans second disque, la copie se fait sur le même SSD : il lit et écrit à la fois, chaque sens va un peu moins vite."));
            e.coeurs = 1;
            e.ramGo = 10;
            Relier(e, Noeud.Memoire, Noeud.Stockage, Donnees, dur ? 0.35f : 0.8f, dur);
            if (p.disque != null)
                e.liens[e.liens.Count - 1].liaison = new Debits.Liaison { nom = Tr.T("SATA, vers le second disque"), debit = Tr.T("{0} Go/s", (p.disque.debitMo / 1000f).ToString("0.##")) };
            if (dur)
                e.alerte = Tr.T("Goulot : 200 Go à {0} Mo/s, c'est environ {1} minutes, alors que le SSD pourrait tout lire en moins d'une minute.", p.disque.debitMo, Mathf.RoundToInt(200000f / p.disque.debitMo / 60f));

            e = Ajouter(s, Tr.T("La copie se termine"),
                Tr.T("Le système vérifie que tout est arrivé et libère la mémoire vive. Pour copier vite, c'est le disque le plus lent qu'il faut regarder."));
            e.coeurs = 1;
            e.ramGo = 6;
            Relier(e, Noeud.Stockage, Noeud.Processeur, Donnees, 0.6f);
            return s;
        }

        static Scenario Compilation(Pieces p)
        {
            var s = new Scenario { nom = Tr.T("Compiler un programme"), resume = Tr.T("Des milliers de fichiers de code deviennent un logiciel prêt à lancer.") };
            int minutes = Mathf.Max(1, Mathf.RoundToInt(40f / Mathf.Max(1, p.cpu.coeurs - p.cpu.coeursEconomes * 0.5f)));

            var e = Ajouter(s, Tr.T("Les fichiers de code sont lus"),
                Tr.T("Des milliers de petits fichiers texte sont lus sur le SSD. Pour des petits fichiers, c'est le temps de réponse du SSD qui compte plus que son débit."));
            e.coeurs = 2;
            e.ramGo = 8;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, p.vitesseSsd);

            e = Ajouter(s, Tr.T("Chaque cœur traduit un fichier"),
                Tr.T("Le compilateur traduit le code en instructions pour le processeur. Chaque fichier peut être traduit à part : les {0} cœurs travaillent tous en même temps.", p.cpu.coeurs));
            e.coeurs = p.cpu.coeurs;
            e.ramGo = Mathf.Min(24, p.ram.capaciteGo - 2);
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.6f);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees, 1.6f);
            Relier(e, Noeud.Alimentation, Noeud.Processeur, Energie, 1.5f);
            if (p.ram.capaciteGo < 32)
                e.alerte = Tr.T("Chaque cœur occupe environ 1 à 2 Go de mémoire vive : avec {0} Go, il faut en faire travailler moins à la fois.", p.ram.capaciteGo);

            e = Ajouter(s, Tr.T("Les morceaux sont assemblés"),
                Tr.T("Un seul cœur relie tous les morceaux traduits en un programme. Cette étape ne se partage pas : c'est la vitesse d'un cœur qui compte."));
            e.coeurs = 1;
            e.ramGo = 10;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees);

            e = Ajouter(s, Tr.T("Le programme est écrit"),
                Tr.T("Le logiciel terminé est écrit sur le SSD. Avec ce processeur, un gros projet se compile en environ {0} minutes.", minutes));
            e.coeurs = 1;
            e.ramGo = 6;
            Relier(e, Noeud.Memoire, Noeud.Stockage, Donnees, p.vitesseSsd);
            return s;
        }

        static Etape Ajouter(Scenario s, string titre, string texte)
        {
            var e = new Etape { titre = titre, texte = texte };
            s.etapes.Add(e);
            return e;
        }

        static void Relier(Etape e, Noeud de, Noeud vers, Color couleur, float debit = 1f, bool sature = false)
        {
            e.liens.Add(new Lien { de = de, vers = vers, couleur = couleur, debit = debit, sature = sature });
        }
    }
}
