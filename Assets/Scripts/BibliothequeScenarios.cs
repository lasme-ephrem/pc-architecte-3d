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
            var alim = c.Obtenir(Emplacement.Alimentation);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);

            bool pcie5 = ssd.norme.Contains("5.0");
            int debitSsd = pcie5 ? 14 : 7;           // Go par seconde, ordre de grandeur en lecture
            float vitesseSsd = pcie5 ? 1.5f : 0.9f;

            return new List<Scenario>
            {
                Demarrage(alim, cpu, ssd, debitSsd, vitesseSsd),
                Jeu(cpu, ram, ssd, gpu, debitSsd, vitesseSsd),
                UneImage(cpu, gpu),
                IALocale(cpu, ram, ssd, gpu, vitesseSsd),
            };
        }

        static Scenario Demarrage(Piece alim, Piece cpu, Piece ssd, int debitSsd, float vitesseSsd)
        {
            var s = new Scenario { nom = "Démarrer le PC", resume = "De l'appui sur le bouton jusqu'au bureau affiché." };

            var e = Ajouter(s, "Le courant arrive",
                $"L'alimentation ({alim.puissanceW} W) transforme le courant de la prise en basses tensions. Chaque pièce reçoit la sienne par un câble.");
            Relier(e, Noeud.Alimentation, Noeud.CarteMere, Energie);
            Relier(e, Noeud.Alimentation, Noeud.Processeur, Energie);
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie);

            e = Ajouter(s, "Le micrologiciel se réveille",
                "Une petite puce de la carte mère contient le micrologiciel (UEFI). Le processeur le lit en premier : il vérifie que la mémoire, le SSD et la carte graphique répondent.");
            e.coeurs = 1;
            Relier(e, Noeud.CarteMere, Noeud.Processeur, Donnees);

            e = Ajouter(s, "Le système est chargé",
                $"Le système d'exploitation est copié du SSD vers la mémoire vive. Ton SSD ({ssd.norme}) lit jusqu'à environ {debitSsd} Go par seconde.");
            e.coeurs = 2;
            e.ramGo = 6;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, vitesseSsd);

            e = Ajouter(s, "Le processeur exécute",
                "Le processeur va chercher ses instructions dans la mémoire vive, des milliards de fois par seconde. C'est pour cela qu'elle doit être rapide et tout près de lui.");
            e.coeurs = Mathf.Min(4, cpu.coeurs);
            e.ramGo = 6;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.6f);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees, 1.6f);

            e = Ajouter(s, "Le bureau s'affiche",
                "Le processeur décrit le bureau à la carte graphique. Elle calcule la couleur de chaque pixel et envoie l'image à l'écran.");
            e.coeurs = 2;
            e.ramGo = 6;
            e.vramGo = 1;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image);
            return s;
        }

        static Scenario Jeu(Piece cpu, Piece ram, Piece ssd, Piece gpu, int debitSsd, float vitesseSsd)
        {
            var s = new Scenario { nom = "Charger un jeu", resume = "Du clic sur « Jouer » jusqu'aux images qui défilent." };
            int coeursJeu = Mathf.Min(8, cpu.coeurs);
            const float ramJeu = 16f, vramJeu = 10f;

            var e = Ajouter(s, "Lecture sur le SSD",
                $"Un gros jeu pèse plus de 100 Go, mais seul le niveau en cours est lu. À environ {debitSsd} Go par seconde, c'est le SSD qui fixe la durée du chargement.");
            e.coeurs = 2;
            e.ramGo = 10;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, vitesseSsd);

            e = Ajouter(s, "Le processeur prépare les données",
                $"Les fichiers du jeu sont compressés. Le processeur les décompresse en mémoire vive : ses {cpu.coeurs} cœurs se partagent le travail.");
            e.coeurs = cpu.coeurs;
            e.ramGo = ramJeu;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.4f);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees, 1.4f);
            if (ram.capaciteGo < ramJeu)
                e.alerte = $"Le jeu demande {ramJeu:0} Go de mémoire vive, tu en as {ram.capaciteGo} : le surplus retourne sur le SSD, bien plus lent.";

            e = Ajouter(s, "Les textures partent en mémoire vidéo",
                "Les images qui habillent les objets (textures) sont copiées dans la mémoire de la carte graphique, par le port PCIe de la carte mère.");
            e.coeurs = 4;
            e.ramGo = ramJeu;
            e.vramGo = vramJeu;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees);
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.3f);

            e = Ajouter(s, "La boucle de jeu",
                "Des dizaines de fois par seconde : le processeur calcule ce qui se passe (déplacements, collisions), puis la carte graphique dessine l'image.");
            e.coeurs = coeursJeu;
            e.ramGo = ramJeu;
            e.vramGo = vramJeu;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees, 1.6f);
            bool processeurLimite = cpu.indiceJeu < gpu.indiceJeu - 15;
            bool carteLimite = gpu.indiceJeu < 50;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.6f, processeurLimite);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image, 1.6f, carteLimite && !processeurLimite);
            if (processeurLimite)
                e.alerte = $"Goulot : le {cpu.nom} n'envoie pas ses ordres assez vite, la {gpu.nom} attend. Les images par seconde sont limitées par le processeur.";
            else if (carteLimite)
                e.alerte = $"La {gpu.nom} est la pièce qui limite : pour garder un jeu fluide, il faudra baisser la définition ou les détails.";
            return s;
        }

        static Scenario UneImage(Piece cpu, Piece gpu)
        {
            var s = new Scenario { nom = "Afficher une image", resume = "Le trajet d'une seule image, au ralenti." };

            var e = Ajouter(s, "Le processeur calcule la scène",
                "Où sont les personnages ? Qu'est-ce qui a bougé depuis l'image précédente ? Le processeur met à jour le monde du jeu.");
            e.coeurs = Mathf.Min(6, cpu.coeurs);
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.Memoire, Noeud.Processeur, Donnees);
            Relier(e, Noeud.Processeur, Noeud.Memoire, Donnees);

            e = Ajouter(s, "Les ordres de dessin",
                "Il envoie à la carte graphique une liste d'ordres : « dessine cet objet ici, avec cette texture, éclairé ainsi ».");
            e.coeurs = 2;
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees, 1.4f);

            e = Ajouter(s, "Des milliers de cœurs en parallèle",
                $"La carte graphique calcule tous les pixels en même temps, chacun sur un de ses petits cœurs. C'est son moment le plus gourmand : jusqu'à {gpu.watts} W.");
            e.coeurs = 1;
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.8f);

            e = Ajouter(s, "Vers l'écran",
                "L'image terminée part par le câble vidéo. À 60 images par seconde, tout ce trajet dure moins de 17 millièmes de seconde.");
            e.coeurs = 1;
            e.ramGo = 16;
            e.vramGo = 10;
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image, 1.6f);
            return s;
        }

        static Scenario IALocale(Piece cpu, Piece ram, Piece ssd, Piece gpu, float vitesseSsd)
        {
            var s = new Scenario { nom = "Faire répondre une IA", resume = $"Un modèle de langage de {TailleModeleGo:0} Go tourne sur ta machine, sans Internet." };
            float deborde = Mathf.Max(0f, TailleModeleGo - gpu.vramGo);
            bool tientEnVram = deborde <= 0f;
            float ramChargement = TailleModeleGo + 4f;
            float ramEnCalcul = tientEnVram ? 6f : deborde + 6f;

            var e = Ajouter(s, "Le modèle est lu sur le SSD",
                $"Un modèle d'IA est un énorme tableau de nombres. Ses {TailleModeleGo:0} Go sont d'abord lus sur le SSD et posés en mémoire vive.");
            e.coeurs = 2;
            e.ramGo = ramChargement;
            bool ramPleine = ram.capaciteGo < ramChargement;
            Relier(e, Noeud.Stockage, Noeud.Memoire, Donnees, vitesseSsd, ramPleine);
            if (ramPleine)
                e.alerte = $"Il faut {ramChargement:0} Go de mémoire vive pour préparer ce modèle, tu en as {ram.capaciteGo} : le chargement sera très lent.";

            e = Ajouter(s, "Copie en mémoire vidéo",
                "Le modèle est recopié dans la mémoire de la carte graphique, là où ses milliers de cœurs peuvent le lire directement.");
            e.coeurs = 2;
            e.ramGo = ramEnCalcul;
            e.vramGo = TailleModeleGo;
            Relier(e, Noeud.Memoire, Noeud.CarteGraphique, Donnees, 1.2f, !tientEnVram);
            if (!tientEnVram)
                e.alerte = $"Le modèle ({TailleModeleGo:0} Go) ne tient pas dans {gpu.vramGo} Go de mémoire vidéo : {deborde:0} Go restent en mémoire vive.";

            e = Ajouter(s, "Ta question devient des nombres",
                "Le processeur découpe ta phrase en petits morceaux (des jetons) et remplace chacun par un nombre, puis les envoie à la carte graphique.");
            e.coeurs = 2;
            e.ramGo = ramEnCalcul;
            e.vramGo = TailleModeleGo;
            Relier(e, Noeud.Processeur, Noeud.CarteGraphique, Donnees);

            e = Ajouter(s, "La carte graphique calcule",
                "Pour chaque mot de la réponse, tout le modèle est parcouru d'un bout à l'autre. "
                + (tientEnVram ? "Tout est en mémoire vidéo : la réponse arrive vite."
                               : "Une partie du modèle est restée en mémoire vive : les données font l'aller-retour à chaque mot."));
            e.coeurs = tientEnVram ? 1 : Mathf.Min(8, cpu.coeurs);
            e.ramGo = ramEnCalcul;
            e.vramGo = TailleModeleGo;
            Relier(e, Noeud.Alimentation, Noeud.CarteGraphique, Energie, 1.8f);
            if (!tientEnVram)
            {
                Relier(e, Noeud.Memoire, Noeud.CarteGraphique, Donnees, 1f, true);
                Relier(e, Noeud.CarteGraphique, Noeud.Memoire, Donnees, 1f, true);
                e.alerte = "Goulot : la mémoire vidéo est trop petite pour ce modèle. La réponse s'écrit plusieurs fois plus lentement.";
            }

            e = Ajouter(s, "La réponse s'écrit",
                "Chaque mot calculé repart vers le processeur, qui le retransforme en texte et l'affiche. C'est pour cela que la réponse apparaît mot à mot.");
            e.coeurs = 2;
            e.ramGo = ramEnCalcul;
            e.vramGo = TailleModeleGo;
            Relier(e, Noeud.CarteGraphique, Noeud.Processeur, Donnees, tientEnVram ? 1.5f : 0.5f, !tientEnVram);
            Relier(e, Noeud.CarteGraphique, Noeud.Ecran, Image);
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
