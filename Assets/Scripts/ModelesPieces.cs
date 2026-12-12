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
                    materiaux[i] = Matiere(role, p);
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
            var modele = Resources.Load<GameObject>("Modeles/vitre-" + Mathf.RoundToInt(boitier.hauteur * 10f));
            if (modele == null) return null;
            var vitre = Object.Instantiate(modele, parent);
            vitre.name = "Vitre laterale";
            vitre.transform.localPosition = Vector3.zero;
            foreach (var rendu in vitre.GetComponentsInChildren<MeshRenderer>())
            {
                var materiaux = rendu.sharedMaterials;
                for (int i = 0; i < materiaux.Length; i++)
                    materiaux[i] = Matiere(materiaux[i] != null ? materiaux[i].name : "", boitier);
                rendu.sharedMaterials = materiaux;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return vitre;
        }

        // Traduit le role d'un materiau du modele en couleur de la palette.
        static Material Matiere(string role, Piece p)
        {
            switch (role)
            {
                case "Coque": return Formes.Mat(p.id.EndsWith("-blanc") || p.id == "boitier-grand-vitre" ? Palette.Papier : Palette.Graphite, 0.47f, 0.48f, "grain_n", 6f, 0.35f);
                case "Interieur": return Formes.Mat(Palette.Panneau, 0.3f, 0.2f, "grain_n", 6f, 0.3f);
                case "Sombre": return Formes.Mat(Palette.Graphite, 0.45f, 0.3f, "grain_n", 8f, 0.4f);
                case "Noir": return Formes.Mat(Palette.Ombre, 0.3f, 0f, "grain_n", 8f, 0.4f);
                case "Tresse": return Formes.Mat(Palette.Ombre, 0.32f, 0f, "tresse_n", 3f, 1.1f);
                case "Pale": return Formes.Mat(Palette.Panneau, 0.55f, 0.1f);
                case "Metal": return Formes.Mat(Palette.Aluminium, 0.62f, 0.95f, "metal_brosse_n", 2f, 0.5f);
                case "Or": return Formes.Mat(Palette.Or, 0.78f, 1f);
                case "Circuit": return Formes.Mat(Color.Lerp(Palette.CarteMere, Color.white, 0.12f), 0.5f, 0.1f, "circuit_n", 1.2f, 0.8f, "circuit_a");
                case "Teinte": return Formes.Mat(p.teinte, 0.72f, 0.95f, "metal_brosse_n", 3f, 0.35f);
                case "Dalle": return Formes.Mat(Palette.Ombre, 0.88f);
                case "Etiquette": return Formes.Mat(Palette.Papier, 0.25f);
                case "Verre": return Formes.Verre();
                case "Lueur": return Formes.Lumineux(p.teinte, 2.2f);
                case "LueurAccent": return Formes.Lumineux(Formes.CouleurEclairage, 4.2f);
                case "LueurOr": return Formes.Lumineux(Palette.Or, 1.2f);
            }
            Debug.LogWarning($"[PC Architecte] Role de materiau inconnu dans un modele : « {role} ».");
            return Formes.Mat(Palette.Graphite);
        }

        // On doit voir les pieces dans le boitier, comme avec un ruban de LED.
        static void EclairerInterieur(Transform boitier, float hauteur)
        {
            var led = new GameObject("Eclairage interieur").AddComponent<Light>();
            led.transform.SetParent(boitier, false);
            led.transform.localPosition = new Vector3(0.9f, Sol + hauteur * 0.62f, -0.7f);
            led.type = LightType.Point;
            led.color = Color.Lerp(Formes.CouleurEclairage, Palette.Texte, 0.38f);
            led.intensity = 12f;
            led.range = 7f;
            led.shadows = LightShadows.None;
        }
    }
}
