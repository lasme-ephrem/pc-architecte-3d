using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Interface V5 du mode « Mon setup » : 5 ambiances lumineuses, 102 articles 3D filtrables par recherche,
    // posture ergonomique detaillee et apercu en temps reel.
    public class VueSetup : MonoBehaviour
    {
        Atelier atelier;
        VisualElement racine;
        bool lie, actif, photo;
        FamilleSetup famille = FamilleSetup.Bureau;
        string recherche = "";
        string message;
        VisualElement poignee;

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
            Ui.Remplissage(racine, 14, 14);
            var etat = Setup.Etat;
            int total = Setup.Total();
            int note = Setup.Ergonomie(out var conseils);
            Verifier(note);

            // ---- Bandeau du haut (5 ambiances V5 + equiper + total + photo + retour)
            var bandeau = Ui.Panneau();
            Ui.Remplissage(bandeau, 14, 8);
            bandeau.style.flexDirection = FlexDirection.Row;
            bandeau.style.alignItems = Align.Center;
            bandeau.style.marginBottom = 10;
            bandeau.style.flexShrink = 0;

            var pastille = Ui.Pastille("setup", 34, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent);
            pastille.style.marginRight = 10;
            bandeau.Add(pastille);
            var titre = Ui.Texte(Tr.T("Mon setup"), 20, Palette.Texte, true);
            titre.style.marginRight = 14;
            titre.style.flexShrink = 0;
            bandeau.Add(titre);

            var ambiances = new string[Setup.Ambiances.Length];
            for (int i = 0; i < Setup.Ambiances.Length; i++) ambiances[i] = Tr.T(Setup.Ambiances[i]);
            var railAmb = Ui.OngletsPills(ambiances, Mathf.Clamp(etat.ambiance, 0, ambiances.Length - 1),
                i => { etat.ambiance = i; Setup.Signaler(); });
            railAmb.style.flexShrink = 1;
            bandeau.Add(railAmb);

            if (etat.articles.Count == 0)
            {
                var initial = Ui.BoutonPicto("plus", Tr.T("Équiper · {0}", Tr.Prix(Setup.PrixDepart)), Setup.Equiper, false, 15);
                initial.style.marginLeft = 10;
                initial.tooltip = Tr.T("Bureau, chaise, clavier, souris, tapis et lampe. Chaque article reste modifiable.");
                bandeau.Add(initial);
            }
            bandeau.Add(Ui.Ressort());

            var liste = new Button(() => atelier.Ouvrir(Outil.Recap));
            Ui.Nettoyer(liste);
            liste.style.flexDirection = FlexDirection.Row;
            liste.style.alignItems = Align.Center;
            Ui.Remplissage(liste, 10, 5);
            Ui.Arrondir(liste, 10);
            Ui.Douceur(liste);
            liste.style.backgroundColor = Ui.FondDiscret;
            Ui.Border(liste, 1, Ui.Trait);
            liste.RegisterCallback<MouseEnterEvent>(_ => liste.style.backgroundColor = Ui.FondSurvol);
            liste.RegisterCallback<MouseLeaveEvent>(_ => liste.style.backgroundColor = Ui.FondDiscret);
            var pictoListe = Pictos.Creer("liste", 20, Palette.OrAccent);
            pictoListe.style.marginRight = 8;
            liste.Add(pictoListe);
            var colonne = new VisualElement { pickingMode = PickingMode.Ignore };
            var etiquette = Ui.TitreSection(Tr.T("Total setup"));
            etiquette.pickingMode = PickingMode.Ignore;
            colonne.Add(etiquette);
            var prix = Ui.Texte(Tr.Prix(total), 19, Palette.OrAccent, true);
            prix.pickingMode = PickingMode.Ignore;
            colonne.Add(prix);
            liste.Add(colonne);
            bandeau.Add(liste);

            var boutonPhoto = Ui.BoutonPicto("photo", Tr.T("Photo"), () => StartCoroutine(Photographier()), false, 16);
            boutonPhoto.style.marginLeft = 8;
            bandeau.Add(boutonPhoto);
            var retour = Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), () => atelier.AllerA(EtatJeu.Titre), true, 16);
            retour.style.marginLeft = 8;
            bandeau.Add(retour);
            racine.Add(bandeau);

            var milieu = new VisualElement();
            milieu.pickingMode = PickingMode.Ignore;
            milieu.style.flexDirection = FlexDirection.Row;
            milieu.style.flexGrow = 1;
            milieu.style.flexShrink = 1;
            racine.Add(milieu);

            // ---- Gauche : les 14 familles
            var gauche = Ui.Panneau();
            Ui.Remplissage(gauche, 12, 12);
            gauche.style.width = 310;
            gauche.style.flexShrink = 0;
            gauche.style.alignSelf = Align.FlexStart;
            gauche.style.maxHeight = Length.Percent(100);
            var teteG = Ui.Ligne();
            teteG.style.justifyContent = Justify.SpaceBetween;
            teteG.Add(Ui.Texte(Tr.T("Mon espace"), 19, Palette.Texte, true));
            teteG.Add(Ui.Badge(Tr.T("{0} articles", Setup.Catalogue.Count), Palette.Accent));
            gauche.Add(teteG);
            if (Setup.Choix(FamilleSetup.Bureau) == null)
            {
                var info = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Établi prêté en attendant le choix du bureau."), 12, Palette.TexteDoux));
                info.style.marginTop = 4;
                gauche.Add(info);
            }
            var defilementGauche = Ui.Defilement();
            defilementGauche.style.marginTop = 8;
            gauche.Add(defilementGauche);
            foreach (FamilleSetup f in Enum.GetValues(typeof(FamilleSetup))) defilementGauche.contentContainer.Add(LigneFamille(f));
            milieu.Add(gauche);

            // ---- Centre : vue 3D libre + barre objet + posture
            var centre = new VisualElement();
            centre.pickingMode = PickingMode.Ignore;
            centre.style.flexGrow = 1;
            centre.style.flexBasis = 0;
            centre.style.flexShrink = 1;
            centre.style.justifyContent = Justify.FlexEnd;
            centre.style.alignItems = Align.Center;
            centre.style.paddingLeft = centre.style.paddingRight = 12;
            milieu.Add(centre);

            string choisi = atelier.Salle.Selection;
            var article = choisi != null ? Setup.Trouver(choisi) : null;
            if (article != null)
            {
                var barre = Ui.BarreFlottante();
                barre.style.marginBottom = 8;
                var picto = Pictos.Creer(Setup.Picto(article.famille), 18, Palette.Accent);
                picto.style.marginRight = 10;
                barre.Add(picto);
                var nom = Ui.EllipsisPropre(Ui.Texte(article.Nom, 14, Palette.Texte, true));
                nom.style.maxWidth = 380;
                nom.style.marginRight = 12;
                barre.Add(nom);
                var tourner = Ui.BoutonPicto("retablir", Tr.T("Tourner"), atelier.Salle.Tourner, false, 14);
                Ui.Remplissage(tourner, 10, 5);
                tourner.style.marginRight = 6;
                barre.Add(tourner);
                var retirer = Ui.BoutonPicto("corbeille", Tr.T("Retirer"), () => { atelier.Salle.Choisir(null); Setup.Retirer(article.id); }, false, 14);
                Ui.Remplissage(retirer, 10, 5);
                barre.Add(retirer);
                centre.Add(barre);
            }
            var aide = Ui.Texte(Tr.T("Glisser un objet ou sa poignée : déplacer  ·  R : tourner  ·  Glisser dans le vide : caméra  ·  Molette : zoom"), 12, Palette.Alpha(Palette.BlancMateriau, 0.8f));
            aide.pickingMode = PickingMode.Ignore;
            aide.style.marginBottom = 6;
            aide.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 4, color = Color.black };
            centre.Add(aide);
            if (message != null)
                centre.Add(Ui.BandeauToast(message, null, "photo", Palette.Valide));
            centre.Add(Posture(note, conseils));

            // ---- Droite : catalogue de la famille choisie + recherche
            var droite = Ui.Panneau();
            Ui.Remplissage(droite, 12, 12);
            droite.style.width = 416;
            droite.style.flexShrink = 0;
            var teteDroite = Ui.Ligne();
            var pastilleFamille = Ui.Pastille(Setup.Picto(famille), 38, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent);
            pastilleFamille.style.marginRight = 10;
            teteDroite.Add(pastilleFamille);
            var titres = new VisualElement();
            titres.style.flexGrow = 1;
            titres.style.flexBasis = 0;
            titres.Add(Ui.Texte(Setup.NomFamille(famille), 20, Palette.Texte, true));
            titres.Add(Ui.SansTroncature(Ui.Paragraphe(Setup.Unique(famille) ? Tr.T("Un seul à la fois : un autre le remplace.") : Tr.T("Tu peux en ajouter plusieurs."), 12, Palette.TexteDoux)));
            teteDroite.Add(titres);
            droite.Add(teteDroite);

            var barreRech = Ui.Ligne();
            barreRech.style.marginTop = 8;
            barreRech.style.marginBottom = 8;
            var champ = InterfaceMenus.ChampTexte(recherche);
            champ.textEdition.placeholder = Tr.T("Filtrer cette catégorie…");
            champ.style.fontSize = 13;
            champ.style.flexBasis = 0;
            barreRech.Add(champ);
            var vider = Ui.BoutonPicto("fermer", null, () => { champ.value = ""; }, false, 14);
            Ui.Remplissage(vider, 7, 7);
            barreRech.Add(vider);
            droite.Add(barreRech);

            bool bureau = Setup.Choix(FamilleSetup.Bureau) != null;
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.flexBasis = 0;
            droite.Add(defilement);

            void RemplirListe()
            {
                defilement.contentContainer.Clear();
                if (!bureau && famille != FamilleSetup.Bureau)
                    defilement.contentContainer.Add(Ui.Avertissement(Tr.T("Choisis d'abord un bureau : c'est sur lui que tout se pose."), Palette.Attention));
                var mots = (recherche ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                int nb = 0;
                foreach (var a in Setup.Pour(famille))
                {
                    if (mots.Length > 0)
                    {
                        string hay = a.Nom + " " + a.reference.reference + " " + string.Join(" ", Puces(a));
                        bool ok = true;
                        foreach (var mot in mots) if (hay.IndexOf(mot, StringComparison.OrdinalIgnoreCase) < 0) { ok = false; break; }
                        if (!ok) continue;
                    }
                    defilement.contentContainer.Add(Carte(a));
                    nb++;
                }
                if (nb == 0)
                    defilement.contentContainer.Add(Ui.Avertissement(Tr.T("Aucun article trouvé pour ce filtre."), Palette.Attention));
                var releve = Ui.Paragraphe(Tr.T("Prix constatés en France le {0}.", References.DateEnClair()), 11, Palette.TexteDiscret);
                releve.style.marginTop = 4;
                defilement.contentContainer.Add(releve);
            }
            champ.RegisterValueChangedCallback(evt => { recherche = evt.newValue; RemplirListe(); });
            RemplirListe();
            milieu.Add(droite);

            // ---- Poignee flottante de l'objet selectionne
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
                Ui.Border(poignee, 2, Palette.BlancMateriau);
                var fleches = Pictos.Creer("deplacer", 22, Ui.TexteSurAccent);
                fleches.pickingMode = PickingMode.Ignore;
                poignee.Add(fleches);
                string id = article.id;
                poignee.RegisterCallback<PointerDownEvent>(evt => { if (evt.button == 0) atelier.Salle.Saisir(id); });
                racine.Add(poignee);
                PlacerPoignee();
            }

            // ---- Liste d'achats par-dessus
            if (atelier.OutilOuvert == Outil.Recap)
            {
                var voile = InterfaceMenus.PleinEcran(Palette.Alpha(Ui.Encre, 0.76f));
                voile.style.alignItems = Align.Center;
                voile.style.justifyContent = Justify.Center;
                voile.RegisterCallback<PointerDownEvent>(evt => { if (evt.target == voile) atelier.Ouvrir(Outil.Aucun); });
                var fenetre = Ui.Panneau();
                Ui.Remplissage(fenetre, 24, 20);
                fenetre.style.width = 1220;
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

        VisualElement LigneFamille(FamilleSetup f)
        {
            bool choisie = famille == f;
            var articles = Setup.ArticlesChoisis().Where(a => a.famille == f).ToList();
            var ligne = new Button(() => { famille = f; recherche = ""; Dessiner(); });
            Ui.Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.flexShrink = 0;
            Ui.Remplissage(ligne, 8, 5);
            ligne.style.marginBottom = 2;
            Ui.Arrondir(ligne, 10);
            Ui.Douceur(ligne);
            Color repos = choisie ? Ui.FondCarte : Color.clear;
            ligne.style.backgroundColor = repos;
            Ui.Border(ligne, 1, choisie ? Palette.Alpha(Palette.Accent, 0.6f) : Color.clear);
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = Ui.FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
            bool essentiel = f == FamilleSetup.Bureau || f == FamilleSetup.Chaise || f == FamilleSetup.Clavier || f == FamilleSetup.Souris;
            Color teinte = articles.Count > 0 ? Palette.Valide : choisie ? Palette.Accent : essentiel ? Palette.OrAccent : Palette.TexteDoux;
            var pastille = Ui.Pastille(Setup.Picto(f), 32, Palette.Alpha(teinte, 0.14f), teinte);
            pastille.style.marginRight = 9;
            ligne.Add(pastille);
            var textes = new VisualElement { pickingMode = PickingMode.Ignore };
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.style.overflow = Overflow.Hidden;
            var nom = Ui.Texte(Setup.NomFamille(f), 14, Palette.Texte, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            string detail = articles.Count == 0 ? (essentiel ? Tr.T("À choisir") : Tr.T("Aucun")) : articles.Count == 1 ? articles[0].Nom : Tr.T("{0} articles", articles.Count);
            var sous = Ui.EllipsisPropre(Ui.Texte(detail, 12, articles.Count > 0 ? Palette.Alpha(Palette.Texte, 0.78f) : essentiel ? Palette.OrAccent : Palette.TexteDoux));
            sous.pickingMode = PickingMode.Ignore;
            textes.Add(sous);
            ligne.Add(textes);
            if (articles.Count > 0)
            {
                var prix = Ui.Texte(Tr.Prix(articles.Sum(a => a.Prix)), 13, Palette.OrAccent, true);
                prix.pickingMode = PickingMode.Ignore;
                prix.style.marginLeft = 6;
                ligne.Add(prix);
            }
            return ligne;
        }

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
            var carte = Ui.CarteVitree(choisi ? Palette.Valide : (Color?)null, true);
            carte.style.flexShrink = 0;
            carte.style.marginBottom = 8;
            var tete = Ui.Ligne();
            tete.style.alignItems = Align.FlexStart;
            var nom = Ui.SansTroncature(Ui.Paragraphe(a.Nom, 14, Palette.Texte, true));
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            nom.style.marginRight = 8;
            tete.Add(nom);
            tete.Add(Ui.Texte(Tr.Prix(a.Prix), 16, Palette.OrAccent, true));
            carte.Add(tete);
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 5;
            if (choisi) puces.Add(Ui.Puce(Tr.T("Dans mon setup"), Palette.Valide, true));
            foreach (var p in Puces(a)) puces.Add(Ui.Puce(p, Palette.Accent));
            carte.Add(puces);
            if (!string.IsNullOrEmpty(a.reference.reference))
            {
                var reference = Ui.Texte(Tr.T("Réf. {0}", a.reference.reference), 11, Palette.TexteDoux);
                reference.style.marginTop = 2;
                carte.Add(reference);
            }
            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            if (choisi) actions.Add(Ui.PetitBouton(Tr.T("Retirer"), () => Setup.Retirer(a.id)));
            else
            {
                var ajouter = Ui.PetitBouton(Tr.T("Ajouter"), () => { Setup.Ajouter(a); if (PieceSetup.SurPlateau(a)) atelier.Salle.Choisir(a.id); }, true);
                ajouter.AddToClassList(Ui.SonAjout);
                actions.Add(ajouter);
            }
            actions.Add(Ui.Ressort());
            actions.Add(VueMontage.Lien(Tr.T("Prix en ligne"), () => Recap.ChercherEnLigne(a.Nom, a.reference.reference)));
            carte.Add(actions);
            return carte;
        }

        // Posture et decor : note d'ergonomie, criteres visuels, reglages precis et nuanciers mur/sol.
        VisualElement Posture(int note, List<Setup.Conseil> conseils)
        {
            var etat = Setup.Etat;
            var bureau = Setup.Choix(FamilleSetup.Bureau);
            var panneau = Ui.Panneau();
            Ui.Remplissage(panneau, 14, 10);
            panneau.style.alignSelf = Align.Stretch;

            Color cNote = Palette.CouleurScore(note);
            var tete = Ui.Ligne();
            var picto = Pictos.Creer("chaise", 18, cNote);
            picto.style.marginRight = 8;
            tete.Add(picto);
            var titre = Ui.Texte(Tr.T("Posture & Ergonomie"), 17, Palette.Texte, true);
            titre.style.marginRight = 12;
            tete.Add(titre);
            var barre = Ui.BarreJauge(note / 100f, cNote, Palette.Accent, 9);
            barre.style.flexGrow = 1;
            tete.Add(barre);
            var valeur = Ui.Texte(Tr.T("{0} / 100", note), 18, cNote, true);
            valeur.style.width = 86;
            valeur.style.unityTextAlign = TextAnchor.MiddleRight;
            tete.Add(valeur);
            panneau.Add(tete);

            // Pilules de bilan ergonomique (bon / a ajuster)
            if (conseils.Count > 1)
            {
                var pilules = Ui.Ligne();
                pilules.style.flexWrap = Wrap.Wrap;
                pilules.style.marginTop = 6;
                string[] tags = { Tr.T("Plateau"), Tr.T("Assise"), Tr.T("Hauteur écran"), Tr.T("Distance"), Tr.T("Lombaire"), Tr.T("Éclairage") };
                for (int i = 0; i < Mathf.Min(tags.Length, conseils.Count); i++)
                {
                    var pill = Ui.Pilule(tags[i], conseils[i].bon ? Palette.Valide : Palette.Attention, conseils[i].bon ? "valide" : "attention");
                    pill.style.marginRight = 5;
                    pill.style.marginBottom = 3;
                    pilules.Add(pill);
                }
                panneau.Add(pilules);
            }

            var reglages = Ui.Ligne();
            reglages.style.flexWrap = Wrap.Wrap;
            reglages.style.marginTop = 6;
            void Reglage(string nom, float metres, float pas, float min, float max, Action<float> changer)
            {
                var bloc = Ui.Ligne();
                bloc.style.backgroundColor = Ui.FondCarte;
                Ui.Remplissage(bloc, 8, 4);
                Ui.Arrondir(bloc, 9);
                Ui.Border(bloc, 1, Ui.Trait);
                bloc.style.marginRight = 6;
                bloc.style.marginBottom = 5;
                var n = Ui.Texte(nom, 12, Palette.TexteDoux, true);
                n.style.marginRight = 6;
                bloc.Add(n);
                var moins = Ui.BoutonPicto("moins", null, () => { changer(Mathf.Max(min, metres - pas)); Setup.Signaler(); }, false, 11);
                Ui.Remplissage(moins, 5, 5);
                bloc.Add(moins);
                var v = Ui.Texte(Mathf.RoundToInt(metres * 100f) + " cm", 13, Palette.Texte, true);
                v.style.width = 54;
                v.style.unityTextAlign = TextAnchor.MiddleCenter;
                bloc.Add(v);
                var plus = Ui.BoutonPicto("plus", null, () => { changer(Mathf.Min(max, metres + pas)); Setup.Signaler(); }, false, 11);
                Ui.Remplissage(plus, 5, 5);
                bloc.Add(plus);
                reglages.Add(bloc);
            }
            Reglage(Tr.T("Assise"), etat.hauteurChaise, 0.02f, 0.38f, 0.58f, v => etat.hauteurChaise = v);
            Reglage(Tr.T("Hauteur écran"), etat.hauteurEcran, 0.02f, 0.02f, 0.4f, v => etat.hauteurEcran = v);
            Reglage(Tr.T("Distance yeux"), etat.distanceEcran, 0.04f, 0.38f, 1.02f, v => etat.distanceEcran = v);
            if (bureau != null && bureau.reference.Oui("assis_debout"))
                Reglage(Tr.T("Plateau"), etat.hauteurBureau, 0.03f, 0.62f, 1.27f, v => etat.hauteurBureau = v);
            panneau.Add(reglages);

            var aCorriger = conseils.Where(c => !c.bon).Take(2).ToList();
            foreach (var c in aCorriger) panneau.Add(Ui.LignePoint(c.texte, Palette.Attention, Palette.Texte));
            if (aCorriger.Count == 0)
                foreach (var c in conseils.Take(2)) panneau.Add(Ui.LignePoint(c.texte, Palette.Valide, Palette.Alpha(Palette.Texte, 0.85f)));

            var decor = Ui.Ligne();
            decor.style.marginTop = 6;
            decor.style.flexWrap = Wrap.Wrap;
            void Nuancier(string nom, Color[] couleurs, int actuel, Action<int> choisir)
            {
                var n = Ui.Texte(nom, 12, Palette.TexteDoux, true);
                n.style.marginRight = 6;
                decor.Add(n);
                for (int i = 0; i < couleurs.Length; i++)
                {
                    int index = i;
                    var b = new Button(() => { choisir(index); Setup.Signaler(); });
                    Ui.Nettoyer(b);
                    b.style.width = b.style.height = 22;
                    b.style.marginRight = 5;
                    Ui.Arrondir(b, 11);
                    b.style.backgroundColor = couleurs[i];
                    Ui.Border(b, 2, i == actuel ? Palette.Accent : Ui.Trait);
                    decor.Add(b);
                }
            }
            Nuancier(Tr.T("Mur"), PieceSetup.Murs, Mathf.Clamp(etat.mur, 0, PieceSetup.Murs.Length - 1), i => etat.mur = i);
            var espace = new VisualElement();
            espace.style.width = 14;
            decor.Add(espace);
            Nuancier(Tr.T("Sol"), PieceSetup.Sols, Mathf.Clamp(etat.sol, 0, PieceSetup.Sols.Length - 1), i => etat.sol = i);
            panneau.Add(decor);
            return panneau;
        }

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
