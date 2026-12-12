using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Marque un objet de la piece du setup que l'on peut prendre et deplacer sur le plateau.
    public class ArticlePose : MonoBehaviour
    {
        public string id;
    }

    // La piece du mode « Mon setup », en 3D : murs, sol, bureau, chaise, ecran, le PC du joueur et tous les articles choisis.
    // Elle est construite a l'ecart de l'atelier (bien au-dela de ce que voit sa camera) et a l'echelle reelle :
    // 1 unite = 10 cm, X vers la droite, Z vers le mur du fond. Les objets poses sur le plateau se deplacent a la souris.
    public class PieceSetup : MonoBehaviour
    {
        public static readonly Vector3 Origine = new Vector3(300f, 0f, 0f);
        const float MurFond = 15f, MurDroit = 24f;

        public static readonly Color[] Murs = { Hex("#3B4654"), Hex("#D8D5CE"), Hex("#23282F"), Hex("#6E8573"), Hex("#B36A4C"), Hex("#2B3A67"), Hex("#162636"), Hex("#C7BEB0") };
        public static readonly Color[] Sols = { Hex("#B58A5C"), Hex("#5C4332"), Hex("#8A8D91"), Hex("#3A4250"), Hex("#4A3324"), Hex("#646A73") };

        public string Selection { get; private set; }     // identifiant de l'article pris ou choisi
        public string Survol { get; private set; }        // identifiant de l'article sous le pointeur (il peut etre attrape)
        public bool Prise => pris != null;                // un article est tenu en ce moment
        public event Action Change;

        Atelier atelier;
        Camera cam;
        Transform racine;
        Light soleil;
        float intensiteSoleil;
        Color cielAmbiant, horizonAmbiant, solAmbiant;
        bool actif;

        // Geometrie du bureau en place (unites de scene, dans le repere de la piece)
        float hauteurPlateau = 7.4f, largeurPlateau = 14f, profondeurPlateau = 6f;
        Vector3 centrePlateau;
        readonly Dictionary<string, Transform> poses = new Dictionary<string, Transform>();
        Transform pris;
        Vector3 ecartPrise;
        LineRenderer anneau;    // cercle pose sur le plateau autour de l'article survole, choisi ou tenu

        // Sauvegarde de la camera de l'atelier
        Vector3 cibleAtelier;
        float distanceAtelier, distanceMinAtelier, distanceMaxAtelier, lacetMaxAtelier, tangageMaxAtelier;

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        void Awake()
        {
            atelier = GetComponent<Atelier>();
            cam = Camera.main;
            racine = Formes.Groupe(transform, "Piece du setup", Origine).transform;
            racine.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) soleil = l;
            if (soleil != null) intensiteSoleil = soleil.intensity;
            cielAmbiant = RenderSettings.ambientSkyColor;
            horizonAmbiant = RenderSettings.ambientEquatorColor;
            solAmbiant = RenderSettings.ambientGroundColor;
            Setup.Change += () => { if (actif) Construire(); };
        }

        // ------------------------------------------------------------ entree et sortie

        public void Activer(bool etat)
        {
            if (etat == actif) return;
            actif = etat;
            racine.gameObject.SetActive(actif);
            var orbite = atelier.Orbite;
            if (actif)
            {
                Construire();
                if (orbite != null)
                {
                    cibleAtelier = orbite.cible; distanceAtelier = orbite.distance; distanceMinAtelier = orbite.distanceMin; distanceMaxAtelier = orbite.distanceMax;
                    lacetMaxAtelier = orbite.lacetMax; tangageMaxAtelier = orbite.tangageMax;
                    orbite.cible = Origine + new Vector3(-1.5f, 7.6f, 6.5f);
                    orbite.distanceMin = 12f;
                    orbite.distanceMax = 46f;
                    orbite.lacetMin = -30f;
                    orbite.lacetMax = 62f;
                    orbite.tangageMax = 62f;
                    orbite.orbiteAuto = false;
                    orbite.Viser(29f, 20f, 29.5f);
                    orbite.Sauter();
                }
                Ambiance.FlouPermis(false);
            }
            else
            {
                pris = null;
                Survol = null;
                if (anneau != null) anneau.gameObject.SetActive(false);
                Selection = null;
                pris = null;
                if (orbite != null)
                {
                    orbite.cible = cibleAtelier; orbite.distanceMin = distanceMinAtelier; orbite.distanceMax = distanceMaxAtelier;
                    orbite.lacetMin = float.NaN;
                    orbite.lacetMax = lacetMaxAtelier;
                    orbite.tangageMax = tangageMaxAtelier;
                    orbite.verrou = false;
                    orbite.VueDeFace();
                    orbite.Sauter();
                }
                if (soleil != null) soleil.intensity = intensiteSoleil;
                RenderSettings.ambientSkyColor = cielAmbiant;
                RenderSettings.ambientEquatorColor = horizonAmbiant;
                RenderSettings.ambientGroundColor = solAmbiant;
                Ambiance.FlouPermis(true);
            }
        }

        public void Choisir(string id)
        {
            if (Selection == id) return;
            Selection = id;
            Change?.Invoke();
        }

        // Tourne l'article choisi d'un huitieme de tour.
        public void Tourner()
        {
            var place = Selection != null ? Setup.Placement(Selection) : null;
            if (place == null) return;
            place.angle = Mathf.Repeat(place.angle + 45f, 360f);
            Setup.Signaler();
        }

        // ------------------------------------------------------------ construction

        static Color Teinte(string texte, Color defaut)
        {
            string t = (texte ?? "").ToLowerInvariant();
            if (t.Length == 0) return defaut;
            if (t.Contains("brun")) return Hex("#3A2A20");
            if (t.Contains("noyer")) return Hex("#6B4A31");
            if (t.Contains("chêne") || t.Contains("frêne") || t.Contains("bouleau")) return Hex("#CDAA7D");
            if (t.Contains("blanc") || t.Contains("white")) return Hex("#E9EAEC");
            if (t.Contains("minéral")) return Hex("#BFC2BE");
            if (t.Contains("foncé") || t.Contains("anthracite") || t.Contains("graphite")) return Hex("#30353C");
            if (t.Contains("gris")) return Hex("#8B9096");
            if (t.Contains("noir") || t.Contains("black") || t.Contains("carbone")) return Hex("#15181D");
            if (t.Contains("bleu")) return Hex("#2F6FD6");
            if (t.Contains("rouge")) return Hex("#C8423A");
            if (t.Contains("vert")) return Hex("#4E8C5A");
            return defaut;
        }

        class Teintes
        {
            public Color principal = Hex("#1B1F26"), plateau = Hex("#CDAA7D"), pied = Hex("#E9EAEC"), tissu = Hex("#262B33");
            public bool retro;          // retroeclairage allume (clavier RGB, casque lumineux...)
            public bool allume;         // ecran ultrawide allume
            public bool posterAtelier;  // cadre affichant Visuels/poster_atelier
        }

        Material Matiere(string role, Teintes t)
        {
            switch (role)
            {
                case "Plateau": return Formes.Mat(t.plateau, 0.35f, 0f, "bois_n", 0.2f, 0.35f);
                case "Pied": return Formes.Mat(t.pied, 0.45f, 0.2f);
                case "Tissu": return Formes.Mat(t.tissu, 0.12f, 0f, "tresse_n", 2f, 0.6f);
                case "Principal": return Formes.Mat(t.principal, 0.42f, 0.1f, "grain_n", 6f, 0.25f);
                case "Touche": return Formes.Mat(Color.Lerp(t.principal, Color.white, t.principal.grayscale > 0.5f ? 0.2f : 0.1f), 0.3f);
                case "Retro": return t.retro ? Formes.Lumineux(Formes.CouleurEclairage, 2.4f) : Formes.Mat(Color.Lerp(t.principal, Color.black, 0.3f), 0.3f);
                case "Feuille": return Formes.Mat(Hex("#3F8A4B"), 0.3f);
                case "LueurA": return Formes.Lumineux(Palette.Accent, 2.2f);
                case "LueurB": return Formes.Lumineux(new Color(0.65f, 0.5f, 1f), 2.2f);
                case "LueurC": return Formes.Lumineux(new Color(1f, 0.5f, 0.75f), 2.2f);
                case "Affiche": return t.posterAtelier ? Formes.Poster("Visuels/poster_atelier", new Vector3(0f, 0.3f, -0.225f), new Vector2(3.4f, 4.0f)) : Formes.Mat(Palette.Accent, 0.2f);
                case "DalleSetup": return t.allume ? Formes.Image("ecran_a", new Vector3(0f, 3.225f, 0f), new Vector2(8.6f, 3.55f), 1.15f) : Formes.Mat(Hex("#05070A"), 0.92f);
                case "Sombre": return Formes.Mat(Palette.Graphite, 0.45f, 0.3f, "grain_n", 8f, 0.4f);
                case "Noir": return Formes.Mat(Hex("#0E1116"), 0.3f);
                case "Metal": return Formes.Mat(Palette.Aluminium, 0.62f, 0.95f, "metal_brosse_n", 2f, 0.5f);
                case "Clair": return Formes.Mat(Hex("#E6E7EA"), 0.4f);
                case "Bois": return Formes.Mat(Hex("#B98F60"), 0.35f, 0f, "bois_n", 0.4f, 0.5f);
                case "Rouge": return Formes.Mat(Palette.Erreur, 0.4f);
                case "Verre": return Formes.Mat(Hex("#101820"), 0.95f, 0.2f);
                case "LueurLampe": return Formes.Lumineux(Palette.LumiereCle, 3f);
                case "LueurVert": return Formes.Lumineux(Palette.Valide, 1.6f);
            }
            return Formes.Mat(Palette.Graphite, 0.4f);
        }

        // Instancie un modele du setup et l'habille.
        GameObject Modele(string cle, Transform parent, Vector3 position, float angle, Teintes teintes)
        {
            var source = Resources.Load<GameObject>("Modeles/" + cle);
            if (source == null)
            {
                Debug.LogError("[PC Architecte] Modèle du setup introuvable : Resources/Modeles/" + cle + ". Relancer Outils/generer_modeles.py.");
                return Formes.Groupe(parent, cle, position);
            }
            var go = Instantiate(source, parent);
            go.name = cle;
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            foreach (var rendu in go.GetComponentsInChildren<MeshRenderer>())
            {
                var materiaux = rendu.sharedMaterials;
                for (int i = 0; i < materiaux.Length; i++) materiaux[i] = Matiere(materiaux[i] != null ? materiaux[i].name : "", teintes);
                rendu.sharedMaterials = materiaux;
            }
            return go;
        }

        GameObject Bloc(string nom, Vector3 position, Vector3 taille, Material m)
        {
            var b = Formes.Bloc(racine, nom, position, taille, m);
            Destroy(b.GetComponent<Collider>());
            return b;
        }

        Light Lampe(string nom, Vector3 position, Color couleur, float intensite, float portee)
        {
            var l = new GameObject(nom).AddComponent<Light>();
            l.transform.SetParent(racine, false);
            l.transform.localPosition = position;
            l.type = LightType.Point;
            l.color = couleur;
            l.intensity = intensite;
            l.range = portee;
            l.shadows = LightShadows.None;
            return l;
        }

        static string Type(ArticleSetup a) => a.reference.Texte("type").ToLowerInvariant();

        // Les articles qui se posent sur le plateau et se deplacent a la souris.
        public static bool SurPlateau(ArticleSetup a)
        {
            string type = Type(a);
            switch (a.famille)
            {
                case FamilleSetup.Clavier: case FamilleSetup.Souris: case FamilleSetup.Tapis: case FamilleSetup.Casque: case FamilleSetup.Micro: case FamilleSetup.Manette: return true;
                case FamilleSetup.Lumiere: return type == "lampe" || type == "projecteur";
                case FamilleSetup.Accessoire: return type.Contains(@"support casque") || type.Contains(@"repose-poignets") || type.Contains(@"hub") || type.Contains(@"stream deck") || type.Contains(@"interface audio");
                case FamilleSetup.Deco: return type.Contains("lego") || type.Contains("écran");
            }
            return false;
        }

        public void Construire()
        {
            foreach (Transform enfant in racine) Destroy(enfant.gameObject);
            poses.Clear();
            var etat = Setup.Etat;
            int ambiance = Mathf.Clamp(etat.ambiance, 0, Setup.Ambiances.Length - 1);

            // ---- La piece : sol, mur du fond, mur de droite, plinthes
            var sol = Sols[Mathf.Clamp(etat.sol, 0, Sols.Length - 1)];
            var mur = Murs[Mathf.Clamp(etat.mur, 0, Murs.Length - 1)];
            bool parquet = etat.sol <= 1 || etat.sol == 4;
            Bloc("Sol", new Vector3(0f, -0.1f, -4f), new Vector3(50f, 0.2f, 40f), parquet ? Formes.Mat(sol, 0.42f, 0f, "bois_n", 0.12f, 0.6f, "bois_a") : Formes.Mat(sol, 0.2f, 0f, "grain_n", 3f, 0.5f));
            var matiereMur = Formes.Mat(mur, 0.12f, 0f, "mur_n", 0.2f, 0.6f);
            Bloc("Mur du fond", new Vector3(0f, 14f, MurFond + 0.15f), new Vector3(50f, 28f, 0.3f), matiereMur);
            Bloc("Mur de droite", new Vector3(MurDroit + 0.15f, 14f, -4f), new Vector3(0.3f, 28f, 40f), matiereMur);
            var plinthe = Formes.Mat(Color.Lerp(mur, Color.white, 0.5f), 0.3f);
            Bloc("Plinthe du fond", new Vector3(0f, 0.5f, MurFond - 0.05f), new Vector3(50f, 1f, 0.12f), plinthe);
            Bloc("Plinthe de droite", new Vector3(MurDroit - 0.05f, 0.5f, -4f), new Vector3(0.12f, 1f, 40f), plinthe);

            // Parement de chêne et éclairage indirect le long du mur, hors du volume du bureau.
            var chene = Formes.Mat(Hex("#86583D"), 0.32f, 0f, "bois_n", 1f, 0.4f, "bois_a");
            var feutre = Formes.Mat(Hex("#101720"), 0.1f);
            Bloc("Feutre acoustique", new Vector3(11.5f, 14.5f, MurFond - 0.05f), new Vector3(8.5f, 27, 0.1f), feutre);
            for (int i = 0; i < 17; i++)
                Bloc("Tasseau", new Vector3(7.5f + i * 0.5f, 14.5f, MurFond - 0.18f), new Vector3(0.34f, 27f, 0.2f), chene);
            // Teinte de l'applique murale selon les 5 ambiances :
            // 0 = Jour Studio, 1 = Matin Nordique, 2 = Soir Chaleureux, 3 = Cyber Neon, 4 = Cinema Sombre
            Color teinte = ambiance == 1 ? Hex("#CFE8FF") : ambiance == 3 ? Palette.Accent : ambiance == 4 ? Hex("#FFAA5C") : Palette.LumiereCle;
            Bloc("Profil lumineux", new Vector3(7.15f, 14.5f, MurFond - 0.15f), new Vector3(0.07f, 27, 0.07f), Formes.Lumineux(teinte, ambiance == 4 ? 1.8f : 3f));
            Lampe("Applique", new Vector3(6.6f, 11f, MurFond - 1.5f), teinte, ambiance == 4 ? 22f : ambiance == 3 ? 46f : 38f, 13f);
            if (parquet)
            {
                var joint = Formes.Mat(Color.Lerp(sol, Palette.BoisSombre, 0.58f));
                for (int i = 1; i < 22; i++)
                    Bloc("Joint du parquet", new Vector3(0, 0.001f, 15 - 1.8f * i), new Vector3(48f, 0.002f, 0.014f), joint);
            }

            // ---- Lumiere : 5 ambiances de studio
            float[] multSoleil = { 1.15f, 0.85f, 0.24f, 0.06f, 0.02f };
            float[] multAmbiant = { 1.24f, 1.06f, 0.52f, 0.28f, 0.17f };
            float[] intensitePlafond = { 260f, 195f, 120f, 18f, 8f };
            Color[] couleurPlafond = { Color.white, Hex("#DCEEFF"), Palette.LumiereCle, Hex("#7B6BFF"), Hex("#FFBF80") };

            if (soleil != null) soleil.intensity = intensiteSoleil * multSoleil[ambiance];
            Color ciel = ambiance == 1 ? Color.Lerp(cielAmbiant, Hex("#C4E2FF"), 0.45f)
                       : ambiance == 3 ? Color.Lerp(cielAmbiant, Hex("#7B5CFF"), 0.4f)
                       : cielAmbiant;
            RenderSettings.ambientSkyColor = ciel * multAmbiant[ambiance];
            RenderSettings.ambientEquatorColor = horizonAmbiant * multAmbiant[ambiance];
            RenderSettings.ambientGroundColor = solAmbiant * multAmbiant[ambiance];
            Lampe("Plafonnier", new Vector3(-2f, 24f, 2f), couleurPlafond[ambiance], intensitePlafond[ambiance], 60f);
            if (ambiance == 3)
                Lampe(@"Lueur cyber mur", new Vector3(-12f, 12f, MurFond - 2.5f), Hex("#9E7BFF"), 42f, 22f);

            // ---- Bureau
            var bureau = Setup.Choix(FamilleSetup.Bureau);
            bool debout = false;
            if (bureau != null)
            {
                var r = bureau.reference;
                bool angle = r.Texte("forme").StartsWith("angle");
                debout = r.Oui("assis_debout");
                float largeur = r.Nombre("largeur_cm");
                string cle = angle ? "setup-bureau-angle" : debout ? "setup-bureau-debout" : largeur <= 120f ? "setup-bureau-105" : largeur <= 150f ? "setup-bureau-140" : "setup-bureau-160";
                largeurPlateau = angle ? 14.2f : debout ? 16f : cle.EndsWith("105") ? 10.5f : cle.EndsWith("140") ? 14f : 16f;
                profondeurPlateau = angle ? 5f : debout ? 8f : cle.EndsWith("105") ? 5f : cle.EndsWith("140") ? 6f : 8f;
                hauteurPlateau = angle ? 7.5f : debout ? Mathf.Clamp(etat.hauteurBureau, 0.62f, 1.27f) * 10f : 7.4f;
                centrePlateau = new Vector3(-2f, hauteurPlateau, MurFond - 0.6f - profondeurPlateau * 0.5f);
                var teintes = new Teintes { plateau = Teinte(r.Texte("plateau"), Hex("#CDAA7D")), pied = Teinte(r.Texte("pieds"), Hex("#E9EAEC")) };
                Modele(cle, racine, new Vector3(centrePlateau.x, debout ? hauteurPlateau - 7.4f : 0f, centrePlateau.z), 0f, teintes);
                if (debout)
                {
                    // Bas des colonnes et pieds : ils s'allongent avec la hauteur choisie.
                    float bas = hauteurPlateau - 0.25f - 3f;
                    var matiere = Matiere("Pied", teintes);
                    foreach (int cote in new[] { -1, 1 })
                    {
                        float x = centrePlateau.x + cote * (largeurPlateau * 0.5f - 1.6f);
                        Bloc("Colonne", new Vector3(x, bas * 0.5f + 0.1f, centrePlateau.z + 0.4f), new Vector3(0.55f, bas, 0.38f), matiere);
                        Bloc("Pied", new Vector3(x, 0.12f, centrePlateau.z), new Vector3(0.8f, 0.24f, profondeurPlateau * 0.9f), matiere);
                    }
                }
            }
            else
            {
                // Établi prêté, comme l'écran de l'atelier. Aucun achat dans le profil.
                largeurPlateau = 14f;
                hauteurPlateau = 7.4f;
                profondeurPlateau = 6f;
                centrePlateau = new Vector3(-2f, hauteurPlateau, MurFond - 3.6f);
                Bloc("Établi prêté", centrePlateau - Vector3.up * 0.17f, new Vector3(14, 0.34f, 6), chene);
                foreach (float x in new[] { -8.4f, 4.4f })
                {
                    Bloc("Pied", new Vector3(x, 0.12f, centrePlateau.z), new Vector3(0.45f, 0.24f, 5.6f), feutre);
                    foreach (float dz in new[] { -2.4f, 2.4f })
                        Bloc("Montant", new Vector3(x, 3.55f, centrePlateau.z + dz), new Vector3(0.38f, 7f, 0.38f), feutre);
                }
            }
            bool aPlateau = largeurPlateau > 0;

            // ---- Le PC du joueur : sur le plateau s'il est assez large, sinon au sol a droite du bureau
            bool pcSurPlateau = aPlateau && largeurPlateau >= 13.5f;
            Vector3 placePc = pcSurPlateau ? new Vector3(centrePlateau.x + largeurPlateau * 0.5f - 2.9f, hauteurPlateau - 0.1f, centrePlateau.z + 0.3f)
                : new Vector3(centrePlateau.x + largeurPlateau * 0.5f + 3.4f, -0.1f, MurFond - 3f);
            ConstruirePc(placePc);

            // ---- Ecran : celui du montage, a l'echelle reelle
            var ecran = atelier.Config.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;
            float lEcran = ecran.pouces >= 34 ? 8f : ecran.pouces >= 32 ? 7.1f : ecran.pouces >= 27 ? 6f : 5.3f;
            float hEcran = ecran.pouces >= 34 ? 3.4f : ecran.pouces >= 32 ? 4f : ecran.pouces >= 27 ? 3.4f : 3f;
            ArticleSetup bras = Setup.Choix(FamilleSetup.Bras), rehausse = null, supportCasque = null;
            foreach (var a in Setup.ArticlesChoisis())
            {
                if (a.famille == FamilleSetup.Accessoire && Type(a).Contains("rehausse")) rehausse = a;
                if (a.famille == FamilleSetup.Accessoire && Type(a).Contains("support casque")) supportCasque = a;
            }
            float xEcran = centrePlateau.x - (pcSurPlateau ? 1.6f : 0f);
            float zEcran = aPlateau ? centrePlateau.z + profondeurPlateau * 0.5f - 1.7f : MurFond - 3f;
            float basEcran = hauteurPlateau + Mathf.Clamp(etat.hauteurEcran, 0.02f, 0.4f) * 10f;
            float socle = rehausse != null && bras == null ? 1f : 0f;
            var noirMat = Formes.Mat(Hex("#0E1116"), 0.35f);
            bool allume = Diagnostic.Analyser(atelier.Config).Pret;
            bool ultrawide = ecran.pouces >= 34 || (ecran.definition != null && ecran.definition.Contains("ultralarge")) || (bras != null && bras.reference.Oui("ultrawide"));
            if (ultrawide && bras == null)
            {
                // Modele 3D incurve 1800R avec pied aluminium en V et halo arriere.
                lEcran = 8.6f; hEcran = 3.55f;
                Modele("setup-ecran-ultrawide", racine, new Vector3(xEcran, hauteurPlateau + socle, zEcran + 0.1f), 0f, new Teintes { allume = allume, retro = ambiance >= 2 });
                if (rehausse != null) Modele("setup-rehausse", racine, new Vector3(xEcran, hauteurPlateau, zEcran - 0.2f), 0f, new Teintes());
            }
            else
            {
                Bloc("Dalle", new Vector3(xEcran, basEcran + hEcran * 0.5f, zEcran - 0.14f), new Vector3(lEcran, hEcran, 0.03f),
                    allume ? Formes.Image("ecran_a", new Vector3(0.5f, 0.5f, 0), Vector2.one, 1.1f) : Formes.Mat(Hex("#05070A"), 0.9f));
                Bloc("Coque de l'ecran", new Vector3(xEcran, basEcran + hEcran * 0.5f, zEcran), new Vector3(lEcran + 0.18f, hEcran + 0.18f, 0.25f), noirMat);
                if (bras != null)
                {
                    bool deux = bras.reference.Entier("ecrans") >= 2;
                    var teintesBras = new Teintes();
                    var modele = Modele(deux ? "setup-bras-double" : "setup-bras", racine, new Vector3(xEcran, hauteurPlateau, centrePlateau.z + profondeurPlateau * 0.5f - 0.6f), 0f, teintesBras);
                    // Le bras est modelise pour une platine a 4,3 de haut : on l'etire jusqu'au centre de l'ecran.
                    float vise = basEcran + hEcran * 0.5f - hauteurPlateau;
                    modele.transform.localScale = new Vector3(1f, Mathf.Max(0.5f, vise / 4.3f), 1f);
                }
                else
                {
                    if (rehausse != null) Modele("setup-rehausse", racine, new Vector3(xEcran, hauteurPlateau, zEcran - 0.2f), 0f, new Teintes());
                    float haut = basEcran + hEcran * 0.45f, bas = hauteurPlateau + socle;
                    Bloc("Pied de l'ecran", new Vector3(xEcran, (haut + bas) * 0.5f, zEcran + 0.25f), new Vector3(0.5f, Mathf.Max(0.2f, haut - bas), 0.25f), noirMat);
                    Bloc("Socle de l'ecran", new Vector3(xEcran, bas + 0.06f, zEcran + 0.05f), new Vector3(2.6f, 0.12f, 1.8f), noirMat);
                }
            }
            if (allume && ambiance >= 2) Lampe("Lueur de l'ecran", new Vector3(xEcran, basEcran + hEcran * 0.5f, zEcran - 2.5f), Color.Lerp(Palette.Accent, Ui.AccentB, 0.5f), ambiance == 4 ? 36f : 30f, 14f);
            float dessusEcran = basEcran + hEcran + 0.09f;

            // ---- Chaise : face a l'ecran, a la distance choisie
            var chaise = Setup.Choix(FamilleSetup.Chaise);
            float zChaise = zEcran - Mathf.Clamp(etat.distanceEcran, 0.35f, 1.1f) * 10f - 1.6f;
            if (chaise != null)
            {
                var r = chaise.reference;
                string type = r.Texte("type");
                bool tabouret = type.StartsWith("tabouret");
                string cle = tabouret ? "setup-chaise-tabouret" : type.StartsWith("gaming") ? "setup-chaise-gaming" : type.StartsWith("ergo") ? (r.Oui("appui_tete") ? "setup-chaise-ergo-tete" : "setup-chaise-ergo") : "setup-chaise-simple";
                var teintes = new Teintes { tissu = Teinte(r.Texte("couleur"), Hex("#262B33")), principal = Formes.CouleurEclairage };
                float assise = Mathf.Clamp(etat.hauteurChaise, 0.38f, tabouret ? 0.8f : 0.58f) * 10f;
                var position = new Vector3(xEcran, 0f, zChaise);
                Modele(tabouret ? "setup-chaise-base-tabouret" : "setup-chaise-base", racine, position, 0f, teintes);
                Modele(cle, racine, position + new Vector3(0f, assise, 0f), -14f, teintes);
            }

            // ---- Les articles
            int rangDeco = 0;
            foreach (var place in etat.articles)
            {
                var a = Setup.Trouver(place.id);
                if (a == null || a.famille == FamilleSetup.Bureau || a.famille == FamilleSetup.Chaise || a.famille == FamilleSetup.Bras) continue;
                var r = a.reference;
                string type = Type(a);
                var teintes = new Teintes { principal = Teinte(r.Texte("couleur"), Hex("#1B1F26")), tissu = Hex("#20242B") };
                teintes.retro = r.Texte("retroeclairage").StartsWith("RGB") || r.Texte("retroeclairage").StartsWith("blanc");
                Vector3 surPlateau = new Vector3(centrePlateau.x + place.x * 10f, hauteurPlateau, centrePlateau.z - place.z * 10f);
                GameObject objet = null;
                switch (a.famille)
                {
                    case FamilleSetup.Clavier:
                    {
                        string format = r.Texte("format");
                        objet = Modele(format.StartsWith("100") ? "setup-clavier-100" : format.StartsWith("TKL") || format.StartsWith("80") ? "setup-clavier-tkl" : format.StartsWith("75") ? "setup-clavier-75" : "setup-clavier-65", racine, surPlateau, place.angle, teintes);
                        break;
                    }
                    case FamilleSetup.Souris:
                        objet = Modele(r.Texte("forme").StartsWith("verticale") ? "setup-souris-verticale" : "setup-souris", racine, surPlateau, place.angle, teintes);
                        break;
                    case FamilleSetup.Tapis:
                    {
                        // « 900x400 » : largeur puis profondeur, en millimetres.
                        var cotes = r.Texte("dimensions_mm").Split('x');
                        float l = cotes.Length > 1 && float.TryParse(cotes[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float a0) ? a0 / 100f : 4.5f;
                        float p = cotes.Length > 1 && float.TryParse(cotes[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float a1) ? a1 / 100f : 4f;
                        bool verre = r.Texte("surface").StartsWith("verre");
                        objet = Formes.Bloc(racine, "Tapis de souris", surPlateau + new Vector3(0f, 0.015f, 0f), new Vector3(l, 0.03f, p), verre ? Formes.Mat(Hex("#1A2028"), 0.92f, 0.1f) : Formes.Mat(Hex("#14171C"), 0.08f, 0f, "tresse_n", 4f, 0.5f));
                        objet.transform.localRotation = Quaternion.Euler(0f, place.angle, 0f);
                        Destroy(objet.GetComponent<Collider>());
                        break;
                    }
                    case FamilleSetup.Casque:
                        // Sur son support s'il y en a un, sinon pose sur le plateau.
                        if (supportCasque != null && Setup.Placement(supportCasque.id) is PlacementSetup s)
                            objet = Modele(r.Oui("micro") ? "setup-casque-micro" : "setup-casque", racine,
                                new Vector3(centrePlateau.x + s.x * 10f, hauteurPlateau + 2.35f, centrePlateau.z - s.z * 10f - 0.05f), s.angle, teintes);
                        else objet = Modele(r.Oui("micro") ? "setup-casque-micro" : "setup-casque", racine, surPlateau, place.angle, teintes);
                        break;
                    case FamilleSetup.Micro:
                        if (r.Oui("bras_articule") || type.Contains("bras"))
                        {
                            teintes.retro = true;
                            objet = Modele("setup-bras-micro", racine, surPlateau, place.angle, teintes);
                        }
                        else objet = Modele(r.Texte("liaison").StartsWith("XLR") ? "setup-micro-xlr" : "setup-micro", racine, surPlateau, place.angle, teintes);
                        break;
                    case FamilleSetup.Manette:
                        teintes.retro = true;
                        objet = Modele("setup-manette", racine, surPlateau, place.angle, teintes);
                        break;
                    case FamilleSetup.Webcam:
                        Modele("setup-webcam", racine, new Vector3(xEcran, dessusEcran, zEcran), 0f, teintes);
                        break;
                    case FamilleSetup.Enceintes:
                    {
                        bool studio = r.Entier("puissance_w") >= 40;
                        foreach (int cote in new[] { -1, 1 })
                            Modele(studio ? "setup-enceinte-studio" : "setup-enceinte", racine, new Vector3(xEcran + cote * (lEcran * 0.5f + 1.3f), hauteurPlateau, zEcran + 0.1f), cote * -12f, teintes);
                        if (r.Texte("canaux").StartsWith("2.1")) Modele("setup-caisson-basses", racine, new Vector3(centrePlateau.x - largeurPlateau * 0.5f + 2f, 0f, centrePlateau.z + 1f), 0f, teintes);
                        break;
                    }
                    case FamilleSetup.Lumiere:
                        if (type == "lampe")
                        {
                            objet = Modele("setup-lampe", racine, surPlateau, place.angle, new Teintes { principal = Hex("#15181D") });
                            Lampe("Lumiere de la lampe", surPlateau + new Vector3(-1.2f, 3.6f, -1f), Palette.LumiereCle, ambiance <= 1 ? 14f : 42f, 16f);
                        }
                        else if (type == "barre")
                        {
                            Modele("setup-barre-ecran", racine, new Vector3(xEcran, dessusEcran, zEcran), 0f, new Teintes { principal = Hex("#15181D") });
                            Lampe("Lumiere de la barre", new Vector3(xEcran, dessusEcran - 0.6f, zEcran - 1.6f), Palette.LumiereCle, ambiance <= 1 ? 8f : 26f, 9f);
                        }
                        else if (type == "ruban" && aPlateau)
                        {
                            // Ruban lumineux colle derriere le plateau : il eclaire le mur.
                            var couleur = Formes.CouleurEclairage;
                            Bloc("Ruban lumineux", new Vector3(centrePlateau.x, hauteurPlateau - 0.3f, centrePlateau.z + profondeurPlateau * 0.5f + 0.06f), new Vector3(largeurPlateau - 0.6f, 0.08f, 0.04f), Formes.Lumineux(couleur, 3f));
                            foreach (float dx in new[] { -0.3f, 0.3f })
                                Lampe("Lueur du ruban", new Vector3(centrePlateau.x + dx * largeurPlateau, hauteurPlateau + 1.2f, centrePlateau.z + profondeurPlateau * 0.5f + 0.25f), couleur, ambiance <= 1 ? 10f : 46f, 12f);
                        }
                        else if (type == "panneaux")
                        {
                            Modele("setup-panneaux", racine, new Vector3(xEcran, Mathf.Max(dessusEcran + 4f, 17f), MurFond), 0f, teintes);
                            Lampe("Lueur des panneaux", new Vector3(xEcran, Mathf.Max(dessusEcran + 4f, 17f), MurFond - 2.5f), new Color(0.6f, 0.55f, 1f), ambiance <= 1 ? 10f : 50f, 16f);
                        }
                        else if (type == "hexagones-led")
                        {
                            Modele("setup-hexagones-led", racine, new Vector3(xEcran, Mathf.Max(dessusEcran + 4.3f, 17.3f), MurFond), 0f, teintes);
                            Lampe(@"Lueur des hexagones", new Vector3(xEcran, Mathf.Max(dessusEcran + 4.3f, 17.3f), MurFond - 2.6f), Color.Lerp(Palette.Accent, new Color(0.62f, 0.48f, 1f), 0.45f), ambiance <= 1 ? 14f : 56f, 18f);
                        }
                        else if (type == "projecteur")
                        {
                            objet = Modele("setup-projecteur", racine, surPlateau, place.angle, new Teintes { principal = Hex("#15181D") });
                            Lampe("Lumiere du projecteur", surPlateau + new Vector3(0f, 6.2f, -1.6f), Color.white, ambiance <= 1 ? 12f : 40f, 16f);
                        }
                        break;
                    case FamilleSetup.Accessoire:
                        if (type.Contains("multiprise")) Modele("setup-multiprise", racine, new Vector3(centrePlateau.x - 1f, 0f, MurFond - 0.9f), 0f, teintes);
                        else if (type.Contains("onduleur")) Modele("setup-onduleur", racine, new Vector3(centrePlateau.x - largeurPlateau * 0.5f + 0.9f, 0f, MurFond - 2.2f), 0f, teintes);
                        else if (type.Contains("support casque")) objet = Modele("setup-support-casque", racine, surPlateau, place.angle, teintes);
                        else if (type.Contains("repose-pieds")) Modele("setup-repose-pieds", racine, new Vector3(xEcran, 0f, zChaise + 4.6f), 0f, teintes);
                        else if (type.Contains("repose-poignets")) objet = Modele("setup-repose-poignets", racine, surPlateau, place.angle, teintes);
                        else if (type.Contains("goulotte") && aPlateau) Modele("setup-goulotte", racine, new Vector3(centrePlateau.x, hauteurPlateau - 0.3f, centrePlateau.z + profondeurPlateau * 0.5f - 0.9f), 0f, teintes);
                        else if (type.Contains("hub")) objet = Modele("setup-hub", racine, surPlateau, place.angle, teintes);
                        else if (type.Contains(@"stream deck"))
                        {
                            teintes.retro = true;
                            objet = Modele("setup-streamdeck", racine, surPlateau, place.angle, teintes);
                        }
                        else if (type.Contains(@"interface audio"))
                        {
                            teintes.retro = true;
                            objet = Modele("setup-interface-audio", racine, surPlateau, place.angle, teintes);
                        }
                        else if (type.Contains("tapis de sol")) Bloc("Tapis de sol", new Vector3(xEcran, 0.03f, zChaise + 0.6f), new Vector3(12f, 0.06f, 10f), Formes.Mat(Hex("#1A1D22"), 0.1f, 0f, "tresse_n", 3f, 0.5f));
                        else if (type.Contains("tableau")) Modele("setup-tableau-perfore", racine, new Vector3(centrePlateau.x - largeurPlateau * 0.5f - 1.5f, 14.5f, MurFond), 0f, new Teintes { principal = Palette.Accent });
                        break;
                    case FamilleSetup.Deco:
                        if (type.Contains("plante")) Modele("setup-plante", racine, new Vector3(-20f, 0f, MurFond - 3f), 0f, teintes);
                        else if (type.Contains("étagère")) Modele("setup-etagere", racine, new Vector3(centrePlateau.x + largeurPlateau * 0.5f + 3f, 17.5f, MurFond), 0f, new Teintes { principal = Palette.Accent });
                        else if (type.Contains("caisson")) Modele("setup-caisson-tiroirs", racine, new Vector3(centrePlateau.x - largeurPlateau * 0.5f - 2.6f, 0f, MurFond - 3.2f), 0f, teintes);
                        else if (type.Contains("lego")) objet = Modele("setup-plantes-briques", racine, surPlateau, place.angle, new Teintes { principal = Palette.Or });
                        else if (type.Contains("poster")) Modele("setup-cadre", racine, new Vector3(-14f - 3.2f * rangDeco++, 15f, MurFond), 0f, new Teintes { posterAtelier = true });
                        else if (type.Contains("cadre")) Modele("setup-cadre", racine, new Vector3(-14f - 3.2f * rangDeco++, 15f, MurFond), 0f, teintes);
                        else if (type.Contains("acoustique")) Modele("setup-panneaux-acoustiques", racine, new Vector3(xEcran - 0.2f, 15.2f, MurFond), 0f, teintes);
                        else if (type.Contains("écran")) objet = Modele("setup-ecran-pixels", racine, surPlateau, place.angle, teintes);
                        break;
                }
                if (objet == null || !SurPlateau(a) || !aPlateau) continue;
                // Zone de prise : une boite autour de l'objet, pour le saisir a la souris.
                var bornes = new Bounds(objet.transform.position, Vector3.zero);
                foreach (var rendu in objet.GetComponentsInChildren<Renderer>()) bornes.Encapsulate(rendu.bounds);
                var zone = objet.AddComponent<BoxCollider>();
                zone.center = objet.transform.InverseTransformPoint(bornes.center);
                var taille = objet.transform.InverseTransformVector(bornes.size);
                // Les petits objets (souris, manette) gardent une prise d'au moins 15 cm : on les attrape sans viser.
                var mini = objet.transform.InverseTransformVector(new Vector3(1.5f, 0.5f, 1.5f));
                zone.size = new Vector3(Mathf.Max(Mathf.Abs(taille.x), Mathf.Abs(mini.x)), Mathf.Max(Mathf.Abs(taille.y), Mathf.Abs(mini.y)), Mathf.Max(Mathf.Abs(taille.z), Mathf.Abs(mini.z)));
                if (objet.transform.localScale != Vector3.one) zone.size = Vector3.one;
                objet.AddComponent<ArticlePose>().id = a.id;
                poses[a.id] = objet.transform;
            }
            Change?.Invoke();
        }

        // Le PC du joueur, tel qu'il est monte dans l'atelier.
        void ConstruirePc(Vector3 position)
        {
            var c = atelier.Config;
            if (c.Obtenir(Emplacement.Boitier) == null) return;
            var pc = Formes.Groupe(racine, "PC du joueur", position).transform;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var piece = c.Obtenir(e);
                if (piece == null || e == Emplacement.Ecran) continue;
                var go = ModelesPieces.Construire(piece, c, pc, true);
                if (e == Emplacement.CarteGraphique2) go.transform.localPosition = new Vector3(0f, -ModelesPieces.EcartSecondeCarte, 0f);
            }
            foreach (var f in Finitions.Toutes)
                if (f != Finition.CableEcran && c.Faite(f) && c.Concerne(f)) ModelesFinitions.Construire(f, c, pc);
            if (Diagnostic.Analyser(c).Pret) ModelesPieces.ConstruireVitre(c.Obtenir(Emplacement.Boitier), pc);
            foreach (var col in pc.GetComponentsInChildren<Collider>()) Destroy(col);
            // Eclairage interieur bi-zone, comme dans l'atelier
            var led = Lampe("Lueur du PC", position + new Vector3(0.9f, 3f, -0.7f), Color.Lerp(Formes.CouleurEclairage, Palette.BlancMateriau, 0.6f), 9f, 7f);
            led.transform.SetParent(pc, true);
            var ledBas = Lampe(@"Lueur bas PC", position + new Vector3(-0.3f, 0.9f, -1.1f), Color.Lerp(Palette.LumiereCle, Color.white, 0.5f), 6.5f, 5.5f);
            ledBas.transform.SetParent(pc, true);
        }

        // ------------------------------------------------------------ deplacer un article a la souris

        void Update()
        {
            if (!actif || cam == null) return;
            var souris = Mouse.current;
            var clavier = Keyboard.current;
            if (clavier != null && clavier.rKey.wasPressedThisFrame && !InterfaceAtelier.SaisieEnCours) Tourner();
            if (souris == null) return;
            Suivre(souris.position.ReadValue(), souris.leftButton.wasPressedThisFrame, souris.leftButton.isPressed);
        }

        // Une image de la saisie a la souris : ou est le pointeur, le bouton vient-il d'etre enfonce, est-il tenu.
        // A part de Update pour pouvoir etre essayee sans souris.
        public void Suivre(Vector2 pos, bool appui, bool tenu)
        {
            var orbite = atelier.Orbite;

            if (pris == null)
            {
                // Ce qui est sous le pointeur peut etre attrape : on le montre (anneau, main ouverte).
                bool surInterface = InterfaceAtelier.PointeurSurInterface(pos);
                ArticlePose dessous = null;
                if (!surInterface && !(orbite != null && orbite.EnRotation) && Physics.Raycast(cam.ScreenPointToRay(pos), out var touche, 200f))
                    dessous = touche.collider.GetComponentInParent<ArticlePose>();
                Survol = dessous != null ? dessous.id : null;
                PlacerAnneau();
                if (!appui || surInterface) return;
                if (dessous == null) { Choisir(null); return; }
                Saisir(dessous.id, pos);
                return;
            }
            PlacerAnneau();

            if (tenu)
            {
                if (!SurLePlateau(pos, out var point)) return;
                var place = Setup.Placement(Selection);
                if (place == null) return;
                // L'objet suit le pointeur, par pas de 2 cm, sans depasser le bord du plateau.
                Vector3 vise = point + ecartPrise;
                float x = Mathf.Clamp((vise.x - centrePlateau.x) / 10f, -largeurPlateau / 20f + 0.04f, largeurPlateau / 20f - 0.04f);
                float z = Mathf.Clamp(-(vise.z - centrePlateau.z) / 10f, -profondeurPlateau / 20f + 0.04f, profondeurPlateau / 20f - 0.04f);
                place.x = Mathf.Round(x * 50f) / 50f;
                place.z = Mathf.Round(z * 50f) / 50f;
                pris.localPosition = new Vector3(centrePlateau.x + place.x * 10f, pris.localPosition.y, centrePlateau.z - place.z * 10f);
                return;
            }
            // Relache : la place est gardee.
            pris = null;
            if (orbite != null) orbite.verrou = false;
            if (atelier.Sons) atelier.Sons.Jouer(Sons.Type.Lacher);
            Setup.Signaler();
        }

        // Attrape un article pose sur le plateau : il suit la souris tant que le bouton est tenu.
        // Appele au clic sur l'objet, ou par sa poignee (VueSetup).
        public void Saisir(string id, Vector2? ou = null)
        {
            if (!actif || id == null || !poses.TryGetValue(id, out var objet) || objet == null) return;
            pris = objet;
            Survol = null;
            Choisir(id);
            if (atelier.Orbite != null) atelier.Orbite.verrou = true;
            var souris = Mouse.current;
            Vector2? pointeur = ou ?? (souris != null ? souris.position.ReadValue() : (Vector2?)null);
            ecartPrise = pointeur.HasValue && SurLePlateau(pointeur.Value, out var point) ? pris.localPosition - point : Vector3.zero;
            if (atelier.Sons) atelier.Sons.Jouer(Sons.Type.Saisir);
        }

        // Ou accrocher la poignee de l'article choisi : juste au-dessus de lui (repere du monde). Faux s'il n'est pas sur le plateau.
        public bool PointPoignee(out Vector3 point)
        {
            point = Vector3.zero;
            if (Selection == null || !poses.TryGetValue(Selection, out var objet) || objet == null) return false;
            var zone = objet.GetComponent<BoxCollider>();
            if (zone == null) return false;
            var b = zone.bounds;
            point = new Vector3(b.center.x, b.max.y + 0.5f, b.center.z);
            return true;
        }

        // L'anneau entoure l'article tenu (vert), survole (clair) ou choisi (bleu).
        void PlacerAnneau()
        {
            string id = pris != null ? Selection : Survol ?? Selection;
            Transform objet = null;
            if (id != null) poses.TryGetValue(id, out objet);
            var zone = objet != null ? objet.GetComponent<BoxCollider>() : null;
            if (zone == null)
            {
                if (anneau != null) anneau.gameObject.SetActive(false);
                return;
            }
            if (anneau == null)
            {
                anneau = new GameObject("Anneau de saisie").AddComponent<LineRenderer>();
                anneau.transform.SetParent(transform, false);
                anneau.loop = true;
                anneau.useWorldSpace = true;
                anneau.positionCount = 56;
                anneau.widthMultiplier = 0.07f;
                anneau.numCornerVertices = 2;
                anneau.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                anneau.receiveShadows = false;
            }
            anneau.gameObject.SetActive(true);
            anneau.sharedMaterial = Formes.Lumineux(pris != null ? Palette.Valide : id == Survol ? Palette.BlancMateriau : Palette.Accent, 1.6f);
            var b = zone.bounds;
            float rayon = Mathf.Max(b.extents.x, b.extents.z) * 1.12f + 0.12f;
            float y = Origine.y + hauteurPlateau + 0.05f;
            for (int i = 0; i < anneau.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / anneau.positionCount;
                anneau.SetPosition(i, new Vector3(b.center.x + Mathf.Cos(a) * rayon, y, b.center.z + Mathf.Sin(a) * rayon));
            }
        }

        // Point du plan du plateau sous le pointeur, dans le repere de la piece.
        bool SurLePlateau(Vector2 ecran, out Vector3 point)
        {
            point = Vector3.zero;
            var rayon = cam.ScreenPointToRay(ecran);
            var plan = new Plane(Vector3.up, Origine + new Vector3(0f, hauteurPlateau, 0f));
            if (!plan.Raycast(rayon, out float d)) return false;
            point = rayon.GetPoint(d) - Origine;
            return true;
        }
    }
}
