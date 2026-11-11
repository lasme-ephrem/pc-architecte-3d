using System.Collections.Generic;

namespace PCArchitecte
{
    // Les mots techniques du jeu, expliques en une ou deux phrases simples.
    public static class Glossaire
    {
        public struct Terme
        {
            public string mot;          // tel qu'on l'affiche
            public string[] formes;     // ce qu'on cherche dans les textes (minuscules)
            public string definition;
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

        static void Construire()
        {
            termes = new List<Terme>();
            void T(string mot, string definition, params string[] formes) =>
                termes.Add(new Terme { mot = Tr.T(mot), definition = Tr.T(definition), formes = formes.Length > 0 ? formes : new[] { mot.ToLower() } });

            T("Cœur", "Une unité de calcul du processeur. Chaque cœur exécute un programme à la fois : plus il y en a, plus on fait de choses en parallèle.", "cœur", "core");
            T("Cache", "Petite mémoire ultra-rapide gravée dans le processeur. Elle garde sous la main les données les plus utilisées, pour ne pas attendre la mémoire vive.", "cache");
            T("Socket", "Le support de la carte mère où se pose le processeur. Sa forme impose la marque et la génération du processeur.", "socket");
            T("Mémoire vive", "L'espace de travail du PC : très rapide, mais tout s'efface quand on coupe le courant.", "mémoire vive", "ram", "memory");
            T("DDR5", "La norme actuelle des barrettes de mémoire vive. Une barrette DDR4 ne rentre pas dans une fente DDR5.", "ddr5", "ddr4");
            T("Double canal", "Deux barrettes lues en même temps par le processeur : le débit de la mémoire double.", "double canal", "dual channel");
            T("Mémoire vidéo", "La mémoire propre à la carte graphique (VRAM). Elle contient les textures d'un jeu ou le modèle d'une IA.", "mémoire vidéo", "vram", "video memory");
            T("SSD", "Disque sans pièce mobile, fait de mémoire flash. Il garde les fichiers même éteint, bien plus vite qu'un disque dur.", "ssd");
            T("NVMe", "La façon dont un SSD moderne parle au PC, directement par les lignes PCIe : plusieurs fois plus rapide que l'ancien SATA.", "nvme");
            T("SATA", "L'ancienne liaison des disques, par câble. Limitée à environ 550 Mo/s.", "sata");
            T("PCIe", "Les lignes à très haut débit de la carte mère, pour la carte graphique et les SSD. Chaque génération double le débit de la précédente.", "pcie");
            T("M.2", "Le petit emplacement de la carte mère où se visse un SSD à plat.", "m.2");
            T("Micrologiciel", "Le petit programme (UEFI) stocké sur la carte mère, qui réveille et vérifie les pièces avant de lancer le système.", "micrologiciel", "uefi", "firmware");
            T("Système d'exploitation", "Le programme de base (Windows, Linux) qui fait tourner tous les autres.", "système d'exploitation", "operating system");
            T("Pâte thermique", "Une pâte grise qui comble les creux microscopiques entre le processeur et son refroidisseur, pour que la chaleur passe.", "pâte thermique", "thermal paste");
            T("Watercooling", "Refroidissement par liquide : une pompe pousse le liquide du processeur vers un radiateur ventilé.", "watercooling", "liquid cool");
            T("Ventirad", "Un radiateur à ailettes et son ventilateur, posés sur le processeur.", "ventirad", "air cooler");
            T("Caloduc", "Tube de cuivre qui transporte la chaleur du processeur vers les ailettes du radiateur.", "caloduc", "heat pipe");
            T("Goulot d'étranglement", "La pièce la plus lente d'une chaîne, qui retient toutes les autres.", "goulot", "bottleneck");
            T("Images par seconde", "Le nombre d'images que le PC calcule chaque seconde. À partir de 60, le mouvement paraît fluide.", "images par seconde", "images/s", "frames per second");
            T("Hertz", "Le nombre d'images par seconde qu'un écran peut afficher. Un écran 60 Hz ne montre jamais plus de 60 images.", "hz", "hertz");
            T("Définition", "Le nombre de pixels de l'image : 1080p, 1440p, 4K. Plus il y en a, plus la carte graphique travaille.", "définition", "1080p", "1440p", "4k", "resolution");
            T("Ray tracing", "Technique qui calcule le trajet de la lumière pour des reflets et des ombres réalistes. Très coûteuse pour la carte graphique.", "ray tracing");
            T("Texture", "Une image plaquée sur un objet 3D pour lui donner son aspect. Les textures occupent la mémoire vidéo.", "texture");
            T("Modèle d'IA", "Un énorme tableau de nombres obtenu par entraînement. Pour répondre, la machine le parcourt en entier à chaque mot.", "modèle", "model");
            T("Jeton", "Un petit morceau de mot. Les modèles de langage lisent et écrivent jeton par jeton.", "jeton", "token");
            T("Entraînement", "L'ajustement des nombres d'un modèle d'IA à partir d'exemples. Bien plus gourmand que le simple usage du modèle.", "entraîn", "training");
            T("CUDA", "Les outils de calcul de Nvidia, sur lesquels la plupart des logiciels d'IA sont d'abord écrits.", "cuda");
            T("Watt", "L'unité de puissance électrique. Presque tous les watts consommés par un PC ressortent en chaleur.", " w ", "watt");
            T("80 Plus", "Le label de rendement des alimentations : Bronze, Gold, Platinum, Titanium. Plus il est élevé, moins de courant part en chaleur.", "80 plus", "rendement", "efficiency");
            T("12V-2x6", "Le connecteur d'alimentation des cartes graphiques récentes : un seul câble pour jusqu'à 600 W.", "12v-2x6");
            T("ATX", "La taille standard des cartes mères et des boîtiers. Le micro-ATX est sa version raccourcie.", "atx");
            T("3D V-Cache", "Une couche de cache empilée sur le processeur (chez AMD) : très efficace en jeu.", "v-cache");
            T("Cœur économe", "Un petit cœur peu gourmand (chez Intel) qui s'occupe des tâches de fond pendant que les cœurs rapides font le gros du travail.", "économe", "efficient core");
            T("Veille", "État où le PC coupe presque tout sauf la mémoire vive, pour repartir en une seconde.", "veille", "sleep");
            T("Débit", "La quantité de données qui passe par seconde dans une liaison, en Mo/s ou Go/s.", "débit", "go/s", "mo/s");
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
    }
}
