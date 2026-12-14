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
        // Numéros publiés. Ajouter les nouvelles références à la fin et conserver les places retirées.
        static readonly string[] IndexPartage =
        {
            "boitier-mini", "boitier-mini-aere", "boitier-moyen", "boitier-silence", "boitier-vitre", "boitier-grand",
            "boitier-grand-silence", "alim-550", "alim-650", "alim-750", "alim-850", "alim-1000",
            "alim-1200", "alim-1600", "cm-b650", "cm-b850", "cm-b850-atx", "cm-x870",
            "cm-x870e", "cm-b860", "cm-b860-atx", "cm-z890", "cpu-7600", "cpu-9600x",
            "cpu-9700x", "cpu-7800x3d", "cpu-9800x3d", "cpu-9900x", "cpu-9950x", "cpu-9950x3d",
            "cpu-245k", "cpu-265k", "cpu-285k", "refroid-bas", "refroid-tour", "refroid-tour-plus",
            "refroid-double", "refroid-aio240", "refroid-aio", "refroid-aio420", "ram-16", "ram-ddr4-32",
            "ram-32", "ram-48", "ram-64", "ram-96", "ram-128", "ram-192",
            "ssd-500", "ssd-1", "ssd-2-pcie4", "ssd-2", "ssd-4", "ssd-4-pcie5",
            "ssd-8", "gpu-b580", "gpu-5060", "gpu-9060xt", "gpu-5060ti", "gpu-5070",
            "gpu-9070", "gpu-9070xt", "gpu-7900xtx", "gpu-5070ti", "gpu-5080", "gpu-4090",
            "gpu-5090", "hdd-4", "hdd-12", "hdd-20", "ssd-sata-2", "ventilos-2",
            "ventilos-3-silence", "ventilos-3-perf", "wifi-7", "reseau-10g", "ecran-24-60", "ecran-24-144",
            "ecran-27-165", "ecran-27-4k", "ecran-27-360", "ecran-32-4k", "ecran-34-uw", "boitier-moyen-eco",
            "boitier-mini-vitre", "boitier-mini-silence", "boitier-moyen-blanc", "boitier-moyen-flux", "boitier-grand-vitre", "alim-500",
            "alim-750-plat", "alim-850-plat", "alim-1000-plat", "alim-1300", "cm-a620", "cm-b650-atx",
            "cm-x870e-extreme", "cm-h810", "cm-z890-matx", "cm-z890-extreme", "cpu-7600x", "cpu-9600",
            "cpu-7700", "cpu-9900x3d", "cpu-7950x3d", "cpu-225", "cpu-265kf", "cpu-285",
            "refroid-bas-plus", "refroid-tour-silence", "refroid-double-plus", "refroid-aio360-ecran", "ram-ddr4-16", "ram-32-6400",
            "ram-64-6400", "ram-256", "ssd-1-pcie5", "ssd-2-qlc", "ssd-4-qlc", "gpu-b570",
            "gpu-5050", "gpu-9060xt-8", "gpu-5060ti-8", "gpu-7700xt", "gpu-7800xt", "gpu-4070s",
            "gpu-9070xt-oc", "gpu-5070ti-oc", "gpu-4080s", "hdd-8", "hdd-16", "ssd-sata-1",
            "ssd-sata-4", "ventilos-2-silence", "ventilos-3-lumineux", "wifi-6e", "reseau-25g", "ecran-24-100",
            "ecran-24-180", "ecran-27-240-oled", "ecran-27-4k-160", "ecran-32-4k-240", "ecran-34-oled", "cm-x870e-creator",
            "cm-z890-creator", "gpu-3090-occasion", "gpu-b60", "gpu-r9700", "gpu-pro-5000", "gpu-pro-6000",
            // V5 "Edition Ultime" (66 nouvelles references ajoutees strictement en fin de liste pour preserver PCA1/PCA2)
            "boitier-pano-noir", "boitier-pano-blanc", "boitier-sff-compact", "boitier-sff-blanc", "boitier-bois-blanc", "boitier-flux-blanc",
            "boitier-station-pro", "boitier-silence-pro", "alim-650-bronze", "alim-850-blanc", "alim-1000-atx31", "alim-1000-blanc",
            "alim-1200-shift", "alim-1300-titanium", "cm-b850-blanc", "cm-b850m-blanc", "cm-x870e-tomahawk", "cm-x870-blanc",
            "cm-z890-blanc", "cm-b860m-blanc", "cpu-7500f", "cpu-7700x", "cpu-7900", "cpu-7950x",
            "cpu-245kf", "cpu-265", "refroid-double-blanc", "refroid-double-noir", "refroid-aio240-blanc", "refroid-aio360-blanc",
            "refroid-aio360-ecran-blanc", "refroid-bas-noctua", "ram-32-blanc", "ram-32-7200", "ram-48-8000", "ram-64-blanc",
            "ram-96-6400", "ram-128-2x64", "ssd-1-eco", "ssd-2-wd", "ssd-4-wd", "ssd-4-samsung-pcie5",
            "ssd-8-wd", "gpu-5060-compact", "gpu-5070-blanc", "gpu-5070ti-blanc", "gpu-5080-blanc", "gpu-5080-flagship",
            "gpu-5090-flagship", "gpu-9070-compact", "gpu-9070xt-blanc", "gpu-pro-4000", "hdd-6", "hdd-24",
            "ssd-sata-8", "ventilos-2-blanc", "ventilos-3-blanc", "ventilos-3-noctua", "wifi-7-asus", "reseau-10g-asus",
            "ecran-24-240", "ecran-27-miniled", "ecran-27-480-oled", "ecran-32-creator", "ecran-32-4k-dual", "ecran-34-uw-240",
        };
        static readonly string[] Systemes = { "", "windows", "linux", "double" };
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
            s.AppendLine(Tr.T("Fiche créée avec PC Architecte 5.0 le {0}.", DateTime.Now.ToString("dd/MM/yyyy")));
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
            if (mesures.goulot != null && mesures.goulot.equilibrePct > 0)
                s.AppendLine("  " + Tr.T("Équilibre CPU/GPU") + " : " + Tr.T("{0} % ({1})", mesures.goulot.equilibrePct, mesures.goulot.facteurPrincipal));
            if (mesures.energie != null && mesures.energie.coutAchat > 0)
                s.AppendLine("  " + Tr.T("Coût total 5 ans (TCO)") + " : " + Tr.T("{0} · {1} kg CO₂/an (France)", Tr.Prix(Mathf.RoundToInt(mesures.energie.tco5Ans)), mesures.energie.co2KgAnnuelFr.ToString("0.#")));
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
        public static int Numero(Piece p) => p == null ? 0 : Array.IndexOf(IndexPartage, p.id) + 1;

        public static string Code(Configuration c)
        {
            bool etendu = c.Budget % 100 != 0 || !c.Bios.ParDefaut || c.Systeme != "";
            var s = new StringBuilder(etendu ? "PCA2-" : "PCA1-");
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                int index = Numero(p);
                if (p != null && index == 0) throw new InvalidOperationException(p.id);
                s.Append(Chiffres[index / 36]).Append(Chiffres[index % 36]);
            }
            int gestes = 0;
            foreach (var f in c.FinitionsFaites) gestes |= 1 << (int)f;
            s.Append('-').Append(c.Objectif == Objectif.IA ? 'I' : 'G');
            s.Append('-').Append(Base36(etendu ? c.Budget : c.Budget / 100));
            s.Append('-').Append(Base36(gestes));
            if (etendu)
            {
                int courbeCode = Mathf.Clamp(c.Bios.courbe, 0, 2);
                int options = courbeCode | (c.Bios.profilMemoire ? 4 : 0) | (c.Bios.eco ? 8 : 0)
                    | (c.Bios.disqueDemarrage << 4) | (Array.IndexOf(Systemes, c.Systeme) << 5) | (c.Pilotes ? 128 : 0);
                s.Append('-').Append(Base36(options));
            }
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
            bool etendu = parts[0] == "PCA2";
            if ((etendu ? parts.Length != 6 : parts.Length != 5 || parts[0] != "PCA1") ||
                parts[1].Length != emplacements * 2 || (parts[2] != "G" && parts[2] != "I"))
                return Tr.T("Ce code n'est pas un code de partage PC Architecte.");

            var pieces = new List<Piece>();
            Piece seconde = null;
            for (int i = 0; i < emplacements; i++)
            {
                int a = Chiffres.IndexOf(parts[1][i * 2]), b = Chiffres.IndexOf(parts[1][i * 2 + 1]);
                if (a < 0 || b < 0) return Tr.T("Ce code contient un caractère inattendu.");
                int index = a * 36 + b;
                if (index == 0) continue;
                var p = index <= IndexPartage.Length ? Catalogue.Trouver(IndexPartage[index - 1]) : null;
                if (p == null) return Tr.T("Ce code vient d'une version du jeu qui a d'autres pièces.");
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
            int reste = gestes;
            foreach (var f in Finitions.Toutes)
                if ((gestes & (1 << (int)f)) != 0) { faites.Add(f); reste &= ~(1 << (int)f); }
            const string invalide = "Ce code de partage est incomplet ou incohérent.";
            int options = 5;
            if (reste != 0 || (!etendu && budget > int.MaxValue / 100) ||
                (etendu && (!Lire36(parts[5], out options) || options > 255 || (options & 3) == 3)))
                return Tr.T(invalide);
            var bios = new ReglagesBios
            {
                courbe = options & 3, profilMemoire = (options & 4) != 0, eco = (options & 8) != 0,
                disqueDemarrage = (options >> 4) & 1
            };
            string systeme = Systemes[(options >> 5) & 3];
            bool pilotes = (options & 128) != 0;
            var essai = new Configuration();
            essai.Remplacer(pieces, parts[2] == "I" ? Objectif.IA : Objectif.Gamer, faites, etendu ? budget : budget * 100, seconde);
            if (essai.Nombre != pieces.Count + (seconde == null ? 0 : 1) || faites.Exists(f => !essai.Faite(f)) ||
                (systeme != "" && essai.Obtenir(Emplacement.Stockage) == null) || (pilotes && systeme == ""))
                return Tr.T(invalide);
            // La partie en cours n'est touchée qu'une fois tous les champs validés.
            c.Remplacer(pieces, essai.Objectif, faites, essai.Budget, seconde);
            c.DefinirBios(bios);
            c.DefinirSysteme(systeme, pilotes);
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
            if (s.Length == 0 || s.Length > 7) return false;
            foreach (char ch in s)
            {
                int d = Chiffres.IndexOf(ch);
                if (d < 0 || valeur > (int.MaxValue - d) / 36) return false;
                valeur = valeur * 36 + d;
            }
            return true;
        }
    }
}
