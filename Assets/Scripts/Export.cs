using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PCArchitecte
{
    // Sort une configuration du jeu : fiche en texte, fiche en image, code de partage.
    public static class Export
    {
        const string Prefixe = "PCA1";
        const string Chiffres = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        // Dossier « PC Architecte » dans les documents de l'utilisateur.
        public static string Dossier
        {
            get
            {
                string dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PC Architecte");
                Directory.CreateDirectory(dossier);
                return dossier;
            }
        }

        static string NomFichier(string nom, string extension)
        {
            var propre = new StringBuilder();
            foreach (char c in nom) propre.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '-' : c);
            return Path.Combine(Dossier, propre.ToString().Trim() + extension);
        }

        // ------------------------------------------------------------ fiche en texte

        public static string FicheTexte(string nom, Configuration c)
        {
            var rapport = Diagnostic.Analyser(c);
            var mesures = Mesures.Calculer(c);
            var s = new StringBuilder();
            s.AppendLine(nom);
            s.AppendLine(new string('=', nom.Length));
            s.AppendLine(Tr.T("Fiche créée avec PC Architecte le {0}.", DateTime.Now.ToString("dd/MM/yyyy")));
            s.AppendLine(Tr.T("Prix constatés en France le {0}. Les performances sont des estimations.", References.DateEnClair()));
            s.AppendLine();

            s.AppendLine(Tr.T("PIÈCES"));
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                if (p == null) continue;
                s.AppendLine($"  {Catalogue.Nom(e),-18} {p.nom,-44} {Tr.Prix(p.prix),9}");
                s.AppendLine($"  {"",-18} {p.LigneSpecs()}");
            }
            s.AppendLine($"  {Tr.T("TOTAL"),-18} {"",-44} {Tr.Prix(rapport.prixTotal),9}");
            if (c.Budget > 0) s.AppendLine($"  {Tr.T("Budget"),-18} {"",-44} {Tr.Prix(c.Budget),9}");
            s.AppendLine();

            s.AppendLine(Tr.T("DIAGNOSTIC"));
            s.AppendLine("  " + (c.Objectif == Objectif.Gamer ? Tr.T("Aptitude au jeu") : Tr.T("Aptitude à l'IA")) + " : " + Tr.T("{0} sur 100", rapport.score));
            foreach (var m in rapport.messages)
            {
                string prefixe = m.niveau == Niveau.Erreur ? Tr.T("Bloquant : ") : m.niveau == Niveau.Attention ? Tr.T("Attention : ") : "";
                s.AppendLine("  - " + prefixe + m.texte);
            }
            s.AppendLine();

            if (mesures.jeux.Count > 0 || mesures.ia.Count > 0)
            {
                s.AppendLine(Tr.T("PERFORMANCES ESTIMÉES"));
                if (c.Objectif == Objectif.Gamer)
                {
                    s.AppendLine("  " + Tr.T("Images par seconde sur : {0}.", mesures.ecran.nom));
                    foreach (var j in mesures.jeux)
                        s.AppendLine($"  - {j.jeu} : {Tr.T("{0} images/s", j.imagesAffichees)} ({Tr.T("Retenu par {0}", j.limite)})");
                }
                else
                    foreach (var l in mesures.ia)
                        s.AppendLine($"  - {Tr.T("{0} ({1} Go)", l.modele, Mathf.RoundToInt(l.tailleGo))} : "
                            + (l.seCharge ? Tr.T("{0} jetons/s", l.jetonsParSeconde.ToString("0.#")) + (l.toutEnMemoireVideo ? "" : Tr.T(" (déborde)")) : Tr.T("ne se charge pas")));
                s.AppendLine();
            }

            s.AppendLine(Tr.T("CHALEUR, BRUIT, ÉLECTRICITÉ"));
            if (c.Obtenir(Emplacement.Processeur) != null) s.AppendLine("  " + Tr.T("Processeur en charge") + " : " + Tr.T("{0} °C", Mathf.RoundToInt(mesures.temperatureProcesseur)));
            if (c.Obtenir(Emplacement.CarteGraphique) != null) s.AppendLine("  " + Tr.T("Carte graphique en charge") + " : " + Tr.T("{0} °C", Mathf.RoundToInt(mesures.temperatureCarteGraphique)));
            s.AppendLine("  " + Tr.T("Bruit en charge") + " : " + Tr.T("{0} dB, {1}", Mathf.RoundToInt(mesures.bruitDb), Mesures.MotBruit(mesures.bruitDb)));
            s.AppendLine("  " + Tr.T("Tiré à la prise") + " : " + Tr.T("{0} W", mesures.wattsPrise));
            s.AppendLine();
            s.AppendLine(Tr.T("Code de partage : {0}", Code(c)));
            return s.ToString();
        }

        // Ecrit la fiche dans le dossier des documents et renvoie son chemin.
        public static string EcrireFiche(string nom, Configuration c)
        {
            string chemin = NomFichier(nom, ".txt");
            File.WriteAllText(chemin, FicheTexte(nom, c), new UTF8Encoding(true));
            return chemin;
        }

        // ------------------------------------------------------------ fiche en image

        // Photographie l'ecran une fois la fiche affichee ; « pret » montre la fiche, « fini » remet l'interface.
        public static IEnumerator Photographier(string nom, Action pret, Action<string> fini)
        {
            string chemin = NomFichier(nom, ".png");
            pret();
            // Deux images : le temps que l'interface se redessine avec la fiche.
            yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(chemin);
            yield return null;
            yield return null;
            fini(chemin);
        }

        // ------------------------------------------------------------ code de partage

        // Le code decrit le montage : deux caracteres par emplacement, puis objectif, budget et gestes faits.
        public static string Code(Configuration c)
        {
            var s = new StringBuilder(Prefixe + "-");
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                int index = p == null ? 0 : Catalogue.Pieces.IndexOf(p) + 1;
                s.Append(Chiffres[index / 36]).Append(Chiffres[index % 36]);
            }
            int gestes = 0;
            foreach (var f in c.FinitionsFaites) gestes |= 1 << (int)f;
            s.Append('-').Append(c.Objectif == Objectif.IA ? 'I' : 'G');
            s.Append('-').Append(Base36(c.Budget / 100));
            s.Append('-').Append(Base36(gestes));
            return s.ToString();
        }

        // Applique un code a la configuration. Renvoie null si tout va bien, sinon ce qui cloche.
        public static string Appliquer(string code, Configuration c)
        {
            if (string.IsNullOrWhiteSpace(code)) return Tr.T("Colle d'abord un code de partage.");
            var parts = code.Trim().ToUpperInvariant().Split('-');
            // Les codes d'avant la version 3 decrivent douze emplacements ; les nouveaux en ajoutent un (seconde carte graphique).
            int emplacements = Enum.GetValues(typeof(Emplacement)).Length;
            if (parts.Length == 5 && parts[1].Length == 24) emplacements = 12;
            if (parts.Length != 5 || parts[0] != Prefixe || parts[1].Length != emplacements * 2 || parts[2].Length != 1)
                return Tr.T("Ce code n'est pas un code de partage PC Architecte.");

            var pieces = new List<Piece>();
            Piece seconde = null;
            for (int i = 0; i < emplacements; i++)
            {
                int a = Chiffres.IndexOf(parts[1][i * 2]), b = Chiffres.IndexOf(parts[1][i * 2 + 1]);
                if (a < 0 || b < 0) return Tr.T("Ce code contient un caractère inattendu.");
                int index = a * 36 + b;
                if (index == 0) continue;
                if (index > Catalogue.Pieces.Count) return Tr.T("Ce code vient d'une version du jeu qui a d'autres pièces.");
                var p = Catalogue.Pieces[index - 1];
                // Un code trafique pourrait ranger une piece au mauvais emplacement.
                if (i == (int)Emplacement.CarteGraphique2)
                {
                    if (p.emplacement != Emplacement.CarteGraphique) return Tr.T("Ce code est incohérent : une pièce n'est pas à sa place.");
                    seconde = p;
                    continue;
                }
                if ((int)p.emplacement != i) return Tr.T("Ce code est incohérent : une pièce n'est pas à sa place.");
                pieces.Add(p);
            }
            if (!Lire36(parts[3], out int budget) || !Lire36(parts[4], out int gestes)) return Tr.T("Ce code contient un caractère inattendu.");
            var faites = new List<Finition>();
            foreach (var f in Finitions.Toutes)
                if ((gestes & (1 << (int)f)) != 0) faites.Add(f);
            c.Remplacer(pieces, parts[2] == "I" ? Objectif.IA : Objectif.Gamer, faites, budget * 100, seconde);
            return null;
        }

        static string Base36(int n)
        {
            if (n <= 0) return "0";
            var s = new StringBuilder();
            while (n > 0)
            {
                s.Insert(0, Chiffres[n % 36]);
                n /= 36;
            }
            return s.ToString();
        }

        static bool Lire36(string s, out int valeur)
        {
            valeur = 0;
            if (s.Length == 0 || s.Length > 6) return false;
            foreach (char ch in s)
            {
                int d = Chiffres.IndexOf(ch);
                if (d < 0) return false;
                valeur = valeur * 36 + d;
            }
            return true;
        }
    }
}
