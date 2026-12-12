using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Les points entre lesquels circulent l'energie et les donnees dans le mode Comprendre.
    public enum Noeud { Alimentation, CarteMere, Processeur, Memoire, Stockage, CarteGraphique, Ecran }

    // Un flux d'un point a un autre pendant une etape.
    public class Lien
    {
        public Noeud de;
        public Noeud vers;
        public Color couleur;
        public float debit = 1f;   // 1 = normal, moins = plus lent
        public bool sature;        // goulot : le flux passe au rouge et ralentit
        public Debits.Liaison? liaison;   // liaison imposee par le scenario (un disque dur au lieu du SSD, par exemple)
    }

    // Une etape d'un scenario : ce qui circule, et ce que cela occupe dans la machine.
    public class Etape
    {
        public string titre;
        public string texte;
        public readonly List<Lien> liens = new List<Lien>();
        public int coeurs;      // coeurs du processeur au travail
        public float ramGo;     // memoire vive demandee
        public float vramGo;    // memoire video demandee
        public string alerte;   // goulot ou depassement propre a cette configuration
    }

    public class Scenario
    {
        public string nom;
        public string resume;
        public bool calculReparti;
        public readonly List<Etape> etapes = new List<Etape>();
    }
}
