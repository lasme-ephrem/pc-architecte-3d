using System.Collections.Generic;
using System.Linq;

namespace PCArchitecte
{
    // Donnees du simulateur : pieces disponibles et fiches pedagogiques.
    // Les prix sont indicatifs et servent seulement a comparer les configurations.
    public static class Catalogue
    {
        public static readonly List<Piece> Pieces = new List<Piece>
        {
            // ---------- Boitiers ----------
            new Piece { id = "boitier-mini", nom = "Mini-tour compacte", marque = "Générique", emplacement = Emplacement.Boitier, prix = 85,
                resume = "Petit et discret, mais peu de place : cartes mères micro-ATX seulement.",
                formatsAcceptes = "mATX", hauteur = 4.3f, longueurGpuMaxMm = 310, accepteRadiateur360 = false, teinte = Palette.Aluminium },
            new Piece { id = "boitier-moyen", nom = "Tour moyenne aérée", marque = "Générique", emplacement = Emplacement.Boitier, prix = 120,
                resume = "Le choix courant : façade grillagée, bon flux d'air, accepte presque tout.",
                formatsAcceptes = "ATX,mATX", hauteur = 4.7f, longueurGpuMaxMm = 400, accepteRadiateur360 = true, teinte = Palette.Aluminium },
            new Piece { id = "boitier-grand", nom = "Grande tour station de travail", marque = "Générique", emplacement = Emplacement.Boitier, prix = 220,
                resume = "Beaucoup de volume pour les très grosses cartes graphiques et le watercooling.",
                formatsAcceptes = "ATX,mATX", hauteur = 5.2f, longueurGpuMaxMm = 460, accepteRadiateur360 = true, teinte = Palette.Panneau },

            // ---------- Alimentations ----------
            new Piece { id = "alim-650", nom = "Alimentation 650 W Gold", marque = "Générique", emplacement = Emplacement.Alimentation, prix = 90,
                resume = "Suffisante pour une carte graphique de milieu de gamme.", puissanceW = 650, norme = "ATX 3.1", teinte = Palette.Graphite },
            new Piece { id = "alim-850", nom = "Alimentation 850 W Gold", marque = "Générique", emplacement = Emplacement.Alimentation, prix = 140,
                resume = "Le bon équilibre pour un PC gamer haut de gamme.", puissanceW = 850, norme = "ATX 3.1, câble 12V-2x6", teinte = Palette.Graphite },
            new Piece { id = "alim-1200", nom = "Alimentation 1200 W Platinum", marque = "Générique", emplacement = Emplacement.Alimentation, prix = 280,
                resume = "Pour les cartes graphiques les plus gourmandes, avec de la marge.", puissanceW = 1200, norme = "ATX 3.1, câble 12V-2x6", teinte = Palette.Graphite },

            // ---------- Cartes meres ----------
            new Piece { id = "cm-b850", nom = "Carte mère B850 micro-ATX", marque = "AMD AM5", emplacement = Emplacement.CarteMere, prix = 180,
                resume = "Compacte et abordable pour processeurs AMD Ryzen.", socket = "AM5", typeMemoire = "DDR5", format = "mATX", teinte = Palette.CarteMere },
            new Piece { id = "cm-x870e", nom = "Carte mère X870E ATX", marque = "AMD AM5", emplacement = Emplacement.CarteMere, prix = 350,
                resume = "Haut de gamme AMD : PCIe 5.0 pour la carte graphique et le SSD, USB4.", socket = "AM5", typeMemoire = "DDR5", format = "ATX", teinte = Palette.CarteMere },
            new Piece { id = "cm-z890", nom = "Carte mère Z890 ATX", marque = "Intel LGA1851", emplacement = Emplacement.CarteMere, prix = 320,
                resume = "Haut de gamme Intel pour processeurs Core Ultra série 200.", socket = "LGA1851", typeMemoire = "DDR5", format = "ATX", teinte = Palette.CarteMere },

            // ---------- Processeurs ----------
            new Piece { id = "cpu-9600x", nom = "AMD Ryzen 5 9600X", marque = "AMD", emplacement = Emplacement.Processeur, prix = 220,
                resume = "6 cœurs sobres : bon point de départ pour jouer.", socket = "AM5", coeurs = 6, cacheMo = 32, watts = 65, indiceJeu = 76, indiceCalcul = 42, teinte = Palette.Aluminium },
            new Piece { id = "cpu-9800x3d", nom = "AMD Ryzen 7 9800X3D", marque = "AMD", emplacement = Emplacement.Processeur, prix = 480,
                resume = "8 cœurs avec une énorme mémoire cache (3D V-Cache) : référence pour le jeu.", socket = "AM5", coeurs = 8, cacheMo = 96, watts = 120, indiceJeu = 98, indiceCalcul = 60, teinte = Palette.Aluminium },
            new Piece { id = "cpu-9950x3d", nom = "AMD Ryzen 9 9950X3D", marque = "AMD", emplacement = Emplacement.Processeur, prix = 700,
                resume = "16 cœurs : aussi à l'aise en jeu qu'en calcul lourd.", socket = "AM5", coeurs = 16, cacheMo = 128, watts = 170, indiceJeu = 97, indiceCalcul = 92, teinte = Palette.Aluminium },
            new Piece { id = "cpu-285k", nom = "Intel Core Ultra 9 285K", marque = "Intel", emplacement = Emplacement.Processeur, prix = 600,
                resume = "24 cœurs (8 rapides + 16 économes) : très fort en calcul, correct en jeu.", socket = "LGA1851", coeurs = 24, coeursEconomes = 16, cacheMo = 36, watts = 250, indiceJeu = 82, indiceCalcul = 90, teinte = Palette.Aluminium },

            // ---------- Refroidissement ----------
            new Piece { id = "refroid-tour", nom = "Ventirad tour simple", marque = "Générique", emplacement = Emplacement.Refroidissement, prix = 40,
                resume = "Un radiateur à ailettes et un ventilateur : simple et fiable.", dissipationW = 150, typeRefroidissement = TypeRefroidissement.Tour, teinte = Palette.Aluminium },
            new Piece { id = "refroid-double", nom = "Ventirad double tour", marque = "Générique", emplacement = Emplacement.Refroidissement, prix = 90,
                resume = "Deux radiateurs : refroidit les processeurs puissants sans liquide.", dissipationW = 220, typeRefroidissement = TypeRefroidissement.DoubleTour, teinte = Palette.Aluminium },
            new Piece { id = "refroid-aio", nom = "Watercooling tout-en-un 360 mm", marque = "Générique", emplacement = Emplacement.Refroidissement, prix = 150,
                resume = "Le liquide emporte la chaleur vers un grand radiateur en haut du boîtier.", dissipationW = 300, typeRefroidissement = TypeRefroidissement.Watercooling360, teinte = Palette.Graphite },

            // ---------- Memoire ----------
            new Piece { id = "ram-ddr4-32", nom = "32 Go DDR4 3200", marque = "Générique", emplacement = Emplacement.Memoire, prix = 110,
                resume = "Ancienne génération : ne rentre pas dans une carte mère DDR5.", capaciteGo = 32, barrettes = 2, typeMemoire = "DDR4", teinte = Palette.Erreur },
            new Piece { id = "ram-32", nom = "32 Go DDR5 6000", marque = "Générique", emplacement = Emplacement.Memoire, prix = 300,
                resume = "Le standard pour jouer en 2026.", capaciteGo = 32, barrettes = 2, typeMemoire = "DDR5", teinte = Palette.Accent },
            new Piece { id = "ram-64", nom = "64 Go DDR5 6000", marque = "Générique", emplacement = Emplacement.Memoire, prix = 600,
                resume = "Confortable pour l'IA locale, le montage vidéo et le multitâche.", capaciteGo = 64, barrettes = 2, typeMemoire = "DDR5", teinte = Palette.Accent },
            new Piece { id = "ram-128", nom = "128 Go DDR5 5600", marque = "Générique", emplacement = Emplacement.Memoire, prix = 1200,
                resume = "Pour charger de très gros modèles et jeux de données.", capaciteGo = 128, barrettes = 4, typeMemoire = "DDR5", teinte = Palette.Accent },

            // ---------- Stockage ----------
            new Piece { id = "ssd-1", nom = "SSD NVMe 1 To", marque = "Générique", emplacement = Emplacement.Stockage, prix = 90,
                resume = "Rapide et suffisant pour le système et quelques jeux.", capaciteGo = 1000, norme = "PCIe 4.0", teinte = Palette.Graphite },
            new Piece { id = "ssd-2", nom = "SSD NVMe 2 To", marque = "Générique", emplacement = Emplacement.Stockage, prix = 220,
                resume = "Très rapide : chargements courts et place pour une grosse ludothèque.", capaciteGo = 2000, norme = "PCIe 5.0", teinte = Palette.Graphite },
            new Piece { id = "ssd-4", nom = "SSD NVMe 4 To", marque = "Générique", emplacement = Emplacement.Stockage, prix = 380,
                resume = "De la place pour les modèles d'IA, qui pèsent des dizaines de Go chacun.", capaciteGo = 4000, norme = "PCIe 4.0", teinte = Palette.Graphite },

            // ---------- Cartes graphiques ----------
            new Piece { id = "gpu-5060ti", nom = "GeForce RTX 5060 Ti 16 Go", marque = "Nvidia", emplacement = Emplacement.CarteGraphique, prix = 450,
                resume = "Entrée de gamme avec beaucoup de mémoire vidéo : jeu en 1080p, petite IA.", vramGo = 16, coeursGraphiques = 4608, watts = 180, longueurMm = 250, indiceJeu = 42, teinte = Palette.Valide },
            new Piece { id = "gpu-9070xt", nom = "Radeon RX 9070 XT", marque = "AMD", emplacement = Emplacement.CarteGraphique, prix = 700,
                resume = "Très bon rapport performance/prix pour jouer en 1440p.", vramGo = 16, coeursGraphiques = 4096, watts = 304, longueurMm = 320, indiceJeu = 66, teinte = Palette.Erreur },
            new Piece { id = "gpu-5070ti", nom = "GeForce RTX 5070 Ti", marque = "Nvidia", emplacement = Emplacement.CarteGraphique, prix = 850,
                resume = "Jeu en 1440p et 4K avec ray tracing.", vramGo = 16, coeursGraphiques = 8960, watts = 300, longueurMm = 300, indiceJeu = 70, teinte = Palette.Valide },
            new Piece { id = "gpu-5080", nom = "GeForce RTX 5080", marque = "Nvidia", emplacement = Emplacement.CarteGraphique, prix = 1200,
                resume = "Haut de gamme pour la 4K.", vramGo = 16, coeursGraphiques = 10752, watts = 360, longueurMm = 305, indiceJeu = 82, teinte = Palette.Valide },
            new Piece { id = "gpu-5090", nom = "GeForce RTX 5090", marque = "Nvidia", emplacement = Emplacement.CarteGraphique, prix = 2300,
                resume = "La plus puissante : 32 Go de mémoire vidéo, idéale pour l'IA locale.", vramGo = 32, coeursGraphiques = 21760, watts = 575, longueurMm = 340, indiceJeu = 100, teinte = Palette.Valide },
        };

        public static IEnumerable<Piece> Pour(Emplacement e) => Pieces.Where(p => p.emplacement == e);

        public static Piece Trouver(string id) => Pieces.FirstOrDefault(p => p.id == id);

        // Les pieces sans lesquelles un PC ne demarre pas.
        public static bool Indispensable(Emplacement e) => e <= Emplacement.CarteGraphique;

        public static string Nom(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Boitier: return "Boîtier";
                case Emplacement.Alimentation: return "Alimentation";
                case Emplacement.CarteMere: return "Carte mère";
                case Emplacement.Processeur: return "Processeur";
                case Emplacement.Refroidissement: return "Refroidissement";
                case Emplacement.Memoire: return "Mémoire vive";
                case Emplacement.Stockage: return "Stockage";
                case Emplacement.CarteGraphique: return "Carte graphique";
            }
            return e.ToString();
        }

        // Fiche pedagogique : a quoi sert la piece, et ce qu'il faut regarder en 2026.
        public static string Role(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Boitier:
                    return "Le boîtier tient toutes les pièces et guide l'air : frais par l'avant, chaud par l'arrière et le haut. "
                         + "Vérifie le format de carte mère accepté et la longueur maximale de carte graphique.";
                case Emplacement.Alimentation:
                    return "L'alimentation transforme le courant de la prise (230 V) en basses tensions pour les composants. "
                         + "Additionne la consommation du processeur et de la carte graphique, puis garde environ 20 % de marge. "
                         + "La norme ATX 3.1 apporte le câble 12V-2x6 des cartes graphiques récentes.";
                case Emplacement.CarteMere:
                    return "La carte mère relie tout : processeur, mémoire, carte graphique et stockage dialoguent par ses pistes. "
                         + "Son socket décide quels processeurs elle accepte (AM5 pour AMD, LGA1851 pour Intel) et elle impose le type de mémoire.";
                case Emplacement.Processeur:
                    return "Le processeur exécute les instructions des programmes. Plus de cœurs aide le calcul en parallèle ; "
                         + "une grande mémoire cache (3D V-Cache) aide surtout les jeux. Il doit avoir le même socket que la carte mère.";
                case Emplacement.Refroidissement:
                    return "Presque toute l'électricité consommée par le processeur devient de la chaleur. "
                         + "Le refroidisseur doit pouvoir évacuer au moins autant de watts que le processeur en consomme, sinon celui-ci ralentit pour se protéger.";
                case Emplacement.Memoire:
                    return "La mémoire vive garde les données des programmes ouverts ; elle se vide à l'extinction. "
                         + "En 2026 le standard est la DDR5 : 32 Go pour jouer, 64 Go ou plus pour l'IA. Deux barrettes travaillent en double canal, plus rapide qu'une seule.";
                case Emplacement.Stockage:
                    return "Le SSD conserve le système, les jeux et les fichiers même éteint. "
                         + "Un SSD NVMe se visse à plat sur la carte mère (emplacement M.2) et communique en PCIe : la version 5.0 double le débit de la 4.0.";
                case Emplacement.CarteGraphique:
                    return "La carte graphique contient des milliers de petits cœurs qui calculent en parallèle : parfait pour l'image et pour l'IA. "
                         + "Sa mémoire vidéo (VRAM) est décisive en IA : un modèle doit y tenir en entier pour tourner vite.";
            }
            return "";
        }
    }
}
