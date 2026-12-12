using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum CategoriePreset
    {
        Esport,
        SweetSpot1440p,
        PathTracing4K,
        IALocaleDualGpu,
        StationSilencieuse,
        Createur8K,
        MiniSff,
        VitrineBlanche,
        BudgetMalin,
        ExtremeUltime
    }

    public class ModelePC
    {
        public string id;
        public string nom;
        public string accroche;
        public CategoriePreset categorie;
        public string badgeCategorie;
        public Objectif objectif;
        public string presetRgb;            // correspond exactement aux presets de StudioEsthetique
        public string description;
        public string[] explications;       // pourquoi chaque choix clef a ete fait
        public string[] pieces;             // IDs du catalogue
        public string secondeCarte;         // ID optionnel de la seconde carte graphique (IA Dual-GPU)
        public int courbeBios = 1;          // 0 silencieux, 1 equilibre, 2 performance
        public bool ecoBios;
    }

    // Galerie 2026 : 10 configurations d'exception pretes a charger, toutes 100 % compatibles et pedagogiques.
    public static class Presets
    {
        static List<ModelePC> liste;

        public static List<ModelePC> Liste
        {
            get
            {
                if (liste == null) Construire();
                return liste;
            }
        }

        public static void Oublier() => liste = null;

        public static ModelePC Trouver(string id) => Liste.Find(m => m.id == id);

        public static List<ModelePC> PourCategorie(CategoriePreset cat)
        {
            var res = new List<ModelePC>();
            foreach (var m in Liste)
                if (m.categorie == cat) res.Add(m);
            return res;
        }

        public static string NomCategorie(CategoriePreset cat)
        {
            switch (cat)
            {
                case CategoriePreset.Esport: return Tr.T("Esport");
                case CategoriePreset.SweetSpot1440p: return Tr.T("1440p Sweet Spot");
                case CategoriePreset.PathTracing4K: return Tr.T("4K Path Tracing");
                case CategoriePreset.IALocaleDualGpu: return Tr.T("IA Locale Dual-GPU");
                case CategoriePreset.StationSilencieuse: return Tr.T("Station Silencieuse");
                case CategoriePreset.Createur8K: return Tr.T("Créateur 8K");
                case CategoriePreset.MiniSff: return Tr.T("Mini SFF");
                case CategoriePreset.VitrineBlanche: return Tr.T("Vitrine Blanche");
                case CategoriePreset.BudgetMalin: return Tr.T("Budget Malin");
                default: return Tr.T("Extrême Ultime");
            }
        }

        public static Color CouleurCategorie(CategoriePreset cat)
        {
            switch (cat)
            {
                case CategoriePreset.Esport: return Palette.Accent;
                case CategoriePreset.SweetSpot1440p: return Palette.Valide;
                case CategoriePreset.PathTracing4K: return Palette.Or;
                case CategoriePreset.IALocaleDualGpu: return Palette.Accent;
                case CategoriePreset.StationSilencieuse: return Palette.Valide;
                case CategoriePreset.Createur8K: return Palette.Attention;
                case CategoriePreset.MiniSff: return Palette.Aluminium;
                case CategoriePreset.VitrineBlanche: return Palette.Texte;
                case CategoriePreset.BudgetMalin: return Palette.Valide;
                default: return Palette.Or;
            }
        }

        public static int PrixEstime(ModelePC m)
        {
            if (m == null || m.pieces == null) return 0;
            int total = 0;
            foreach (var id in m.pieces)
            {
                var p = Catalogue.Trouver(id);
                if (p != null) total += p.prix;
            }
            if (!string.IsNullOrEmpty(m.secondeCarte))
            {
                var g2 = Catalogue.Trouver(m.secondeCarte);
                if (g2 != null) total += g2.prix;
            }
            return total;
        }

        // Construit une nouvelle Configuration complete, cablee et prete a demarrer.
        public static Configuration Assembler(ModelePC m)
        {
            var c = new Configuration();
            Appliquer(m, c);
            return c;
        }

        // Charge le modele dans une Configuration existante (en posant la pate thermique avant le refroidisseur).
        public static void Appliquer(ModelePC m, Configuration c)
        {
            if (m == null || c == null) return;
            var sansRefroid = new List<Piece>();
            Piece refroid = null;
            if (m.pieces != null)
            {
                foreach (var id in m.pieces)
                {
                    var p = Catalogue.Trouver(id);
                    if (p == null)
                    {
                        Debug.LogWarning($"[PC Architecte] Modèle « {m.id} » : pièce introuvable « {id} ».");
                        continue;
                    }
                    if (p.emplacement == Emplacement.Refroidissement) refroid = p;
                    else sansRefroid.Add(p);
                }
            }
            Piece gpu2 = string.IsNullOrEmpty(m.secondeCarte) ? null : Catalogue.Trouver(m.secondeCarte);

            c.Remplacer(sansRefroid, m.objectif, null, 0, gpu2);
            c.FaireToutes(); // pose notamment la pate thermique avant le refroidisseur
            if (refroid != null) c.Installer(refroid);
            c.FaireToutes(); // branche et visse toutes les pieces, range les cables
            c.DefinirBios(new ReglagesBios
            {
                profilMemoire = true,
                courbe = Mathf.Clamp(m.courbeBios, 0, 2),
                eco = m.ecoBios,
                modeRgbPreset = m.presetRgb ?? ""
            });
        }

        // Resout un ID V5 s'il est present dans le catalogue, sinon bascule proprement sur un ID V4 verifie.
        static string Id(string prefereV5, string secoursV4) =>
            Catalogue.Trouver(prefereV5) != null ? prefereV5 : secoursV4;

        static void Construire()
        {
            liste = new List<ModelePC>
            {
                // 1. Esport
                new ModelePC
                {
                    id = "preset-esport",
                    nom = Tr.T("Vitesse Pure Esport"),
                    accroche = Tr.T("360–480 Hz OLED et latence minimale pour dominer en compétition"),
                    categorie = CategoriePreset.Esport,
                    badgeCategorie = NomCategorie(CategoriePreset.Esport),
                    objectif = Objectif.Gamer,
                    presetRgb = "Cyber Menthe",
                    description = Tr.T("Conçue pour les FPS compétitifs : le 3D V-Cache du Ryzen 7 9800X3D supprime les micro-saccades tandis que l'écran OLED ultra-rapide affiche chaque image avec une netteté chirurgicale."),
                    explications = new[]
                    {
                        Tr.T("Ryzen 7 9800X3D : 96 Mo de cache L3 3D V-Cache qui propulsent les 1 % Low dans les jeux compétitifs."),
                        Tr.T("RTX 5070 Ti 16 Go : latence réduite et débit d'images très élevé en 1080p/1440p."),
                        Tr.T("Boîtier grand flux + 3 ventilateurs extracteurs : températures basses même lors des tournois marathons."),
                        Tr.T("Écran OLED 360/480 Hz : temps de réponse de 0,03 ms sans rémanence.")
                    },
                    pieces = new[]
                    {
                        "boitier-moyen-flux",
                        "alim-850",
                        "cm-b850-atx",
                        "cpu-9800x3d",
                        Id("refroid-double-noir", "refroid-double"),
                        "ram-32-6400",
                        "ssd-2",
                        "gpu-5070ti",
                        Id("ventilos-3-noctua", "ventilos-3-perf"),
                        Id("ecran-27-480-oled", "ecran-27-360")
                    }
                },

                // 2. 1440p Sweet Spot
                new ModelePC
                {
                    id = "preset-1440p",
                    nom = Tr.T("Équilibre Parfait 1440p"),
                    accroche = Tr.T("Le meilleur rapport performance / prix pour jouer en QHD OLED"),
                    categorie = CategoriePreset.SweetSpot1440p,
                    badgeCategorie = NomCategorie(CategoriePreset.SweetSpot1440p),
                    objectif = Objectif.Gamer,
                    presetRgb = "Cyber Menthe",
                    description = Tr.T("La configuration la plus rationnelle de 2026 : zéro goulot d'étranglement, 16 Go de mémoire vidéo pérennes et un excellent refroidissement à air sans entretien."),
                    explications = new[]
                    {
                        Tr.T("Ryzen 7 7800X3D + RX 9070 XT 16 Go : un tandem redoutable en 1440p avec zéro goulot."),
                        Tr.T("Ventirad double tour : refroidit 120 W en silence, fiable pendant dix ans sans pompe."),
                        Tr.T("32 Go DDR5-6400 + SSD NVMe 2 To : le duo standard confortable pour tous les AAA modernes."),
                        Tr.T("Écran 27\" 1440p 240 Hz QD-OLED : noirs infinis et fluidité exemplaire.")
                    },
                    pieces = new[]
                    {
                        "boitier-moyen",
                        "alim-850",
                        "cm-b850-atx",
                        "cpu-7800x3d",
                        "refroid-double",
                        "ram-32-6400",
                        Id("ssd-2-wd", "ssd-2-pcie4"),
                        "gpu-9070xt",
                        "ecran-27-240-oled"
                    }
                },

                // 3. 4K Path Tracing
                new ModelePC
                {
                    id = "preset-4k-rt",
                    nom = Tr.T("Cinéma 4K Path Tracing"),
                    accroche = Tr.T("Lumières tracées par rayons en 4K sur dalle OLED 240 Hz"),
                    categorie = CategoriePreset.PathTracing4K,
                    badgeCategorie = NomCategorie(CategoriePreset.PathTracing4K),
                    objectif = Objectif.Gamer,
                    presetRgb = "Forge Ambre",
                    description = Tr.T("Pensée pour les jeux les plus spectaculaires en 4K avec Path Tracing et DLSS : une carte haut de gamme Blackwell alimentée en ATX 3.1 et mise en valeur dans un châssis vitré."),
                    explications = new[]
                    {
                        Tr.T("RTX 5080 : cœurs RT et Tensor de nouvelle génération dédiés au Path Tracing et au DLSS."),
                        Tr.T("Alimentation 1000 W ATX 3.1 : câble 12V-2x6 natif avec large marge face aux pics transitoires."),
                        Tr.T("Watercooling 360 mm à écran LCD : refroidit le 9800X3D tout en affichant les températures."),
                        Tr.T("SSD PCIe 5.0 2 To : prêt pour le streaming d'actifs haute résolution DirectStorage.")
                    },
                    pieces = new[]
                    {
                        Id("boitier-pano-noir", "boitier-moyen"),
                        Id("alim-1000-atx31", "alim-1000"),
                        Id("cm-x870e-tomahawk", "cm-x870e"),
                        "cpu-9800x3d",
                        "refroid-aio360-ecran",
                        Id("ram-32-7200", "ram-32-6400"),
                        "ssd-2",
                        Id("gpu-5080-flagship", "gpu-5080"),
                        Id("ecran-32-4k-dual", "ecran-32-4k-240")
                    }
                },

                // 4. IA Locale Dual-GPU
                new ModelePC
                {
                    id = "preset-ia-dual",
                    nom = Tr.T("Laboratoire IA Dual-GPU 64 Go"),
                    accroche = Tr.T("Deux cartes 32 Go en x8/x8 pour faire tourner des LLM 70B en local"),
                    categorie = CategoriePreset.IALocaleDualGpu,
                    badgeCategorie = NomCategorie(CategoriePreset.IALocaleDualGpu),
                    objectif = Objectif.IA,
                    presetRgb = "Néon Neural",
                    description = Tr.T("Une véritable station d'inférence et de fine-tuning privé : 64 Go de mémoire vidéo cumulée, 128 Go de DDR5 et 16 To de stockage pour héberger toute une bibliothèque de modèles open-source."),
                    explications = new[]
                    {
                        Tr.T("2 × Radeon AI PRO R9700 (64 Go VRAM totale) : un modèle 70B en 4 bits tient intégralement en mémoire vidéo !"),
                        Tr.T("Carte mère X870E Creator (x8/x8 + 10 GbE) : indispensable pour relier les deux GPU directement au processeur."),
                        Tr.T("Ryzen 9 9950X + 128 Go DDR5 : 16 cœurs rapides pour prétraiter les jeux de données et charger les poids."),
                        Tr.T("Alimentation 1600 W Titanium + AIO 420 mm : encaisse des heures de calcul soutenu sans faiblir.")
                    },
                    pieces = new[]
                    {
                        "boitier-grand",
                        "alim-1600",
                        "cm-x870e-creator",
                        "cpu-9950x",
                        "refroid-aio420",
                        Id("ram-128-2x64", "ram-128"),
                        Id("ssd-4-samsung-pcie5", "ssd-4-pcie5"),
                        Id("hdd-24", "hdd-12"),
                        "gpu-r9700"
                    },
                    secondeCarte = "gpu-r9700"
                },

                // 5. Station Silencieuse
                new ModelePC
                {
                    id = "preset-silence",
                    nom = Tr.T("Murmure Studio"),
                    accroche = Tr.T("Conception acoustique obsessionnelle : sous les 32 dB même en charge"),
                    categorie = CategoriePreset.StationSilencieuse,
                    badgeCategorie = NomCategorie(CategoriePreset.StationSilencieuse),
                    objectif = Objectif.Gamer,
                    presetRgb = "Furtif Noir",
                    courbeBios = 0,
                    description = Tr.T("Chaque composant a été choisi pour son acoustique : châssis capitonné, refroidissement Noctua sans bruit de pompe, alimentation Platinum semi-passive et processeur 65 W ultra-sobre."),
                    explications = new[]
                    {
                        Tr.T("Grande tour insonorisée + courbe BIOS Silencieux : bloque les hautes fréquences sans étrangler le débit d'air."),
                        Tr.T("Ryzen 7 9700X (65 W) + ventirad silencieux : très peu de chaleur à évacuer, les ventilateurs tournent au ralenti."),
                        Tr.T("Alimentation 850 W Platinum : rendement élevé et ventilateur presque toujours à l'arrêt."),
                        Tr.T("Radeon RX 9070 (220 W, 16 Go) : excellente efficacité par watt pour jouer en 1440p dans le calme.")
                    },
                    pieces = new[]
                    {
                        Id("boitier-silence-pro", "boitier-grand-silence"),
                        "alim-850-plat",
                        "cm-b850-atx",
                        "cpu-9700x",
                        Id("refroid-double-noir", "refroid-tour-silence"),
                        "ram-32",
                        Id("ssd-2-wd", "ssd-2-pcie4"),
                        Id("gpu-9070-compact", "gpu-9070"),
                        Id("ventilos-3-noctua", "ventilos-2-silence")
                    }
                },

                // 6. Createur 8K
                new ModelePC
                {
                    id = "preset-createur-8k",
                    nom = Tr.T("Atelier Créateur 8K"),
                    accroche = Tr.T("24 cœurs Intel Core Ultra, 96 Go RAM et 8 To tout-flash pour le montage"),
                    categorie = CategoriePreset.Createur8K,
                    badgeCategorie = NomCategorie(CategoriePreset.Createur8K),
                    objectif = Objectif.IA,
                    presetRgb = "Forge Ambre",
                    description = Tr.T("Taillée pour Blender, DaVinci Resolve et les pipelines 8K RAW : 24 cœurs hybrides avec NPU, 96 Go de mémoire vive, réseau 10 Gbit/s pour NAS de studio et 8 To de stockage 100 % SSD."),
                    explications = new[]
                    {
                        Tr.T("Intel Core Ultra 9 285K (24 cœurs + NPU) : décode les timelines multi-caméras et compile à pleine allure."),
                        Tr.T("96 Go DDR5 + 4 To PCIe 5.0 + 4 To SSD SATA : projets 8K et caches vidéo fluides sans aucun disque mécanique."),
                        Tr.T("RTX 5080 : moteurs d'encodage matériel AV1/H.265 et rendu OptiX ultra-rapide."),
                        Tr.T("Carte mère Z890 Creator (10 GbE) + écran 4K calibré : connectivité studio complète.")
                    },
                    pieces = new[]
                    {
                        Id("boitier-station-pro", "boitier-grand"),
                        Id("alim-1200-shift", "alim-1200"),
                        "cm-z890-creator",
                        "cpu-285k",
                        "refroid-aio",
                        Id("ram-96-6400", "ram-96"),
                        Id("ssd-4-samsung-pcie5", "ssd-4-pcie5"),
                        Id("ssd-sata-8", "ssd-sata-4"),
                        "gpu-5080",
                        Id("ecran-32-creator", "ecran-27-4k")
                    }
                },

                // 7. Mini SFF
                new ModelePC
                {
                    id = "preset-sff",
                    nom = Tr.T("Cube SFF Nomade"),
                    accroche = Tr.T("Un vrai PC 1440p dans une empreinte compacte qui tient sur n'importe quel bureau"),
                    categorie = CategoriePreset.MiniSff,
                    badgeCategorie = NomCategorie(CategoriePreset.MiniSff),
                    objectif = Objectif.Gamer,
                    presetRgb = "Cyber Menthe",
                    description = Tr.T("La preuve qu'un petit châssis n'oblige pas à renoncer aux performances : chaque millimètre est calculé avec un watercooling 240 mm, une carte mère micro-ATX PCIe 5.0 et un GPU compact."),
                    explications = new[]
                    {
                        Tr.T("Boîtier compact aéré : façade maillée indispensable pour renouveler l'air dans un volume réduit."),
                        Tr.T("Ryzen 7 9700X (65 W) + AIO 240 mm : évacue directement la chaleur hors du châssis par le haut."),
                        Tr.T("Carte graphique courte compatible SFF : rentre avec marge pour préserver la circulation d'air."),
                        Tr.T("Carte mère B850 micro-ATX Wi-Fi 7 : tout le confort moderne sans encombrement.")
                    },
                    pieces = new[]
                    {
                        Id("boitier-sff-compact", "boitier-mini-aere"),
                        "alim-850",
                        "cm-b850",
                        "cpu-9700x",
                        "refroid-aio240",
                        "ram-32-6400",
                        Id("ssd-2-wd", "ssd-2"),
                        Id("gpu-9070-compact", "gpu-5070")
                    }
                },

                // 8. Vitrine Blanche
                new ModelePC
                {
                    id = "preset-vitrine-blanche",
                    nom = Tr.T("Vitrine Glacier Blanc"),
                    accroche = Tr.T("Harmonie immaculée tout en blanc dans un châssis panoramique double vitre"),
                    categorie = CategoriePreset.VitrineBlanche,
                    badgeCategorie = NomCategorie(CategoriePreset.VitrineBlanche),
                    objectif = Objectif.Gamer,
                    presetRgb = "Glacier Blanc",
                    description = Tr.T("L'esthétique poussée au rang d'architecture : châssis panoramique blanc, refroidissement liquide LCD blanc, mémoire assortie et RTX 5080 blanche prêts à sublimer un bureau moderne."),
                    explications = new[]
                    {
                        Tr.T("Châssis panoramique blanc : met en scène chaque composant sans montant gênant à l'angle."),
                        Tr.T("AIO 360 mm LCD + carte mère blanche + RAM blanche : cohérence visuelle complète du boîtier aux câbles."),
                        Tr.T("Ryzen 7 9800X3D + RTX 5080 : une bête de course autant qu'une pièce d'exposition."),
                        Tr.T("Alimentation 1000 W blanche ATX 3.1 : silence et propreté du câblage jusqu'au connecteur 12V-2x6.")
                    },
                    pieces = new[]
                    {
                        Id("boitier-pano-blanc", "boitier-moyen-blanc"),
                        Id("alim-1000-blanc", "alim-1000"),
                        Id("cm-x870-blanc", "cm-x870"),
                        "cpu-9800x3d",
                        Id("refroid-aio360-ecran-blanc", "refroid-aio360-ecran"),
                        Id("ram-32-blanc", "ram-32"),
                        "ssd-2",
                        Id("gpu-5080-blanc", "gpu-5080"),
                        "ecran-27-240-oled"
                    }
                },

                // 9. Budget Malin
                new ModelePC
                {
                    id = "preset-budget",
                    nom = Tr.T("Premier PC Budget Malin"),
                    accroche = Tr.T("Chaque euro optimisé : 32 Go DDR5, 12 Go VRAM et écran 180 Hz inclus"),
                    categorie = CategoriePreset.BudgetMalin,
                    badgeCategorie = NomCategorie(CategoriePreset.BudgetMalin),
                    objectif = Objectif.Gamer,
                    presetRgb = "Cyber Menthe",
                    description = Tr.T("Pas de superflu, 100 % efficace : une base AM5 évolutive avec 32 Go de DDR5, un processeur 6 cœurs rapide et une carte graphique 12 Go qui dépasse confortablement les 100 FPS en 1080p."),
                    explications = new[]
                    {
                        Tr.T("Plateforme AM5 (B650 + Ryzen 5 9600X) : évolutive facilement vers un futur processeur X3D."),
                        Tr.T("Radeon RX 7700 XT 12 Go : un tarif agressif tout en évitant le piège des cartes limitées à 8 Go."),
                        Tr.T("Arctic Freezer 36 : ventirad imbattable sous 30 € qui garde le 9600X au frais."),
                        Tr.T("Écran 24\" 1080p 180 Hz IPS inclus : fluidité immédiate dès le premier allumage.")
                    },
                    pieces = new[]
                    {
                        "boitier-mini-aere",
                        "alim-650",
                        "cm-b650",
                        "cpu-9600x",
                        "refroid-tour",
                        "ram-32-6400",
                        Id("ssd-1-eco", "ssd-1"),
                        "gpu-7700xt",
                        "ecran-24-180"
                    }
                },

                // 10. Extreme Ultime
                new ModelePC
                {
                    id = "preset-extreme",
                    nom = Tr.T("Titan Ultime 2026"),
                    accroche = Tr.T("Aucune limite : Ryzen 9 9950X3D, RTX 5090 32 Go et 4K QD-OLED 240 Hz"),
                    categorie = CategoriePreset.ExtremeUltime,
                    badgeCategorie = NomCategorie(CategoriePreset.ExtremeUltime),
                    objectif = Objectif.Gamer,
                    presetRgb = "Spectre Thermique",
                    description = Tr.T("La vitrine technologique absolue de 2026 : capable aussi bien de dominer la 4K Path Tracing que d'exécuter des modèles d'IA 32B en local dans ses 32 Go de VRAM GDDR7."),
                    explications = new[]
                    {
                        Tr.T("Ryzen 9 9950X3D (16 cœurs, 128 Mo de cache) : champion absolu en jeu ET en calcul lourd."),
                        Tr.T("RTX 5090 32 Go : 21 760 cœurs CUDA et 32 Go de VRAM, seule carte grand public à ce niveau."),
                        Tr.T("Grande tour panoramique + AIO 420 mm + bloc Titanium : dissipation et stabilité électrique sans compromis."),
                        Tr.T("64 Go DDR5-6400 + 8 To tout-SSD (4 To PCIe 5.0 + 4 To SATA) : espace et vitesse royaux.")
                    },
                    pieces = new[]
                    {
                        "boitier-grand-vitre",
                        Id("alim-1300-titanium", "alim-1600"),
                        "cm-x870e-extreme",
                        "cpu-9950x3d",
                        "refroid-aio420",
                        "ram-64-6400",
                        Id("ssd-4-samsung-pcie5", "ssd-4-pcie5"),
                        Id("ssd-sata-8", "ssd-sata-4"),
                        Id("gpu-5090-flagship", "gpu-5090"),
                        "ecran-32-4k-240"
                    }
                }
            };
        }
    }
}
