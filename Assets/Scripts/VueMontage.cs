using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contenu de l'interface en mode Monter : etapes et finitions a gauche,
    // catalogue de l'emplacement choisi a droite, diagnostic en bas (VueDiagnostic).
    public static class VueMontage
    {
        static readonly int[] PaliersBudget = { 0, 1200, 1500, 1800, 2200, 2600, 3000, 3500, 4000, 5000, 6500, 8000, 12000 };

        public static void Remplir(InterfaceAtelier ui, Rapport rapport)
        {
            var atelier = ui.atelier;
            var config = atelier.Config;

            ui.aide.text = Tr.T("Glisser une pièce vers le PC  ·  Étiquette verte : faire le geste  ·  Glisser dans le vide : tourner  ·  Molette : zoomer  ·  E : vue éclatée  ·  Ctrl+Z : annuler");

            // ---- Gauche : etapes et gestes de finition
            ui.titreGauche.text = Tr.T("Étapes du montage");
            if (atelier.DefiCourant != null) ui.listeGauche.Add(VueDefi.Carte(ui));
            int numero = 1;
            bool facultatifAnnonce = false;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var emplacement = e;
                var piece = config.Obtenir(e);
                bool indispensable = Catalogue.Indispensable(e);
                bool accessible = config.PeutInstaller(e, out _);
                if (!indispensable && !facultatifAnnonce)
                {
                    var titre = Ui.Texte(Tr.T("En plus, si tu veux"), 14, Palette.TexteDoux, true);
                    Ui.Marges(titre, 8, 0, 4, 10);
                    ui.listeGauche.Add(titre);
                    facultatifAnnonce = true;
                }
                string detail = piece != null ? Tr.T(piece.nom)
                    : !accessible ? Tr.T("Pas encore accessible")
                    : e == Emplacement.Ecran ? Tr.T("Écran prêté par l'atelier")
                    : indispensable ? Tr.T("À choisir") : Tr.T("Aucun");
                ui.listeGauche.Add(Ui.LigneNumerotee(indispensable ? (numero++).ToString() : "+", Catalogue.Nom(e), detail,
                    atelier.Selection == e,
                    piece != null ? Palette.Valide : !accessible ? Palette.Etabli : indispensable ? Palette.Or : Palette.Panneau,
                    piece != null ? Palette.Valide : Palette.TexteDoux,
                    () => atelier.Selectionner(emplacement)));
                // Pendant une panne mystere, la liste des gestes donnerait la reponse : on la cache.
                if (!atelier.Panne.Actif)
                    foreach (var f in Finitions.Toutes)
                        if (Finitions.Etape(f) == e && config.Concerne(f)) ui.listeGauche.Add(LigneFinition(ui, f));
            }
            ui.piedGauche.Add(BlocBudget(config, rapport));

            // ---- Droite : catalogue de l'emplacement choisi
            var choix = atelier.Selection;
            ui.titreDroite.text = Catalogue.Nom(choix);
            ui.texteDroite.text = Catalogue.Role(choix);
            Outils(ui, choix);
            if (!config.PeutInstaller(choix, out string raison))
                ui.listeDroite.Add(Ui.Avertissement(raison, Palette.Attention));
            var pieces = FiltresCatalogue.Liste(choix, config, rapport.prixTotal, out int cachees);
            foreach (var piece in pieces)
                ui.listeDroite.Add(CartePiece(ui, piece, config.Obtenir(choix) == piece));
            if (cachees > 0)
                ui.listeDroite.Add(Ui.Paragraphe(Tr.T("{0} pièces masquées par les filtres.", cachees), 14, Palette.TexteDoux));

            if (FiltresCatalogue.Comparees.Count > 0)
            {
                ui.panneauFlottant.style.display = DisplayStyle.Flex;
                VueComparaison.Remplir(ui.panneauFlottant);
            }

            if (atelier.Panne.Actif) VueOutils.Panne(ui);
            else if (atelier.Reconnaissance.Actif) VueOutils.Reconnaitre(ui);
            else VueDiagnostic.Remplir(ui, rapport);
        }

        // Tri, marque et filtres du catalogue.
        static void Outils(InterfaceAtelier ui, Emplacement choix)
        {
            var config = ui.atelier.Config;
            var tri = Ui.Ligne();
            tri.style.flexWrap = Wrap.Wrap;
            tri.style.marginBottom = 4;
            var titre = Ui.Texte(Tr.T("Trier :"), 14, Palette.TexteDoux);
            titre.style.marginRight = 8;
            tri.Add(titre);
            void BoutonTri(string nom, TriCatalogue valeur)
            {
                var b = Ui.PetitBouton(nom, () => FiltresCatalogue.ChoisirTri(valeur), FiltresCatalogue.Tri == valeur);
                b.style.marginRight = 6;
                tri.Add(b);
            }
            BoutonTri(Tr.T("Conseillé"), TriCatalogue.Conseille);
            BoutonTri(Tr.T("Prix"), TriCatalogue.Prix);
            BoutonTri(Tr.T("Performance"), TriCatalogue.Performance);
            ui.outilsDroite.Add(tri);

            var marques = FiltresCatalogue.Marques(choix);
            if (marques.Count > 0)
            {
                var ligne = Ui.Ligne();
                ligne.style.flexWrap = Wrap.Wrap;
                ligne.style.marginBottom = 4;
                string actuelle = FiltresCatalogue.Marque(choix);
                var toutes = Ui.PetitBouton(Tr.T("Toutes les marques"), () => FiltresCatalogue.ChoisirMarque(choix, null), actuelle == null);
                Ui.Marges(toutes, 0, 6, 4, 0);
                ligne.Add(toutes);
                foreach (var m in marques)
                {
                    string marque = m;
                    var b = Ui.PetitBouton(marque, () => FiltresCatalogue.ChoisirMarque(choix, marque), actuelle == marque);
                    Ui.Marges(b, 0, 6, 4, 0);
                    ligne.Add(b);
                }
                ui.outilsDroite.Add(ligne);
            }

            var filtres = Ui.Ligne();
            filtres.style.flexWrap = Wrap.Wrap;
            filtres.style.marginBottom = 8;
            var compatibles = Ui.PetitBouton(Tr.T("Seulement ce qui rentre"), FiltresCatalogue.BasculerCompatibles, FiltresCatalogue.SeulementCompatibles);
            compatibles.style.marginRight = 6;
            filtres.Add(compatibles);
            if (config.Budget > 0)
                filtres.Add(Ui.PetitBouton(Tr.T("Seulement dans mon budget"), FiltresCatalogue.BasculerBudget, FiltresCatalogue.SeulementDansBudget));
            ui.outilsDroite.Add(filtres);
        }

        // Budget : aucun ou un palier, avec ce qu'il reste.
        static VisualElement BlocBudget(Configuration config, Rapport rapport)
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 8;
            bloc.style.paddingTop = 8;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Palette.Panneau;

            var ligne = Ui.Ligne();
            var titre = Ui.Texte(Tr.T("Budget"), 15, Palette.Texte, true);
            titre.style.flexGrow = 1;
            ligne.Add(titre);
            int index = Array.IndexOf(PaliersBudget, config.Budget);
            if (index < 0) index = 0;
            var moins = Ui.PetitBouton("-", () => config.DefinirBudget(PaliersBudget[Mathf.Max(0, index - 1)]));
            moins.SetEnabled(index > 0);
            var valeur = Ui.Texte(config.Budget > 0 ? Tr.Prix(config.Budget) : Tr.T("Libre"), 15, Palette.Or, true);
            valeur.style.width = 84;
            valeur.style.unityTextAlign = TextAnchor.MiddleCenter;
            var plus = Ui.PetitBouton("+", () => config.DefinirBudget(PaliersBudget[Mathf.Min(PaliersBudget.Length - 1, index + 1)]));
            plus.SetEnabled(index < PaliersBudget.Length - 1);
            ligne.Add(moins);
            ligne.Add(valeur);
            ligne.Add(plus);
            bloc.Add(ligne);

            if (config.Budget > 0)
            {
                int reste = config.Budget - rapport.prixTotal;
                bloc.Add(Ui.Texte(reste >= 0 ? Tr.T("Il reste {0}", Tr.Prix(reste)) : Tr.T("Dépassé de {0}", Tr.Prix(-reste)), 14, reste >= 0 ? Palette.Valide : Palette.Erreur, true));
            }
            return bloc;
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
            ligne.style.flexShrink = 0;   // une liste trop longue defile, ses lignes ne s'ecrasent pas
            ligne.style.paddingLeft = ligne.style.paddingRight = 8;
            ligne.style.paddingTop = ligne.style.paddingBottom = 4;
            Ui.Arrondir(ligne, 6);
            Color repos = possible ? Palette.Alpha(Palette.Valide, 0.16f) : Color.clear;
            ligne.style.backgroundColor = repos;
            if (possible)
            {
                Color survol = Palette.Alpha(Palette.Valide, 0.32f);
                ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = survol);
                ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
                ligne.RegisterCallback<FocusInEvent>(_ => ligne.style.backgroundColor = survol);
                ligne.RegisterCallback<FocusOutEvent>(_ => ligne.style.backgroundColor = repos);
            }
            else ligne.focusable = false;

            // Une forme par etat, en plus de la couleur : rond plein = fait, anneau = a faire, carre = manque.
            var marque = new VisualElement();
            marque.pickingMode = PickingMode.Ignore;
            marque.style.width = marque.style.height = 12;
            marque.style.marginRight = 8;
            marque.style.flexShrink = 0;
            Color couleur = manquee ? Palette.Erreur : Palette.Valide;
            if (faite) { marque.style.backgroundColor = couleur; Ui.Arrondir(marque, 6); }
            else if (manquee) marque.style.backgroundColor = couleur;
            else
            {
                Ui.Arrondir(marque, 6);
                marque.style.borderLeftWidth = marque.style.borderRightWidth = marque.style.borderTopWidth = marque.style.borderBottomWidth = 2;
                marque.style.borderLeftColor = marque.style.borderRightColor = marque.style.borderTopColor = marque.style.borderBottomColor = couleur;
            }
            ligne.Add(marque);

            string suffixe = faite ? "" : manquee ? Tr.T(" : oubliée") : Finitions.Facultative(f) ? (possible ? Tr.T(" : conseillé") : Tr.T(" : après les câbles")) : Tr.T(" : à faire");
            var texte = Ui.Paragraphe(Finitions.Nom(f) + suffixe, 13, faite ? Palette.TexteDoux : manquee ? Palette.Erreur : Palette.Texte, !faite);
            texte.pickingMode = PickingMode.Ignore;
            // La largeur est fixee avant la mesure : un texte sur deux lignes agrandit bien sa ligne.
            texte.style.flexGrow = 1;
            texte.style.flexBasis = 0;
            ligne.Add(texte);
            return ligne;
        }

        static VisualElement CartePiece(InterfaceAtelier ui, Piece piece, bool installee)
        {
            var atelier = ui.atelier;
            string refus = installee ? null : Diagnostic.RaisonRefus(atelier.Config, piece, atelier.Selection);
            var carte = Ui.Carte(installee ? Palette.Valide : refus != null ? Palette.Erreur : Color.clear);

            var enTete = new VisualElement();
            enTete.style.flexDirection = FlexDirection.Row;
            enTete.style.justifyContent = Justify.SpaceBetween;
            var nom = Ui.Paragraphe(Tr.T(piece.nom), 17, Palette.Texte, true);
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            nom.style.marginRight = 8;
            enTete.Add(nom);
            var prix = Ui.Texte(Tr.Prix(piece.prix), 17, Palette.Or, true);
            prix.style.flexShrink = 0;
            enTete.Add(prix);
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
            }
            else
            {
                var installer = Ui.Bouton(Tr.T("Installer"), () => atelier.Installer(piece), refus == null);
                installer.SetEnabled(refus == null);
                actions.Add(installer);
                var espace = new VisualElement();
                espace.style.flexGrow = 1;
                actions.Add(espace);
                // Attraper la carte (hors bouton) emporte la piece vers la vue 3D.
                carte.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 0 || evt.target is Button) return;
                    atelier.CommencerGlisser(piece);
                });
            }
            var comparer = Ui.PetitBouton(Tr.T("Comparer"), () => FiltresCatalogue.BasculerComparaison(piece), FiltresCatalogue.Comparees.Contains(piece));
            comparer.style.marginRight = installee ? 8 : 0;
            actions.Add(comparer);
            if (installee) actions.Add(Ui.Bouton(Tr.T("Retirer"), () => atelier.Retirer(atelier.Selection)));
            carte.Add(actions);
            return carte;
        }
    }
}
