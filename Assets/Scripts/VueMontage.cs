using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contenu V5 en mode Monter :
    // - Gauche : progression + bouton "Tout finaliser" (mode libre) + mini-carte Commande Client ou Defi + etapes & gestes + budget
    // - Droite : catalogue enrichi avec tri Perf/€, filtres profils (Blanc, Compact, Silencieux, Panoramique), recherche,
    //            fiches visuelles et panneau "Inspecter" avec apercu live ΔFPS / ΔWatts / ΔScore avant installation !
    public static class VueMontage
    {
        static readonly int[] PaliersBudget = { 0, 1200, 1500, 1800, 2200, 2600, 3000, 3500, 4000, 5000, 6500, 8000, 12000 };

        static string ficheOuverte;
        static string recherche = "";
        static Emplacement famille;
        static bool roleOuvert;

        // Reinitialise les filtres qui masqueraient la piece conseillee par le Guide.
        public static void PreparerCataloguePourGuide(Emplacement e, string pieceId)
        {
            famille = e;
            recherche = "";
            FiltresCatalogue.ChoisirMarque(e, null);
            if (!string.IsNullOrEmpty(FiltresCatalogue.ProfilFiltre))
                FiltresCatalogue.BasculerProfil(FiltresCatalogue.ProfilFiltre);
            if (!string.IsNullOrEmpty(pieceId))
                ficheOuverte = pieceId;
        }

        public static void Remplir(InterfaceAtelier ui, Rapport rapport)
        {
            var atelier = ui.atelier;
            var config = atelier.Config;

            ui.aide.text = Tr.T("Glisser une pièce vers le PC  ·  Étiquette verte : geste  ·  T : Vision IR  ·  G : Studio RGB  ·  F1-F6 : caméras");

            // ---- Gauche : etapes, commande Carriere / Defi et gestes de finition
            ui.titreGauche.text = Tr.T("Étapes du montage");
            Progression(ui, config);
            if (atelier.CommandeCourante != null) ui.listeGauche.Add(VueCarriere.CarteSuivi(ui));
            if (atelier.DefiCourant != null) ui.listeGauche.Add(VueDefi.Carte(ui));
            bool facultatifAnnonce = false;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                bool indispensable = Catalogue.Indispensable(e);
                if (!indispensable && !facultatifAnnonce)
                {
                    var titre = Ui.TitreSection(Tr.T("En plus, si tu veux"));
                    Ui.Marges(titre, 10, 0, 5, 6);
                    ui.listeGauche.Add(titre);
                    facultatifAnnonce = true;
                }
                if (e == Emplacement.CarteGraphique2 && config.Obtenir(Emplacement.CarteGraphique) == null && config.Obtenir(e) == null) continue;
                bool choisi = atelier.Selection == e;
                ui.listeGauche.Add(LigneEtape(ui, e, choisi));
                if (atelier.Panne.Actif) continue;
                foreach (var f in Finitions.Toutes)
                {
                    if (Finitions.Etape(f) != e || !config.Concerne(f)) continue;
                    bool aMontrer = choisi || config.Disponible(f) || (!config.Faite(f) && !Finitions.Facultative(f));
                    if (aMontrer) ui.listeGauche.Add(LigneFinition(ui, f));
                }
            }
            ui.piedGauche.Add(BlocBudget(config, rapport));

            // ---- Droite : catalogue de l'emplacement choisi
            var choix = atelier.Selection;
            ui.titreDroite.text = Catalogue.Nom(choix);
            ui.pictoDroite.Clear();
            ui.pictoDroite.Add(Ui.Pastille(Pictos.De(choix), 38, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent));
            string role = Catalogue.Role(choix);
            int point = role.IndexOf(". ", StringComparison.Ordinal);
            ui.texteDroite.text = roleOuvert || point < 0 ? role : role.Substring(0, point + 1);
            Outils(ui, choix, point >= 0);
            if (famille != choix) { famille = choix; recherche = ""; }

            var barre = Ui.Ligne();
            barre.style.marginBottom = 8;
            var champ = InterfaceMenus.ChampTexte(recherche);
            champ.textEdition.placeholder = Tr.T("Modèle, marque ou référence");
            champ.style.fontSize = 13;
            champ.style.flexBasis = 0;
            barre.Add(champ);
            var effacer = Ui.BoutonPicto("fermer", null, () => { champ.value = ""; champ.Focus(); }, false, 14);
            Ui.Remplissage(effacer, 7, 7);
            barre.Add(effacer);
            ui.outilsDroite.Add(barre);

            var pieces = FiltresCatalogue.Liste(choix, config, rapport.prixTotal, out int cachees);
            string idGuide = atelier.Tutoriel.Actif && atelier.Tutoriel.EmplacementCourant == choix ? atelier.Tutoriel.PieceConseilleeId : null;
            if (!string.IsNullOrEmpty(idGuide))
            {
                int idxGuide = pieces.FindIndex(p => p.id == idGuide);
                if (idxGuide > 0)
                {
                    var recommandee = pieces[idxGuide];
                    pieces.RemoveAt(idxGuide);
                    pieces.Insert(0, recommandee);
                }
            }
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
                    ui.listeDroite.Add(CartePiece(ui, piece, config.Obtenir(choix) == piece, piece.id == idGuide));
                    ++trouves;
                }
                if (trouves == 0)
                    ui.listeDroite.Add(Ui.Avertissement(Tr.T("Aucun résultat. Essaie un autre nom ou retire un filtre."), Palette.Attention));
                if (cachees > 0)
                    ui.listeDroite.Add(Ui.Paragraphe(Tr.T("{0} pièces masquées par les filtres.", cachees), 12, Palette.TexteDoux));
                var releve = Ui.Paragraphe(Tr.T("Prix indicatifs · France · {0}", References.DateEnClair())
                    + (References.PrixJoueur > 0 ? " " + Tr.T("{0} prix corrigés par ton fichier.", References.PrixJoueur) : ""), 11, Palette.TexteDiscret);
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
            string description = $"{piece.nom} {piece.genre} {piece.marque} {piece.reference} {piece.architecture} {piece.profilEsthetique}";
            foreach (string mot in mots)
                if (description.IndexOf(mot, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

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
            ligne.style.marginTop = 5;
            var texte = Ui.Texte(faites < total ? Tr.T("{0} / {1} pièces", faites, total) : gestes > 0 ? Tr.T("Pièces OK · {0} gestes", gestes) : Tr.T("Montage terminé"), 12,
                faites == total && gestes == 0 ? Palette.Valide : Palette.TexteDoux, true);
            texte.style.marginRight = 8;
            texte.style.flexShrink = 0;
            ligne.Add(texte);
            var barre = Ui.BarreJauge(faites / (float)Mathf.Max(1, total),
                faites == total && gestes == 0 ? Palette.Valide : Palette.Accent,
                faites == total && gestes == 0 ? Palette.Valide : Ui.AccentB, 6);
            barre.style.flexGrow = 1;
            ligne.Add(barre);
            ui.enteteGauche.Add(ligne);

            // Bouton rapide « Tout finaliser » en mode libre (preserve les gestes manuels si le joueur prefere!)
            bool peutFinaliser = !ui.atelier.Panne.Actif && !ui.atelier.Tutoriel.Actif && gestes > 0 && !config.PateOubliee;
            if (peutFinaliser)
            {
                var fin = Ui.BoutonPicto("valide", Tr.T("Tout finaliser ({0})", gestes), ui.atelier.ToutFinaliser, false, 13);
                Ui.Remplissage(fin, 9, 4);
                fin.style.marginTop = 6;
                fin.style.alignSelf = Align.FlexStart;
                ui.enteteGauche.Add(fin);
            }
        }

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
            Ui.Remplissage(ligne, 7, indispensable ? 5 : 4);
            ligne.style.marginBottom = 2;
            Ui.Arrondir(ligne, 10);
            Ui.Douceur(ligne);
            Color repos = choisi ? Ui.FondCarte : Color.clear;
            ligne.style.backgroundColor = repos;
            Ui.Border(ligne, 1, choisi ? Palette.Alpha(Palette.Accent, 0.58f) : Color.clear);
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = Ui.FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
            ligne.RegisterCallback<FocusInEvent>(_ => ligne.style.backgroundColor = Ui.FondSurvol);
            ligne.RegisterCallback<FocusOutEvent>(_ => ligne.style.backgroundColor = repos);

            Color teinte = piece != null ? Palette.Valide : !accessible ? Palette.Alpha(Palette.TexteDoux, 0.5f) : choisi ? Palette.Accent : indispensable ? Palette.OrAccent : Palette.TexteDoux;
            var pastille = Ui.Pastille(Pictos.De(e), indispensable ? 32 : 28, Palette.Alpha(teinte, 0.14f), teinte);
            pastille.style.marginRight = 9;
            ligne.Add(pastille);

            var textes = new VisualElement { pickingMode = PickingMode.Ignore };
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.style.overflow = Overflow.Hidden;
            var nom = Ui.Texte(Catalogue.Nom(e), indispensable ? 14 : 13, accessible ? Palette.Texte : Palette.TexteDoux, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            string detail = piece != null ? piece.nom
                : !accessible ? Tr.T("Pas encore accessible")
                : e == Emplacement.Ecran ? Tr.T("Écran prêté par l'atelier")
                : indispensable ? Tr.T("À choisir") : Tr.T("Aucun");
            var sous = Ui.EllipsisPropre(Ui.Texte(detail, 11, piece != null ? Palette.Alpha(Palette.Texte, 0.76f) : indispensable && accessible ? Palette.OrAccent : Palette.TexteDoux));
            sous.pickingMode = PickingMode.Ignore;
            textes.Add(sous);
            ligne.Add(textes);

            if (piece != null)
            {
                var coche = Pictos.Creer("valide", 15, Palette.Valide);
                coche.style.marginLeft = 5;
                ligne.Add(coche);
            }
            else if (!accessible)
            {
                var cadenas = Pictos.Creer("cadenas", 13, Palette.Alpha(Palette.TexteDoux, 0.55f));
                cadenas.style.marginLeft = 5;
                ligne.Add(cadenas);
            }
            return ligne;
        }

        // Tri (dont Perf/€), filtres compatibilite/budget et filtres profils V5 (Blanc, Compact, Silencieux, Panoramique).
        static void Outils(InterfaceAtelier ui, Emplacement choix, bool roleLong)
        {
            var config = ui.atelier.Config;
            if (roleLong)
            {
                var plus = Lien(roleOuvert ? Tr.T("Réduire") : Tr.T("En savoir plus"), () => { roleOuvert = !roleOuvert; ui.Rafraichir(); });
                plus.style.marginBottom = 6;
                plus.style.alignSelf = Align.FlexStart;
                ui.outilsDroite.Add(plus);
            }

            var tri = Ui.Onglets(new[] { Tr.T("Conseillé"), Tr.T("Prix"), Tr.T("Perf"), Tr.T("Perf/€") }, (int)FiltresCatalogue.Tri, i => FiltresCatalogue.ChoisirTri((TriCatalogue)i));
            tri.style.marginBottom = 6;
            ui.outilsDroite.Add(tri);

            var filtres = Ui.Ligne();
            filtres.style.flexWrap = Wrap.Wrap;
            filtres.style.marginBottom = 5;
            void Bascule(string nom, bool actif, Action action)
            {
                var b = Ui.PetitBouton(nom, action, actif);
                Ui.Remplissage(b, 9, 5);
                Ui.Marges(b, 0, 5, 4, 0);
                Ui.Arrondir(b, 16);
                filtres.Add(b);
            }
            Bascule(Tr.T("Compatibles"), FiltresCatalogue.SeulementCompatibles, FiltresCatalogue.BasculerCompatibles);
            if (config.Budget > 0) Bascule(Tr.T("Budget"), FiltresCatalogue.SeulementDansBudget, FiltresCatalogue.BasculerBudget);
            Bascule(Tr.T("Blanc"), FiltresCatalogue.ProfilFiltre == "blanc", () => FiltresCatalogue.BasculerProfil("blanc"));
            Bascule(Tr.T("Compact"), FiltresCatalogue.ProfilFiltre == "compact", () => FiltresCatalogue.BasculerProfil("compact"));
            Bascule(Tr.T("Silencieux"), FiltresCatalogue.ProfilFiltre == "silencieux", () => FiltresCatalogue.BasculerProfil("silencieux"));
            if (choix == Emplacement.Boitier)
                Bascule(Tr.T("Panoramique"), FiltresCatalogue.ProfilFiltre == "panoramique", () => FiltresCatalogue.BasculerProfil("panoramique"));
            ui.outilsDroite.Add(filtres);

            var marques = FiltresCatalogue.Marques(choix);
            if (marques.Count > 1 && marques.Count <= 5)
            {
                var familles = Ui.Ligne();
                familles.style.flexWrap = Wrap.Wrap;
                familles.style.marginBottom = 5;
                string actuelle = FiltresCatalogue.Marque(choix);
                void Famille(string nom, string valeur)
                {
                    var b = Ui.PetitBouton(nom, () => FiltresCatalogue.ChoisirMarque(choix, valeur), actuelle == valeur);
                    Ui.Remplissage(b, 9, 4);
                    Ui.Marges(b, 0, 5, 4, 0);
                    Ui.Arrondir(b, 16);
                    familles.Add(b);
                }
                Famille(Tr.T("Toutes"), null);
                foreach (var m in marques) Famille(m, m);
                ui.outilsDroite.Add(familles);
            }
        }

        public static Button Lien(string texte, Action action)
        {
            var b = new Button(action) { text = texte };
            Ui.Nettoyer(b);
            b.style.fontSize = 12;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.color = Palette.Accent;
            Ui.Remplissage(b, 0, 2);
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.color = Palette.Texte);
            b.RegisterCallback<MouseLeaveEvent>(_ => b.style.color = Palette.Accent);
            return b;
        }

        static VisualElement BlocBudget(Configuration config, Rapport rapport)
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 8;
            bloc.style.paddingTop = 9;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Ui.Trait;

            var ligne = Ui.Ligne();
            var picto = Pictos.Creer("prix", 15, Palette.OrAccent);
            picto.style.marginRight = 7;
            ligne.Add(picto);
            var titre = Ui.Texte(Tr.T("Budget"), 13, Palette.Texte, true);
            titre.style.flexGrow = 1;
            ligne.Add(titre);
            int index = Array.IndexOf(PaliersBudget, config.Budget);
            if (index < 0) index = 0;
            var moins = Ui.BoutonPicto("moins", null, () => config.DefinirBudget(PaliersBudget[Mathf.Max(0, index - 1)]), false, 13);
            Ui.Remplissage(moins, 6, 6);
            moins.SetEnabled(index > 0);
            var valeur = Ui.Texte(config.Budget > 0 ? Tr.Prix(config.Budget) : Tr.T("Libre"), 14, Palette.OrAccent, true);
            valeur.style.width = 76;
            valeur.style.unityTextAlign = TextAnchor.MiddleCenter;
            var plus = Ui.BoutonPicto("plus", null, () => config.DefinirBudget(PaliersBudget[Mathf.Min(PaliersBudget.Length - 1, index + 1)]), false, 13);
            Ui.Remplissage(plus, 6, 6);
            plus.SetEnabled(index < PaliersBudget.Length - 1);
            ligne.Add(moins);
            ligne.Add(valeur);
            ligne.Add(plus);
            bloc.Add(ligne);

            if (config.Budget > 0)
            {
                int reste = config.Budget - rapport.prixTotal;
                float part = Mathf.Clamp01(rapport.prixTotal / (float)config.Budget);
                var barre = Ui.BarreJauge(part, reste >= 0 ? Palette.Valide : Palette.Erreur, reste >= 0 ? Palette.OrAccent : Palette.Erreur, 5);
                barre.style.marginTop = 5;
                bloc.Add(barre);
                var etat = Ui.Texte(reste >= 0 ? Tr.T("Il reste {0}", Tr.Prix(reste)) : Tr.T("Dépassé de {0}", Tr.Prix(-reste)), 12, reste >= 0 ? Palette.Valide : Palette.Erreur, true);
                etat.style.marginTop = 3;
                bloc.Add(etat);
            }
            return bloc;
        }

        static VisualElement LigneFinition(InterfaceAtelier ui, Finition f)
        {
            var config = ui.atelier.Config;
            bool faite = config.Faite(f);
            bool possible = config.Disponible(f);
            bool manquee = !faite && !possible;

            var ligne = new Button(() => ui.atelier.Faire(f));
            Ui.Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.marginLeft = 46;
            ligne.style.marginBottom = 2;
            ligne.style.flexShrink = 0;
            Ui.Remplissage(ligne, 7, 3);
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

            Color couleur = manquee ? Palette.Erreur : Palette.Valide;
            bool oubliee = manquee && f == Finition.PateThermique;
            VisualElement marque;
            if (faite) marque = Pictos.Creer("valide", 12, Palette.Alpha(couleur, 0.8f));
            else if (oubliee) marque = Pictos.Creer("fermer", 12, couleur);
            else
            {
                marque = new VisualElement { pickingMode = PickingMode.Ignore };
                marque.style.width = marque.style.height = 10;
                marque.style.flexShrink = 0;
                Ui.Arrondir(marque, 5);
                Ui.Border(marque, 2, manquee ? Palette.Alpha(Palette.TexteDoux, 0.6f) : couleur);
            }
            marque.style.marginRight = 7;
            ligne.Add(marque);

            string suffixe = faite ? "" : oubliee ? Tr.T(" : oubliée") : manquee && Finitions.Facultative(f) ? Tr.T(" : après les câbles")
                : !manquee && Finitions.Facultative(f) ? Tr.T(" : conseillé") : "";
            var texte = Ui.SansTroncature(Ui.Paragraphe(Finitions.Nom(f) + suffixe, 12, faite ? Palette.TexteDoux : oubliee ? Palette.Erreur : possible ? Palette.Texte : Palette.TexteDoux, possible));
            texte.pickingMode = PickingMode.Ignore;
            texte.style.flexGrow = 1;
            texte.style.flexBasis = 0;
            ligne.Add(texte);
            return ligne;
        }

        static bool EstDansBouton(VisualElement cible, VisualElement limite)
        {
            for (var x = cible; x != null && x != limite; x = x.parent)
                if (x is Button) return true;
            return false;
        }

        // Fiche produit V5 : vignette, prix + badge Perf/€, pilules spec/style, et tiroir "Inspecter" avec apercu delta live !
        static VisualElement CartePiece(InterfaceAtelier ui, Piece piece, bool installee, bool conseilGuide = false)
        {
            var atelier = ui.atelier;
            string refus = installee ? null : Diagnostic.RaisonRefus(atelier.Config, piece, atelier.Selection);
            bool ouverte = ficheOuverte == piece.id;
            Color? bordHaut = installee ? Palette.Valide : conseilGuide ? Palette.OrAccent : (Color?)null;
            var carte = Ui.CarteVitree(bordHaut, !installee && refus == null);
            carte.style.flexShrink = 0;
            carte.style.marginBottom = 8;
            if (conseilGuide && !installee) Ui.Border(carte, 1, Palette.Alpha(Palette.OrAccent, 0.72f));

            var haut = new VisualElement();
            haut.style.flexDirection = FlexDirection.Row;
            carte.Add(haut);
            var image = Vignettes.Cadre(piece, 86, 64);
            image.style.marginRight = 10;
            if (refus != null) image.style.opacity = 0.5f;
            haut.Add(image);

            var colonne = new VisualElement();
            colonne.style.flexGrow = 1;
            colonne.style.flexBasis = 0;
            haut.Add(colonne);

            var enTete = new VisualElement();
            enTete.style.flexDirection = FlexDirection.Row;
            enTete.style.alignItems = Align.FlexStart;
            var nom = Ui.SansTroncature(Ui.Paragraphe(piece.nom, 14, refus != null ? Palette.TexteDoux : Palette.Texte, true));
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            nom.style.marginRight = 6;
            enTete.Add(nom);

            var blocPrix = new VisualElement();
            blocPrix.style.alignItems = Align.FlexEnd;
            blocPrix.style.flexShrink = 0;
            blocPrix.Add(Ui.Texte(Tr.Prix(piece.prix), 16, Palette.OrAccent, true));
            if (piece.emplacement == Emplacement.Processeur || piece.emplacement == Emplacement.CarteGraphique)
            {
                float ratio = piece.RatioPerfPrix(atelier.Config.Objectif);
                if (ratio > 0f) blocPrix.Add(Ui.Texte(Tr.T("{0} pts/100€", ratio.ToString("0.0")), 10, Palette.Accent));
            }
            enTete.Add(blocPrix);
            colonne.Add(enTete);

            if (!string.IsNullOrEmpty(piece.produit) && piece.genre != piece.nom)
            {
                var genre = Ui.SansTroncature(Ui.Paragraphe(piece.genre, 11, Palette.TexteDoux));
                genre.style.marginTop = 1;
                colonne.Add(genre);
            }

            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 4;
            if (conseilGuide && !installee) puces.Add(Ui.Puce(Tr.T("Conseillé par le Guide"), Palette.OrAccent, true));
            if (installee) puces.Add(Ui.Puce(Tr.T("Installée"), Palette.Valide, true));
            foreach (var p in piece.Puces()) puces.Add(Ui.Puce(p, Palette.Accent));
            if (piece.atx31) puces.Add(Ui.Puce("ATX 3.1", Palette.Valide));
            if (piece.EstBlanc) puces.Add(Ui.Puce(Tr.T("Blanc"), Palette.TexteDoux));
            if (piece.EstPanoramique) puces.Add(Ui.Puce(Tr.T("Panoramique"), Palette.AccentIA));
            colonne.Add(puces);

            if (refus != null)
            {
                var motif = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Ne rentre pas : ") + refus, 12, Palette.Erreur, true));
                motif.style.marginTop = 5;
                carte.Add(motif);
            }

            if (ouverte) carte.Add(Details(ui, piece, installee));

            var actions = Ui.Ligne();
            actions.style.marginTop = 7;
            if (installee) actions.Add(Ui.PetitBouton(Tr.T("Retirer"), () => atelier.Retirer(atelier.Selection)));
            else
            {
                var installer = Ui.PetitBouton(Tr.T("Installer"), () => atelier.Installer(piece), refus == null);
                installer.SetEnabled(refus == null);
                actions.Add(installer);
                if (refus == null)
                {
                    carte.AddToClassList(Ui.Saisissable);
                    var poignee = Ui.Poignee(Tr.T("Glisser"));
                    poignee.style.marginLeft = 7;
                    actions.Add(poignee);
                    carte.RegisterCallback<PointerDownEvent>(evt =>
                    {
                        if (evt.button != 0 || EstDansBouton(evt.target as VisualElement, carte)) return;
                        evt.StopPropagation();
                        atelier.CommencerGlisser(piece);
                    }, TrickleDown.TrickleDown);
                }
            }
            actions.Add(Ui.Ressort());
            var details = Lien(ouverte ? Tr.T("Réduire") : Tr.T("Inspecter"), () => { ficheOuverte = ouverte ? null : piece.id; ui.Rafraichir(); });
            details.style.marginRight = 12;
            actions.Add(details);
            bool comparee = FiltresCatalogue.Comparees.Contains(piece);
            var comparer = Lien(comparee ? Tr.T("Comparée") : Tr.T("Comparer"), () => FiltresCatalogue.BasculerComparaison(piece));
            if (comparee) comparer.style.color = Palette.Valide;
            actions.Add(comparer);
            carte.Add(actions);
            return carte;
        }

        // Tiroir "Inspecter" V5 : apercu delta live avant installation, architecture, point fort/attention, specs et prix.
        static VisualElement Details(InterfaceAtelier ui, Piece piece, bool installee)
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 8;
            bloc.style.paddingTop = 8;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Ui.Trait;

            // Apercu delta live avant installation (ΔScore, ΔFPS 1440p, ΔWatts, ΔTemp, Δ€)
            if (!installee)
            {
                var apercu = Mesures.PrevisualiserPiece(ui.atelier.Config, piece, ui.atelier.Selection);
                if (string.IsNullOrEmpty(apercu.refus))
                {
                    var blocDelta = new VisualElement();
                    blocDelta.style.backgroundColor = Ui.FondRail;
                    Ui.Remplissage(blocDelta, 8, 6);
                    Ui.Arrondir(blocDelta, 8);
                    blocDelta.style.marginBottom = 8;
                    blocDelta.Add(Ui.TitreSection(Tr.T("Impact estimé sur ton PC"), Palette.Accent));
                    var pills = Ui.Ligne();
                    pills.style.flexWrap = Wrap.Wrap;
                    pills.style.marginTop = 4;
                    void DeltaPill(string txt, Color c)
                    {
                        var p = Ui.Pilule(txt, c);
                        p.style.marginRight = 5;
                        p.style.marginBottom = 3;
                        pills.Add(p);
                    }
                    if (apercu.deltaScore != 0)
                        DeltaPill((apercu.deltaScore > 0 ? "+" : "") + apercu.deltaScore + " " + Tr.T("pts"), apercu.deltaScore > 0 ? Palette.Valide : Palette.Erreur);
                    if (apercu.deltaFps1440p != 0)
                        DeltaPill((apercu.deltaFps1440p > 0 ? "+" : "") + apercu.deltaFps1440p + " FPS 1440p", apercu.deltaFps1440p > 0 ? Palette.Valide : Palette.Attention);
                    if (apercu.deltaWatts != 0)
                        DeltaPill((apercu.deltaWatts > 0 ? "+" : "") + apercu.deltaWatts + " W", apercu.deltaWatts <= 0 ? Palette.Valide : Palette.OrAccent);
                    if (Mathf.Abs(apercu.deltaTempGpu) >= 1f)
                        DeltaPill((apercu.deltaTempGpu > 0 ? "+" : "") + Mathf.RoundToInt(apercu.deltaTempGpu) + "°C GPU", apercu.deltaTempGpu <= 0 ? Palette.Valide : Palette.Attention);
                    else if (Mathf.Abs(apercu.deltaTempCpu) >= 1f)
                        DeltaPill((apercu.deltaTempCpu > 0 ? "+" : "") + Mathf.RoundToInt(apercu.deltaTempCpu) + "°C CPU", apercu.deltaTempCpu <= 0 ? Palette.Valide : Palette.Attention);
                    if (apercu.deltaPrix != 0)
                        DeltaPill((apercu.deltaPrix > 0 ? "+" : "") + Tr.Prix(apercu.deltaPrix), apercu.deltaPrix <= 0 ? Palette.Valide : Palette.OrAccent);
                    if (pills.childCount == 0)
                        DeltaPill(Tr.T("Impact neutre"), Palette.TexteDoux);
                    blocDelta.Add(pills);
                    bloc.Add(blocDelta);
                }
            }

            if (!string.IsNullOrEmpty(piece.architecture) || piece.finesseNm > 0)
            {
                var arch = Ui.Ligne();
                arch.style.flexWrap = Wrap.Wrap;
                arch.style.marginBottom = 5;
                if (!string.IsNullOrEmpty(piece.architecture)) arch.Add(Ui.Badge(piece.architecture, Palette.AccentIA, "silicium"));
                if (piece.finesseNm > 0)
                {
                    var nm = Ui.Badge(piece.finesseNm + " nm", Palette.Accent);
                    nm.style.marginLeft = 5;
                    arch.Add(nm);
                }
                bloc.Add(arch);
            }

            var resume = Ui.SansTroncature(Ui.Paragraphe(Tr.T(piece.resume), 12, Palette.Alpha(Palette.Texte, 0.86f)));
            resume.style.marginBottom = 6;
            bloc.Add(resume);

            if (!string.IsNullOrEmpty(piece.pointFort))
                bloc.Add(Ui.LignePoint(Tr.T("Atout : ") + Tr.T(piece.pointFort), Palette.Valide, Palette.Texte));
            if (!string.IsNullOrEmpty(piece.attention))
                bloc.Add(Ui.LignePoint(Tr.T("Vigilance : ") + Tr.T(piece.attention), Palette.Attention, Palette.TexteDoux));

            foreach (var l in piece.Fiche())
            {
                var ligne = Ui.Ligne();
                ligne.style.alignItems = Align.FlexStart;
                ligne.style.marginTop = 2;
                var cle = Ui.Texte(l.nom, 12, Palette.TexteDoux);
                cle.style.width = 136;
                cle.style.flexShrink = 0;
                ligne.Add(cle);
                var valeur = Ui.SansTroncature(Ui.Paragraphe(l.valeur, 12, Palette.Texte, true));
                valeur.style.flexGrow = 1;
                valeur.style.flexBasis = 0;
                ligne.Add(valeur);
                bloc.Add(ligne);
            }
            var origine = Ui.SansTroncature(Ui.Paragraphe(piece.OrigineDuPrix(), 11, Palette.TexteDoux));
            origine.style.marginTop = 6;
            bloc.Add(origine);
            var chercher = Ui.BoutonPicto("lien", Tr.T("Voir les prix en ligne"), () => Recap.ChercherEnLigne(piece.nom, piece.reference), false, 14);
            chercher.style.alignSelf = Align.FlexStart;
            chercher.style.marginTop = 6;
            Ui.Remplissage(chercher, 9, 4);
            bloc.Add(chercher);
            return bloc;
        }
    }
}
