using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Mode « Mon setup » : la piece ou l'on amenage son espace de travail (en cours d'ecriture).
    public class VueSetup : MonoBehaviour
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

        // Echap : ferme d'abord ce qui est ouvert dans la vue. Renvoie faux s'il n'y avait rien a fermer.
        public bool Retour() => false;
    }
}
