using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Devant l'ecran du PC allume : demarrage, installation du systeme, bureau (en cours d'ecriture).
    public class VueEcran : MonoBehaviour
    {
        Atelier atelier;
        VisualElement racine;

        public void Lier(Atelier a, VisualElement conteneur)
        {
            atelier = a;
            racine = conteneur;
        }

        public void Activer(bool actif)
        {
        }
    }
}
