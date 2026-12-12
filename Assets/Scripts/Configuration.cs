using System;
using System.Collections.Generic;

namespace PCArchitecte
{
    // Etat du montage : une piece au plus par emplacement, et les finitions deja faites.
    public class Configuration
    {
        readonly Dictionary<Emplacement, Piece> pieces = new Dictionary<Emplacement, Piece>();
        readonly HashSet<Finition> finitions = new HashSet<Finition>();

        public Objectif Objectif { get; private set; } = Objectif.Gamer;
        public int Budget { get; private set; }   // 0 = pas de budget fixe

        // L'argument est l'emplacement qui vient de recevoir une piece (null sinon).
        public event Action<Emplacement?> Changee;

        // Reglages du micrologiciel : ils ne changent pas les pieces, seulement leur facon de travailler.
        public ReglagesBios Bios { get; private set; } = new ReglagesBios();
        public event Action BiosChange;

        public void ChangerBios(Action<ReglagesBios> changer)
        {
            changer(Bios);
            BiosChange?.Invoke();
        }

        public void DefinirBios(ReglagesBios b)
        {
            Bios = b != null ? b.Copie() : new ReglagesBios();
            Bios.Borner();
            BiosChange?.Invoke();
        }

        public void ReinitialiserBios()
        {
            Bios = new ReglagesBios();
            BiosChange?.Invoke();
        }

        public bool ASysteme => !string.IsNullOrEmpty(Systeme);

        public int PrixPieces
        {
            get
            {
                int total = 0;
                foreach (var p in Pieces) total += p.prix;
                return total;
            }
        }

        // Ce qui est installe sur le disque du PC : rien, « windows », « linux » ou « double » (les deux).
        public string Systeme { get; private set; } = "";
        public bool Pilotes { get; private set; }
        public event Action SystemeChange;

        public void DefinirSysteme(string systeme, bool pilotes)
        {
            Systeme = systeme ?? "";
            Pilotes = pilotes && Systeme.Length > 0;
            SystemeChange?.Invoke();
        }

        public Piece Obtenir(Emplacement e) => pieces.TryGetValue(e, out var p) ? p : null;

        public int Nombre => pieces.Count;

        // Les pieces montees, dans l'ordre du montage.
        public IEnumerable<Piece> Pieces
        {
            get
            {
                foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
                    if (pieces.TryGetValue(e, out var p)) yield return p;
            }
        }

        public IEnumerable<Finition> FinitionsFaites => finitions;

        // La piece qui doit deja etre en place avant de monter celle-ci.
        public static Emplacement? Prerequis(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Alimentation:
                case Emplacement.CarteMere:
                case Emplacement.StockageSecondaire:
                case Emplacement.Ventilation:
                    return Emplacement.Boitier;
                case Emplacement.Reseau:
                    return Emplacement.CarteMere;
                case Emplacement.Processeur:
                case Emplacement.Memoire:
                case Emplacement.Stockage:
                case Emplacement.CarteGraphique:
                    return Emplacement.CarteMere;
                case Emplacement.Refroidissement:
                    return Emplacement.Processeur;
                case Emplacement.CarteGraphique2:
                    return Emplacement.CarteGraphique;
            }
            return null;
        }

        public bool PeutInstaller(Emplacement e, out string raison)
        {
            var pre = Prerequis(e);
            if (pre.HasValue && Obtenir(pre.Value) == null)
            {
                raison = Tr.T("Installe d'abord : {0}.", Catalogue.Nom(pre.Value).ToLower());
                return false;
            }
            raison = null;
            return true;
        }

        // « ou » : l'emplacement vise quand ce n'est pas celui de la piece (une carte graphique posee en seconde carte).
        public bool Installer(Piece p, Emplacement? ou = null)
        {
            if (p == null) return false;
            var e = ou ?? p.emplacement;
            if (!PeutInstaller(e, out _)) return false;
            bool remplace = pieces.ContainsKey(e);
            // Poser un premier refroidisseur ne retire pas la pate ; en changer, si.
            if (remplace || e != Emplacement.Refroidissement) OublierFinitions(e);
            pieces[e] = p;
            OublierSysteme(e);
            Changee?.Invoke(e);
            return true;
        }

        // Retire la piece et tout ce qui etait monte dessus.
        public void Retirer(Emplacement e)
        {
            if (!pieces.ContainsKey(e)) return;
            RetirerEnCascade(e);
            Changee?.Invoke(null);
        }

        // Un nouveau SSD est vide : plus de systeme. Une nouvelle carte graphique ou carte mere : pilotes a reinstaller.
        void OublierSysteme(Emplacement e)
        {
            if (e == Emplacement.Stockage) { Systeme = ""; Pilotes = false; }
            if (e == Emplacement.CarteGraphique || e == Emplacement.CarteGraphique2 || e == Emplacement.CarteMere) Pilotes = false;
        }

        void RetirerEnCascade(Emplacement e)
        {
            pieces.Remove(e);
            OublierFinitions(e);
            OublierSysteme(e);
            foreach (Emplacement autre in Enum.GetValues(typeof(Emplacement)))
                if (Prerequis(autre) == e && pieces.ContainsKey(autre))
                    RetirerEnCascade(autre);
        }

        // Copie independante (pour essayer un changement sans toucher au montage).
        public Configuration Cloner()
        {
            var copie = new Configuration { Objectif = Objectif, Budget = Budget, Bios = Bios.Copie(), Systeme = Systeme, Pilotes = Pilotes };
            foreach (var paire in pieces) copie.pieces[paire.Key] = paire.Value;
            foreach (var f in finitions) copie.finitions.Add(f);
            return copie;
        }

        public void Vider()
        {
            pieces.Clear();
            finitions.Clear();
            Systeme = "";
            Pilotes = false;
            Changee?.Invoke(null);
        }

        // Remplace tout le montage d'un coup (chargement d'une sauvegarde).
        // Les pieces sans leur support (un processeur sans carte mere) sont ignorees.
        public void Remplacer(IEnumerable<Piece> nouvelles, Objectif objectif, IEnumerable<Finition> faites = null, int budget = 0, Piece secondeCarte = null)
        {
            pieces.Clear();
            finitions.Clear();
            Systeme = "";
            Pilotes = false;
            Objectif = objectif;
            Budget = budget;
            var parEmplacement = new Dictionary<Emplacement, Piece>();
            foreach (var p in nouvelles) parEmplacement[p.emplacement] = p;
            if (secondeCarte != null && secondeCarte.emplacement == Emplacement.CarteGraphique) parEmplacement[Emplacement.CarteGraphique2] = secondeCarte;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
                if (parEmplacement.TryGetValue(e, out var p) && PeutInstaller(e, out _)) pieces[e] = p;
            if (faites != null)
                foreach (var f in faites)
                    if (Concerne(f)) finitions.Add(f);
            Changee?.Invoke(null);
        }

        public void DefinirObjectif(Objectif o)
        {
            if (Objectif == o) return;
            Objectif = o;
            Changee?.Invoke(null);
        }

        public void DefinirBudget(int euros)
        {
            if (Budget == euros) return;
            Budget = Math.Max(0, euros);
            Changee?.Invoke(null);
        }

        // ------------------------------------------------------------ finitions

        public bool Faite(Finition f) => finitions.Contains(f);

        // Vrai si les pieces que ce geste relie sont toutes montees.
        public bool Concerne(Finition f)
        {
            foreach (var e in Finitions.Requis(f))
                if (!pieces.ContainsKey(e)) return false;
            return true;
        }

        // Vrai si on peut faire ce geste maintenant.
        public bool Disponible(Finition f)
        {
            if (Faite(f) || !Concerne(f)) return false;
            // La pate se met avant le refroidisseur : une fois celui-ci pose, c'est trop tard.
            if (f == Finition.PateThermique && pieces.ContainsKey(Emplacement.Refroidissement)) return false;
            // On ne range que des cables deja branches.
            if (f == Finition.RangerCables)
                foreach (var cable in Finitions.Cables)
                    if (Concerne(cable) && !Faite(cable)) return false;
            return true;
        }

        public bool PateOubliee => pieces.ContainsKey(Emplacement.Refroidissement) && !Faite(Finition.PateThermique);

        public bool Faire(Finition f)
        {
            if (!Disponible(f)) return false;
            finitions.Add(f);
            Changee?.Invoke(null);
            return true;
        }

        // Defait un geste (panne mystere). Les cables ranges se defont avec le cable qui manque.
        public bool Defaire(Finition f)
        {
            if (!finitions.Remove(f)) return false;
            if (Array.IndexOf(Finitions.Cables, f) >= 0) finitions.Remove(Finition.RangerCables);
            Changee?.Invoke(null);
            return true;
        }

        // Termine tous les gestes possibles (configurations d'exemple, essais).
        public void FaireToutes()
        {
            foreach (var f in Finitions.Toutes)
                if (Concerne(f)) finitions.Add(f);
            Changee?.Invoke(null);
        }

        // Combien de gestes restent a faire sur les pieces deja montees.
        public int FinitionsRestantes
        {
            get
            {
                int n = 0;
                foreach (var f in Finitions.Toutes)
                    if (Concerne(f) && !Faite(f) && !Finitions.Facultative(f)) n++;
                return n;
            }
        }

        void OublierFinitions(Emplacement e)
        {
            foreach (var f in Finitions.Toutes)
            {
                bool liee = Array.IndexOf(Finitions.Requis(f), e) >= 0
                            || (f == Finition.PateThermique && e == Emplacement.Refroidissement)
                            // Une piece cablee qui change : ses cables sont a rebrancher, donc a ranger de nouveau.
                            || (f == Finition.RangerCables && Array.Exists(Finitions.Cables, x => Array.IndexOf(Finitions.Requis(x), e) >= 0));
                if (liee) finitions.Remove(f);
            }
        }
    }
}
