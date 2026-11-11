using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Fait arriver une piece a sa place, a la maniere dont on la pose en vrai :
    // le processeur descend bien droit dans son socket, la barrette s'enfonce, le SSD entre en biais puis se couche,
    // la carte graphique glisse dans son port, le refroidisseur se pose sur la pate. Un clic termine le mouvement.
    public class ArriveePiece : MonoBehaviour
    {
        public enum Maniere { Glisser, Descendre, Enfoncer, Basculer, Enficher }

        public Maniere maniere = Maniere.Glisser;
        public float duree = 0.45f;
        public Vector3 decalage = new Vector3(0, 0.3f, -2.6f);
        public float retard;
        public Vector3 pivot;       // charniere du mouvement de bascule (SSD M.2)
        float temps;
        Vector3 origine;

        // Regle le mouvement d'apres l'emplacement de la piece.
        public void Pour(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Processeur:
                    maniere = Maniere.Descendre; duree = 0.95f; decalage = new Vector3(0f, 0f, -1.5f);
                    break;
                case Emplacement.Refroidissement:
                    maniere = Maniere.Descendre; duree = 0.9f; decalage = new Vector3(0f, 0.15f, -1.8f);
                    break;
                case Emplacement.Memoire:
                    maniere = Maniere.Enfoncer; duree = 0.85f; decalage = new Vector3(0f, 0f, -1.3f);
                    break;
                case Emplacement.Stockage:
                    maniere = Maniere.Basculer; duree = 0.95f; decalage = new Vector3(-0.5f, 0f, -0.9f);
                    // Le SSD pivote autour de son connecteur, a droite de la barrette.
                    pivot = new Vector3(-0.85f - 0.25f + 0.4f, 4.1f - 1.55f, 0.86f);
                    break;
                case Emplacement.CarteGraphique:
                case Emplacement.CarteGraphique2:
                case Emplacement.Reseau:
                    maniere = Maniere.Enficher; duree = 0.85f; decalage = new Vector3(0f, 0f, -2.2f);
                    break;
            }
        }

        void Start()
        {
            origine = transform.localPosition;
            Appliquer(0);
        }

        void Update()
        {
            temps += Time.deltaTime;
            var souris = Mouse.current;
            if (temps > 0.2f && souris != null && souris.leftButton.wasPressedThisFrame) temps = retard + duree;
            float t = Mathf.Clamp01((temps - retard) / duree);
            Appliquer(t);
            if (t >= 1f) Destroy(this);
        }

        static float Doux(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        static float Part(float t, float debut, float fin) => Mathf.Clamp01((t - debut) / (fin - debut));

        void Appliquer(float t)
        {
            transform.localRotation = Quaternion.identity;
            switch (maniere)
            {
                case Maniere.Descendre:
                {
                    // Approche rapide, puis descente lente et bien droite sur les derniers centimetres.
                    float approche = Doux(Part(t, 0f, 0.55f)), pose = Part(t, 0.55f, 1f);
                    float reste = (1f - approche) * 0.82f + (1f - pose * pose * (3f - 2f * pose)) * 0.18f;
                    transform.localPosition = origine + decalage * reste;
                    break;
                }
                case Maniere.Enfoncer:
                {
                    // La barrette se presente au-dessus de sa fente, puis on appuie : elle s'enfonce d'un coup.
                    float approche = Doux(Part(t, 0f, 0.6f)), appui = Part(t, 0.72f, 1f);
                    float reste = (1f - approche) * 0.9f + (1f - appui * appui) * 0.1f;
                    transform.localPosition = origine + decalage * reste;
                    break;
                }
                case Maniere.Basculer:
                {
                    // Le SSD entre en biais dans son connecteur (0 a 0,6), puis se couche a plat (0,6 a 1).
                    float approche = Doux(Part(t, 0f, 0.6f)), couche = Doux(Part(t, 0.6f, 1f));
                    var rotation = Quaternion.AngleAxis(-28f * (1f - couche), Vector3.up);
                    transform.localRotation = rotation;
                    transform.localPosition = origine + pivot - rotation * pivot + decalage * (1f - approche);
                    break;
                }
                case Maniere.Enficher:
                {
                    // La carte glisse vers son port, marque un temps, puis s'enclenche.
                    float approche = Doux(Part(t, 0f, 0.65f)), clic = Part(t, 0.78f, 1f);
                    float reste = (1f - approche) * 0.93f + (1f - clic * clic) * 0.07f;
                    transform.localPosition = origine + decalage * reste;
                    break;
                }
                default:
                {
                    // Sortie amortie avec un leger depassement : la piece "s'enclenche".
                    float c = 1.70158f;
                    float u = t - 1f;
                    float e = 1f + (c + 1f) * u * u * u + c * u * u;
                    transform.localPosition = origine + decalage * (1f - e);
                    break;
                }
            }
        }
    }

    // La noisette de pate s'ecrase en disque quand le refroidisseur se pose dessus.
    public class EtalementPate : MonoBehaviour
    {
        public float retard = 0.55f, duree = 0.4f;
        public Vector3 depart = Vector3.one, arrivee = Vector3.one;
        float temps;

        void Start() => transform.localScale = depart;

        void Update()
        {
            temps += Time.deltaTime;
            float t = Mathf.Clamp01((temps - retard) / duree);
            transform.localScale = Vector3.Lerp(depart, arrivee, 1f - (1f - t) * (1f - t));
            if (t >= 1f) Destroy(this);
        }
    }
}
