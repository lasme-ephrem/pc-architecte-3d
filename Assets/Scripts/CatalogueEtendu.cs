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

        // Quatrieme vague du catalogue (version 5.0 "Edition Ultime") : 66 references reelles 2025/2026
        // ajoutees strictement APRES les 150 premieres (Catalogue + CatalogueEtendu + CatalogueIA)
        // afin que les codes PCA1 et PCA2 restent 100 % compatibles.
        public static void AjouterV5(List<Piece> l)
        {
            // ---------- Boitiers (8)
            void Boitier(string id, string nom, int prix, string resume, string formats, float h, bool plein, int gpu, int rad, int ventirad, int baies, int flux, int bruit, Color teinte, string modele = null, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Boitier, prix = prix, resume = resume, formatsAcceptes = formats,
                    hauteur = h, facadePleine = plein, longueurGpuMaxMm = gpu, radiateurMaxMm = rad, hauteurRefroidMaxMm = ventirad, baies35 = baies, fluxAir = flux, bruitDb = bruit,
                    teinte = teinte, modele = modele, profilEsthetique = profil });
            Boitier("boitier-pano-noir", "Tour panoramique noire", 229, "Boîtier aquarium à double vitre sans montant : vue totale sur le montage et grand espace interne.", "ATX,mATX", 4.7f, false, 422, 360, 180, 2, 82, 34, Palette.Graphite, "boitier-panoramique", "noir,panoramique,rgb");
            Boitier("boitier-pano-blanc", "Tour panoramique blanche", 155, "Trois faces en verre trempé blanc sans pilier d'angle : la vitrine idéale pour une configuration blanche.", "ATX,mATX", 4.7f, false, 455, 360, 167, 2, 80, 33, Palette.Texte, "boitier-panoramique", "blanc,panoramique,rgb");
            Boitier("boitier-sff-compact", "Boîtier compact SFF bois et noir", 89, "Format réduit micro-ATX avec façade en noyer : accepte pourtant des cartes graphiques longues et un radiateur 360 mm.", "mATX", 4.3f, false, 415, 360, 165, 1, 76, 32, Palette.Graphite, "boitier-compact", "noir,compact,bois");
            Boitier("boitier-sff-blanc", "Boîtier compact SFF blanc aéré", 105, "Châssis micro-ATX entièrement perforé en blanc : très compact mais étonnamment frais.", "mATX", 4.3f, false, 338, 360, 170, 1, 78, 32, Palette.Texte, "boitier-compact", "blanc,compact");
            Boitier("boitier-bois-blanc", "Tour moyenne blanche façade bois", 150, "Design nordique en acier blanc mat et lattes de chêne véritable, panneau en verre trempé.", "ATX,mATX", 4.7f, false, 355, 240, 170, 2, 80, 33, Palette.Texte, null, "blanc,bois");
            Boitier("boitier-flux-blanc", "Tour moyenne blanche grand flux d'air", 149, "Façade entièrement maillée et volume interne épuré pour garder au frais les gros composants en blanc.", "ATX,mATX", 4.7f, false, 410, 360, 185, 2, 90, 35, Palette.Texte, null, "blanc");
            Boitier("boitier-station-pro", "Grande tour station de travail blanche", 310, "Châssis géant à flux d'air massif : jusqu'à 420 mm de radiateur et six disques durs.", "ATX,mATX", 5.2f, false, 450, 420, 190, 6, 94, 35, Palette.Texte, null, "blanc,pro");
            Boitier("boitier-silence-pro", "Grande tour silencieuse flagship", 319, "Modulaire et capitonnée haut de gamme : très silencieuse tout en acceptant les plus grandes pièces.", "ATX,mATX", 5.2f, true, 495, 420, 190, 2, 72, 25, Palette.Texte, null, "blanc,silencieux,pro");

            // ---------- Alimentations (6)
            void Alim(string id, int w, string certif, int prix, string resume, int bruit, bool atx31, string profil = null) =>
                l.Add(new Piece { id = id, nom = string.Format("Alimentation {0} W {1}", w, certif), marque = "Générique", emplacement = Emplacement.Alimentation, prix = prix, resume = resume,
                    puissanceW = w, certification = certif, bruitDb = bruit, atx31 = atx31, teinte = profil != null && profil.Contains("blanc") ? Palette.Texte : Palette.Graphite, profilEsthetique = profil });
            Alim("alim-650-bronze", 650, "Bronze", 60, "Fiable et abordable pour une configuration gamer de milieu de gamme.", 28, false, "noir");
            Alim("alim-850-blanc", 850, "Gold", 135, "Modulaire blanche ATX 3.1 avec câble natif 12V-2x6 : idéale pour une configuration claire.", 23, true, "blanc,silencieux");
            Alim("alim-1000-atx31", 1000, "Gold", 225, "Référence ATX 3.1 très fiable avec câble 12V-2x6 natif pour les cartes graphiques gourmandes.", 22, true, "noir,silencieux");
            Alim("alim-1000-blanc", 1000, "Gold", 225, "Version blanche câbles assortis de la 1000 W ATX 3.1 : puissance et esthétique réunies.", 22, true, "blanc,silencieux");
            Alim("alim-1200-shift", 1200, "Gold", 250, "Connecteurs orientés sur le côté pour un câblage ultra-propre et 1200 W ATX 3.1.", 23, true, "noir,pro");
            Alim("alim-1300-titanium", 1300, "Titanium", 520, "Rendement maximal 80 Plus Titanium et ATX 3.1 : silence et stabilité pour station IA ou RTX 5090.", 20, true, "noir,silencieux,pro");

            // ---------- Cartes meres (6)
            void Carte(string id, string nom, string marque, int prix, string resume, string socket, string format, int pcie, bool wifi, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteMere, prix = prix, resume = resume, socket = socket,
                    typeMemoire = "DDR5", format = format, generationPcie = pcie, wifi = wifi, teinte = profil != null && profil.Contains("blanc") ? Palette.Texte : Palette.CarteMere, profilEsthetique = profil });
            Carte("cm-b850-blanc", "Carte mère B850 ATX blanche", "AMD AM5", 255, "PCB et radiateurs blancs glacés, PCIe 5.0 et Wi-Fi 7 pour processeurs AMD Ryzen AM5.", "AM5", "ATX", 5, true, "blanc");
            Carte("cm-b850m-blanc", "Carte mère B850 micro-ATX blanche", "AMD AM5", 215, "Format compact micro-ATX entièrement blanc avec PCIe 5.0 et Wi-Fi intégré.", "AM5", "mATX", 5, true, "blanc,compact");
            Carte("cm-x870e-tomahawk", "Carte mère X870E ATX robuste", "AMD AM5", 399, "Étage d'alimentation renforcé, quatre ports M.2, réseau 5 Gbit/s et Wi-Fi 7.", "AM5", "ATX", 5, true, "noir,pro");
            Carte("cm-x870-blanc", "Carte mère X870 ATX blanche premium", "AMD AM5", 361, "Finition blanche et argentée, USB4, PCIe 5.0 et alimentation VRM solide pour l'overclocking.", "AM5", "ATX", 5, true, "blanc,rgb");
            Carte("cm-z890-blanc", "Carte mère Z890 ATX blanche", "Intel LGA1851", 400, "Haut de gamme Intel Core Ultra tout en blanc, prête pour la DDR5 CUDIMM très rapide et le Wi-Fi 7.", "LGA1851", "ATX", 5, true, "blanc,pro");
            Carte("cm-b860m-blanc", "Carte mère B860 micro-ATX blanche", "Intel LGA1851", 205, "Carte compacte blanche pour Intel Core Ultra série 200 avec PCIe 5.0 et Wi-Fi.", "LGA1851", "mATX", 5, true, "blanc,compact");

            // ---------- Processeurs (6)
            void Cpu(string id, string nom, string marque, int prix, string resume, string socket, int coeurs, int economes, int cache, int watts, int jeu, int calcul, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.Processeur, prix = prix, resume = resume, socket = socket, coeurs = coeurs,
                    coeursEconomes = economes, cacheMo = cache, watts = watts, indiceJeu = jeu, indiceCalcul = calcul, teinte = Palette.Aluminium, profilEsthetique = profil });
            Cpu("cpu-7500f", "AMD Ryzen 5 7500F", "AMD", 169, "6 cœurs sans partie graphique intégrée : le champion du rapport performances/prix pour débuter sur AM5.", "AM5", 6, 0, 32, 65, 69, 37, "compact");
            Cpu("cpu-7700x", "AMD Ryzen 7 7700X", "AMD", 295, "8 cœurs rapides Zen 4 : très à l'aise en jeu compétitif et en création légère.", "AM5", 8, 0, 32, 105, 78, 54);
            Cpu("cpu-7900", "AMD Ryzen 9 7900", "AMD", 390, "12 cœurs bridés à 65 W : puissance de calcul redoutable dans un boîtier compact ou silencieux.", "AM5", 12, 0, 64, 65, 79, 72, "compact,silencieux");
            Cpu("cpu-7950x", "AMD Ryzen 9 7950X", "AMD", 510, "16 cœurs Zen 4 très abordables pour le rendu 3D et la compilation lourde.", "AM5", 16, 0, 64, 170, 81, 90, "pro");
            Cpu("cpu-245kf", "Intel Core Ultra 5 245KF", "Intel", 229, "14 cœurs sans circuit graphique intégré : un tarif réduit pour jouer et créer sur LGA1851.", "LGA1851", 14, 8, 24, 159, 74, 62);
            Cpu("cpu-265", "Intel Core Ultra 7 265", "Intel", 439, "20 cœurs réglés pour chauffer bien moins que le 265K, parfait pour une station discrète.", "LGA1851", 20, 12, 30, 125, 78, 79, "silencieux,pro");

            // ---------- Refroidissement (6)
            void Ventirad(string id, string nom, int prix, string resume, TypeRefroidissement type, int dissipe, int hauteurMm, int bruit, string modele = null, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Refroidissement, prix = prix, resume = resume, typeRefroidissement = type,
                    dissipationW = dissipe, hauteurMm = hauteurMm, bruitDb = bruit, teinte = profil != null && profil.Contains("blanc") ? Palette.Texte : Palette.Aluminium, modele = modele, profilEsthetique = profil });
            void Aio(string id, string nom, int radiateur, int prix, string resume, int dissipe, int bruit, bool ecran, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Refroidissement, prix = prix, resume = resume,
                    typeRefroidissement = TypeRefroidissement.Watercooling, dissipationW = dissipe, radiateurMm = radiateur, bruitDb = bruit, ecranPompe = ecran,
                    teinte = profil != null && profil.Contains("blanc") ? Palette.Texte : Palette.Graphite, profilEsthetique = profil });
            Ventirad("refroid-double-blanc", "Ventirad double tour blanc", 49, "Double radiateur blanc avec ventilateurs lumineux : refroidit fort à petit prix.", TypeRefroidissement.DoubleTour, 220, 155, 30, "refroid-double", "blanc,rgb");
            Ventirad("refroid-double-noir", "Ventirad double tour silencieux noir", 84, "Énorme dissipateur noir mat à deux ventilateurs silencieux : tient 270 W dans un souffle.", TypeRefroidissement.DoubleTour, 270, 168, 24, "refroid-double-pro", "noir,silencieux");
            Aio("refroid-aio240-blanc", "Watercooling tout-en-un 240 mm blanc", 240, 89, "Radiateur épais de 240 mm tout en blanc : idéal dans un boîtier compact lumineux.", 230, 31, false, "blanc,compact,rgb");
            Aio("refroid-aio360-blanc", "Watercooling tout-en-un 360 mm blanc", 360, 120, "Performance thermique de référence en blanc avec ventilateur VRM intégré sur la pompe.", 310, 29, false, "blanc,rgb");
            Aio("refroid-aio360-ecran-blanc", "Watercooling 360 mm blanc à écran", 360, 300, "Grand écran rond haute définition sur la pompe et radiateur blanc 360 mm pour vitrine haut de gamme.", 325, 29, true, "blanc,rgb,pro");
            Ventirad("refroid-bas-noctua", "Ventirad bas profil silencieux", 87, "Seulement 70 mm de haut avec un ventilateur ultra-discret : la référence des PC compacts.", TypeRefroidissement.BasProfil, 125, 70, 24, "refroid-bas", "compact,silencieux");

            // ---------- Memoire (6)
            void Ram(string id, int go, int barrettes, string type, int frequence, int prix, string resume, string profil = null) =>
                l.Add(new Piece { id = id, nom = string.Format("{0} Go {1} {2}", go, type, frequence), marque = "Générique", emplacement = Emplacement.Memoire, prix = prix, resume = resume,
                    capaciteGo = go, barrettes = barrettes, typeMemoire = type, frequence = frequence, teinte = profil != null && profil.Contains("blanc") ? Palette.Texte : Palette.Accent, profilEsthetique = profil });
            Ram("ram-32-blanc", 32, 2, "DDR5", 6000, 645, "32 Go DDR5-6000 CL30 en dissipateur blanc lumineux : la base parfaite d'un PC gamer blanc.", "blanc,rgb");
            Ram("ram-32-7200", 32, 2, "DDR5", 7200, 690, "Haute fréquence 7200 MHz pour grappiller les derniers pourcents en jeu compétitif.", "noir,rgb");
            Ram("ram-48-8000", 48, 2, "DDR5", 8000, 1349, "Barrettes CUDIMM à pilote d'horloge intégré : 8000 MT/s stables sur plateformes Intel Z890.", "noir,pro");
            Ram("ram-64-blanc", 64, 2, "DDR5", 6000, 1250, "64 Go rapides en habillage blanc lumineux pour création 4K et IA locale.", "blanc,rgb");
            Ram("ram-96-6400", 96, 2, "DDR5", 6400, 1890, "96 Go en deux barrettes seulement à 6400 MHz : capacité massive sans sacrifier la fréquence.", "noir,rgb,pro");
            Ram("ram-128-2x64", 128, 2, "DDR5", 5600, 2990, "Deux barrettes géantes de 64 Go : 128 Go en double canal plus faciles à stabiliser que quatre.", "noir,pro");

            // ---------- Stockage principal NVMe (5)
            void Ssd(string id, int go, int pcie, int debit, int prix, string resume, string profil = null) =>
                l.Add(new Piece { id = id, nom = string.Format("SSD NVMe {0}", go >= 1000 ? (go / 1000) + " To" : go + " Go") + (pcie == 5 ? " PCIe 5.0" : ""), marque = "Générique", emplacement = Emplacement.Stockage,
                    prix = prix, resume = resume, capaciteGo = go, generationPcie = pcie, norme = "PCIe " + pcie + ".0", debitMo = debit, teinte = Palette.Graphite, profilEsthetique = profil });
            Ssd("ssd-1-eco", 1000, 4, 6000, 115, "Un SSD NVMe 1 To abordable pour les configurations à budget serré.", "compact");
            Ssd("ssd-2-wd", 2000, 4, 7300, 229, "L'un des SSD PCIe 4.0 préférés des joueurs : très réactif et endurant.", "noir");
            Ssd("ssd-4-wd", 4000, 4, 7300, 629, "4 To ultra-rapides en PCIe 4.0 pour les grosses ludothèques et rushs vidéo 4K.", "noir,pro");
            Ssd("ssd-4-samsung-pcie5", 4000, 5, 14800, 799, "Débit record proche de 15 Go/s sur 4 To : idéal pour l'IA locale et le montage 8K.", "noir,pro");
            Ssd("ssd-8-wd", 8000, 4, 7200, 1390, "8 To haute vitesse sur un seul port M.2 : une station entière dans une barrette.", "noir,pro");

            // ---------- Cartes graphiques (9)
            void Gpu(string id, string nom, string marque, int prix, string resume, int vram, int watts, int mm, int jeu, int ia, int coeursGpu, int bruit, Color teinte, string modele = null, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteGraphique, prix = prix, resume = resume, vramGo = vram, watts = watts,
                    longueurMm = mm, indiceJeu = jeu, indiceIA = ia, coeursGraphiques = coeursGpu, bruitDb = bruit, teinte = teinte, modele = modele, profilEsthetique = profil });
            Gpu("gpu-5060-compact", "GeForce RTX 5060 compacte", "Nvidia", 489, "Carte ultra-courte à un seul ventilateur : se glisse dans n'importe quel boîtier compact.", 8, 145, 165, 38, 25, 3840, 31, Palette.Valide, null, "noir,compact");
            Gpu("gpu-5070-blanc", "GeForce RTX 5070 blanche", "Nvidia", 1169, "Version blanche élégante de la RTX 5070 : fluide en 1440p avec DLSS 4.", 12, 250, 324, 56, 46, 6144, 32, Palette.Texte, null, "blanc");
            Gpu("gpu-5070ti-blanc", "GeForce RTX 5070 Ti blanche", "Nvidia", 1599, "16 Go GDDR7 et habillage blanc immaculé : parfaite pour une vitrine blanche 1440p ou 4K.", 16, 300, 340, 71, 61, 8960, 32, Palette.Texte, null, "blanc");
            Gpu("gpu-5080-blanc", "GeForce RTX 5080 blanche SFF", "Nvidia", 2350, "Format compatible SFF en blanc pur avec 16 Go GDDR7 pour jouer en 4K.", 16, 360, 304, 83, 69, 10752, 34, Palette.Texte, null, "blanc,compact");
            Gpu("gpu-5080-flagship", "GeForce RTX 5080 Flagship OC", "Nvidia", 2299, "Édition monumentale à quatre ventilateurs et chambre à vapeur : silence et marge d'overclocking maximale.", 16, 380, 358, 85, 70, 10752, 33, Palette.Valide, "gpu-flagship", "noir,rgb,pro");
            Gpu("gpu-5090-flagship", "GeForce RTX 5090 Flagship OC", "Nvidia", 9699, "Le sommet absolu de la gamme gaming : 32 Go GDDR7 et refroidissement hors norme.", 32, 600, 358, 100, 100, 21760, 37, Palette.Valide, "gpu-flagship", "noir,rgb,pro");
            Gpu("gpu-9070-compact", "Radeon RX 9070 compacte", "AMD", 849, "16 Go de mémoire vidéo dans un format court et discret, idéale en boîtier compact.", 16, 220, 280, 60, 42, 3584, 30, Palette.Erreur, null, "noir,compact,silencieux");
            Gpu("gpu-9070xt-blanc", "Radeon RX 9070 XT blanche", "AMD", 1450, "Version blanche très soignée de la RX 9070 XT : 16 Go rapides pour le 1440p et la 4K.", 16, 317, 320, 67, 46, 4096, 33, Palette.Texte, null, "blanc");
            Gpu("gpu-pro-4000", "RTX PRO 4000 Blackwell 24 Go", "Nvidia", 4150, "Carte de station de travail ultra-sobre (140 W) avec 24 Go ECC : idéale en dual-GPU silencieux.", 24, 140, 241, 58, 64, 8960, 34, Palette.Valide, null, "noir,compact,pro");

            // ---------- Stockage secondaire (3)
            void Disque(string id, string nom, int go, string norme, int debit, int prix, string resume, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.StockageSecondaire, prix = prix, resume = resume, capaciteGo = go, norme = norme,
                    debitMo = debit, teinte = Palette.Aluminium, profilEsthetique = profil });
            Disque("hdd-6", "Disque dur 6 To", 6000, "SATA, 7200 tr/min", 250, 289, "Un bon volume intermédiaire fiable pour sauvegarder projets vidéo et photos.", "pro");
            Disque("hdd-24", "Disque dur 24 To", 24000, "SATA, 7200 tr/min", 285, 1199, "Capacité géante de serveur NAS pour archiver des dizaines de modèles d'IA et rushs 8K.", "pro");
            Disque("ssd-sata-8", "SSD SATA 8 To", 8000, "SATA", 560, 739, "8 To entièrement silencieux sans plateau mécanique : parfait pour une station muette.", "silencieux,pro");

            // ---------- Ventilation (3)
            void Ventilos(string id, string nom, int nombre, int flux, int bruit, int prix, string resume, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Ventilation, prix = prix, resume = resume, ventilateurs = nombre, fluxAir = flux,
                    bruitDb = bruit, teinte = profil != null && profil.Contains("blanc") ? Palette.Texte : Palette.Graphite, profilEsthetique = profil });
            Ventilos("ventilos-2-blanc", "2 ventilateurs blancs lumineux", 2, 12, 24, 38, "Deux extracteurs blancs à éclairage doux et arrêt total au repos.", "blanc,rgb,silencieux");
            Ventilos("ventilos-3-blanc", "3 ventilateurs blancs effet infini", 3, 19, 29, 99, "Ventilateurs blancs chaînés sans fil visible avec miroirs infinis lumineux.", "blanc,rgb");
            Ventilos("ventilos-3-noctua", "3 ventilateurs ultra-silencieux pro", 3, 21, 23, 89, "Pression statique élevée dans un murmure : l'élite du refroidissement discret.", "noir,silencieux,pro");

            // ---------- Reseau (2)
            l.Add(new Piece { id = "wifi-7-asus", nom = "Carte Wi-Fi 7 tri-bande", marque = "Générique", emplacement = Emplacement.Reseau, prix = 59, wifi = true, norme = "Wi-Fi 7 (320 MHz) + Bluetooth 5.4",
                resume = "Ajoute le Wi-Fi 7 sur la bande 6 GHz à très faible latence pour le jeu en ligne.", teinte = Palette.CarteMere, profilEsthetique = "noir" });
            l.Add(new Piece { id = "reseau-10g-asus", nom = "Carte réseau 10 Gbit/s créateur", marque = "Générique", emplacement = Emplacement.Reseau, prix = 100, wifi = false, norme = "Ethernet 10 Gbit/s",
                resume = "Transferts instantanés vers un NAS ou un serveur de fichiers jusqu'à 1,2 Go/s.", teinte = Palette.CarteMere, profilEsthetique = "noir,pro" });

            // ---------- Ecrans (6)
            void Ecran(string id, string nom, int pouces, string definition, int hz, int prix, string resume, string profil = null) =>
                l.Add(new Piece { id = id, nom = nom, marque = "Générique", emplacement = Emplacement.Ecran, prix = prix, resume = resume, pouces = pouces, definition = definition,
                    hertz = hz, teinte = Palette.Graphite, profilEsthetique = profil });
            Ecran("ecran-24-240", "Écran 24 pouces 1080p 240 Hz", 24, "1080p", 240, 449, "Taillé pour la compétition e-sport : netteté en mouvement extrême et 240 Hz.", "noir");
            Ecran("ecran-27-miniled", "Écran 27 pouces 1440p 180 Hz", 27, "1440p", 180, 260, "Rétroéclairage Mini-LED HDR 1000 à prix doux : un contraste spectaculaire sans le tarif OLED.", "noir");
            Ecran("ecran-27-480-oled", "Écran 27 pouces 1440p 480 Hz OLED", 27, "1440p", 480, 1000, "480 Hz sur dalle OLED 0,03 ms : la réactivité ultime pour l'e-sport haut niveau.", "noir,pro");
            Ecran("ecran-32-creator", "Écran 32 pouces 4K 60 Hz", 32, "4K", 60, 700, "Calibré en usine pour la photo et la vidéo (98 % DCI-P3, USB-C 96 W).", "noir,pro");
            Ecran("ecran-32-4k-dual", "Écran 32 pouces 4K 240 Hz OLED", 32, "4K", 240, 1400, "Passe instantanément de la 4K 240 Hz pour les AAA au 1080p 480 Hz pour l'e-sport.", "noir,pro");
            Ecran("ecran-34-uw-240", "Écran 34 pouces 1440p ultralarge 240 Hz OLED", 34, "1440p ultralarge", 240, 1330, "Immersion panoramique incurvée 800R en OLED à 240 Hz.", "noir,pro");
        }
    }
}
