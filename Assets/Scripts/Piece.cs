using UnityEngine;

namespace PCArchitecte
{
    // Ordre = ordre de montage conseille.
    public enum Emplacement
    {
        Boitier,
        Alimentation,
        CarteMere,
        Processeur,
        Refroidissement,
        Memoire,
        Stockage,
        CarteGraphique
    }

    public enum Objectif { Gamer, IA }

    public enum TypeRefroidissement { Tour, DoubleTour, Watercooling360 }

    // Une piece du catalogue. Seuls les champs utiles a son emplacement sont remplis.
    public class Piece
    {
        public string id;
        public string nom;
        public string marque;
        public Emplacement emplacement;
        public int prix;            // euros, indicatif
        public string resume;
        public Color teinte = Color.white;

        public string socket;       // processeur, carte mere
        public string typeMemoire;  // memoire, carte mere
        public string format;       // carte mere : ATX ou mATX
        public string formatsAcceptes; // boitier
        public float hauteur;       // boitier, en unites de scene
        public int longueurGpuMaxMm;   // boitier
        public bool accepteRadiateur360; // boitier

        public int watts;           // consommation en charge (processeur, carte graphique)
        public int coeurs;
        public int coeursEconomes;  // processeur : petits coeurs (les autres sont rapides)
        public int cacheMo;         // processeur : cache partage L3
        public int coeursGraphiques; // carte graphique : coeurs de calcul
        public int indiceJeu;       // 0 a 100
        public int indiceCalcul;    // 0 a 100
        public int vramGo;
        public int longueurMm;      // carte graphique
        public int capaciteGo;      // memoire, stockage
        public int barrettes;       // memoire
        public int puissanceW;      // alimentation
        public int dissipationW;    // refroidissement
        public TypeRefroidissement typeRefroidissement;
        public string norme;        // stockage : PCIe 4.0 / 5.0, alimentation : ATX 3.1

        // Boitier : cette carte mere y rentre-t-elle ? (comparaison exacte : « mATX » n'est pas « ATX »)
        public bool AccepteFormat(string formatCarte)
        {
            if (string.IsNullOrEmpty(formatsAcceptes)) return false;
            foreach (var f in formatsAcceptes.Split(','))
                if (f.Trim() == formatCarte) return true;
            return false;
        }

        public string LigneSpecs()
        {
            switch (emplacement)
            {
                case Emplacement.Boitier:
                    return $"Cartes mères : {formatsAcceptes.Replace(",", ", ")} · Carte graphique jusqu'à {longueurGpuMaxMm} mm";
                case Emplacement.Alimentation:
                    return $"{puissanceW} W · {norme}";
                case Emplacement.CarteMere:
                    return $"Socket {socket} · {typeMemoire} · format {format}";
                case Emplacement.Processeur:
                    return $"Socket {socket} · {coeurs} cœurs · {watts} W";
                case Emplacement.Refroidissement:
                    return $"Dissipe jusqu'à {dissipationW} W";
                case Emplacement.Memoire:
                    return $"{capaciteGo} Go ({barrettes} barrettes) · {typeMemoire}";
                case Emplacement.Stockage:
                    return $"{(capaciteGo >= 1000 ? (capaciteGo / 1000) + " To" : capaciteGo + " Go")} · {norme}";
                case Emplacement.CarteGraphique:
                    return $"{vramGo} Go de mémoire vidéo · {watts} W · {longueurMm} mm";
            }
            return "";
        }
    }
}
