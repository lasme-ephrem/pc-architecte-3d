using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Vue IA : ou va un modele de langage dans la memoire du PC (en cours d'ecriture).
    public static class VueIA
    {
        public static void Remplir(VisualElement p, Atelier a)
        {
            p.Add(Ui.EnTete("couches", Tr.T("Vue IA"), () => a.Ouvrir(Outil.Aucun)));
        }
    }
}
