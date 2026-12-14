using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Export et partage d'une configuration : section du menu de pause, et fiche affichee pour la photo.
    public static class VueExport
    {
        static string message;      // resultat du dernier export, affiche sous les boutons
        static bool messageErreur;

        public static void Oublier() => message = null;

        public static void Ajouter(VisualElement contenu, Atelier atelier, Action rafraichir)
        {
            if (atelier.Config.Nombre == 0) return;
            contenu.Add(InterfaceMenus.Intertitre(Tr.T("Exporter et partager")));
            string nom = Sauvegardes.NomPropose(atelier.Config);

            var boutons = Ui.Ligne();
            boutons.style.flexWrap = Wrap.Wrap;
            void Bouton(string libelle, Action action)
            {
                var b = Ui.Bouton(libelle, action);
                Ui.Marges(b, 0, 8, 6, 0);
                boutons.Add(b);
            }
            Bouton(Tr.T("Fiche en texte"), () =>
            {
                Dire(Tr.T("Fiche écrite : {0}", Export.EcrireFiche(nom, atelier.Config)), false);
                rafraichir();
            });
            Bouton(Tr.T("Fiche en image"), () => atelier.PhotographierFiche(nom));
            Bouton(Tr.T("Copier le code de partage"), () =>
            {
                GUIUtility.systemCopyBuffer = Export.Code(atelier.Config);
                Dire(Tr.T("Code copié : colle-le dans un message. Sur l'écran titre, colle-le dans « Ouvrir un montage partagé » puis clique « Ouvrir »."), false);
                rafraichir();
            });
            Bouton(Tr.T("Ouvrir le dossier des fiches"), () => Application.OpenURL("file:///" + Export.Dossier.Replace('\\', '/')));
            contenu.Add(boutons);

            var code = Ui.Paragraphe(Tr.T("Code de partage : {0}", Export.Code(atelier.Config)), 14, Palette.TexteDoux);
            code.selection.isSelectable = true;
            contenu.Add(code);
            if (!string.IsNullOrEmpty(message))
            {
                var m = Ui.Paragraphe(message, 15, messageErreur ? Palette.Erreur : Palette.Valide);
                m.style.marginTop = 6;
                contenu.Add(m);
            }
        }

        public static void Dire(string texte, bool erreur)
        {
            message = texte;
            messageErreur = erreur;
        }

        // Fiche recapitulative posee a gauche de l'ecran, le temps de la photo.
        public static VisualElement Fiche(string nom, Configuration c)
        {
            var rapport = Diagnostic.Analyser(c);
            var mesures = Mesures.Calculer(c);

            var fiche = Ui.Panneau();
            fiche.style.position = Position.Absolute;
            fiche.style.left = 40;
            fiche.style.top = 40;
            fiche.style.bottom = 40;
            fiche.style.width = 700;
            fiche.style.paddingLeft = fiche.style.paddingRight = 28;
            fiche.style.paddingTop = fiche.style.paddingBottom = 24;
            fiche.style.backgroundColor = Palette.Alpha(Palette.Ombre, 0.96f);

            fiche.Add(Ui.Texte("PC Architecte 5.0 · Édition Ultime", 18, Palette.Accent, true));
            fiche.Add(Ui.Paragraphe(nom, 40, Palette.Texte, true));
            var total = Ui.Ligne();
            total.style.marginTop = 4;
            total.style.marginBottom = 14;
            total.Add(Ui.Texte(Tr.Prix(rapport.prixTotal), 32, Palette.Or, true));
            var note = Ui.Texte((c.Objectif == Objectif.Gamer ? Tr.T("Aptitude au jeu") : Tr.T("Aptitude à l'IA")) + " : " + Tr.T("{0} sur 100", rapport.score), 20,
                rapport.Pret ? Palette.Valide : Palette.Attention, true);
            note.style.marginLeft = 24;
            total.Add(note);
            fiche.Add(total);

            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                if (p == null) continue;
                var ligne = Ui.Ligne();
                ligne.style.alignItems = Align.FlexStart;
                ligne.style.marginBottom = 7;
                var categorie = Ui.Texte(Catalogue.Nom(e), 15, Palette.TexteDoux);
                categorie.style.width = 150;
                categorie.style.flexShrink = 0;
                ligne.Add(categorie);
                var textes = Ui.Colonne();
                textes.style.flexGrow = 1;
                textes.Add(Ui.Paragraphe(p.nom, 17, Palette.Texte, true));
                textes.Add(Ui.Paragraphe(p.LigneSpecs(), 13, Palette.Accent));
                ligne.Add(textes);
                var prix = Ui.Texte(Tr.Prix(p.prix), 17, Palette.Or, true);
                prix.style.width = 90;
                prix.style.unityTextAlign = TextAnchor.UpperRight;
                prix.style.flexShrink = 0;
                ligne.Add(prix);
                fiche.Add(ligne);
            }

            var pied = new VisualElement();
            pied.style.marginTop = 10;
            pied.style.paddingTop = 10;
            pied.style.borderTopWidth = 1;
            pied.style.borderTopColor = Palette.Panneau;
            if (c.Objectif == Objectif.Gamer && mesures.jeux.Count > 1)
                pied.Add(Ui.Paragraphe(Tr.T("{0} : {1} images par seconde sur {2}", mesures.jeux[1].jeu, mesures.jeux[1].imagesAffichees, mesures.ecran.nom), 15, Palette.Texte));
            if (c.Objectif == Objectif.IA && mesures.ia.Count > 1 && mesures.ia[1].seCharge)
                pied.Add(Ui.Paragraphe(Tr.T("{0} ({1} Go)", mesures.ia[1].modele, 20) + " : " + Tr.T("{0} jetons/s", mesures.ia[1].jetonsParSeconde.ToString("0.#")), 15, Palette.Texte));
            pied.Add(Ui.Paragraphe(Tr.T("Bruit en charge") + " : " + Tr.T("{0} dB, {1}", Mathf.RoundToInt(mesures.bruitDb), Mesures.MotBruit(mesures.bruitDb))
                + "  ·  " + Tr.T("Tiré à la prise") + " : " + Tr.T("{0} W", mesures.wattsPrise)
                + "  ·  " + Tr.T("TCO 5 ans : {0}", Tr.Prix(Mathf.RoundToInt(mesures.energie.tco5Ans))), 15, Palette.Texte));
            if (mesures.goulot != null && mesures.goulot.equilibrePct > 0)
            {
                string ligneEq = Tr.T("Équilibre CPU/GPU : {0} %", mesures.goulot.equilibrePct)
                    + (c.Bios.EstOverclocke ? "  ·  " + Tr.T("Overclocking actif") : "");
                pied.Add(Ui.Paragraphe(ligneEq, 14, Palette.Accent));
            }
            pied.Add(Ui.Paragraphe(Tr.T("Code de partage : {0}", Export.Code(c)), 14, Palette.TexteDoux));
            pied.Add(Ui.Paragraphe(Tr.T("Prix et performances : ordres de grandeur, pas des relevés."), 13, Palette.TexteDoux));
            fiche.Add(pied);
            return fiche;
        }
    }
}
