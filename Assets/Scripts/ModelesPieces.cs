using UnityEngine;

namespace PCArchitecte
{
    // Charge le modele 3D de chaque piece et l'habille aux couleurs de la palette.
    // Les modeles (Assets/Resources/Modeles) sont fabriques par Outils/generer_modeles.py :
    // chacun est deja a sa place dans le boitier, et ses materiaux ne portent qu'un nom de role.
    // Repere : 1 unite = 10 cm. Le boitier est ouvert cote -Z (vers la camera),
    // la carte mere est fixee sur la paroi +Z, l'arriere du PC est cote -X.
    public static class ModelesPieces
    {
        const float Sol = 0.1f;
        const float HautCarte = 4.1f;
        const float CentreCarteX = -0.85f;
        const float FaceCarte = 0.90f;

        static Vector3 SurCarte(float dx, float dy, float z) => new Vector3(CentreCarteX + dx, HautCarte + dy, z);

        public static Vector3 PositionSocket => SurCarte(-0.25f, -0.95f, FaceCarte);

        // La seconde carte graphique est le meme modele que la premiere, pose plus bas, dans le dernier port de la carte mere.
        public const float EcartSecondeCarte = 0.74f;

        // Centre de la dalle d'un ecran selon sa diagonale (memes cotes que le script Blender).
        public static Vector3 CentreDalle(int pouces)
        {
            float largeur = pouces >= 34 ? 4.8f : pouces >= 32 ? 4.2f : pouces >= 27 ? 3.6f : 3.2f;
            float hauteur = pouces >= 34 ? 2.0f : pouces >= 32 ? 2.36f : pouces >= 27 ? 2.03f : 1.8f;
            return new Vector3(-2.9f - largeur * 0.5f, 0.75f + hauteur * 0.5f, 2.6f);
        }

        public static Vector2 TailleDalle(int pouces) =>
            new Vector2(pouces >= 34 ? 4.8f : pouces >= 32 ? 4.2f : pouces >= 27 ? 3.6f : 3.2f, pouces >= 34 ? 2.0f : pouces >= 32 ? 2.36f : pouces >= 27 ? 2.03f : 1.8f);

        // Ou flotte le repere d'un emplacement encore vide.
        public static Vector3 PositionRepere(Emplacement e, Configuration c)
        {
            var boitier = c.Obtenir(Emplacement.Boitier);
            float h = boitier != null ? boitier.hauteur : 4.7f;
            switch (e)
            {
                case Emplacement.Boitier: return new Vector3(0, 2.2f, 0);
                case Emplacement.Alimentation: return new Vector3(-1.45f, 0.6f, -0.2f);
                case Emplacement.CarteMere: return new Vector3(CentreCarteX, 2.8f, 0.5f);
                case Emplacement.Processeur: return PositionSocket + new Vector3(0, 0, -0.35f);
                // Au-dessus du socket : l'etiquette ne cache ni le processeur ni la pate qu'on vient d'y deposer.
                case Emplacement.Refroidissement: return PositionSocket + new Vector3(0, 0.62f, -0.5f);
                case Emplacement.Memoire: return SurCarte(0.73f, -0.95f, 0.45f);
                case Emplacement.Stockage: return SurCarte(-0.25f, -1.55f, 0.6f);
                case Emplacement.CarteGraphique: return new Vector3(-0.6f, 2.0f, -0.1f);
                case Emplacement.StockageSecondaire: return new Vector3(1.3f, 0.75f, -0.3f);
                case Emplacement.Ventilation: return new Vector3(0.6f, Sol + h - 0.45f, -0.5f);
                case Emplacement.Reseau: return SurCarte(-0.6f, -2.6f, 0.45f);
                case Emplacement.Ecran: return Decor.CentreEcran + new Vector3(0, 1.5f, 0);
                case Emplacement.CarteGraphique2: return new Vector3(-0.6f, 2.0f - EcartSecondeCarte, -0.1f);
            }
            return Vector3.zero;
        }

        // References temps reel aux lumieres interieures et a la vitre du boitier (pilotees par StudioEsthetique et VisionThermique).
        public static Light LumiereInterieureHaute { get; private set; }
        public static Light LumiereInterieureBasse { get; private set; }
        public static GameObject VitreCourante { get; private set; }

        // « vignette » : le modele sert a une photo de catalogue ; il ne touche ni a l'ecran de l'atelier ni a l'eclairage du boitier.
        public static GameObject Construire(Piece p, Configuration c, Transform parent, bool vignette = false)
        {
            string cle = p.CleModele(c);
            var modele = Resources.Load<GameObject>("Modeles/" + cle);
            if (modele == null)
            {
                Debug.LogError($"[PC Architecte] Modele 3D introuvable : Resources/Modeles/{cle}. Relancer Outils/generer_modeles.py.");
                return Formes.Groupe(parent, p.nom, Vector3.zero);
            }

            var racine = Object.Instantiate(modele, parent);
            racine.name = p.nom;
            racine.transform.localPosition = Vector3.zero;
            foreach (var rendu in racine.GetComponentsInChildren<MeshRenderer>())
            {
                var materiaux = rendu.sharedMaterials;
                for (int i = 0; i < materiaux.Length; i++)
                {
                    string role = materiaux[i] != null ? materiaux[i].name : "";
                    materiaux[i] = Matiere(role, p, vignette);
                    if (role == "Dalle" && !vignette) Decor.DeclarerDalle(rendu, i, CentreDalle(p.pouces), TailleDalle(p.pouces));
                }
                rendu.sharedMaterials = materiaux;
                // Collision au plus pres du maillage : on peut cliquer une piece a travers l'ouverture du boitier.
                rendu.gameObject.AddComponent<MeshCollider>().sharedMesh = rendu.GetComponent<MeshFilter>().sharedMesh;
                // Les pales des ventilateurs sont des objets a part, que l'on fait tourner quand le PC est allume.
                if (rendu.name.StartsWith("Rotor_")) rendu.gameObject.AddComponent<Rotor>().axe = rendu.name[6];
            }

            if (p.emplacement == Emplacement.Boitier && !vignette) EclairerInterieur(racine.transform, p.hauteur);
            return racine;
        }

        // Vitre laterale du boitier : posee quand le montage est termine. On ne clique pas dessus.
        public static GameObject ConstruireVitre(Piece boitier, Transform parent)
        {
            string cleVitre = CleVitre(boitier);
            var modele = Resources.Load<GameObject>("Modeles/" + cleVitre)
                ?? Resources.Load<GameObject>("Modeles/vitre-" + Mathf.RoundToInt(boitier.hauteur * 10f));
            if (modele == null) return null;
            var vitre = Object.Instantiate(modele, parent);
            vitre.name = "Vitre laterale";
            vitre.transform.localPosition = Vector3.zero;
            foreach (var rendu in vitre.GetComponentsInChildren<MeshRenderer>())
            {
                var materiaux = rendu.sharedMaterials;
                for (int i = 0; i < materiaux.Length; i++)
                    materiaux[i] = Matiere(materiaux[i] != null ? materiaux[i].name : "", boitier, false);
                rendu.sharedMaterials = materiaux;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            VitreCourante = vitre;
            StudioEsthetique.AppliquerEtatVitreActuel(vitre);
            VisionThermique.AppliquerVisibiliteVitre(vitre);
            return vitre;
        }

        static string CleVitre(Piece boitier)
        {
            if (boitier == null) return "vitre-47";
            string cle = boitier.CleModele(null);
            if (cle == "boitier-panoramique-52") return "vitre-panoramique-52";
            if (cle == "boitier-panoramique") return "vitre-panoramique";
            if (cle == "boitier-compact") return "vitre-compact";
            return "vitre-" + Mathf.RoundToInt(boitier.hauteur * 10f);
        }

        static bool EstBlanc(Piece p)
        {
            if (p == null) return false;
            if (p.EstBlanc) return true;
            if (!string.IsNullOrEmpty(p.id) && (p.id.Contains("-blanc")
                || p.id == "boitier-grand-vitre" || p.id == "boitier-station-pro" || p.id == "boitier-silence-pro")) return true;
            return false;
        }

        static ZoneRgb ZonePour(Piece p)
        {
            switch (p.emplacement)
            {
                case Emplacement.Refroidissement: return ZoneRgb.Refroidissement;
                case Emplacement.Memoire: return ZoneRgb.Memoire;
                case Emplacement.CarteGraphique:
                case Emplacement.CarteGraphique2: return ZoneRgb.Gpu;
                case Emplacement.CarteMere: return ZoneRgb.CarteMere;
                default: return ZoneRgb.Boitier;
            }
        }

        // Traduit le role d'un materiau du modele en couleur de la palette.
        static Material Matiere(string role, Piece p, bool vignette = false)
        {
            bool blanc = EstBlanc(p);
            Color coqueBlanche = Color.Lerp(Palette.Papier, Color.white, 0.42f);
            Color interieurBlanc = Color.Lerp(Palette.Papier, Palette.Aluminium, 0.32f);
            switch (role)
            {
                case "Coque": return Formes.Mat(blanc ? coqueBlanche : Palette.Graphite, blanc ? 0.52f : 0.47f, blanc ? 0.22f : 0.48f, "grain_n", 6f, 0.32f);
                case "Interieur": return Formes.Mat(blanc ? interieurBlanc : Palette.Panneau, 0.32f, 0.2f, "grain_n", 6f, 0.28f);
                case "Sombre": return Formes.Mat(blanc && p.emplacement != Emplacement.Boitier ? coqueBlanche : Palette.Graphite, 0.46f, blanc && p.emplacement != Emplacement.Boitier ? 0.18f : 0.3f, "grain_n", 8f, 0.38f);
                case "Noir": return Formes.Mat(Palette.Ombre, 0.32f, 0f, "grain_n", 8f, 0.4f);
                case "Tresse": return Formes.Mat(blanc ? interieurBlanc : Palette.Ombre, 0.32f, 0f, "tresse_n", 3f, 1.1f);
                case "Pale": return Formes.Mat(blanc ? Color.Lerp(Palette.Papier, Color.white, 0.55f) : Palette.Panneau, 0.58f, 0.1f);
                case "Metal": return Formes.Mat(Palette.Aluminium, 0.65f, 0.95f, "metal_brosse_n", 2f, 0.48f);
                case "Bois": return Formes.Mat(Palette.Bois, 0.36f, 0f, "bois_n", 0.6f, 0.7f, "bois_a");
                case "Or": return Formes.Mat(Palette.Or, 0.78f, 1f);
                case "Circuit": return Formes.Mat(blanc && p.emplacement == Emplacement.CarteMere ? interieurBlanc : Color.Lerp(Palette.CarteMere, Color.white, 0.14f), 0.52f, 0.12f, "circuit_n", 1.2f, 0.8f, "circuit_a");
                case "Teinte": return Formes.Mat(p.teinte, 0.72f, 0.95f, "metal_brosse_n", 3f, 0.35f);
                case "Dalle": return Formes.Mat(Palette.Ombre, 0.88f);
                case "Etiquette": return Formes.Mat(Palette.Papier, 0.25f);
                case "Verre": return Formes.Verre();
                case "Lueur":
                    if (!vignette && (p.emplacement == Emplacement.Memoire || p.emplacement == Emplacement.CarteGraphique || p.emplacement == Emplacement.CarteGraphique2 || p.emplacement == Emplacement.Refroidissement))
                        return Formes.MateriauRgb(ZonePour(p), p.teinte, 2.6f);
                    return Formes.Lumineux(p.teinte, 2.2f);
                case "LueurAccent":
                    if (!vignette) return Formes.MateriauRgb(ZonePour(p), Formes.CouleurEclairage, 3.8f);
                    return Formes.Lumineux(Formes.CouleurEclairage, 4.2f);
                case "LueurOr": return Formes.Lumineux(Palette.Or, 1.3f);
            }
            Debug.LogWarning($"[PC Architecte] Role de materiau inconnu dans un modele : « {role} ».");
            return Formes.Mat(Palette.Graphite);
        }

        // Eclairage interieur bi-zone : ruban LED haut + rebond bas a l'interieur du boitier (derriere la vitre, sans reflet eblouissant).
        static void EclairerInterieur(Transform boitier, float hauteur)
        {
            var haut = new GameObject("Eclairage interieur").AddComponent<Light>();
            haut.transform.SetParent(boitier, false);
            haut.transform.localPosition = new Vector3(0.85f, Sol + hauteur * 0.68f, -0.52f);
            haut.type = LightType.Point;
            haut.color = Color.Lerp(Formes.CouleurEclairage, Palette.BlancMateriau, 0.45f);
            haut.intensity = 8.2f;
            haut.range = 7.4f;
            haut.shadows = LightShadows.None;
            LumiereInterieureHaute = haut;

            // Lumiere de rebond douce placee a l'interieur de la chambre basse (z = -0.32, derriere la vitre a -1.03)
            // pour eclairer l'alimentation, les cables et le bas du GPU sans creer de point blanc speculaire sur le verre.
            var bas = new GameObject(@"Eclairage bas boitier").AddComponent<Light>();
            bas.transform.SetParent(boitier, false);
            bas.transform.localPosition = new Vector3(-0.35f, Sol + 1.05f, -0.32f);
            bas.type = LightType.Point;
            bas.color = Color.Lerp(Palette.LumiereCle, Color.white, 0.45f);
            bas.intensity = 4.5f;
            bas.range = 5.8f;
            bas.shadows = LightShadows.None;
            LumiereInterieureBasse = bas;
        }
    }
}
