using UnityEngine;

namespace PCArchitecte
{
    // Les gestes qui terminent un montage : verrouiller, visser, brancher.
    public enum Finition
    {
        LevierSocket,
        PateThermique,
        ClipsMemoire,
        VisStockage,
        VisCarteGraphique,
        Cable24Broches,
        CableProcesseur,
        CableCarteGraphique,
        CableVentilateurs,
        CableDisque,
        CableEcran,
        RangerCables,
        CableCarteGraphique2    // ajoute en dernier : les codes de partage numerotent les gestes dans cet ordre
    }

    public static class Finitions
    {
        public static readonly Finition[] Toutes = (Finition[])System.Enum.GetValues(typeof(Finition));

        public static string Nom(Finition f)
        {
            switch (f)
            {
                case Finition.LevierSocket: return Tr.T("Rabattre le levier du socket");
                case Finition.PateThermique: return Tr.T("Déposer la pâte thermique");
                case Finition.ClipsMemoire: return Tr.T("Enclencher les clips des barrettes");
                case Finition.VisStockage: return Tr.T("Visser le SSD");
                case Finition.VisCarteGraphique: return Tr.T("Visser la carte graphique");
                case Finition.Cable24Broches: return Tr.T("Brancher le câble 24 broches");
                case Finition.CableProcesseur: return Tr.T("Brancher le câble du processeur");
                case Finition.CableCarteGraphique: return Tr.T("Brancher le câble de la carte graphique");
                case Finition.CableVentilateurs: return Tr.T("Brancher les ventilateurs");
                case Finition.CableDisque: return Tr.T("Brancher le second disque");
                case Finition.CableEcran: return Tr.T("Brancher l'écran sur la carte graphique");
                case Finition.RangerCables: return Tr.T("Ranger les câbles derrière le plateau");
                case Finition.CableCarteGraphique2: return Tr.T("Brancher le câble de la seconde carte graphique");
            }
            return f.ToString();
        }

        // Pourquoi ce geste compte.
        public static string Role(Finition f)
        {
            switch (f)
            {
                case Finition.LevierSocket: return Tr.T("Le levier plaque le processeur sur ses contacts. Ouvert, le processeur n'est pas maintenu.");
                case Finition.PateThermique: return Tr.T("Un grain de pâte comble les creux microscopiques entre le processeur et le refroidisseur : sans elle, la chaleur passe mal.");
                case Finition.ClipsMemoire: return Tr.T("Une barrette doit être poussée jusqu'au « clic » des deux clips. Mal enclenchée, le PC refuse de démarrer.");
                case Finition.VisStockage: return Tr.T("Une petite vis tient le SSD à plat contre la carte mère.");
                case Finition.VisCarteGraphique: return Tr.T("Deux vis fixent la carte graphique à l'arrière du boîtier : son poids ne doit pas reposer sur le port.");
                case Finition.Cable24Broches: return Tr.T("Le gros câble 24 broches alimente toute la carte mère.");
                case Finition.CableProcesseur: return Tr.T("Le processeur a son propre câble 8 broches, en haut de la carte mère. On l'oublie souvent.");
                case Finition.CableCarteGraphique: return Tr.T("Le port de la carte mère ne fournit que 75 W : la carte graphique a besoin de son câble 12V-2x6.");
                case Finition.CableVentilateurs: return Tr.T("Les ventilateurs du boîtier se branchent sur la carte mère, qui règle leur vitesse.");
                case Finition.CableDisque: return Tr.T("Un disque SATA a deux câbles : un vers la carte mère pour les données, un vers l'alimentation.");
                case Finition.CableEcran: return Tr.T("L'écran se branche à l'arrière de la carte graphique, jamais sur la carte mère : sinon la carte graphique ne sert à rien.");
                case Finition.RangerCables: return Tr.T("Les câbles passent derrière le plateau de la carte mère et ressortent par les passe-câbles : l'air circule mieux, et c'est plus propre.");
                case Finition.CableCarteGraphique2: return Tr.T("Chaque carte graphique a son propre câble : deux cartes, deux câbles, et une alimentation qui fournit les deux.");
            }
            return "";
        }

        // Les pieces qui doivent etre en place pour que ce geste ait un sens.
        public static Emplacement[] Requis(Finition f)
        {
            switch (f)
            {
                case Finition.LevierSocket:
                case Finition.PateThermique: return new[] { Emplacement.Processeur };
                case Finition.ClipsMemoire: return new[] { Emplacement.Memoire };
                case Finition.VisStockage: return new[] { Emplacement.Stockage };
                case Finition.VisCarteGraphique: return new[] { Emplacement.CarteGraphique };
                case Finition.Cable24Broches:
                case Finition.CableProcesseur: return new[] { Emplacement.Alimentation, Emplacement.CarteMere };
                case Finition.CableCarteGraphique: return new[] { Emplacement.Alimentation, Emplacement.CarteGraphique };
                case Finition.CableVentilateurs: return new[] { Emplacement.Boitier, Emplacement.CarteMere };
                case Finition.CableDisque: return new[] { Emplacement.StockageSecondaire, Emplacement.CarteMere };
                case Finition.CableEcran: return new[] { Emplacement.Ecran, Emplacement.CarteGraphique };
                case Finition.RangerCables: return new[] { Emplacement.Alimentation, Emplacement.CarteMere };
                case Finition.CableCarteGraphique2: return new[] { Emplacement.Alimentation, Emplacement.CarteGraphique2 };
            }
            return new Emplacement[0];
        }

        // Facultatif : le PC marche sans, le diagnostic le conseille seulement.
        public static bool Facultative(Finition f) => f == Finition.RangerCables;

        // Les cables qui doivent etre branches avant d'etre ranges.
        public static readonly Finition[] Cables = { Finition.Cable24Broches, Finition.CableProcesseur, Finition.CableCarteGraphique, Finition.CableVentilateurs, Finition.CableDisque, Finition.CableCarteGraphique2 };

        // Sous quelle etape du montage le geste est liste.
        public static Emplacement Etape(Finition f)
        {
            switch (f)
            {
                case Finition.LevierSocket:
                case Finition.PateThermique:
                case Finition.CableProcesseur: return Emplacement.Processeur;
                case Finition.ClipsMemoire: return Emplacement.Memoire;
                case Finition.VisStockage: return Emplacement.Stockage;
                case Finition.VisCarteGraphique:
                case Finition.CableCarteGraphique: return Emplacement.CarteGraphique;
                case Finition.CableDisque: return Emplacement.StockageSecondaire;
                case Finition.CableEcran: return Emplacement.Ecran;
                case Finition.RangerCables: return Emplacement.Alimentation;
                case Finition.CableCarteGraphique2: return Emplacement.CarteGraphique2;
            }
            return Emplacement.CarteMere;
        }
    }
}
