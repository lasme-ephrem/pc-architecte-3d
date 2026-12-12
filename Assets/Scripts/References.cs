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
                if (p.emplacement == Emplacement.Ecran && string.IsNullOrEmpty(p.modele)) p.modele = "ecran-" + (p.pouces >= 34 ? 34 : p.pouces >= 32 ? 32 : p.pouces >= 27 ? 27 : 24);
                if (!pieces.TryGetValue(p.id, out var r)) { EnrichirMetadonnees(p, null); continue; }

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
                        if (r.Renseigne("atx31")) p.atx31 = r.Oui("atx31");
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
                            if (string.IsNullOrEmpty(p.modele) || p.modele.StartsWith("gpu-2") || p.modele.StartsWith("gpu-3"))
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
                EnrichirMetadonnees(p, r);
            }
            LirePrixJoueur(liste);
        }

        // Complete les metadonnees pedagogiques & esthetiques V5 sans ecraser ce qui est deja renseigne.
        static void EnrichirMetadonnees(Piece p, Reference r)
        {
            var profils = new List<string>();
            if (!string.IsNullOrEmpty(p.profilEsthetique))
                foreach (var t in p.profilEsthetique.Split(','))
                    if (!string.IsNullOrWhiteSpace(t)) profils.Add(t.Trim().ToLowerInvariant());
            void Tag(string t) { if (!profils.Contains(t)) profils.Add(t); }

            string col = (p.couleur ?? "").ToLowerInvariant();
            if (col.Contains("blanc") || p.id.EndsWith("-blanc") || p.id == "boitier-grand-vitre") Tag("blanc");
            else if (col.Contains("noir")) Tag("noir");
            if (p.id.Contains("pano") || p.id == "boitier-grand-vitre" || p.id == "boitier-mini-vitre") Tag("panoramique");
            if (p.id.Contains("sff") || p.id.Contains("mini") || p.id.Contains("compact")) Tag("compact");
            if (p.id.Contains("silence") || p.facadePleine || (p.bruitDb > 0 && p.bruitDb <= 27)) Tag("silencieux");
            if (p.id.Contains("bois") || (p.produit != null && p.produit.Contains("North"))) Tag("bois");
            if (p.id.Contains("lumineux") || p.id.Contains("rgb") || (p.produit != null && p.produit.ToUpperInvariant().Contains("RGB"))) Tag("rgb");
            if (p.id.Contains("pro") || p.id.Contains("creator") || p.id.Contains("station")) Tag("pro");
            p.profilEsthetique = string.Join(",", profils);

            if (string.IsNullOrEmpty(p.architecture))
            {
                switch (p.emplacement)
                {
                    case Emplacement.Processeur:
                        if (p.socket == "LGA1851") { p.architecture = "Arrow Lake (Core Ultra 200)"; p.finesseNm = 3; }
                        else if (p.id.Contains("-9")) { p.architecture = p.cacheMo >= 96 ? "Zen 5 + 3D V-Cache 2e gén." : "AMD Zen 5"; p.finesseNm = 4; }
                        else { p.architecture = p.cacheMo >= 96 ? "Zen 4 + 3D V-Cache" : "AMD Zen 4"; p.finesseNm = 5; }
                        break;
                    case Emplacement.CarteGraphique:
                        if (p.id.StartsWith("gpu-50") || p.id.StartsWith("gpu-pro-")) { p.architecture = "NVIDIA Blackwell"; p.finesseNm = 4; }
                        else if (p.id.StartsWith("gpu-40")) { p.architecture = "NVIDIA Ada Lovelace"; p.finesseNm = 4; }
                        else if (p.id.StartsWith("gpu-30")) { p.architecture = "NVIDIA Ampere"; p.finesseNm = 8; }
                        else if (p.id.StartsWith("gpu-90") || p.id == "gpu-r9700") { p.architecture = "AMD RDNA 4"; p.finesseNm = 4; }
                        else if (p.id.StartsWith("gpu-7")) { p.architecture = "AMD RDNA 3"; p.finesseNm = 5; }
                        else if (p.id.StartsWith("gpu-b")) { p.architecture = "Intel Xe2 Battlemage"; p.finesseNm = 4; }
                        break;
                    case Emplacement.CarteMere:
                        p.architecture = (r != null && r.Renseigne("chipset") ? "Chipset " + r.Texte("chipset") : p.socket) + " · PCIe " + p.generationPcie + ".0";
                        break;
                    case Emplacement.Alimentation:
                        p.architecture = (p.atx31 ? "ATX 3.1 / PCIe 5.1" : "ATX 2.x / 3.0") + " · 80 Plus " + p.certification;
                        break;
                    case Emplacement.Memoire:
                        p.architecture = p.frequence >= 7600 ? "DDR5 CUDIMM (horloge intégrée)" : p.typeMemoire + " double canal";
                        break;
                    case Emplacement.Stockage:
                        p.architecture = "NVMe M.2 2280 · PCIe " + p.generationPcie + ".0 x4";
                        break;
                    case Emplacement.StockageSecondaire:
                        p.architecture = p.EstDisqueDur ? "SATA III · plateaux CMR 7200 tr/min" : "SATA III 2,5 pouces";
                        break;
                    case Emplacement.Ecran:
                        p.architecture = !string.IsNullOrEmpty(p.dalle) ? "Dalle " + p.dalle : p.definition;
                        break;
                    case Emplacement.Boitier:
                        p.architecture = p.EstPanoramique ? "Châssis vitré panoramique" : p.EstCompact ? "Format compact mATX / SFF" : p.facadePleine ? "Châssis isolé acoustique" : "Châssis aéré (Mesh)";
                        break;
                    case Emplacement.Refroidissement:
                        p.architecture = p.typeRefroidissement == TypeRefroidissement.Watercooling ? "Boucle liquide fermée (AIO)" : p.typeRefroidissement == TypeRefroidissement.DoubleTour ? "Double tour à caloducs" : p.typeRefroidissement == TypeRefroidissement.BasProfil ? "Top-flow bas profil" : "Tour simple à caloducs";
                        break;
                    case Emplacement.Reseau:
                        p.architecture = p.wifi ? "Carte PCIe sans fil" : "Carte PCIe Ethernet filaire";
                        break;
                }
            }

            if (string.IsNullOrEmpty(p.pointFort))
            {
                switch (p.emplacement)
                {
                    case Emplacement.Boitier:
                        p.pointFort = p.fluxAir >= 85 ? "Flux d'air très élevé pour composants puissants" : p.EstSilencieux ? "Isolation phonique efficace en charge" : p.EstCompact ? "Encombrement réduit sur le bureau" : "Bon équilibre entre place et refroidissement";
                        break;
                    case Emplacement.Alimentation:
                        p.pointFort = p.atx31 ? "Câble natif 12V-2x6 ATX 3.1 prêt pour les GPU récents" : "Rendement stable certifié 80 Plus";
                        break;
                    case Emplacement.CarteMere:
                        p.pointFort = p.deuxCartesGraphiques ? "Deux ports x8/x8 dédiés au multi-GPU IA" : p.generationPcie >= 5 ? "PCIe 5.0 prêt pour les cartes et SSD nouvelle génération" : "Plateforme fiable au tarif contenu";
                        break;
                    case Emplacement.Processeur:
                        p.pointFort = p.cacheMo >= 96 ? "Mémoire cache 3D V-Cache imbattable en jeu" : p.coeurs >= 16 ? "Puissance multicœur de station de travail" : p.watts <= 65 ? "Consommation très sobre et facile à refroidir" : "Bon équilibre entre jeu et productivité";
                        break;
                    case Emplacement.Refroidissement:
                        p.pointFort = p.dissipationW >= 300 ? "Excellente marge thermique pour processeurs 170-250 W" : p.bruitDb <= 28 ? "Fonctionnement très discret même en charge" : p.typeRefroidissement == TypeRefroidissement.BasProfil ? "Hauteur minimale pour les boîtiers compacts" : "Fiable et sans pompe mécanique";
                        break;
                    case Emplacement.Memoire:
                        p.pointFort = p.frequence >= 7600 ? "Très haute bande passante pour plateformes modernes" : p.capaciteGo >= 64 ? "Large capacité pour l'IA locale et la création" : "Excellente réactivité en double canal";
                        break;
                    case Emplacement.Stockage:
                        p.pointFort = p.generationPcie >= 5 ? "Débits extrêmes jusqu'à 14 Go/s en PCIe 5.0" : "Temps de chargement instantanés et grande endurance";
                        break;
                    case Emplacement.CarteGraphique:
                        p.pointFort = p.vramGo >= 32 ? "Mémoire vidéo massive pour les grands modèles d'IA" : p.indiceJeu >= 80 ? "Fluide en 4K et ray tracing avancé" : p.vramGo >= 16 ? "16 Go de mémoire vidéo confortables pour durer" : "Efficace pour jouer avec un budget maîtrisé";
                        break;
                    case Emplacement.Ecran:
                        p.pointFort = p.dalle != null && p.dalle.Contains("OLED") ? "Noirs infinis et temps de réponse 0,03 ms" : p.hertz >= 240 ? "Fluidité compétitive ultra-réactive" : "Image nette et polyvalente";
                        break;
                }
            }

            if (string.IsNullOrEmpty(p.attention))
            {
                switch (p.emplacement)
                {
                    case Emplacement.Boitier:
                        p.attention = p.EstCompact ? "Vérifier la longueur du GPU et la hauteur du ventirad" : p.facadePleine ? "Aération plus restreinte avec une grosse carte graphique" : "Prévoir de la place sur le bureau";
                        break;
                    case Emplacement.Alimentation:
                        p.attention = !p.atx31 ? "Pas de connecteur natif 12V-2x6 ATX 3.1" : p.puissanceW <= 650 ? "Marge limitée pour les cartes graphiques haut de gamme" : "Vérifier la profondeur disponible dans le boîtier";
                        break;
                    case Emplacement.Processeur:
                        p.attention = p.watts >= 170 ? "Demande un refroidissement solide (double tour ou AIO)" : !p.graphiqueIntegre ? "Aucune partie graphique intégrée : GPU obligatoire" : "Bien activer le profil mémoire EXPO/XMP dans le BIOS";
                        break;
                    case Emplacement.CarteGraphique:
                        p.attention = p.watts >= 450 ? "Très forte dissipation thermique : boîtier aéré et ATX 3.1 conseillés" : p.vramGo <= 8 ? "8 Go de VRAM limitants au-delà du 1080p ou en IA" : p.longueurMm >= 330 ? "Carte très longue : vérifier l'espace du boîtier" : "Prévoir un bon flux d'air en façade";
                        break;
                    case Emplacement.Memoire:
                        p.attention = p.typeMemoire == "DDR4" ? "Incompatible avec les cartes mères DDR5 récentes" : p.barrettes >= 4 ? "Quatre barrettes sollicitent davantage le contrôleur mémoire" : "Activer XMP/EXPO dans le BIOS pour atteindre la fréquence annoncée";
                        break;
                    case Emplacement.Stockage:
                        p.attention = p.generationPcie >= 5 ? "Nécessite un port M.2 PCIe 5.0 et un dissipateur de carte mère" : p.cellules == "QLC" ? "Cellules QLC : débit en baisse sur les très longues écritures" : "Garder 15 % d'espace libre pour préserver les débits";
                        break;
                    case Emplacement.Ecran:
                        p.attention = p.definition == "4K" && p.hertz >= 144 ? "Demande une carte graphique haut de gamme pour exploiter les Hz" : p.dalle != null && p.dalle.Contains("OLED") ? "Activer les protections anti-marquage intégrées" : "Utiliser un câble DisplayPort pour profiter de la fréquence maximale";
                        break;
                }
            }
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
