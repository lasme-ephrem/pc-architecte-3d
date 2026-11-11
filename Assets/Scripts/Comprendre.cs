using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Mode Comprendre : le PC monte s'allume et l'on suit, etape par etape,
    // le trajet de l'energie et des donnees entre ses pieces.
    public class Comprendre : MonoBehaviour
    {
        const float PlanSchema = -1.08f;   // juste devant l'ouverture du boitier
        const float DureeEtape = 7f;

        public bool Actif { get; private set; }
        public string Blocage { get; private set; }   // pourquoi le PC ne peut pas s'allumer (null si tout va bien)
        public List<Scenario> Scenarios { get; private set; } = new List<Scenario>();
        public int IndexScenario { get; private set; }
        public int IndexEtape { get; private set; }
        public bool LectureAuto { get; private set; }
        public Emplacement? Interieur { get; private set; }   // piece dont on regarde l'interieur
        public Quiz Quiz { get; private set; }               // quiz ouvert (null sinon)
        public event Action Change;

        public Scenario ScenarioCourant => Scenarios.Count > 0 ? Scenarios[IndexScenario] : null;
        public Etape EtapeCourante => ScenarioCourant?.etapes[IndexEtape];

        Atelier atelier;
        Sons sons;
        Transform racineSchema;
        Transform racineFlux;
        readonly Dictionary<Noeud, Renderer> pastilles = new Dictionary<Noeud, Renderer>();
        readonly HashSet<Noeud> noeudsActifs = new HashSet<Noeud>();
        float minuterie;

        void Awake()
        {
            atelier = GetComponent<Atelier>();
            sons = GetComponent<Sons>();
        }

        public static string Nom(Noeud n)
        {
            switch (n)
            {
                case Noeud.Alimentation: return Tr.T("Alimentation");
                case Noeud.CarteMere: return Tr.T("Carte mère");
                case Noeud.Processeur: return Tr.T("Processeur");
                case Noeud.Memoire: return Tr.T("Mémoire vive");
                case Noeud.Stockage: return Tr.T("SSD");
                case Noeud.CarteGraphique: return Tr.T("Carte graphique");
                case Noeud.Ecran: return Tr.T("Écran");
            }
            return n.ToString();
        }

        // Place de chaque point sur le schema, devant la piece qu'il represente.
        public static Vector3 Position(Noeud n)
        {
            switch (n)
            {
                case Noeud.Alimentation: return new Vector3(-1.45f, 0.62f, PlanSchema);
                case Noeud.CarteMere: return new Vector3(0.45f, 1.3f, PlanSchema);
                case Noeud.Processeur: return new Vector3(-1.25f, 3.05f, PlanSchema);
                case Noeud.Memoire: return new Vector3(0.05f, 3.7f, PlanSchema);
                case Noeud.Stockage: return new Vector3(0.95f, 2.6f, PlanSchema);
                case Noeud.CarteGraphique: return new Vector3(-0.55f, 1.95f, PlanSchema);
                case Noeud.Ecran: return Decor.CentreEcran;
            }
            return Vector3.zero;
        }

        public bool EstActif(Noeud n) => noeudsActifs.Contains(n);

        public void Activer(bool actif)
        {
            if (Actif == actif) return;
            if (actif && atelier.Banc != null) atelier.Banc.Eteindre();   // un seul mode a la fois
            Actif = actif;
            Nettoyer();
            LectureAuto = false;
            Interieur = null;
            Quiz = null;
            if (actif)
            {
                Blocage = TrouverBlocage();
                if (Blocage == null)
                {
                    Scenarios = BibliothequeScenarios.Construire(atelier.Config);
                    IndexScenario = Mathf.Clamp(IndexScenario, 0, Scenarios.Count - 1);
                    IndexEtape = 0;
                    ConstruireSchema();
                    MontrerEtape();
                }
            }
            Change?.Invoke();
        }

        string TrouverBlocage()
        {
            var rapport = Diagnostic.Analyser(atelier.Config);
            if (rapport.Pret) return null;
            // On cite le premier obstacle, le diagnostic du montage donne le detail.
            foreach (var m in rapport.messages)
                if (m.niveau == Niveau.Erreur) return Tr.T("Ce PC ne démarre pas. ") + m.texte;
            foreach (var m in rapport.messages)
                if (m.niveau == Niveau.Conseil) return Tr.T("Ce PC ne peut pas encore s'allumer. ") + m.texte;
            return Tr.T("Ce PC ne peut pas encore s'allumer.");
        }

        public void OuvrirInterieur(Emplacement e)
        {
            if (!Actif || Blocage != null) return;
            // Le processeur est cache sous son refroidisseur : cliquer l'un ouvre l'autre.
            if (e == Emplacement.Refroidissement) e = Emplacement.Processeur;
            if (!VueInterieure.Existe(e)) return;
            Interieur = Interieur == e ? (Emplacement?)null : e;
            Quiz = null;
            if (Interieur.HasValue && Sauvegardes.MarquerInterieurVu(e) >= VueInterieure.Pieces.Length) Succes.Debloquer("explorateur", atelier);
            if (sons) sons.Jouer(Sons.Type.Selection);
            Change?.Invoke();
        }

        public void FermerInterieur()
        {
            if (Interieur == null) return;
            Interieur = null;
            Change?.Invoke();
        }

        // ---- Quiz de fin de scenario

        public void OuvrirQuiz()
        {
            if (!Actif || Blocage != null) return;
            Interieur = null;
            LectureAuto = false;
            Quiz = new Quiz(IndexScenario);
            Change?.Invoke();
        }

        public void RepondreQuiz(int choix)
        {
            if (Quiz == null) return;
            Quiz.Repondre(choix);
            if (sons) sons.Jouer(choix == Quiz.Courante.bonne ? Sons.Type.Pose : Sons.Type.Erreur);
            Change?.Invoke();
        }

        public void QuestionSuivante()
        {
            if (Quiz == null) return;
            Quiz.Suivante();
            if (Quiz.Termine)
            {
                Sauvegardes.NoterQuiz(Quiz.scenario, Quiz.bonnes);
                if (Quiz.bonnes == Quiz.questions.Count) Succes.Debloquer("savant", atelier);
            }
            Change?.Invoke();
        }

        public void FermerQuiz()
        {
            if (Quiz == null) return;
            Quiz = null;
            Change?.Invoke();
        }

        public void ChoisirScenario(int index)
        {
            if (Blocage != null || index < 0 || index >= Scenarios.Count) return;
            IndexScenario = index;
            IndexEtape = 0;
            Quiz = null;
            AllerA();
        }

        public void ChoisirEtape(int index)
        {
            if (ScenarioCourant == null || index < 0 || index >= ScenarioCourant.etapes.Count) return;
            IndexEtape = index;
            // Arriver a la derniere etape, c'est avoir suivi le scenario.
            if (index == ScenarioCourant.etapes.Count - 1 && Sauvegardes.MarquerScenarioVu(IndexScenario) >= Scenarios.Count)
                Succes.Debloquer("curieux", atelier);
            AllerA();
        }

        public void Suivant() => ChoisirEtape(IndexEtape + 1);

        public void Precedent() => ChoisirEtape(IndexEtape - 1);

        public void BasculerLectureAuto()
        {
            if (ScenarioCourant == null) return;
            LectureAuto = !LectureAuto;
            minuterie = 0;
            // Relancer depuis le debut si l'on etait a la derniere etape.
            if (LectureAuto && IndexEtape == ScenarioCourant.etapes.Count - 1) IndexEtape = 0;
            AllerA();
        }

        void AllerA()
        {
            minuterie = 0;
            if (sons) sons.Jouer(Sons.Type.Selection);
            MontrerEtape();
            Change?.Invoke();
        }

        void Update()
        {
            if (!Actif || Blocage != null) return;

            // Les points au travail battent doucement.
            float battement = 1f + 0.12f * Mathf.Sin(Time.time * 5f);
            foreach (var paire in pastilles)
                paire.Value.transform.localScale = BaseTaille(paire.Key) * (noeudsActifs.Contains(paire.Key) ? battement : 0.75f);

            if (!LectureAuto) return;
            minuterie += Time.deltaTime;
            if (minuterie < DureeEtape) return;
            if (IndexEtape < ScenarioCourant.etapes.Count - 1) Suivant();
            else
            {
                LectureAuto = false;
                Change?.Invoke();
            }
        }

        static Vector3 BaseTaille(Noeud n) => n == Noeud.Ecran ? new Vector3(0.26f, 0.02f, 0.26f) : new Vector3(0.32f, 0.02f, 0.32f);

        void ConstruireSchema()
        {
            racineSchema = Formes.Groupe(transform, "Schema", Vector3.zero).transform;
            racineFlux = Formes.Groupe(transform, "Flux", Vector3.zero).transform;
            foreach (Noeud n in Enum.GetValues(typeof(Noeud)))
            {
                var disque = Formes.Cylindre(racineSchema, "Point " + Nom(n), Position(n), 0.46f, 0.04f, 2, Formes.Mat(Palette.Panneau));
                pastilles[n] = disque.GetComponent<Renderer>();
            }
        }

        void MontrerEtape()
        {
            foreach (Transform enfant in racineFlux) Destroy(enfant.gameObject);
            noeudsActifs.Clear();
            var etape = EtapeCourante;
            bool ecranAllume = false;
            foreach (var lien in etape.liens)
            {
                noeudsActifs.Add(lien.de);
                noeudsActifs.Add(lien.vers);
                if (lien.vers == Noeud.Ecran) ecranAllume = true;
                var flux = Formes.Groupe(racineFlux, $"Flux {Nom(lien.de)} vers {Nom(lien.vers)}", Vector3.zero).AddComponent<FluxLien>();
                flux.Initialiser(Trajet(lien.de, lien.vers), lien.couleur, lien.debit, lien.sature);
            }
            foreach (var paire in pastilles)
                paire.Value.sharedMaterial = noeudsActifs.Contains(paire.Key) ? Formes.Lumineux(Palette.Texte, 1.6f) : Formes.Mat(Palette.Panneau);
            Decor.AllumerEcran(ecranAllume);
        }

        // Trajet en angle droit, comme les pistes d'un circuit. L'aller et le retour
        // entre deux memes points prennent chacun un coin different et ne se superposent pas.
        static Vector3[] Trajet(Noeud de, Noeud vers)
        {
            Vector3 a = Position(de), b = Position(vers);
            if (vers == Noeud.Ecran || de == Noeud.Ecran)
            {
                Vector3 sortie = new Vector3(-2.75f, a.y, PlanSchema);
                return new[] { a, sortie, new Vector3(-2.75f, b.y, b.z), b };
            }
            return new[] { a, new Vector3(b.x, a.y, PlanSchema), b };
        }

        // Redessine les flux de l'etape en cours (apres un changement de reglage d'affichage).
        public void Redessiner()
        {
            if (!Actif || Blocage != null) return;
            MontrerEtape();
            Change?.Invoke();
        }

        // Ou afficher le debit d'un flux : au coude de son trajet.
        public static Vector3 PointDebit(Noeud de, Noeud vers)
        {
            var trajet = Trajet(de, vers);
            return trajet[1];
        }

        void Nettoyer()
        {
            if (racineSchema) Destroy(racineSchema.gameObject);
            if (racineFlux) Destroy(racineFlux.gameObject);
            pastilles.Clear();
            noeudsActifs.Clear();
            Decor.AllumerEcran(false);
        }
    }
}
