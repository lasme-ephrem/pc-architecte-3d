using System;
using System.Collections.Generic;

namespace PCArchitecte
{
    // Etat du montage : une piece au plus par emplacement.
    public class Configuration
    {
        readonly Dictionary<Emplacement, Piece> pieces = new Dictionary<Emplacement, Piece>();

        public Objectif Objectif { get; private set; } = Objectif.Gamer;

        // L'argument est l'emplacement qui vient de recevoir une piece (null sinon).
        public event Action<Emplacement?> Changee;

        public Piece Obtenir(Emplacement e) => pieces.TryGetValue(e, out var p) ? p : null;

        public int Nombre => pieces.Count;

        // La piece qui doit deja etre en place avant de monter celle-ci.
        public static Emplacement? Prerequis(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Alimentation:
                case Emplacement.CarteMere:
                    return Emplacement.Boitier;
                case Emplacement.Processeur:
                case Emplacement.Memoire:
                case Emplacement.Stockage:
                case Emplacement.CarteGraphique:
                    return Emplacement.CarteMere;
                case Emplacement.Refroidissement:
                    return Emplacement.Processeur;
            }
            return null;
        }

        public bool PeutInstaller(Emplacement e, out string raison)
        {
            var pre = Prerequis(e);
            if (pre.HasValue && Obtenir(pre.Value) == null)
            {
                raison = $"Installe d'abord : {Catalogue.Nom(pre.Value).ToLower()}.";
                return false;
            }
            raison = null;
            return true;
        }

        public bool Installer(Piece p)
        {
            if (p == null || !PeutInstaller(p.emplacement, out _)) return false;
            pieces[p.emplacement] = p;
            Changee?.Invoke(p.emplacement);
            return true;
        }

        // Retire la piece et tout ce qui etait monte dessus.
        public void Retirer(Emplacement e)
        {
            if (!pieces.ContainsKey(e)) return;
            RetirerEnCascade(e);
            Changee?.Invoke(null);
        }

        void RetirerEnCascade(Emplacement e)
        {
            pieces.Remove(e);
            foreach (Emplacement autre in Enum.GetValues(typeof(Emplacement)))
                if (Prerequis(autre) == e && pieces.ContainsKey(autre))
                    RetirerEnCascade(autre);
        }

        public void DefinirObjectif(Objectif o)
        {
            if (Objectif == o) return;
            Objectif = o;
            Changee?.Invoke(null);
        }
    }
}
