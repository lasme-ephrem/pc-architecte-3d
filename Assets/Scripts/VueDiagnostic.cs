using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Panneau du bas en mode Monter : note de la configuration et messages du diagnostic.
    public static class VueDiagnostic
    {
        public static void Remplir(InterfaceAtelier ui, Rapport rapport)
        {
            var config = ui.atelier.Config;
            ui.titreBas.text = Tr.T("Diagnostic");
            ui.titreScore.text = config.Objectif == Objectif.Gamer ? Tr.T("Aptitude au jeu") : Tr.T("Aptitude à l'IA");
            ui.texteScore.text = Tr.T("{0} / 100", rapport.score);
            ui.barreScore.style.width = Length.Percent(rapport.score);
            ui.barreScore.style.backgroundColor = rapport.erreurs > 0 ? Palette.Erreur : rapport.score >= 70 ? Palette.Valide : rapport.score >= 40 ? Palette.Attention : Palette.Accent;
            var alim = config.Obtenir(Emplacement.Alimentation);
            ui.infoBas.text = Tr.T("Consommation en charge : {0} W", rapport.consommation) + (alim != null ? "  ·  " + Tr.T("Alimentation : {0} W", alim.puissanceW) : "");
            Messages(ui.listeBas, rapport);
        }

        public static void Messages(VisualElement liste, Rapport rapport)
        {
            foreach (var m in rapport.messages)
            {
                string prefixe = m.niveau == Niveau.Erreur ? Tr.T("Bloquant : ") : m.niveau == Niveau.Attention ? Tr.T("Attention : ") : "";
                liste.Add(Ui.LignePoint(prefixe + m.texte, InterfaceAtelier.Couleur(m.niveau), m.niveau == Niveau.Conseil ? Palette.TexteDoux : Palette.Texte));
            }
        }
    }
}
