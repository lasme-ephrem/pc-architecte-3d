using System.Collections.Generic;
using System.Linq;

namespace PCArchitecte
{
    public enum TriCatalogue { Conseille, Prix, Performance }

    // Reglages d'affichage du catalogue : tri, marque, filtres, pieces a comparer.
    public static class FiltresCatalogue
    {
        public static TriCatalogue Tri = TriCatalogue.Conseille;
        public static bool SeulementCompatibles;
        public static bool SeulementDansBudget;
        public static readonly List<Piece> Comparees = new List<Piece>();

        static readonly Dictionary<Emplacement, string> marques = new Dictionary<Emplacement, string>();

        public static event System.Action Change;

        public static string Marque(Emplacement e) => marques.TryGetValue(e, out var m) ? m : null;

        public static void ChoisirMarque(Emplacement e, string marque)
        {
            if (marque == null) marques.Remove(e); else marques[e] = marque;
            Change?.Invoke();
        }

        public static void ChoisirTri(TriCatalogue tri)
        {
            Tri = tri;
            Change?.Invoke();
        }

        public static void BasculerCompatibles()
        {
            SeulementCompatibles = !SeulementCompatibles;
            Change?.Invoke();
        }

        public static void BasculerBudget()
        {
            SeulementDansBudget = !SeulementDansBudget;
            Change?.Invoke();
        }

        // Ajoute ou retire une piece de la comparaison (deux au plus, du meme emplacement).
        public static void BasculerComparaison(Piece p)
        {
            if (Comparees.Contains(p)) Comparees.Remove(p);
            else
            {
                if (Comparees.Count > 0 && Comparees[0].emplacement != p.emplacement) Comparees.Clear();
                if (Comparees.Count >= 2) Comparees.RemoveAt(0);
                Comparees.Add(p);
            }
            Change?.Invoke();
        }

        public static void ViderComparaison()
        {
            if (Comparees.Count == 0) return;
            Comparees.Clear();
            Change?.Invoke();
        }

        // Marques presentes pour cet emplacement (vide s'il n'y a pas de choix a faire).
        public static List<string> Marques(Emplacement e)
        {
            var liste = Catalogue.Pour(e).Select(p => p.marque).Where(m => !string.IsNullOrEmpty(m) && m != "Générique").Distinct().ToList();
            return liste.Count > 1 ? liste : new List<string>();
        }

        // Les pieces de l'emplacement, filtrees et triees. « cachees » compte celles que les filtres ecartent.
        public static List<Piece> Liste(Emplacement e, Configuration c, int prixActuel, out int cachees)
        {
            var toutes = Catalogue.Pour(e).ToList();
            var installee = c.Obtenir(e);
            string marque = Marque(e);
            // Budget restant si l'on remplace la piece deja montee a cet emplacement.
            int reste = c.Budget - prixActuel + (installee != null ? installee.prix : 0);

            var visibles = toutes.Where(p =>
                p == installee
                || ((marque == null || p.marque == marque)
                    && (!SeulementCompatibles || Diagnostic.RaisonRefus(c, p, e) == null)
                    && (!SeulementDansBudget || c.Budget <= 0 || p.prix <= reste))).ToList();
            cachees = toutes.Count - visibles.Count;

            switch (Tri)
            {
                case TriCatalogue.Prix: return visibles.OrderBy(p => p.prix).ToList();
                case TriCatalogue.Performance: return visibles.OrderByDescending(p => p.Performance(c.Objectif)).ThenBy(p => p.prix).ToList();
            }
            return visibles;
        }
    }
}
