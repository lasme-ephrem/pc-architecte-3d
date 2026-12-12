using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contenu de l'interface en mode Monter : etapes a gauche (une ligne par piece, gestes replies),
    // catalogue de l'emplacement choisi a droite (fiches avec vignette), diagnostic en bas (VueDiagnostic).
    public static class VueMontage
    {
        static readonly int[] PaliersBudget = { 0, 1200, 1500, 1800, 2200, 2600, 3000, 3500, 4000, 5000, 6500, 8000, 12000 };

        static string ficheOuverte;     // identifiant de la fiche du catalogue depliee (une seule a la fois)
        static string recherche = "";
        static Emplacement famille;
        static bool roleOuvert;         // explication de la famille de pieces depliee

        public static void Remplir(InterfaceAtelier ui, Rapport rapport)
        {
            var atelier = ui.atelier;
            var config = atelier.Config;

            ui.aide.text = Tr.T("Glisser une pièce vers le PC  ·  Étiquette verte : faire le geste  ·  Glisser dans le vide : tourner  ·  Molette : zoomer");

            // ---- Gauche : etapes et gestes de finition
            ui.titreGauche.text = Tr.T("Étapes du montage");
            Progression(ui, config);
            if (atelier.DefiCourant != null) ui.listeGauche.Add(VueDefi.Carte(ui));
            bool facultatifAnnonce = false;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                bool indispensable = Catalogue.Indispensable(e);
                if (!indispensable && !facultatifAnnonce)
                {
                    var titre = Ui.TitreSection(Tr.T("En plus, si tu veux"));
                    Ui.Marges(titre, 12, 0, 6, 8);
                    ui.listeGauche.Add(titre);
                    facultatifAnnonce = true;
                }
                // La seconde carte graphique ne se propose que si une premiere est montee.
                if (e == Emplacement.CarteGraphique2 && config.Obtenir(Emplacement.CarteGraphique) == null && config.Obtenir(e) == null) continue;
                bool choisi = atelier.Selection == e;
                ui.listeGauche.Add(LigneEtape(ui, e, choisi));
                // Pendant une panne mystere, la liste des gestes donnerait la reponse : on la cache.
                if (atelier.Panne.Actif) continue;
                foreach (var f in Finitions.Toutes)
                {
                    if (Finitions.Etape(f) != e || !config.Concerne(f)) continue;
                    // Etape choisie : tous ses gestes. Autres etapes : seulement ce qui reste a faire.
                    bool aMontrer = choisi || config.Disponible(f) || (!config.Faite(f) && !Finitions.Facultative(f));
                    if (aMontrer) ui.listeGauche.Add(LigneFinition(ui, f));
                }
            }
            ui.piedGauche.Add(BlocBudget(config, rapport));

            // ---- Droite : catalogue de l'emplacement choisi
            var choix = atelier.Selection;
            ui.titreDroite.text = Catalogue.Nom(choix);
            ui.pictoDroite.Clear();
            ui.pictoDroite.Add(Ui.Pastille(Pictos.De(choix), 40, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent));
            string role = Catalogue.Role(choix);
            int point = role.IndexOf(". ", StringComparison.Ordinal);
            ui.texteDroite.text = roleOuvert || point < 0 ? role : role.Substring(0, point + 1);
            Outils(ui, choix, point >= 0);
            if (famille != choix) { famille = choix; recherche = ""; }
            var barre = Ui.Ligne();
            barre.style.marginBottom = 10;
            var champ = InterfaceMenus.ChampTexte(recherche);
            champ.textEdition.placeholder = Tr.T("Modèle, marque ou référence");
            champ.style.fontSize = 14;
            champ.style.flexBasis = 0;
            barre.Add(champ);
            barre.Add(Ui.BoutonPicto("fermer", "", () => { champ.value = ""; champ.Focus(); }));
            ui.outilsDroite.Add(barre);
            var pieces = FiltresCatalogue.Liste(choix, config, rapport.prixTotal, out int cachees);
            void Resultats()
            {
                ui.listeDroite.Clear();
                if (!config.PeutInstaller(choix, out string raison))
                    ui.listeDroite.Add(Ui.Avertissement(raison, Palette.Attention));
                int trouves = 0;
                var mots = recherche.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var piece in pieces)
                {
                    if (!Correspond(piece, mots)) continue;
                    ui.listeDroite.Add(CartePiece(ui, piece, config.Obtenir(choix) == piece));
                    ++trouves;
                }
                if (trouves == 0)
                    ui.listeDroite.Add(Ui.Avertissement(Tr.T("Aucun résultat. Essaie un autre nom ou retire un filtre."), Palette.Attention));
                if (cachees > 0)
                    ui.listeDroite.Add(Ui.Paragraphe(Tr.T("{0} pièces masquées par les filtres.", cachees), 13, Palette.TexteDoux));
                var releve = Ui.Paragraphe(Tr.T("Prix indicatifs · France · {0}", References.DateEnClair())
                    + (References.PrixJoueur > 0 ? " " + Tr.T("{0} prix corrigés par ton fichier.", References.PrixJoueur) : ""), 12, Palette.TexteDoux);
                releve.style.marginTop = 4;
                ui.listeDroite.Add(releve);
            }
            champ.RegisterValueChangedCallback(evt =>
            {
                recherche = evt.newValue;
                Resultats();
                var liste = ui.listeDroite.GetFirstAncestorOfType<ScrollView>();
                if (liste != null) liste.scrollOffset = Vector2.zero;
            });
            Resultats();

            if (FiltresCatalogue.Comparees.Count > 0)
            {
                ui.panneauFlottant.style.display = DisplayStyle.Flex;
                VueComparaison.Remplir(ui.panneauFlottant);
            }

            if (atelier.Panne.Actif) VueOutils.Panne(ui);
            else if (atelier.Reconnaissance.Actif) VueOutils.Reconnaitre(ui);
            else VueDiagnostic.Remplir(ui, rapport);
        }

        public static bool Correspond(Piece piece, string[] mots)
        {
            if (mots.Length == 0) return true;
            string description = $"{piece.nom} {piece.genre} {piece.marque} {piece.reference}";
            foreach (string mot in mots)
                if (description.IndexOf(mot, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        // « 6 pièces sur 8 » et sa barre, sous le titre du panneau de gauche.
        static void Progression(InterfaceAtelier ui, Configuration config)
        {
            int faites = 0, total = 0;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                if (!Catalogue.Indispensable(e)) continue;
                total++;
                if (config.Obtenir(e) != null) faites++;
            }
            int gestes = config.FinitionsRestantes;
            var ligne = Ui.Ligne();
            ligne.style.marginTop = 6;
            var texte = Ui.Texte(faites < total ? Tr.T("{0} pièces sur {1}", faites, total) : gestes > 0 ? Tr.T("Pièces posées · {0} gestes à faire", gestes) : Tr.T("Montage terminé"), 13,
                faites == total && gestes == 0 ? Palette.Valide : Palette.TexteDoux, true);
            texte.style.marginRight = 10;
            texte.style.flexShrink = 0;
            ligne.Add(texte);
            var plein = Ui.Jauge(ligne, 6);
            plein.style.width = Length.Percent(100f * faites / Mathf.Max(1, total));
            plein.style.backgroundColor = faites == total && gestes == 0 ? Palette.Valide : Palette.Accent;
            ui.enteteGauche.Add(ligne);
        }

        // Une ligne par emplacement : pictogramme, famille, piece choisie, et une coche quand c'est fait.
        static VisualElement LigneEtape(InterfaceAtelier ui, Emplacement e, bool choisi)
        {
            var atelier = ui.atelier;
            var config = atelier.Config;
            var piece = config.Obtenir(e);
            bool indispensable = Catalogue.Indispensable(e);
            bool accessible = config.PeutInstaller(e, out _);

            var ligne = new Button(() => atelier.Selectionner(e));
            Ui.Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.flexShrink = 0;
            Ui.Remplissage(ligne, 8, indispensable ? 6 : 4);
            ligne.style.marginBottom = 2;
            Ui.Arrondir(ligne, 12);
            Ui.Douceur(ligne);
            Color repos = choisi ? Ui.FondCarte : Color.clear;
            ligne.style.backgroundColor = repos;
            Ui.Border(ligne, 1, choisi ? Palette.Alpha(Palette.Accent, 0.55f) : Color.clear);
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = Ui.FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
            ligne.RegisterCallback<FocusInEvent>(_ => ligne.style.backgroundColor = Ui.FondSurvol);
            ligne.RegisterCallback<FocusOutEvent>(_ => ligne.style.backgroundColor = repos);

            Color teinte = piece != null ? Palette.Valide : !accessible ? Palette.Alpha(Palette.TexteDoux, 0.5f) : choisi ? Palette.Accent : indispensable ? Palette.Or : Palette.TexteDoux;
            var pastille = Ui.Pastille(Pictos.De(e), indispensable ? 36 : 30, Palette.Alpha(teinte, 0.14f), teinte);
            pastille.style.marginRight = 10;
            ligne.Add(pastille);

            var textes = new VisualElement();
            textes.pickingMode = PickingMode.Ignore;
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.style.overflow = Overflow.Hidden;
            var nom = Ui.Texte(Catalogue.Nom(e), indispensable ? 15 : 14, accessible ? Palette.Texte : Palette.TexteDoux, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            string detail = piece != null ? piece.nom
                : !accessible ? Tr.T("Pas encore accessible")
                : e == Emplacement.Ecran ? Tr.T("Écran prêté par l'atelier")
                : indispensable ? Tr.T("À choisir") : Tr.T("Aucun");
            var sous = Ui.Texte(detail, 12, piece != null ? Palette.Alpha(Palette.Texte, 0.75f) : indispensable && accessible ? Palette.Or : Palette.TexteDoux);
            sous.pickingMode = PickingMode.Ignore;
            sous.style.whiteSpace = WhiteSpace.NoWrap;
            sous.style.overflow = Overflow.Hidden;
            sous.style.textOverflow = TextOverflow.Ellipsis;
            textes.Add(sous);
            ligne.Add(textes);

            if (piece != null)
            {
                var coche = Pictos.Creer("valide", 16, Palette.Valide);
                coche.style.marginLeft = 6;
                ligne.Add(coche);
            }
            else if (!accessible)
            {
                var cadenas = Pictos.Creer("cadenas", 14, Palette.Alpha(Palette.TexteDoux, 0.6f));
                cadenas.style.marginLeft = 6;
                ligne.Add(cadenas);
            }
            return ligne;
        }

        // Tri, marque et filtres du catalogue, sur une ligne.
        static void Outils(InterfaceAtelier ui, Emplacement choix, bool roleLong)
        {
            var config = ui.atelier.Config;
            var ligne = Ui.Ligne();
            ligne.style.flexWrap = Wrap.Wrap;
            ligne.style.marginBottom = 8;

            if (roleLong)
            {
                var plus = Lien(roleOuvert ? Tr.T("Réduire") : Tr.T("En savoir plus"), () => { roleOuvert = !roleOuvert; ui.Rafraichir(); });
                plus.style.marginBottom = 8;
                plus.style.alignSelf = Align.FlexStart;
                ui.outilsDroite.Add(plus);
            }

            var tri = Ui.Onglets(new[] { Tr.T("Conseillé"), Tr.T("Prix"), Tr.T("Performance") }, (int)FiltresCatalogue.Tri, i => FiltresCatalogue.ChoisirTri((TriCatalogue)i));
            tri.style.marginRight = 8;
            tri.style.marginBottom = 6;
            ligne.Add(tri);

            void Bascule(string nom, bool actif, Action action)
            {
                var b = Ui.PetitBouton(nom, action, actif);
                Ui.Remplissage(b, 11, 7);
                Ui.Marges(b, 0, 6, 6, 0);
                Ui.Arrondir(b, 20);
                ligne.Add(b);
            }
            Bascule(Tr.T("Compatibles"), FiltresCatalogue.SeulementCompatibles, FiltresCatalogue.BasculerCompatibles);
            if (config.Budget > 0) Bascule(Tr.T("Dans mon budget"), FiltresCatalogue.SeulementDansBudget, FiltresCatalogue.BasculerBudget);
            ui.outilsDroite.Add(ligne);

            // Les familles (Nvidia, AMD, Intel...) : seulement quand il y en a peu, sinon la ligne deborde.
            var marques = FiltresCatalogue.Marques(choix);
            if (marques.Count > 1 && marques.Count <= 5)
            {
                var familles = Ui.Ligne();
                familles.style.flexWrap = Wrap.Wrap;
                familles.style.marginBottom = 6;
                string actuelle = FiltresCatalogue.Marque(choix);
                void Famille(string nom, string valeur)
                {
                    var b = Ui.PetitBouton(nom, () => FiltresCatalogue.ChoisirMarque(choix, valeur), actuelle == valeur);
                    Ui.Marges(b, 0, 6, 4, 0);
                    Ui.Arrondir(b, 20);
                    familles.Add(b);
                }
                Famille(Tr.T("Toutes"), null);
                foreach (var m in marques) Famille(m, m);
                ui.outilsDroite.Add(familles);
            }
        }

        // Petit lien de texte (« En savoir plus », « Détails »).
        public static Button Lien(string texte, Action action)
        {
            var b = new Button(action) { text = texte };
            Ui.Nettoyer(b);
            b.style.fontSize = 13;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.color = Palette.Accent;
            Ui.Remplissage(b, 0, 2);
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.color = Palette.Texte);
            b.RegisterCallback<MouseLeaveEvent>(_ => b.style.color = Palette.Accent);
            return b;
        }

        // Budget : aucun ou un palier, avec ce qu'il reste.
        static VisualElement BlocBudget(Configuration config, Rapport rapport)
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 8;
            bloc.style.paddingTop = 10;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Ui.Trait;

            var ligne = Ui.Ligne();
            var picto = Pictos.Creer("prix", 16, Palette.Or);
            picto.style.marginRight = 8;
            ligne.Add(picto);
            var titre = Ui.Texte(Tr.T("Budget"), 14, Palette.Texte, true);
            titre.style.flexGrow = 1;
            ligne.Add(titre);
            int index = Array.IndexOf(PaliersBudget, config.Budget);
            if (index < 0) index = 0;
            var moins = Ui.BoutonPicto("moins", null, () => config.DefinirBudget(PaliersBudget[Mathf.Max(0, index - 1)]), false, 14);
            Ui.Remplissage(moins, 7, 7);
            moins.SetEnabled(index > 0);
            var valeur = Ui.Texte(config.Budget > 0 ? Tr.Prix(config.Budget) : Tr.T("Libre"), 15, Palette.Or, true);
            valeur.style.width = 84;
            valeur.style.unityTextAlign = TextAnchor.MiddleCenter;
            var plus = Ui.BoutonPicto("plus", null, () => config.DefinirBudget(PaliersBudget[Mathf.Min(PaliersBudget.Length - 1, index + 1)]), false, 14);
            Ui.Remplissage(plus, 7, 7);
            plus.SetEnabled(index < PaliersBudget.Length - 1);
            ligne.Add(moins);
            ligne.Add(valeur);
            ligne.Add(plus);
            bloc.Add(ligne);

            if (config.Budget > 0)
            {
                int reste = config.Budget - rapport.prixTotal;
                var etat = Ui.Texte(reste >= 0 ? Tr.T("Il reste {0}", Tr.Prix(reste)) : Tr.T("Dépassé de {0}", Tr.Prix(-reste)), 13, reste >= 0 ? Palette.Valide : Palette.Erreur, true);
                etat.style.marginTop = 4;
                bloc.Add(etat);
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
            ligne.style.marginLeft = 54;
            ligne.style.marginBottom = 2;
            ligne.style.flexShrink = 0;   // une liste trop longue defile, ses lignes ne s'ecrasent pas
            Ui.Remplissage(ligne, 8, 3);
            Ui.Arrondir(ligne, 8);
            Ui.Douceur(ligne);
            Color repos = possible ? Palette.Alpha(Palette.Valide, 0.13f) : Color.clear;
            ligne.style.backgroundColor = repos;
            if (possible)
            {
                Color survol = Palette.Alpha(Palette.Valide, 0.3f);
                ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = survol);
                ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
                ligne.RegisterCallback<FocusInEvent>(_ => ligne.style.backgroundColor = survol);
                ligne.RegisterCallback<FocusOutEvent>(_ => ligne.style.backgroundColor = repos);
            }
            else ligne.focusable = false;

            // Une forme par etat, en plus de la couleur : coche = fait, anneau = a faire, croix = manque.
            Color couleur = manquee ? Palette.Erreur : Palette.Valide;
            bool oubliee = manquee && f == Finition.PateThermique;
            VisualElement marque;
            if (faite) marque = Pictos.Creer("valide", 13, Palette.Alpha(couleur, 0.8f));
            else if (oubliee) marque = Pictos.Creer("fermer", 13, couleur);
            else
            {
                marque = new VisualElement();
                marque.pickingMode = PickingMode.Ignore;
                marque.style.width = marque.style.height = 11;
                marque.style.flexShrink = 0;
                Ui.Arrondir(marque, 6);
                Ui.Border(marque, 2, manquee ? Palette.Alpha(Palette.TexteDoux, 0.6f) : couleur);
            }
            marque.style.marginRight = 8;
            ligne.Add(marque);

            string suffixe = faite ? "" : oubliee ? Tr.T(" : oubliée") : manquee && Finitions.Facultative(f) ? Tr.T(" : après les câbles")
                : !manquee && Finitions.Facultative(f) ? Tr.T(" : conseillé") : "";
            var texte = Ui.Paragraphe(Finitions.Nom(f) + suffixe, 13, faite ? Palette.TexteDoux : oubliee ? Palette.Erreur : possible ? Palette.Texte : Palette.TexteDoux, possible);
            texte.pickingMode = PickingMode.Ignore;
            // La largeur est fixee avant la mesure : un texte sur deux lignes agrandit bien sa ligne.
            texte.style.flexGrow = 1;
            texte.style.flexBasis = 0;
            ligne.Add(texte);
            return ligne;
        }

        // Fiche d'une piece du catalogue : vignette, reference exacte, prix, caracteristiques cles, un bouton principal.
        static VisualElement CartePiece(InterfaceAtelier ui, Piece piece, bool installee)
        {
            var atelier = ui.atelier;
            string refus = installee ? null : Diagnostic.RaisonRefus(atelier.Config, piece, atelier.Selection);
            bool ouverte = ficheOuverte == piece.id;
            var carte = Ui.Carte(Color.clear);
            carte.style.flexShrink = 0;
            Ui.Douceur(carte);
            Color bordRepos = installee ? Palette.Alpha(Palette.Valide, 0.7f) : Ui.Trait;
            Ui.Border(carte, 1, bordRepos);
            carte.RegisterCallback<MouseEnterEvent>(_ => Ui.Border(carte, 1, installee ? Palette.Valide : Ui.TraitFort));
            carte.RegisterCallback<MouseLeaveEvent>(_ => Ui.Border(carte, 1, bordRepos));

            var haut = new VisualElement();
            haut.style.flexDirection = FlexDirection.Row;
            carte.Add(haut);
            var image = Vignettes.Cadre(piece, 92, 69);
            image.style.marginRight = 10;
            if (refus != null) image.style.opacity = 0.55f;
            haut.Add(image);

            var colonne = new VisualElement();
            colonne.style.flexGrow = 1;
            colonne.style.flexBasis = 0;
            haut.Add(colonne);
            var enTete = new VisualElement();
            enTete.style.flexDirection = FlexDirection.Row;
            enTete.style.alignItems = Align.FlexStart;
            var nom = Ui.Paragraphe(piece.nom, 15, refus != null ? Palette.TexteDoux : Palette.Texte, true);
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            nom.style.marginRight = 8;
            enTete.Add(nom);
            var prix = Ui.Texte(Tr.Prix(piece.prix), 17, Palette.Or, true);
            prix.style.flexShrink = 0;
            enTete.Add(prix);
            colonne.Add(enTete);
            // Le genre (« Tour moyenne aérée ») rappelle ce qu'est la piece sous sa reference commerciale.
            if (!string.IsNullOrEmpty(piece.produit) && piece.genre != piece.nom)
            {
                var genre = Ui.Paragraphe(piece.genre, 12, Palette.TexteDoux);
                genre.style.marginTop = 1;
                colonne.Add(genre);
            }
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 5;
            if (installee) puces.Add(Ui.Puce(Tr.T("Installée"), Palette.Valide, true));
            foreach (var p in piece.Puces()) puces.Add(Ui.Puce(p, Palette.Accent));
            colonne.Add(puces);

            if (refus != null)
            {
                var motif = Ui.Paragraphe(Tr.T("Ne rentre pas : ") + refus, 13, Palette.Erreur, true);
                motif.style.marginTop = 6;
                carte.Add(motif);
            }

            if (ouverte) carte.Add(Details(piece));

            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            if (installee) actions.Add(Ui.Bouton(Tr.T("Retirer"), () => atelier.Retirer(atelier.Selection)));
            else
            {
                var installer = Ui.Bouton(Tr.T("Installer"), () => atelier.Installer(piece), refus == null);
                installer.SetEnabled(refus == null);
                actions.Add(installer);
                // Attraper la carte (hors bouton) emporte la piece vers la vue 3D : la poignee le rappelle.
                carte.AddToClassList(Ui.Saisissable);
                if (refus == null)
                {
                    var poignee = Ui.Poignee(Tr.T("Glisser"));
                    poignee.style.marginLeft = 8;
                    actions.Add(poignee);
                }
                carte.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 0 || evt.target is Button) return;
                    atelier.CommencerGlisser(piece);
                });
            }
            actions.Add(Ui.Ressort());
            var details = Lien(ouverte ? Tr.T("Réduire") : Tr.T("Détails"), () => { ficheOuverte = ouverte ? null : piece.id; ui.Rafraichir(); });
            details.style.marginRight = 14;
            actions.Add(details);
            bool comparee = FiltresCatalogue.Comparees.Contains(piece);
            var comparer = Lien(comparee ? Tr.T("Comparée") : Tr.T("Comparer"), () => FiltresCatalogue.BasculerComparaison(piece));
            if (comparee) comparer.style.color = Palette.Valide;
            actions.Add(comparer);
            carte.Add(actions);
            return carte;
        }

        // Partie depliee d'une fiche : a quoi sert la piece, toute sa fiche technique, d'ou vient le prix.
        static VisualElement Details(Piece piece)
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 8;
            bloc.style.paddingTop = 8;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Ui.Trait;
            var resume = Ui.Paragraphe(Tr.T(piece.resume), 13, Palette.Alpha(Palette.Texte, 0.85f));
            resume.style.marginBottom = 6;
            bloc.Add(resume);
            foreach (var l in piece.Fiche())
            {
                var ligne = Ui.Ligne();
                ligne.style.alignItems = Align.FlexStart;
                ligne.style.marginTop = 2;
                var cle = Ui.Texte(l.nom, 13, Palette.TexteDoux);
                cle.style.width = 150;
                cle.style.flexShrink = 0;
                ligne.Add(cle);
                var valeur = Ui.Paragraphe(l.valeur, 13, Palette.Texte, true);
                valeur.style.flexGrow = 1;
                valeur.style.flexBasis = 0;
                ligne.Add(valeur);
                bloc.Add(ligne);
            }
            var origine = Ui.Paragraphe(piece.OrigineDuPrix(), 12, Palette.TexteDoux);
            origine.style.marginTop = 6;
            bloc.Add(origine);
            var chercher = Ui.BoutonPicto("lien", Tr.T("Voir les prix en ligne"), () => Recap.ChercherEnLigne(piece.nom, piece.reference), false, 15);
            chercher.style.alignSelf = Align.FlexStart;
            chercher.style.marginTop = 6;
            Ui.Remplissage(chercher, 10, 5);
            bloc.Add(chercher);
            return bloc;
        }
    }
}
