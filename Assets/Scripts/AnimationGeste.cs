using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Joue le geste qui vient d'etre fait : la vis tourne et s'enfonce, le levier se rabat,
    // les clips se referment, la pate se depose, le cable se deroule jusqu'a sa prise.
    public class AnimationGeste : MonoBehaviour
    {
        public Finition finition;
        const float Duree = 0.6f;
        float temps;
        readonly List<Transform> elements = new List<Transform>();
        readonly List<Vector3> positions = new List<Vector3>();
        readonly List<Vector3> echelles = new List<Vector3>();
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
            foreach (var cable in GetComponentsInChildren<Cable>()) cable.Derouler(Duree);
            Appliquer(0f);
        }

        void Update()
        {
            temps += Time.deltaTime;
            float t = Mathf.Clamp01(temps / Duree);
            Appliquer(t);
            if (t >= 1f) Destroy(this);
        }

        void Appliquer(float t)
        {
            float doux = 1f - (1f - t) * (1f - t) * (1f - t);
            switch (finition)
            {
                case Finition.LevierSocket:
                {
                    // Le levier part releve vers nous et se rabat sur le socket.
                    var rotation = Quaternion.AngleAxis(-70f * (1f - doux), Vector3.right);
                    transform.localRotation = rotation;
                    transform.localPosition = charniere - rotation * charniere;
                    break;
                }
                case Finition.VisStockage:
                case Finition.VisCarteGraphique:
                    for (int i = 0; i < elements.Count; i++)
                    {
                        // L'axe d'un cylindre est son « haut » ; la vis arrive par le cote d'ou on la voit.
                        Vector3 axe = elements[i].up;
                        if (Vector3.Dot(axe, Vector3.back) > 0.5f || Vector3.Dot(axe, Vector3.up) > 0.5f) axe = -axe;
                        elements[i].localPosition = positions[i] - axe * (0.3f * (1f - doux));
                        elements[i].Rotate(Vector3.up, 1400f * Time.deltaTime * (1f - t), Space.Self);
                    }
                    break;
                case Finition.PateThermique:
                    for (int i = 0; i < elements.Count; i++)
                        elements[i].localScale = new Vector3(echelles[i].x * doux, echelles[i].y, echelles[i].z * doux);
                    break;
                case Finition.ClipsMemoire:
                    for (int i = 0; i < elements.Count; i++)
                    {
                        // Les clips du haut et du bas se referment l'un vers l'autre, a la suite.
                        float part = Mathf.Clamp01(t * 2f - (i / 2) * 0.25f);
                        float sens = i % 2 == 0 ? 1f : -1f;
                        elements[i].localPosition = positions[i] + new Vector3(0f, sens * 0.07f, -0.06f) * (1f - part);
                    }
                    break;
                default:
                    // Cables : la prise d'arrivee n'apparait qu'au bout du trajet.
                    for (int i = 0; i < elements.Count; i++)
                        if (elements[i].name == "Prise") elements[i].localScale = t >= 0.92f ? echelles[i] : Vector3.zero;
                    break;
            }
        }
    }
}
