using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    // Donnees du simulateur : pieces disponibles et fiches pedagogiques.
    // Chaque piece est decrite ici par son genre et ses regles de jeu (indices de performance regles a la main) ;
    // sa reference reelle et son prix constate viennent des releves (References, Resources/Donnees/references.txt).
    // Toute piece d'une forme nouvelle doit avoir son modele dans Outils/generer_modeles.py.
    public static class Catalogue
    {
        public static readonly List<Piece> Pieces = Construire();

        static List<Piece> Construire()
        {
            var l = new List<Piece>();

            // ---------- Boitiers : id, nom, prix, resume, formats, hauteur, facade pleine, gpu max, radiateur max, ventirad max, baies, aeration, bruit, teinte
            void Boitier(string id, string nom, int prix, string resume, string formats, float h, bool plein, int gpu, int rad, int ventirad, int baies, int flux, int bruit, Color teinte) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Boitier, prix = prix, resume = resume, formatsAcceptes = formats,
                    hauteur = h, facadePleine = plein, longueurGpuMaxMm = gpu, radiateurMaxMm = rad, hauteurRefroidMaxMm = ventirad, baies35 = baies, fluxAir = flux, bruitDb = bruit, teinte = teinte });
            Boitier("boitier-mini", "Mini-tour compacte", 85, "Petite et discrète, mais peu de place : cartes mères micro-ATX, ventirads bas, cartes graphiques courtes.", "mATX", 4.3f, false, 310, 240, 150, 0, 45, 30, Palette.Aluminium);
            Boitier("boitier-mini-aere", "Mini-tour aérée", 95, "Format réduit mais façade grillagée : un bon compromis pour un PC compact.", "mATX", 4.3f, false, 330, 240, 165, 1, 65, 32, Palette.Graphite);
            Boitier("boitier-moyen", "Tour moyenne aérée", 120, "Le choix courant : façade grillagée, bon flux d'air, accepte presque tout.", "ATX,mATX", 4.7f, false, 400, 360, 170, 2, 80, 34, Palette.Aluminium);
            Boitier("boitier-silence", "Tour moyenne silencieuse", 140, "Façade pleine et panneaux isolés : très discrète, mais l'air entre moins bien.", "ATX,mATX", 4.7f, true, 380, 360, 165, 2, 50, 26, Palette.Panneau);
            Boitier("boitier-vitre", "Tour moyenne vitrée", 160, "Pensée pour montrer les pièces et leurs lumières, avec une aération correcte.", "ATX,mATX", 4.7f, false, 400, 360, 170, 2, 70, 33, Palette.Graphite);
            Boitier("boitier-grand", "Grande tour station de travail", 220, "Beaucoup de volume pour les très grosses cartes graphiques et le watercooling.", "ATX,mATX", 5.2f, false, 460, 420, 190, 4, 90, 36, Palette.Panneau);
            Boitier("boitier-grand-silence", "Grande tour silencieuse", 250, "Le volume d'une station de travail, la discrétion en plus.", "ATX,mATX", 5.2f, true, 440, 420, 185, 4, 65, 27, Palette.Aluminium);

            // ---------- Alimentations
            void Alim(string id, int w, string certif, int prix, string resume, int bruit) =>
                l.Add(new Piece { id = id, nom = string.Format("Alimentation {0} W {1}", w, certif), marque = "Générique", emplacement = Emplacement.Alimentation, prix = prix, resume = resume,
                    puissanceW = w, certification = certif, bruitDb = bruit, teinte = Palette.Graphite });
            Alim("alim-550", 550, "Bronze", 60, "Pour un PC de bureau ou une petite carte graphique.", 28);
            Alim("alim-650", 650, "Gold", 90, "Suffisante pour une carte graphique de milieu de gamme.", 26);
            Alim("alim-750", 750, "Gold", 115, "Un peu de marge pour une carte graphique performante.", 25);
            Alim("alim-850", 850, "Gold", 140, "Le bon équilibre pour un PC gamer haut de gamme.", 24);
            Alim("alim-1000", 1000, "Gold", 190, "Recommandée pour les cartes graphiques les plus puissantes.", 24);
            Alim("alim-1200", 1200, "Platinum", 280, "Pour les cartes graphiques les plus gourmandes, avec de la marge.", 22);
            Alim("alim-1600", 1600, "Titanium", 480, "Démesurée pour un seul PC : pensée pour les stations de calcul.", 22);

            // ---------- Cartes meres
            void Carte(string id, string nom, string marque, int prix, string resume, string socket, string format, int pcie, bool wifi) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteMere, prix = prix, resume = resume, socket = socket,
                    typeMemoire = "DDR5", format = format, generationPcie = pcie, wifi = wifi, teinte = Palette.CarteMere });
            Carte("cm-b650", "Carte mère B650 micro-ATX", "AMD AM5", 130, "L'entrée de gamme AMD : l'essentiel, sans Wi-Fi ni PCIe 5.0.", "AM5", "mATX", 4, false);
            Carte("cm-b850", "Carte mère B850 micro-ATX", "AMD AM5", 180, "Compacte et abordable pour processeurs AMD Ryzen, Wi-Fi inclus.", "AM5", "mATX", 5, true);
            Carte("cm-b850-atx", "Carte mère B850 ATX", "AMD AM5", 220, "Le milieu de gamme AMD au grand format : plus de ports d'extension.", "AM5", "ATX", 5, true);
            Carte("cm-x870", "Carte mère X870 ATX", "AMD AM5", 280, "Haut de gamme AMD avec USB4 et PCIe 5.0.", "AM5", "ATX", 5, true);
            Carte("cm-x870e", "Carte mère X870E ATX", "AMD AM5", 350, "Le sommet AMD : PCIe 5.0 pour la carte graphique et le SSD, alimentation renforcée.", "AM5", "ATX", 5, true);
            Carte("cm-b860", "Carte mère B860 micro-ATX", "Intel LGA1851", 170, "Compacte pour processeurs Intel Core Ultra série 200.", "LGA1851", "mATX", 5, true);
            Carte("cm-b860-atx", "Carte mère B860 ATX", "Intel LGA1851", 210, "Le milieu de gamme Intel au grand format.", "LGA1851", "ATX", 5, true);
            Carte("cm-z890", "Carte mère Z890 ATX", "Intel LGA1851", 320, "Haut de gamme Intel pour processeurs Core Ultra série 200.", "LGA1851", "ATX", 5, true);

            // ---------- Processeurs
            void Cpu(string id, string nom, string marque, int prix, string resume, string socket, int coeurs, int economes, int cache, int watts, int jeu, int calcul) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.Processeur, prix = prix, resume = resume, socket = socket, coeurs = coeurs,
                    coeursEconomes = economes, cacheMo = cache, watts = watts, indiceJeu = jeu, indiceCalcul = calcul, teinte = Palette.Aluminium });
            Cpu("cpu-7600", "AMD Ryzen 5 7600", "AMD", 190, "6 cœurs de la génération précédente : le moins cher pour débuter sur AM5.", "AM5", 6, 0, 32, 65, 70, 38);
            Cpu("cpu-9600x", "AMD Ryzen 5 9600X", "AMD", 220, "6 cœurs sobres : bon point de départ pour jouer.", "AM5", 6, 0, 32, 65, 76, 42);
            Cpu("cpu-9700x", "AMD Ryzen 7 9700X", "AMD", 330, "8 cœurs qui chauffent peu : polyvalent.", "AM5", 8, 0, 32, 65, 80, 55);
            Cpu("cpu-7800x3d", "AMD Ryzen 7 7800X3D", "AMD", 380, "L'ancienne référence du jeu, toujours excellente grâce à son grand cache.", "AM5", 8, 0, 96, 120, 93, 52);
            Cpu("cpu-9800x3d", "AMD Ryzen 7 9800X3D", "AMD", 480, "8 cœurs avec une énorme mémoire cache (3D V-Cache) : référence pour le jeu.", "AM5", 8, 0, 96, 120, 98, 60);
            Cpu("cpu-9900x", "AMD Ryzen 9 9900X", "AMD", 400, "12 cœurs pour le travail lourd, corrects en jeu.", "AM5", 12, 0, 64, 120, 82, 75);
            Cpu("cpu-9950x", "AMD Ryzen 9 9950X", "AMD", 560, "16 cœurs : le plus rapide en calcul, sans le grand cache du jeu.", "AM5", 16, 0, 64, 170, 84, 95);
            Cpu("cpu-9950x3d", "AMD Ryzen 9 9950X3D", "AMD", 700, "16 cœurs : aussi à l'aise en jeu qu'en calcul lourd.", "AM5", 16, 0, 128, 170, 97, 92);
            Cpu("cpu-245k", "Intel Core Ultra 5 245K", "Intel", 280, "14 cœurs (6 rapides + 8 économes) : polyvalent et abordable.", "LGA1851", 14, 8, 24, 160, 74, 62);
            Cpu("cpu-265k", "Intel Core Ultra 7 265K", "Intel", 380, "20 cœurs (8 rapides + 12 économes) : solide en calcul.", "LGA1851", 20, 12, 30, 250, 80, 82);
            Cpu("cpu-285k", "Intel Core Ultra 9 285K", "Intel", 600, "24 cœurs (8 rapides + 16 économes) : très fort en calcul, correct en jeu.", "LGA1851", 24, 16, 36, 250, 82, 90);

            // ---------- Refroidissement
            void Ventirad(string id, string nom, int prix, string resume, TypeRefroidissement type, int dissipe, int hauteurMm, int bruit) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Refroidissement, prix = prix, resume = resume, typeRefroidissement = type,
                    dissipationW = dissipe, hauteurMm = hauteurMm, bruitDb = bruit, teinte = Palette.Aluminium });
            void Aio(string id, int radiateur, int prix, string resume, int dissipe, int bruit) =>
                l.Add(new Piece { id = id, nom = string.Format("Watercooling tout-en-un {0} mm", radiateur), marque = "Générique", emplacement = Emplacement.Refroidissement, prix = prix, resume = resume,
                    typeRefroidissement = TypeRefroidissement.Watercooling, dissipationW = dissipe, radiateurMm = radiateur, bruitDb = bruit, teinte = Palette.Graphite });
            Ventirad("refroid-bas", "Ventirad bas profil", 35, "Très plat, pour les petits boîtiers et les processeurs sobres.", TypeRefroidissement.BasProfil, 95, 65, 36);
            Ventirad("refroid-tour", "Ventirad tour simple", 40, "Un radiateur à ailettes et un ventilateur : simple et fiable.", TypeRefroidissement.Tour, 150, 155, 32);
            Ventirad("refroid-tour-plus", "Ventirad tour performant", 60, "Une tour plus dense, avec un ventilateur plus silencieux.", TypeRefroidissement.Tour, 180, 158, 30);
            Ventirad("refroid-double", "Ventirad double tour", 90, "Deux radiateurs : refroidit les processeurs puissants sans liquide.", TypeRefroidissement.DoubleTour, 220, 165, 31);
            Aio("refroid-aio240", 240, 100, "Le liquide emporte la chaleur vers un radiateur à deux ventilateurs : entre dans les petits boîtiers.", 220, 34);
            Aio("refroid-aio", 360, 150, "Un grand radiateur à trois ventilateurs en haut du boîtier.", 300, 32);
            Aio("refroid-aio420", 420, 200, "Le plus grand radiateur : réservé aux grandes tours.", 340, 30);

            // ---------- Memoire
            void Ram(string id, int go, int barrettes, string type, int frequence, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = string.Format("{0} Go {1} {2}", go, type, frequence), marque = "Générique", emplacement = Emplacement.Memoire, prix = prix, resume = resume,
                    capaciteGo = go, barrettes = barrettes, typeMemoire = type, frequence = frequence, teinte = type == "DDR4" ? Palette.Erreur : Palette.Accent });
            Ram("ram-16", 16, 2, "DDR5", 5600, 150, "Le minimum en 2026 : suffisant pour la bureautique, juste pour jouer.");
            Ram("ram-ddr4-32", 32, 2, "DDR4", 3200, 110, "Ancienne génération : ne rentre pas dans une carte mère DDR5.");
            Ram("ram-32", 32, 2, "DDR5", 6000, 300, "Le standard pour jouer en 2026.");
            Ram("ram-48", 48, 2, "DDR5", 6000, 450, "Un entre-deux apparu avec la DDR5 : de la marge sans passer à 64 Go.");
            Ram("ram-64", 64, 2, "DDR5", 6000, 600, "Confortable pour l'IA locale, le montage vidéo et le multitâche.");
            Ram("ram-96", 96, 2, "DDR5", 5600, 900, "Deux grosses barrettes pour les modèles d'IA volumineux.");
            Ram("ram-128", 128, 4, "DDR5", 5600, 1200, "Pour charger de très gros modèles et jeux de données.");
            Ram("ram-192", 192, 4, "DDR5", 5200, 1800, "Le maximum d'une carte mère grand public : station de calcul.");

            // ---------- Stockage principal (SSD NVMe)
            void Ssd(string id, int go, int pcie, int debit, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = string.Format("SSD NVMe {0}", go >= 1000 ? (go / 1000) + " To" : go + " Go") + (pcie == 5 ? " PCIe 5.0" : ""), marque = "Générique", emplacement = Emplacement.Stockage,
                    prix = prix, resume = resume, capaciteGo = go, generationPcie = pcie, norme = "PCIe " + pcie + ".0", debitMo = debit, teinte = Palette.Graphite });
            Ssd("ssd-500", 500, 4, 5000, 60, "Le système et quelques logiciels, pas plus.");
            Ssd("ssd-1", 1000, 4, 7000, 90, "Rapide et suffisant pour le système et quelques jeux.");
            Ssd("ssd-2-pcie4", 2000, 4, 7000, 170, "De la place pour une ludothèque, à un prix raisonnable.");
            Ssd("ssd-2", 2000, 5, 14000, 220, "Très rapide : chargements courts et place pour une grosse ludothèque.");
            Ssd("ssd-4", 4000, 4, 7000, 380, "De la place pour les modèles d'IA, qui pèsent des dizaines de Go chacun.");
            Ssd("ssd-4-pcie5", 4000, 5, 14000, 480, "La capacité et le débit maximal.");
            Ssd("ssd-8", 8000, 4, 7000, 800, "Une bibliothèque entière de jeux ou de modèles sur un seul SSD.");

            // ---------- Cartes graphiques
            void Gpu(string id, string nom, string marque, int prix, string resume, int vram, int watts, int mm, int jeu, int ia, int coeursGpu, int bruit, Color teinte) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteGraphique, prix = prix, resume = resume, vramGo = vram, watts = watts,
                    longueurMm = mm, indiceJeu = jeu, indiceIA = ia, coeursGraphiques = coeursGpu, bruitDb = bruit, teinte = teinte });
            Gpu("gpu-b580", "Intel Arc B580", "Intel", 280, "La carte abordable d'Intel : 12 Go de mémoire vidéo pour jouer en 1080p.", 12, 190, 270, 36, 25, 0, 33, Palette.Accent);
            Gpu("gpu-5060", "GeForce RTX 5060", "Nvidia", 320, "L'entrée de gamme Nvidia : 8 Go seulement, vite limitants.", 8, 145, 220, 38, 25, 3840, 30, Palette.Valide);
            Gpu("gpu-9060xt", "Radeon RX 9060 XT 16 Go", "AMD", 380, "Beaucoup de mémoire vidéo pour son prix.", 16, 160, 240, 40, 30, 0, 31, Palette.Erreur);
            Gpu("gpu-5060ti", "GeForce RTX 5060 Ti 16 Go", "Nvidia", 450, "Entrée de gamme avec beaucoup de mémoire vidéo : jeu en 1080p, petite IA.", 16, 180, 250, 42, 40, 4608, 31, Palette.Valide);
            Gpu("gpu-5070", "GeForce RTX 5070", "Nvidia", 600, "Très à l'aise en 1440p, mais 12 Go de mémoire vidéo.", 12, 250, 270, 55, 45, 6144, 33, Palette.Valide);
            Gpu("gpu-9070", "Radeon RX 9070", "AMD", 620, "Sobre et efficace en 1440p.", 16, 220, 300, 60, 42, 3584, 32, Palette.Erreur);
            Gpu("gpu-9070xt", "Radeon RX 9070 XT", "AMD", 700, "Très bon rapport performance/prix pour jouer en 1440p.", 16, 304, 320, 66, 45, 4096, 35, Palette.Erreur);
            Gpu("gpu-7900xtx", "Radeon RX 7900 XTX", "AMD", 900, "Génération précédente, mais 24 Go de mémoire vidéo.", 24, 355, 330, 72, 55, 6144, 38, Palette.Erreur);
            Gpu("gpu-5070ti", "GeForce RTX 5070 Ti", "Nvidia", 850, "Jeu en 1440p et 4K avec ray tracing.", 16, 300, 300, 70, 60, 8960, 34, Palette.Valide);
            Gpu("gpu-5080", "GeForce RTX 5080", "Nvidia", 1200, "Haut de gamme pour la 4K.", 16, 360, 305, 82, 68, 10752, 36, Palette.Valide);
            Gpu("gpu-4090", "GeForce RTX 4090", "Nvidia", 1900, "L'ancien sommet : 24 Go de mémoire vidéo, encore redoutable.", 24, 450, 340, 88, 85, 16384, 39, Palette.Valide);
            Gpu("gpu-5090", "GeForce RTX 5090", "Nvidia", 2300, "La plus puissante : 32 Go de mémoire vidéo, idéale pour l'IA locale.", 32, 575, 340, 100, 100, 21760, 40, Palette.Valide);

            // ---------- Stockage secondaire
            void Disque(string id, string nom, int go, string norme, int debit, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.StockageSecondaire, prix = prix, resume = resume, capaciteGo = go, norme = norme,
                    debitMo = debit, teinte = Palette.Aluminium });
            Disque("hdd-4", "Disque dur 4 To", 4000, "SATA, 7200 tr/min", 220, 100, "Des plateaux qui tournent : lent, mais beaucoup de place pour pas cher.");
            Disque("hdd-12", "Disque dur 12 To", 12000, "SATA, 7200 tr/min", 260, 250, "Pour archiver vidéos, sauvegardes et jeux de données.");
            Disque("hdd-20", "Disque dur 20 To", 20000, "SATA, 7200 tr/min", 280, 400, "Une archive géante dans un seul disque.");
            Disque("ssd-sata-2", "SSD SATA 2 To", 2000, "SATA", 550, 150, "Un second SSD, plus lent qu'un NVMe mais sans aucun bruit.");

            // ---------- Ventilation
            void Ventilos(string id, string nom, int nombre, int flux, int bruit, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Ventilation, prix = prix, resume = resume, ventilateurs = nombre, fluxAir = flux,
                    bruitDb = bruit, teinte = Palette.Graphite });
            Ventilos("ventilos-2", "2 ventilateurs en haut", 2, 12, 30, 25, "Deux extracteurs sous le dessus du boîtier : l'air chaud sort plus vite.");
            Ventilos("ventilos-3-silence", "3 ventilateurs silencieux en haut", 3, 15, 24, 45, "Trois extracteurs qui tournent lentement : presque inaudibles.");
            Ventilos("ventilos-3-perf", "3 ventilateurs hautes performances en haut", 3, 22, 36, 40, "Beaucoup d'air brassé, mais ça s'entend.");

            // ---------- Reseau
            l.Add(new Piece { id = "wifi-7", nom = "Carte Wi-Fi 7", marque = "Générique", emplacement = Emplacement.Reseau, prix = 50, wifi = true, norme = "Wi-Fi 7 + Bluetooth",
                resume = "Ajoute le Wi-Fi à une carte mère qui n'en a pas.", teinte = Palette.CarteMere });
            l.Add(new Piece { id = "reseau-10g", nom = "Carte réseau 10 Gbit/s", marque = "Générique", emplacement = Emplacement.Reseau, prix = 110, wifi = false, norme = "Ethernet 10 Gbit/s",
                resume = "Dix fois le débit d'une prise réseau ordinaire : utile avec un serveur de fichiers.", teinte = Palette.CarteMere });

            // ---------- Ecrans
            void Ecran(string id, string nom, int pouces, string definition, int hz, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Ecran, prix = prix, resume = resume, pouces = pouces, definition = definition,
                    hertz = hz, teinte = Palette.Graphite });
            Ecran("ecran-24-60", "Écran 24 pouces 1080p 60 Hz", 24, "1080p", 60, 110, "Un écran de bureau : aucune carte graphique ne s'y exprime vraiment.");
            Ecran("ecran-24-144", "Écran 24 pouces 1080p 144 Hz", 24, "1080p", 144, 150, "Le classique du jeu compétitif.");
            Ecran("ecran-27-165", "Écran 27 pouces 1440p 165 Hz", 27, "1440p", 165, 280, "Le meilleur équilibre en 2026 : plus fin, toujours fluide.");
            Ecran("ecran-27-4k", "Écran 27 pouces 4K 60 Hz", 27, "4K", 60, 320, "Très fin pour le travail et la vidéo, limité à 60 images par seconde.");
            Ecran("ecran-27-360", "Écran 27 pouces 1440p 360 Hz OLED", 27, "1440p", 360, 800, "Dalle OLED ultra-rapide : pour qui cherche la fluidité absolue.");
            Ecran("ecran-32-4k", "Écran 32 pouces 4K 144 Hz", 32, "4K", 144, 650, "La 4K fluide : demande une carte graphique haut de gamme.");
            Ecran("ecran-34-uw", "Écran 34 pouces ultralarge 1440p 144 Hz", 34, "1440p ultralarge", 144, 480, "Une image panoramique qui remplit le champ de vision.");

            CatalogueEtendu.Ajouter(l);
            CatalogueIA.Ajouter(l);
            CatalogueEtendu.AjouterV5(l);
            References.Appliquer(l);
            return l;
        }

        // Les pieces qui vont a cet emplacement (la seconde carte graphique puise dans les memes cartes que la premiere).
        public static IEnumerable<Piece> Pour(Emplacement e) => Pieces.Where(p => p.emplacement == (e == Emplacement.CarteGraphique2 ? Emplacement.CarteGraphique : e));

        public static Piece Trouver(string id) => Pieces.FirstOrDefault(p => p.id == id);

        // Les pieces sans lesquelles un PC ne demarre pas.
        public static bool Indispensable(Emplacement e) => e <= Emplacement.CarteGraphique;

        public static string Nom(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Boitier: return Tr.T("Boîtier");
                case Emplacement.Alimentation: return Tr.T("Alimentation");
                case Emplacement.CarteMere: return Tr.T("Carte mère");
                case Emplacement.Processeur: return Tr.T("Processeur");
                case Emplacement.Refroidissement: return Tr.T("Refroidissement");
                case Emplacement.Memoire: return Tr.T("Mémoire vive");
                case Emplacement.Stockage: return Tr.T("Stockage");
                case Emplacement.CarteGraphique: return Tr.T("Carte graphique");
                case Emplacement.StockageSecondaire: return Tr.T("Second disque");
                case Emplacement.Ventilation: return Tr.T("Ventilateurs");
                case Emplacement.Reseau: return Tr.T("Carte réseau");
                case Emplacement.Ecran: return Tr.T("Écran");
                case Emplacement.CarteGraphique2: return Tr.T("Seconde carte graphique");
            }
            return e.ToString();
        }

        // Fiche pedagogique : a quoi sert la piece, et ce qu'il faut regarder en 2026.
        public static string Role(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Boitier:
                    return Tr.T("Le boîtier tient toutes les pièces et guide l'air : frais par l'avant, chaud par l'arrière et le haut. Vérifie le format de carte mère accepté, la longueur maximale de carte graphique et la hauteur de ventirad.");
                case Emplacement.Alimentation:
                    return Tr.T("L'alimentation transforme le courant de la prise (230 V) en basses tensions pour les composants. Additionne la consommation du processeur et de la carte graphique, puis garde environ 20 % de marge. La certification 80 Plus dit combien d'électricité est perdue en chaleur.");
                case Emplacement.CarteMere:
                    return Tr.T("La carte mère relie tout : processeur, mémoire, carte graphique et stockage dialoguent par ses pistes. Son socket décide quels processeurs elle accepte (AM5 pour AMD, LGA1851 pour Intel) et elle impose le type de mémoire.");
                case Emplacement.Processeur:
                    return Tr.T("Le processeur exécute les instructions des programmes. Plus de cœurs aide le calcul en parallèle ; une grande mémoire cache (3D V-Cache) aide surtout les jeux. Il doit avoir le même socket que la carte mère.");
                case Emplacement.Refroidissement:
                    return Tr.T("Presque toute l'électricité consommée par le processeur devient de la chaleur. Le refroidisseur doit pouvoir évacuer au moins autant de watts que le processeur en consomme, sinon celui-ci ralentit pour se protéger.");
                case Emplacement.Memoire:
                    return Tr.T("La mémoire vive garde les données des programmes ouverts ; elle se vide à l'extinction. En 2026 le standard est la DDR5 : 32 Go pour jouer, 64 Go ou plus pour l'IA. Deux barrettes travaillent en double canal, plus rapide qu'une seule.");
                case Emplacement.Stockage:
                    return Tr.T("Le SSD conserve le système, les jeux et les fichiers même éteint. Un SSD NVMe se visse à plat sur la carte mère (emplacement M.2) et communique en PCIe : la version 5.0 double le débit de la 4.0.");
                case Emplacement.CarteGraphique:
                    return Tr.T("La carte graphique contient des milliers de petits cœurs qui calculent en parallèle : parfait pour l'image et pour l'IA. Sa mémoire vidéo (VRAM) est décisive en IA : un modèle doit y tenir en entier pour tourner vite.");
                case Emplacement.StockageSecondaire:
                    return Tr.T("Facultatif. Un second disque sert d'entrepôt : un disque dur à plateaux est lent mais offre beaucoup de place pour peu d'argent ; on y range ce qui n'a pas besoin de vitesse.");
                case Emplacement.Ventilation:
                    return Tr.T("Facultatif. Des ventilateurs supplémentaires en haut du boîtier extraient l'air chaud. Ils prennent la place d'un radiateur de watercooling : c'est l'un ou l'autre.");
                case Emplacement.Reseau:
                    return Tr.T("Facultatif. Une carte d'extension se branche sur un port PCIe libre, sous la carte graphique. Inutile si la carte mère a déjà le Wi-Fi.");
                case Emplacement.Ecran:
                    return Tr.T("Facultatif : sans choix, l'atelier prête un vieil écran 1080p à 60 Hz. La définition fixe le nombre de pixels à calculer, la fréquence (Hz) le nombre d'images par seconde affichables : la carte graphique doit suivre les deux.");
                case Emplacement.CarteGraphique2:
                    return Tr.T("Facultatif, pour l'IA. Deux cartes graphiques additionnent leur mémoire vidéo : un grand modèle se répartit sur les deux. Il faut une carte mère à deux ports reliés au processeur, une tour assez haute et une alimentation solide. En jeu, la seconde carte ne sert à rien.");
            }
            return "";
        }
    }
}
