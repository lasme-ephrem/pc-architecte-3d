using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Joue le geste qui vient d'etre fait, avec l'outil qui le fait :
    // la seringue depose la pate, le tournevis visse, le levier se rabat, les clips se referment,
    // le cable se deroule et sa prise s'enfonce. Un clic pendant le geste le termine tout de suite.
    public class AnimationGeste : MonoBehaviour
    {
        public Finition finition;
        float duree = 1.1f;
        float temps;
        readonly List<Transform> elements = new List<Transform>();
        readonly List<Vector3> positions = new List<Vector3>();
        readonly List<Vector3> echelles = new List<Vector3>();
        readonly List<Transform> outils = new List<Transform>();
        Vector3 charniere;

        void Start()
        {
            foreach (Transform enfant in transform)
            {
                elements.Add(enfant);
                positions.Add(enfant.localPosition);
                echelles.Add(enfant.localScale);
            }
            charniere = ModelesPieces.PositionSocket + new Vector3(0.4f, -0.36f, -0.07f);
            switch (finition)
            {
                case Finition.PateThermique:
                    duree = 1.5f;
                    if (elements.Count > 0) outils.Add(Seringue(positions[0]));
                    break;
                case Finition.VisStockage:
                case Finition.VisCarteGraphique:
                    duree = 1.3f;
                    for (int i = 0; i < elements.Count; i++) outils.Add(Tournevis(positions[i], Venue(elements[i])));
                    break;
                case Finition.LevierSocket: duree = 0.9f; break;
                case Finition.ClipsMemoire: duree = 0.9f; break;
                case Finition.RangerCables: duree = 1.0f; break;
            }
            foreach (var cable in GetComponentsInChildren<Cable>()) cable.Derouler(duree * 0.8f);
            Appliquer(0f);
            // La camera se rapproche du geste, puis revient.
            var orbite = Camera.main != null ? Camera.main.GetComponent<CameraOrbite>() : null;
            if (orbite != null && finition != Finition.RangerCables && finition != Finition.CableEcran)
                orbite.Regarder(ModelesFinitions.PositionRepere(finition, FindFirstObjectByType<Atelier>().Config), duree + 0.5f);
        }

        void Update()
        {
            temps += Time.deltaTime;
            // Un clic passe le geste (apres un court instant, pour ne pas prendre le clic qui l'a lance).
            var souris = Mouse.current;
            if (temps > 0.2f && souris != null && souris.leftButton.wasPressedThisFrame) temps = duree;
            float t = Mathf.Clamp01(temps / duree);
            Appliquer(t);
            if (t >= 1f)
            {
                foreach (var o in outils) if (o != null) Destroy(o.gameObject);
                Destroy(this);
            }
        }

        void OnDestroy()
        {
            foreach (var o in outils) if (o != null) Destroy(o.gameObject);
        }

        static float Doux(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        static float Part(float t, float debut, float fin) => Mathf.Clamp01((t - debut) / (fin - debut));

        // Le cote d'ou l'on voit une vis : c'est par la qu'arrive le tournevis.
        static Vector3 Venue(Transform vis)
        {
            Vector3 axe = vis.up;
            if (Vector3.Dot(axe, Vector3.back) > 0.5f || Vector3.Dot(axe, Vector3.up) > 0.5f) axe = -axe;
            return -axe;
        }

        void Appliquer(float t)
        {
            float doux = Doux(t);
            switch (finition)
            {
                case Finition.LevierSocket:
                {
                    // Le levier part releve vers nous et se rabat sur le socket, avec un leger rebond a l'arrivee.
                    float rebond = t > 0.8f ? Mathf.Sin((t - 0.8f) / 0.2f * Mathf.PI) * 4f : 0f;
                    var rotation = Quaternion.AngleAxis(-75f * (1f - Doux(Part(t, 0f, 0.8f))) - rebond, Vector3.right);
                    transform.localRotation = rotation;
                    transform.localPosition = charniere - rotation * charniere;
                    break;
                }
                case Finition.VisStockage:
                case Finition.VisCarteGraphique:
                    for (int i = 0; i < elements.Count; i++)
                    {
                        // Le tournevis approche (0 a 0,25), visse (0,25 a 0,8), se retire (0,8 a 1).
                        Vector3 venue = Venue(elements[i]);
                        float vissage = Doux(Part(t, 0.25f, 0.8f));
                        elements[i].localPosition = positions[i] + venue * (0.22f * (1f - vissage));
                        elements[i].Rotate(Vector3.up, 1500f * Time.deltaTime * (t > 0.25f && t < 0.8f ? 1f : 0f), Space.Self);
                        if (i >= outils.Count || outils[i] == null) continue;
                        float approche = Doux(Part(t, 0f, 0.25f)), retrait = Part(t, 0.8f, 1f);
                        float recul = 1.2f * (1f - approche) + 0.9f * retrait * retrait;
                        outils[i].localPosition = elements[i].localPosition + venue * (0.02f + recul);
                        outils[i].Rotate(Vector3.up, 900f * Time.deltaTime * (t > 0.25f && t < 0.8f ? 1f : 0f), Space.Self);
                        outils[i].localScale = Vector3.one * (1f - retrait * 0.999f);
                    }
                    break;
                case Finition.PateThermique:
                    if (elements.Count == 0) break;
                    {
                        // La seringue approche (0 a 0,3), presse (0,3 a 0,75) pendant que la noisette grossit, puis se retire.
                        float depot = Doux(Part(t, 0.3f, 0.75f));
                        elements[0].localScale = echelles[0] * Mathf.Max(0.001f, depot);
                        if (outils.Count == 0 || outils[0] == null) break;
                        float approche = Doux(Part(t, 0f, 0.3f)), retrait = Part(t, 0.78f, 1f);
                        Vector3 axe = outils[0].up;
                        outils[0].localPosition = positions[0] + axe * (0.06f + 1.1f * (1f - approche) + 0.9f * retrait * retrait);
                        outils[0].localScale = Vector3.one * (1f - retrait * 0.999f);
                        var piston = outils[0].Find("Piston");
                        if (piston != null) piston.localPosition = new Vector3(0f, 0.62f - 0.2f * depot, 0f);
                    }
                    break;
                case Finition.ClipsMemoire:
                    for (int i = 0; i < elements.Count; i++)
                    {
                        // Les clips du haut et du bas se referment l'un vers l'autre, barrette apres barrette.
                        float part = Doux(Part(t, (i / 2) * 0.15f, (i / 2) * 0.15f + 0.45f));
                        float sens = i % 2 == 0 ? 1f : -1f;
                        elements[i].localPosition = positions[i] + new Vector3(0f, sens * 0.09f, -0.08f) * (1f - part);
                    }
                    break;
                default:
                    // Cables : la prise d'arrivee apparait au bout du trajet et s'enfonce d'un coup sec.
                    for (int i = 0; i < elements.Count; i++)
                    {
                        if (elements[i].name != "Prise") continue;
                        float pose = Part(t, 0.78f, 1f);
                        elements[i].localScale = t >= 0.78f ? echelles[i] : Vector3.zero;
                        elements[i].localPosition = positions[i] - elements[i].forward * (0.12f * (1f - Doux(pose)));
                    }
                    break;
            }
        }

        // ------------------------------------------------------------ outils

        // Seringue de pate thermique : son embout est a l'origine, son corps monte le long de son axe Y.
        Transform Seringue(Vector3 point)
        {
            var t = Formes.Groupe(transform.parent, "Seringue", point).transform;
            // Le corps part vers la camera et vers le haut : on voit bien l'embout sur le processeur.
            t.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(0.25f, 0.5f, -1f).normalized);
            var corps = Formes.Mat(Palette.Papier, 0.6f);
            var gris = Formes.Mat(Color.Lerp(Palette.Aluminium, Palette.Graphite, 0.35f), 0.5f, 0.2f);
            Formes.Cylindre(t, "Embout", new Vector3(0f, 0.04f, 0f), 0.035f, 0.08f, 1, gris);
            Formes.Cylindre(t, "Cone", new Vector3(0f, 0.1f, 0f), 0.07f, 0.05f, 1, corps);
            Formes.Cylindre(t, "Corps", new Vector3(0f, 0.34f, 0f), 0.13f, 0.44f, 1, corps);
            Formes.Cylindre(t, "Pate", new Vector3(0f, 0.3f, 0f), 0.135f, 0.2f, 1, gris);
            Formes.Cylindre(t, "Collerette", new Vector3(0f, 0.56f, 0f), 0.24f, 0.02f, 1, corps);
            var piston = Formes.Groupe(t, "Piston", new Vector3(0f, 0.62f, 0f)).transform;
            Formes.Cylindre(piston, "Tige", new Vector3(0f, 0.08f, 0f), 0.05f, 0.3f, 1, Formes.Mat(Palette.Accent, 0.45f));
            Formes.Cylindre(piston, "Poussoir", new Vector3(0f, 0.24f, 0f), 0.16f, 0.025f, 1, Formes.Mat(Palette.Accent, 0.45f));
            return t;
        }

        // Tournevis : sa pointe est a l'origine, son manche du cote d'ou il arrive.
        Transform Tournevis(Vector3 point, Vector3 venue)
        {
            var t = Formes.Groupe(transform.parent, "Tournevis", point).transform;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, venue);
            var acier = Formes.Mat(Palette.Aluminium, 0.65f, 0.9f);
            Formes.Cylindre(t, "Lame", new Vector3(0f, 0.3f, 0f), 0.035f, 0.6f, 1, acier);
            Formes.Cylindre(t, "Bague", new Vector3(0f, 0.62f, 0f), 0.09f, 0.05f, 1, Formes.Mat(Palette.Graphite, 0.4f));
            Formes.Cylindre(t, "Manche", new Vector3(0f, 0.86f, 0f), 0.17f, 0.44f, 1, Formes.Mat(Palette.Accent, 0.4f));
            Formes.Cylindre(t, "Culot", new Vector3(0f, 1.1f, 0f), 0.13f, 0.05f, 1, Formes.Mat(Palette.Graphite, 0.4f));
            return t;
        }
    }
}
