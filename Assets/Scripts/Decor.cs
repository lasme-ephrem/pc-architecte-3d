using UnityEngine;

namespace PCArchitecte
{
    // L'atelier autour du PC : etabli, mur, panneau a outils, lampe.
    public static class Decor
    {
        // Centre de la dalle de l'ecran en place : la que finissent les flux d'image.
        public static Vector3 CentreEcran { get; private set; } = new Vector3(-4.5f, 1.65f, 2.6f);
        static Renderer dalle;
        static int indiceDalle;
        static bool allume;

        // Appele quand un modele d'ecran est pose : on retient ou se trouve sa dalle.
        public static void DeclarerDalle(Renderer rendu, int indiceMateriau, Vector3 centre)
        {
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
            materiaux[indiceDalle] = etat ? Formes.Lumineux(Palette.Valide, 1.1f) : Formes.Mat(Palette.Ombre, 0.7f);
            dalle.sharedMaterials = materiaux;
        }

        public static void Construire(Transform parent)
        {
            var t = Formes.Groupe(parent, "Decor", Vector3.zero).transform;
            var etabli = Formes.Mat(Palette.Etabli, 0.25f);
            var bord = Formes.Mat(Palette.Panneau, 0.3f);
            var mur = Formes.Mat(Palette.Murs, 0.1f);
            var metal = Formes.Mat(Palette.Aluminium, 0.6f, 0.8f);
            var or = Formes.Mat(Palette.Or, 0.6f, 0.8f);
            var sombre = Formes.Mat(Palette.Graphite, 0.4f, 0.3f);

            Formes.Bloc(t, "Etabli", new Vector3(0, -0.2f, 0.6f), new Vector3(18f, 0.4f, 8.4f), etabli);
            Formes.Bloc(t, "Bord etabli", new Vector3(0, -0.2f, -3.65f), new Vector3(18.1f, 0.44f, 0.12f), bord);
            Formes.Bloc(t, "Tapis antistatique", new Vector3(0, 0.012f, -0.2f), new Vector3(7.4f, 0.03f, 4.2f), Formes.Mat(Palette.Tapis, 0.15f));
            Formes.Bloc(t, "Lisere tapis", new Vector3(0, 0.03f, -2.25f), new Vector3(7.4f, 0.02f, 0.05f), Formes.Lumineux(Palette.Accent, 1.2f));

            Formes.Bloc(t, "Mur", new Vector3(0, 5f, 4.9f), new Vector3(30f, 14f, 0.3f), mur);
            Formes.Bloc(t, "Plinthe etabli", new Vector3(0, 0.3f, 4.7f), new Vector3(18f, 0.6f, 0.12f), bord);

            // Panneau a outils
            Formes.Bloc(t, "Panneau outils", new Vector3(-4.6f, 4.6f, 4.72f), new Vector3(4.6f, 3f, 0.08f), bord);
            Formes.Cylindre(t, "Manche tournevis", new Vector3(-5.8f, 5.2f, 4.62f), 0.22f, 0.8f, 1, or);
            Formes.Cylindre(t, "Tige tournevis", new Vector3(-5.8f, 4.3f, 4.62f), 0.07f, 1.0f, 1, metal);
            Formes.Cylindre(t, "Manche tournevis fin", new Vector3(-5.2f, 5.3f, 4.62f), 0.16f, 0.6f, 1, Formes.Mat(Palette.Accent, 0.4f));
            Formes.Cylindre(t, "Tige tournevis fin", new Vector3(-5.2f, 4.6f, 4.62f), 0.05f, 0.8f, 1, metal);
            Formes.Bloc(t, "Pince", new Vector3(-4.2f, 4.9f, 4.62f), new Vector3(0.18f, 1.3f, 0.08f), metal, new Vector3(0, 0, 8));
            Formes.Bloc(t, "Pince 2", new Vector3(-4.0f, 4.9f, 4.62f), new Vector3(0.18f, 1.3f, 0.08f), sombre, new Vector3(0, 0, -8));
            Formes.Bloc(t, "Bracelet antistatique", new Vector3(-3.1f, 5.1f, 4.62f), new Vector3(0.7f, 0.16f, 0.06f), Formes.Mat(Palette.Tapis, 0.3f));

            // Etagere et cartons de pieces
            Formes.Bloc(t, "Etagere", new Vector3(4.8f, 5.3f, 4.45f), new Vector3(5f, 0.12f, 0.8f), bord);
            Formes.Bloc(t, "Carton carte graphique", new Vector3(3.6f, 5.75f, 4.45f), new Vector3(1.6f, 0.8f, 0.6f), sombre);
            Formes.Bloc(t, "Bande carton", new Vector3(3.6f, 5.75f, 4.14f), new Vector3(1.6f, 0.12f, 0.02f), Formes.Lumineux(Palette.Valide, 0.8f));
            Formes.Bloc(t, "Carton processeur", new Vector3(5.1f, 5.6f, 4.45f), new Vector3(0.6f, 0.5f, 0.5f), Formes.Mat(Palette.CarteMere, 0.3f));
            Formes.Bloc(t, "Carton memoire", new Vector3(6.1f, 5.65f, 4.45f), new Vector3(0.9f, 0.6f, 0.3f), or);

            // Sur l'etabli
            Formes.Bloc(t, "Bac a vis", new Vector3(-5.6f, 0.09f, -1.6f), new Vector3(1.1f, 0.18f, 0.7f), sombre);
            for (int i = 0; i < 5; i++)
                Formes.Sphere(t, "Vis", new Vector3(-5.9f + i * 0.15f, 0.2f, -1.6f + (i % 2) * 0.12f), 0.09f, or);
            Formes.Cylindre(t, "Tournevis", new Vector3(5.2f, 0.1f, -2.2f), 0.2f, 0.9f, 0, or).transform.localEulerAngles = new Vector3(0, 25, 90);
            Formes.Cylindre(t, "Tige", new Vector3(6.05f, 0.1f, -2.6f), 0.06f, 1.0f, 0, metal).transform.localEulerAngles = new Vector3(0, 25, 90);

            // Lampe d'etabli : la source de lumiere chaude de la scene.
            var pied = new Vector3(6.2f, 0.06f, 2.2f);
            var coude = new Vector3(6.4f, 3.4f, 2.4f);
            var tete = new Vector3(4.6f, 5.6f, 1.2f);
            Formes.Cylindre(t, "Pied lampe", pied, 1.3f, 0.12f, 1, sombre);
            Formes.Tube(t, "Bras bas", pied, coude, 0.14f, metal);
            Formes.Tube(t, "Bras haut", coude, tete, 0.14f, metal);
            Formes.Sphere(t, "Articulation", coude, 0.3f, sombre);
            var abatJour = Formes.Cylindre(t, "Abat-jour", tete, 1.1f, 0.5f, 1, sombre);
            var vers = new Vector3(0, 2.2f, 0) - tete;
            abatJour.transform.localRotation = Quaternion.FromToRotation(Vector3.down, vers.normalized);
            Formes.Sphere(t, "Ampoule", tete + vers.normalized * 0.22f, 0.6f, Formes.Lumineux(Palette.LumiereCle, 4f));

            var lampe = new GameObject("Lumiere lampe").AddComponent<Light>();
            lampe.transform.SetParent(t, false);
            lampe.transform.position = tete + vers.normalized * 0.3f;
            lampe.transform.rotation = Quaternion.LookRotation(vers);
            lampe.type = LightType.Spot;
            lampe.color = Palette.LumiereCle;
            lampe.intensity = 55f;
            lampe.range = 16f;
            lampe.spotAngle = 70f;
            lampe.innerSpotAngle = 40f;
            lampe.shadows = LightShadows.Soft;
        }
    }
}
