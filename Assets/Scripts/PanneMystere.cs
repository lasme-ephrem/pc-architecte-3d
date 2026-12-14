using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    // Panne mystere : le jeu defait un geste en secret sur un PC qui marche.
    // Le joueur allume le PC, observe le symptome, puis choisit la cause parmi quatre hypotheses.
    public class PanneMystere : MonoBehaviour
    {
        // Gestes qui laissent un symptome visible au demarrage, et leur famille de symptome :
        // deux gestes de la meme famille donnent le meme symptome, ils ne sont jamais proposes ensemble.
        static readonly (Finition geste, int famille)[] Candidats =
        {
            (Finition.Cable24Broches, 0),
            (Finition.LevierSocket, 1), (Finition.CableProcesseur, 1),
            (Finition.ClipsMemoire, 2),
            (Finition.CableCarteGraphique, 3), (Finition.CableEcran, 3),
            (Finition.CableVentilateurs, 4),
            (Finition.CableDisque, 5),
            (Finition.CableCarteGraphique2, 6),
        };

        public bool Actif { get; private set; }
        public bool Observee { get; private set; }     // le PC a ete allume depuis le debut de la panne
        public int Essais { get; private set; }
        public Finition Cachee { get; private set; }
        public readonly List<Finition> Choix = new List<Finition>();
        public event Action Change;

        Atelier atelier;
        bool modifie;          // vrai pendant nos propres changements du montage
        readonly System.Random hasard = new System.Random();

        void Awake() => atelier = GetComponent<Atelier>();

        void Start()
        {
            atelier.Banc.Change += () =>
            {
                if (!Actif || Observee) return;
                var e = atelier.Banc.Etat;
                if (e == EtatBanc.Panne || e == EtatBanc.Bureau || e == EtatBanc.Resultats)
                {
                    Observee = true;
                    Change?.Invoke();
                }
            };
            atelier.Config.Changee += _ =>
            {
                // Si le joueur change les pieces au point que le geste cache n'a plus de sens, la panne s'arrete.
                if (Actif && !modifie && !atelier.Config.Concerne(Cachee)) Arreter(Tr.T("Le montage a changé : la panne mystère s'arrête."));
            };
        }

        // Il faut un PC complet, qui demarre, avec tous ses gestes faits.
        public static bool Possible(Configuration c) =>
            Diagnostic.Analyser(c).Pret && c.FinitionsRestantes == 0 && Candidats.Any(x => c.Concerne(x.geste));

        public void Commencer()
        {
            var c = atelier.Config;
            if (Actif || !Possible(c)) return;
            var possibles = Candidats.Where(x => c.Concerne(x.geste)).ToList();
            var tire = possibles[hasard.Next(possibles.Count)];
            Cachee = tire.geste;
            // Trois fausses pistes, d'autres familles de symptomes.
            var pistes = Candidats.Where(x => x.famille != tire.famille && c.Concerne(x.geste)).GroupBy(x => x.famille)
                .Select(g => g.ElementAt(hasard.Next(g.Count())).geste).OrderBy(_ => hasard.Next()).Take(3).ToList();
            Choix.Clear();
            Choix.Add(Cachee);
            Choix.AddRange(pistes);
            for (int i = Choix.Count - 1; i > 0; i--)
            {
                int j = hasard.Next(i + 1);
                (Choix[i], Choix[j]) = (Choix[j], Choix[i]);
            }
            Essais = 0;
            Observee = false;
            atelier.Banc.Eteindre();
            atelier.Eclatee.Quitter();
            Actif = true;
            modifie = true;
            c.Defaire(Cachee);
            modifie = false;
            Change?.Invoke();
        }

        public void Repondre(Finition f)
        {
            if (!Actif || !Observee || !Choix.Contains(f)) return;
            Essais++;
            if (f != Cachee)
            {
                Choix.Remove(f);
                atelier.Dire(Tr.T("Non : si le geste « {0} » manquait, le PC aurait montré un autre symptôme. Relis ce qu'il a affiché.", Finitions.Nom(f).ToLower()), Niveau.Attention);
                var sons = GetComponent<Sons>();
                if (sons) sons.Jouer(Sons.Type.Erreur);
                Change?.Invoke();
                return;
            }
            Sauvegardes.Stats.pannesTrouvees++;
            Sauvegardes.EnregistrerStats();
            if (Essais == 1) Succes.Debloquer("detective", atelier);
            Terminer(Tr.T("Bien vu ! La cause était : {0}. Le geste est refait, le PC repart.", Finitions.Nom(Cachee).ToLower()), Niveau.Ok);
        }

        public void Abandonner() => Terminer(Tr.T("La cause était : {0}. Le geste est refait.", Finitions.Nom(Cachee).ToLower()), Niveau.Conseil);

        void Terminer(string message, Niveau niveau)
        {
            atelier.Banc.Eteindre();
            Actif = false;
            modifie = true;
            atelier.Faire(Cachee);
            modifie = false;
            atelier.Historique.Vider();
            atelier.Dire(message, niveau);
            if (niveau == Niveau.Ok)
            {
                var sons = GetComponent<Sons>();
                if (sons) sons.Jouer(Sons.Type.Reussite);
            }
            Change?.Invoke();
        }

        public void Arreter(string message = null)
        {
            if (!Actif) return;
            Actif = false;
            if (atelier.Config.Concerne(Cachee) && !atelier.Config.Faite(Cachee))
            {
                modifie = true;
                atelier.Config.Faire(Cachee);
                modifie = false;
            }
            if (message != null) atelier.Dire(message, Niveau.Conseil);
            Change?.Invoke();
        }
    }
}
