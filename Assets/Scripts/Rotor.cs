using UnityEngine;

namespace PCArchitecte
{
    // Pales d'un ventilateur : tournent autour de leur axe quand le PC est allume.
    public class Rotor : MonoBehaviour
    {
        // Vitesse commune a tous les ventilateurs, en tours par seconde (0 = PC eteint).
        public static float Vitesse;

        public bool presentation;
        public char axe = 'x';
        float vitesseReelle;

        void Update()
        {
            // Les pales prennent et perdent leur vitesse progressivement.
            vitesseReelle = Mathf.MoveTowards(vitesseReelle, presentation ? 0.65f : Vitesse, Time.deltaTime * 2.5f);
            if (vitesseReelle <= 0.001f) return;
            Vector3 direction = axe == 'y' ? Vector3.up : axe == 'z' ? Vector3.forward : Vector3.right;
            transform.Rotate(direction, vitesseReelle * 360f * Time.deltaTime, Space.Self);
        }
    }
}
