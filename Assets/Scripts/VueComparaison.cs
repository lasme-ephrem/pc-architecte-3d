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
            // Les lignes sont appariees par leur nom : une fiche peut avoir une ligne que l'autre n'a pas.
            var noms = new System.Collections.Generic.List<string>();
            foreach (var l in a) noms.Add(l.nom);
            foreach (var l in b) if (!noms.Contains(l.nom)) noms.Add(l.nom);
            foreach (var nom in noms)
            {
                int ia = a.FindIndex(l => l.nom == nom), ib = b.FindIndex(l => l.nom == nom);
                // +1 : la premiere piece l'emporte sur cette ligne, -1 : la seconde.
                int gagnant = 0;
                if (ia >= 0 && ib >= 0 && a[ia].sens != 0 && !Mathf.Approximately(a[ia].nombre, b[ib].nombre))
                    gagnant = (a[ia].nombre > b[ib].nombre) == (a[ia].sens > 0) ? 1 : -1;
                conteneur.Add(Rangee(nom, ia >= 0 ? a[ia].valeur : "—", ib >= 0 ? b[ib].valeur : "—", gagnant, false));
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
