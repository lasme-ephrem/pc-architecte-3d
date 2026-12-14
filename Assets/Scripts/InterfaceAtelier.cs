using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Charpente V5 de l'interface de l'atelier :
    // - Bandeau du haut (marque, Monter/Comprendre/Academie, Jeu/IA, telemetrie live, ma config, alimentation, menu)
    // - Barre flottante camera & modes 3D en haut de la vue 3D (angles F1-F6, Vision IR T, Studio RGB G, Eclatee E)
    // - Etiquettes thermiques 3D projetees quand VisionThermique est active
    // - Panneaux gauche (etapes), droite (catalogue), bas (diagnostic 5 onglets), zone flottante et fenetre modale V5.
    [RequireComponent(typeof(UIDocument))]
    public class InterfaceAtelier : MonoBehaviour
    {
        static InterfaceAtelier instance;
        static bool basReplie;

        public Atelier atelier;
        public Comprendre comprendre;

        // Conteneurs remplis par les vues
        public VisualElement listeGauche, piedGauche, enteteGauche, outilsDroite, listeDroite, pictoDroite, ongletsBas, listeBas, ligneScore, barreScore, panneauFlottant, barreOutils, modale;
        public Label titreGauche, titreDroite, texteDroite, titreBas, infoBas, texteScore, titreScore, aide;
        public int ongletBas;

        UIDocument document;
        Camera cam;
        VisualElement bandeauHaut, zoneMilieu, panneauGauche, panneauDroite, panneauBas, blocObjectif, blocTelemetrie, coucheEtiquettes, coucheReperes, coucheEclatee, coucheThermique, panneauGuide, coucheModale, corpsBas, barreCamera, legendeThermique;
        Label texteBudget, bulle, labelWatts, labelScoreTel, labelPerfTel;
        Button boutonMonter, boutonComprendre, boutonAcademie, boutonGamer, boutonIA, boutonAllumer, boutonEcran, boutonConfig, boutonReplier;
        readonly Dictionary<Noeud, Label> etiquettes = new Dictionary<Noeud, Label>();
        readonly List<Label> etiquettesDebit = new List<Label>();
        readonly Dictionary<Emplacement, Button> etiquettesLibres = new Dictionary<Emplacement, Button>();
        readonly Dictionary<Finition, Button> etiquettesGestes = new Dictionary<Finition, Button>();
        readonly Dictionary<Emplacement, Label> etiquettesEclatee = new Dictionary<Emplacement, Label>();
        readonly List<VisualElement> etiquettesThermiques = new List<VisualElement>();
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
            atelier.CommandeChange += Rafraichir;
            atelier.Config.BiosChange += Rafraichir;
            atelier.Config.SystemeChange += Rafraichir;
            if (atelier.Orbite != null) atelier.Orbite.PresetChange += _ => RafraichirBarreCamera();
            atelier.SessionOC.Change += SurSessionOC;
            gameObject.AddComponent<InterfaceMenus>();
            Rafraichir();
        }

        void OnDestroy() => FiltresCatalogue.Change -= Rafraichir;

        void SurSessionOC()
        {
            if (VueOverclock.IgnorerNotification || atelier.OutilOuvert != Outil.Overclock) return;
            if (!VueOverclock.MettreAJourStress(atelier)) Rafraichir();
        }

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

        public static bool PointeurSurInterface(Vector2 positionEcran)
        {
            if (instance == null || instance.document == null) return false;
            var racine = instance.document.rootVisualElement;
            if (racine?.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(racine.panel, new Vector2(positionEcran.x, Screen.height - positionEcran.y));
            var dessous = racine.panel.Pick(p);
            return dessous != null && dessous != racine;
        }

        // Vrai uniquement si le pointeur est au-dessus d'un panneau HUD bloquant (catalogue, etapes, bandeau, diagnostic, modale).
        // Lacher une piece glissee sur une etiquette flottante de la couche 3D (coucheReperes : zone libre / verte) est un depot 3D valide !
        public static bool PointeurSurPanneau(Vector2 positionEcran, out Emplacement? etiquetteVisee)
        {
            etiquetteVisee = null;
            if (instance == null || instance.document == null) return false;
            var racine = instance.document.rootVisualElement;
            if (racine?.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(racine.panel, new Vector2(positionEcran.x, Screen.height - positionEcran.y));
            var dessous = racine.panel.Pick(p);
            if (dessous == null || dessous == racine) return false;

            // Verifie si on lache directement sur une etiquette flottante de la vue 3D (emplacement libre ou geste vert).
            for (var e = dessous; e != null && e != racine; e = e.parent)
            {
                if (e == instance.coucheReperes)
                {
                    foreach (var paire in instance.etiquettesLibres)
                    {
                        if (dessous == paire.Value || EstDescendant(dessous, paire.Value))
                        {
                            etiquetteVisee = paire.Key;
                            break;
                        }
                    }
                    return false;
                }
                if (e == instance.coucheEtiquettes || e == instance.coucheEclatee || e == instance.coucheThermique
                    || e == instance.bulle || e == instance.aide || e == instance.indicePhoto)
                    return false;
            }
            return true;
        }

        static bool EstDescendant(VisualElement enfant, VisualElement ancetre)
        {
            for (var x = enfant; x != null; x = x.parent)
                if (x == ancetre) return true;
            return false;
        }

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

        static VisualElement Rail()
        {
            var r = Ui.Ligne();
            r.style.backgroundColor = Ui.FondRail;
            Ui.Remplissage(r, 3, 3);
            Ui.Arrondir(r, 12);
            Ui.Border(r, 1, Ui.Trait);
            return r;
        }

        void Construire()
        {
            var racine = document.rootVisualElement;
            foreach (var e in new VisualElement[] { coucheEtiquettes, coucheReperes, coucheEclatee, coucheThermique, indicePhoto, bandeauHaut, zoneMilieu, bulle, panneauGuide, coucheModale })
                if (e != null) e.RemoveFromHierarchy();
            etiquettesEclatee.Clear();
            etiquettesLibres.Clear();
            etiquettesGestes.Clear();
            etiquettes.Clear();
            etiquettesDebit.Clear();
            etiquettesThermiques.Clear();

            racine.pickingMode = PickingMode.Position;
            Ui.AppliquerPolice(racine);
            racine.style.flexGrow = 1;
            racine.style.paddingLeft = racine.style.paddingRight = racine.style.paddingTop = racine.style.paddingBottom = 14;

            // Couche 0 : etiquettes mode Comprendre
            coucheEtiquettes = Couche();
            racine.Insert(0, coucheEtiquettes);
            foreach (Noeud n in Enum.GetValues(typeof(Noeud)))
            {
                var e = Ui.Texte(Comprendre.Nom(n), 13, Palette.Texte, true);
                e.pickingMode = PickingMode.Ignore;
                e.style.position = Position.Absolute;
                e.style.backgroundColor = Ui.Fond;
                Ui.Remplissage(e, 8, 3);
                Ui.Arrondir(e, 7);
                Ui.Border(e, 1, Ui.Trait);
                coucheEtiquettes.Add(e);
                etiquettes[n] = e;
            }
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

            // Couche 1 : etiquettes emplacements libres & gestes
            coucheReperes = Couche();
            racine.Insert(1, coucheReperes);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var emplacement = e;
                var b = new Button(() => atelier.Selectionner(emplacement));
                Ui.Nettoyer(b);
                b.focusable = false;
                b.style.position = Position.Absolute;
                b.style.fontSize = 12;
                b.style.unityFontStyleAndWeight = FontStyle.Bold;
                Ui.Remplissage(b, 9, 3);
                Ui.Border(b, 1, Palette.OrAccent);
                Ui.Arrondir(b, 12);
                b.RegisterCallback<MouseEnterEvent>(_ => b.userData = true);
                b.RegisterCallback<MouseLeaveEvent>(_ => b.userData = false);
                b.style.display = DisplayStyle.None;
                coucheReperes.Add(b);
                etiquettesLibres[e] = b;
            }
            foreach (var f in Finitions.Toutes)
            {
                var finition = f;
                var b = new Button(() => atelier.Faire(finition));
                Ui.Nettoyer(b);
                b.focusable = false;
                b.style.position = Position.Absolute;
                b.style.fontSize = 12;
                b.style.unityFontStyleAndWeight = FontStyle.Bold;
                Ui.Remplissage(b, 10, 4);
                Ui.Border(b, 1.5f, Palette.Valide);
                Color fondRepos = Palette.Alpha(Color.Lerp(Palette.Valide, Ui.Encre, 0.78f), 0.96f);
                Color fondSurvol = Palette.Valide;
                b.style.backgroundColor = fondRepos;
                b.style.color = Palette.Valide;
                Ui.Arrondir(b, 13);
                Ui.Douceur(b, 0.1f);
                b.RegisterCallback<MouseEnterEvent>(_ => { b.userData = true; b.style.backgroundColor = fondSurvol; b.style.color = Ui.TexteSurAccent; });
                b.RegisterCallback<MouseLeaveEvent>(_ => { b.userData = false; b.style.backgroundColor = fondRepos; b.style.color = Palette.Valide; });
                b.style.display = DisplayStyle.None;
                coucheReperes.Add(b);
                etiquettesGestes[f] = b;
            }

            // Couche 2 : vue eclatee
            coucheEclatee = Couche();
            racine.Insert(2, coucheEclatee);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var l = Ui.Texte(Catalogue.Nom(e), 12, Palette.Texte, true);
                l.pickingMode = PickingMode.Ignore;
                l.style.position = Position.Absolute;
                l.style.backgroundColor = Ui.Fond;
                l.style.maxWidth = 280;
                l.style.whiteSpace = WhiteSpace.Normal;
                Ui.Remplissage(l, 9, 4);
                l.style.borderLeftWidth = 3;
                l.style.borderLeftColor = Palette.Accent;
                Ui.Arrondir(l, 8);
                coucheEclatee.Add(l);
                etiquettesEclatee[e] = l;
            }

            // Couche 3 : etiquettes 3D Vision Thermique IR
            coucheThermique = Couche();
            racine.Insert(3, coucheThermique);
            for (int i = 0; i < 12; i++)
            {
                var pill = Ui.Ligne();
                pill.pickingMode = PickingMode.Ignore;
                pill.style.position = Position.Absolute;
                pill.style.backgroundColor = Palette.Alpha(new Color(0.04f, 0.07f, 0.11f), 0.92f);
                Ui.Remplissage(pill, 8, 4);
                Ui.Arrondir(pill, 10);
                Ui.Border(pill, 1, Ui.TraitFort);
                var dot = new VisualElement { name = "dot", pickingMode = PickingMode.Ignore };
                dot.style.width = dot.style.height = 9;
                dot.style.marginRight = 6;
                Ui.Arrondir(dot, 5);
                pill.Add(dot);
                var nom = Ui.Texte("", 11, new Color(0.84f, 0.91f, 0.96f), true);
                nom.name = "nom";
                nom.pickingMode = PickingMode.Ignore;
                nom.style.marginRight = 6;
                pill.Add(nom);
                var deg = Ui.Texte("", 12, Color.white, true);
                deg.name = "deg";
                deg.pickingMode = PickingMode.Ignore;
                pill.Add(deg);
                pill.style.display = DisplayStyle.None;
                coucheThermique.Add(pill);
                etiquettesThermiques.Add(pill);
            }

            indicePhoto = Ui.Texte("", 15, Palette.BlancMateriau, true);
            indicePhoto.pickingMode = PickingMode.Ignore;
            indicePhoto.style.position = Position.Absolute;
            indicePhoto.style.bottom = 26;
            indicePhoto.style.left = indicePhoto.style.right = 0;
            indicePhoto.style.unityTextAlign = TextAnchor.MiddleCenter;
            indicePhoto.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 8, color = Color.black };
            indicePhoto.style.display = DisplayStyle.None;
            racine.Add(indicePhoto);

            // ---- Bandeau du haut V5 : compact, aere et zero debordement a 1536px comme 1920px
            bandeauHaut = Ui.Panneau();
            Ui.Remplissage(bandeauHaut, 12, 7);
            bandeauHaut.style.flexDirection = FlexDirection.Row;
            bandeauHaut.style.alignItems = Align.Center;
            bandeauHaut.style.marginBottom = 10;
            bandeauHaut.style.flexShrink = 0;
            racine.Insert(4, bandeauHaut);

            var marque = Ui.Ligne();
            marque.style.flexShrink = 0;
            marque.style.marginRight = 14;
            var logo = new Image { image = Resources.Load<Texture2D>("Icone"), scaleMode = ScaleMode.ScaleToFit };
            logo.style.width = logo.style.height = 30;
            logo.style.marginRight = 8;
            marque.Add(logo);
            marque.Add(Ui.Texte("PC Architecte", 18, Palette.Texte, true));
            bandeauHaut.Add(marque);

            // Modes : Monter / Comprendre / Academie
            var modes = Rail();
            modes.style.flexShrink = 0;
            boutonMonter = Ui.BoutonPicto("outil", Tr.T("Monter"), () => { if (atelier.OutilOuvert == Outil.Academie) atelier.Ouvrir(Outil.Aucun); comprendre.Activer(false); }, false, 15);
            Ui.Remplissage(boutonMonter, 10, 6);
            boutonComprendre = Ui.BoutonPicto("livre", Tr.T("Comprendre"), () => { if (atelier.OutilOuvert == Outil.Academie) atelier.Ouvrir(Outil.Aucun); comprendre.Activer(true); }, false, 15);
            Ui.Remplissage(boutonComprendre, 10, 6);
            boutonAcademie = Ui.BoutonPicto("academie", Tr.T("Académie"), () => atelier.Ouvrir(Outil.Academie), false, 15);
            Ui.Remplissage(boutonAcademie, 10, 6);
            modes.Add(boutonMonter);
            modes.Add(boutonComprendre);
            modes.Add(boutonAcademie);
            bandeauHaut.Add(modes);

            // Objectif : Jeu / IA
            blocObjectif = Rail();
            blocObjectif.style.marginLeft = 8;
            blocObjectif.style.flexShrink = 0;
            boutonGamer = Ui.BoutonPicto("manette", Tr.T("Jeu"), () => atelier.Config.DefinirObjectif(Objectif.Gamer), false, 15);
            Ui.Remplissage(boutonGamer, 10, 6);
            boutonIA = Ui.BoutonPicto("ia", Tr.T("IA"), () => atelier.Config.DefinirObjectif(Objectif.IA), false, 15);
            Ui.Remplissage(boutonIA, 10, 6);
            blocObjectif.Add(boutonGamer);
            blocObjectif.Add(boutonIA);
            bandeauHaut.Add(blocObjectif);

            // Bandeau telemetrie live (Watts · Score · FPS 1440p / VRAM)
            blocTelemetrie = Ui.Ligne();
            blocTelemetrie.style.marginLeft = 10;
            blocTelemetrie.style.backgroundColor = Ui.FondRail;
            Ui.Remplissage(blocTelemetrie, 10, 5);
            Ui.Arrondir(blocTelemetrie, 10);
            Ui.Border(blocTelemetrie, 1, Ui.Trait);
            blocTelemetrie.style.flexShrink = 1;
            var pictoW = Pictos.Creer("eclair", 14, Palette.OrAccent);
            pictoW.style.marginRight = 4;
            blocTelemetrie.Add(pictoW);
            labelWatts = Ui.Texte("0 W", 13, Palette.Texte, true);
            labelWatts.style.marginRight = 10;
            blocTelemetrie.Add(labelWatts);
            blocTelemetrie.Add(Ui.SeparateurVertical(14, 4));
            labelScoreTel = Ui.Texte("0/100", 13, Palette.Accent, true);
            labelScoreTel.style.marginLeft = 4;
            labelScoreTel.style.marginRight = 10;
            blocTelemetrie.Add(labelScoreTel);
            blocTelemetrie.Add(Ui.SeparateurVertical(14, 4));
            labelPerfTel = Ui.Texte("—", 13, Palette.Valide, true);
            labelPerfTel.style.marginLeft = 4;
            blocTelemetrie.Add(labelPerfTel);
            bandeauHaut.Add(blocTelemetrie);

            bandeauHaut.Add(Ui.Ressort());

            // Bouton Ma configuration (budget + total)
            boutonConfig = new Button(() => atelier.Ouvrir(Outil.Recap));
            Ui.Nettoyer(boutonConfig);
            boutonConfig.style.flexDirection = FlexDirection.Row;
            boutonConfig.style.alignItems = Align.Center;
            boutonConfig.style.flexShrink = 0;
            Ui.Remplissage(boutonConfig, 10, 4);
            Ui.Arrondir(boutonConfig, 10);
            Ui.Douceur(boutonConfig);
            boutonConfig.style.backgroundColor = Ui.FondDiscret;
            Ui.Border(boutonConfig, 1, Ui.Trait);
            boutonConfig.RegisterCallback<MouseEnterEvent>(_ => boutonConfig.style.backgroundColor = Ui.FondSurvol);
            boutonConfig.RegisterCallback<MouseLeaveEvent>(_ => boutonConfig.style.backgroundColor = Ui.FondDiscret);
            Ui.SuivreFocus(boutonConfig);
            var pictoListe = Pictos.Creer("liste", 18, Palette.OrAccent);
            pictoListe.style.marginRight = 8;
            boutonConfig.Add(pictoListe);
            var colonnePrix = new VisualElement { pickingMode = PickingMode.Ignore };
            var titrePrix = Ui.TitreSection(Tr.T("Config"));
            titrePrix.pickingMode = PickingMode.Ignore;
            colonnePrix.Add(titrePrix);
            texteBudget = Ui.Texte("0 €", 18, Palette.OrAccent, true);
            texteBudget.pickingMode = PickingMode.Ignore;
            colonnePrix.Add(texteBudget);
            boutonConfig.Add(colonnePrix);
            bandeauHaut.Add(boutonConfig);

            boutonAllumer = Ui.BoutonPicto("allumer", Tr.T("Allumer"), () => { if (atelier.Banc.Etat == EtatBanc.Eteint) atelier.Banc.Allumer(); else atelier.Banc.Eteindre(); }, false, 16);
            Ui.Remplissage(boutonAllumer, 11, 7);
            boutonAllumer.style.marginLeft = 8;
            boutonAllumer.style.flexShrink = 0;
            bandeauHaut.Add(boutonAllumer);

            boutonEcran = Ui.BoutonPicto("ecran", Tr.T("Écran"), () => atelier.OuvrirEcran(), true, 16);
            Ui.Remplissage(boutonEcran, 11, 7);
            boutonEcran.style.marginLeft = 6;
            boutonEcran.style.flexShrink = 0;
            bandeauHaut.Add(boutonEcran);

            var menu = Ui.BoutonPicto("menu", null, () => atelier.AllerA(EtatJeu.Pause), false, 18);
            Ui.Remplissage(menu, 8, 8);
            menu.tooltip = Tr.T("Menu");
            menu.style.marginLeft = 6;
            menu.style.flexShrink = 0;
            bandeauHaut.Add(menu);

            // ---- Zone centrale (Gauche + Centre 3D + Droite)
            zoneMilieu = new VisualElement();
            zoneMilieu.pickingMode = PickingMode.Ignore;
            zoneMilieu.style.flexDirection = FlexDirection.Row;
            zoneMilieu.style.flexGrow = 1;
            zoneMilieu.style.flexShrink = 1;
            racine.Insert(5, zoneMilieu);

            // Gauche : etapes du montage (ou scenarios Comprendre)
            var gauche = Ui.Panneau();
            panneauGauche = gauche;
            Ui.Remplissage(gauche, 12, 12);
            gauche.style.width = 320;
            gauche.style.flexShrink = 0;
            gauche.style.alignSelf = Align.FlexStart;
            gauche.style.maxHeight = Length.Percent(100);
            titreGauche = Ui.Texte("", 19, Palette.Texte, true);
            titreGauche.style.marginLeft = 3;
            titreGauche.style.flexShrink = 0;
            gauche.Add(titreGauche);
            enteteGauche = new VisualElement();
            enteteGauche.style.marginLeft = enteteGauche.style.marginRight = 3;
            enteteGauche.style.flexShrink = 0;
            gauche.Add(enteteGauche);
            var defilementGauche = Ui.Defilement();
            defilementGauche.style.marginTop = 8;
            gauche.Add(defilementGauche);
            listeGauche = defilementGauche.contentContainer;
            piedGauche = new VisualElement();
            piedGauche.style.marginLeft = piedGauche.style.marginRight = 3;
            piedGauche.style.flexShrink = 0;
            gauche.Add(piedGauche);
            zoneMilieu.Add(gauche);

            // Centre : haut (camera + legende IR) | espace 3D libre | bas (flottant + outils + diagnostic)
            var centre = new VisualElement();
            centre.pickingMode = PickingMode.Ignore;
            centre.style.flexGrow = 1;
            centre.style.flexBasis = 0;
            centre.style.flexShrink = 1;
            centre.style.justifyContent = Justify.SpaceBetween;
            centre.style.paddingLeft = centre.style.paddingRight = 10;
            zoneMilieu.Add(centre);

            var hautCentre = new VisualElement { pickingMode = PickingMode.Ignore };
            hautCentre.style.alignItems = Align.Center;
            hautCentre.style.flexShrink = 0;
            centre.Add(hautCentre);

            barreCamera = Ui.BarreFlottante();
            barreCamera.style.marginTop = 2;
            barreCamera.style.maxWidth = Length.Percent(100);
            hautCentre.Add(barreCamera);

            legendeThermique = ConstruireLegendeThermique();
            legendeThermique.style.marginTop = 6;
            legendeThermique.style.display = DisplayStyle.None;
            hautCentre.Add(legendeThermique);

            // Panneau guide / Mise a niveau : place proprement sous la barre camera pour ne jamais la masquer
            panneauGuide = Ui.Panneau();
            panneauGuide.style.width = Length.Percent(100);
            panneauGuide.style.maxWidth = 760;
            panneauGuide.style.marginTop = 6;
            panneauGuide.style.borderLeftWidth = 4;
            panneauGuide.style.borderLeftColor = Palette.OrAccent;
            panneauGuide.style.display = DisplayStyle.None;
            hautCentre.Add(panneauGuide);

            var basCentre = new VisualElement { pickingMode = PickingMode.Ignore };
            basCentre.style.flexShrink = 0;
            centre.Add(basCentre);

            panneauFlottant = Ui.Panneau();
            panneauFlottant.style.marginBottom = 8;
            panneauFlottant.style.display = DisplayStyle.None;
            basCentre.Add(panneauFlottant);

            barreOutils = Ui.Ligne();
            barreOutils.style.justifyContent = Justify.Center;
            barreOutils.style.alignSelf = Align.Center;
            barreOutils.style.backgroundColor = Ui.Fond;
            Ui.Remplissage(barreOutils, 5, 4);
            barreOutils.style.marginBottom = 7;
            Ui.Border(barreOutils, 1, Ui.Trait);
            Ui.Arrondir(barreOutils, Ui.Rayon);
            barreOutils.style.maxWidth = Length.Percent(100);
            basCentre.Add(barreOutils);

            aide = Ui.Texte("", 12, Palette.Alpha(Palette.BlancMateriau, 0.88f));
            aide.pickingMode = PickingMode.Ignore;
            aide.style.unityTextAlign = TextAnchor.MiddleCenter;
            aide.style.alignSelf = Align.Center;
            aide.style.backgroundColor = Palette.Alpha(Ui.Encre, 0.56f);
            Ui.Remplissage(aide, 10, 2);
            Ui.Arrondir(aide, 8);
            aide.style.marginTop = 2;
            aide.style.marginBottom = 10;
            aide.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 4, color = Color.black };
            basCentre.Add(aide);

            var bas = Ui.Panneau();
            panneauBas = bas;
            Ui.Remplissage(bas, 14, 10);
            basCentre.Add(bas);
            var enTete = Ui.Ligne();
            bas.Add(enTete);
            titreBas = Ui.Texte("", 18, Palette.Texte, true);
            enTete.Add(titreBas);
            enTete.Add(Ui.Ressort());
            infoBas = Ui.Texte("", 13, Palette.TexteDoux, true);
            infoBas.style.marginRight = 8;
            enTete.Add(infoBas);
            boutonReplier = Ui.BoutonPicto(basReplie ? "chevron-haut" : "chevron-bas", null, () => { basReplie = !basReplie; Construire(); Rafraichir(); }, false, 13);
            Ui.Remplissage(boutonReplier, 6, 6);
            boutonReplier.tooltip = basReplie ? Tr.T("Déplier") : Tr.T("Replier");
            enTete.Add(boutonReplier);

            ligneScore = Ui.Ligne();
            ligneScore.style.marginTop = 5;
            bas.Add(ligneScore);
            titreScore = Ui.Texte("", 13, Palette.TexteDoux);
            titreScore.style.width = 136;
            ligneScore.Add(titreScore);
            barreScore = Ui.Jauge(ligneScore, 8);
            texteScore = Ui.Texte("0", 18, Palette.Texte, true);
            texteScore.style.width = 82;
            texteScore.style.unityTextAlign = TextAnchor.MiddleRight;
            ligneScore.Add(texteScore);

            corpsBas = new VisualElement();
            corpsBas.style.display = basReplie ? DisplayStyle.None : DisplayStyle.Flex;
            bas.Add(corpsBas);
            ongletsBas = new VisualElement();
            ongletsBas.style.marginTop = 6;
            corpsBas.Add(ongletsBas);
            var details = Ui.Defilement();
            details.style.maxHeight = 186;
            details.style.marginTop = 6;
            listeBas = details.contentContainer;
            corpsBas.Add(details);

            // Droite : catalogue de la famille selectionnee
            var droite = Ui.Panneau();
            panneauDroite = droite;
            Ui.Remplissage(droite, 12, 12);
            droite.style.width = 418;
            droite.style.flexShrink = 0;
            var enTeteDroite = Ui.Ligne();
            pictoDroite = new VisualElement();
            pictoDroite.style.marginRight = 9;
            enTeteDroite.style.flexShrink = 0;
            enTeteDroite.Add(pictoDroite);
            titreDroite = Ui.SansTroncature(Ui.Paragraphe("", 20, Palette.Texte, true));
            titreDroite.style.flexGrow = 1;
            titreDroite.style.flexBasis = 0;
            enTeteDroite.Add(titreDroite);
            droite.Add(enTeteDroite);
            texteDroite = Ui.SansTroncature(Ui.Paragraphe("", 13, Palette.Alpha(Palette.Texte, 0.82f)));
            texteDroite.style.marginTop = 5;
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

            // Bulle toast en haut de la vue 3D
            bulle = Ui.SansTroncature(Ui.Paragraphe("", 15, Palette.Texte, true));
            bulle.pickingMode = PickingMode.Ignore;
            bulle.style.position = Position.Absolute;
            bulle.style.top = 128;
            bulle.style.left = 356;
            bulle.style.right = 454;
            bulle.style.unityTextAlign = TextAnchor.MiddleCenter;
            bulle.style.backgroundColor = Ui.Fond;
            Ui.Remplissage(bulle, 16, 9);
            Ui.Border(bulle, 1, Ui.Trait);
            bulle.style.borderLeftWidth = 5;
            Ui.Arrondir(bulle, 11);
            bulle.style.display = DisplayStyle.None;
            racine.Insert(6, bulle);

            // Fenetre modale centrale V5
            coucheModale = Couche();
            coucheModale.pickingMode = PickingMode.Position;
            coucheModale.style.backgroundColor = Palette.Alpha(Ui.Encre, Palette.EstClair ? 0.65f : 0.76f);
            coucheModale.style.alignItems = Align.Center;
            coucheModale.style.justifyContent = Justify.Center;
            coucheModale.style.display = DisplayStyle.None;
            coucheModale.RegisterCallback<PointerDownEvent>(evt => { if (evt.target == coucheModale) atelier.Ouvrir(Outil.Aucun); });
            modale = Ui.Panneau();
            Ui.Remplissage(modale, 22, 18);
            modale.style.width = 1240;
            modale.style.maxWidth = Length.Percent(93);
            modale.style.height = Length.Percent(86);
            coucheModale.Add(modale);
            racine.Insert(7, coucheModale);
            prixAffiche = -1f;
        }

        static VisualElement ConstruireLegendeThermique()
        {
            var bar = Ui.BarreFlottante();
            Ui.Remplissage(bar, 10, 4);
            var pic = Pictos.Creer("thermique", 14, Palette.ThermiqueChaud);
            pic.style.marginRight = 6;
            bar.Add(pic);
            var titre = Ui.Texte(Tr.T("Vision IR"), 11, Palette.Texte, true);
            titre.style.marginRight = 8;
            bar.Add(titre);
            var tMin = Ui.Texte("25°C", 11, Palette.ThermiqueFroid, true);
            tMin.style.marginRight = 5;
            bar.Add(tMin);
            var rampe = new VisualElement();
            rampe.style.width = 130;
            rampe.style.height = 8;
            Ui.Arrondir(rampe, 4);
            Ui.FondDegradeMulti(rampe, new[]
            {
                Palette.ThermiqueFroid, Palette.ThermiqueTiede, Palette.Valide, Palette.ThermiqueChaud, Palette.ThermiqueCritique
            });
            bar.Add(rampe);
            var tMax = Ui.Texte("95°C+", 11, Palette.ThermiqueCritique, true);
            tMax.style.marginLeft = 5;
            bar.Add(tMax);
            return bar;
        }

        void RafraichirBarreCamera()
        {
            if (barreCamera == null) return;
            barreCamera.Clear();
            bool visible = !comprendre.Actif && atelier.Etat == EtatJeu.Atelier && !atelier.Photo.Actif && atelier.FichePhoto == null
                && !atelier.Annees.Actif;
            barreCamera.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;

            var actuel = atelier.Orbite != null ? atelier.Orbite.AngleActuel : AngleCamera.TroisQuarts;
            void AngleBtn(string nom, AngleCamera angle, string raccourci)
            {
                bool actif = actuel == angle;
                var b = Ui.PetitBouton(nom, () => atelier.Orbite?.AllerPreset(angle), actif);
                Ui.Remplissage(b, 8, 4);
                Ui.Arrondir(b, 16);
                b.style.marginRight = 3;
                b.tooltip = raccourci;
                barreCamera.Add(b);
            }
            AngleBtn(Tr.T("3/4"), AngleCamera.TroisQuarts, "F1");
            AngleBtn(Tr.T("Face"), AngleCamera.FaceVitre, "F2");
            AngleBtn("CPU", AngleCamera.ZoomCpuRam, "F3");
            AngleBtn("GPU", AngleCamera.ZoomGpu, "F4");
            AngleBtn(Tr.T("Câbles"), AngleCamera.ArriereCables, "F5");

            barreCamera.Add(Ui.SeparateurVertical(16, 4));

            void ModeBtn(string picto, string nom, bool actif, Color couleurActif, string tip, Action action)
            {
                var b = Ui.BoutonPicto(picto, nom, action, false, 14);
                Ui.Remplissage(b, 9, 4);
                Ui.Arrondir(b, 16);
                b.style.marginRight = 3;
                b.tooltip = tip;
                if (actif)
                {
                    b.style.backgroundColor = Palette.Alpha(couleurActif, 0.24f);
                    Ui.Border(b, 1, couleurActif);
                    var lbl = b.Q<Label>("libelle");
                    if (lbl != null) lbl.style.color = couleurActif;
                }
                barreCamera.Add(b);
            }
            bool ir = atelier.Thermique != null && atelier.Thermique.Actif;
            ModeBtn("thermique", Tr.T("IR"), ir, Palette.ThermiqueChaud, Tr.T("Vision Thermique infrarouge (T)"), () => atelier.Thermique?.Basculer());
            bool rgb = atelier.OutilOuvert == Outil.StudioRgb;
            ModeBtn("rgb", "RGB", rgb, Palette.AccentIA, Tr.T("Studio Esthétique RGB & Vitre (G)"), () => atelier.Ouvrir(Outil.StudioRgb));
            ModeBtn("eclatee", Tr.T("Éclatée"), atelier.Eclatee.Actif, Palette.Accent, Tr.T("Vue éclatée (E)"), () => { if (!atelier.Reconnaissance.Actif) atelier.Eclatee.Basculer(); });
        }

        // ------------------------------------------------------------ mise a jour

        public void Rafraichir()
        {
            var rapport = Diagnostic.Analyser(atelier.Config);
            var mesures = Mesures.Calculer(atelier.Config);
            bool modeComprendre = comprendre.Actif;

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
            bulle.style.top = guide ? 290 : 126;

            Ui.Activer(boutonMonter, !modeComprendre && atelier.OutilOuvert != Outil.Academie);
            Ui.Activer(boutonComprendre, modeComprendre);
            Ui.Activer(boutonAcademie, atelier.OutilOuvert == Outil.Academie);

            bool allume = atelier.Banc.Etat != EtatBanc.Eteint;
            var libelleAllumer = boutonAllumer.Q<Label>("libelle");
            if (libelleAllumer != null) libelleAllumer.text = allume ? Tr.T("Éteindre") : Tr.T("Allumer");
            boutonAllumer.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            Ui.Activer(boutonAllumer, !allume && rapport.Pret);
            boutonEcran.style.display = !modeComprendre && atelier.EcranDisponible ? DisplayStyle.Flex : DisplayStyle.None;

            Ui.Activer(boutonGamer, atelier.Config.Objectif == Objectif.Gamer);
            Ui.Activer(boutonIA, atelier.Config.Objectif == Objectif.IA);
            blocObjectif.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            boutonConfig.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            ligneScore.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;

            // Telemetrie live dans le bandeau du haut
            bool montrerTel = !modeComprendre && rapport.prixTotal > 0;
            blocTelemetrie.style.display = montrerTel ? DisplayStyle.Flex : DisplayStyle.None;
            if (montrerTel)
            {
                labelWatts.text = mesures.wattsPrise + " W";
                labelScoreTel.text = rapport.score + "/100";
                labelScoreTel.style.color = Palette.CouleurScore(rapport.score);
                if (atelier.Config.Objectif == Objectif.Gamer)
                {
                    int fps = mesures.FpsMoyen1440p;
                    labelPerfTel.text = fps > 0 ? Tr.T("{0} FPS 1440p", fps) : "—";
                    labelPerfTel.style.color = fps >= 100 ? Palette.Valide : fps >= 60 ? Palette.Accent : Palette.Attention;
                }
                else
                {
                    int vram = IA.MemoireVideo(atelier.Config);
                    labelPerfTel.text = vram > 0 ? Tr.T("{0} Go VRAM", vram) : "—";
                    labelPerfTel.style.color = Palette.AccentIA;
                }
            }

            prixVise = rapport.prixTotal;
            if (prixAffiche < 0f) { prixAffiche = prixVise; texteBudget.text = Tr.Prix(prixVise); }
            bool depasse = atelier.Config.Budget > 0 && rapport.prixTotal > atelier.Config.Budget;
            texteBudget.style.color = depasse ? Palette.Erreur : Palette.OrAccent;

            RafraichirBarreCamera();
            legendeThermique.style.display = !menu && !modeComprendre && atelier.Thermique != null && atelier.Thermique.Actif ? DisplayStyle.Flex : DisplayStyle.None;

            panneauFlottant.style.display = DisplayStyle.None;
            panneauFlottant.Clear();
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
                pictoDroite.Add(Ui.Pastille("livre", 38, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent));
                VueComprendre.Remplir(this);
            }
            else VueMontage.Remplir(this, rapport);
            if (!modeComprendre && atelier.Banc.Etat != EtatBanc.Eteint)
            {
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
            if (texteBudget != null && !Mathf.Approximately(prixAffiche, prixVise))
            {
                prixAffiche = Mathf.Abs(prixAffiche - prixVise) < 1.5f ? prixVise : Mathf.Lerp(prixAffiche, prixVise, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                texteBudget.text = Tr.Prix(Mathf.RoundToInt(prixAffiche));
            }
        }

        void Raccourcis()
        {
            if (atelier.Etat != EtatJeu.Atelier || SaisieEnCours || atelier.Photo.Actif) return;
            var clavier = UnityEngine.InputSystem.Keyboard.current;
            if (clavier != null)
            {
                bool ctrl = clavier.ctrlKey.isPressed;
                if (clavier.digit1Key.wasPressedThisFrame || clavier.numpad1Key.wasPressedThisFrame) comprendre.Activer(false);
                if (clavier.digit2Key.wasPressedThisFrame || clavier.numpad2Key.wasPressedThisFrame) comprendre.Activer(true);
                // Raccourcis camera F1-F6
                if (clavier.f1Key.wasPressedThisFrame) atelier.Orbite?.AllerPreset(AngleCamera.TroisQuarts);
                if (clavier.f2Key.wasPressedThisFrame) atelier.Orbite?.AllerPreset(AngleCamera.FaceVitre);
                if (clavier.f3Key.wasPressedThisFrame) atelier.Orbite?.AllerPreset(AngleCamera.ZoomCpuRam);
                if (clavier.f4Key.wasPressedThisFrame) atelier.Orbite?.AllerPreset(AngleCamera.ZoomGpu);
                if (clavier.f5Key.wasPressedThisFrame) atelier.Orbite?.AllerPreset(AngleCamera.ArriereCables);
                if (clavier.f6Key.wasPressedThisFrame) atelier.Orbite?.AllerPreset(AngleCamera.Dessus);

                if (!comprendre.Actif)
                {
                    if (ctrl && clavier.zKey.wasPressedThisFrame) { if (clavier.shiftKey.isPressed) atelier.Historique.Retablir(); else atelier.Historique.Annuler(); }
                    if (ctrl && clavier.yKey.wasPressedThisFrame) atelier.Historique.Retablir();
                    if (!ctrl && clavier.eKey.wasPressedThisFrame && !atelier.Reconnaissance.Actif) atelier.Eclatee.Basculer();
                    if (!ctrl && clavier.pKey.wasPressedThisFrame) atelier.Photo.Entrer();
                    if (!ctrl && clavier.lKey.wasPressedThisFrame) atelier.Ouvrir(Outil.Recap);
                    if (!ctrl && clavier.tKey.wasPressedThisFrame) atelier.Thermique?.Basculer();
                    if (!ctrl && clavier.gKey.wasPressedThisFrame) atelier.Ouvrir(Outil.StudioRgb);
                    if (!ctrl && clavier.oKey.wasPressedThisFrame) atelier.Ouvrir(Outil.Overclock);
                    if (!ctrl && clavier.kKey.wasPressedThisFrame) atelier.Ouvrir(Outil.Carriere);
                    if (!ctrl && clavier.aKey.wasPressedThisFrame) atelier.Ouvrir(Outil.Academie);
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
            var foyer = document.rootVisualElement.focusController?.focusedElement;
            if (foyer == null && (manette.dpad.ReadValue().sqrMagnitude > 0.5f || manette.leftStick.ReadValue().sqrMagnitude > 0.5f))
            {
                var premier = listeDroite.Q<Button>();
                premier?.Focus();
            }
        }

        void PlacerThermiques()
        {
            if (coucheThermique == null) return;
            bool visible = atelier.Thermique != null && atelier.Thermique.Actif && atelier.Etat == EtatJeu.Atelier
                && !atelier.Photo.Actif && !comprendre.Actif && coucheModale.style.display == DisplayStyle.None;
            coucheThermique.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible || cam == null || coucheThermique.panel == null) return;

            var pts = atelier.Thermique.Points;
            var posees = new List<Rect>();
            for (int i = 0; i < etiquettesThermiques.Count; i++)
            {
                var pill = etiquettesThermiques[i];
                if (i >= pts.Count) { pill.style.display = DisplayStyle.None; continue; }
                var pt = pts[i];
                if (cam.WorldToViewportPoint(pt.positionMonde).z <= 0f) { pill.style.display = DisplayStyle.None; continue; }
                pill.style.display = DisplayStyle.Flex;
                var dot = pill.Q("dot");
                var nom = pill.Q<Label>("nom");
                var deg = pill.Q<Label>("deg");
                if (dot != null) dot.style.backgroundColor = pt.couleur;
                if (nom != null) nom.text = pt.nom;
                if (deg != null) { deg.text = Mathf.RoundToInt(pt.temperatureC) + " °C"; deg.style.color = pt.couleur; }
                Ui.Border(pill, 1, Palette.Alpha(pt.couleur, 0.7f));
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheThermique.panel, pt.positionMonde, cam);
                float w = float.IsNaN(pill.resolvedStyle.width) || pill.resolvedStyle.width < 10 ? 140 : pill.resolvedStyle.width;
                var place = new Rect(p.x - w * 0.5f, p.y - 13, w, 26);
                for (int essai = 0; essai < 6 && posees.Exists(r => r.Overlaps(place)); essai++) place.y += 28;
                posees.Add(place);
                pill.style.left = place.x;
                pill.style.top = place.y;
            }
        }

        Rect ZoneLibre3D()
        {
            var rootBounds = document.rootVisualElement.worldBound;
            float xMin = panneauGauche != null && panneauGauche.worldBound.width > 10f ? panneauGauche.worldBound.xMax + 10f : 340f;
            float xMax = panneauDroite != null && panneauDroite.worldBound.width > 10f ? panneauDroite.worldBound.xMin - 10f : Mathf.Max(xMin + 240f, rootBounds.width - 440f);
            float yMin = bandeauHaut != null && bandeauHaut.worldBound.height > 10f ? bandeauHaut.worldBound.yMax + 8f : 74f;
            if (barreCamera != null && barreCamera.style.display != DisplayStyle.None && barreCamera.worldBound.height > 4f)
                yMin = Mathf.Max(yMin, barreCamera.worldBound.yMax + 8f);
            if (panneauGuide != null && panneauGuide.style.display != DisplayStyle.None && panneauGuide.worldBound.height > 4f)
                yMin = Mathf.Max(yMin, panneauGuide.worldBound.yMax + 8f);
            float yMax = rootBounds.height > 100f ? rootBounds.height - 20f : 900f;
            if (panneauBas != null && panneauBas.worldBound.height > 10f)
                yMax = Mathf.Min(yMax, panneauBas.worldBound.yMin - 8f);
            if (barreOutils != null && barreOutils.style.display != DisplayStyle.None && barreOutils.worldBound.height > 4f)
                yMax = Mathf.Min(yMax, barreOutils.worldBound.yMin - 8f);
            if (aide != null && aide.style.display != DisplayStyle.None && !string.IsNullOrEmpty(aide.text) && aide.worldBound.height > 4f)
                yMax = Mathf.Min(yMax, aide.worldBound.yMin - 6f);
            if (yMax < yMin + 40f) yMax = yMin + 40f;
            if (xMax < xMin + 120f) xMax = xMin + 120f;
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        static bool PlacerEtiquetteDansZone(Button b, Vector2 p, Rect zone, List<Rect> posees)
        {
            float largeur = float.IsNaN(b.resolvedStyle.width) || b.resolvedStyle.width < 20f ? 132f : b.resolvedStyle.width;
            float hauteur = float.IsNaN(b.resolvedStyle.height) || b.resolvedStyle.height < 16f ? 26f : b.resolvedStyle.height;

            // Si le joueur survole deja cette etiquette, on fige sa position dans la zone libre pour qu'elle ne glisse jamais sous son clic.
            if (b.userData is bool survole && survole && !float.IsNaN(b.resolvedStyle.left) && !float.IsNaN(b.resolvedStyle.top))
            {
                float fx = Mathf.Clamp(b.resolvedStyle.left, zone.xMin, Mathf.Max(zone.xMin, zone.xMax - largeur));
                float fy = Mathf.Clamp(b.resolvedStyle.top, zone.yMin, Mathf.Max(zone.yMin, zone.yMax - hauteur));
                posees.Add(new Rect(fx, fy, largeur, hauteur));
                b.style.left = Mathf.Round(fx);
                b.style.top = Mathf.Round(fy);
                return true;
            }

            float x = Mathf.Clamp(p.x - largeur * 0.5f, zone.xMin, Mathf.Max(zone.xMin, zone.xMax - largeur));
            float y = Mathf.Clamp(p.y - hauteur * 0.5f, zone.yMin, Mathf.Max(zone.yMin, zone.yMax - hauteur));
            var place = new Rect(x, y, largeur, hauteur);

            // Evite les chevauchements entre etiquettes en essayant en dessous puis au-dessus, toujours dans la zone libre 3D.
            int[] decalages = { 0, 1, -1, 2, -2, 3, -3, 4, -4 };
            bool trouve = false;
            foreach (int d in decalages)
            {
                float cy = Mathf.Clamp(y + d * (hauteur + 4f), zone.yMin, Mathf.Max(zone.yMin, zone.yMax - hauteur));
                var essai = new Rect(x, cy, largeur, hauteur);
                if (!posees.Exists(r => r.Overlaps(essai)))
                {
                    place = essai;
                    trouve = true;
                    break;
                }
            }
            if (!trouve) place.y = Mathf.Clamp(place.y, zone.yMin, Mathf.Max(zone.yMin, zone.yMax - hauteur));
            posees.Add(place);
            b.style.left = Mathf.Round(place.x);
            b.style.top = Mathf.Round(place.y);
            return true;
        }

        void PlacerReperes()
        {
            PlacerEclatee();
            PlacerThermiques();
            if (coucheReperes == null) return;
            bool visibles = atelier.ReperesVisibles && panneauFlottant.style.display == DisplayStyle.None && coucheModale.style.display == DisplayStyle.None;
            coucheReperes.style.display = visibles ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visibles || cam == null || coucheReperes.panel == null) return;
            var zone = ZoneLibre3D();
            var posees = new List<Rect>();
            bool enGlisser = atelier.PieceGlissee != null;
            foreach (var paire in etiquettesLibres)
            {
                var b = paire.Value;
                bool cibleGlisser = enGlisser && (atelier.PieceGlissee.emplacement == paire.Key
                    || (paire.Key == Emplacement.CarteGraphique2 && atelier.PieceGlissee.emplacement == Emplacement.CarteGraphique));
                bool libre = (paire.Key == atelier.Selection || Catalogue.Indispensable(paire.Key) || cibleGlisser)
                    && atelier.EstLibre(paire.Key);
                if (!libre) { b.style.display = DisplayStyle.None; continue; }

                Vector3 monde = ModelesPieces.PositionRepere(paire.Key, atelier.Config);
                Vector3 vp = cam.WorldToViewportPoint(monde);
                if (vp.z <= 0.08f || vp.x < -0.25f || vp.x > 1.25f || vp.y < -0.25f || vp.y > 1.25f)
                {
                    b.style.display = DisplayStyle.None;
                    continue;
                }
                b.style.display = DisplayStyle.Flex;
                bool choisi = paire.Key == atelier.Selection;
                string texte = cibleGlisser
                    ? Tr.T("Relâche ici : {0}", Catalogue.Nom(paire.Key))
                    : choisi ? Tr.T("{0} : pose une pièce ici", Catalogue.Nom(paire.Key)) : "+ " + Catalogue.Nom(paire.Key);
                if (b.text != texte) b.text = texte;
                Color bord = cibleGlisser ? Palette.Valide : choisi ? Palette.Accent : Palette.OrAccent;
                b.style.color = cibleGlisser || choisi ? Ui.TexteSurAccent : Palette.OrAccent;
                b.style.backgroundColor = cibleGlisser ? Palette.Valide : choisi ? Palette.Accent : Ui.Fond;
                Ui.Border(b, cibleGlisser ? 1.5f : 1f, bord);
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheReperes.panel, monde, cam);
                PlacerEtiquetteDansZone(b, p, zone, posees);
            }
            foreach (var paire in etiquettesGestes)
            {
                var b = paire.Value;
                bool aFaire = atelier.Config.Disponible(paire.Key);
                if (!aFaire) { b.style.display = DisplayStyle.None; continue; }

                Vector3 monde = ModelesFinitions.PositionRepere(paire.Key, atelier.Config);
                Vector3 vp = cam.WorldToViewportPoint(monde);
                if (vp.z <= 0.08f || vp.x < -0.25f || vp.x > 1.25f || vp.y < -0.25f || vp.y > 1.25f)
                {
                    b.style.display = DisplayStyle.None;
                    continue;
                }
                b.style.display = DisplayStyle.Flex;
                string texte = ModelesFinitions.LibelleCourt(paire.Key);
                if (b.text != texte) b.text = texte;
                b.tooltip = Finitions.Nom(paire.Key);
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(coucheReperes.panel, monde, cam);
                PlacerEtiquetteDansZone(b, p, zone, posees);
            }
        }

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
                var place = new Rect(p.x - largeur * 0.5f, p.y - hauteur * 0.5f, largeur, hauteur);
                for (int essai = 0; essai < 6 && posees.Exists(r => r.Overlaps(place)); essai++) place.y += hauteur * 0.55f;
                posees.Add(place);
                l.style.left = place.x;
                l.style.top = place.y;
            }
        }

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
                e.style.color = actif ? Ui.TexteSurAccent : Palette.TexteDoux;
                e.style.backgroundColor = actif ? Palette.Accent : Ui.Fond;
            }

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
