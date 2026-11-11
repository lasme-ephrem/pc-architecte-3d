using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Troisieme vague du catalogue (version 3.0) : le materiel pense pour l'IA locale.
    // Comme les precedentes, ces pieces sont ajoutees APRES les autres pour que les codes de partage deja donnes restent valables.
    // Leurs prix et leurs references viennent des releves (References), comme pour tout le catalogue.
    public static class CatalogueIA
    {
        public static void Ajouter(List<Piece> l)
        {
            // ---------- Cartes meres a deux ports relies au processeur : elles acceptent deux cartes graphiques (x8/x8)
            void Carte(string id, string nom, string marque, int prix, string resume, string socket) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteMere, prix = prix, resume = resume, socket = socket,
                    typeMemoire = "DDR5", format = "ATX", generationPcie = 5, wifi = true, deuxCartesGraphiques = true, teinte = Palette.CarteMere });
            Carte("cm-x870e-creator", "Carte mère X870E ATX deux cartes graphiques", "AMD AM5", 425,
                "Pensée pour la création et l'IA : deux ports de carte graphique reliés au processeur, réseau 10 Gbit/s.", "AM5");
            Carte("cm-z890-creator", "Carte mère Z890 ATX deux cartes graphiques", "Intel LGA1851", 460,
                "L'équivalent Intel : deux cartes graphiques côte à côte, chacune sur 8 lignes PCIe.", "LGA1851");

            // ---------- Cartes graphiques pour l'IA : beaucoup de mémoire vidéo d'abord
            void Gpu(string id, string nom, string marque, int prix, string resume, int vram, int watts, int mm, int jeu, int ia, int coeursGpu, int bruit, Color teinte) =>
                l.Add(new Piece { id = id, nom = nom, marque = marque, emplacement = Emplacement.CarteGraphique, prix = prix, resume = resume, vramGo = vram, watts = watts,
                    longueurMm = mm, indiceJeu = jeu, indiceIA = ia, coeursGraphiques = coeursGpu, bruitDb = bruit, teinte = teinte });
            Gpu("gpu-3090-occasion", "GeForce RTX 3090 d'occasion", "Nvidia", 800,
                "La carte fétiche de l'IA à petit budget : 24 Go de mémoire vidéo pour le prix d'une carte de milieu de gamme. D'occasion, sans garantie.", 24, 350, 320, 62, 58, 10496, 40, Palette.Valide);
            Gpu("gpu-b60", "Intel Arc Pro B60 24 Go", "Intel", 960,
                "Une carte professionnelle modeste mais dotée de 24 Go : lente, sobre, faite pour être montée par deux.", 24, 200, 270, 36, 28, 0, 34, Palette.Accent);
            Gpu("gpu-r9700", "Radeon AI PRO R9700 32 Go", "AMD", 2000,
                "La puce de la RX 9070 XT avec deux fois plus de mémoire vidéo : 32 Go pour charger de gros modèles.", 32, 300, 270, 66, 48, 4096, 38, Palette.Erreur);
            Gpu("gpu-pro-5000", "RTX PRO 5000 48 Go", "Nvidia", 7800,
                "Carte de station de travail : 48 Go de mémoire vidéo dans une carte fine à turbine, conçue pour être empilée.", 48, 300, 270, 78, 72, 14080, 39, Palette.Valide);
            Gpu("gpu-pro-6000", "RTX PRO 6000 96 Go", "Nvidia", 20000,
                "Le sommet des stations de travail : 96 Go de mémoire vidéo, de quoi charger seule un très grand modèle.", 96, 600, 305, 99, 100, 24064, 41, Palette.Valide);
        }
    }
}
