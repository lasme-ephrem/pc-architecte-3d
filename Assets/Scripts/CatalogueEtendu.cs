using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Deuxieme vague du catalogue (version 2.0). Ces pieces sont ajoutees APRES les premieres :
    // les codes de partage numerotent les pieces dans l'ordre du catalogue, ceux deja donnes restent donc valables.
    // Seules des formes deja modelisees sont utilisees (hauteurs de boitier, longueurs de carte graphique, radiateurs).
    public static class CatalogueEtendu
    {
        public static void Ajouter(List<Piece> l)
        {
            // ---------- Boitiers
            void Boitier(string id, string nom, int prix, string resume, string formats, float h, bool plein, int gpu, int rad, int ventirad, int baies, int flux, int bruit, Color teinte) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Boitier, prix = prix, resume = resume, formatsAcceptes = formats,
                    hauteur = h, facadePleine = plein, longueurGpuMaxMm = gpu, radiateurMaxMm = rad, hauteurRefroidMaxMm = ventirad, baies35 = baies, fluxAir = flux, bruitDb = bruit, teinte = teinte });
            Boitier("boitier-moyen-eco", "Tour moyenne économique", 70, "Le moins cher qui accepte une carte ATX : tôle fine, peu de place pour le watercooling.", "ATX,mATX", 4.7f, false, 330, 280, 155, 2, 60, 33, Palette.Graphite);
            Boitier("boitier-mini-vitre", "Mini-tour vitrée", 110, "Compacte avec une vitre : on voit les pièces, mais il faut choisir des pièces courtes.", "mATX", 4.3f, false, 320, 240, 160, 0, 55, 31, Palette.Panneau);
            Boitier("boitier-mini-silence", "Mini-tour silencieuse", 105, "Petite et feutrée : idéale pour un bureau, à condition de rester sur des pièces sobres.", "mATX", 4.3f, true, 300, 240, 150, 1, 40, 25, Palette.Panneau);
            Boitier("boitier-moyen-blanc", "Tour moyenne blanche aérée", 130, "La tour aérée classique, en blanc : même place, même flux d'air.", "ATX,mATX", 4.7f, false, 410, 360, 172, 2, 82, 34, Palette.Texte);
            Boitier("boitier-moyen-flux", "Tour moyenne grand flux d'air", 150, "Façade entièrement grillagée et trois gros ventilateurs : la plus fraîche, un peu plus bruyante.", "ATX,mATX", 4.7f, false, 420, 360, 175, 2, 95, 37, Palette.Graphite);
            Boitier("boitier-grand-vitre", "Grande tour panoramique", 260, "Deux faces vitrées et beaucoup de volume : pour exposer une configuration haut de gamme.", "ATX,mATX", 5.2f, false, 460, 420, 185, 2, 85, 35, Palette.Texte);

            // ---------- Alimentations
            void Alim(string id, int w, string certif, int prix, string resume, int bruit) =>
                l.Add(new Piece { id = id, nom = string.Format("Alimentation {0} W {1}", w, certif), marque = "Générique", emplacement = Emplacement.Alimentation, prix = prix, resume = resume,
                    puissanceW = w, certification = certif, bruitDb = bruit, teinte = Palette.Graphite });
            Alim("alim-500", 500, "Bronze", 50, "Juste pour un PC sans grosse carte graphique.", 30);
            Alim("alim-750-plat", 750, "Platinum", 150, "La puissance d'une 750 W, avec moins de pertes et moins de bruit.", 22);
            Alim("alim-850-plat", 850, "Platinum", 175, "Le haut de gamme raisonnable : rendement élevé, ventilateur qui s'arrête au repos.", 21);
            Alim("alim-1000-plat", 1000, "Platinum", 240, "Pour les cartes graphiques gourmandes, avec un excellent rendement.", 21);
            Alim("alim-1300", 1300, "Gold", 260, "Beaucoup de puissance à prix contenu : pour une très grosse carte graphique et un processeur de calcul.", 26);

            // ---------- Cartes meres
            void Carte(string id, string nom, string marque, int prix, string resume, string socket, string format, int pcie, bool wifi) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteMere, prix = prix, resume = resume, socket = socket,
                    typeMemoire = "DDR5", format = format, generationPcie = pcie, wifi = wifi, teinte = Palette.CarteMere });
            Carte("cm-a620", "Carte mère A620 micro-ATX", "AMD AM5", 100, "L'entrée de gamme la plus simple : peu de ports, pensée pour les processeurs sobres.", "AM5", "mATX", 4, false);
            Carte("cm-b650-atx", "Carte mère B650 ATX", "AMD AM5", 160, "Le grand format abordable chez AMD, Wi-Fi compris, en PCIe 4.0.", "AM5", "ATX", 4, true);
            Carte("cm-x870e-extreme", "Carte mère X870E ATX Extrême", "AMD AM5", 520, "Pour pousser les processeurs les plus puissants : alimentation surdimensionnée, réseau 10 Gbit/s.", "AM5", "ATX", 5, true);
            Carte("cm-h810", "Carte mère H810 micro-ATX", "Intel LGA1851", 120, "L'entrée de gamme Intel : l'essentiel, sans Wi-Fi, en PCIe 4.0.", "LGA1851", "mATX", 4, false);
            Carte("cm-z890-matx", "Carte mère Z890 micro-ATX", "Intel LGA1851", 260, "Le haut de gamme Intel dans un format compact.", "LGA1851", "mATX", 5, true);
            Carte("cm-z890-extreme", "Carte mère Z890 ATX Extrême", "Intel LGA1851", 480, "Le sommet Intel : alimentation renforcée, Thunderbolt et réseau 10 Gbit/s.", "LGA1851", "ATX", 5, true);

            // ---------- Processeurs
            void Cpu(string id, string nom, string marque, int prix, string resume, string socket, int coeurs, int economes, int cache, int watts, int jeu, int calcul) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.Processeur, prix = prix, resume = resume, socket = socket, coeurs = coeurs,
                    coeursEconomes = economes, cacheMo = cache, watts = watts, indiceJeu = jeu, indiceCalcul = calcul, teinte = Palette.Aluminium });
            Cpu("cpu-7600x", "AMD Ryzen 5 7600X", "AMD", 200, "La version poussée du 7600 : un peu plus rapide, un peu plus chaude.", "AM5", 6, 0, 32, 105, 72, 40);
            Cpu("cpu-9600", "AMD Ryzen 5 9600", "AMD", 200, "6 cœurs récents, réglés pour consommer peu : idéal dans un petit boîtier.", "AM5", 6, 0, 32, 65, 74, 41);
            Cpu("cpu-7700", "AMD Ryzen 7 7700", "AMD", 280, "8 cœurs sobres de la génération précédente : un bon compromis.", "AM5", 8, 0, 32, 65, 76, 52);
            Cpu("cpu-9900x3d", "AMD Ryzen 9 9900X3D", "AMD", 600, "12 cœurs avec le grand cache du jeu : excellent partout.", "AM5", 12, 0, 128, 120, 95, 80);
            Cpu("cpu-7950x3d", "AMD Ryzen 9 7950X3D", "AMD", 560, "16 cœurs et grand cache, génération précédente : encore très fort en jeu et en calcul.", "AM5", 16, 0, 128, 120, 94, 88);
            Cpu("cpu-225", "Intel Core Ultra 5 225", "Intel", 220, "10 cœurs (6 rapides + 4 économes), sobre : l'entrée de gamme Intel actuelle.", "LGA1851", 10, 4, 20, 65, 68, 52);
            Cpu("cpu-265kf", "Intel Core Ultra 7 265KF", "Intel", 360, "Le 265K sans partie graphique intégrée : un peu moins cher, il lui faut une carte graphique.", "LGA1851", 20, 12, 30, 250, 80, 82);
            Cpu("cpu-285", "Intel Core Ultra 9 285", "Intel", 560, "24 cœurs réglés pour consommer moins que le 285K : presque aussi fort en calcul.", "LGA1851", 24, 16, 36, 125, 80, 86);

            // ---------- Refroidissement
            void Ventirad(string id, string nom, int prix, string resume, TypeRefroidissement type, int dissipe, int hauteurMm, int bruit) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Refroidissement, prix = prix, resume = resume, typeRefroidissement = type,
                    dissipationW = dissipe, hauteurMm = hauteurMm, bruitDb = bruit, teinte = Palette.Aluminium });
            Ventirad("refroid-bas-plus", "Ventirad bas profil performant", 55, "Toujours plat, mais avec des caloducs en plus : pour un processeur de 8 cœurs dans une mini-tour.", TypeRefroidissement.BasProfil, 115, 70, 33);
            Ventirad("refroid-tour-silence", "Ventirad tour silencieux", 70, "Un grand ventilateur qui tourne lentement : presque inaudible.", TypeRefroidissement.Tour, 175, 156, 27);
            Ventirad("refroid-double-plus", "Ventirad double tour premium", 110, "Le meilleur refroidissement à air : rivalise avec un watercooling, sans pompe.", TypeRefroidissement.DoubleTour, 250, 168, 29);
            l.Add(new Piece { id = "refroid-aio360-ecran", nom = "Watercooling tout-en-un 360 mm à écran", marque = "Générique", emplacement = Emplacement.Refroidissement, prix = 230,
                resume = "Pompe surmontée d'un petit écran, ventilateurs plus silencieux : même radiateur que le 360 mm classique.",
                typeRefroidissement = TypeRefroidissement.Watercooling, dissipationW = 320, radiateurMm = 360, bruitDb = 28, teinte = Palette.Graphite });

            // ---------- Memoire
            void Ram(string id, int go, int barrettes, string type, int frequence, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = string.Format("{0} Go {1} {2}", go, type, frequence), marque = "Générique", emplacement = Emplacement.Memoire, prix = prix, resume = resume,
                    capaciteGo = go, barrettes = barrettes, typeMemoire = type, frequence = frequence, teinte = type == "DDR4" ? Palette.Erreur : Palette.Accent });
            Ram("ram-ddr4-16", 16, 2, "DDR4", 3200, 50, "Très bon marché parce qu'elle est d'une ancienne génération : elle ne rentre dans aucune carte mère de ce catalogue.");
            Ram("ram-32-6400", 32, 2, "DDR5", 6400, 340, "32 Go un peu plus rapides : un léger gain en jeu pour quelques euros de plus.");
            Ram("ram-64-6400", 64, 2, "DDR5", 6400, 680, "Beaucoup de mémoire et rapide : pour jouer, monter des vidéos et faire tourner de l'IA.");
            Ram("ram-256", 256, 4, "DDR5", 5200, 2600, "Quatre barrettes de 64 Go : ce que les cartes mères récentes acceptent de plus.");

            // ---------- Stockage principal
            void Ssd(string id, string nom, int go, int pcie, int debit, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Stockage, prix = prix, resume = resume, capaciteGo = go,
                    generationPcie = pcie, norme = "PCIe " + pcie + ".0", debitMo = debit, teinte = Palette.Graphite });
            Ssd("ssd-1-pcie5", "SSD NVMe 1 To PCIe 5.0", 1000, 5, 12000, 150, "Le débit du PCIe 5.0 sans payer la grande capacité.");
            Ssd("ssd-2-qlc", "SSD NVMe 2 To QLC", 2000, 4, 5000, 130, "Moins cher grâce à des cellules qui stockent 4 bits : il ralentit pendant les très longues copies.");
            Ssd("ssd-4-qlc", "SSD NVMe 4 To QLC", 4000, 4, 5000, 260, "Beaucoup de place pour peu d'argent, un peu moins endurant que les autres.");

            // ---------- Cartes graphiques
            void Gpu(string id, string nom, string marque, int prix, string resume, int vram, int watts, int mm, int jeu, int ia, int coeursGpu, int bruit, Color teinte) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteGraphique, prix = prix, resume = resume, vramGo = vram, watts = watts,
                    longueurMm = mm, indiceJeu = jeu, indiceIA = ia, coeursGraphiques = coeursGpu, bruitDb = bruit, teinte = teinte });
            Gpu("gpu-b570", "Intel Arc B570", "Intel", 230, "La moins chère du catalogue : 10 Go de mémoire vidéo pour jouer en 1080p.", 10, 150, 250, 31, 22, 0, 32, Palette.Accent);
            Gpu("gpu-5050", "GeForce RTX 5050", "Nvidia", 260, "La plus petite carte récente de Nvidia : pour les jeux peu gourmands.", 8, 130, 220, 30, 20, 2560, 29, Palette.Valide);
            Gpu("gpu-9060xt-8", "Radeon RX 9060 XT 8 Go", "AMD", 320, "La même puce que la 16 Go, avec moitié moins de mémoire vidéo : vite à l'étroit au-delà du 1080p.", 8, 150, 240, 38, 26, 0, 30, Palette.Erreur);
            Gpu("gpu-5060ti-8", "GeForce RTX 5060 Ti 8 Go", "Nvidia", 400, "Rapide mais limitée par ses 8 Go : la version 16 Go vaut souvent le supplément.", 8, 180, 240, 41, 32, 4608, 31, Palette.Valide);
            Gpu("gpu-7700xt", "Radeon RX 7700 XT", "AMD", 400, "Génération précédente, à l'aise en 1440p avec 12 Go.", 12, 245, 270, 48, 32, 3456, 33, Palette.Erreur);
            Gpu("gpu-7800xt", "Radeon RX 7800 XT", "AMD", 480, "Génération précédente : 16 Go de mémoire vidéo pour le 1440p, à bon prix.", 16, 263, 270, 56, 38, 3840, 34, Palette.Erreur);
            Gpu("gpu-4070s", "GeForce RTX 4070 Super", "Nvidia", 580, "Génération précédente, sobre et efficace en 1440p.", 12, 220, 270, 54, 46, 7168, 32, Palette.Valide);
            Gpu("gpu-9070xt-oc", "Radeon RX 9070 XT OC", "AMD", 760, "Une 9070 XT poussée en usine, avec un plus gros radiateur : un peu plus rapide, plus longue.", 16, 330, 340, 68, 46, 4096, 34, Palette.Erreur);
            Gpu("gpu-5070ti-oc", "GeForce RTX 5070 Ti OC", "Nvidia", 920, "Une 5070 Ti poussée en usine, avec un plus gros radiateur.", 16, 320, 330, 72, 62, 8960, 33, Palette.Valide);
            Gpu("gpu-4080s", "GeForce RTX 4080 Super", "Nvidia", 1050, "Génération précédente, encore très solide en 4K.", 16, 320, 305, 78, 66, 10240, 35, Palette.Valide);

            // ---------- Stockage secondaire
            void Disque(string id, string nom, int go, string norme, int debit, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.StockageSecondaire, prix = prix, resume = resume, capaciteGo = go, norme = norme,
                    debitMo = debit, teinte = Palette.Aluminium });
            Disque("hdd-8", "Disque dur 8 To", 8000, "SATA, 7200 tr/min", 250, 180, "Le bon compromis pour les sauvegardes et les vidéos.");
            Disque("hdd-16", "Disque dur 16 To", 16000, "SATA, 7200 tr/min", 270, 320, "De quoi archiver des années de photos et de vidéos.");
            Disque("ssd-sata-1", "SSD SATA 1 To", 1000, "SATA", 550, 80, "Un petit SSD d'appoint pour ranger quelques jeux de plus.");
            Disque("ssd-sata-4", "SSD SATA 4 To", 4000, "SATA", 550, 280, "Beaucoup de place, sans bruit, dans un emplacement de disque classique.");

            // ---------- Ventilation
            void Ventilos(string id, string nom, int nombre, int flux, int bruit, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Ventilation, prix = prix, resume = resume, ventilateurs = nombre, fluxAir = flux,
                    bruitDb = bruit, teinte = Palette.Graphite });
            Ventilos("ventilos-2-silence", "2 ventilateurs silencieux en haut", 2, 10, 23, 35, "Deux extracteurs lents : un peu d'air en plus sans se faire entendre.");
            Ventilos("ventilos-3-lumineux", "3 ventilateurs lumineux en haut", 3, 17, 30, 60, "Comme les modèles standards, avec un éclairage réglable.");

            // ---------- Reseau
            l.Add(new Piece { id = "wifi-6e", nom = "Carte Wi-Fi 6E", marque = "Générique", emplacement = Emplacement.Reseau, prix = 35, wifi = true, norme = "Wi-Fi 6E + Bluetooth",
                resume = "Moins chère que le Wi-Fi 7, déjà très rapide à la maison.", teinte = Palette.CarteMere });
            l.Add(new Piece { id = "reseau-25g", nom = "Carte réseau 2,5 Gbit/s", marque = "Générique", emplacement = Emplacement.Reseau, prix = 40, wifi = false, norme = "Ethernet 2,5 Gbit/s",
                resume = "Deux fois et demie le débit d'une prise réseau ordinaire : utile avec une box ou un serveur récents.", teinte = Palette.CarteMere });

            // ---------- Ecrans
            void Ecran(string id, string nom, int pouces, string definition, int hz, int prix, string resume) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Ecran, prix = prix, resume = resume, pouces = pouces, definition = definition,
                    hertz = hz, teinte = Palette.Graphite });
            Ecran("ecran-24-100", "Écran 24 pouces 1080p 100 Hz", 24, "1080p", 100, 90, "L'écran de bureau d'aujourd'hui : un peu plus fluide que les vieux 60 Hz.");
            Ecran("ecran-24-180", "Écran 24 pouces 1080p 180 Hz", 24, "1080p", 180, 170, "Très fluide pour les jeux compétitifs, sans demander une grosse carte graphique.");
            Ecran("ecran-27-240-oled", "Écran 27 pouces 1440p 240 Hz OLED", 27, "1440p", 240, 600, "Noirs parfaits et réponse instantanée : le confort OLED en 1440p.");
            Ecran("ecran-27-4k-160", "Écran 27 pouces 4K 160 Hz", 27, "4K", 160, 550, "La finesse de la 4K et la fluidité du jeu, sur une taille raisonnable.");
            Ecran("ecran-32-4k-240", "Écran 32 pouces 4K 240 Hz OLED", 32, "4K", 240, 1000, "Le plus exigeant du catalogue : aucune carte graphique ne le remplit dans les jeux lourds.");
            Ecran("ecran-34-oled", "Écran 34 pouces ultralarge 1440p 175 Hz OLED", 34, "1440p ultralarge", 175, 800, "L'image panoramique en OLED : très immersif.");
        }
    }
}
