using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace PCArchitecte
{
    // Une ligne des fichiers de references : un vrai produit, son prix constate et ses caracteristiques.
    public class Reference
    {
        public string id, marque, produit, reference, date, marchand, url, fiabilite;
        public float prix;
        public readonly Dictionary<string, string> specs = new Dictionary<string, string>();

        public string Nom => string.IsNullOrEmpty(marque) || produit.StartsWith(marque, StringComparison.OrdinalIgnoreCase) ? produit : marque + " " + produit;

        public string Texte(string cle) => specs.TryGetValue(cle, out var v) ? v : "";

        // Premier nombre entier ecrit dans la valeur (« 6000 (pas de kit...) » donne 6000) ; 0 si absent.
        public int Entier(string cle) => Mathf.RoundToInt(Nombre(cle));

        public float Nombre(string cle)
        {
            string v = Texte(cle);
            int debut = -1, fin = -1;
            for (int i = 0; i < v.Length; i++)
            {
                bool chiffre = char.IsDigit(v[i]) || (v[i] == '.' && debut >= 0);
                if (chiffre && debut < 0) debut = i;
                if (debut >= 0 && !chiffre) { fin = i; break; }
            }
            if (debut < 0) return 0f;
            if (fin < 0) fin = v.Length;
            return float.TryParse(v.Substring(debut, fin - debut), NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : 0f;
        }

        public bool Oui(string cle) => Texte(cle).StartsWith("oui", StringComparison.OrdinalIgnoreCase);
        public bool Renseigne(string cle) => !string.IsNullOrWhiteSpace(Texte(cle));
    }

    // Vrais produits et prix constates. Trois fichiers de Resources/Donnees, fabriques par Outils/prix/assembler.py
    // a partir des releves : references (pieces du PC), setup (peripheriques et mobilier), machines (volet IA).
    // Le joueur peut corriger les prix sans toucher au jeu : fichier « prix.tsv » de son dossier Documents/PC Architecte.
    public static class References
    {
        static Dictionary<string, Reference> pieces, setup, machines;

        public static string DateReleve { get; private set; } = "";    // date la plus recente des releves (AAAA-MM-JJ)
        public static int PrixJoueur { get; private set; }             // nombre de prix corriges par le joueur

        static Dictionary<string, Reference> Lire(string fichier)
        {
            var table = new Dictionary<string, Reference>();
            var texte = Resources.Load<TextAsset>("Donnees/" + fichier);
            if (texte == null)
            {
                Debug.LogError("[PC Architecte] Fichier de références introuvable : Resources/Donnees/" + fichier + ". Relancer Outils/prix/assembler.py.");
                return table;
            }
            foreach (var brute in texte.text.Replace("\r", "").Split('\n'))
            {
                if (brute.Length == 0 || brute.StartsWith("id\t")) continue;
                var c = brute.Split('\t');
                if (c.Length < 10) continue;
                var r = new Reference { id = c[0], marque = c[1], produit = c[2], reference = c[3], date = c[5], marchand = c[6], url = c[7], fiabilite = c[8] };
                float.TryParse(c[4], NumberStyles.Float, CultureInfo.InvariantCulture, out r.prix);
                foreach (var paire in c[9].Split(';'))
                {
                    int egal = paire.IndexOf('=');
                    if (egal > 0) r.specs[paire.Substring(0, egal).Trim()] = paire.Substring(egal + 1).Trim();
                }
                table[r.id] = r;
                if (string.CompareOrdinal(r.date, DateReleve) > 0) DateReleve = r.date;
            }
            return table;
        }

        static void Charger()
        {
            if (pieces != null) return;
            pieces = Lire("references");
            setup = Lire("setup");
            machines = Lire("machines");
        }

        public static Reference Piece(string id) { Charger(); return pieces.TryGetValue(id, out var r) ? r : null; }
        public static Reference Machine(string id) { Charger(); return machines.TryGetValue(id, out var r) ? r : null; }
        public static IEnumerable<Reference> Setup { get { Charger(); return setup.Values; } }
        public static IEnumerable<Reference> Machines { get { Charger(); return machines.Values; } }

        // Prix du kWh au tarif reglemente (releve), sinon un ordre de grandeur.
        public static float PrixKwh
        {
            get
            {
                var r = Machine("info-electricite");
                return r != null && r.prix > 0.05f && r.prix < 1f ? r.prix : 0.25f;
            }
        }

        // Date du releve en clair : « 11 novembre 2026 ».
        public static string DateEnClair(string date = null)
        {
            date = date ?? DateReleve;
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return date ?? "";
            if (Tr.Langue == "en") return d.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
            string[] mois = { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" };
            return (d.Day == 1 ? "1er" : d.Day.ToString()) + " " + mois[d.Month - 1] + " " + d.Year;
        }

        static readonly int[] LongueursModelisees = { 220, 240, 250, 270, 300, 305, 320, 330, 340 };

        // Longueur de carte graphique pour laquelle un modele 3D existe, au plus pres de la longueur reelle.
        public static int LongueurModele(int mm)
        {
            int meilleure = LongueursModelisees[0];
            foreach (int l in LongueursModelisees)
                if (Mathf.Abs(l - mm) < Mathf.Abs(meilleure - mm)) meilleure = l;
            return meilleure;
        }

        // Donne a chaque piece du catalogue sa reference reelle, son prix constate et ses vraies caracteristiques.
        // Les indices de performance du jeu ne changent pas : ils servent a comparer, pas a mesurer.
        public static void Appliquer(List<Piece> liste)
        {
            Charger();
            foreach (var p in liste)
            {
                // Le modele 3D est fixe avant tout changement de cote : il depend de la forme, pas de la reference.
                if (p.emplacement == Emplacement.CarteGraphique && string.IsNullOrEmpty(p.modele)) p.modele = "gpu-" + LongueurModele(p.longueurMm);
                if (p.emplacement == Emplacement.Ecran && string.IsNullOrEmpty(p.modele)) p.modele = "ecran-" + p.pouces;
                if (!pieces.TryGetValue(p.id, out var r)) continue;

                p.fabricant = r.marque;
                p.produit = r.produit;
                p.reference = r.reference;
                p.dateReleve = r.date;
                p.marchand = r.marchand;
                p.url = r.url;
                p.fiabilite = r.fiabilite;
                if (r.prix > 0f) p.prix = Mathf.RoundToInt(r.prix);
                if (p.marque == "Générique" || string.IsNullOrEmpty(p.marque)) p.marque = r.marque;
                p.occasion = r.Texte("etat").StartsWith("occasion");
                if (r.Renseigne("couleur")) p.couleur = r.Texte("couleur");

                switch (p.emplacement)
                {
                    case Emplacement.Boitier:
                        if (r.Entier("gpu_max_mm") > 0) p.longueurGpuMaxMm = r.Entier("gpu_max_mm");
                        if (r.Entier("ventirad_max_mm") > 0) p.hauteurRefroidMaxMm = r.Entier("ventirad_max_mm");
                        if (r.Renseigne("radiateur_haut_mm"))
                        {
                            // Le jeu connait trois tailles de radiateur : 240, 360 et 420 mm.
                            int rad = r.Entier("radiateur_haut_mm");
                            p.radiateurMaxMm = rad >= 420 ? 420 : rad >= 360 ? 360 : rad >= 240 ? 240 : 0;
                        }
                        if (r.Renseigne("baies35")) p.baies35 = r.Entier("baies35");
                        if (r.Renseigne("dimensions_mm")) p.dimensions = r.Texte("dimensions_mm").Replace("x", " × ") + " mm";
                        break;
                    case Emplacement.Alimentation:
                        if (r.Renseigne("modulaire")) p.modulaire = r.Texte("modulaire");
                        break;
                    case Emplacement.CarteMere:
                        if (r.Renseigne("wifi")) p.wifi = !r.Texte("wifi").StartsWith("non");
                        if (r.Renseigne("pcie5_ssd")) p.generationPcie = r.Oui("pcie5_ssd") ? 5 : 4;
                        p.deuxCartesGraphiques = r.Oui("x8x8");
                        p.emplacementsM2 = r.Entier("m2");
                        p.ethernet = r.Texte("ethernet");
                        break;
                    case Emplacement.Processeur:
                        if (r.Entier("coeurs") > 0) p.coeurs = r.Entier("coeurs");
                        if (r.Renseigne("coeurs_e")) p.coeursEconomes = r.Entier("coeurs_e");
                        if (r.Entier("cache_l3_mo") > 0) p.cacheMo = r.Entier("cache_l3_mo");
                        p.npu = r.Oui("npu");
                        p.graphiqueIntegre = r.Oui("graphique_integre");
                        break;
                    case Emplacement.Refroidissement:
                        if (p.typeRefroidissement != TypeRefroidissement.Watercooling && r.Entier("hauteur_mm") > 0) p.hauteurMm = r.Entier("hauteur_mm");
                        p.ecranPompe = r.Oui("ecran");
                        if (r.Entier("bruit_db") > 0) p.bruitDb = r.Entier("bruit_db");
                        break;
                    case Emplacement.Memoire:
                        if (r.Entier("frequence") > 0) p.frequence = r.Entier("frequence");
                        p.latence = r.Entier("cl");
                        p.nom = string.Format("{0} Go {1} {2}", p.capaciteGo, p.typeMemoire, p.frequence);
                        break;
                    case Emplacement.Stockage:
                    case Emplacement.StockageSecondaire:
                        if (r.Entier("lecture_mo") > 0) p.debitMo = r.Entier("lecture_mo");
                        p.ecritureMo = r.Entier("ecriture_mo");
                        p.endurance = r.Entier("tbw");
                        p.cellules = r.Renseigne("nand") ? r.Texte("nand") : r.Texte("technologie");
                        break;
                    case Emplacement.CarteGraphique:
                        if (r.Entier("vram_go") > 0) p.vramGo = r.Entier("vram_go");
                        if (r.Entier("watts") > 0) p.watts = r.Entier("watts");
                        if (r.Entier("longueur_mm") > 0)
                        {
                            p.longueurMm = r.Entier("longueur_mm");
                            p.modele = "gpu-" + LongueurModele(p.longueurMm);
                        }
                        p.epaisseurSlots = r.Nombre("slots");
                        p.alimentationConseillee = r.Entier("alim_conseillee_w");
                        p.connecteur = r.Texte("connecteur");
                        break;
                    case Emplacement.Ventilation:
                        if (r.Entier("bruit_db") > 0) p.bruitDb = r.Entier("bruit_db");
                        break;
                    case Emplacement.Reseau:
                        if (r.Renseigne("norme")) p.norme = r.Texte("norme");
                        break;
                    case Emplacement.Ecran:
                        if (r.Entier("hz") > 0) p.hertz = r.Entier("hz");
                        p.dalle = r.Texte("dalle");
                        p.nom = string.Format("Écran {0} pouces {1} {2} Hz", p.pouces, p.definition, p.hertz) + (p.dalle.Contains("OLED") ? " OLED" : "");
                        break;
                }
            }
            LirePrixJoueur(liste);
        }

        // ------------------------------------------------------------ prix corriges par le joueur

        public static string CheminPrixJoueur => Path.Combine(Export.Dossier, "prix.tsv");

        // Fichier « prix.tsv » : une ligne par piece, « identifiant <tab> prix <tab> date <tab> nom ».
        // Seuls l'identifiant et le prix sont lus ; le nom n'est la que pour s'y retrouver.
        static void LirePrixJoueur(List<Piece> liste)
        {
            PrixJoueur = 0;
            try
            {
                if (!File.Exists(CheminPrixJoueur)) return;
                var parId = new Dictionary<string, Piece>();
                foreach (var p in liste) parId[p.id] = p;
                foreach (var brute in File.ReadAllLines(CheminPrixJoueur))
                {
                    var c = brute.Split('\t');
                    if (c.Length < 2 || !parId.TryGetValue(c[0].Trim(), out var p)) continue;
                    if (!float.TryParse(c[1].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float prix) || prix <= 0f) continue;
                    int arrondi = Mathf.RoundToInt(prix);
                    if (arrondi == p.prix) continue;
                    p.prix = arrondi;
                    p.fiabilite = "joueur";
                    p.marchand = Tr.T("ton fichier de prix");
                    if (c.Length > 2 && c[2].Trim().Length == 10) p.dateReleve = c[2].Trim();
                    PrixJoueur++;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PC Architecte] Fichier de prix du joueur illisible : " + e.Message);
            }
        }

        // Ecrit le fichier de prix du joueur avec les prix actuels (s'il n'existe pas deja) et renvoie son chemin.
        public static string PreparerPrixJoueur()
        {
            string chemin = CheminPrixJoueur;
            if (File.Exists(chemin)) return chemin;
            var sb = new System.Text.StringBuilder();
            sb.Append("id\tprix\tdate\tnom (non lu)\n");
            foreach (var p in Catalogue.Pieces)
                sb.Append(p.id).Append('\t').Append(p.prix).Append('\t').Append(p.dateReleve).Append('\t').Append(p.nom).Append('\n');
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            File.WriteAllText(chemin, sb.ToString(), new System.Text.UTF8Encoding(true));
            return chemin;
        }

        // Relit le fichier de prix du joueur (apres qu'il l'a modifie).
        public static void RelirePrixJoueur()
        {
            // On repart des prix releves, puis on applique les corrections.
            foreach (var p in Catalogue.Pieces)
                if (pieces.TryGetValue(p.id, out var r) && r.prix > 0f)
                {
                    p.prix = Mathf.RoundToInt(r.prix);
                    p.fiabilite = r.fiabilite;
                    p.marchand = r.marchand;
                    p.dateReleve = r.date;
                }
            LirePrixJoueur(Catalogue.Pieces);
        }
    }
}
