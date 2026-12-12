using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Ordre = ordre de montage conseille. Les huit premiers sont indispensables, les suivants facultatifs.
    public enum Emplacement
    {
        Boitier,
        Alimentation,
        CarteMere,
        Processeur,
        Refroidissement,
        Memoire,
        Stockage,
        CarteGraphique,
        StockageSecondaire,
        Ventilation,
        Reseau,
        Ecran,
        CarteGraphique2     // seconde carte graphique (PC pour l'IA) : ajoutee en dernier pour ne pas decaler les sauvegardes
    }

    public enum Objectif { Gamer, IA }

    public enum TypeRefroidissement { Tour, DoubleTour, BasProfil, Watercooling }

    // Une ligne de fiche technique, comparable d'une piece a l'autre.
    public struct Caracteristique
    {
        public string nom;
        public string valeur;
        public float nombre;        // pour dire laquelle des deux pieces l'emporte
        public int sens;            // +1 : plus grand = mieux, -1 : plus petit = mieux, 0 : ne se compare pas
    }

    // Une piece du catalogue. Seuls les champs utiles a son emplacement sont remplis.
    public class Piece
    {
        public string id;
        // Nom affiche : la reference reelle du produit quand elle est connue (References),
        // sinon le nom de genre ecrit en francais dans le catalogue et traduit a la lecture.
        public string nom { get => !string.IsNullOrEmpty(produit) ? NomCommercial : Tr.NomPiece(nomFrancais); set => nomFrancais = value; }
        string nomFrancais;
        // Le genre de la piece (« Tour moyenne aérée », « Alimentation 750 W Gold ») : sert de sous-titre.
        public string genre => Tr.NomPiece(nomFrancais);
        // Famille utile aux regles et aux filtres (Nvidia, AMD, Intel...) ; pour les autres pieces, le fabricant.
        public string marque;

        // ---- Reference reelle (fichier Resources/Donnees/references.txt, voir References.cs)
        public string fabricant;    // ASUS, Corsair, Samsung...
        public string produit;      // nom commercial exact, sans le fabricant
        public string reference;    // reference du fabricant (peut manquer)
        public string dateReleve;   // date a laquelle le prix a ete constate (AAAA-MM-JJ)
        public string marchand;     // ou le prix a ete vu
        public string url;
        public string fiabilite;    // releve, ancien, estime, joueur
        public bool occasion;       // prix d'occasion
        public string NomCommercial => string.IsNullOrEmpty(fabricant) || produit.StartsWith(fabricant, System.StringComparison.OrdinalIgnoreCase) ? produit : fabricant + " " + produit;

        // ---- Details reels supplementaires (affiches dans la fiche)
        public bool deuxCartesGraphiques;   // carte mere : deux ports relies au processeur (x8/x8)
        public bool npu;                    // processeur : puce d'IA integree
        public bool graphiqueIntegre;       // processeur : partie graphique integree
        public int latence;                 // memoire : CL
        public int ecritureMo;              // stockage : ecriture en Mo/s
        public int endurance;               // stockage : To ecrits garantis (TBW)
        public string cellules;             // stockage : TLC, QLC, CMR...
        public string dalle;                // ecran : IPS, VA, OLED...
        public int emplacementsM2;          // carte mere
        public string ethernet;             // carte mere
        public float epaisseurSlots;        // carte graphique
        public int alimentationConseillee;  // carte graphique
        public string connecteur;           // carte graphique
        public bool ecranPompe;             // watercooling : ecran sur la pompe
        public string dimensions;           // boitier
        public string modulaire;            // alimentation
        public string couleur;
        public Emplacement emplacement;
        public int prix;            // euros, indicatif
        public string resume;
        public Color teinte = Color.white;
        public string modele;       // cle du modele 3D ; calculee si absente

        // ---- Metadonnees pedagogiques & esthetiques V5
        public string architecture;         // Zen 5, Arrow Lake, Blackwell, RDNA 4, ATX 3.1, QD-OLED...
        public int finesseNm;               // gravure en nanometres (CPU/GPU), 0 si non applicable
        public bool atx31;                  // alimentation : norme ATX 3.1 / connecteur natif 12V-2x6
        public string pointFort;            // atout principal affiche dans la fiche detaillee
        public string attention;            // point de vigilance affiche dans la fiche detaillee
        public string profilEsthetique;     // etiquettes separees par virgules : blanc, noir, panoramique, compact, silencieux, bois, rgb, pro

        // Compatibilite
        public string socket;       // processeur, carte mere
        public string typeMemoire;  // memoire, carte mere
        public string format;       // carte mere : ATX ou mATX
        public string formatsAcceptes; // boitier
        public float hauteur;       // boitier, en unites de scene
        public bool facadePleine;   // boitier : facade fermee (silencieux) au lieu de grillagee
        public int longueurGpuMaxMm;   // boitier
        public int radiateurMaxMm;  // boitier : plus grand radiateur de watercooling accepte
        public int hauteurRefroidMaxMm; // boitier : plus haut ventirad accepte
        public int baies35;         // boitier : emplacements pour disques durs
        public int hauteurMm;       // refroidissement a air
        public int radiateurMm;     // watercooling
        public int generationPcie;  // carte mere, SSD : 4 ou 5
        public bool wifi;           // carte mere : Wi-Fi integre ; carte reseau : c'est une carte Wi-Fi

        // Puissance
        public int watts;           // consommation en charge (processeur, carte graphique)
        public int coeurs;
        public int coeursEconomes;  // processeur : petits coeurs (les autres sont rapides)
        public int cacheMo;         // processeur : cache partage L3
        public int coeursGraphiques; // carte graphique : coeurs de calcul (0 = non renseigne)
        public int indiceJeu;       // 0 a 100
        public int indiceCalcul;    // processeur, 0 a 100
        public int indiceIA;        // carte graphique : vitesse de calcul pour l'IA, 0 a 100
        public int vramGo;
        public int longueurMm;      // carte graphique
        public int capaciteGo;      // memoire, stockage
        public int barrettes;       // memoire
        public int frequence;       // memoire, en MHz
        public int puissanceW;      // alimentation
        public string certification; // alimentation : Bronze, Gold...
        public int dissipationW;    // refroidissement
        public TypeRefroidissement typeRefroidissement;
        public string norme;        // stockage : PCIe 4.0, SATA... ; reseau : Wi-Fi 7...
        public int debitMo;         // stockage : lecture en Mo/s

        // Air, bruit, image
        public int fluxAir;         // boitier : aeration de 0 a 100 ; ventilation : ce qu'elle ajoute
        public int bruitDb;         // bruit en charge (ventilateurs de la piece)
        public int ventilateurs;    // ventilation : nombre de ventilateurs
        public string definition;   // ecran : 1080p, 1440p, 4K
        public int hertz;           // ecran
        public int pouces;          // ecran

        // Boitier : cette carte mere y rentre-t-elle ? (comparaison exacte : « mATX » n'est pas « ATX »)
        public bool AccepteFormat(string formatCarte)
        {
            if (string.IsNullOrEmpty(formatsAcceptes)) return false;
            foreach (var f in formatsAcceptes.Split(','))
                if (f.Trim() == formatCarte) return true;
            return false;
        }

        // Longueur du modele 3D d'une carte graphique (la longueur reelle est arrondie au modele le plus proche).
        public int LongueurVisuelle => !string.IsNullOrEmpty(modele) && modele.StartsWith("gpu-") && int.TryParse(modele.Substring(4), out int mm) ? mm : longueurMm;

        public bool EstDisqueDur => emplacement == Emplacement.StockageSecondaire && norme != null && norme.Contains("7200");

        // Verifie la presence d'une etiquette esthetique (blanc, noir, panoramique, compact, silencieux, bois, rgb, pro).
        public bool AProfil(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return false;
            string cible = tag.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(profilEsthetique))
            {
                foreach (var t in profilEsthetique.Split(','))
                    if (t.Trim().ToLowerInvariant() == cible) return true;
            }
            if (!string.IsNullOrEmpty(couleur) && couleur.ToLowerInvariant().Contains(cible)) return true;
            return false;
        }

        public bool EstBlanc => AProfil("blanc") || (!string.IsNullOrEmpty(id) && id.EndsWith("-blanc"));
        public bool EstCompact => AProfil("compact") || (emplacement == Emplacement.Boitier && hauteur <= 4.4f);
        public bool EstSilencieux => AProfil("silencieux") || facadePleine || (bruitDb > 0 && bruitDb <= 27);
        public bool EstPanoramique => AProfil("panoramique") || (!string.IsNullOrEmpty(id) && (id.Contains("pano") || id == "boitier-grand-vitre"));

        // Indice de rapport performance / prix (performance pour 100 EUR).
        public float RatioPerfPrix(Objectif objectif) => Performance(objectif) / Mathf.Max(1f, prix / 100f);

        static string ModeleOuSecours(string prefere, string secours)
        {
            if (!string.IsNullOrEmpty(prefere) && Resources.Load<GameObject>("Modeles/" + prefere) != null)
                return prefere;
            return secours;
        }

        // Nom du fichier de modele 3D (Resources/Modeles). Les pieces de meme forme partagent un modele.
        public string CleModele(Configuration c)
        {
            var boitier = c != null ? c.Obtenir(Emplacement.Boitier) : null;
            int h = Mathf.RoundToInt((boitier != null ? boitier.hauteur : 4.7f) * 10f);
            string secours;
            switch (emplacement)
            {
                case Emplacement.Boitier:
                    secours = "boitier-" + Mathf.RoundToInt(hauteur * 10f) + (facadePleine ? "-plein" : "");
                    if (!string.IsNullOrEmpty(modele)) return ModeleOuSecours(modele, secours);
                    if (id == "boitier-grand-vitre") return ModeleOuSecours("boitier-panoramique-52", secours);
                    return secours;
                case Emplacement.Alimentation:
                    secours = "alim";
                    return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
                case Emplacement.CarteMere:
                    secours = format == "ATX" ? "cm-atx" : "cm-matx";
                    return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
                case Emplacement.Processeur:
                    secours = socket == "LGA1851" ? "cpu-intel" : "cpu-amd";
                    return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
                case Emplacement.Refroidissement:
                    switch (typeRefroidissement)
                    {
                        case TypeRefroidissement.DoubleTour:
                            secours = "refroid-double";
                            return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
                        case TypeRefroidissement.BasProfil:
                            secours = "refroid-bas";
                            return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
                        case TypeRefroidissement.Watercooling:
                            secours = "refroid-aio" + radiateurMm + "-" + h;
                            if (ecranPompe) return ModeleOuSecours("refroid-aio" + radiateurMm + "e-" + h, secours);
                            return secours;
                    }
                    return "refroid-tour";
                case Emplacement.Memoire:
                    secours = barrettes >= 4 ? "ram-4" : "ram-2";
                    return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
                case Emplacement.Stockage: return "ssd";
                case Emplacement.CarteGraphique:
                    secours = "gpu-" + References.LongueurModele(longueurMm);
                    return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
                case Emplacement.StockageSecondaire: return EstDisqueDur ? "hdd" : "ssd-sata";
                case Emplacement.Ventilation: return "ventilos-" + ventilateurs + "-" + h;
                case Emplacement.Reseau: return wifi ? "wifi" : "reseau";
                case Emplacement.Ecran:
                    secours = "ecran-" + (pouces >= 34 ? 34 : pouces >= 32 ? 32 : pouces >= 27 ? 27 : 24);
                    return !string.IsNullOrEmpty(modele) ? ModeleOuSecours(modele, secours) : secours;
            }
            return !string.IsNullOrEmpty(modele) ? modele : id;
        }

        static string Capacite(int go) => Tr.NomPiece(go >= 1000 ? (go / 1000) + " To" : go + " Go");

        // Resume en une ligne, affiche sur la carte du catalogue.
        public string LigneSpecs()
        {
            switch (emplacement)
            {
                case Emplacement.Boitier:
                    return Tr.T("Cartes mères : {0} · Carte graphique jusqu'à {1} mm · Aération {2}/100", formatsAcceptes.Replace(",", ", "), longueurGpuMaxMm, fluxAir);
                case Emplacement.Alimentation:
                    return Tr.T("{0} W · 80 Plus {1}", puissanceW, certification);
                case Emplacement.CarteMere:
                    return Tr.T("Socket {0} · {1} · format {2}", socket, typeMemoire, format) + (wifi ? " · Wi-Fi" : "");
                case Emplacement.Processeur:
                    return Tr.T("Socket {0} · {1} cœurs · {2} W", socket, coeurs, watts);
                case Emplacement.Refroidissement:
                    return Tr.T("Dissipe jusqu'à {0} W", dissipationW) + " · " + (typeRefroidissement == TypeRefroidissement.Watercooling ? Tr.T("radiateur {0} mm", radiateurMm) : Tr.T("hauteur {0} mm", hauteurMm));
                case Emplacement.Memoire:
                    return Tr.T("{0} Go ({1} barrettes) · {2} {3}", capaciteGo, barrettes, typeMemoire, frequence);
                case Emplacement.Stockage:
                case Emplacement.StockageSecondaire:
                    return Capacite(capaciteGo) + " · " + norme + " · " + Tr.T("{0} Mo/s", Tr.Nombre(debitMo));
                case Emplacement.CarteGraphique:
                    return Tr.T("{0} Go de mémoire vidéo · {1} W · {2} mm", vramGo, watts, longueurMm);
                case Emplacement.Ventilation:
                    return Tr.T("{0} ventilateurs · aération +{1} · {2} dB", ventilateurs, fluxAir, bruitDb);
                case Emplacement.Reseau:
                    return norme;
                case Emplacement.Ecran:
                    return Tr.T("{0} pouces · {1} · {2} Hz", pouces, definition, hertz);
            }
            return "";
        }

        // Deux a quatre caracteristiques cles, en etiquettes courtes (fiche du catalogue, recapitulatif).
        public List<string> Puces()
        {
            var l = new List<string>();
            switch (emplacement)
            {
                case Emplacement.Boitier:
                    l.Add(formatsAcceptes.Replace(",", " · "));
                    l.Add(Tr.T("Carte graphique {0} mm", longueurGpuMaxMm));
                    l.Add(Tr.T("Aération {0}", fluxAir));
                    break;
                case Emplacement.Alimentation:
                    l.Add(puissanceW + " W");
                    l.Add("80 Plus " + certification);
                    if (atx31) l.Add("ATX 3.1");
                    if (modulaire == "oui") l.Add(Tr.T("Modulaire"));
                    break;
                case Emplacement.CarteMere:
                    l.Add(socket);
                    l.Add(format);
                    if (wifi) l.Add("Wi-Fi");
                    if (deuxCartesGraphiques) l.Add(Tr.T("2 cartes graphiques"));
                    break;
                case Emplacement.Processeur:
                    l.Add(socket);
                    l.Add(Tr.T("{0} cœurs", coeurs));
                    l.Add(watts + " W");
                    if (npu) l.Add("NPU");
                    break;
                case Emplacement.Refroidissement:
                    l.Add(Tr.T("{0} W évacués", dissipationW));
                    l.Add(typeRefroidissement == TypeRefroidissement.Watercooling ? Tr.T("Radiateur {0} mm", radiateurMm) : Tr.T("Hauteur {0} mm", hauteurMm));
                    if (ecranPompe) l.Add(Tr.T("Écran"));
                    break;
                case Emplacement.Memoire:
                    l.Add(Tr.T("{0} Go", capaciteGo));
                    l.Add(typeMemoire + "-" + frequence);
                    if (latence > 0) l.Add("CL" + latence);
                    break;
                case Emplacement.Stockage:
                case Emplacement.StockageSecondaire:
                    l.Add(Capacite(capaciteGo));
                    l.Add(norme.Replace(", 7200 tr/min", ""));
                    l.Add(Tr.T("{0} Mo/s", Tr.Nombre(debitMo)));
                    break;
                case Emplacement.CarteGraphique:
                    l.Add(Tr.T("{0} Go", vramGo));
                    l.Add(watts + " W");
                    l.Add(longueurMm + " mm");
                    if (occasion) l.Add(Tr.T("Occasion"));
                    break;
                case Emplacement.Ventilation:
                    l.Add(Tr.T("{0} ventilateurs", ventilateurs));
                    l.Add(Tr.T("Aération +{0}", fluxAir));
                    l.Add(bruitDb + " dB");
                    break;
                case Emplacement.Reseau:
                    l.Add(norme);
                    break;
                case Emplacement.Ecran:
                    l.Add(Tr.T("{0} pouces", pouces));
                    l.Add(definition);
                    l.Add(hertz + " Hz");
                    if (!string.IsNullOrEmpty(dalle)) l.Add(dalle);
                    break;
            }
            return l;
        }

        // Ou et quand le prix a ete constate (« relevé le 11 novembre 2026 · LDLC »).
        public string OrigineDuPrix()
        {
            if (string.IsNullOrEmpty(dateReleve)) return Tr.T("Prix indicatif");
            string quand = References.DateEnClair(dateReleve);
            string ou = string.IsNullOrEmpty(marchand) ? "" : " · " + marchand;
            switch (fiabilite)
            {
                case "joueur": return Tr.T("Prix corrigé dans ton fichier de prix");
                case "estime": return Tr.T("Prix estimé le {0}", quand) + ou;
                case "ancien": return Tr.T("Dernier prix connu, vu le {0}", quand) + ou;
            }
            return Tr.T("Prix relevé le {0}", quand) + ou;
        }

        // Valeur qui sert a trier « par performance » dans le catalogue.
        public float Performance(Objectif objectif)
        {
            switch (emplacement)
            {
                case Emplacement.Boitier: return fluxAir;
                case Emplacement.Alimentation: return puissanceW;
                case Emplacement.CarteMere: return generationPcie * 100 + (format == "ATX" ? 10 : 0) + (wifi ? 1 : 0);
                case Emplacement.Processeur: return objectif == Objectif.Gamer ? indiceJeu : indiceCalcul;
                case Emplacement.Refroidissement: return dissipationW;
                case Emplacement.Memoire: return capaciteGo + frequence / 10000f;
                case Emplacement.Stockage:
                case Emplacement.StockageSecondaire: return capaciteGo + debitMo / 100000f;
                case Emplacement.CarteGraphique: return objectif == Objectif.Gamer ? indiceJeu : vramGo * 3 + indiceIA;
                case Emplacement.Ventilation: return fluxAir;
                case Emplacement.Ecran: return hertz + (definition == "4K" ? 200 : definition == "1440p" ? 100 : 0);
            }
            return prix;
        }

        // Fiche technique complete : sert a la comparaison et a l'export.
        public List<Caracteristique> Fiche()
        {
            var f = new List<Caracteristique>();
            void L(string n, string v, float nombre = 0, int sens = 0) => f.Add(new Caracteristique { nom = n, valeur = v, nombre = nombre, sens = sens });

            L(Tr.T("Prix"), Tr.Prix(prix), prix, -1);
            if (!string.IsNullOrEmpty(fabricant)) L(Tr.T("Fabricant"), fabricant);
            else if (!string.IsNullOrEmpty(marque)) L(Tr.T("Marque"), Tr.T(marque));
            if (!string.IsNullOrEmpty(reference)) L(Tr.T("Référence"), reference);
            switch (emplacement)
            {
                case Emplacement.Boitier:
                    L(Tr.T("Cartes mères acceptées"), formatsAcceptes.Replace(",", ", "));
                    L(Tr.T("Carte graphique maximale"), longueurGpuMaxMm + " mm", longueurGpuMaxMm, 1);
                    L(Tr.T("Ventirad maximal"), hauteurRefroidMaxMm + " mm", hauteurRefroidMaxMm, 1);
                    L(Tr.T("Radiateur maximal"), radiateurMaxMm + " mm", radiateurMaxMm, 1);
                    L(Tr.T("Emplacements disque dur"), baies35.ToString(), baies35, 1);
                    L(Tr.T("Aération"), fluxAir + "/100", fluxAir, 1);
                    L(Tr.T("Bruit"), bruitDb + " dB", bruitDb, -1);
                    if (!string.IsNullOrEmpty(dimensions)) L(Tr.T("Dimensions"), dimensions);
                    break;
                case Emplacement.Alimentation:
                    L(Tr.T("Puissance"), puissanceW + " W", puissanceW, 1);
                    L(Tr.T("Certification"), "80 Plus " + certification);
                    if (atx31) L(Tr.T("Norme"), "ATX 3.1 / PCIe 5.1 (12V-2x6)");
                    if (!string.IsNullOrEmpty(modulaire)) L(Tr.T("Câblage modulaire"), modulaire == "oui" ? Tr.T("oui") : Tr.T("non"));
                    L(Tr.T("Bruit"), bruitDb + " dB", bruitDb, -1);
                    break;
                case Emplacement.CarteMere:
                    L("Socket", socket);
                    L(Tr.T("Format"), format);
                    L(Tr.T("Mémoire"), typeMemoire);
                    L(Tr.T("Ports PCIe"), Tr.T("génération {0}", generationPcie), generationPcie, 1);
                    L("Wi-Fi", wifi ? Tr.T("intégré") : Tr.T("non"), wifi ? 1 : 0, 1);
                    if (emplacementsM2 > 0) L(Tr.T("Emplacements M.2"), emplacementsM2.ToString(), emplacementsM2, 1);
                    if (!string.IsNullOrEmpty(ethernet)) L(Tr.T("Réseau filaire"), ethernet);
                    L(Tr.T("Deux cartes graphiques"), deuxCartesGraphiques ? Tr.T("oui (x8/x8)") : Tr.T("non"), deuxCartesGraphiques ? 1 : 0, 1);
                    break;
                case Emplacement.Processeur:
                    L("Socket", socket);
                    L(Tr.T("Cœurs"), coeursEconomes > 0 ? Tr.T("{0} ({1} rapides + {2} économes)", coeurs, coeurs - coeursEconomes, coeursEconomes) : coeurs.ToString(), coeurs, 1);
                    L(Tr.T("Cache L3"), cacheMo + " Mo", cacheMo, 1);
                    L(Tr.T("Consommation"), watts + " W", watts, -1);
                    L(Tr.T("Indice en jeu"), indiceJeu + "/100", indiceJeu, 1);
                    L(Tr.T("Indice en calcul"), indiceCalcul + "/100", indiceCalcul, 1);
                    L(Tr.T("Puce d'IA (NPU)"), npu ? Tr.T("oui") : Tr.T("non"), npu ? 1 : 0, 1);
                    L(Tr.T("Graphique intégré"), graphiqueIntegre ? Tr.T("oui") : Tr.T("non"));
                    break;
                case Emplacement.Refroidissement:
                    L(Tr.T("Chaleur évacuée"), dissipationW + " W", dissipationW, 1);
                    if (typeRefroidissement == TypeRefroidissement.Watercooling) L(Tr.T("Radiateur"), radiateurMm + " mm", radiateurMm, 0);
                    else L(Tr.T("Hauteur"), hauteurMm + " mm", hauteurMm, -1);
                    L(Tr.T("Bruit"), bruitDb + " dB", bruitDb, -1);
                    break;
                case Emplacement.Memoire:
                    L(Tr.T("Capacité"), Tr.T("{0} Go", capaciteGo), capaciteGo, 1);
                    L(Tr.T("Barrettes"), barrettes.ToString());
                    L(Tr.T("Norme"), typeMemoire);
                    L(Tr.T("Fréquence"), frequence + " MHz", frequence, 1);
                    if (latence > 0) L(Tr.T("Latence"), "CL" + latence, latence, -1);
                    break;
                case Emplacement.Stockage:
                case Emplacement.StockageSecondaire:
                    L(Tr.T("Capacité"), Capacite(capaciteGo), capaciteGo, 1);
                    L(Tr.T("Liaison"), norme);
                    L(Tr.T("Lecture"), Tr.T("{0} Mo/s", Tr.Nombre(debitMo)), debitMo, 1);
                    if (ecritureMo > 0) L(Tr.T("Écriture"), Tr.T("{0} Mo/s", Tr.Nombre(ecritureMo)), ecritureMo, 1);
                    if (endurance > 0) L(Tr.T("Endurance"), Tr.T("{0} To écrits", Tr.Nombre(endurance)), endurance, 1);
                    if (!string.IsNullOrEmpty(cellules)) L(Tr.T("Technologie"), cellules);
                    break;
                case Emplacement.CarteGraphique:
                    L(Tr.T("Mémoire vidéo"), Tr.T("{0} Go", vramGo), vramGo, 1);
                    L(Tr.T("Consommation"), watts + " W", watts, -1);
                    L(Tr.T("Longueur"), longueurMm + " mm", longueurMm, -1);
                    L(Tr.T("Indice en jeu"), indiceJeu + "/100", indiceJeu, 1);
                    L(Tr.T("Indice en IA"), indiceIA + "/100", indiceIA, 1);
                    L(Tr.T("Bruit"), bruitDb + " dB", bruitDb, -1);
                    if (epaisseurSlots > 0) L(Tr.T("Épaisseur"), Tr.T("{0} emplacements", epaisseurSlots.ToString("0.#")), epaisseurSlots, -1);
                    if (alimentationConseillee > 0) L(Tr.T("Alimentation conseillée"), alimentationConseillee + " W", alimentationConseillee, -1);
                    if (!string.IsNullOrEmpty(connecteur)) L(Tr.T("Connecteur"), connecteur);
                    if (occasion) L(Tr.T("État"), Tr.T("occasion, sans garantie"));
                    break;
                case Emplacement.Ventilation:
                    L(Tr.T("Ventilateurs"), ventilateurs.ToString(), ventilateurs, 1);
                    L(Tr.T("Aération ajoutée"), "+" + fluxAir, fluxAir, 1);
                    L(Tr.T("Bruit"), bruitDb + " dB", bruitDb, -1);
                    break;
                case Emplacement.Reseau:
                    L(Tr.T("Liaison"), norme);
                    break;
                case Emplacement.Ecran:
                    L(Tr.T("Diagonale"), Tr.T("{0} pouces", pouces), pouces, 1);
                    L(Tr.T("Définition"), definition);
                    L(Tr.T("Fréquence"), hertz + " Hz", hertz, 1);
                    if (!string.IsNullOrEmpty(dalle)) L(Tr.T("Dalle"), dalle);
                    break;
            }
            if (!string.IsNullOrEmpty(architecture)) L(Tr.T("Architecture"), architecture);
            if (finesseNm > 0) L(Tr.T("Finesse de gravure"), Tr.T("{0} nm", finesseNm), finesseNm, -1);
            if (!string.IsNullOrEmpty(pointFort)) L(Tr.T("Point fort"), Tr.T(pointFort));
            if (!string.IsNullOrEmpty(attention)) L(Tr.T("Point d'attention"), Tr.T(attention));
            return f;
        }
    }
}
