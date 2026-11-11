using UnityEngine;

namespace PCArchitecte
{
    // L'atelier autour du PC : etabli, mur, panneau a outils, lampe.
    // Sa forme vient du modele "decor" (Outils/generer_modeles.py) ; ici on lui donne ses couleurs et sa lumiere.
    public static class Decor
    {
        // Centre de la dalle de l'ecran en place : la que finissent les flux d'image.
        public static Vector3 CentreEcran { get; private set; } = new Vector3(-4.5f, 1.65f, 2.6f);
        static Renderer dalle;
        static int indiceDalle;
        static bool allume;
        static Vector2 tailleDalle = new Vector2(3.2f, 1.8f);

        // Appele quand un modele d'ecran est pose : on retient ou se trouve sa dalle.
        public static void DeclarerDalle(Renderer rendu, int indiceMateriau, Vector3 centre, Vector2 taille)
        {
            tailleDalle = taille;
            dalle = rendu;
            indiceDalle = indiceMateriau;
            CentreEcran = centre;
            AllumerEcran(allume);
        }

        public static void AllumerEcran(bool etat)
        {
            allume = etat;
            if (dalle == null) return;
            var materiaux = dalle.sharedMaterials;
            if (indiceDalle >= materiaux.Length) return;
            materiaux[indiceDalle] = etat ? Formes.Image("ecran_a", CentreEcran, tailleDalle, 1.25f) : Formes.Mat(Palette.Ombre, 0.88f);
            dalle.sharedMaterials = materiaux;
        }

        public static void Construire(Transform parent)
        {
            allume = false;
            var modele = Resources.Load<GameObject>("Modeles/decor");
            if (modele == null)
            {
                Debug.LogError("[PC Architecte] Modele du decor introuvable : Resources/Modeles/decor. Relancer Outils/generer_modeles.py.");
                return;
            }
            var decor = Object.Instantiate(modele, parent);
            decor.name = "Decor";
            decor.transform.localPosition = Vector3.zero;
            foreach (var rendu in decor.GetComponentsInChildren<MeshRenderer>())
            {
                var materiaux = rendu.sharedMaterials;
                for (int i = 0; i < materiaux.Length; i++)
                    materiaux[i] = Matiere(materiaux[i] != null ? materiaux[i].name : "");
                rendu.sharedMaterials = materiaux;
            }

            // Lampe d'etabli : la source de lumiere chaude de la scene (memes cotes que le modele).
            var tete = new Vector3(4.6f, 5.6f, 1.2f);
            var vers = (new Vector3(0, 2.2f, 0) - tete).normalized;
            var lampe = new GameObject("Lumiere lampe").AddComponent<Light>();
            lampe.transform.SetParent(decor.transform, false);
            lampe.transform.position = tete + vers * 0.5f;
            lampe.transform.rotation = Quaternion.LookRotation(vers);
            lampe.type = LightType.Spot;
            lampe.color = Palette.LumiereCle;
            lampe.intensity = 55f;
            lampe.range = 16f;
            lampe.spotAngle = 70f;
            lampe.innerSpotAngle = 40f;
            lampe.shadows = LightShadows.Soft;
        }

        static Material Matiere(string role)
        {
            switch (role)
            {
                case "Etabli": return Formes.Mat(Palette.Bois, 0.38f, 0f, "bois_n", 0.25f, 0.8f, "bois_a");
                case "Bord": return Formes.Mat(Palette.BoisSombre, 0.3f, 0f, "bois_n", 0.5f, 0.6f, "bois_a");
                case "Panneau": return Formes.Mat(Palette.Panneau, 0.3f, 0f, "grain_n", 6f, 0.4f);
                case "Mur": return Formes.Mat(Color.Lerp(Palette.Murs, Palette.Panneau, 0.45f), 0.12f, 0f, "mur_n", 0.35f, 0.8f);
                case "Perfo": return Formes.Mat(Color.Lerp(Palette.Papier, Palette.Panneau, 0.4f), 0.2f, 0f, "grain_n", 6f, 0.3f);
                case "Rouge": return Formes.Mat(Palette.Erreur, 0.4f, 0f, "grain_n", 8f, 0.3f);
                case "MurTrait": return Formes.Mat(Palette.Ombre, 0.1f);
                case "Tapis": return Formes.Mat(Palette.Tapis, 0.2f, 0f, "grain_n", 5f, 0.6f);
                case "TapisTrait": return Formes.Mat(Color.Lerp(Palette.Tapis, Palette.Texte, 0.18f), 0.15f);
                case "Sombre": return Formes.Mat(Palette.Graphite, 0.4f, 0.3f, "grain_n", 8f, 0.4f);
                case "Noir": return Formes.Mat(Palette.Ombre, 0.3f, 0f, "grain_n", 8f, 0.4f);
                case "Pale": return Formes.Mat(Palette.Panneau, 0.5f, 0.1f);
                case "Metal": return Formes.Mat(Palette.Aluminium, 0.62f, 0.95f, "metal_brosse_n", 2f, 0.5f);
                case "Or": return Formes.Mat(Palette.Or, 0.6f, 0.8f);
                case "Accent": return Formes.Mat(Palette.Accent, 0.45f, 0f, "grain_n", 8f, 0.3f);
                case "Clair": return Formes.Mat(Palette.Texte, 0.4f);
                case "Circuit": return Formes.Mat(Palette.CarteMere, 0.3f);
                case "Carton": return Formes.Mat(Palette.Carton, 0.12f, 0f, "grain_n", 3f, 0.5f);
                case "Etiquette": return Formes.Mat(Palette.Papier, 0.25f);
                case "LueurAccent": return Formes.Lumineux(Palette.Accent, 1.2f);
                case "LueurVert": return Formes.Lumineux(Palette.Valide, 0.8f);
                case "LueurLampe": return Formes.Lumineux(Palette.LumiereCle, 4f);
            }
            Debug.LogWarning($"[PC Architecte] Role de materiau inconnu dans le decor : « {role} ».");
            return Formes.Mat(Palette.Graphite);
        }
    }
}
