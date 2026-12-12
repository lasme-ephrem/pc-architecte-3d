using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Interface du mode « Mon setup » : les familles d'articles a gauche, le catalogue de la famille choisie a droite,
    // la posture et la piece en bas. La piece elle-meme, en 3D, est construite par PieceSetup.
    public class VueSetup : MonoBehaviour
    {
        Atelier atelier;
        VisualElement racine;
        bool lie, actif, photo;
        FamilleSetup famille = FamilleSetup.Bureau;
        string message;
        VisualElement poignee;      // pastille qui flotte au-dessus de l'objet choisi : on l'attrape pour le deplacer

        public void Lier(Atelier a, VisualElement conteneur)
        {
            atelier = a;
            racine = conteneur;
            if (!lie)
            {
                lie = true;
                atelier.Salle.Change += () => { if (actif) Dessiner(); };
                atelier.InterfaceChange += () => { if (actif) Dessiner(); };
            }
            if (actif) Dessiner();
        }

        public void Activer(bool etat)
        {
            if (etat == actif) return;
            actif = etat;
            message = null;
            atelier.Salle.Activer(actif);
            if (actif) Dessiner();
            else racine?.Clear();
        }

        // Echap : ferme d'abord ce qui est ouvert dans la vue. Renvoie faux s'il n'y avait rien a fermer.
        public bool Retour()
        {
            if (atelier.OutilOuvert == Outil.Recap) { atelier.Ouvrir(Outil.Aucun); return true; }
            if (atelier.Salle.Selection != null) { atelier.Salle.Choisir(null); return true; }
            return false;
        }

        void Dessiner()
        {
            if (racine == null) return;
            racine.Clear();
            poignee = null;
            if (photo) return;
            racine.pickingMode = PickingMode.Ignore;
            racine.style.flexDirection = FlexDirection.Column;
            Ui.Remplissage(racine, 16, 16);
            var etat = Setup.Etat;
            int total = Setup.Total();
            int note = Setup.Ergonomie(out var conseils);
            Verifier(note);

            // ---- Bandeau du haut
            var bandeau = Ui.Panneau();
            Ui.Remplissage(bandeau, 14, 9);
            bandeau.style.flexDirection = FlexDirection.Row;
            bandeau.style.alignItems = Align.Center;
            bandeau.style.marginBottom = 12;
            bandeau.style.flexShrink = 0;
            var pastille = Ui.Pastille("setup", 38, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent);
            pastille.style.marginRight = 12;
            bandeau.Add(pastille);
            var titre = Ui.Texte(Tr.T("Mon setup"), 24, Palette.Texte, true);
            titre.style.marginRight = 22;
            bandeau.Add(titre);
            bandeau.Add(Ui.Onglets(new[] { Tr.T("Jour"), Tr.T("Soir"), Tr.T("Néon") }, Mathf.Clamp(etat.ambiance, 0, 2), i => { etat.ambiance = i; Setup.Signaler(); }));
            if (etat.articles.Count == 0)
            {
                var initial = Ui.BoutonPicto("plus", Tr.T("Équiper la pièce · {0}", Tr.Prix(Setup.PrixDepart)), Setup.Equiper);
                initial.style.marginLeft = 14;
                initial.tooltip = Tr.T("Bureau, chaise, clavier, souris, tapis et lampe. Chaque article reste modifiable.");
                bandeau.Add(initial);
            }
            bandeau.Add(Ui.Ressort());
            var liste = new Button(() => atelier.Ouvrir(Outil.Recap));
            Ui.Nettoyer(liste);
            liste.style.flexDirection = FlexDirection.Row;
            liste.style.alignItems = Align.Center;
            Ui.Remplissage(liste, 12, 5);
            Ui.Arrondir(liste, 12);
            Ui.Douceur(liste);
            liste.style.backgroundColor = Ui.FondDiscret;
            liste.RegisterCallback<MouseEnterEvent>(_ => liste.style.backgroundColor = Ui.FondSurvol);
            liste.RegisterCallback<MouseLeaveEvent>(_ => liste.style.backgroundColor = Ui.FondDiscret);
            var pictoListe = Pictos.Creer("liste", 22, Palette.Or);
            pictoListe.style.marginRight = 10;
            liste.Add(pictoListe);
            var colonne = new VisualElement();
            colonne.pickingMode = PickingMode.Ignore;
            var etiquette = Ui.TitreSection(Tr.T("Total du setup"));
            etiquette.pickingMode = PickingMode.Ignore;
            colonne.Add(etiquette);
            var prix = Ui.Texte(Tr.Prix(total), 22, Palette.Or, true);
            prix.pickingMode = PickingMode.Ignore;
            colonne.Add(prix);
            liste.Add(colonne);
            bandeau.Add(liste);
            var boutonPhoto = Ui.BoutonPicto("photo", Tr.T("Photo"), () => StartCoroutine(Photographier()));
            boutonPhoto.style.marginLeft = 10;
            bandeau.Add(boutonPhoto);
            var retour = Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), () => atelier.AllerA(EtatJeu.Titre), true);
            retour.style.marginLeft = 8;
            bandeau.Add(retour);
            racine.Add(bandeau);

            var milieu = new VisualElement();
            milieu.pickingMode = PickingMode.Ignore;
            milieu.style.flexDirection = FlexDirection.Row;
            milieu.style.flexGrow = 1;
            milieu.style.flexShrink = 1;
            racine.Add(milieu);

            // ---- Gauche : les familles
            var gauche = Ui.Panneau();
            Ui.Remplissage(gauche, 14, 14);
            gauche.style.width = 330;
            gauche.style.alignSelf = Align.FlexStart;
            gauche.style.maxHeight = Length.Percent(100);
            var teteGauche = Ui.Texte(Tr.T("Mon espace"), 20, Palette.Texte, true);
            teteGauche.style.marginLeft = 4;
            gauche.Add(teteGauche);
            if (Setup.Choix(FamilleSetup.Bureau) == null)
                gauche.Add(Ui.Paragraphe(Tr.T("Établi prêté en attendant le choix du bureau."), 13, Palette.TexteDoux));
            var defilementGauche = Ui.Defilement();
            defilementGauche.style.marginTop = 8;
            gauche.Add(defilementGauche);
            foreach (FamilleSetup f in Enum.GetValues(typeof(FamilleSetup))) defilementGauche.contentContainer.Add(LigneFamille(f));
            milieu.Add(gauche);

            // ---- Centre : la vue 3D reste libre ; en bas, l'objet choisi puis la posture
            var centre = new VisualElement();
            centre.pickingMode = PickingMode.Ignore;
            centre.style.flexGrow = 1;
            centre.style.flexShrink = 1;
            centre.style.justifyContent = Justify.FlexEnd;
            centre.style.alignItems = Align.Center;
            centre.style.paddingLeft = centre.style.paddingRight = 12;
            milieu.Add(centre);

            string choisi = atelier.Salle.Selection;
            var article = choisi != null ? Setup.Trouver(choisi) : null;
            if (article != null)
            {
                var barre = Ui.Panneau();
                Ui.Remplissage(barre, 12, 8);
                barre.style.flexDirection = FlexDirection.Row;
                barre.style.alignItems = Align.Center;
                barre.style.marginBottom = 8;
                var picto = Pictos.Creer(Setup.Picto(article.famille), 18, Palette.Accent);
                picto.style.marginRight = 10;
                barre.Add(picto);
                var nom = Ui.Texte(article.Nom, 15, Palette.Texte, true);
                nom.style.maxWidth = 420;
                nom.style.overflow = Overflow.Hidden;
                nom.style.whiteSpace = WhiteSpace.NoWrap;
                nom.style.textOverflow = TextOverflow.Ellipsis;
                nom.style.marginRight = 12;
                barre.Add(nom);
                var tourner = Ui.BoutonPicto("retablir", Tr.T("Tourner"), atelier.Salle.Tourner, false, 15);
                Ui.Remplissage(tourner, 10, 5);
                tourner.style.marginRight = 6;
                barre.Add(tourner);
                var retirer = Ui.BoutonPicto("corbeille", Tr.T("Retirer"), () => { atelier.Salle.Choisir(null); Setup.Retirer(article.id); }, false, 15);
                Ui.Remplissage(retirer, 10, 5);
                barre.Add(retirer);
                centre.Add(barre);
            }
            var aide = Ui.Texte(Tr.T("Glisser un objet ou sa poignée : le déplacer  ·  R : le tourner  ·  Glisser dans le vide : tourner la vue  ·  Molette : zoomer"), 13, Palette.Alpha(Palette.Texte, 0.75f));
            aide.pickingMode = PickingMode.Ignore;
            aide.style.marginBottom = 8;
            aide.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 4, color = Color.black };
            centre.Add(aide);
            if (message != null)
            {
                var m = Ui.Avertissement(message, Palette.Valide);
                centre.Add(m);
            }
            centre.Add(Posture(note, conseils));

            // ---- Droite : le catalogue de la famille choisie
            var droite = Ui.Panneau();
            Ui.Remplissage(droite, 14, 14);
            droite.style.width = 430;
            var teteDroite = Ui.Ligne();
            var pastilleFamille = Ui.Pastille(Setup.Picto(famille), 40, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent);
            pastilleFamille.style.marginRight = 10;
            teteDroite.Add(pastilleFamille);
            var titres = new VisualElement();
            titres.Add(Ui.Texte(Setup.NomFamille(famille), 22, Palette.Texte, true));
            titres.Add(Ui.Texte(Setup.Unique(famille) ? Tr.T("Un seul à la fois : en choisir un autre le remplace.") : Tr.T("Tu peux en ajouter plusieurs."), 13, Palette.TexteDoux));
            teteDroite.Add(titres);
            droite.Add(teteDroite);
            bool bureau = Setup.Choix(FamilleSetup.Bureau) != null;
            var defilement = Ui.Defilement();
            defilement.style.marginTop = 10;
            defilement.style.flexGrow = 1;
            droite.Add(defilement);
            if (!bureau && famille != FamilleSetup.Bureau)
                defilement.contentContainer.Add(Ui.Avertissement(Tr.T("Choisis d'abord un bureau : c'est sur lui que tout se pose."), Palette.Attention));
            foreach (var a in Setup.Pour(famille)) defilement.contentContainer.Add(Carte(a));
            var releve = Ui.Paragraphe(Tr.T("Prix constatés en France le {0}.", References.DateEnClair()), 12, Palette.Alpha(Palette.TexteDoux, 0.8f));
            releve.style.marginTop = 4;
            defilement.contentContainer.Add(releve);
            milieu.Add(droite);

            // ---- Poignee de l'objet choisi : on l'attrape sans avoir a viser un petit objet
            if (article != null && PieceSetup.SurPlateau(article) && atelier.OutilOuvert != Outil.Recap)
            {
                poignee = new VisualElement();
                poignee.AddToClassList(Ui.Saisissable);
                poignee.style.position = Position.Absolute;
                poignee.style.width = poignee.style.height = 40;
                poignee.style.alignItems = Align.Center;
                poignee.style.justifyContent = Justify.Center;
                poignee.style.backgroundColor = Palette.Accent;
                Ui.Arrondir(poignee, 20);
                Ui.Border(poignee, 2, Palette.Texte);
                var fleches = Pictos.Creer("deplacer", 22, Ui.Encre);
                fleches.pickingMode = PickingMode.Ignore;
                poignee.Add(fleches);
                string id = article.id;
                poignee.RegisterCallback<PointerDownEvent>(evt => { if (evt.button == 0) atelier.Salle.Saisir(id); });
                racine.Add(poignee);
                PlacerPoignee();
            }

            // ---- Liste d'achats, par-dessus
            if (atelier.OutilOuvert == Outil.Recap)
            {
                var voile = InterfaceMenus.PleinEcran(Palette.Alpha(Ui.Encre, 0.72f));
                voile.style.alignItems = Align.Center;
                voile.style.justifyContent = Justify.Center;
                voile.RegisterCallback<PointerDownEvent>(evt => { if (evt.target == voile) atelier.Ouvrir(Outil.Aucun); });
                var fenetre = Ui.Panneau();
                Ui.Remplissage(fenetre, 24, 20);
                fenetre.style.width = 1180;
                fenetre.style.maxWidth = Length.Percent(92);
                fenetre.style.height = Length.Percent(84);
                VueRecap.Remplir(fenetre, atelier);
                voile.Add(fenetre);
                racine.Add(voile);
            }
        }

        void Update()
        {
            if (actif && poignee != null) PlacerPoignee();
        }

        // La poignee suit l'objet choisi a l'ecran, juste au-dessus de lui.
        void PlacerPoignee()
        {
            var cam = Camera.main;
            if (poignee == null || racine?.panel == null || cam == null) return;
            if (!atelier.Salle.PointPoignee(out var monde) || cam.WorldToViewportPoint(monde).z <= 0f)
            {
                poignee.style.display = DisplayStyle.None;
                return;
            }
            Vector2 local = racine.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(racine.panel, monde, cam));
            poignee.style.display = DisplayStyle.Flex;
            poignee.style.left = local.x - 20f;
            poignee.style.top = local.y - 44f;
        }

        void Verifier(int note)
        {
            if (Setup.Choix(FamilleSetup.Bureau) != null && Setup.Choix(FamilleSetup.Chaise) != null && Setup.Choix(FamilleSetup.Clavier) != null && Setup.Choix(FamilleSetup.Souris) != null)
                Succes.Debloquer("setup", atelier);
            if (note >= 90) Succes.Debloquer("ergonome", atelier);
        }

        // Une famille d'articles : son pictogramme, ce qui est choisi, ce que cela coute.
        VisualElement LigneFamille(FamilleSetup f)
        {
            bool choisie = famille == f;
            var articles = Setup.ArticlesChoisis().Where(a => a.famille == f).ToList();
            var ligne = new Button(() => { famille = f; Dessiner(); });
            Ui.Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.flexShrink = 0;
            Ui.Remplissage(ligne, 8, 5);
            ligne.style.marginBottom = 2;
            Ui.Arrondir(ligne, 12);
            Ui.Douceur(ligne);
            Color repos = choisie ? Ui.FondCarte : Color.clear;
            ligne.style.backgroundColor = repos;
            Ui.Border(ligne, 1, choisie ? Palette.Alpha(Palette.Accent, 0.55f) : Color.clear);
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = Ui.FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
            bool essentiel = f == FamilleSetup.Bureau || f == FamilleSetup.Chaise || f == FamilleSetup.Clavier || f == FamilleSetup.Souris;
            Color teinte = articles.Count > 0 ? Palette.Valide : choisie ? Palette.Accent : essentiel ? Palette.Or : Palette.TexteDoux;
            var pastille = Ui.Pastille(Setup.Picto(f), 34, Palette.Alpha(teinte, 0.14f), teinte);
            pastille.style.marginRight = 10;
            ligne.Add(pastille);
            var textes = new VisualElement();
            textes.pickingMode = PickingMode.Ignore;
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.style.overflow = Overflow.Hidden;
            var nom = Ui.Texte(Setup.NomFamille(f), 15, Palette.Texte, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            string detail = articles.Count == 0 ? (essentiel ? Tr.T("À choisir") : Tr.T("Aucun")) : articles.Count == 1 ? articles[0].Nom : Tr.T("{0} articles", articles.Count);
            var sous = Ui.Texte(detail, 12, articles.Count > 0 ? Palette.Alpha(Palette.Texte, 0.75f) : essentiel ? Palette.Or : Palette.TexteDoux);
            sous.pickingMode = PickingMode.Ignore;
            sous.style.whiteSpace = WhiteSpace.NoWrap;
            sous.style.overflow = Overflow.Hidden;
            sous.style.textOverflow = TextOverflow.Ellipsis;
            textes.Add(sous);
            ligne.Add(textes);
            if (articles.Count > 0)
            {
                var prix = Ui.Texte(Tr.Prix(articles.Sum(a => a.Prix)), 13, Palette.Or, true);
                prix.pickingMode = PickingMode.Ignore;
                prix.style.marginLeft = 6;
                ligne.Add(prix);
            }
            return ligne;
        }

        // Les caracteristiques qui comptent, par famille.
        static List<string> Puces(ArticleSetup a)
        {
            var r = a.reference;
            var l = new List<string>();
            void Si(string cle, string format = "{0}") { if (r.Renseigne(cle)) l.Add(string.Format(format, r.Texte(cle))); }
            switch (a.famille)
            {
                case FamilleSetup.Bureau:
                    if (r.Renseigne("largeur_cm")) l.Add(r.Texte("largeur_cm") + " × " + r.Texte("profondeur_cm") + " cm");
                    if (r.Oui("assis_debout")) l.Add(Tr.T("Assis-debout"));
                    if (r.Texte("forme").StartsWith("angle")) l.Add(Tr.T("En angle"));
                    Si("plateau");
                    break;
                case FamilleSetup.Chaise:
                    Si("type");
                    if (r.Renseigne("accoudoirs") && !r.Texte("accoudoirs").StartsWith("aucun")) l.Add(Tr.T("Accoudoirs {0}", r.Texte("accoudoirs")));
                    if (r.Texte("soutien_lombaire").StartsWith("oui") || r.Texte("soutien_lombaire").StartsWith("réglable")) l.Add(Tr.T("Soutien lombaire"));
                    Si("matiere");
                    break;
                case FamilleSetup.Clavier:
                    Si("format"); Si("interrupteurs");
                    if (r.Oui("sans_fil")) l.Add(Tr.T("Sans fil"));
                    break;
                case FamilleSetup.Souris:
                    Si("poids_g", "{0} g");
                    if (r.Oui("sans_fil")) l.Add(Tr.T("Sans fil"));
                    Si("forme");
                    break;
                case FamilleSetup.Tapis: Si("dimensions_mm", "{0} mm"); Si("surface"); break;
                case FamilleSetup.Casque:
                    l.Add(r.Oui("sans_fil") ? Tr.T("Sans fil") : Tr.T("Filaire"));
                    Si("type");
                    if (r.Oui("micro")) l.Add(Tr.T("Micro"));
                    break;
                case FamilleSetup.Micro: Si("liaison"); Si("directivite"); break;
                case FamilleSetup.Webcam: Si("definition"); Si("images_s", Tr.T("{0} images/s")); break;
                case FamilleSetup.Enceintes: Si("canaux"); Si("puissance_w", "{0} W"); break;
                case FamilleSetup.Manette: if (r.Oui("sans_fil")) l.Add(Tr.T("Sans fil")); break;
                case FamilleSetup.Bras: l.Add(r.Entier("ecrans") >= 2 ? Tr.T("2 écrans") : Tr.T("1 écran")); Si("fixation"); break;
                case FamilleSetup.Lumiere: Si("type"); Si("couleurs"); break;
                default: Si("type"); break;
            }
            return l;
        }

        VisualElement Carte(ArticleSetup a)
        {
            bool choisi = Setup.Choisi(a.id);
            var carte = Ui.Carte(Color.clear);
            carte.style.flexShrink = 0;
            Ui.Border(carte, 1, choisi ? Palette.Alpha(Palette.Valide, 0.7f) : Ui.Trait);
            var tete = Ui.Ligne();
            tete.style.alignItems = Align.FlexStart;
            var nom = Ui.Paragraphe(a.Nom, 15, Palette.Texte, true);
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            nom.style.marginRight = 8;
            tete.Add(nom);
            tete.Add(Ui.Texte(Tr.Prix(a.Prix), 17, Palette.Or, true));
            carte.Add(tete);
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 5;
            if (choisi) puces.Add(Ui.Puce(Tr.T("Dans mon setup"), Palette.Valide, true));
            foreach (var p in Puces(a)) puces.Add(Ui.Puce(p, Palette.Accent));
            carte.Add(puces);
            if (!string.IsNullOrEmpty(a.reference.reference))
            {
                var reference = Ui.Texte(Tr.T("Réf. {0}", a.reference.reference), 12, Palette.TexteDoux);
                reference.style.marginTop = 2;
                carte.Add(reference);
            }
            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            if (choisi) actions.Add(Ui.Bouton(Tr.T("Retirer"), () => Setup.Retirer(a.id)));
            else {
                var ajouter = Ui.Bouton(Tr.T("Ajouter"), () => { Setup.Ajouter(a); if (PieceSetup.SurPlateau(a)) atelier.Salle.Choisir(a.id); }, true);
                ajouter.AddToClassList(Ui.SonAjout);
                actions.Add(ajouter);
            }
            actions.Add(Ui.Ressort());
            actions.Add(VueMontage.Lien(Tr.T("Prix en ligne"), () => Recap.ChercherEnLigne(a.Nom, a.reference.reference)));
            carte.Add(actions);
            return carte;
        }

        // Posture et decor : la note d'ergonomie, les reglages qui la font bouger, les couleurs de la piece.
        VisualElement Posture(int note, List<Setup.Conseil> conseils)
        {
            var etat = Setup.Etat;
            var bureau = Setup.Choix(FamilleSetup.Bureau);
            var panneau = Ui.Panneau();
            Ui.Remplissage(panneau, 16, 12);
            panneau.style.alignSelf = Align.Stretch;
            var tete = Ui.Ligne();
            var picto = Pictos.Creer("chaise", 20, Palette.Accent);
            picto.style.marginRight = 8;
            tete.Add(picto);
            var titre = Ui.Texte(Tr.T("Posture"), 20, Palette.Texte, true);
            titre.style.width = 110;
            tete.Add(titre);
            var plein = Ui.Jauge(tete, 10);
            plein.style.width = Length.Percent(note);
            plein.style.backgroundColor = note >= 80 ? Palette.Valide : note >= 50 ? Palette.Attention : Palette.Erreur;
            var valeur = Ui.Texte(Tr.T("{0} / 100", note), 20, Palette.Texte, true);
            valeur.style.width = 100;
            valeur.style.unityTextAlign = TextAnchor.MiddleRight;
            tete.Add(valeur);
            panneau.Add(tete);

            var reglages = Ui.Ligne();
            reglages.style.flexWrap = Wrap.Wrap;
            reglages.style.marginTop = 8;
            void Reglage(string nom, float metres, float pas, float min, float max, Action<float> changer)
            {
                var bloc = Ui.Ligne();
                bloc.style.backgroundColor = Ui.FondCarte;
                Ui.Remplissage(bloc, 8, 4);
                Ui.Arrondir(bloc, 10);
                bloc.style.marginRight = 8;
                bloc.style.marginBottom = 6;
                var n = Ui.Texte(nom, 13, Palette.TexteDoux, true);
                n.style.marginRight = 8;
                bloc.Add(n);
                var moins = Ui.BoutonPicto("moins", null, () => { changer(Mathf.Max(min, metres - pas)); Setup.Signaler(); }, false, 12);
                Ui.Remplissage(moins, 6, 6);
                bloc.Add(moins);
                var v = Ui.Texte(Mathf.RoundToInt(metres * 100f) + " cm", 15, Palette.Texte, true);
                v.style.width = 64;
                v.style.unityTextAlign = TextAnchor.MiddleCenter;
                bloc.Add(v);
                var plus = Ui.BoutonPicto("plus", null, () => { changer(Mathf.Min(max, metres + pas)); Setup.Signaler(); }, false, 12);
                Ui.Remplissage(plus, 6, 6);
                bloc.Add(plus);
                reglages.Add(bloc);
            }
            Reglage(Tr.T("Assise"), etat.hauteurChaise, 0.02f, 0.38f, 0.58f, v => etat.hauteurChaise = v);
            Reglage(Tr.T("Écran au-dessus du plateau"), etat.hauteurEcran, 0.02f, 0.02f, 0.4f, v => etat.hauteurEcran = v);
            Reglage(Tr.T("Yeux à l'écran"), etat.distanceEcran, 0.04f, 0.38f, 1.02f, v => etat.distanceEcran = v);
            if (bureau != null && bureau.reference.Oui("assis_debout"))
                Reglage(Tr.T("Plateau"), etat.hauteurBureau, 0.03f, 0.62f, 1.27f, v => etat.hauteurBureau = v);
            panneau.Add(reglages);

            // Ce qu'il faut corriger d'abord ; s'il ne reste rien, ce qui est bien.
            var aCorriger = conseils.Where(c => !c.bon).Take(3).ToList();
            foreach (var c in aCorriger) panneau.Add(Ui.LignePoint(c.texte, Palette.Attention, Palette.Texte));
            if (aCorriger.Count == 0)
                foreach (var c in conseils.Take(2)) panneau.Add(Ui.LignePoint(c.texte, Palette.Valide, Palette.Alpha(Palette.Texte, 0.85f)));

            // Decor
            var decor = Ui.Ligne();
            decor.style.marginTop = 8;
            void Nuancier(string nom, Color[] couleurs, int actuel, Action<int> choisir)
            {
                var n = Ui.Texte(nom, 13, Palette.TexteDoux, true);
                n.style.marginRight = 8;
                decor.Add(n);
                for (int i = 0; i < couleurs.Length; i++)
                {
                    int index = i;
                    var b = new Button(() => { choisir(index); Setup.Signaler(); });
                    Ui.Nettoyer(b);
                    b.style.width = b.style.height = 24;
                    b.style.marginRight = 6;
                    Ui.Arrondir(b, 12);
                    b.style.backgroundColor = couleurs[i];
                    Ui.Border(b, 2, i == actuel ? Palette.Texte : Ui.Trait);
                    decor.Add(b);
                }
            }
            Nuancier(Tr.T("Mur"), PieceSetup.Murs, Mathf.Clamp(etat.mur, 0, PieceSetup.Murs.Length - 1), i => etat.mur = i);
            var espace = new VisualElement();
            espace.style.width = 18;
            decor.Add(espace);
            Nuancier(Tr.T("Sol"), PieceSetup.Sols, Mathf.Clamp(etat.sol, 0, PieceSetup.Sols.Length - 1), i => etat.sol = i);
            panneau.Add(decor);
            return panneau;
        }

        // Photo du setup : l'interface s'efface le temps d'une image.
        IEnumerator Photographier()
        {
            photo = true;
            Dessiner();
            yield return null;
            yield return new WaitForEndOfFrame();
            string chemin = Path.Combine(Export.Dossier, "Mon setup " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png");
            ScreenCapture.CaptureScreenshot(chemin);
            if (atelier.Sons) atelier.Sons.Jouer(Sons.Type.Photo);
            yield return null;
            yield return null;
            photo = false;
            message = Tr.T("Photo enregistrée : {0}", chemin);
            Sauvegardes.Stats.photos++;
            Sauvegardes.EnregistrerStats();
            Succes.Debloquer("photographe", atelier);
            Dessiner();
        }
    }
}
