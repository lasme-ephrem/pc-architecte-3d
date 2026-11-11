using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contenu de l'interface en mode Monter : etapes et finitions a gauche,
    // catalogue de l'emplacement choisi a droite, diagnostic en bas.
    public static class VueMontage
    {
        public static void Remplir(InterfaceAtelier ui, Rapport rapport)
        {
            var atelier = ui.atelier;
            var config = atelier.Config;

            ui.aide.text = Tr.T("Glisser une pièce du catalogue vers le PC  ·  Clic sur une sphère verte : faire le geste  ·  Glisser dans le vide : tourner  ·  Molette : zoomer");

            // ---- Gauche : etapes et gestes de finition
            ui.titreGauche.text = Tr.T("Étapes du montage");
            int numero = 1;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var emplacement = e;
                var piece = config.Obtenir(e);
                bool accessible = config.PeutInstaller(e, out _);
                ui.listeGauche.Add(Ui.LigneNumerotee((numero++).ToString(), Catalogue.Nom(e),
                    piece != null ? Tr.T(piece.nom) : accessible ? Tr.T("À choisir") : Tr.T("Pas encore accessible"),
                    atelier.Selection == e,
                    piece != null ? Palette.Valide : accessible ? Palette.Or : Palette.Etabli,
                    piece != null ? Palette.Valide : Palette.TexteDoux,
                    () => atelier.Selectionner(emplacement)));
                foreach (var f in Finitions.Toutes)
                    if (Finitions.Etape(f) == e && config.Concerne(f)) ui.listeGauche.Add(LigneFinition(ui, f));
            }

            // ---- Droite : catalogue de l'emplacement choisi
            var choix = atelier.Selection;
            ui.titreDroite.text = Catalogue.Nom(choix);
            ui.texteDroite.text = Catalogue.Role(choix);
            if (!config.PeutInstaller(choix, out string raison))
                ui.listeDroite.Add(Ui.Avertissement(raison, Palette.Attention));
            foreach (var piece in Catalogue.Pour(choix))
                ui.listeDroite.Add(CartePiece(ui, piece, config.Obtenir(choix) == piece));

            // ---- Bas : diagnostic
            ui.titreBas.text = Tr.T("Diagnostic");
            ui.titreScore.text = config.Objectif == Objectif.Gamer ? Tr.T("Aptitude au jeu") : Tr.T("Aptitude à l'IA");
            ui.texteScore.text = Tr.T("{0} / 100", rapport.score);
            ui.barreScore.style.width = Length.Percent(rapport.score);
            ui.barreScore.style.backgroundColor = rapport.erreurs > 0 ? Palette.Erreur : rapport.score >= 70 ? Palette.Valide : rapport.score >= 40 ? Palette.Attention : Palette.Accent;
            var alim = config.Obtenir(Emplacement.Alimentation);
            ui.infoBas.text = Tr.T("Consommation en charge : {0} W", rapport.consommation) + (alim != null ? "  ·  " + Tr.T("Alimentation : {0} W", alim.puissanceW) : "");
            foreach (var m in rapport.messages)
            {
                string prefixe = m.niveau == Niveau.Erreur ? Tr.T("Bloquant : ") : m.niveau == Niveau.Attention ? Tr.T("Attention : ") : "";
                ui.listeBas.Add(Ui.LignePoint(prefixe + m.texte, InterfaceAtelier.Couleur(m.niveau), m.niveau == Niveau.Conseil ? Palette.TexteDoux : Palette.Texte));
            }
        }

        // Un geste de finition sous son etape : a faire (cliquable), fait, ou manque.
        static VisualElement LigneFinition(InterfaceAtelier ui, Finition f)
        {
            var config = ui.atelier.Config;
            bool faite = config.Faite(f);
            bool possible = config.Disponible(f);
            bool manquee = !faite && !possible;   // la pate thermique, une fois le refroidisseur pose

            var ligne = new Button(() => ui.atelier.Faire(f));
            Ui.Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.marginLeft = 46;
            ligne.style.marginBottom = 3;
            ligne.style.paddingLeft = ligne.style.paddingRight = 8;
            ligne.style.paddingTop = ligne.style.paddingBottom = 4;
            Ui.Arrondir(ligne, 6);
            Color repos = possible ? Palette.Alpha(Palette.Valide, 0.16f) : Color.clear;
            ligne.style.backgroundColor = repos;
            if (possible)
            {
                ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = Palette.Alpha(Palette.Valide, 0.32f));
                ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
            }
            ligne.tooltip = Finitions.Role(f);

            // Une forme par etat, en plus de la couleur : rond plein = fait, anneau = a faire, carre = manque.
            var marque = new VisualElement();
            marque.pickingMode = PickingMode.Ignore;
            marque.style.width = marque.style.height = 12;
            marque.style.marginRight = 8;
            marque.style.flexShrink = 0;
            Color couleur = faite ? Palette.Valide : manquee ? Palette.Erreur : Palette.Valide;
            if (faite) { marque.style.backgroundColor = couleur; Ui.Arrondir(marque, 6); }
            else if (manquee) marque.style.backgroundColor = couleur;
            else
            {
                Ui.Arrondir(marque, 6);
                marque.style.borderLeftWidth = marque.style.borderRightWidth = marque.style.borderTopWidth = marque.style.borderBottomWidth = 2;
                marque.style.borderLeftColor = marque.style.borderRightColor = marque.style.borderTopColor = marque.style.borderBottomColor = couleur;
            }
            ligne.Add(marque);

            string suffixe = faite ? "" : manquee ? Tr.T(" : oubliée") : Tr.T(" : à faire");
            var texte = Ui.Paragraphe(Finitions.Nom(f) + suffixe, 13, faite ? Palette.TexteDoux : manquee ? Palette.Erreur : Palette.Texte, !faite);
            texte.pickingMode = PickingMode.Ignore;
            ligne.Add(texte);
            return ligne;
        }

        static VisualElement CartePiece(InterfaceAtelier ui, Piece piece, bool installee)
        {
            var atelier = ui.atelier;
            string refus = installee ? null : Diagnostic.RaisonRefus(atelier.Config, piece);
            var carte = Ui.Carte(installee ? Palette.Valide : refus != null ? Palette.Erreur : Color.clear);

            var enTete = new VisualElement();
            enTete.style.flexDirection = FlexDirection.Row;
            enTete.style.justifyContent = Justify.SpaceBetween;
            var nom = Ui.Paragraphe(Tr.T(piece.nom), 17, Palette.Texte, true);
            enTete.Add(nom);
            enTete.Add(Ui.Texte(Tr.Prix(piece.prix), 17, Palette.Or, true));
            carte.Add(enTete);

            var specs = Ui.Paragraphe(piece.LigneSpecs(), 14, Palette.Accent);
            specs.style.marginTop = 2;
            carte.Add(specs);
            var resume = Ui.Paragraphe(Tr.T(piece.resume), 14, Palette.TexteDoux);
            resume.style.marginTop = 4;
            carte.Add(resume);
            if (refus != null)
            {
                var motif = Ui.Paragraphe(Tr.T("Ne rentre pas : ") + refus, 14, Palette.Erreur, true);
                motif.style.marginTop = 4;
                carte.Add(motif);
            }

            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            if (installee)
            {
                var etat = Ui.Texte(Tr.T("Installée"), 15, Palette.Valide, true);
                etat.style.flexGrow = 1;
                actions.Add(etat);
                actions.Add(Ui.Bouton(Tr.T("Retirer"), () => atelier.Retirer(piece.emplacement)));
            }
            else
            {
                var installer = Ui.Bouton(Tr.T("Installer"), () => atelier.Installer(piece), refus == null);
                installer.SetEnabled(refus == null);
                actions.Add(installer);
                // Attraper la carte (hors bouton) emporte la piece vers la vue 3D.
                carte.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 0 || evt.target is Button) return;
                    atelier.CommencerGlisser(piece);
                });
            }
            carte.Add(actions);
            return carte;
        }
    }
}
