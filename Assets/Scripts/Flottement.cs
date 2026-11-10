using UnityEngine;

namespace PCArchitecte
{
    // Repere d'emplacement libre : tourne et monte doucement pour attirer l'oeil.
    public class Flottement : MonoBehaviour
    {
        public float amplitude = 0.08f;
        public float vitesseRotation = 70f;
        Vector3 origine;
        float phase;

        void Start()
        {
            origine = transform.localPosition;
            phase = origine.x * 1.7f + origine.y;
        }

        void Update()
        {
            transform.localPosition = origine + Vector3.up * (Mathf.Sin(Time.time * 2.2f + phase) * amplitude);
            transform.Rotate(Vector3.up, vitesseRotation * Time.deltaTime, Space.World);
        }
    }
}
