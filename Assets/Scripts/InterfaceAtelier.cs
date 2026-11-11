using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Charpente de l'interface de l'atelier : bandeau du haut, panneau de gauche, panneau de droite,
    // panneau du bas et zone flottante au centre. Le contenu de chaque mode est rempli par
    // VueMontage et VueComprendre, qui ecrivent dans les conteneurs publics ci-dessous.
    [RequireComponent(typeof(UIDocument))]
    public class InterfaceAtelier : MonoBehaviour
    {
        static InterfaceAtelier instance;

        public Atelier atelier;
        public Comprendre comprendre;

        // Conteneurs remplis par les vues
        public VisualElement listeGauche, piedGauche, outilsDroite, listeDroite, ongletsBas, listeBas, ligneScore, barreScore, panneauFlottant, barreOutils;
        public Label titreGauche, titreDroite, texteDroite, titreBas, infoBas, texteScore, titreScore, aide;
        public int ongletBas;

        UIDocument document;
        Camera cam;
        VisualElement bandeauHaut, zoneMilieu, blocObjectif, coucheEtiquettes, panneauGuide;
        Label texteBudget, bulle;
        Button boutonMonter, boutonComprendre, boutonGamer, boutonIA, boutonAllumer;
        readonly Dictionary<Noeud, Label> etiquettes = new Dictionary<Noeud, Label>();
        readonly List<Label> etiquettesDebit = new List<Label>();
        readonly Dictionary<Emplacement, Button> etiquettesLibres = new Dictionary<Emplacement, Button>();
        readonly Dictionary<Finition, Button> etiquettesGestes = new Dictionary<Finition, Button>();
        VisualElement coucheReperes, coucheEclatee;
        readonly Dictionary<Emplacement, Label> etiquettesEclatee = new Dictionary<Emplacement, Label>();
        Label indicePhoto;
        float finBulle;

        void Start()
        {
            instance = this;
            document = GetComponent<UIDocument>();
            atelier = FindFirstObjectByType<Atelier>();
            comprendre = atelier.Comprendre;
            cam = Camera.main;
            Reglages.Initialiser(document);
            Construire();
            atelier.Config.Changee += _ => Rafraichir();
            atelier.SelectionChangee += Rafraichir;
            comprendre.Change += Rafraichir;
            atelier.EtatChange += Rafraichir;
            atelier.Message += MontrerBulle;
            FiltresCatalogue.Change += Rafraichir;
            atelier.Banc.Change += SurBanc;
            atelier.Tutoriel.Change += Rafraichir;
            atelier.PhotoChange += Rafraichir;
            atelier.Historique.Change += Rafraichir;
            atelier.Eclatee.Change += Rafraichir;
            atelier.Photo.Change += Rafraichir;
            atelier.Panne.Change += Rafraichir;
            atelier.Annees.Change += Rafraichir;
            atelier.Reconnaissance.Change += Rafraichir;
            atelier.InterfaceChange += Rafraichir;
            atelier.Config.BiosChange += Rafraichir;
            gameObject.AddComponent<InterfaceMenus>();
            Rafraichir();
        }

        void OnDestroy() => FiltresCatalogue.Change -= Rafraichir;

        // Vrai quand le joueur tape dans un champ de texte : les raccourcis du clavier se taisent.
        public static bool SaisieEnCours
        {
            get
            {
                if (instance == null || instance.document == null) return false;
                var foyer = instance.document.rootVisualElement?.focusController?.focusedElement as VisualElement;
                for (var e = foyer; e != null; e = e.parent)
                    if (e is TextField) return true;
                return false;
            }
        }

        // Vrai si la souris est au-dessus d'un panneau de l'interface (coordonnees ecran, origine en bas).
        public static bool PointeurSurInterface(Vector2 positionEcran)
        {
            if (instance == null || instance.document == null) return false;
            var racine = instance.document.rootVisualElement;
            if (racine?.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(racine.panel, new Vector2(positionEcran.x, Screen.height - positionEcran.y));
            return racine.panel.Pick(p) != null;
        }

        // Reconstruit toute l'interface (changement de langue ou de taille de texte).
        public static void ToutReconstruire()
        {
            if (instance == null) return;
            instance.Construire();
            instance.Rafraichir();
        }

        // ------------------------------------------------------------ construction

        void Construire()
        {
            var racine = document.rootVisualElement;
            // On garde les ecrans ajoutes par d'autres composants (menus) : seuls nos elements sont refaits.
            if (coucheEtiquettes != null) coucheEtiquettes.RemoveFromHierarchy();
            if (coucheReperes != null) coucheReperes.RemoveFromHierarchy();
            if (coucheEclatee != null) coucheEclatee.RemoveFromHierarchy();
            if (indicePhoto != null) indicePhoto.RemoveFromHierarchy();
            etiquettesEclatee.Clear();
            etiquettesLibres.Clear();
            etiquettesGestes.Clear();
            if (bandeauHaut != null) bandeauHaut.RemoveFromHierarchy();
            if (zoneMilieu != null) zoneMilieu.RemoveFromHierarchy();
            if (bulle != null) bulle.RemoveFromHierarchy();
            if (panneauGuide != null) panneauGuide.RemoveFromHierarchy();
            etiquettes.Clear();
            etiquettesDebit.Clear();

            racine.pickingMode = PickingMode.Ignore;
            Ui.AppliquerPolice(racine);
            racine.style.flexGrow = 1;
            racine.style.paddingLeft = racine.style.paddingRight = racine.style.paddingTop = racine.style.paddingBottom = 20;

            // Etiquettes posees sur la vue 3D (mode Comprendre), sous les panneaux.
            coucheEtiquettes = new VisualElement();
            coucheEtiquettes.pickingMode = PickingMode.Ignore;
            coucheEtiquettes.style.position = Position.Absolute;
            coucheEtiquettes.style.left = coucheEtiquettes.style.top = coucheEtiquettes.style.right = coucheEtiquettes.style.bottom = 0;
            racine.Insert(0, coucheEtiquettes);
            foreach (Noeud n in Enum.GetValues(typeof(Noeud)))
            {
                var e = Ui.Texte(Comprendre.Nom(n), 14, Palette.Texte, true);
                e.pickingMode = PickingMode.Ignore;
                e.style.position = Position.Absolute;
                e.style.backgroundColor = Ui.Fond;
                e.style.paddingLeft = e.style.paddingRight = 8;
                e.style.paddingTop = e.style.paddingBottom = 3;
                Ui.Arrondir(e, 6);
                coucheEtiquettes.Add(e);
                etiquettes[n] = e;
            }

            // Petites etiquettes de debit, une par flux affiche.
            for (int i = 0; i < 6; i++)
            {
                var d = Ui.Texte("", 12, Palette.Texte, true);
                d.pickingMode = PickingMode.Ignore;
                d.style.position = Position.Absolute;
                d.style.backgroundColor = Palette.Alpha(Palette.Ombre, 0.85f);
                d.style.paddingLeft = d.style.paddingRight = 5;
                d.style.paddingTop = d.style.paddingBottom = 1;
                Ui.Arrondir(d, 4);
                coucheEtiquettes.Add(d);
                etiquettesDebit.Add(d);
            }

            // Etiquettes des emplacements libres (mode Monter) : un clic choisit l'emplacement.
            coucheReperes = new VisualElement();
            coucheReperes.pickingMode = PickingMode.Ignore;
            coucheReperes.style.position = Position.Absolute;
            coucheReperes.style.left = coucheReperes.style.top = coucheReperes.style.right = coucheReperes.style.bottom = 0;
            racine.Insert(1, coucheReperes);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var emplacement = e;
                var b = new Button(() => atelier.Selectionner(emplacement));
                Ui.Nettoyer(b);
                b.focusable = false;
                b.style.position = Position.Absolute;
                b.style.fontSize = 13;
                b.style.unityFontStyleAndWeight = FontStyle.Bold;
                b.style.paddingLeft = b.style.paddingRight = 8;
                b.style.paddingTop = b.style.paddingBottom = 3;
                b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = b.style.borderBottomWidth = 1;
                Ui.Arrondir(b, 6);
                b.style.display = DisplayStyle.None;
                coucheReperes.Add(b);
                etiquettesLibres[e] = b;
            }

            // Etiquettes vertes des gestes a faire : un clic fait le geste.
            foreach (var f in Finitions.Toutes)
            {
                var finition = f;
                var b = new Button(() => atelier.Faire(finition));
                Ui.Nettoyer(b);
                b.focusable = false;
                b.style.position = Position.Absolute;
                b.style.fontSize = 13;
                b.style.unityFontStyleAndWeight = FontStyle.Bold;
                b.style.paddingLeft = b.style.paddingRight = 9;
                b.style.paddingTop = b.style.paddingBottom = 3;
                b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = b.style.borderBottomWidth = 1;
                b.style.borderLeftColor = b.style.borderRightColor = b.style.borderTopColor = b.style.borderBottomColor = Palette.Valide;
                b.style.backgroundColor = Palette.Alpha(Color.Lerp(Palette.Valide, Palette.Ombre, 0.82f), 0.95f);
                b.style.color = Palette.Valide;
                Ui.Arrondir(b, 11);
                b.style.display = DisplayStyle.None;
                coucheReperes.Add(b);
                etiquettesGestes[f] = b;
            }

            // Etiquettes de la vue eclatee : le nom de chaque piece, pres d'elle.
            coucheEclatee = new VisualElement();
            coucheEclatee.pickingMode = PickingMode.Ignore;
            coucheEclatee.style.position = Position.Absolute;
            coucheEclatee.style.left = coucheEclatee.style.top = coucheEclatee.style.right = coucheEclatee.style.bottom = 0;
            racine.Insert(1, coucheEclatee);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var l = Ui.Texte(Catalogue.Nom(e), 14, Palette.Texte, true);
                l.pickingMode = PickingMode.Ignore;
                l.style.position = Position.Absolute;
                l.style.backgroundColor = Ui.Fond;
                l.style.paddingLeft = l.style.paddingRight = 9;
                l.style.paddingTop = l.style.paddingBottom = 3;
                l.style.borderLeftWidth = 3;
                l.style.borderLeftColor = Palette.Accent;
                Ui.Arrondir(l, 6);
                coucheEclatee.Add(l);
                etiquettesEclatee[e] = l;
            }

            // Aide du mode photo, en bas de l'ecran.
            indicePhoto = Ui.Texte("", 15, Palette.Texte, true);
            indicePhoto.pickingMode = PickingMode.Ignore;
            indicePhoto.style.position = Position.Absolute;
            indicePhoto.style.bottom = 26;
            indicePhoto.style.left = indicePhoto.style.right = 0;
            indicePhoto.style.unityTextAlign = TextAnchor.MiddleCenter;
            indicePhoto.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 8, color = Color.black };
            indicePhoto.style.display = DisplayStyle.None;
            racine.Add(indicePhoto);

            // ---- Bandeau du haut
            bandeauHaut = Ui.Panneau();
            bandeauHaut.style.flexDirection = FlexDirection.Row;
            bandeauHaut.style.alignItems = Align.Center;
            bandeauHaut.style.justifyContent = Justify.SpaceBetween;
            bandeauHaut.style.marginBottom = 16;
            racine.Insert(1, bandeauHaut);

            var titres = new VisualElement();
            titres.Add(Ui.Texte("PC Architecte", 30, Palette.Texte, true));
            titres.Add(Ui.Texte(Tr.T("Comprendre et monter un ordinateur de 2026"), 16, Palette.TexteDoux));
            bandeauHaut.Add(titres);

            var modes = Ui.Ligne();
            boutonMonter = Ui.Bouton(Tr.T("1. Monter"), () => comprendre.Activer(false));
            boutonComprendre = Ui.Bouton(Tr.T("2. Comprendre"), () => comprendre.Activer(true));
            boutonComprendre.style.marginLeft = 8;
            modes.Add(boutonMonter);
            modes.Add(boutonComprendre);
            bandeauHaut.Add(modes);

            boutonAllumer = Ui.Bouton(Tr.T("Allumer le PC"), () => { if (atelier.Banc.Etat == EtatBanc.Eteint) atelier.Banc.Allumer(); else atelier.Banc.Eteindre(); });
            boutonAllumer.style.marginLeft = 24;
            modes.Add(boutonAllumer);

            blocObjectif = Ui.Ligne();
            blocObjectif.Add(Ui.Texte(Tr.T("Objectif :"), 18, Palette.TexteDoux));
            boutonGamer = Ui.Bouton(Tr.T("PC gamer"), () => atelier.Config.DefinirObjectif(Objectif.Gamer));
            boutonIA = Ui.Bouton(Tr.T("PC pour l'IA"), () => atelier.Config.DefinirObjectif(Objectif.IA));
            boutonGamer.style.marginLeft = 12;
            boutonIA.style.marginLeft = 8;
            blocObjectif.Add(boutonGamer);
            blocObjectif.Add(boutonIA);
            bandeauHaut.Add(blocObjectif);

            var droiteHaut = Ui.Ligne();
            bandeauHaut.Add(droiteHaut);
            var budget = new VisualElement();
            budget.style.alignItems = Align.FlexEnd;
            budget.style.marginRight = 18;
            budget.Add(Ui.Texte(Tr.T("Prix indicatif"), 14, Palette.TexteDoux));
            texteBudget = Ui.Texte("0 €", 26, Palette.Or, true);
            budget.Add(texteBudget);
            droiteHaut.Add(budget);
            droiteHaut.Add(Ui.Bouton(Tr.T("Menu"), () => atelier.AllerA(EtatJeu.Pause)));

            // ---- Zone centrale
            zoneMilieu = new VisualElement();
            zoneMilieu.pickingMode = PickingMode.Ignore;
            zoneMilieu.style.flexDirection = FlexDirection.Row;
            zoneMilieu.style.flexGrow = 1;
            racine.Insert(2, zoneMilieu);

            // Gauche
            var gauche = Ui.Panneau();
            gauche.style.width = 340;
            gauche.style.alignSelf = Align.FlexStart;
            gauche.style.maxHeight = Length.Percent(100);
            titreGauche = Ui.Texte("", 20, Palette.Texte, true);
            gauche.Add(titreGauche);
            var defilementGauche = Ui.Defilement();
            defilementGauche.style.marginTop = 10;
            gauche.Add(defilementGauche);
            listeGauche = defilementGauche.contentContainer;
            piedGauche = new VisualElement();
            gauche.Add(piedGauche);
            zoneMilieu.Add(gauche);

            // Centre : vue 3D libre, zone flottante, aide, panneau du bas
            var centre = new VisualElement();
            centre.pickingMode = PickingMode.Ignore;
            centre.style.flexGrow = 1;
            centre.style.flexShrink = 1;
            centre.style.justifyContent = Justify.FlexEnd;
            centre.style.paddingLeft = centre.style.paddingRight = 16;
            zoneMilieu.Add(centre);

            panneauFlottant = Ui.Panneau();
            panneauFlottant.style.marginBottom = 10;
            panneauFlottant.style.display = DisplayStyle.None;
            centre.Add(panneauFlottant);

            // Barre d'outils posee sur un fond sombre : la scene ne doit pas se voir a travers les boutons.
            barreOutils = Ui.Ligne();
            barreOutils.style.flexWrap = Wrap.Wrap;
            barreOutils.style.justifyContent = Justify.Center;
            barreOutils.style.alignSelf = Align.Center;
            barreOutils.style.backgroundColor = Ui.Fond;
            barreOutils.style.paddingLeft = barreOutils.style.paddingRight = 8;
            barreOutils.style.paddingTop = 6;
            barreOutils.style.paddingBottom = 0;
            barreOutils.style.marginBottom = 6;
            barreOutils.style.borderLeftWidth = barreOutils.style.borderRightWidth = barreOutils.style.borderTopWidth = barreOutils.style.borderBottomWidth = 1;
            barreOutils.style.borderLeftColor = barreOutils.style.borderRightColor = barreOutils.style.borderTopColor = barreOutils.style.borderBottomColor = Ui.Trait;
            Ui.Arrondir(barreOutils, 14);
            centre.Add(barreOutils);

            aide = Ui.Texte("", 14, Palette.TexteDoux);
            aide.pickingMode = PickingMode.Ignore;
            aide.style.unityTextAlign = TextAnchor.MiddleCenter;
            aide.style.marginBottom = 8;
            centre.Add(aide);

            var bas = Ui.Panneau();
            centre.Add(bas);
            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            bas.Add(enTete);
            titreBas = Ui.Texte("", 20, Palette.Texte, true);
            enTete.Add(titreBas);
            infoBas = Ui.Texte("", 15, Palette.TexteDoux);
            enTete.Add(infoBas);
            ongletsBas = new VisualElement();
            ongletsBas.style.marginTop = 6;
            bas.Add(ongletsBas);

            ligneScore = Ui.Ligne();
            ligneScore.style.marginTop = 6;
            bas.Add(ligneScore);
            titreScore = Ui.Texte("", 15, Palette.TexteDoux);
            titreScore.style.width = 150;
            ligneScore.Add(titreScore);
            barreScore = Ui.Jauge(ligneScore);
            texteScore = Ui.Texte("0", 20, Palette.Texte, true);
            texteScore.style.width = 90;
            texteScore.style.unityTextAlign = TextAnchor.MiddleRight;
            ligneScore.Add(texteScore);

            listeBas = new VisualElement();
            listeBas.style.marginTop = 6;
            bas.Add(listeBas);

            // Droite
            var droite = Ui.Panneau();
            droite.style.width = 430;
            titreDroite = Ui.Texte("", 22, Palette.Accent, true);
            droite.Add(titreDroite);
            texteDroite = Ui.Paragraphe("", 15, Palette.Texte);
            texteDroite.style.marginTop = 6;
            texteDroite.style.marginBottom = 8;
            droite.Add(texteDroite);
            outilsDroite = new VisualElement();
            droite.Add(outilsDroite);
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            droite.Add(defilement);
            listeDroite = defilement.contentContainer;
            zoneMilieu.Add(droite);

            // Bulle : phrase courte en reaction a un geste (refus, finition), en haut de la vue 3D.
            bulle = Ui.Paragraphe("", 17, Palette.Texte, true);
            bulle.pickingMode = PickingMode.Ignore;
            bulle.style.position = Position.Absolute;
            bulle.style.top = 132;
            bulle.style.left = 400;
            bulle.style.right = 490;
            bulle.style.unityTextAlign = TextAnchor.MiddleCenter;
            bulle.style.backgroundColor = Ui.Fond;
            bulle.style.paddingLeft = bulle.style.paddingRight = 18;
            bulle.style.paddingTop = bulle.style.paddingBottom = 10;
            bulle.style.borderLeftWidth = 5;
            Ui.Arrondir(bulle, 10);
            bulle.style.display = DisplayStyle.None;
            racine.Insert(3, bulle);

            // Guide du premier montage : consigne en cours, en haut de la vue 3D.
            panneauGuide = Ui.Panneau();
            panneauGuide.style.position = Position.Absolute;
            panneauGuide.style.top = 126;
            panneauGuide.style.left = 400;
            panneauGuide.style.right = 490;
            panneauGuide.style.borderLeftWidth = 5;
            panneauGuide.style.borderLeftColor = Palette.Or;
            panneauGuide.style.display = DisplayStyle.None;
            racine.Insert(4, panneauGuide);
        }

        // ------------------------------------------------------------ mise a jour

        public void Rafraichir()
        {
            var rapport = Diagnostic.Analyser(atelier.Config);
            bool modeComprendre = comprendre.Actif;

            // Sur l'ecran titre, l'interface de l'atelier s'efface devant la scene.
            bool menu = atelier.Etat == EtatJeu.Titre || atelier.Etat == EtatJeu.Defis || atelier.FichePhoto != null || atelier.Photo.Actif;
            var affichage = menu ? DisplayStyle.None : DisplayStyle.Flex;
            bandeauHaut.style.display = affichage;
            zoneMilieu.style.display = affichage;
            if (menu) bulle.style.display = DisplayStyle.None;

            bool annees = atelier.Annees.Actif && !menu && !modeComprendre;
            bool guide = (atelier.Tutoriel.Actif || annees) && !menu;
            panneauGuide.style.display = guide ? DisplayStyle.Flex : DisplayStyle.None;
            if (annees) VueOutils.Annees(panneauGuide, atelier);
            else if (guide) atelier.Tutoriel.Remplir(panneauGuide);
            indicePhoto.style.display = atelier.Photo.Actif && !atelier.Photo.Prise ? DisplayStyle.Flex : DisplayStyle.None;
            indicePhoto.text = Tr.T("Mode photo  ·  Glisser : tourner  ·  Molette : zoomer  ·  Entrée : enregistrer l'image  ·  Échap : quitter")
                + (atelier.Photo.Message != null ? "\n" + atelier.Photo.Message : "");
            // La bulle passe sous le guide quand il est affiche.
            bulle.style.top = guide ? 262 : 132;

            Ui.Activer(boutonMonter, !modeComprendre);
            Ui.Activer(boutonComprendre, modeComprendre);
            bool allume = atelier.Banc.Etat != EtatBanc.Eteint;
            boutonAllumer.text = allume ? Tr.T("Éteindre le PC") : Tr.T("Allumer le PC");
            boutonAllumer.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            // Le bouton s'eclaire quand le PC est pret a demarrer : c'est l'etape suivante.
            Ui.Activer(boutonAllumer, !allume && rapport.Pret);
            Ui.Activer(boutonGamer, atelier.Config.Objectif == Objectif.Gamer);
            Ui.Activer(boutonIA, atelier.Config.Objectif == Objectif.IA);
            blocObjectif.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            ligneScore.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            texteBudget.text = Tr.Prix(rapport.prixTotal);
            bool depasse = atelier.Config.Budget > 0 && rapport.prixTotal > atelier.Config.Budget;
            texteBudget.style.color = depasse ? Palette.Erreur : Palette.Or;

            panneauFlottant.style.display = DisplayStyle.None;
            panneauFlottant.Clear();
            // Le BIOS change le fond et la police du panneau : on les rend a chaque fois.
            panneauFlottant.style.backgroundColor = Ui.Fond;
            panneauFlottant.style.borderLeftColor = panneauFlottant.style.borderRightColor = panneauFlottant.style.borderTopColor = panneauFlottant.style.borderBottomColor = Ui.Trait;
            panneauFlottant.style.unityFontDefinition = StyleKeyword.Null;
            listeGauche.Clear();
            piedGauche.Clear();
            outilsDroite.Clear();
            listeDroite.Clear();
            ongletsBas.Clear();
            listeBas.Clear();
            if (modeComprendre) VueComprendre.Remplir(this);
            else VueMontage.Remplir(this, rapport);
            if (!modeComprendre && atelier.Banc.Etat != EtatBanc.Eteint)
            {
                // Le moniteur du banc d'essai passe devant tout autre contenu flottant.
                panneauFlottant.style.display = DisplayStyle.Flex;
                VueBanc.Remplir(panneauFlottant, atelier.Banc);
            }
            if (!menu) VueOutils.RemplirFlottant(this);
            VueOutils.RemplirBarre(this, rapport);
            PlacerEtiquettes();
        }

        // Pendant le test, la barre avance a chaque image : on ne reconstruit que si l'etat change.
        void SurBanc()
        {
            if (VueBanc.DoitReconstruire(atelier.Banc)) Rafraichir();
            else VueBanc.Avancer(atelier.Banc);
        }

        void MontrerBulle(string texte, Niveau niveau)
        {
            bulle.text = texte;
            bulle.style.borderLeftColor = Couleur(niveau);
            bulle.style.display = DisplayStyle.Flex;
            bulle.style.opacity = 1f;
            // Temps de lecture proportionne a la longueur de la phrase.
            finBulle = Time.unscaledTime + Mathf.Clamp(texte.Length * 0.06f, 3f, 9f);
        }

        public static Color Couleur(Niveau n) =>
            n == Niveau.Erreur ? Palette.Erreur : n == Niveau.Attention ? Palette.Attention : n == Niveau.Ok ? Palette.Valide : Palette.Accent;

        void Update()
        {
            PlacerEtiquettes();
            Raccourcis();
            if (bulle != null && bulle.style.display == DisplayStyle.Flex)
            {
                float reste = finBulle - Time.unscaledTime;
                bulle.style.opacity = Mathf.Clamp01(reste / 0.5f);
                if (reste <= 0) bulle.style.display = DisplayStyle.None;
            }
        }

        // Raccourcis du clavier et de la manette, dans l'atelier.
        void Raccourcis()
        {
            if (atelier.Etat != EtatJeu.Atelier || SaisieEnCours || atelier.Photo.Actif) return;
            var clavier = UnityEngine.InputSystem.Keyboard.current;
            if (clavier != null)
            {
                bool ctrl = clavier.ctrlKey.isPressed;
                if (clavier.digit1Key.wasPressedThisFrame || clavier.numpad1Key.wasPressedThisFrame) comprendre.Activer(false);
                if (clavier.digit2Key.wasPressedThisFrame || clavier.numpad2Key.wasPressedThisFrame) comprendre.Activer(true);
                if (!comprendre.Actif)
                {
                    if (ctrl && clavier.zKey.wasPressedThisFrame) { if (clavier.shiftKey.isPressed) atelier.Historique.Retablir(); else atelier.Historique.Annuler(); }
                    if (ctrl && clavier.yKey.wasPressedThisFrame) atelier.Historique.Retablir();
                    if (!ctrl && clavier.eKey.wasPressedThisFrame && !atelier.Reconnaissance.Actif) atelier.Eclatee.Basculer();
                    if (!ctrl && clavier.pKey.wasPressedThisFrame) atelier.Photo.Entrer();
                }
            }
            var manette = UnityEngine.InputSystem.Gamepad.current;
            if (manette == null) return;
            if (manette.selectButton.wasPressedThisFrame) comprendre.Activer(!comprendre.Actif);
            if (comprendre.Actif) return;
            var ordre = (Emplacement[])Enum.GetValues(typeof(Emplacement));
            int i = Array.IndexOf(ordre, atelier.Selection);
            if (manette.rightShoulder.wasPressedThisFrame) atelier.Selectionner(ordre[(i + 1) % ordre.Length]);
            if (manette.leftShoulder.wasPressedThisFrame) atelier.Selectionner(ordre[(i + ordre.Length - 1) % ordre.Length]);
            if (manette.buttonNorth.wasPressedThisFrame) { if (atelier.Banc.Etat == EtatBanc.Eteint) atelier.Banc.Allumer(); else atelier.Banc.Eteindre(); }
            if (manette.buttonWest.wasPressedThisFrame && !atelier.Reconnaissance.Actif) atelier.Eclatee.Basculer();
            // Premiere pression sur la croix : le curseur se pose sur le catalogue, puis la croix navigue d'un bouton a l'autre.
            var foyer = document.rootVisualElement.focusController?.focusedElement;
            if (foyer == null && (manette.dpad.ReadValue().sqrMagnitude > 0.5f || manette.leftStick.ReadValue().sqrMagnitude > 0.5f))
            {
                var premier = listeDroite.Q<Button>();
                premier?.Focus();
            }
        }

        // Une etiquette par emplacement libre : pleine et bleue pour celui qui est choisi, discrete pour les autres.
        void PlacerReperes()
        {
            PlacerEclatee();
            if (coucheReperes == null) return;
            // Un panneau ouvert au centre (conseiller, BIOS...) passe devant : les etiquettes s'effacent.
            bool visibles = atelier.ReperesVisibles && panneauFlottant.style.display == DisplayStyle.None;
            coucheReperes.style.display = visibles ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visibles || cam == null || coucheReperes.panel == null) return;
            var posees = new List<Rect>();
            // Le panneau du guide (ou de la mise a niveau) passe devant : on n'y pose pas d'etiquette.
            if (panneauGuide.style.display == DisplayStyle.Flex) posees.Add(panneauGuide.worldBound);
            foreach (var paire in etiquettesLibres)
            {
                var b = paire.Value;
                bool libre = atelier.EstLibre(paire.Key);
                b.style.display = libre ? DisplayStyle.Flex : DisplayStyle.None;
                if (!libre) continue;
                bool choisi = paire.Key == atelier.Selection;
                string texte = choisi ? Tr.T("{0} : pose une pièce ici", Catalogue.Nom(paire.Key)) : "+ " + Catalogue.Nom(paire.Key);
                if (b.text != texte) b.text = texte;
                Color bord = choisi ? Palette.Accent : Palette.Or;
                b.style.color = choisi ? Palette.Ombre : Palette.Or;
                b.style.backgroundColor = choisi ? Palette.Accent : Ui.Fond;
                b.style.borderLeftColor = b.style.borderRightColor = b.style.borderTopColor = b.style.borderBottomColor = bord;
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheReperes.panel, ModelesPieces.PositionRepere(paire.Key, atelier.Config), cam);
                float largeur = float.IsNaN(b.resolvedStyle.width) ? 0 : b.resolvedStyle.width;
                // Deux etiquettes ne se recouvrent pas : la seconde descend d'une ligne.
                var place = new Rect(p.x - largeur * 0.5f, p.y - 12, largeur, 24);
                for (int essai = 0; essai < 4 && posees.Exists(r => r.Overlaps(place)); essai++) place.y += 26;
                if (panneauGuide.style.display == DisplayStyle.Flex && panneauGuide.worldBound.Overlaps(place)) { b.style.display = DisplayStyle.None; continue; }
                posees.Add(place);
                b.style.left = place.x;
                b.style.top = place.y;
            }
            // Gestes a faire : le verbe seul (« Brancher », « Visser »), le detail est dans la liste de gauche.
            foreach (var paire in etiquettesGestes)
            {
                var b = paire.Value;
                bool aFaire = atelier.Config.Disponible(paire.Key);
                b.style.display = aFaire ? DisplayStyle.Flex : DisplayStyle.None;
                if (!aFaire) continue;
                string nom = Finitions.Nom(paire.Key);
                int espace = nom.IndexOf(' ');
                string texte = espace > 0 ? nom.Substring(0, espace) : nom;
                if (b.text != texte) b.text = texte;
                b.tooltip = nom;
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheReperes.panel, ModelesFinitions.PositionRepere(paire.Key, atelier.Config), cam);
                float largeur = float.IsNaN(b.resolvedStyle.width) ? 0 : b.resolvedStyle.width;
                var place = new Rect(p.x - largeur * 0.5f, p.y - 12, largeur, 24);
                for (int essai = 0; essai < 4 && posees.Exists(r => r.Overlaps(place)); essai++) place.y += 26;
                if (panneauGuide.style.display == DisplayStyle.Flex && panneauGuide.worldBound.Overlaps(place)) { b.style.display = DisplayStyle.None; continue; }
                posees.Add(place);
                b.style.left = place.x;
                b.style.top = place.y;
            }
        }

        // Vue eclatee : chaque piece ecartee porte son nom.
        void PlacerEclatee()
        {
            if (coucheEclatee == null) return;
            bool visibles = atelier.Eclatee.Part > 0.85f && atelier.Etat == EtatJeu.Atelier && !atelier.Photo.Actif && !comprendre.Actif;
            coucheEclatee.style.display = visibles ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visibles || cam == null || coucheEclatee.panel == null) return;
            var posees = new List<Rect>();
            foreach (var paire in etiquettesEclatee)
            {
                var l = paire.Value;
                bool montee = atelier.Eclatee.Centres.TryGetValue(paire.Key, out var centre) && (atelier.Config.Obtenir(paire.Key) != null);
                l.style.display = montee ? DisplayStyle.Flex : DisplayStyle.None;
                if (!montee) continue;
                string texte = Catalogue.Nom(paire.Key) + "\n" + Tr.T(atelier.Config.Obtenir(paire.Key).nom);
                if (l.text != texte) l.text = texte;
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheEclatee.panel, centre, cam);
                float largeur = float.IsNaN(l.resolvedStyle.width) ? 0 : l.resolvedStyle.width;
                float hauteur = float.IsNaN(l.resolvedStyle.height) ? 40 : l.resolvedStyle.height;
                // Deux etiquettes ne se recouvrent pas : la suivante descend.
                var place = new Rect(p.x - largeur * 0.5f, p.y - hauteur * 0.5f, largeur, hauteur);
                for (int essai = 0; essai < 6 && posees.Exists(r => r.Overlaps(place)); essai++) place.y += hauteur * 0.55f;
                posees.Add(place);
                l.style.left = place.x;
                l.style.top = place.y;
            }
        }

        // Les etiquettes du mode Comprendre suivent leurs points 3D a chaque image.
        void PlacerEtiquettes()
        {
            PlacerReperes();
            if (coucheEtiquettes == null) return;
            bool visibles = comprendre.Actif && comprendre.Blocage == null && atelier.Etat != EtatJeu.Titre && atelier.Etat != EtatJeu.Defis;
            coucheEtiquettes.style.display = visibles ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visibles || cam == null || coucheEtiquettes.panel == null) return;
            foreach (var paire in etiquettes)
            {
                Vector3 monde = Comprendre.Position(paire.Key) + new Vector3(0, paire.Key == Noeud.Ecran ? 1.15f : 0.42f, 0);
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheEtiquettes.panel, monde, cam);
                var e = paire.Value;
                float largeur = float.IsNaN(e.resolvedStyle.width) ? 0 : e.resolvedStyle.width;
                e.style.left = p.x - largeur * 0.5f;
                e.style.top = p.y - 12;
                bool actif = comprendre.EstActif(paire.Key);
                e.style.color = actif ? Palette.Ombre : Palette.TexteDoux;
                e.style.backgroundColor = actif ? Palette.Texte : Ui.Fond;
            }

            // Debit de chaque flux de l'etape, pose au coude de son trajet.
            var etape = comprendre.EtapeCourante;
            for (int i = 0; i < etiquettesDebit.Count; i++)
            {
                var d = etiquettesDebit[i];
                if (etape == null || i >= etape.liens.Count) { d.style.display = DisplayStyle.None; continue; }
                var lien = etape.liens[i];
                string debit = Debits.De(lien, atelier.Config).debit;
                if (string.IsNullOrEmpty(debit)) { d.style.display = DisplayStyle.None; continue; }
                d.style.display = DisplayStyle.Flex;
                d.text = debit;
                d.style.color = lien.sature ? Palette.Erreur : lien.couleur;
                Vector2 q = RuntimePanelUtils.CameraTransformWorldToPanel(coucheEtiquettes.panel, Comprendre.PointDebit(lien.de, lien.vers), cam);
                d.style.left = q.x + 8;
                d.style.top = q.y - 22;
            }
        }
    }
}
