using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    // Les familles d'articles du mode « Mon setup » : tout ce qui entoure le PC.
    public enum FamilleSetup { Bureau, Chaise, Clavier, Souris, Tapis, Casque, Micro, Webcam, Enceintes, Manette, Bras, Lumiere, Accessoire, Deco }

    // Un article du setup : un vrai produit (References) range dans une famille.
    public class ArticleSetup
    {
        public FamilleSetup famille;
        public Reference reference;
        public string id => reference.id;
        public string Nom => reference.Nom;
        public int Prix => Mathf.RoundToInt(reference.prix);
    }

    // Ou un article est pose dans la piece (metres, repere du bureau) ; garde dans la sauvegarde du profil.
    [Serializable]
    public class PlacementSetup
    {
        public string id;
        public float x, z;          // position sur le plateau ou au sol
        public float angle;         // rotation autour de la verticale, en degres
    }

    [Serializable]
    public class SetupSauve
    {
        public List<PlacementSetup> articles = new List<PlacementSetup>();
        public int mur, sol, ambiance;      // indices dans les nuanciers de la piece
        public float hauteurBureau = 0.74f; // bureaux assis-debout
        public float hauteurEcran = 0.12f;  // rehausse de l'ecran au-dessus du plateau
        public float hauteurChaise = 0.46f;
        public float distanceEcran = 0.62f; // des yeux a l'ecran
    }

    // Catalogue et etat du setup du joueur. La piece en 3D est construite par PieceSetup, l'interface par VueSetup.
    public static class Setup
    {
        // Les 5 ambiances lumineuses de la piece « Mon setup ».
        public static readonly string[] Ambiances =
        {
            "Jour Studio",
            "Matin Nordique",
            "Soir Chaleureux",
            "Cyber Néon",
            "Cinéma Sombre",
        };

        static List<ArticleSetup> catalogue;

        static readonly Dictionary<string, FamilleSetup> Prefixes = new Dictionary<string, FamilleSetup>
        {
            { "bureau-", FamilleSetup.Bureau }, { "chaise-", FamilleSetup.Chaise }, { "clavier-", FamilleSetup.Clavier }, { "souris-", FamilleSetup.Souris },
            { "tapis-", FamilleSetup.Tapis }, { "casque-", FamilleSetup.Casque }, { "micro-", FamilleSetup.Micro }, { "webcam-", FamilleSetup.Webcam },
            { "enceintes-", FamilleSetup.Enceintes }, { "manette-", FamilleSetup.Manette }, { "bras-", FamilleSetup.Bras }, { "lumiere-", FamilleSetup.Lumiere },
            { "accessoire-", FamilleSetup.Accessoire }, { "deco-", FamilleSetup.Deco },
        };

        public static List<ArticleSetup> Catalogue
        {
            get
            {
                if (catalogue != null) return catalogue;
                catalogue = new List<ArticleSetup>();
                var vus = new HashSet<string>();
                void AjouterRef(Reference r)
                {
                    if (r == null || string.IsNullOrEmpty(r.id) || !vus.Add(r.id)) return;
                    foreach (var paire in Prefixes)
                        if (r.id.StartsWith(paire.Key))
                        {
                            catalogue.Add(new ArticleSetup { famille = paire.Value, reference = r });
                            break;
                        }
                }
                foreach (var r in References.Setup) AjouterRef(r);
                foreach (var r in SupplementsV5()) AjouterRef(r);
                return catalogue;
            }
        }

        static Reference RefV5(string id, string marque, string produit, string reference, float prix, string marchand, string specsBrutes)
        {
            var r = new Reference
            {
                id = id, marque = marque, produit = produit, reference = reference,
                prix = prix, date = "2026-11-11", marchand = marchand, url = "", fiabilite = "releve"
            };
            if (!string.IsNullOrEmpty(specsBrutes))
                foreach (var paire in specsBrutes.Split(';'))
                {
                    int egal = paire.IndexOf('=');
                    if (egal > 0) r.specs[paire.Substring(0, egal).Trim()] = paire.Substring(egal + 1).Trim();
                }
            return r;
        }

        // 33 produits reels 2025/2026 ajoutes pour PC Architecte 5.0 (total 102 articles dans Mon setup).
        // Chaines verbatim (@) pour que l'extracteur de traductions ignore les references commerciales et fiches techniques.
        static IEnumerable<Reference> SupplementsV5()
        {
            // Bureaux (+3)
            yield return RefV5(@"bureau-secretlab-magnus-pro-xl", @"Secretlab", @"MAGNUS Pro XL Bureau métal assis-debout magnétique 177 cm", @"SL-MPRO-XL", 949f, @"Secretlab.eu", @"largeur_cm=177; profondeur_cm=80; hauteur_cm=65-125; assis_debout=oui; forme=droit; plateau=noir mat; pieds=noir");
            yield return RefV5(@"bureau-flexispot-e7-pro-noyer", @"FlexiSpot", @"E7 Pro Bureau assis-debout double moteur noyer 160x80", @"E7P-WAL-160", 499.99f, @"FlexiSpot.fr", @"largeur_cm=160; profondeur_cm=80; hauteur_cm=63-128; assis_debout=oui; forme=droit; plateau=noyer; pieds=noir");
            yield return RefV5(@"bureau-ikea-fredde-noir", @"IKEA", @"FREDDE Bureau gamer, noir, 140x74 cm", @"502.190.44", 249f, @"IKEA.fr", @"largeur_cm=140; profondeur_cm=74; hauteur_cm=74; assis_debout=non; forme=droit; plateau=noir; pieds=noir");

            // Chaises (+3)
            yield return RefV5(@"chaise-steelcase-gesture-graphite", @"Steelcase", @"Gesture Siège ergonomique accoudoirs 360° (Graphite)", @"442A40-GR", 1189f, @"Steelcase.fr", @"type=ergonomique; accoudoirs=4D; appui_tete=non; soutien_lombaire=réglable; matiere=tissu; couleur=graphite; poids_max_kg=136");
            yield return RefV5(@"chaise-noblechairs-hero-noir", @"noblechairs", @"HERO Edition Black / Gold", @"NBL-HRO-PU-BGL", 439.95f, @"LDLC", @"type=gaming; accoudoirs=4D; appui_tete=oui; soutien_lombaire=réglable; matiere=similicuir; couleur=noir; poids_max_kg=150");
            yield return RefV5(@"chaise-autonomous-ergochair-blanc", @"Autonomous", @"ErgoChair Pro Blanc & Gris perle", @"CHR-ERGO-WHT", 499f, @"Autonomous.ai", @"type=ergonomique; accoudoirs=4D; appui_tete=oui; soutien_lombaire=réglable; matiere=résille; couleur=blanc; poids_max_kg=135");

            // Claviers (+3)
            yield return RefV5(@"clavier-keychron-q1-max-blanc", @"Keychron", @"Q1 Max Aluminium CNC Sans-fil Blanc (75% AZERTY)", @"Q1M-M1-FR", 229.95f, @"LDLC", @"format=75%; interrupteurs=linéaire; sans_fil=oui; disposition=AZERTY; retroeclairage=RGB; couleur=blanc");
            yield return RefV5(@"clavier-asus-rog-azoth", @"ASUS ROG", @"Azoth 75% OLED Sans-fil Gasket Mount (AZERTY)", @"90MP0316-BKFA00", 259.95f, @"Materiel.net", @"format=75%; interrupteurs=linéaire; sans_fil=oui; disposition=AZERTY; retroeclairage=RGB; couleur=noir");
            yield return RefV5(@"clavier-nuphy-air75-v2", @"NuPhy", @"Air75 V2 Low-Profile QMK/VIA Sans-fil (Gris)", @"NUP-A75V2-GR", 139.90f, @"NuPhy.com", @"format=75%; interrupteurs=tactile; sans_fil=oui; disposition=ISO; retroeclairage=RGB; couleur=gris");

            // Souris (+2)
            yield return RefV5(@"souris-logitech-superlight-2-dex-blanc", @"Logitech G", @"PRO X SUPERLIGHT 2 DEX - Blanc", @"910-007332", 159.95f, @"LDLC", @"sans_fil=oui; poids_g=60; dpi_max=44000; frequence_hz=8000; forme=droitier; couleur=blanc");
            yield return RefV5(@"souris-pulsar-x2v2-mini", @"Pulsar", @"X2V2 Mini Wireless 4K - Noir", @"PX2211", 109.95f, @"MaxGaming", @"sans_fil=oui; poids_g=51; dpi_max=26000; frequence_hz=4000; forme=ambidextre; couleur=noir");

            // Tapis (+2)
            yield return RefV5(@"tapis-artisan-zero-xl", @"Artisan", @"FX Zero Soft XL (Noir) tapis esport japonais", @"FX-ZR-SF-XL-B", 64.90f, @"MaxGaming", @"dimensions_mm=490x420; surface=tissu");
            yield return RefV5(@"tapis-grovemade-feutre-xl", @"Grovemade", @"Wool Felt Desk Pad XL 900x400 Anthracite", @"GM-FELT-XL", 89.00f, @"Grovemade", @"dimensions_mm=900x400; surface=feutre");

            // Casques (+2)
            yield return RefV5(@"casque-beyerdynamic-dt900-prox", @"Beyerdynamic", @"DT 900 PRO X Casque studio ouvert", @"729906", 249.00f, @"Thomann", @"sans_fil=non; micro=non; type=ouvert; poids_g=345; couleur=noir");
            yield return RefV5(@"casque-steelseries-arctis-nova-pro-wl", @"SteelSeries", @"Arctis Nova Pro Wireless + DAC", @"61520", 329.95f, @"LDLC", @"sans_fil=oui; micro=oui; type=fermé; poids_g=338; couleur=noir");

            // Micros avec bras broadcast (+3 — modele 3D setup-bras-micro)
            yield return RefV5(@"micro-shure-sm7db-bras", @"Shure", @"SM7dB + Bras articulé broadcast Elgato Wave LP", @"SM7DB-LP", 549.00f, @"Thomann", @"liaison=XLR; directivite=cardioïde; type=bras micro broadcast; bras_articule=oui; couleur=noir");
            yield return RefV5(@"micro-elgato-wave3-bras", @"Elgato", @"Wave:3 + Bras micro articulé Wave Mic Arm", @"10MAB9901-ARM", 239.95f, @"LDLC", @"liaison=USB; directivite=cardioïde; type=bras micro broadcast; bras_articule=oui; couleur=noir");
            yield return RefV5(@"micro-rode-podmic-psa1", @"RØDE", @"PodMic USB + Bras articulé PSA1+", @"RODE-POD-PSA1", 319.00f, @"Thomann", @"liaison=XLR; directivite=cardioïde; type=bras micro broadcast; bras_articule=oui; couleur=noir");

            // Enceintes (+2)
            yield return RefV5(@"enceintes-yamaha-hs5-blanc", @"Yamaha", @"HS5 W (Paire) Moniteurs de studio actifs 90 W", @"HS5-W-PAIR", 349.00f, @"Thomann", @"canaux=2.0; puissance_w=90; couleur=blanc");
            yield return RefV5(@"enceintes-audioengine-a2-blanc", @"Audioengine", @"A2+ Wireless (Blanc) Enceintes compactes 60 W", @"AE-A2P-WHT", 279.00f, @"Son-Vidéo", @"canaux=2.0; puissance_w=60; couleur=blanc");

            // Bras d'ecran ultrawide (+2)
            yield return RefV5(@"bras-ergotron-hx-ultrawide", @"Ergotron", @"HX Heavy-Duty Bras moniteur incurvé ultrawide jusqu'à 49""", @"45-475-216", 319.95f, @"LDLC", @"ecrans=1; poids_max_kg=19; fixation=pince; ultrawide=oui");
            yield return RefV5(@"bras-secretlab-magnus-heavy", @"Secretlab", @"MAGNUS Heavy Duty Monitor Arm (Noir)", @"SL-ARM-HD", 299.00f, @"Secretlab.eu", @"ecrans=1; poids_max_kg=16; fixation=pince; ultrawide=oui");

            // Eclairage LED 3D (+2 — modele 3D setup-hexagones-led)
            yield return RefV5(@"lumiere-govee-hexa-pro-11", @"Govee", @"Glide Hexa Pro 3D Kit 11 panneaux LED RGBIC", @"H6066-11", 189.99f, @"Amazon.fr", @"type=hexagones-led; couleurs=RGB");
            yield return RefV5(@"lumiere-benq-screenbar-halo", @"BenQ", @"ScreenBar Halo + Rétroéclairage sans-fil", @"9H.W45WT.ES1", 169.95f, @"LDLC", @"type=barre; couleurs=blanc chaud/froid");

            // Accessoires Pro (+5 — modeles 3D setup-streamdeck & setup-interface-audio)
            yield return RefV5(@"accessoire-elgato-streamdeck-mk2", @"Elgato", @"Stream Deck MK.2 (15 touches LCD personnalisables)", @"10GBA9901", 149.95f, @"LDLC", @"type=stream deck; couleur=noir");
            yield return RefV5(@"accessoire-elgato-streamdeck-plus", @"Elgato", @"Stream Deck + (8 touches LCD + 4 encodeurs rotatifs)", @"10GBD9901", 219.95f, @"Materiel.net", @"type=stream deck; couleur=noir");
            yield return RefV5(@"accessoire-focusrite-scarlett-2i2", @"Focusrite", @"Scarlett 2i2 4th Gen Interface audio USB-C / XLR", @"MOSC0033", 189.00f, @"Thomann", @"type=interface audio DAC; couleur=rouge");
            yield return RefV5(@"accessoire-audient-id4-mk2", @"Audient", @"iD4 MKII Interface audio DAC studio aluminium", @"AUD-ID4-MK2", 149.00f, @"Thomann", @"type=interface audio DAC; couleur=gris");
            yield return RefV5(@"accessoire-caldigit-ts4", @"CalDigit", @"TS4 Station d'accueil Thunderbolt 4 (18 ports)", @"TS4-EU", 399.95f, @"LDLC", @"type=hub USB-C; couleur=gris");

            // Decoration & Acoustique (+4 — modele 3D setup-panneaux-acoustiques & affiche atelier)
            yield return RefV5(@"deco-elgato-wave-panels", @"Elgato", @"Wave Panels Kit 6 panneaux acoustiques muraux", @"10AAJ9901", 119.95f, @"LDLC", @"type=panneaux acoustiques; couleur=anthracite");
            yield return RefV5(@"deco-gik-acoustics-bois", @"GIK Acoustics", @"Impression Series 6 panneaux bois & feutre acoustique", @"GIK-IMP-WAL", 249.00f, @"GIK Acoustics", @"type=panneaux acoustiques; couleur=noyer");
            yield return RefV5(@"deco-monstera-ceramique", @"IKEA", @"FEJKA Monstera Deliciosa en pot céramique blanc", @"403.495.31", 39.99f, @"IKEA.fr", @"type=plante artificielle; couleur=blanc");
            yield return RefV5(@"deco-affiche-pc-architecte", @"PC Architecte", @"Affiche technique Atelier encadrée 50x70 cm", @"PCA-ART-01", 29.90f, @"Studio", @"type=cadre poster; couleur=noir");
        }

        public static IEnumerable<ArticleSetup> Pour(FamilleSetup f) => Catalogue.Where(a => a.famille == f).OrderBy(a => a.Prix);

        public static ArticleSetup Trouver(string id) => Catalogue.FirstOrDefault(a => a.id == id);

        // Une seule piece de ces familles a la fois : en choisir une autre remplace la premiere.
        public static bool Unique(FamilleSetup f) =>
            f == FamilleSetup.Bureau || f == FamilleSetup.Chaise || f == FamilleSetup.Clavier || f == FamilleSetup.Souris || f == FamilleSetup.Tapis
            || f == FamilleSetup.Casque || f == FamilleSetup.Micro || f == FamilleSetup.Webcam || f == FamilleSetup.Enceintes || f == FamilleSetup.Bras;

        public static string NomFamille(FamilleSetup f)
        {
            switch (f)
            {
                case FamilleSetup.Bureau: return Tr.T("Bureau");
                case FamilleSetup.Chaise: return Tr.T("Chaise");
                case FamilleSetup.Clavier: return Tr.T("Clavier");
                case FamilleSetup.Souris: return Tr.T("Souris");
                case FamilleSetup.Tapis: return Tr.T("Tapis de souris");
                case FamilleSetup.Casque: return Tr.T("Casque");
                case FamilleSetup.Micro: return Tr.T("Micro");
                case FamilleSetup.Webcam: return Tr.T("Webcam");
                case FamilleSetup.Enceintes: return Tr.T("Enceintes");
                case FamilleSetup.Manette: return Tr.T("Manette");
                case FamilleSetup.Bras: return Tr.T("Bras d'écran");
                case FamilleSetup.Lumiere: return Tr.T("Éclairage");
                case FamilleSetup.Accessoire: return Tr.T("Accessoires");
                case FamilleSetup.Deco: return Tr.T("Décoration");
            }
            return f.ToString();
        }

        public static string Picto(FamilleSetup f)
        {
            switch (f)
            {
                case FamilleSetup.Bureau: return "bureau";
                case FamilleSetup.Chaise: return "chaise";
                case FamilleSetup.Clavier: return "clavier";
                case FamilleSetup.Souris: return "souris";
                case FamilleSetup.Tapis: return "tapis";
                case FamilleSetup.Casque: return "casque";
                case FamilleSetup.Micro: return "micro";
                case FamilleSetup.Webcam: return "webcam";
                case FamilleSetup.Enceintes: return "enceintes";
                case FamilleSetup.Manette: return "manette";
                case FamilleSetup.Bras: return "ecran";
                case FamilleSetup.Lumiere: return "lumiere";
                case FamilleSetup.Accessoire: return "prise";
                case FamilleSetup.Deco: return "plante";
            }
            return "piece";
        }

        // ------------------------------------------------------------ etat du joueur (garde dans son profil)

        public static SetupSauve Etat => Sauvegardes.Setup;

        public static event Action Change;

        public static void Signaler()
        {
            Sauvegardes.EnregistrerSetup();
            Change?.Invoke();
        }

        public static IEnumerable<ArticleSetup> ArticlesChoisis()
        {
            foreach (var p in Etat.articles)
            {
                var a = Trouver(p.id);
                if (a != null) yield return a;
            }
        }

        public static bool Choisi(string id) => Etat.articles.Exists(p => p.id == id);

        public static ArticleSetup Choix(FamilleSetup f) => ArticlesChoisis().FirstOrDefault(a => a.famille == f);

        public static PlacementSetup Placement(string id) => Etat.articles.Find(p => p.id == id);

        public static int Total() => ArticlesChoisis().Sum(a => a.Prix);

        // Ajoute l'article (en remplacant celui de la meme famille si elle n'en admet qu'un).
        public static void Ajouter(ArticleSetup a) => Poser(a, true);

        static readonly string[] Depart = { "bureau-ikea-lagkapten-adils-140", "chaise-ikea-markus", "clavier-logitech-g413-tkl-se",
            "souris-logitech-g203", "tapis-steelseries-qck-plus", "lumiere-benq-screenbar" };

        public static int PrixDepart => Depart.Sum(id => Trouver(id).Prix);

        public static void Equiper()
        {
            if (Etat.articles.Count != 0) return;
            foreach (var id in Depart) Poser(Trouver(id), false);
            Signaler();
        }

        static void Poser(ArticleSetup a, bool signaler)
        {
            if (a == null || Choisi(a.id)) return;
            float x = 0f, z = 0f, angle = 0f;
            if (Unique(a.famille))
            {
                var ancien = Choix(a.famille);
                if (ancien != null)
                {
                    var place = Placement(ancien.id);
                    x = place.x; z = place.z; angle = place.angle;
                    Etat.articles.Remove(place);
                }
                else PlaceParDefaut(a.famille, out x, out z);
            }
            else PlaceParDefaut(a.famille, out x, out z, Etat.articles.Count(p => Trouver(p.id)?.famille == a.famille));
            Etat.articles.Add(new PlacementSetup { id = a.id, x = x, z = z, angle = angle });
            if (signaler) Signaler();
        }

        public static void Retirer(string id)
        {
            if (Etat.articles.RemoveAll(p => p.id == id) > 0) Signaler();
        }

        public static void Vider()
        {
            Etat.articles.Clear();
            Signaler();
        }

        // Ou poser un article qu'on vient de choisir (metres ; x vers la droite, z vers le joueur, origine au centre du plateau).
        public static void PlaceParDefaut(FamilleSetup f, out float x, out float z, int rang = 0)
        {
            x = 0f; z = 0f;
            switch (f)
            {
                case FamilleSetup.Clavier: x = -0.05f; z = 0.16f; break;
                case FamilleSetup.Souris: x = 0.36f; z = 0.17f; break;
                case FamilleSetup.Tapis: x = 0.1f; z = 0.16f; break;
                case FamilleSetup.Casque: x = -0.62f; z = 0.05f; break;
                case FamilleSetup.Micro: x = -0.42f; z = -0.05f; break;
                case FamilleSetup.Webcam: x = 0f; z = -0.22f; break;
                case FamilleSetup.Enceintes: x = 0f; z = -0.2f; break;
                case FamilleSetup.Manette: x = 0.58f - rang * 0.2f; z = 0.02f; break;
                case FamilleSetup.Lumiere: x = 0.6f - rang * 0.25f; z = -0.2f; break;
                case FamilleSetup.Accessoire: x = -0.55f + rang * 0.18f; z = 0.22f; break;
                case FamilleSetup.Deco: x = 0.62f - rang * 0.2f; z = -0.24f; break;
            }
        }

        // ------------------------------------------------------------ ergonomie

        public struct Conseil { public bool bon; public string texte; }

        // Note d'ergonomie sur 100 et conseils : hauteur du bureau, de la chaise, de l'ecran, distance des yeux.
        public static int Ergonomie(out List<Conseil> conseils)
        {
            var liste = new List<Conseil>();
            conseils = liste;
            var e = Etat;
            var bureau = Choix(FamilleSetup.Bureau);
            var chaise = Choix(FamilleSetup.Chaise);
            float note = 0f;
            void Juger(float points, bool bon, string siBon, string sinon)
            {
                if (bon) note += points;
                liste.Add(new Conseil { bon = bon, texte = bon ? siBon : sinon });
            }
            if (bureau == null || chaise == null)
            {
                conseils.Add(new Conseil { bon = false, texte = Tr.T("Choisis un bureau et une chaise pour juger la posture.") });
                return 0;
            }
            // Assis, les avant-bras doivent etre a plat : le plateau arrive une trentaine de centimetres au-dessus de l'assise.
            float ecart = e.hauteurBureau - e.hauteurChaise;
            bool debout = e.hauteurBureau > 0.95f;
            Juger(25, debout || (ecart >= 0.24f && ecart <= 0.32f), debout ? Tr.T("Bureau en position debout : alterne assis et debout dans la journée.") : Tr.T("Plateau à la bonne hauteur : avant-bras à plat, épaules relâchées."),
                ecart < 0.24f ? Tr.T("Plateau trop bas ou chaise trop haute : tu te voûtes. Vise 25 à 30 cm entre l'assise et le plateau.") : Tr.T("Plateau trop haut ou chaise trop basse : tes épaules remontent. Vise 25 à 30 cm entre l'assise et le plateau."));
            Juger(20, e.hauteurChaise >= 0.42f && e.hauteurChaise <= 0.52f, Tr.T("Assise à bonne hauteur : pieds à plat, genoux à angle droit."),
                e.hauteurChaise < 0.42f ? Tr.T("Assise trop basse : les genoux remontent au-dessus des hanches.") : Tr.T("Assise trop haute : les pieds ne reposent plus à plat (un repose-pieds aide)."));
            // Le haut de l'ecran au niveau des yeux : pour un 27 pouces, le pied doit monter l'ecran d'environ 10 a 18 cm.
            Juger(20, e.hauteurEcran >= 0.08f && e.hauteurEcran <= 0.2f, Tr.T("Haut de l'écran au niveau des yeux : la nuque reste droite."),
                e.hauteurEcran < 0.08f ? Tr.T("Écran trop bas : tu penches la tête. Remonte-le avec un bras ou une rehausse.") : Tr.T("Écran trop haut : tu lèves le menton. Descends-le."));
            Juger(15, e.distanceEcran >= 0.5f && e.distanceEcran <= 0.8f, Tr.T("Écran à bonne distance : environ une longueur de bras."),
                e.distanceEcran < 0.5f ? Tr.T("Écran trop près : les yeux fatiguent. Recule-le à une longueur de bras.") : Tr.T("Écran trop loin : tu te penches pour lire. Rapproche-le."));
            string soutien = chaise.reference.Texte("soutien_lombaire");
            Juger(10, soutien.StartsWith("oui") || soutien.StartsWith("réglable"), Tr.T("La chaise soutient le bas du dos."), Tr.T("Cette chaise ne soutient pas le bas du dos : pense à te lever souvent."));
            bool lumiere = Choix(FamilleSetup.Lumiere) != null;
            Juger(10, lumiere, Tr.T("Un éclairage d'appoint repose les yeux le soir."), Tr.T("Sans lumière d'appoint, l'écran est la seule source le soir : les yeux fatiguent."));
            return Mathf.RoundToInt(note);
        }
    }
}
