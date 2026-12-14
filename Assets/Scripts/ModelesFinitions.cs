using UnityEngine;

namespace PCArchitecte
{
    // Ce que l'on voit des gestes de montage : cables, vis, pate, levier.
    // Memes reperes que ModelesPieces (1 unite = 10 cm, carte mere sur la paroi +Z).
    public static class ModelesFinitions
    {
        const float FaceCarte = 0.90f;

        // La pate thermique : une noisette sur le processeur nu, un disque fin une fois le refroidisseur pose.
        public static readonly Vector3 PateNoisette = new Vector3(0.2f, 0.2f, 0.08f);
        public static readonly Vector3 PateEtalee = new Vector3(0.43f, 0.43f, 0.02f);

        static Vector3 SurCarte(float dx, float dy, float z) => new Vector3(-0.85f + dx, 4.1f + dy, z);

        // Libelle court et explicite pour l'etiquette verte 2D au-dessus du PC (jamais ambigu entre 6 cables).
        public static string LibelleCourt(Finition f)
        {
            switch (f)
            {
                case Finition.LevierSocket: return Tr.T("Levier socket");
                case Finition.PateThermique: return Tr.T("Pâte thermique");
                case Finition.ClipsMemoire: return Tr.T("Clips RAM");
                case Finition.VisStockage: return Tr.T("Vis SSD");
                case Finition.VisCarteGraphique: return Tr.T("Vis GPU");
                case Finition.Cable24Broches: return Tr.T("Câble 24 br.");
                case Finition.CableProcesseur: return Tr.T("Câble CPU");
                case Finition.CableCarteGraphique: return Tr.T("Câble GPU");
                case Finition.CableCarteGraphique2: return Tr.T("Câble GPU 2");
                case Finition.CableVentilateurs: return Tr.T("Câble ventilos");
                case Finition.CableDisque: return Tr.T("Câble disque");
                case Finition.CableEcran: return Tr.T("Câble écran");
                case Finition.RangerCables: return Tr.T("Ranger câbles");
            }
            return Finitions.Nom(f);
        }

        // Ou cliquer pour faire le geste (centre exactement sur la forme 3D correspondante).
        public static Vector3 PositionRepere(Finition f, Configuration c)
        {
            var s = ModelesPieces.PositionSocket;
            switch (f)
            {
                case Finition.LevierSocket: return s + new Vector3(0.42f, 0.04f, -0.22f);
                case Finition.PateThermique: return s + new Vector3(0f, 0.04f, -0.20f);
                case Finition.ClipsMemoire: return SurCarte(0.73f, -0.20f, 0.48f);
                case Finition.VisStockage: return SurCarte(0.12f, -1.55f, 0.68f);
                case Finition.VisCarteGraphique: return new Vector3(-2.16f, 2.42f, 0.22f);
                case Finition.Cable24Broches: return new Vector3(0.62f, 3.05f, 0.68f);
                case Finition.CableProcesseur: return new Vector3(-1.60f, 4.18f, 0.65f);
                case Finition.CableCarteGraphique: return new Vector3(PriseCarteGraphique(c), 2.22f, -0.62f);
                case Finition.CableVentilateurs: return new Vector3(1.55f, 1.32f, 0.68f);
                case Finition.CableDisque: return new Vector3(0.65f, 1.35f, 0.68f);
                case Finition.CableEcran: return new Vector3(-2.68f, 2.08f, 0.48f);
                case Finition.RangerCables: return new Vector3(0.68f, 2.35f, 1.15f);
                case Finition.CableCarteGraphique2: return new Vector3(PriseCarteGraphique(c, Emplacement.CarteGraphique2), 2.22f - ModelesPieces.EcartSecondeCarte, -0.62f);
            }
            return Vector3.zero;
        }

        static float PriseCarteGraphique(Configuration c, Emplacement e = Emplacement.CarteGraphique)
        {
            var gpu = c.Obtenir(e);
            if (gpu != null && gpu.modele == "gpu-flagship") return -2.15f + 3.42f * 0.78f;
            float longueur = gpu != null ? gpu.LongueurVisuelle / 100f : 3f;
            return -2.15f + longueur * 0.8f;
        }

        public static void Construire(Finition f, Configuration c, Transform parent)
        {
            var t = Formes.Groupe(parent, Finitions.Nom(f), Vector3.zero).transform;
            var noir = Formes.Mat(Palette.Ombre, 0.35f);
            var metal = Formes.Mat(Palette.Aluminium, 0.6f, 0.85f);
            var or = Formes.Mat(Palette.Or, 0.7f, 0.9f);
            var s = ModelesPieces.PositionSocket;
            // Cables ranges : ils passent derriere le plateau et ressortent par un passe-cable pres de leur prise.
            sortie = null;
            if (c.Faite(Finition.RangerCables))
                switch (f)
                {
                    case Finition.Cable24Broches: sortie = new Vector2(0.68f, 3.1f); break;
                    case Finition.CableProcesseur: sortie = new Vector2(-1.6f, 4.45f); break;
                    case Finition.CableVentilateurs: sortie = new Vector2(0.68f, 1.25f); break;
                    case Finition.CableDisque: sortie = new Vector2(0.68f, 1.98f); break;
                }

            switch (f)
            {
                case Finition.LevierSocket:
                    Formes.Bloc(t, "Levier", s + new Vector3(0.4f, -0.02f, -0.07f), new Vector3(0.03f, 0.66f, 0.03f), metal);
                    Formes.Bloc(t, "Crochet", s + new Vector3(0.36f, -0.36f, -0.07f), new Vector3(0.1f, 0.03f, 0.03f), metal);
                    break;

                case Finition.PateThermique:
                    // Une noisette grise posee au centre du capot ; sous le refroidisseur, elle est ecrasee en disque fin.
                    var pate = Formes.Sphere(t, "Pate thermique", s + new Vector3(0, 0, -0.135f), 1f, Formes.Mat(Color.Lerp(Palette.Aluminium, Palette.Graphite, 0.25f), 0.55f, 0.1f));
                    pate.transform.localScale = c.Obtenir(Emplacement.Refroidissement) != null ? PateEtalee : PateNoisette;
                    break;

                case Finition.ClipsMemoire:
                    foreach (float dx in new[] { 0.55f, 0.67f, 0.79f, 0.91f })
                        foreach (float dy in new[] { -0.21f, -1.69f })
                            Formes.Bloc(t, "Clip ferme", SurCarte(dx, dy, FaceCarte - 0.07f), new Vector3(0.085f, 0.075f, 0.13f), Formes.Mat(Palette.Valide, 0.4f));
                    break;

                case Finition.VisStockage:
                    Formes.Cylindre(t, "Vis", SurCarte(0.12f, -1.55f, FaceCarte - 0.085f), 0.07f, 0.03f, 2, or);
                    break;

                case Finition.VisCarteGraphique:
                    foreach (float z in new[] { 0.55f, -0.1f })
                        Formes.Cylindre(t, "Vis", new Vector3(-2.2f, 2.39f, z), 0.08f, 0.04f, 1, or);
                    break;

                case Finition.Cable24Broches:
                    Cable(t, noir, or, 0.1f,
                        new Vector3(-0.69f, 0.5f, 0.6f), new Vector3(0.78f, 0.55f, 0.9f), new Vector3(0.78f, 3.1f, 0.9f), new Vector3(0.36f, 3.1f, 0.8f));
                    break;

                case Finition.CableProcesseur:
                    Cable(t, noir, or, 0.07f,
                        new Vector3(-1.45f, 0.98f, 0.8f), new Vector3(-2.19f, 1.15f, 0.9f), new Vector3(-2.19f, 4.22f, 0.9f), new Vector3(-1.6f, 4.22f, 0.86f), new Vector3(-1.6f, 4.05f, 0.8f));
                    break;

                case Finition.CableCarteGraphique:
                    float x = PriseCarteGraphique(c);
                    Cable(t, noir, or, 0.09f,
                        new Vector3(-0.69f, 0.7f, -0.25f), new Vector3(x, 0.95f, -0.62f), new Vector3(x, 2.2f, -0.62f), new Vector3(x, 2.2f, -0.46f));
                    break;

                case Finition.CableCarteGraphique2:
                    float x2 = PriseCarteGraphique(c, Emplacement.CarteGraphique2), y2 = 2.2f - ModelesPieces.EcartSecondeCarte;
                    Cable(t, noir, or, 0.09f,
                        new Vector3(-0.69f, 0.62f, -0.4f), new Vector3(x2 + 0.25f, 0.8f, -0.72f), new Vector3(x2, y2 - 0.35f, -0.72f), new Vector3(x2, y2, -0.46f));
                    break;

                case Finition.CableDisque:
                    Cable(t, noir, or, 0.045f,
                        new Vector3(0.75f, 0.3f, 0.45f), new Vector3(0.6f, 0.9f, 0.93f), new Vector3(0.6f, 1.95f, 0.93f), new Vector3(0.36f, 1.98f, 0.82f));
                    break;

                case Finition.CableEcran:
                    var e = Decor.CentreEcran;
                    Cable(t, noir, or, 0.06f,
                        new Vector3(-2.22f, 2.08f, 0.25f), new Vector3(-2.75f, 1.9f, 0.5f), new Vector3(-2.85f, 0.25f, 2.5f), new Vector3(e.x, 0.3f, 2.85f), new Vector3(e.x, e.y - 0.3f, 2.72f));
                    break;

                case Finition.CableVentilateurs:
                    Cable(t, noir, or, 0.04f,
                        new Vector3(2.0f, 1.0f, 0.55f), new Vector3(0.95f, 1.0f, 0.94f), new Vector3(0.45f, 1.25f, 0.9f), new Vector3(0.3f, 1.25f, 0.84f));
                    break;

                case Finition.RangerCables:
                {
                    // Sangles velcro et goulottes de cable management derriere le plateau (visibles en vue F5 + passe-cables a l'avant).
                    var sangle = Formes.Mat(Color.Lerp(Palette.Graphite, Palette.Accent, 0.35f), 0.45f);
                    var goulotte = Formes.Mat(Palette.Graphite, 0.38f, 0.25f);
                    Formes.Bloc(t, "Goulotte principale", new Vector3(0.68f, 2.15f, DerrierePlateau + 0.01f), new Vector3(0.24f, 2.45f, 0.09f), goulotte);
                    Formes.Bloc(t, "Goulotte CPU", new Vector3(-1.60f, 2.75f, DerrierePlateau + 0.01f), new Vector3(0.18f, 2.95f, 0.08f), goulotte);
                    Formes.Bloc(t, "Goulotte basse", new Vector3(-0.46f, 0.68f, DerrierePlateau + 0.01f), new Vector3(2.35f, 0.20f, 0.09f), goulotte);
                    foreach (float y in new[] { 1.45f, 2.35f, 3.15f })
                    {
                        Formes.Bloc(t, "Sangle arriere", new Vector3(0.68f, y, DerrierePlateau + 0.055f), new Vector3(0.34f, 0.14f, 0.05f), sangle);
                        Formes.Bloc(t, "Passe-cable avant", new Vector3(0.68f, y, 0.93f), new Vector3(0.22f, 0.42f, 0.05f), sangle);
                    }
                    foreach (float y in new[] { 2.05f, 3.55f })
                        Formes.Bloc(t, "Sangle CPU", new Vector3(-1.60f, y, DerrierePlateau + 0.055f), new Vector3(0.28f, 0.14f, 0.05f), sangle);
                    break;
                }
            }
        }

        // Cable a gaine tressee, en courbes douces, avec une prise noire a contacts dores a l'arrivee.
        static Vector2? sortie;
        const float DerrierePlateau = 1.12f;

        static void Cable(Transform t, Material gaine, Material prise, float diametre, params Vector3[] points)
        {
            if (sortie.HasValue)
            {
                Vector3 depart = points[0], arrivee = points[points.Length - 1];
                var s = sortie.Value;
                points = new[] { depart, new Vector3(depart.x, depart.y, DerrierePlateau), new Vector3(s.x, s.y, DerrierePlateau), new Vector3(s.x, s.y, 0.88f), arrivee };
            }
            Formes.Cable(t, "Cable", points, diametre, Formes.Mat(Palette.Ombre, 0.35f, 0f, "tresse_n", 1f, 1.2f));
            Vector3 fin = points[points.Length - 1], sens = (fin - points[points.Length - 2]).normalized;
            var corps = Formes.Bloc(t, "Prise", fin, new Vector3(diametre * 2.1f, diametre * 1.4f, diametre * 1.6f), Formes.Mat(Palette.Ombre, 0.4f));
            corps.transform.localRotation = Quaternion.LookRotation(sens);
            Object.Destroy(corps.GetComponent<Collider>());
            var contacts = Formes.Bloc(corps.transform, "Contacts", new Vector3(0f, 0f, 0.5f), new Vector3(0.8f, 0.5f, 0.12f), prise);
            Object.Destroy(contacts.GetComponent<Collider>());
        }
    }
}
