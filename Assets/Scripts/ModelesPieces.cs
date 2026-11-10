using UnityEngine;

namespace PCArchitecte
{
    // Construit le modele 3D de chaque piece a sa place dans le boitier.
    // Repere : 1 unite = 10 cm. Le boitier est ouvert cote -Z (vers la camera),
    // la carte mere est fixee sur la paroi +Z, l'arriere du PC est cote -X.
    public static class ModelesPieces
    {
        const float LargeurBoitier = 4.6f;
        const float ProfondeurBoitier = 2.0f;
        const float Sol = 0.1f;
        const float HautCarte = 4.1f;
        const float CentreCarteX = -0.85f;
        const float FaceCarte = 0.90f; // face visible de la carte mere

        static readonly float[] FentesMemoire = { 0.55f, 0.67f, 0.79f, 0.91f };

        static Vector3 SurCarte(float dx, float dy, float z) => new Vector3(CentreCarteX + dx, HautCarte + dy, z);

        public static Vector3 PositionSocket => SurCarte(-0.25f, -0.95f, FaceCarte);

        // Ou flotte le repere d'un emplacement encore vide.
        public static Vector3 PositionRepere(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Boitier: return new Vector3(0, 2.2f, 0);
                case Emplacement.Alimentation: return new Vector3(-1.45f, 0.6f, -0.2f);
                case Emplacement.CarteMere: return new Vector3(CentreCarteX, 2.8f, 0.5f);
                case Emplacement.Processeur: return PositionSocket + new Vector3(0, 0, -0.35f);
                case Emplacement.Refroidissement: return PositionSocket + new Vector3(0, 0, -0.7f);
                case Emplacement.Memoire: return SurCarte(0.73f, -0.95f, 0.45f);
                case Emplacement.Stockage: return SurCarte(-0.25f, -1.55f, 0.6f);
                case Emplacement.CarteGraphique: return new Vector3(-0.6f, 2.0f, -0.1f);
            }
            return Vector3.zero;
        }

        public static GameObject Construire(Piece p, Configuration c, Transform parent)
        {
            var racine = Formes.Groupe(parent, p.nom, Vector3.zero);
            switch (p.emplacement)
            {
                case Emplacement.Boitier: Boitier(racine.transform, p); break;
                case Emplacement.Alimentation: Alimentation(racine.transform, p); break;
                case Emplacement.CarteMere: CarteMere(racine.transform, p); break;
                case Emplacement.Processeur: Processeur(racine.transform, p); break;
                case Emplacement.Refroidissement: Refroidissement(racine.transform, p, c.Obtenir(Emplacement.Boitier)); break;
                case Emplacement.Memoire: Memoire(racine.transform, p); break;
                case Emplacement.Stockage: Stockage(racine.transform, p); break;
                case Emplacement.CarteGraphique: CarteGraphique(racine.transform, p); break;
            }
            return racine;
        }

        static void Boitier(Transform t, Piece p)
        {
            float h = p.hauteur;
            float e = 0.08f;
            var coque = Formes.Mat(p.teinte, 0.55f, 0.6f);
            var interieur = Formes.Mat(Palette.Panneau, 0.3f, 0.2f);
            float milieu = Sol + h * 0.5f;

            Formes.Bloc(t, "Plateau carte mere", new Vector3(0, milieu, 1.0f), new Vector3(LargeurBoitier, h, e), interieur);
            Formes.Bloc(t, "Fond", new Vector3(0, Sol, 0), new Vector3(LargeurBoitier, e, ProfondeurBoitier), coque);
            Formes.Bloc(t, "Dessus", new Vector3(0, Sol + h, 0), new Vector3(LargeurBoitier, e, ProfondeurBoitier), coque);
            Formes.Bloc(t, "Arriere", new Vector3(-LargeurBoitier * 0.5f, milieu, 0), new Vector3(e, h, ProfondeurBoitier), coque);
            Formes.Bloc(t, "Facade", new Vector3(LargeurBoitier * 0.5f, milieu, 0), new Vector3(e, h, ProfondeurBoitier), coque);
            // Lisere de facade : montre le cote "avant" du PC.
            Formes.Bloc(t, "Lisere", new Vector3(LargeurBoitier * 0.5f + 0.02f, milieu, -0.98f), new Vector3(0.1f, h * 0.9f, 0.04f), Formes.Lumineux(Palette.Accent, 2f));

            // Ventilateurs de facade : l'air frais entre par l'avant.
            int nb = h > 4.5f ? 3 : 2;
            for (int i = 0; i < nb; i++)
            {
                float y = Sol + 0.9f + i * 1.3f;
                Formes.Cylindre(t, "Ventilateur avant", new Vector3(LargeurBoitier * 0.5f - 0.15f, y, 0), 1.15f, 0.2f, 0, interieur);
                Formes.Cylindre(t, "Moyeu", new Vector3(LargeurBoitier * 0.5f - 0.27f, y, 0), 0.35f, 0.05f, 0, Formes.Lumineux(Palette.Accent, 1.5f));
            }
            // Ventilateur arriere : l'air chaud ressort.
            Formes.Cylindre(t, "Ventilateur arriere", new Vector3(-LargeurBoitier * 0.5f + 0.15f, HautCarte - 0.75f, -0.15f), 1.1f, 0.2f, 0, interieur);

            // Eclairage interieur : on doit voir les pieces, comme avec un ruban de LED.
            var led = new GameObject("Eclairage interieur").AddComponent<Light>();
            led.transform.SetParent(t, false);
            led.transform.localPosition = new Vector3(0.9f, Sol + h * 0.62f, -0.7f);
            led.type = LightType.Point;
            led.color = Color.Lerp(Palette.Accent, Palette.Texte, 0.75f);
            led.intensity = 9f;
            led.range = 7f;
            led.shadows = LightShadows.None;

            var pied = Formes.Mat(Palette.Ombre, 0.2f);
            foreach (float x in new[] { -1.9f, 1.9f })
                foreach (float z in new[] { -0.75f, 0.75f })
                    Formes.Bloc(t, "Pied", new Vector3(x, 0.03f, z), new Vector3(0.4f, 0.06f, 0.3f), pied);
        }

        static void Alimentation(Transform t, Piece p)
        {
            var centre = new Vector3(-1.45f, Sol + 0.04f + 0.4f, 0.2f);
            Formes.Bloc(t, "Bloc", centre, new Vector3(1.5f, 0.8f, 1.4f), Formes.Mat(p.teinte, 0.4f, 0.5f));
            Formes.Cylindre(t, "Grille", centre + new Vector3(0, 0, -0.71f), 0.7f, 0.03f, 2, Formes.Mat(Palette.Ombre, 0.2f));
            // Etiquette : sa longueur rappelle la puissance.
            float longueur = Mathf.Lerp(0.5f, 1.3f, Mathf.InverseLerp(600f, 1200f, p.puissanceW));
            Formes.Bloc(t, "Etiquette", centre + new Vector3(0, 0.33f, -0.71f), new Vector3(longueur, 0.08f, 0.02f), Formes.Lumineux(Palette.Or, 1.2f));
        }

        static void CarteMere(Transform t, Piece p)
        {
            float haut = p.format == "ATX" ? 3.05f : 2.44f;
            var circuit = Formes.Mat(p.teinte, 0.3f);
            var sombre = Formes.Mat(Palette.Graphite, 0.4f, 0.3f);
            var metal = Formes.Mat(Palette.Aluminium, 0.6f, 0.8f);
            float z = FaceCarte - 0.02f;

            Formes.Bloc(t, "Circuit", SurCarte(0, -haut * 0.5f, 0.93f), new Vector3(2.44f, haut, 0.06f), circuit);
            Formes.Bloc(t, "Socket", SurCarte(-0.25f, -0.95f, z), new Vector3(0.56f, 0.56f, 0.05f), sombre);
            Formes.Bloc(t, "Cadre socket", SurCarte(-0.25f, -0.95f, z + 0.01f), new Vector3(0.66f, 0.66f, 0.03f), metal);
            foreach (float dx in FentesMemoire)
                Formes.Bloc(t, "Fente memoire", SurCarte(dx, -0.95f, z), new Vector3(0.07f, 1.42f, 0.06f), sombre);
            // Dissipateurs de l'etage d'alimentation du processeur.
            Formes.Bloc(t, "Dissipateur gauche", SurCarte(-0.95f, -0.9f, z - 0.1f), new Vector3(0.3f, 1.1f, 0.25f), metal);
            Formes.Bloc(t, "Dissipateur haut", SurCarte(-0.25f, -0.28f, z - 0.1f), new Vector3(0.9f, 0.26f, 0.25f), metal);
            Formes.Bloc(t, "Emplacement M.2", SurCarte(-0.25f, -1.55f, z), new Vector3(0.9f, 0.26f, 0.04f), sombre);
            Formes.Bloc(t, "Port PCIe x16", SurCarte(-0.35f, -1.85f, z - 0.02f), new Vector3(1.1f, 0.08f, 0.1f), metal);
            Formes.Bloc(t, "Chipset", SurCarte(0.5f, -2.12f, z - 0.03f), new Vector3(0.55f, 0.4f, 0.1f), metal);
            if (p.format == "ATX")
                Formes.Bloc(t, "Port PCIe secondaire", SurCarte(-0.35f, -2.6f, z - 0.02f), new Vector3(1.1f, 0.08f, 0.1f), sombre);
            // Panneau de connecteurs, cote arriere.
            Formes.Bloc(t, "Connecteurs arriere", SurCarte(-1.1f, -0.75f, z - 0.15f), new Vector3(0.22f, 1.3f, 0.35f), sombre);
        }

        static void Processeur(Transform t, Piece p)
        {
            var pos = PositionSocket;
            Formes.Bloc(t, "Base", pos + new Vector3(0, 0, -0.04f), new Vector3(0.46f, 0.46f, 0.03f), Formes.Mat(Palette.Or, 0.7f, 0.9f));
            Formes.Bloc(t, "Capot", pos + new Vector3(0, 0, -0.07f), new Vector3(0.38f, 0.38f, 0.05f), Formes.Mat(p.teinte, 0.75f, 0.9f));
        }

        static void Refroidissement(Transform t, Piece p, Piece boitier)
        {
            var s = PositionSocket;
            var ailettes = Formes.Mat(Palette.Aluminium, 0.6f, 0.85f);
            var sombre = Formes.Mat(Palette.Graphite, 0.35f, 0.2f);
            var lueur = Formes.Lumineux(Palette.Accent, 2f);

            if (p.typeRefroidissement == TypeRefroidissement.Watercooling360)
            {
                float h = boitier != null ? boitier.hauteur : 4.7f;
                var pompe = s + new Vector3(0, 0, -0.3f);
                Formes.Cylindre(t, "Pompe", pompe, 0.62f, 0.4f, 2, sombre);
                Formes.Cylindre(t, "Anneau", pompe + new Vector3(0, 0, -0.21f), 0.45f, 0.03f, 2, lueur);
                var radiateur = new Vector3(0.2f, Sol + h - 0.22f, 0);
                Formes.Bloc(t, "Radiateur", radiateur, new Vector3(3.6f, 0.26f, 1.2f), sombre);
                for (int i = -1; i <= 1; i++)
                    Formes.Cylindre(t, "Ventilateur", radiateur + new Vector3(i * 1.2f, -0.2f, 0), 1.1f, 0.14f, 1, ailettes);
                Formes.Tube(t, "Tuyau aller", pompe + new Vector3(0.2f, 0.25f, 0), radiateur + new Vector3(-0.9f, -0.3f, 0.35f), 0.1f, sombre);
                Formes.Tube(t, "Tuyau retour", pompe + new Vector3(0.3f, 0.15f, 0), radiateur + new Vector3(-0.6f, -0.3f, 0.35f), 0.1f, sombre);
                return;
            }

            bool deux = p.typeRefroidissement == TypeRefroidissement.DoubleTour;
            float zCentre = s.z - 0.85f;
            Formes.Bloc(t, "Semelle", s + new Vector3(0, 0, -0.14f), new Vector3(0.5f, 0.5f, 0.1f), Formes.Mat(Palette.Or, 0.6f, 0.9f));
            if (deux)
            {
                Formes.Bloc(t, "Ailettes arriere", new Vector3(s.x - 0.42f, s.y, zCentre), new Vector3(0.42f, 1.25f, 1.35f), ailettes);
                Formes.Bloc(t, "Ailettes avant", new Vector3(s.x + 0.42f, s.y, zCentre), new Vector3(0.42f, 1.25f, 1.35f), ailettes);
                Formes.Bloc(t, "Ventilateur", new Vector3(s.x, s.y, zCentre), new Vector3(0.26f, 1.2f, 1.2f), sombre);
                Formes.Bloc(t, "Lisere", new Vector3(s.x, s.y + 0.61f, zCentre), new Vector3(0.2f, 0.03f, 1.0f), lueur);
            }
            else
            {
                Formes.Bloc(t, "Ailettes", new Vector3(s.x - 0.1f, s.y, zCentre), new Vector3(0.5f, 1.25f, 1.35f), ailettes);
                Formes.Bloc(t, "Ventilateur", new Vector3(s.x + 0.28f, s.y, zCentre), new Vector3(0.26f, 1.2f, 1.2f), sombre);
                Formes.Bloc(t, "Lisere", new Vector3(s.x + 0.28f, s.y + 0.61f, zCentre), new Vector3(0.2f, 0.03f, 1.0f), lueur);
            }
            // Caloducs : ils montent la chaleur du processeur vers les ailettes.
            foreach (float dy in new[] { -0.15f, 0.15f })
                Formes.Cylindre(t, "Caloduc", new Vector3(s.x, s.y + dy, s.z - 0.5f), 0.07f, 0.8f, 2, Formes.Mat(Palette.Or, 0.7f, 0.9f));
        }

        static void Memoire(Transform t, Piece p)
        {
            int[] fentes = p.barrettes >= 4 ? new[] { 0, 1, 2, 3 } : new[] { 1, 3 };
            var corps = Formes.Mat(Palette.Graphite, 0.5f, 0.4f);
            var lisere = Formes.Lumineux(p.teinte, 2f);
            foreach (int i in fentes)
            {
                var pos = SurCarte(FentesMemoire[i], -0.95f, FaceCarte - 0.2f);
                Formes.Bloc(t, "Barrette", pos, new Vector3(0.06f, 1.36f, 0.36f), corps);
                Formes.Bloc(t, "Lisere", pos + new Vector3(0, 0, -0.19f), new Vector3(0.065f, 1.3f, 0.03f), lisere);
            }
        }

        static void Stockage(Transform t, Piece p)
        {
            var pos = SurCarte(-0.25f, -1.55f, FaceCarte - 0.06f);
            Formes.Bloc(t, "SSD", pos, new Vector3(0.8f, 0.22f, 0.05f), Formes.Mat(p.teinte, 0.5f, 0.5f));
            float longueur = Mathf.Lerp(0.2f, 0.7f, Mathf.InverseLerp(1000f, 4000f, p.capaciteGo));
            Formes.Bloc(t, "Etiquette", pos + new Vector3(0, 0, -0.03f), new Vector3(longueur, 0.08f, 0.01f), Formes.Lumineux(Palette.Or, 1.2f));
        }

        static void CarteGraphique(Transform t, Piece p)
        {
            float longueur = p.longueurMm / 100f;
            float gauche = -2.15f;
            var centre = new Vector3(gauche + longueur * 0.5f, 2.0f, FaceCarte - 0.02f - 0.65f);
            var corps = Formes.Mat(Palette.Graphite, 0.45f, 0.4f);
            Formes.Bloc(t, "Corps", centre, new Vector3(longueur, 0.6f, 1.3f), corps);
            Formes.Bloc(t, "Plaque arriere", centre + new Vector3(0, 0.31f, 0), new Vector3(longueur, 0.03f, 1.3f), Formes.Mat(Palette.Aluminium, 0.6f, 0.8f));
            Formes.Bloc(t, "Equerre", new Vector3(gauche - 0.02f, 2.0f, centre.z), new Vector3(0.04f, 0.7f, 1.4f), Formes.Mat(Palette.Aluminium, 0.6f, 0.8f));
            // Bandeau cote camera : couleur de la marque.
            Formes.Bloc(t, "Bandeau", centre + new Vector3(0, 0.1f, -0.66f), new Vector3(longueur * 0.7f, 0.07f, 0.02f), Formes.Lumineux(p.teinte, 2.2f));
            int nb = longueur > 2.8f ? 3 : 2;
            for (int i = 0; i < nb; i++)
            {
                float x = gauche + longueur * (i + 0.5f) / nb;
                Formes.Cylindre(t, "Ventilateur", new Vector3(x, 1.69f, centre.z), Mathf.Min(0.95f, longueur / nb - 0.1f), 0.04f, 1, Formes.Mat(Palette.Ombre, 0.3f));
            }
            Formes.Bloc(t, "Prise 12V-2x6", centre + new Vector3(longueur * 0.25f, 0.2f, -0.66f), new Vector3(0.22f, 0.12f, 0.05f), Formes.Mat(Palette.Ombre, 0.3f));
        }
    }
}
