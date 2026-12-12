using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Fenetre « Ma configuration » : toutes les pieces avec leur reference exacte et leur prix,
    // le total, et de quoi emporter la liste (copier, enregistrer, tableau, recherche en ligne).
    public static class VueRecap
    {
        static string message;
        static bool erreur;

        public static void Oublier() => message = null;

        public static void Remplir(VisualElement p, Atelier a)
        {
            var c = a.Config;
            var lignes = Recap.Lignes(c);
            int total = Recap.Total(lignes);
            var rapport = Diagnostic.Analyser(c);
            var mesures = Mesures.Calculer(c);

            int pieces = lignes.FindAll(l => l.piece != null).Count;
            string sousTitre = lignes.Count == 0 ? Tr.T("Aucune pièce pour l'instant.")
                : Tr.T("{0} articles  ·  catalogue français du {1}", lignes.Count, References.DateEnClair());
            p.Add(Ui.EnTete("liste", Tr.T("Ma configuration"), () => { Oublier(); a.Ouvrir(Outil.Aucun); }, sousTitre));

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.flexGrow = 1;
            corps.style.flexShrink = 1;
            p.Add(corps);

            // ---- La liste
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.flexBasis = 0;
            defilement.style.marginRight = 18;
            corps.Add(defilement);
            var liste = defilement.contentContainer;
            if (lignes.Count == 0)
                liste.Add(Ui.Paragraphe(Tr.T("Monte des pièces dans l'atelier : elles apparaîtront ici avec leur référence et leur prix."), 15, Palette.TexteDoux));
            bool setupAnnonce = false;
            foreach (var l in lignes)
            {
                if (l.piece == null && !l.licence && !setupAnnonce)
                {
                    var titre = Ui.TitreSection(Tr.T("Mon setup"));
                    Ui.Marges(titre, 10, 0, 6, 4);
                    liste.Add(titre);
                    setupAnnonce = true;
                }
                liste.Add(Ligne(l));
            }

            // ---- Le total et les sorties
            var cote = new VisualElement();
            cote.style.width = 330;
            cote.style.flexShrink = 0;
            corps.Add(cote);
            var carteTotal = Ui.CarteVitree(Palette.OrAccent);
            Ui.Remplissage(carteTotal, 16, 14);
            carteTotal.Add(Ui.TitreSection(Tr.T("Total")));
            var prix = Ui.Texte(Tr.Prix(total), 36, Palette.OrAccent, true);
            prix.style.marginTop = 2;
            carteTotal.Add(prix);
            int setup = Setup.Total();
            if (setup > 0 && pieces > 0)
                carteTotal.Add(Ui.Paragraphe(Tr.T("dont le PC : {0}  ·  le setup : {1}", Tr.Prix(total - setup), Tr.Prix(setup)), 13, Palette.TexteDoux));
            if (c.Budget > 0)
            {
                int reste = c.Budget - (total - setup);
                var budget = Ui.Paragraphe(Tr.T("Budget du PC : {0}", Tr.Prix(c.Budget)) + "  ·  " + (reste >= 0 ? Tr.T("il reste {0}", Tr.Prix(reste)) : Tr.T("dépassé de {0}", Tr.Prix(-reste))), 13,
                    reste >= 0 ? Palette.Valide : Palette.Erreur, true);
                budget.style.marginTop = 4;
                carteTotal.Add(budget);
            }
            carteTotal.Add(Ui.Separateur(10));
            Resume(carteTotal, "allumer", rapport.Pret ? Tr.T("Montage vérifié") : rapport.complet ? Tr.T("Ce PC ne démarre pas encore") : Tr.T("Montage incomplet"), rapport.Pret ? Palette.Valide : Palette.Attention);
            Resume(carteTotal, "graphique", (c.Objectif == Objectif.Gamer ? Tr.T("Aptitude au jeu") : Tr.T("Aptitude à l'IA")) + " : " + Tr.T("{0} / 100", rapport.score), Palette.Texte);
            Resume(carteTotal, "eclair", Tr.T("{0} W en charge  ·  alim conseillée : {1} W", rapport.consommation, rapport.puissanceConseillee), Palette.Texte);
            if (pieces > 0)
                Resume(carteTotal, "carbone", Tr.T("TCO 5 ans : {0}  ·  Éco {1} ({2} kg CO₂/an)", Tr.Prix(Mathf.RoundToInt(mesures.energie.tco5Ans)), mesures.energie.noteEco, Mathf.RoundToInt(mesures.energie.co2KgAnnuelFr)), Palette.TexteDoux);
            cote.Add(carteTotal);

            var sorties = Ui.TitreSection(Tr.T("Emporter la liste"));
            Ui.Marges(sorties, 8, 0, 8, 2);
            cote.Add(sorties);
            bool vide = lignes.Count == 0;
            string nom = Sauvegardes.NomPropose(c);
            Sortie(cote, "copier", Tr.T("Copier la liste"), !vide, () =>
            {
                Recap.Copier(c);
                Dire(a, Tr.T("Liste copiée : colle-la où tu veux (Ctrl+V)."), false);
            });
            Sortie(cote, "enregistrer", Tr.T("Enregistrer en texte"), !vide, () => Dire(a, Tr.T("Fichier écrit : {0}", Recap.Enregistrer(c, Tr.T("Liste") + " " + nom, false)), false));
            Sortie(cote, "graphique", Tr.T("Enregistrer en tableau (.csv)"), !vide, () => Dire(a, Tr.T("Fichier écrit : {0}", Recap.Enregistrer(c, Tr.T("Liste") + " " + nom, true)), false));
            Sortie(cote, "image", Tr.T("Fiche en image"), pieces > 0, () => { a.Ouvrir(Outil.Aucun); a.PhotographierFiche(nom); });
            Sortie(cote, "lien", Tr.T("Copier le code de partage"), pieces > 0, () =>
            {
                GUIUtility.systemCopyBuffer = Export.Code(c);
                Dire(a, Tr.T("Code copié : {0}", Export.Code(c)), false);
            });
            if (message != null)
            {
                var m = Ui.Paragraphe(message, 13, erreur ? Palette.Attention : Palette.Valide, true);
                m.style.marginTop = 8;
                cote.Add(m);
            }
            var note = Ui.Paragraphe(Tr.T("Les prix changent chaque semaine : vérifie-les avant d'acheter. Le bouton en bout de ligne ouvre une recherche du produit dans ton navigateur."), 12, Palette.TexteDoux);
            note.style.marginTop = 10;
            cote.Add(note);
        }

        static void Dire(Atelier a, string texte, bool estErreur)
        {
            message = texte;
            erreur = estErreur;
            Sauvegardes.Stats.listesExportees++;
            Sauvegardes.EnregistrerStats();
            Succes.Debloquer("liste", a);
            a.RafraichirInterface();
        }

        static void Resume(VisualElement parent, string picto, string texte, Color couleur)
        {
            var l = Ui.Ligne();
            l.style.marginTop = 5;
            l.style.alignItems = Align.FlexStart;
            var dessin = Pictos.Creer(picto, 16, couleur);
            dessin.style.marginRight = 8;
            dessin.style.marginTop = 1;
            l.Add(dessin);
            var t = Ui.Paragraphe(texte, 13, couleur);
            t.style.flexGrow = 1;
            t.style.flexBasis = 0;
            l.Add(t);
            parent.Add(l);
        }

        static void Sortie(VisualElement parent, string picto, string libelle, bool permis, System.Action action)
        {
            var b = Ui.BoutonPicto(picto, libelle, action, false, 17);
            b.style.justifyContent = Justify.FlexStart;
            b.style.marginBottom = 6;
            b.SetEnabled(permis);
            parent.Add(b);
        }

        // Une ligne : vignette, famille, reference complete, prix, et un bouton pour chercher le produit en ligne.
        static VisualElement Ligne(LigneRecap l)
        {
            var ligne = Ui.Ligne();
            ligne.style.flexShrink = 0;
            ligne.style.backgroundColor = Ui.FondCarte;
            Ui.Remplissage(ligne, 10, 8);
            ligne.style.marginBottom = 6;
            Ui.Arrondir(ligne, 12);
            Ui.Border(ligne, 1, Ui.Trait);

            VisualElement image = l.piece != null ? Vignettes.Cadre(l.piece, 76, 57) : Ui.Pastille(l.picto, 57, Palette.Alpha(Palette.Accent, 0.12f), Palette.Accent);
            if (l.piece == null) image.style.marginLeft = image.style.marginRight = 9.5f;
            image.style.marginRight = l.piece != null ? 12 : 21.5f;
            ligne.Add(image);

            var textes = new VisualElement();
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            var haut = Ui.Ligne();
            var picto = Pictos.Creer(l.picto, 14, Palette.TexteDoux);
            picto.style.marginRight = 6;
            haut.Add(picto);
            haut.Add(Ui.TitreSection(l.famille));
            textes.Add(haut);
            var nom = Ui.Paragraphe(l.nom, 15, Palette.Texte, true);
            nom.style.marginTop = 2;
            textes.Add(nom);
            string detail = (string.IsNullOrEmpty(l.reference) ? "" : Tr.T("Réf. {0}", l.reference) + "  ·  ")
                + (l.piece != null ? l.piece.OrigineDuPrix() : Tr.T("Prix relevé le {0}", References.DateEnClair(l.date)) + (string.IsNullOrEmpty(l.marchand) ? "" : " · " + l.marchand));
            var sous = Ui.Paragraphe(detail, 12, Palette.TexteDoux);
            sous.style.marginTop = 1;
            textes.Add(sous);
            ligne.Add(textes);

            var prix = Ui.Texte(Tr.Prix(l.prix), 19, Palette.Or, true);
            prix.style.marginLeft = 12;
            prix.style.marginRight = 10;
            prix.style.flexShrink = 0;
            ligne.Add(prix);
            var chercher = Ui.BoutonPicto("lien", null, () => Recap.ChercherEnLigne(l.nom, l.reference), false, 16);
            chercher.tooltip = Tr.T("Chercher ce produit en ligne");
            ligne.Add(chercher);
            return ligne;
        }
    }
}
