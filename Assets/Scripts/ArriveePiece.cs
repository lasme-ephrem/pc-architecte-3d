using UnityEngine;

namespace PCArchitecte
{
    // Fait glisser une piece depuis l'ouverture du boitier jusqu'a sa place.
    public class ArriveePiece : MonoBehaviour
    {
        public float duree = 0.45f;
        public Vector3 decalage = new Vector3(0, 0.3f, -2.6f);
        public float retard;
        float temps;

        void Start() => Appliquer(0);

        void Update()
        {
            temps += Time.deltaTime;
            float t = Mathf.Clamp01((temps - retard) / duree);
            Appliquer(t);
            if (t >= 1f) Destroy(this);
        }

        void Appliquer(float t)
        {
            // Sortie amortie avec un leger depassement : la piece "s'enclenche".
            float c = 1.70158f;
            float u = t - 1f;
            float e = 1f + (c + 1f) * u * u * u + c * u * u;
            transform.localPosition = decalage * (1f - e);
        }
    }
}
