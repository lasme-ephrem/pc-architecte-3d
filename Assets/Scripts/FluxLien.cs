using UnityEngine;

namespace PCArchitecte
{
    // Dessine un flux : une piste fine et des grains lumineux qui la parcourent.
    public class FluxLien : MonoBehaviour
    {
        Vector3[] points;
        float[] cumul;
        float longueur;
        float vitesse;
        Transform[] grains;
        float avance;

        public void Initialiser(Vector3[] trajet, Color couleur, float debit, bool sature)
        {
            points = trajet;
            cumul = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
                cumul[i] = cumul[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            longueur = cumul[points.Length - 1];
            if (longueur < 0.01f) return;

            Color teinte = sature ? Palette.Erreur : couleur;
            vitesse = sature ? 0.45f : 2.2f * debit;

            var piste = Formes.Lumineux(teinte, 0.5f);
            for (int i = 1; i < points.Length; i++)
                if (Vector3.Distance(points[i - 1], points[i]) > 0.01f)
                    Formes.Tube(transform, "Piste", points[i - 1], points[i], 0.035f, piste);

            // Un flux sature est un embouteillage : grains plus gros, serres et lents.
            float ecart = sature ? 0.22f : 0.5f;
            int nombre = Mathf.Max(2, Mathf.RoundToInt(longueur / ecart));
            var matiere = Formes.Lumineux(teinte, 3.5f);
            grains = new Transform[nombre];
            // Avec les formes renforcees, on reconnait un flux sans sa couleur :
            // cubes pour l'energie, batonnets pour l'image, billes pour les donnees, gros cubes pour un goulot.
            bool formes = Reglages.FormesRenforcees;
            float taille = sature ? 0.17f : 0.13f;
            for (int i = 0; i < nombre; i++)
            {
                GameObject grain;
                if (formes && (sature || couleur == Palette.Or))
                {
                    grain = Formes.Bloc(transform, "Grain", points[0], Vector3.one * (sature ? 0.2f : 0.12f), matiere, sature ? new Vector3(45, 45, 0) : (Vector3?)null);
                    Destroy(grain.GetComponent<Collider>());
                }
                else if (formes && couleur == Palette.Valide)
                    grain = Formes.Cylindre(transform, "Grain", points[0], 0.07f, 0.26f, 1, matiere);
                else
                    grain = Formes.Sphere(transform, "Grain", points[0], taille, matiere);
                grains[i] = grain.transform;
            }
            Placer();
        }

        void Update()
        {
            if (grains == null) return;
            avance = Mathf.Repeat(avance + vitesse * Time.deltaTime, longueur);
            Placer();
        }

        void Placer()
        {
            for (int i = 0; i < grains.Length; i++)
                grains[i].localPosition = PointA(Mathf.Repeat(avance + longueur * i / grains.Length, longueur));
        }

        Vector3 PointA(float d)
        {
            for (int i = 1; i < points.Length; i++)
            {
                if (d > cumul[i]) continue;
                float segment = cumul[i] - cumul[i - 1];
                return segment < 0.0001f ? points[i] : Vector3.Lerp(points[i - 1], points[i], (d - cumul[i - 1]) / segment);
            }
            return points[points.Length - 1];
        }
    }
}
