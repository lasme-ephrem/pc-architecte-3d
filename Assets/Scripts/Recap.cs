using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PCArchitecte
{
    // Une ligne de la liste d'achats : une piece du PC ou un article du setup.
    public class LigneRecap
    {
        public string famille;      // « Boîtier », « Clavier »...
        public string picto;
        public string nom;          // reference commerciale complete
        public string reference;    // reference du fabricant (peut manquer)
        public int prix;
        public string date, marchand, url;
        public bool licence;
        public Piece piece;         // null pour un article du setup
    }

    // Recapitulatif de la configuration, pret a servir de liste d'achats :
    // references exactes, prix constates, total, et sorties (presse-papiers, fichier texte, tableau).
    public static class Recap
    {
        public static List<LigneRecap> Lignes(Configuration c, bool avecSetup = true)
        {
            var l = new List<LigneRecap>();
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                if (p == null) continue;
                l.Add(new LigneRecap { famille = Catalogue.Nom(e), picto = Pictos.De(e), nom = p.nom, reference = p.reference, prix = p.prix,
                    date = p.dateReleve, marchand = p.marchand, url = p.url, piece = p });
            }
            // La licence de Windows fait partie de la facture des que ce systeme est installe.
            if (c.Systeme == "windows" || c.Systeme == "double")
                foreach (var r in References.Setup)
                    if (r.id == "systeme-windows-11")
                        l.Add(new LigneRecap { licence = true, famille = Tr.T("Système"), picto = "systeme", nom = r.Nom, reference = r.reference, prix = Mathf.RoundToInt(r.prix),
                            date = r.date, marchand = r.marchand, url = r.url });
            if (avecSetup)
                foreach (var a in Setup.ArticlesChoisis())
                    l.Add(new LigneRecap { famille = Setup.NomFamille(a.famille), picto = Setup.Picto(a.famille), nom = a.reference.Nom, reference = a.reference.reference,
                        prix = Mathf.RoundToInt(a.reference.prix), date = a.reference.date, marchand = a.reference.marchand, url = a.reference.url });
            return l;
        }

        public static int Total(List<LigneRecap> lignes)
        {
            int total = 0;
            foreach (var l in lignes) total += l.prix;
            return total;
        }

        // Liste lisible, a coller dans un message ou un forum.
        public static string Texte(Configuration c)
        {
            var lignes = Lignes(c);
            var s = new StringBuilder();
            s.AppendLine(Tr.T("Ma configuration (PC Architecte)"));
            s.AppendLine(Tr.T("Prix constatés en France le {0}.", References.DateEnClair()));
            s.AppendLine();
            foreach (var l in lignes)
                s.AppendLine(l.famille + " : " + l.nom + (string.IsNullOrEmpty(l.reference) ? "" : " (" + Tr.T("réf. {0}", l.reference) + ")") + " : " + Tr.Prix(l.prix));
            s.AppendLine();
            s.AppendLine(Tr.T("Total : {0}", Tr.Prix(Total(lignes))));
            if (c.Budget > 0) s.AppendLine(Tr.T("Budget : {0}", Tr.Prix(c.Budget)));
            return s.ToString();
        }

        // Tableau pour un tableur (separateur point-virgule, comme l'attend Excel en francais).
        public static string Tableau(Configuration c)
        {
            var lignes = Lignes(c);
            var s = new StringBuilder();
            string Case(string v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
            s.AppendLine(string.Join(";", new[] { Tr.T("Famille"), Tr.T("Produit"), Tr.T("Référence"), Tr.T("Prix (€)"), Tr.T("Relevé le"), Tr.T("Vu chez"), Tr.T("Lien") }));
            foreach (var l in lignes)
                s.AppendLine(string.Join(";", new[] { Case(l.famille), Case(l.nom), Case(l.reference), l.prix.ToString(), Case(l.date), Case(l.marchand), Case(l.url) }));
            s.AppendLine(string.Join(";", new[] { Case(Tr.T("Total")), "", "", Total(lignes).ToString(), "", "", "" }));
            return s.ToString();
        }

        public static void Copier(Configuration c) => GUIUtility.systemCopyBuffer = Texte(c);

        static string Chemin(string nom, string extension)
        {
            var propre = new StringBuilder();
            foreach (char ch in nom) propre.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), ch) >= 0 ? '-' : ch);
            return Path.Combine(Export.Dossier, propre.ToString().Trim() + extension);
        }

        // Ecrit la liste dans Documents/PC Architecte et renvoie le chemin du fichier.
        public static string Enregistrer(Configuration c, string nom, bool tableau)
        {
            string chemin = Chemin(nom, tableau ? ".csv" : ".txt");
            File.WriteAllText(chemin, tableau ? Tableau(c) : Texte(c), new UTF8Encoding(true));
            return chemin;
        }

        // Ouvre une recherche du produit dans le navigateur du joueur (comparateur de prix de Google).
        // Seuls le nom et la reference du produit partent dans l'adresse.
        public static void ChercherEnLigne(string nom, string reference)
        {
            string requete = string.IsNullOrEmpty(reference) ? nom : nom + " " + reference;
            Application.OpenURL("https://www.google.com/search?tbm=shop&q=" + Uri.EscapeDataString(requete));
        }
    }
}
