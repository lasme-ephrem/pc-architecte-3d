using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PCArchitecte
{
    public enum CategorieGlossaire
    {
        Architecture,
        Graphique,
        IA,
        Refroidissement,
        Alimentation,
        Stockage,
        Overclocking,
        Ecrans
    }

    // Les mots techniques du jeu (65 entrees classees en 8 categories), expliques clairement pour tous.
    public static class Glossaire
    {
        public struct Terme
        {
            public string mot;                 // tel qu'on l'affiche
            public string[] formes;            // ce qu'on cherche dans les textes (minuscules)
            public string definition;
            public CategorieGlossaire categorie;
            public string exemple;             // repere concret / ordre de grandeur
        }

        static List<Terme> termes;

        public static List<Terme> Termes
        {
            get
            {
                if (termes == null) Construire();
                return termes;
            }
        }

        // A appeler quand la langue change : les definitions sont traduites a la construction.
        public static void Oublier() => termes = null;

        public static string NomCategorie(CategorieGlossaire cat)
        {
            switch (cat)
            {
                case CategorieGlossaire.Architecture: return Tr.T("Architecture & CPU");
                case CategorieGlossaire.Graphique: return Tr.T("Graphique & 3D");
                case CategorieGlossaire.IA: return Tr.T("IA & VRAM");
                case CategorieGlossaire.Refroidissement: return Tr.T("Refroidissement & Air");
                case CategorieGlossaire.Alimentation: return Tr.T("Alimentation & Énergie");
                case CategorieGlossaire.Stockage: return Tr.T("Stockage & Bus");
                case CategorieGlossaire.Overclocking: return Tr.T("Overclocking & BIOS");
                default: return Tr.T("Écrans & Couleurs");
            }
        }

        public static List<Terme> PourCategorie(CategorieGlossaire cat)
        {
            var res = new List<Terme>();
            foreach (var t in Termes)
                if (t.categorie == cat) res.Add(t);
            return res;
        }

        public static List<Terme> Rechercher(string requete, CategorieGlossaire? filtre = null)
        {
            string q = Normaliser(requete);
            var res = new List<Terme>();
            foreach (var t in Termes)
            {
                if (filtre.HasValue && t.categorie != filtre.Value) continue;
                if (string.IsNullOrEmpty(q))
                {
                    res.Add(t);
                    continue;
                }
                if (Normaliser(t.mot).Contains(q) || Normaliser(t.definition).Contains(q) || Normaliser(t.exemple).Contains(q))
                {
                    res.Add(t);
                    continue;
                }
                if (t.formes != null)
                {
                    foreach (var f in t.formes)
                        if (Normaliser(f).Contains(q)) { res.Add(t); break; }
                }
            }
            return res;
        }

        static void Construire()
        {
            termes = new List<Terme>();
            void T(CategorieGlossaire cat, string mot, string definition, string exemple, params string[] formes) =>
                termes.Add(new Terme
                {
                    categorie = cat,
                    mot = Tr.T(mot),
                    definition = Tr.T(definition),
                    exemple = Tr.T(exemple),
                    formes = formes.Length > 0 ? formes : new[] { mot.ToLower() }
                });

            // ---------------- Architecture & CPU (8)
            T(CategorieGlossaire.Architecture, "Cœur",
                "Une unité de calcul du processeur. Chaque cœur exécute un programme à la fois : plus il y en a, plus on fait de choses en parallèle.",
                "6 à 8 cœurs suffisent pour jouer ; 12 à 24 cœurs accélèrent montage vidéo, 3D et compilation.",
                "cœur", "core");
            T(CategorieGlossaire.Architecture, "Cache",
                "Petite mémoire ultra-rapide gravée dans le processeur. Elle garde sous la main les données les plus utilisées, pour ne pas attendre la mémoire vive.",
                "Un accès au cache L3 prend une dizaine de nanosecondes, contre cinq fois plus en RAM.",
                "cache");
            T(CategorieGlossaire.Architecture, "Socket",
                "Le support de la carte mère où se pose le processeur. Sa forme impose la marque et la génération du processeur.",
                "AM5 pour les AMD Ryzen 7000/9000 ; LGA1851 pour les Intel Core Ultra série 200.",
                "socket");
            T(CategorieGlossaire.Architecture, "3D V-Cache",
                "Une couche de cache empilée sur le processeur (chez AMD) : très efficace en jeu.",
                "Les Ryzen 7 9800X3D (96 Mo) et Ryzen 9 9950X3D (128 Mo) excellent en fluidité de jeu.",
                "v-cache");
            T(CategorieGlossaire.Architecture, "Cœur économe",
                "Un petit cœur peu gourmand (chez Intel) qui s'occupe des tâches de fond pendant que les cœurs rapides font le gros du travail.",
                "Un Core Ultra 9 285K combine 8 cœurs rapides (P-Cores) et 16 cœurs économes (E-Cores).",
                "économe", "efficient core");
            T(CategorieGlossaire.Architecture, "Thread",
                "Un fil d'exécution logique géré par un cœur de processeur. Grâce au SMT, un seul cœur physique peut traiter deux threads en parallèle.",
                "Un processeur 8 cœurs / 16 threads répartit mieux les tâches de calcul et de compression.",
                "thread", "smt", "hyper-threading");
            T(CategorieGlossaire.Architecture, "NPU",
                "Une petite puce d'intelligence artificielle intégrée au processeur, dédiée aux tâches locales légères à très faible consommation.",
                "Flou d'arrière-plan webcam, transcription vocale ou effets temps réel consomment quelques watts seulement.",
                "npu", "puce d'ia");
            T(CategorieGlossaire.Architecture, "Chipset",
                "La puce maîtresse de la carte mère qui gère les ports USB, les emplacements M.2, le réseau et les lignes PCIe secondaires.",
                "Un chipset X870E ou Z890 offre davantage de lignes PCIe 5.0 et de connectique qu'un A620 ou H810.",
                "chipset", "b850", "x870", "z890");

            // ---------------- Graphique & 3D (8)
            T(CategorieGlossaire.Graphique, "Ray tracing",
                "Technique qui calcule le trajet de la lumière pour des reflets et des ombres réalistes. Très coûteuse pour la carte graphique.",
                "Les cartes modernes disposent de cœurs RT matériels dédiés au calcul des intersections de rayons.",
                "ray tracing");
            T(CategorieGlossaire.Graphique, "Path tracing",
                "La forme la plus poussée du ray tracing : l'éclairage entier de la scène est simulé par rebonds physiques de rayons lumineux.",
                "Utilisé dans Cyberpunk 2077 Overdrive ou Alan Wake 2 : exige un GPU puissant et souvent l'upscaling IA.",
                "path tracing");
            T(CategorieGlossaire.Graphique, "Texture",
                "Une image plaquée sur un objet 3D pour lui donner son aspect. Les textures occupent la mémoire vidéo.",
                "En 4K Ultra, les textures haute définition peuvent à elles seules remplir plus de 12 Go de VRAM.",
                "texture");
            T(CategorieGlossaire.Graphique, "Images par seconde",
                "Le nombre d'images que le PC calcule chaque seconde. À partir de 60, le mouvement paraît fluide.",
                "60 FPS pour le solo confortable, 144 à 360+ FPS pour les jeux compétitifs nerveux.",
                "images par seconde", "images/s", "frames per second", "fps");
            T(CategorieGlossaire.Graphique, "1 % Low",
                "La moyenne du 1 % des images les plus lentes pendant une partie. Un 1 % Low élevé garantit l'absence de micro-saccades.",
                "Mieux vaut 120 FPS avec un 1 % Low à 95 qu'une pointe à 160 FPS chutant brutalement à 40.",
                "1 % low", "1% low", "micro-saccade");
            T(CategorieGlossaire.Graphique, "Upscaling (DLSS / FSR / XeSS)",
                "Technique qui calcule l'image dans une définition plus basse puis la reconstruit en haute définition grâce à l'IA ou à des algorithmes temporels.",
                "Permet de gagner 35 à 70 % de FPS en 4K avec une qualité visuelle presque indiscernable du natif.",
                "dlss", "fsr", "xess", "upscaling");
            T(CategorieGlossaire.Graphique, "Génération d'images",
                "Technologie d'IA (Frame Generation) qui intercale des images synthétiques entre deux images calculées pour multiplier la fluidité apparente.",
                "Idéale pour saturer un écran 240 Hz quand la base dépasse déjà 60 FPS réels.",
                "génération d'images", "frame generation");
            T(CategorieGlossaire.Graphique, "Goulot d'étranglement",
                "La pièce la plus lente d'une chaîne, qui retient toutes les autres.",
                "Un processeur d'entrée de gamme couplé à une RTX 5090 en 1080p empêche la carte de travailler à 100 %.",
                "goulot", "bottleneck");

            // ---------------- IA & VRAM (8)
            T(CategorieGlossaire.IA, "Mémoire vidéo",
                "La mémoire propre à la carte graphique (VRAM). Elle contient les textures d'un jeu ou le modèle d'une IA.",
                "12–16 Go pour jouer sereinement en 1440p/4K ; 24 à 96 Go pour exécuter de grands modèles d'IA locaux.",
                "mémoire vidéo", "vram", "video memory");
            T(CategorieGlossaire.IA, "Modèle d'IA",
                "Un énorme tableau de nombres obtenu par entraînement. Pour répondre, la machine le parcourt en entier à chaque mot.",
                "Un modèle de 32 milliards de paramètres pèse environ 20 Go une fois compressé en 4 bits.",
                "modèle", "model", "llm");
            T(CategorieGlossaire.IA, "Jeton",
                "Un petit morceau de mot. Les modèles de langage lisent et écrivent jeton par jeton.",
                "Une page de texte compte environ 500 jetons ; 20 jetons/s suffisent pour lire confortablement en direct.",
                "jeton", "token");
            T(CategorieGlossaire.IA, "Entraînement",
                "L'ajustement des nombres d'un modèle d'IA à partir d'exemples. Bien plus gourmand que le simple usage du modèle.",
                "Demande trois à quatre fois plus de mémoire vidéo que la simple discussion (inférence).",
                "entraîn", "training");
            T(CategorieGlossaire.IA, "CUDA",
                "Les outils de calcul de Nvidia, sur lesquels la plupart des logiciels d'IA sont d'abord écrits.",
                "Assure une compatibilité immédiate avec PyTorch, llama.cpp, ComfyUI et la majorité des moteurs locaux.",
                "cuda");
            T(CategorieGlossaire.IA, "Quantification",
                "Compression des poids d'un modèle d'IA (de 16 bits vers 8 ou 4 bits) pour diviser par deux ou quatre la VRAM nécessaire.",
                "En 4 bits (Q4_K_M), un modèle 70B passe de 140 Go à environ 40 Go avec très peu de perte.",
                "quantif", "4 bits", "8 bits");
            T(CategorieGlossaire.IA, "KV-Cache",
                "Espace de mémoire vidéo qui stocke les calculs intermédiaires de toute la conversation en cours pour éviter de tout recalculer.",
                "Allonger la fenêtre de contexte de 4K à 64K jetons peut consommer plusieurs Go de VRAM supplémentaires.",
                "kv-cache", "fenêtre de contexte", "contexte");
            T(CategorieGlossaire.IA, "Fine-tuning (LoRA)",
                "Méthode qui spécialise un modèle d'IA existant sur ton propre vocabulaire ou style en n'entraînant qu'une fine couche additionnelle.",
                "Un LoRA peut s'ajuster sur une seule carte de 24 Go, là où un entraînement complet exige un serveur.",
                "lora", "fine-tuning", "ajuster");

            // ---------------- Refroidissement & Air (8)
            T(CategorieGlossaire.Refroidissement, "Pâte thermique",
                "Une pâte grise qui comble les creux microscopiques entre le processeur et son refroidisseur, pour que la chaleur passe.",
                "Sans pâte thermique, une fine couche d'air isole le processeur qui dépasse instantanément 95 °C.",
                "pâte thermique", "thermal paste");
            T(CategorieGlossaire.Refroidissement, "Watercooling",
                "Refroidissement par liquide : une pompe pousse le liquide du processeur vers un radiateur ventilé.",
                "Un radiateur de 360 ou 420 mm encaisse facilement les processeurs de 170 à 250 W.",
                "watercooling", "liquid cool", "aio");
            T(CategorieGlossaire.Refroidissement, "Ventirad",
                "Un radiateur à ailettes et son ventilateur, posés sur le processeur.",
                "Simple, durable et sans risque de panne de pompe : un double tour rivalise avec un watercooling 240 mm.",
                "ventirad", "air cooler");
            T(CategorieGlossaire.Refroidissement, "Caloduc",
                "Tube de cuivre qui transporte la chaleur du processeur vers les ailettes du radiateur.",
                "À l'intérieur, un fluide s'évapore côté chaud et se condense côté froid pour conduire la chaleur très vite.",
                "caloduc", "heat pipe");
            T(CategorieGlossaire.Refroidissement, "Pression statique",
                "La force avec laquelle un ventilateur pousse l'air à travers un obstacle dense comme un radiateur ou un filtre à poussière.",
                "Les ventilateurs à pales larges et rapprochées privilégient la pression statique sur les radiateurs AIO.",
                "pression statique", "static pressure");
            T(CategorieGlossaire.Refroidissement, "Flux d'air",
                "La quantité d'air frais qui traverse le boîtier (de l'avant/bas vers l'arrière/haut) pour évacuer la chaleur accumulée.",
                "Une façade grillagée (mesh) offre souvent 10 à 15 °C de moins qu'une façade complètement fermée.",
                "flux d'air", "airflow", "aération");
            T(CategorieGlossaire.Refroidissement, "Limitation thermique",
                "Sécurité intégrée aux puces (throttling) qui réduit automatiquement leur fréquence lorsqu'elles approchent de 95 à 100 °C.",
                "Le PC ne grille pas, mais les images par seconde chutent tant que le refroidissement ne suit pas.",
                "throttle", "throttling", "limitation thermique");
            T(CategorieGlossaire.Refroidissement, "Décibel (dB)",
                "Unité logarithmique mesurant le bruit : chaque hausse de 3 dB correspond à un doublement de l'énergie sonore.",
                "Sous 30 dB : murmure quasi inaudible ; 35 dB : discret ; au-delà de 42 dB : souffle bien audible.",
                "décibel", " db");

            // ---------------- Alimentation & Energie (8)
            T(CategorieGlossaire.Alimentation, "Watt",
                "L'unité de puissance électrique. Presque tous les watts consommés par un PC ressortent en chaleur.",
                "Un PC de jeu moyen consomme 350 à 550 W en charge ; une station bi-GPU peut dépasser 900 W.",
                " w ", "watt");
            T(CategorieGlossaire.Alimentation, "80 Plus",
                "Le label de rendement des alimentations : Bronze, Gold, Platinum, Titanium. Plus il est élevé, moins de courant part en chaleur.",
                "Une alimentation Titanium (94 %) gaspille presque deux fois moins d'électricité qu'une Bronze (85 %).",
                "80 plus", "rendement", "efficiency");
            T(CategorieGlossaire.Alimentation, "12V-2x6",
                "Le connecteur d'alimentation des cartes graphiques récentes : un seul câble pour jusqu'à 600 W.",
                "Remplace le premier 12VHPWR avec des broches de détection raccourcies pour une meilleure sécurité mécanique.",
                "12v-2x6");
            T(CategorieGlossaire.Alimentation, "ATX 3.1",
                "Norme récente d'alimentation conçue pour absorber les pics brefs de courant (jusqu'à 2× la puissance nominale) des GPU modernes.",
                "Recommandée dès qu'on installe une RTX 5070 Ti, 5080 ou 5090 pour une stabilité parfaite.",
                "atx 3.1", "atx 3.0");
            T(CategorieGlossaire.Alimentation, "TDP",
                "Enveloppe thermique de référence (en watts) servant à dimensionner le refroidisseur d'un processeur ou d'une carte graphique.",
                "En mode boost, un processeur de 120 W de TDP peut consommer jusqu'à 162 W en pointe.",
                "tdp");
            T(CategorieGlossaire.Alimentation, "VRM",
                "Les étages d'alimentation de la carte mère situés autour du processeur : ils abaissent le 12 V à environ 1,1–1,3 V très propre.",
                "Des VRM robustes et refroidis par radiateur sont essentiels pour un processeur 16 cœurs ou l'overclocking.",
                "vrm");
            T(CategorieGlossaire.Alimentation, "Veille",
                "État où le PC coupe presque tout sauf la mémoire vive, pour repartir en une seconde.",
                "Un PC en veille consomme moins de 5 W, contre 50 à 80 W allumé au repos sur le bureau.",
                "veille", "sleep");
            T(CategorieGlossaire.Alimentation, "Modulaire",
                "Se dit d'une alimentation dont les câbles se branchent séparément : on n'installe que ceux qui servent vraiment.",
                "Facilite grandement le rangement des câbles derrière la carte mère et libère le flux d'air.",
                "modulaire", "modular");

            // ---------------- Stockage & Bus (12)
            T(CategorieGlossaire.Stockage, "Mémoire vive",
                "L'espace de travail du PC : très rapide, mais tout s'efface quand on coupe le courant.",
                "32 Go représentent le standard confortable pour jouer en 2026 ; 64 à 128 Go pour l'IA et la vidéo 4K/8K.",
                "mémoire vive", "ram", "memory");
            T(CategorieGlossaire.Stockage, "DDR5",
                "La norme actuelle des barrettes de mémoire vive. Une barrette DDR4 ne rentre pas dans une fente DDR5.",
                "Fréquences courantes de 5600 à 8000 MT/s ; les kits DDR5-6000 CL30 offrent un excellent équilibre.",
                "ddr5", "ddr4");
            T(CategorieGlossaire.Stockage, "Double canal",
                "Deux barrettes lues en même temps par le processeur : le débit de la mémoire double.",
                "Toujours préférer 2 × 16 Go plutôt qu'une seule barrette de 32 Go pour éviter de brider le CPU.",
                "double canal", "dual channel");
            T(CategorieGlossaire.Stockage, "SSD",
                "Disque sans pièce mobile, fait de mémoire flash. Il garde les fichiers même éteint, bien plus vite qu'un disque dur.",
                "Démarre le système en quelques secondes et élimine les bruits mécaniques de rotation.",
                "ssd");
            T(CategorieGlossaire.Stockage, "NVMe",
                "La façon dont un SSD moderne parle au PC, directement par les lignes PCIe : plusieurs fois plus rapide que l'ancien SATA.",
                "De 5 000 à plus de 14 500 Mo/s en lecture séquentielle sur un SSD PCIe 5.0.",
                "nvme");
            T(CategorieGlossaire.Stockage, "SATA",
                "L'ancienne liaison des disques, par câble. Limitée à environ 550 Mo/s.",
                "Parfaite pour un disque dur d'archivage ou un second SSD de grande capacité.",
                "sata");
            T(CategorieGlossaire.Stockage, "PCIe",
                "Les lignes à très haut débit de la carte mère, pour la carte graphique et les SSD. Chaque génération double le débit de la précédente.",
                "Un port PCIe 5.0 x16 atteint 63 Go/s par sens ; un port M.2 PCIe 5.0 x4 atteint environ 15 Go/s.",
                "pcie");
            T(CategorieGlossaire.Stockage, "M.2",
                "Le petit emplacement de la carte mère où se visse un SSD à plat.",
                "Le format le plus courant est le 2280 (22 mm de large pour 80 mm de long).",
                "m.2");
            T(CategorieGlossaire.Stockage, "Débit",
                "La quantité de données qui passe par seconde dans une liaison, en Mo/s ou Go/s.",
                "Un SSD PCIe 5.0 transfère l'équivalent d'un film 4K complet en moins de deux secondes.",
                "débit", "go/s", "mo/s");
            T(CategorieGlossaire.Stockage, "DirectStorage",
                "API moderne permettant au SSD NVMe d'envoyer les textures compressées presque directement au GPU, qui les décompresse en parallèle.",
                "Réduit les temps de chargement des mondes ouverts à une ou deux secondes et libère le processeur.",
                "directstorage");
            T(CategorieGlossaire.Stockage, "ATX",
                "La taille standard des cartes mères et des boîtiers. Le micro-ATX est sa version raccourcie.",
                "Une carte ATX offre généralement 3 à 5 ports M.2 et de la place pour une carte réseau ou un second GPU.",
                "atx");
            T(CategorieGlossaire.Stockage, "Format compact (SFF)",
                "Conception d'un ordinateur dans un volume réduit (mini-tour mATX ou Mini-ITX), exigeant une sélection précise des dimensions.",
                "Vérifie toujours la longueur maximale du GPU, la hauteur du ventirad et l'emplacement du radiateur.",
                "sff", "mini-tour", "compact");

            // ---------------- Overclocking & BIOS (7)
            T(CategorieGlossaire.Overclocking, "Micrologiciel",
                "Le petit programme (UEFI) stocké sur la carte mère, qui réveille et vérifie les pièces avant de lancer le système.",
                "C'est ici qu'on active EXPO/XMP, qu'on règle les courbes de ventilateurs ou le mode économie.",
                "micrologiciel", "uefi", "firmware", "bios");
            T(CategorieGlossaire.Overclocking, "Système d'exploitation",
                "Le programme de base (Windows, Linux) qui fait tourner tous les autres.",
                "Windows domine le jeu grand public ; Linux est très prisé pour les serveurs et stations d'IA locale.",
                "système d'exploitation", "operating system");
            T(CategorieGlossaire.Overclocking, "EXPO / XMP",
                "Profil enregistré sur les barrettes de RAM qui règle automatiquement leur vraie fréquence et latence dans le BIOS.",
                "Sans ce profil activé, un kit DDR5-6000 tourne souvent à seulement 4800 MHz par défaut.",
                "expo", "xmp", "profil mémoire");
            T(CategorieGlossaire.Overclocking, "Overclocking",
                "Augmentation manuelle des fréquences du processeur ou de la carte graphique au-delà de leurs réglages d'usine pour gagner en performances.",
                "Apporte souvent +5 à +12 % de performances, au prix d'une hausse de consommation et de chaleur.",
                "overclock", "surcadenc");
            T(CategorieGlossaire.Overclocking, "Undervolting",
                "Réduction fine de la tension électrique d'une puce tout en conservant sa fréquence : baisse nettement chaleur, bruit et watts.",
                "Un Curve Optimizer de -20 mV fait souvent gagner 5 à 8 °C sans perdre une seule image par seconde.",
                "undervolt", "curve optimizer");
            T(CategorieGlossaire.Overclocking, "Loterie du silicium",
                "Variations microscopiques de fabrication entre deux puces du même modèle : certaines montent plus haut ou tiennent une tension plus basse.",
                "Deux Ryzen 7 9800X3D identiques peuvent supporter l'un -30 mV et l'autre seulement -15 mV en toute stabilité.",
                "loterie du silicium", "binning");
            T(CategorieGlossaire.Overclocking, "Courbe PWM",
                "Courbe qui relie la température d'un composant à la vitesse de rotation (en %) de ses ventilateurs.",
                "Une bonne courbe garde les ventilateurs à 30 % au repos et n'accélère franchement qu'au-delà de 70 °C.",
                "pwm", "courbe de ventilation");

            // ---------------- Ecrans & Couleurs (6)
            T(CategorieGlossaire.Ecrans, "Hertz",
                "Le nombre d'images par seconde qu'un écran peut afficher. Un écran 60 Hz ne montre jamais plus de 60 images.",
                "144 à 240 Hz pour un confort polyvalent ; 360 à 480 Hz pour les compétiteurs Esport.",
                "hz", "hertz");
            T(CategorieGlossaire.Ecrans, "Définition",
                "Le nombre de pixels de l'image : 1080p, 1440p, 4K. Plus il y en a, plus la carte graphique travaille.",
                "La 4K (8,3 millions de pixels) demande quatre fois plus de pixels à dessiner que le 1080p (2,1 millions).",
                "définition", "1080p", "1440p", "4k", "resolution");
            T(CategorieGlossaire.Ecrans, "OLED / QD-OLED",
                "Technologie d'écran où chaque pixel produit sa propre lumière et peut s'éteindre complètement pour un noir absolu.",
                "Temps de réponse quasi instantané (0,03 ms) et contraste infini, idéal en jeu et en vidéo.",
                "oled", "qd-oled");
            T(CategorieGlossaire.Ecrans, "HDR",
                "Grande plage dynamique : étend l'écart entre les ombres profondes et les reflets très lumineux tout en enrichissant les couleurs.",
                "Un vrai HDR exige une dalle OLED ou Mini-LED capable de pics de luminosité élevés.",
                "hdr");
            T(CategorieGlossaire.Ecrans, "Synchronisation adaptative",
                "Technologie (G-Sync, FreeSync, VRR) qui adapte la fréquence de l'écran en temps réel au rythme exact de la carte graphique.",
                "Élimine les déchirures d'image (tearing) et rend fluides les légères variations de FPS.",
                "g-sync", "freesync", "adaptive sync", "vrr");
            T(CategorieGlossaire.Ecrans, "Latence d'affichage",
                "Le temps total (en millisecondes) entre ton action sur la souris et le moment où le pixel change à l'écran.",
                "Une fréquence élevée (240 Hz), un GPU non saturé à 100 % et une dalle OLED réduisent fortement la latence.",
                "latence", "réponse", "ms");
        }

        // Les termes du glossaire presents dans un texte, dans l'ordre du glossaire.
        public static List<Terme> Dans(string texte)
        {
            var trouves = new List<Terme>();
            if (string.IsNullOrEmpty(texte)) return trouves;
            string bas = " " + texte.ToLower() + " ";
            foreach (var t in Termes)
                foreach (var forme in t.formes)
                    if (bas.Contains(forme))
                    {
                        trouves.Add(t);
                        break;
                    }
            return trouves;
        }

        static string Normaliser(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string norm = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(norm.Length);
            for (int i = 0; i < norm.Length; i++)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(norm[i]) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(norm[i]));
            }
            return sb.ToString();
        }
    }
}
