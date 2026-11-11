using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Reglages du jeu, affiches dans le menu de pause.
    public static class VueReglages
    {
        public static void Ajouter(VisualElement contenu, Atelier atelier, System.Action rafraichir)
        {
            contenu.Add(InterfaceMenus.Intertitre(Tr.T("Volume des sons")));
            var volume = new Slider(0f, 1f) { value = Sauvegardes.Reglages.volumeSons };
            volume.style.marginLeft = volume.style.marginRight = 0;
            volume.RegisterValueChangedCallback(evt =>
            {
                Sauvegardes.Reglages.volumeSons = evt.newValue;
                Sauvegardes.EnregistrerReglages();
                atelier.GetComponent<Sons>().AppliquerVolumes();
            });
            contenu.Add(volume);
        }
    }
}
