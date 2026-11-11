using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Tableau qui met deux pieces cote a cote, ligne de fiche par ligne de fiche.
    public static class VueComparaison
    {
        public static void Remplir(VisualElement conteneur)
        {
            conteneur.Clear();
            var pieces = FiltresCatalogue.Comparees;

            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Texte(Tr.T("Comparaison"), 20, Palette.Accent, true));
            enTete.Add(Ui.Bouton(Tr.T("Fermer"), FiltresCatalogue.ViderComparaison));
            conteneur.Add(enTete);

            if (pieces.Count < 2)
            {
                var invite = Ui.Paragraphe(Tr.T("« {0} » est retenue. Choisis une seconde pièce avec son bouton « Comparer ».", Tr.T(pieces[0].nom)), 15, Palette.Texte);
                invite.style.marginTop = 8;
                conteneur.Add(invite);
                return;
            }

            var a = pieces[0].Fiche();
            var b = pieces[1].Fiche();
            conteneur.Add(Rangee("", Tr.T(pieces[0].nom), Tr.T(pieces[1].nom), 0, true));
            int lignes = Mathf.Min(a.Count, b.Count);
            for (int i = 0; i < lignes; i++)
            {
                // +1 : la premiere piece l'emporte sur cette ligne, -1 : la seconde.
                int gagnant = 0;
                if (a[i].sens != 0 && !Mathf.Approximately(a[i].nombre, b[i].nombre))
                    gagnant = (a[i].nombre > b[i].nombre) == (a[i].sens > 0) ? 1 : -1;
                conteneur.Add(Rangee(a[i].nom, a[i].valeur, b[i].valeur, gagnant, false));
            }
            var legende = Ui.Texte(Tr.T("En vert et en gras : la meilleure valeur de la ligne."), 13, Palette.TexteDoux);
            legende.style.marginTop = 6;
            conteneur.Add(legende);
        }

        static VisualElement Rangee(string nom, string gauche, string droite, int gagnant, bool titre)
        {
            var ligne = Ui.Ligne();
            ligne.style.alignItems = Align.FlexStart;
            ligne.style.marginTop = titre ? 8 : 3;
            ligne.style.paddingBottom = 3;
            ligne.style.borderBottomWidth = 1;
            ligne.style.borderBottomColor = Palette.Etabli;
            var etiquette = Ui.Paragraphe(nom, 14, Palette.TexteDoux);
            etiquette.style.width = 200;
            etiquette.style.flexShrink = 0;
            ligne.Add(etiquette);
            ligne.Add(Cellule(gauche, gagnant > 0, titre));
            ligne.Add(Cellule(droite, gagnant < 0, titre));
            return ligne;
        }

        static Label Cellule(string texte, bool meilleure, bool titre)
        {
            var c = Ui.Paragraphe(texte, titre ? 16 : 14, titre ? Palette.Texte : meilleure ? Palette.Valide : Palette.Texte, titre || meilleure);
            c.style.flexGrow = 1;
            c.style.flexBasis = 0;
            c.style.marginRight = 10;
            return c;
        }
    }
}
