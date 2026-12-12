using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    // Mise a niveau sur trois ans : on garde son PC, les jeux (ou les modeles d'IA) s'alourdissent chaque annee,
    // et on dispose d'une cagnotte annuelle pour le faire evoluer. Les pieces retirees ne rapportent rien.
    public class MiseANiveau : MonoBehaviour
    {
        public const int Duree = 3;
        public const int ParAn = 600;
        public const float Alourdissement = 1.3f;   // ce que les nouveautes d'une annee demandent en plus
        public const int CibleJeu = 60;              // images par seconde dans le jeu d'aventure
        public const int CibleIA = 15;               // jetons par seconde sur le modele moyen

        public bool Actif { get; private set; }
        public int Annee { get; private set; }       // 0 = aujourd'hui (2026)
        public int Cagnotte { get; private set; }
        public bool Fini => Annee >= Duree;
        public readonly List<bool> Reussites = new List<bool>();
        public readonly List<int> Resultats = new List<int>();
        public int TotalDepense { get; private set; }
        public event Action Change;

        Atelier atelier;
        List<string> piecesDebutAnnee = new List<string>();

        void Awake() => atelier = GetComponent<Atelier>();

        void Start() => atelier.Config.Changee += _ => { if (Actif) Change?.Invoke(); };

        public static int AnneeCalendrier(int annee) => 2026 + annee;

        public void Commencer()
        {
            if (Actif) return;
            if (!Diagnostic.Analyser(atelier.Config).Pret)
            {
                atelier.Dire(Tr.T("Il faut un PC qui démarre pour le faire vieillir."), Niveau.Attention);
                return;
            }
            atelier.Eclatee.Quitter();
            Actif = true;
            Annee = 0;
            Cagnotte = ParAn;
            TotalDepense = 0;
            Reussites.Clear();
            Resultats.Clear();
            piecesDebutAnnee = atelier.Config.Pieces.Select(p => p.id).ToList();
            Change?.Invoke();
        }

        public void Arreter()
        {
            if (!Actif) return;
            Actif = false;
            Change?.Invoke();
        }

        // Ce que coutent les pieces ajoutees depuis le debut de l'annee.
        public int Depenses => DepensesDepuis(atelier.Config, piecesDebutAnnee);

        public static int DepensesDepuis(Configuration c, IEnumerable<string> avant)
        {
            var disponibles = new List<string>(avant);
            return c.Pieces.Where(p => !disponibles.Remove(p.id)).Sum(p => p.prix);
        }

        // Performance du PC face aux nouveautes de l'annee suivante.
        public int PerformanceAnneeSuivante() => Performance(atelier.Config, Annee + 1);

        public static int Performance(Configuration c, int annee)
        {
            var m = Mesures.Calculer(c);
            float facteur = Mathf.Pow(Alourdissement, annee);
            if (c.Objectif == Objectif.Gamer)
                return m.jeux.Count > 1 ? Mathf.RoundToInt(m.jeux[1].imagesCalculees / facteur) : 0;
            return m.ia.Count > 1 && m.ia[1].seCharge ? Mathf.RoundToInt(m.ia[1].jetonsParSeconde / facteur) : 0;
        }

        public int Cible => atelier.Config.Objectif == Objectif.Gamer ? CibleJeu : CibleIA;

        public string Raison()
        {
            if (!Diagnostic.Analyser(atelier.Config).Pret) return Tr.T("Le PC doit démarrer avant de passer à l'année suivante.");
            if (Depenses > Cagnotte) return Tr.T("Tu dépasses ta cagnotte de {0}.", Tr.Prix(Depenses - Cagnotte));
            return null;
        }

        public void AnneeSuivante()
        {
            if (!Actif || Fini || Raison() != null) return;
            int depense = Depenses;
            TotalDepense += depense;
            int perf = PerformanceAnneeSuivante();
            Annee++;
            Resultats.Add(perf);
            Reussites.Add(perf >= Cible);
            Cagnotte = Cagnotte - depense + (Fini ? 0 : ParAn);
            piecesDebutAnnee = atelier.Config.Pieces.Select(p => p.id).ToList();
            var sons = GetComponent<Sons>();
            if (Fini)
            {
                int bonnes = Reussites.Count(r => r);
                Sauvegardes.Stats.anneesReussies = Mathf.Max(Sauvegardes.Stats.anneesReussies, bonnes);
                Sauvegardes.EnregistrerStats();
                if (bonnes == Duree) Succes.Debloquer("visionnaire", atelier);
                if (sons) sons.Jouer(bonnes == Duree ? Sons.Type.Reussite : Sons.Type.Selection);
            }
            else if (sons) sons.Jouer(perf >= Cible ? Sons.Type.Etoile : Sons.Type.Erreur);
            Change?.Invoke();
        }
    }
}
