using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Interface du simulateur. Deux modes partagent la meme disposition :
    //  - Monter     : etapes a gauche, catalogue a droite, diagnostic en bas ;
    //  - Comprendre : scenarios a gauche, etapes expliquees a droite, jauges en bas.
    [RequireComponent(typeof(UIDocument))]
    public class InterfaceAtelier : MonoBehaviour
    {
        static InterfaceAtelier instance;

        UIDocument document;
        Atelier atelier;
        Comprendre comprendre;
        Camera cam;

        VisualElement bandeauHaut, zoneMilieu, panneauInterieur, listeGauche, listeDroite, listeBas, barreScore, ligneScore, blocObjectif, coucheEtiquettes;
        Label aide, titreGauche, titreDroite, texteDroite, titreBas, infoBas, texteScore, texteBudget, titreScore;
        Button boutonMonter, boutonComprendre, boutonGamer, boutonIA;
        readonly Dictionary<Noeud, Label> etiquettes = new Dictionary<Noeud, Label>();

        static readonly Color Fond = Palette.Alpha(Palette.Ombre, 0.93f);
        static readonly Color FondCarte = Palette.Alpha(Palette.Etabli, 0.95f);
        static readonly Color FondSurvol = Palette.Panneau;

        void Start()
        {
            instance = this;
            document = GetComponent<UIDocument>();
            atelier = FindFirstObjectByType<Atelier>();
            comprendre = atelier.Comprendre;
            cam = Camera.main;
            Construire();
            atelier.Config.Changee += _ => Rafraichir();
            atelier.SelectionChangee += Rafraichir;
            comprendre.Change += Rafraichir;
            atelier.EtatChange += Rafraichir;
            gameObject.AddComponent<InterfaceMenus>();
            Rafraichir();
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

        // ------------------------------------------------------------ construction

        void Construire()
        {
            var racine = document.rootVisualElement;
            racine.Clear();
            racine.pickingMode = PickingMode.Ignore;
            racine.style.flexGrow = 1;
            racine.style.paddingLeft = racine.style.paddingRight = racine.style.paddingTop = racine.style.paddingBottom = 20;

            // Etiquettes posees sur la vue 3D (mode Comprendre), sous les panneaux.
            coucheEtiquettes = new VisualElement();
            coucheEtiquettes.pickingMode = PickingMode.Ignore;
            coucheEtiquettes.style.position = Position.Absolute;
            coucheEtiquettes.style.left = coucheEtiquettes.style.top = coucheEtiquettes.style.right = coucheEtiquettes.style.bottom = 0;
            racine.Add(coucheEtiquettes);
            foreach (Noeud n in Enum.GetValues(typeof(Noeud)))
            {
                var e = Texte(Comprendre.Nom(n), 14, Palette.Texte, true);
                e.pickingMode = PickingMode.Ignore;
                e.style.position = Position.Absolute;
                e.style.backgroundColor = Fond;
                e.style.paddingLeft = e.style.paddingRight = 8;
                e.style.paddingTop = e.style.paddingBottom = 3;
                Arrondir(e, 6);
                coucheEtiquettes.Add(e);
                etiquettes[n] = e;
            }

            // ---- Bandeau du haut
            var haut = Panneau();
            bandeauHaut = haut;
            haut.style.flexDirection = FlexDirection.Row;
            haut.style.alignItems = Align.Center;
            haut.style.justifyContent = Justify.SpaceBetween;
            haut.style.marginBottom = 16;
            racine.Add(haut);

            var titres = new VisualElement();
            titres.Add(Texte("PC Architecte", 30, Palette.Texte, true));
            titres.Add(Texte("Comprendre et monter un ordinateur de 2026", 16, Palette.TexteDoux));
            haut.Add(titres);

            var modes = Ligne();
            boutonMonter = Bouton("1. Monter", () => comprendre.Activer(false));
            boutonComprendre = Bouton("2. Comprendre", () => comprendre.Activer(true));
            boutonComprendre.style.marginLeft = 8;
            modes.Add(boutonMonter);
            modes.Add(boutonComprendre);
            haut.Add(modes);

            blocObjectif = Ligne();
            blocObjectif.Add(Texte("Objectif :", 18, Palette.TexteDoux));
            boutonGamer = Bouton("PC gamer", () => atelier.Config.DefinirObjectif(Objectif.Gamer));
            boutonIA = Bouton("PC pour l'IA", () => atelier.Config.DefinirObjectif(Objectif.IA));
            boutonGamer.style.marginLeft = 12;
            boutonIA.style.marginLeft = 8;
            blocObjectif.Add(boutonGamer);
            blocObjectif.Add(boutonIA);
            haut.Add(blocObjectif);

            var droiteHaut = Ligne();
            haut.Add(droiteHaut);
            var budget = new VisualElement();
            budget.style.alignItems = Align.FlexEnd;
            budget.style.marginRight = 18;
            budget.Add(Texte("Prix indicatif", 14, Palette.TexteDoux));
            texteBudget = Texte("0 €", 26, Palette.Or, true);
            budget.Add(texteBudget);
            droiteHaut.Add(budget);
            droiteHaut.Add(Bouton("Menu", () => atelier.AllerA(EtatJeu.Pause)));

            // ---- Zone centrale
            var milieu = new VisualElement();
            zoneMilieu = milieu;
            milieu.pickingMode = PickingMode.Ignore;
            milieu.style.flexDirection = FlexDirection.Row;
            milieu.style.flexGrow = 1;
            racine.Add(milieu);

            var gauche = Panneau();
            gauche.style.width = 330;
            gauche.style.alignSelf = Align.FlexStart;
            titreGauche = Texte("", 20, Palette.Texte, true);
            gauche.Add(titreGauche);
            listeGauche = new VisualElement();
            listeGauche.style.marginTop = 10;
            gauche.Add(listeGauche);
            milieu.Add(gauche);

            var centre = new VisualElement();
            centre.pickingMode = PickingMode.Ignore;
            centre.style.flexGrow = 1;
            centre.style.justifyContent = Justify.FlexEnd;
            centre.style.paddingLeft = centre.style.paddingRight = 16;
            milieu.Add(centre);

            // Vue de l'interieur d'une piece (mode Comprendre), au-dessus du panneau du bas.
            panneauInterieur = Panneau();
            panneauInterieur.style.marginBottom = 10;
            panneauInterieur.style.display = DisplayStyle.None;
            centre.Add(panneauInterieur);

            aide = Texte("", 14, Palette.TexteDoux);
            aide.pickingMode = PickingMode.Ignore;
            aide.style.unityTextAlign = TextAnchor.MiddleCenter;
            aide.style.marginBottom = 8;
            centre.Add(aide);

            var bas = Panneau();
            centre.Add(bas);
            var enTete = Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            bas.Add(enTete);
            titreBas = Texte("", 20, Palette.Texte, true);
            enTete.Add(titreBas);
            infoBas = Texte("", 15, Palette.TexteDoux);
            enTete.Add(infoBas);

            ligneScore = Ligne();
            ligneScore.style.marginTop = 8;
            bas.Add(ligneScore);
            titreScore = Texte("", 15, Palette.TexteDoux);
            titreScore.style.width = 150;
            ligneScore.Add(titreScore);
            barreScore = Jauge(ligneScore);
            texteScore = Texte("0", 20, Palette.Texte, true);
            texteScore.style.width = 80;
            texteScore.style.unityTextAlign = TextAnchor.MiddleRight;
            ligneScore.Add(texteScore);

            listeBas = new VisualElement();
            listeBas.style.marginTop = 8;
            bas.Add(listeBas);

            var droite = Panneau();
            droite.style.width = 430;
            titreDroite = Texte("", 22, Palette.Accent, true);
            droite.Add(titreDroite);
            texteDroite = Texte("", 15, Palette.Texte);
            texteDroite.style.whiteSpace = WhiteSpace.Normal;
            texteDroite.style.marginTop = 6;
            texteDroite.style.marginBottom = 10;
            droite.Add(texteDroite);
            var defilement = new ScrollView(ScrollViewMode.Vertical);
            defilement.style.flexGrow = 1;
            defilement.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            droite.Add(defilement);
            listeDroite = defilement.contentContainer;
            milieu.Add(droite);
        }

        // ------------------------------------------------------------ mise a jour

        void Rafraichir()
        {
            var rapport = Diagnostic.Analyser(atelier.Config);
            bool modeComprendre = comprendre.Actif;

            // Sur l'ecran titre, l'interface de l'atelier s'efface devant la scene.
            var affichage = atelier.Etat == EtatJeu.Titre ? DisplayStyle.None : DisplayStyle.Flex;
            bandeauHaut.style.display = affichage;
            zoneMilieu.style.display = affichage;

            Activer(boutonMonter, !modeComprendre);
            Activer(boutonComprendre, modeComprendre);
            Activer(boutonGamer, atelier.Config.Objectif == Objectif.Gamer);
            Activer(boutonIA, atelier.Config.Objectif == Objectif.IA);
            blocObjectif.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            ligneScore.style.display = modeComprendre ? DisplayStyle.None : DisplayStyle.Flex;
            texteBudget.text = $"{rapport.prixTotal:N0} €".Replace(',', ' ').Replace(' ', ' ').Replace(' ', ' ');

            aide.text = modeComprendre
                ? "Glisser : tourner la vue  ·  Molette : zoomer  ·  Clic sur une pièce : voir son intérieur"
                : "Glisser : tourner la vue  ·  Molette : zoomer  ·  Clic sur une pièce ou un repère : la choisir";
            panneauInterieur.style.display = DisplayStyle.None;
            listeGauche.Clear();
            listeDroite.Clear();
            listeBas.Clear();
            if (modeComprendre) RafraichirComprendre();
            else RafraichirMontage(rapport);
            PlacerEtiquettes();
        }

        void RafraichirMontage(Rapport rapport)
        {
            var config = atelier.Config;
            titreGauche.text = "Étapes du montage";
            int numero = 1;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var emplacement = e;
                var piece = config.Obtenir(e);
                bool accessible = config.PeutInstaller(e, out _);
                listeGauche.Add(LigneNumerotee(numero++, Catalogue.Nom(e),
                    piece != null ? piece.nom : accessible ? "À choisir" : "Pas encore accessible",
                    atelier.Selection == e,
                    piece != null ? Palette.Valide : accessible ? Palette.Or : Palette.Etabli,
                    piece != null ? Palette.Valide : Palette.TexteDoux,
                    () => atelier.Selectionner(emplacement)));
            }

            var choix = atelier.Selection;
            titreDroite.text = Catalogue.Nom(choix);
            texteDroite.text = Catalogue.Role(choix);
            bool possible = config.PeutInstaller(choix, out string raison);
            if (!possible) listeDroite.Add(Avertissement(raison, Palette.Attention));
            foreach (var piece in Catalogue.Pour(choix))
                listeDroite.Add(CartePiece(piece, config.Obtenir(choix) == piece, possible));

            titreBas.text = "Diagnostic";
            titreScore.text = config.Objectif == Objectif.Gamer ? "Aptitude au jeu" : "Aptitude à l'IA";
            texteScore.text = $"{rapport.score} / 100";
            barreScore.style.width = Length.Percent(rapport.score);
            barreScore.style.backgroundColor = rapport.erreurs > 0 ? Palette.Erreur : rapport.score >= 70 ? Palette.Valide : rapport.score >= 40 ? Palette.Attention : Palette.Accent;
            var alim = config.Obtenir(Emplacement.Alimentation);
            infoBas.text = $"Consommation en charge : {rapport.consommation} W" + (alim != null ? $"  ·  Alimentation : {alim.puissanceW} W" : "");
            foreach (var m in rapport.messages)
            {
                Color couleur = m.niveau == Niveau.Erreur ? Palette.Erreur : m.niveau == Niveau.Attention ? Palette.Attention : m.niveau == Niveau.Ok ? Palette.Valide : Palette.Accent;
                string prefixe = m.niveau == Niveau.Erreur ? "Incompatible : " : m.niveau == Niveau.Attention ? "Attention : " : "";
                listeBas.Add(LignePoint(prefixe + m.texte, couleur, m.niveau == Niveau.Conseil ? Palette.TexteDoux : Palette.Texte));
            }
        }

        void RafraichirComprendre()
        {
            titreGauche.text = "Scénarios";
            titreBas.text = "Ce que la machine utilise";

            if (comprendre.Blocage != null)
            {
                titreDroite.text = "PC éteint";
                texteDroite.text = "Le mode Comprendre montre un ordinateur en marche : il faut d'abord qu'il soit complet et compatible.";
                listeDroite.Add(Avertissement(comprendre.Blocage, Palette.Attention));
                var retour = Bouton("Retour au montage", () => comprendre.Activer(false));
                Activer(retour, true);
                retour.style.alignSelf = Align.FlexStart;
                listeDroite.Add(retour);
                infoBas.text = "";
                listeBas.Add(LignePoint("Rien ne circule tant que le PC ne démarre pas.", Palette.TexteDoux, Palette.TexteDoux));
                return;
            }

            for (int i = 0; i < comprendre.Scenarios.Count; i++)
            {
                int index = i;
                var s = comprendre.Scenarios[i];
                bool choisi = i == comprendre.IndexScenario;
                listeGauche.Add(LigneNumerotee(i + 1, s.nom, s.resume, choisi,
                    choisi ? Palette.Accent : Palette.Or, Palette.TexteDoux, () => comprendre.ChoisirScenario(index)));
            }
            listeGauche.Add(Legende());

            var scenario = comprendre.ScenarioCourant;
            var etape = comprendre.EtapeCourante;
            titreDroite.text = scenario.nom;
            texteDroite.text = scenario.resume;

            // Commandes de lecture
            var commandes = Ligne();
            commandes.style.marginBottom = 10;
            commandes.style.flexWrap = Wrap.Wrap;
            var precedent = Bouton("Précédent", comprendre.Precedent);
            precedent.SetEnabled(comprendre.IndexEtape > 0);
            var suivant = Bouton("Suivant", comprendre.Suivant);
            bool derniere = comprendre.IndexEtape >= scenario.etapes.Count - 1;
            Activer(suivant, !derniere);
            suivant.SetEnabled(!derniere);
            suivant.style.marginLeft = 8;
            var auto = Bouton(comprendre.LectureAuto ? "Mettre en pause" : "Lecture auto", comprendre.BasculerLectureAuto);
            Activer(auto, comprendre.LectureAuto);
            auto.style.marginLeft = 8;
            commandes.Add(precedent);
            commandes.Add(suivant);
            commandes.Add(auto);
            listeDroite.Add(commandes);

            for (int i = 0; i < scenario.etapes.Count; i++)
                listeDroite.Add(CarteEtape(i, scenario.etapes[i], i == comprendre.IndexEtape));

            // Jauges
            var cpu = atelier.Config.Obtenir(Emplacement.Processeur);
            var ram = atelier.Config.Obtenir(Emplacement.Memoire);
            var gpu = atelier.Config.Obtenir(Emplacement.CarteGraphique);
            infoBas.text = $"Étape {comprendre.IndexEtape + 1} sur {scenario.etapes.Count}";
            listeBas.Add(LigneCoeurs(etape.coeurs, cpu.coeurs));
            listeBas.Add(LigneJauge("Mémoire vive", etape.ramGo, ram.capaciteGo));
            listeBas.Add(LigneJauge("Mémoire vidéo", etape.vramGo, gpu.vramGo));

            // Ouvrir une piece
            var ouvrir = Ligne();
            ouvrir.style.marginTop = 10;
            ouvrir.style.flexWrap = Wrap.Wrap;
            var invite = Texte("Voir l'intérieur :", 15, Palette.TexteDoux);
            invite.style.width = 190;
            ouvrir.Add(invite);
            foreach (var e in new[] { Emplacement.Processeur, Emplacement.CarteGraphique, Emplacement.Memoire, Emplacement.Stockage })
            {
                var emplacement = e;
                var bouton = Bouton(Catalogue.Nom(e), () => comprendre.OuvrirInterieur(emplacement));
                Activer(bouton, comprendre.Interieur == e);
                bouton.style.marginRight = 8;
                ouvrir.Add(bouton);
            }
            listeBas.Add(ouvrir);

            if (comprendre.Interieur.HasValue)
            {
                panneauInterieur.style.display = DisplayStyle.Flex;
                VueInterieure.Remplir(panneauInterieur, atelier.Config.Obtenir(comprendre.Interieur.Value), etape, comprendre, comprendre.FermerInterieur);
            }
        }

        // Les etiquettes suivent leurs points 3D a chaque image.
        void Update() => PlacerEtiquettes();

        void PlacerEtiquettes()
        {
            if (coucheEtiquettes == null) return;
            bool visibles = comprendre.Actif && comprendre.Blocage == null;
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
                e.style.backgroundColor = actif ? Palette.Texte : Fond;
            }
        }

        // ------------------------------------------------------------ elements

        VisualElement LigneNumerotee(int numero, string titre, string detail, bool choisi, Color couleurPastille, Color couleurDetail, Action clic)
        {
            var ligne = new Button(clic);
            Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.paddingRight = 10;
            ligne.style.paddingTop = ligne.style.paddingBottom = 8;
            ligne.style.marginBottom = 4;
            Arrondir(ligne, 8);
            Color repos = choisi ? Palette.Panneau : Color.clear;
            ligne.style.backgroundColor = repos;
            ligne.style.borderLeftWidth = choisi ? 4 : 0;
            ligne.style.paddingLeft = choisi ? 6 : 10;
            ligne.style.borderLeftColor = Palette.Accent;
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);

            var pastille = new VisualElement();
            pastille.pickingMode = PickingMode.Ignore;
            pastille.style.width = pastille.style.height = 26;
            pastille.style.flexShrink = 0;
            Arrondir(pastille, 13);
            pastille.style.backgroundColor = couleurPastille;
            pastille.style.alignItems = Align.Center;
            pastille.style.justifyContent = Justify.Center;
            pastille.style.marginRight = 10;
            bool pastilleSombre = couleurPastille == Palette.Etabli;
            var chiffre = Texte(numero.ToString(), 14, pastilleSombre ? Palette.TexteDoux : Palette.Ombre, true);
            chiffre.style.unityTextAlign = TextAnchor.MiddleCenter;
            chiffre.pickingMode = PickingMode.Ignore;
            pastille.Add(chiffre);
            ligne.Add(pastille);

            var textes = new VisualElement();
            textes.pickingMode = PickingMode.Ignore;
            textes.style.flexShrink = 1;
            textes.style.alignItems = Align.FlexStart;
            var nom = Texte(titre, 16, Palette.Texte, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            var sous = Texte(detail, 13, couleurDetail);
            sous.pickingMode = PickingMode.Ignore;
            sous.style.whiteSpace = WhiteSpace.Normal;
            textes.Add(sous);
            ligne.Add(textes);
            return ligne;
        }

        VisualElement CartePiece(Piece piece, bool installee, bool possible)
        {
            var carte = Carte(installee ? Palette.Valide : Color.clear);

            var enTete = new VisualElement();
            enTete.style.flexDirection = FlexDirection.Row;
            enTete.style.justifyContent = Justify.SpaceBetween;
            var nom = Texte(piece.nom, 17, Palette.Texte, true);
            nom.style.flexShrink = 1;
            nom.style.whiteSpace = WhiteSpace.Normal;
            enTete.Add(nom);
            enTete.Add(Texte($"{piece.prix} €", 17, Palette.Or, true));
            carte.Add(enTete);

            var specs = Texte(piece.LigneSpecs(), 14, Palette.Accent);
            specs.style.whiteSpace = WhiteSpace.Normal;
            specs.style.marginTop = 2;
            carte.Add(specs);
            var resume = Texte(piece.resume, 14, Palette.TexteDoux);
            resume.style.whiteSpace = WhiteSpace.Normal;
            resume.style.marginTop = 4;
            carte.Add(resume);

            var actions = new VisualElement();
            actions.style.flexDirection = FlexDirection.Row;
            actions.style.marginTop = 8;
            if (installee)
            {
                var etat = Texte("Installée", 15, Palette.Valide, true);
                etat.style.flexGrow = 1;
                etat.style.unityTextAlign = TextAnchor.MiddleLeft;
                actions.Add(etat);
                actions.Add(Bouton("Retirer", () => atelier.Retirer(piece.emplacement)));
            }
            else
            {
                var installer = Bouton("Installer", () => atelier.Installer(piece));
                Activer(installer, possible);
                installer.SetEnabled(possible);
                actions.Add(installer);
            }
            carte.Add(actions);
            return carte;
        }

        VisualElement CarteEtape(int index, Etape etape, bool courante)
        {
            var carte = Carte(courante ? Palette.Accent : Color.clear);
            carte.RegisterCallback<ClickEvent>(_ => comprendre.ChoisirEtape(index));
            var titre = Texte($"{index + 1}. {etape.titre}", 16, courante ? Palette.Texte : Palette.TexteDoux, true);
            titre.style.whiteSpace = WhiteSpace.Normal;
            carte.Add(titre);
            if (!courante) return carte;

            var texte = Texte(etape.texte, 15, Palette.Texte);
            texte.style.whiteSpace = WhiteSpace.Normal;
            texte.style.marginTop = 4;
            carte.Add(texte);
            if (!string.IsNullOrEmpty(etape.alerte))
            {
                var alerte = Avertissement(etape.alerte, Palette.Erreur);
                alerte.style.marginTop = 6;
                alerte.style.marginBottom = 0;
                carte.Add(alerte);
            }
            return carte;
        }

        // Explique les couleurs des flux.
        VisualElement Legende()
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 10;
            bloc.style.paddingTop = 8;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Palette.Panneau;
            bloc.Add(LignePoint("Énergie électrique", Palette.Or, Palette.TexteDoux));
            bloc.Add(LignePoint("Données", Palette.Accent, Palette.TexteDoux));
            bloc.Add(LignePoint("Image vers l'écran", Palette.Valide, Palette.TexteDoux));
            bloc.Add(LignePoint("Goulot : ça bouchonne", Palette.Erreur, Palette.TexteDoux));
            return bloc;
        }

        VisualElement LigneCoeurs(int actifs, int total)
        {
            var ligne = Ligne();
            ligne.style.marginTop = 6;
            var nom = Texte("Cœurs du processeur", 15, Palette.TexteDoux);
            nom.style.width = 190;
            ligne.Add(nom);
            var cases = Ligne();
            cases.style.flexGrow = 1;
            cases.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < total; i++)
            {
                var c = new VisualElement();
                c.style.width = c.style.height = 14;
                c.style.marginRight = 4;
                Arrondir(c, 3);
                c.style.backgroundColor = i < actifs ? Palette.Accent : Palette.Etabli;
                cases.Add(c);
            }
            ligne.Add(cases);
            var valeur = Texte($"{Mathf.Min(actifs, total)} sur {total}", 15, Palette.Texte, true);
            valeur.style.width = 130;
            valeur.style.unityTextAlign = TextAnchor.MiddleRight;
            ligne.Add(valeur);
            return ligne;
        }

        VisualElement LigneJauge(string nomJauge, float demande, float capacite)
        {
            var ligne = Ligne();
            ligne.style.marginTop = 6;
            var nom = Texte(nomJauge, 15, Palette.TexteDoux);
            nom.style.width = 190;
            ligne.Add(nom);
            var remplissage = Jauge(ligne);
            float part = capacite <= 0 ? 0 : demande / capacite;
            bool deborde = part > 1.001f;
            remplissage.style.width = Length.Percent(Mathf.Clamp01(part) * 100f);
            remplissage.style.backgroundColor = deborde ? Palette.Erreur : part > 0.85f ? Palette.Attention : Palette.Valide;
            var valeur = Texte($"{demande:0} sur {capacite:0} Go", 15, deborde ? Palette.Erreur : Palette.Texte, true);
            valeur.style.width = 130;
            valeur.style.unityTextAlign = TextAnchor.MiddleRight;
            ligne.Add(valeur);
            return ligne;
        }

        internal static VisualElement LignePoint(string contenu, Color couleurPoint, Color couleurTexte)
        {
            var ligne = new VisualElement();
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.FlexStart;
            ligne.style.marginTop = 4;
            var point = new VisualElement();
            point.style.width = point.style.height = 10;
            point.style.marginTop = 5;
            point.style.marginRight = 8;
            point.style.flexShrink = 0;
            Arrondir(point, 5);
            point.style.backgroundColor = couleurPoint;
            ligne.Add(point);
            var texte = Texte(contenu, 15, couleurTexte);
            texte.style.whiteSpace = WhiteSpace.Normal;
            texte.style.flexShrink = 1;
            ligne.Add(texte);
            return ligne;
        }

        // ------------------------------------------------------------ briques de style

        internal static VisualElement Panneau()
        {
            var p = new VisualElement();
            p.style.backgroundColor = Fond;
            p.style.paddingLeft = p.style.paddingRight = 16;
            p.style.paddingTop = p.style.paddingBottom = 14;
            Arrondir(p, 14);
            return p;
        }

        static VisualElement Carte(Color lisere)
        {
            var carte = new VisualElement();
            carte.style.backgroundColor = FondCarte;
            carte.style.paddingLeft = carte.style.paddingRight = 12;
            carte.style.paddingTop = carte.style.paddingBottom = 10;
            carte.style.marginBottom = 8;
            Arrondir(carte, 10);
            carte.style.borderLeftWidth = 4;
            carte.style.borderLeftColor = lisere;
            return carte;
        }

        internal static VisualElement Ligne()
        {
            var l = new VisualElement();
            l.style.flexDirection = FlexDirection.Row;
            l.style.alignItems = Align.Center;
            return l;
        }

        // Ajoute un rail a la ligne et renvoie sa partie remplie.
        static VisualElement Jauge(VisualElement ligne)
        {
            var rail = new VisualElement();
            rail.style.flexGrow = 1;
            rail.style.height = 12;
            rail.style.backgroundColor = Palette.Etabli;
            Arrondir(rail, 6);
            ligne.Add(rail);
            var remplissage = new VisualElement();
            remplissage.style.height = 12;
            Arrondir(remplissage, 6);
            rail.Add(remplissage);
            return remplissage;
        }

        static Label Avertissement(string contenu, Color couleur)
        {
            var l = Texte(contenu, 15, couleur, true);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginBottom = 8;
            return l;
        }

        internal static Label Texte(string contenu, int taille, Color couleur, bool gras = false)
        {
            var l = new Label(contenu);
            l.style.fontSize = taille;
            l.style.color = couleur;
            l.style.unityTextAlign = TextAnchor.UpperLeft;
            l.style.unityFontStyleAndWeight = gras ? FontStyle.Bold : FontStyle.Normal;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            return l;
        }

        internal static Button Bouton(string libelle, Action action)
        {
            var b = new Button(action) { text = libelle };
            Nettoyer(b);
            b.style.fontSize = 15;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.paddingLeft = b.style.paddingRight = 16;
            b.style.paddingTop = b.style.paddingBottom = 8;
            Arrondir(b, 8);
            Activer(b, false);
            return b;
        }

        // Bouton "plein" (actif) ou "discret".
        internal static void Activer(Button b, bool actif)
        {
            Color repos = actif ? Palette.Accent : Palette.Panneau;
            b.style.backgroundColor = repos;
            b.style.color = actif ? Palette.Ombre : Palette.Texte;
            b.UnregisterCallback<MouseEnterEvent>(SurvolEntree);
            b.UnregisterCallback<MouseLeaveEvent>(SurvolSortie);
            b.userData = repos;
            b.RegisterCallback<MouseEnterEvent>(SurvolEntree);
            b.RegisterCallback<MouseLeaveEvent>(SurvolSortie);
        }

        static void SurvolEntree(MouseEnterEvent evt)
        {
            if (evt.target is Button b && b.userData is Color c) b.style.backgroundColor = Color.Lerp(c, Color.white, 0.18f);
        }

        static void SurvolSortie(MouseLeaveEvent evt)
        {
            if (evt.target is Button b && b.userData is Color c) b.style.backgroundColor = c;
        }

        static void Nettoyer(Button b)
        {
            b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = b.style.borderBottomWidth = 0;
            b.style.marginLeft = b.style.marginRight = b.style.marginTop = b.style.marginBottom = 0;
            b.style.backgroundColor = Color.clear;
        }

        internal static void Arrondir(VisualElement e, float rayon)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = rayon;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = rayon;
        }
    }
}
