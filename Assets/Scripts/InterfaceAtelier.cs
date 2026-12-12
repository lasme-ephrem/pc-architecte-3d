using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Charpente de l'interface de l'atelier : bandeau du haut, panneau de gauche, panneau de droite,
    // panneau du bas, zone flottante au centre et fenetre modale. Le contenu de chaque mode est rempli par
    // VueMontage et VueComprendre, qui ecrivent dans les conteneurs publics ci-dessous.
    [RequireComponent(typeof(UIDocument))]
    public class InterfaceAtelier : MonoBehaviour
    {
        static InterfaceAtelier instance;
        static bool basReplie;      // panneau du bas reduit a son titre, pour laisser la place a la vue 3D

        public Atelier atelier;
        public Comprendre comprendre;

        // Conteneurs remplis par les vues
        public VisualElement listeGauche, piedGauche, enteteGauche, outilsDroite, listeDroite, pictoDroite, ongletsBas, listeBas, ligneScore, barreScore, panneauFlottant, barreOutils, modale;
        public Label titreGauche, titreDroite, texteDroite, titreBas, infoBas, texteScore, titreScore, aide;
        public int ongletBas;

        UIDocument document;
        Camera cam;
        VisualElement bandeauHaut, zoneMilieu, blocObjectif, coucheEtiquettes, panneauGuide, coucheModale, corpsBas;
        Label texteBudget, bulle;
        Button boutonMonter, boutonComprendre, boutonGamer, boutonIA, boutonAllumer, boutonEcran, boutonConfig, boutonReplier;
        readonly Dictionary<Noeud, Label> etiquettes = new Dictionary<Noeud, Label>();
        readonly List<Label> etiquettesDebit = new List<Label>();
        readonly Dictionary<Emplacement, Button> etiquettesLibres = new Dictionary<Emplacement, Button>();
        readonly Dictionary<Finition, Button> etiquettesGestes = new Dictionary<Finition, Button>();
        VisualElement coucheReperes, coucheEclatee;
        readonly Dictionary<Emplacement, Label> etiquettesEclatee = new Dictionary<Emplacement, Label>();
        Label indicePhoto;
        float finBulle;
        float prixAffiche = -1f;
        int prixVise;

        void Start()
        {
            instance = this;
            document = GetComponent<UIDocument>();
            atelier = FindAnyObjectByType<Atelier>();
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
            atelier.Config.SystemeChange += Rafraichir;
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
            var dessous = racine.panel.Pick(p);
            return dessous != null && dessous != racine;
        }

        // Reconstruit toute l'interface (changement de langue ou de taille de texte).
        public static void ToutReconstruire()
        {
            if (instance == null) return;
            instance.Construire();
            instance.Rafraichir();
        }

        // ------------------------------------------------------------ construction

        static VisualElement Couche()
        {
            var c = new VisualElement();
            c.pickingMode = PickingMode.Ignore;
            c.style.position = Position.Absolute;
            c.style.left = c.style.top = c.style.right = c.style.bottom = 0;
            return c;
        }

        // Rail qui reunit deux ou trois boutons en un seul controle (modes, objectif).
        static VisualElement Rail()
        {
            var r = Ui.Ligne();
            r.style.backgroundColor = Ui.FondDiscret;
            Ui.Remplissage(r, 3, 3);
            Ui.Arrondir(r, 14);
            return r;
        }

        void Construire()
        {
            var racine = document.rootVisualElement;
            // On garde les ecrans ajoutes par d'autres composants (menus) : seuls nos elements sont refaits.
            foreach (var e in new VisualElement[] { coucheEtiquettes, coucheReperes, coucheEclatee, indicePhoto, bandeauHaut, zoneMilieu, bulle, panneauGuide, coucheModale })
                if (e != null) e.RemoveFromHierarchy();
            etiquettesEclatee.Clear();
            etiquettesLibres.Clear();
            etiquettesGestes.Clear();
            etiquettes.Clear();
            etiquettesDebit.Clear();

            racine.pickingMode = PickingMode.Position;   // voir Pointeur : la racine donne sa forme au pointeur au-dessus de la vue 3D
            Ui.AppliquerPolice(racine);
            racine.style.flexGrow = 1;
            racine.style.paddingLeft = racine.style.paddingRight = racine.style.paddingTop = racine.style.paddingBottom = 16;

            // Etiquettes posees sur la vue 3D (mode Comprendre), sous les panneaux.
            coucheEtiquettes = Couche();
            racine.Insert(0, coucheEtiquettes);
            foreach (Noeud n in Enum.GetValues(typeof(Noeud)))
            {
                var e = Ui.Texte(Comprendre.Nom(n), 14, Palette.Texte, true);
                e.pickingMode = PickingMode.Ignore;
                e.style.position = Position.Absolute;
                e.style.backgroundColor = Ui.Fond;
                Ui.Remplissage(e, 8, 3);
                Ui.Arrondir(e, 7);
                coucheEtiquettes.Add(e);
                etiquettes[n] = e;
            }

            // Petites etiquettes de debit, une par flux affiche.
            for (int i = 0; i < 6; i++)
            {
                var d = Ui.Texte("", 12, Palette.Texte, true);
                d.pickingMode = PickingMode.Ignore;
                d.style.position = Position.Absolute;
                d.style.backgroundColor = Palette.Alpha(Ui.Encre, 0.88f);
                Ui.Remplissage(d, 5, 1);
                Ui.Arrondir(d, 5);
                coucheEtiquettes.Add(d);
                etiquettesDebit.Add(d);
            }

            // Etiquettes des emplacements libres (mode Monter) : un clic choisit l'emplacement.
            coucheReperes = Couche();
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
                Ui.Remplissage(b, 9, 3);
                Ui.Border(b, 1, Palette.Or);
                Ui.Arrondir(b, 12);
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
                Ui.Remplissage(b, 10, 3);
                Ui.Border(b, 1, Palette.Valide);
                b.style.backgroundColor = Palette.Alpha(Color.Lerp(Palette.Valide, Ui.Encre, 0.82f), 0.96f);
                b.style.color = Palette.Valide;
                Ui.Arrondir(b, 12);
                b.style.display = DisplayStyle.None;
                coucheReperes.Add(b);
                etiquettesGestes[f] = b;
            }

            // Etiquettes de la vue eclatee : le nom de chaque piece, pres d'elle.
            coucheEclatee = Couche();
            racine.Insert(2, coucheEclatee);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var l = Ui.Texte(Catalogue.Nom(e), 13, Palette.Texte, true);
                l.pickingMode = PickingMode.Ignore;
                l.style.position = Position.Absolute;
                l.style.backgroundColor = Ui.Fond;
                l.style.maxWidth = 300;
                l.style.whiteSpace = WhiteSpace.Normal;
                Ui.Remplissage(l, 9, 4);
                l.style.borderLeftWidth = 3;
                l.style.borderLeftColor = Palette.Accent;
                Ui.Arrondir(l, 8);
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

            // ---- Bandeau du haut : marque, modes, objectif, configuration, mise sous tension, menu
            bandeauHaut = Ui.Panneau();
            Ui.Remplissage(bandeauHaut, 14, 9);
            bandeauHaut.style.flexDirection = FlexDirection.Row;
            bandeauHaut.style.alignItems = Align.Center;
            bandeauHaut.style.marginBottom = 12;
            bandeauHaut.style.flexShrink = 0;
            racine.Insert(3, bandeauHaut);

            var marque = Ui.Ligne();
            var logo = new Image { image = Resources.Load<Texture2D>("Icone"), scaleMode = ScaleMode.ScaleToFit };
            logo.style.width = logo.style.height = 36;
            logo.style.marginRight = 10;
            marque.Add(logo);
            marque.Add(Ui.Texte("PC Architecte", 22, Palette.Texte, true));
            marque.style.width = 300;
            bandeauHaut.Add(marque);

            var modes = Rail();
            boutonMonter = Ui.BoutonPicto("outil", Tr.T("Monter"), () => comprendre.Activer(false));
            boutonComprendre = Ui.BoutonPicto("livre", Tr.T("Comprendre"), () => comprendre.Activer(true));
            modes.Add(boutonMonter);
            modes.Add(boutonComprendre);
            bandeauHaut.Add(modes);

            blocObjectif = Rail();
            blocObjectif.style.marginLeft = 12;
            boutonGamer = Ui.BoutonPicto("manette", Tr.T("PC gamer"), () => atelier.Config.DefinirObjectif(Objectif.Gamer));
            boutonIA = Ui.BoutonPicto("ia", Tr.T("PC pour l'IA"), () => atelier.Config.DefinirObjectif(Objectif.IA));
            blocObjectif.Add(boutonGamer);
            blocObjectif.Add(boutonIA);
            bandeauHaut.Add(blocObjectif);

            bandeauHaut.Add(Ui.Ressort());

            // Le prix du montage ouvre « Ma configuration » : la liste complete, avec references et total.
            boutonConfig = new Button(() => atelier.Ouvrir(Outil.Recap));
            Ui.Nettoyer(boutonConfig);
            boutonConfig.style.flexDirection = FlexDirection.Row;
            boutonConfig.style.alignItems = Align.Center;
            Ui.Remplissage(boutonConfig, 12, 5);
            Ui.Arrondir(boutonConfig, 12);
            Ui.Douceur(boutonConfig);
            boutonConfig.style.backgroundColor = Ui.FondDiscret;
            boutonConfig.RegisterCallback<MouseEnterEvent>(_ => boutonConfig.style.backgroundColor = Ui.FondSurvol);
            boutonConfig.RegisterCallback<MouseLeaveEvent>(_ => boutonConfig.style.backgroundColor = Ui.FondDiscret);
            Ui.SuivreFocus(boutonConfig);
            var pictoListe = Pictos.Creer("liste", 22, Palette.Or);
            pictoListe.style.marginRight = 10;
            boutonConfig.Add(pictoListe);
            var colonnePrix = new VisualElement();
            colonnePrix.pickingMode = PickingMode.Ignore;
            var titrePrix = Ui.TitreSection(Tr.T("Ma configuration"));
            titrePrix.pickingMode = PickingMode.Ignore;
            colonnePrix.Add(titrePrix);
            texteBudget = Ui.Texte("0 €", 22, Palette.Or, true);
            texteBudget.pickingMode = PickingMode.Ignore;
            colonnePrix.Add(texteBudget);
            boutonConfig.Add(colonnePrix);
            bandeauHaut.Add(boutonConfig);

            boutonAllumer = Ui.BoutonPicto("allumer", Tr.T("Allumer le PC"), () => { if (atelier.Banc.Etat == EtatBanc.Eteint) atelier.Banc.Allumer(); else atelier.Banc.Eteindre(); });
            boutonAllumer.style.marginLeft = 10;
            bandeauHaut.Add(boutonAllumer);
            boutonEcran = Ui.BoutonPicto("ecran", Tr.T("Voir l'écran"), () => atelier.OuvrirEcran(), true);
            boutonEcran.style.marginLeft = 8;
            bandeauHaut.Add(boutonEcran);
            var menu = Ui.BoutonPicto("menu", null, () => atelier.AllerA(EtatJeu.Pause), false, 20);
            menu.tooltip = Tr.T("Menu");
            menu.style.marginLeft = 8;
            bandeauHaut.Add(menu);

            // ---- Zone centrale
            zoneMilieu = new VisualElement();
            zoneMilieu.pickingMode = PickingMode.Ignore;
            zoneMilieu.style.flexDirection = FlexDirection.Row;
            zoneMilieu.style.flexGrow = 1;
            zoneMilieu.style.flexShrink = 1;
            racine.Insert(4, zoneMilieu);

            // Gauche
            var gauche = Ui.Panneau();
            Ui.Remplissage(gauche, 14, 14);
            gauche.style.width = 330;
            gauche.style.flexShrink = 0;
            gauche.style.alignSelf = Align.FlexStart;
            gauche.style.maxHeight = Length.Percent(100);
            titreGauche = Ui.Texte("", 20, Palette.Texte, true);
            titreGauche.style.marginLeft = 4;
            gauche.Add(titreGauche);
            enteteGauche = new VisualElement();
            enteteGauche.style.marginLeft = enteteGauche.style.marginRight = 4;
            gauche.Add(enteteGauche);
            var defilementGauche = Ui.Defilement();
            defilementGauche.style.marginTop = 10;
            gauche.Add(defilementGauche);
            listeGauche = defilementGauche.contentContainer;
            piedGauche = new VisualElement();
            piedGauche.style.marginLeft = piedGauche.style.marginRight = 4;
            piedGauche.style.flexShrink = 0;
            enteteGauche.style.flexShrink = 0;
            titreGauche.style.flexShrink = 0;
            gauche.Add(piedGauche);
            zoneMilieu.Add(gauche);

            // Centre : vue 3D libre, zone flottante, barre d'outils, aide, panneau du bas
            var centre = new VisualElement();
            centre.pickingMode = PickingMode.Ignore;
            centre.style.flexGrow = 1;
            centre.style.flexBasis = 0;
            centre.style.flexShrink = 1;
            centre.style.justifyContent = Justify.FlexEnd;
            centre.style.paddingLeft = centre.style.paddingRight = 12;
            zoneMilieu.Add(centre);

            panneauFlottant = Ui.Panneau();
            panneauFlottant.style.marginBottom = 10;
            panneauFlottant.style.display = DisplayStyle.None;
            centre.Add(panneauFlottant);

            // Barre d'outils : une rangee de pictogrammes legendes, sur un fond plein.
            barreOutils = Ui.Ligne();
            barreOutils.style.justifyContent = Justify.Center;
            barreOutils.style.alignSelf = Align.Center;
            barreOutils.style.backgroundColor = Ui.Fond;
            Ui.Remplissage(barreOutils, 6, 5);
            barreOutils.style.marginBottom = 6;
            Ui.Border(barreOutils, 1, Ui.Trait);
            Ui.Arrondir(barreOutils, Ui.Rayon);
            barreOutils.style.maxWidth = Length.Percent(100);
            centre.Add(barreOutils);

            aide = Ui.Texte("", 13, Palette.Alpha(Palette.Texte, 0.7f));
            aide.pickingMode = PickingMode.Ignore;
            aide.style.unityTextAlign = TextAnchor.MiddleCenter;
            aide.style.marginBottom = 8;
            aide.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 4, color = Color.black };
            centre.Add(aide);

            var bas = Ui.Panneau();
            Ui.Remplissage(bas, 16, 12);
            centre.Add(bas);
            var enTete = Ui.Ligne();
            bas.Add(enTete);
            titreBas = Ui.Texte("", 20, Palette.Texte, true);
            enTete.Add(titreBas);
            enTete.Add(Ui.Ressort());
            infoBas = Ui.Texte("", 14, Palette.TexteDoux, true);
            infoBas.style.marginRight = 10;
            enTete.Add(infoBas);
            boutonReplier = Ui.BoutonPicto(basReplie ? "chevron-haut" : "chevron-bas", null, () => { basReplie = !basReplie; Construire(); Rafraichir(); }, false, 14);
            Ui.Remplissage(boutonReplier, 7, 7);
            boutonReplier.tooltip = basReplie ? Tr.T("Déplier") : Tr.T("Replier");
            enTete.Add(boutonReplier);

            ligneScore = Ui.Ligne();
            ligneScore.style.marginTop = 6;
            bas.Add(ligneScore);
            titreScore = Ui.Texte("", 14, Palette.TexteDoux);
            titreScore.style.width = 150;
            ligneScore.Add(titreScore);
            barreScore = Ui.Jauge(ligneScore);
            texteScore = Ui.Texte("0", 20, Palette.Texte, true);
            texteScore.style.width = 90;
            texteScore.style.unityTextAlign = TextAnchor.MiddleRight;
            ligneScore.Add(texteScore);

            corpsBas = new VisualElement();
            corpsBas.style.display = basReplie ? DisplayStyle.None : DisplayStyle.Flex;
            bas.Add(corpsBas);
            ongletsBas = new VisualElement();
            ongletsBas.style.marginTop = 8;
            corpsBas.Add(ongletsBas);
            var details = Ui.Defilement();
            details.style.maxHeight = 174;
            details.style.marginTop = 6;
            listeBas = details.contentContainer;
            corpsBas.Add(details);

            // Droite
            var droite = Ui.Panneau();
            Ui.Remplissage(droite, 14, 14);
            droite.style.width = 430;
            droite.style.flexShrink = 0;
            var enTeteDroite = Ui.Ligne();
            pictoDroite = new VisualElement();
            pictoDroite.style.marginRight = 10;
            enTeteDroite.style.flexShrink = 0;
            enTeteDroite.Add(pictoDroite);
            titreDroite = Ui.Texte("", 22, Palette.Texte, true);
            titreDroite.style.flexGrow = 1;
            titreDroite.style.flexBasis = 0;
            titreDroite.style.whiteSpace = WhiteSpace.Normal;
            enTeteDroite.Add(titreDroite);
            droite.Add(enTeteDroite);
            texteDroite = Ui.Paragraphe("", 14, Palette.Alpha(Palette.Texte, 0.82f));
            texteDroite.style.marginTop = 8;
            texteDroite.style.marginBottom = 4;
            texteDroite.style.flexShrink = 0;
            droite.Add(texteDroite);
            outilsDroite = new VisualElement();
            outilsDroite.style.flexShrink = 0;
            droite.Add(outilsDroite);
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.flexBasis = 0;
            droite.Add(defilement);
            listeDroite = defilement.contentContainer;
            zoneMilieu.Add(droite);

            // Bulle : phrase courte en reaction a un geste (refus, finition), en haut de la vue 3D.
            bulle = Ui.Paragraphe("", 16, Palette.Texte, true);
            bulle.pickingMode = PickingMode.Ignore;
            bulle.style.position = Position.Absolute;
            bulle.style.top = 96;
            bulle.style.left = 374;
            bulle.style.right = 474;
            bulle.style.unityTextAlign = TextAnchor.MiddleCenter;
            bulle.style.backgroundColor = Ui.Fond;
            Ui.Remplissage(bulle, 18, 10);
            bulle.style.borderLeftWidth = 5;
            Ui.Arrondir(bulle, 12);
            bulle.style.display = DisplayStyle.None;
            racine.Insert(5, bulle);

            // Guide du premier montage : consigne en cours, en haut de la vue 3D.
            panneauGuide = Ui.Panneau();
            panneauGuide.style.position = Position.Absolute;
            panneauGuide.style.top = 92;
            panneauGuide.style.left = 374;
            panneauGuide.style.right = 474;
            panneauGuide.style.borderLeftWidth = 5;
            panneauGuide.style.borderLeftColor = Palette.Or;
            panneauGuide.style.display = DisplayStyle.None;
            racine.Insert(6, panneauGuide);

            // Fenetre modale (« Ma configuration », Vue IA...) : un voile sombre, un grand panneau au centre.
            coucheModale = Couche();
            coucheModale.pickingMode = PickingMode.Position;
            coucheModale.style.backgroundColor = Palette.Alpha(Ui.Encre, 0.72f);
            coucheModale.style.alignItems = Align.Center;
            coucheModale.style.justifyContent = Justify.Center;
            coucheModale.style.display = DisplayStyle.None;
            // Un clic sur le voile ferme la fenetre.
            coucheModale.RegisterCallback<PointerDownEvent>(evt => { if (evt.target == coucheModale) atelier.Ouvrir(Outil.Aucun); });
            modale = Ui.Panneau();
            Ui.Remplissage(modale, 24, 20);
            modale.style.width = 1180;
            modale.style.maxWidth = Length.Percent(92);
            modale.style.height = Length.Percent(84);
            coucheModale.Add(modale);
            racine.Insert(7, coucheModale);
            prixAffiche = -1f;
        }

        // ------------------------------------------------------------ mise a jour

        public void Rafraichir()
        {
            var rapport = Diagnostic.Analyser(atelier.Config);
            bool modeComprendre = comprendre.Actif;

            // Sur l'ecran titre, l'interface de l'atelier s'efface devant la scene.
            bool menu = atelier.Etat != EtatJeu.Atelier && atelier.Etat != EtatJeu.Pause && atelier.Etat != EtatJeu.Fin;
            menu |= atelier.FichePhoto != null || atelier.Photo.Actif;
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
            bulle.style.top = guide ? 232 : 96;

            Ui.Activer(boutonMonter, !modeComprendre);
            Ui.Activer(boutonComprendre, modeComprendre);
            bool allume = atelier.Banc.Etat != EtatBanc.Eteint;
            var libelleAllumer = boutonAllumer.Q<Label>("libelle");
            if (libelleAllumer != null) libelleAllumer.text = allume ? Tr.T("Éteindre le PC") : Tr.T("Allumer le PC");
            boutonAllumer.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            // Le bouton s'eclaire quand le PC est pret a demarrer : c'est l'etape suivante.
            Ui.Activer(boutonAllumer, !allume && rapport.Pret);
            // Une fois le PC demarre, on peut passer devant l'ecran.
            boutonEcran.style.display = !modeComprendre && atelier.EcranDisponible ? DisplayStyle.Flex : DisplayStyle.None;
            Ui.Activer(boutonGamer, atelier.Config.Objectif == Objectif.Gamer);
            Ui.Activer(boutonIA, atelier.Config.Objectif == Objectif.IA);
            blocObjectif.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            boutonConfig.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            ligneScore.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            prixVise = rapport.prixTotal;
            if (prixAffiche < 0f) { prixAffiche = prixVise; texteBudget.text = Tr.Prix(prixVise); }
            bool depasse = atelier.Config.Budget > 0 && rapport.prixTotal > atelier.Config.Budget;
            texteBudget.style.color = depasse ? Palette.Erreur : Palette.Or;

            panneauFlottant.style.display = DisplayStyle.None;
            panneauFlottant.Clear();
            // Le BIOS change le fond et la police du panneau : on les rend a chaque fois.
            panneauFlottant.style.backgroundColor = Ui.Fond;
            Ui.Border(panneauFlottant, 1, Ui.Trait);
            panneauFlottant.style.unityFontDefinition = StyleKeyword.Null;
            listeGauche.Clear();
            piedGauche.Clear();
            enteteGauche.Clear();
            outilsDroite.Clear();
            listeDroite.Clear();
            ongletsBas.Clear();
            listeBas.Clear();
            pictoDroite.Clear();
            if (modeComprendre)
            {
                pictoDroite.Add(Ui.Pastille("livre", 40, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent));
                VueComprendre.Remplir(this);
            }
            else VueMontage.Remplir(this, rapport);
            if (!modeComprendre && atelier.Banc.Etat != EtatBanc.Eteint)
            {
                // Le moniteur du banc d'essai passe devant tout autre contenu flottant.
                panneauFlottant.style.display = DisplayStyle.Flex;
                VueBanc.Remplir(panneauFlottant, atelier.Banc);
            }
            if (!menu) VueOutils.RemplirFlottant(this);
            VueOutils.RemplirBarre(this, rapport);

            modale.Clear();
            bool fenetre = !menu && atelier.Etat == EtatJeu.Atelier && VueOutils.RemplirModale(this);
            coucheModale.style.display = fenetre ? DisplayStyle.Flex : DisplayStyle.None;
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
            // Le prix defile jusqu'a sa nouvelle valeur au lieu de sauter.
            if (texteBudget != null && !Mathf.Approximately(prixAffiche, prixVise))
            {
                prixAffiche = Mathf.Abs(prixAffiche - prixVise) < 1.5f ? prixVise : Mathf.Lerp(prixAffiche, prixVise, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                texteBudget.text = Tr.Prix(Mathf.RoundToInt(prixAffiche));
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
                    if (!ctrl && clavier.lKey.wasPressedThisFrame) atelier.Ouvrir(Outil.Recap);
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
            bool visibles = atelier.ReperesVisibles && panneauFlottant.style.display == DisplayStyle.None && coucheModale.style.display == DisplayStyle.None;
            coucheReperes.style.display = visibles ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visibles || cam == null || coucheReperes.panel == null) return;
            var posees = new List<Rect>();
            // Le panneau du guide (ou de la mise a niveau) passe devant : on n'y pose pas d'etiquette.
            if (panneauGuide.style.display == DisplayStyle.Flex) posees.Add(panneauGuide.worldBound);
            foreach (var paire in etiquettesLibres)
            {
                var b = paire.Value;
                bool libre = (paire.Key == atelier.Selection || Catalogue.Indispensable(paire.Key) ||
                    atelier.PieceGlissee?.emplacement == paire.Key) && atelier.EstLibre(paire.Key);
                b.style.display = libre ? DisplayStyle.Flex : DisplayStyle.None;
                if (!libre) continue;
                bool choisi = paire.Key == atelier.Selection;
                string texte = choisi ? Tr.T("{0} : pose une pièce ici", Catalogue.Nom(paire.Key)) : "+ " + Catalogue.Nom(paire.Key);
                if (b.text != texte) b.text = texte;
                Color bord = choisi ? Palette.Accent : Palette.Or;
                b.style.color = choisi ? Ui.Encre : Palette.Or;
                b.style.backgroundColor = choisi ? Palette.Accent : Ui.Fond;
                Ui.Border(b, 1, bord);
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
            bool visibles = atelier.Eclatee.Part > 0.85f && atelier.Etat == EtatJeu.Atelier && !atelier.Photo.Actif && !comprendre.Actif && coucheModale.style.display == DisplayStyle.None;
            coucheEclatee.style.display = visibles ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visibles || cam == null || coucheEclatee.panel == null) return;
            var posees = new List<Rect>();
            foreach (var paire in etiquettesEclatee)
            {
                var l = paire.Value;
                var piece = atelier.Config.Obtenir(paire.Key);
                bool montee = atelier.Eclatee.Centres.TryGetValue(paire.Key, out var centre) && piece != null;
                l.style.display = montee ? DisplayStyle.Flex : DisplayStyle.None;
                if (!montee) continue;
                string texte = Catalogue.Nom(paire.Key).ToUpperInvariant() + "\n" + piece.nom + "\n" + Tr.Prix(piece.prix);
                if (l.text != texte) l.text = texte;
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheEclatee.panel, centre, cam);
                float largeur = float.IsNaN(l.resolvedStyle.width) ? 0 : l.resolvedStyle.width;
                float hauteur = float.IsNaN(l.resolvedStyle.height) ? 56 : l.resolvedStyle.height;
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
            bool visibles = comprendre.Actif && comprendre.Blocage == null && (atelier.Etat == EtatJeu.Atelier || atelier.Etat == EtatJeu.Pause);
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
                e.style.color = actif ? Ui.Encre : Palette.TexteDoux;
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
