using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Interface du simulateur : etapes de montage a gauche, catalogue a droite, diagnostic en bas.
    [RequireComponent(typeof(UIDocument))]
    public class InterfaceAtelier : MonoBehaviour
    {
        static InterfaceAtelier instance;

        UIDocument document;
        Atelier atelier;

        VisualElement listeEtapes, listePieces, listeMessages, barreScore;
        Label titreCategorie, texteRole, texteScore, texteBudget, textePuissance, titreScore;
        Button boutonGamer, boutonIA;

        static readonly Color Fond = Palette.Alpha(Palette.Ombre, 0.93f);
        static readonly Color FondCarte = Palette.Alpha(Palette.Etabli, 0.95f);
        static readonly Color FondSurvol = Palette.Panneau;

        void Start()
        {
            instance = this;
            document = GetComponent<UIDocument>();
            atelier = FindFirstObjectByType<Atelier>();
            Construire();
            atelier.Config.Changee += _ => Rafraichir();
            atelier.SelectionChangee += Rafraichir;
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

            // ---- Bandeau du haut
            var haut = Panneau();
            haut.style.flexDirection = FlexDirection.Row;
            haut.style.alignItems = Align.Center;
            haut.style.justifyContent = Justify.SpaceBetween;
            haut.style.marginBottom = 16;
            racine.Add(haut);

            var titres = new VisualElement();
            titres.Add(Texte("PC Architecte", 30, Palette.Texte, true));
            titres.Add(Texte("Comprendre et monter un ordinateur de 2026", 16, Palette.TexteDoux));
            haut.Add(titres);

            var objectif = new VisualElement();
            objectif.style.flexDirection = FlexDirection.Row;
            objectif.style.alignItems = Align.Center;
            objectif.Add(Texte("Objectif :", 18, Palette.TexteDoux));
            boutonGamer = Bouton("PC gamer", () => atelier.Config.DefinirObjectif(Objectif.Gamer));
            boutonIA = Bouton("PC pour l'IA", () => atelier.Config.DefinirObjectif(Objectif.IA));
            boutonGamer.style.marginLeft = 12;
            boutonIA.style.marginLeft = 8;
            objectif.Add(boutonGamer);
            objectif.Add(boutonIA);
            haut.Add(objectif);

            var budget = new VisualElement();
            budget.style.alignItems = Align.FlexEnd;
            budget.Add(Texte("Prix indicatif", 14, Palette.TexteDoux));
            texteBudget = Texte("0 €", 26, Palette.Or, true);
            budget.Add(texteBudget);
            haut.Add(budget);

            // ---- Zone centrale
            var milieu = new VisualElement();
            milieu.pickingMode = PickingMode.Ignore;
            milieu.style.flexDirection = FlexDirection.Row;
            milieu.style.flexGrow = 1;
            racine.Add(milieu);

            // Gauche : etapes
            var gauche = Panneau();
            gauche.style.width = 330;
            gauche.style.alignSelf = Align.FlexStart;
            gauche.Add(Texte("Étapes du montage", 20, Palette.Texte, true));
            listeEtapes = new VisualElement();
            listeEtapes.style.marginTop = 10;
            gauche.Add(listeEtapes);
            milieu.Add(gauche);

            // Centre : vue 3D libre, diagnostic en bas
            var centre = new VisualElement();
            centre.pickingMode = PickingMode.Ignore;
            centre.style.flexGrow = 1;
            centre.style.justifyContent = Justify.FlexEnd;
            centre.style.paddingLeft = centre.style.paddingRight = 16;
            milieu.Add(centre);

            var aide = Texte("Glisser : tourner la vue  ·  Molette : zoomer  ·  Clic sur une pièce ou un repère : la choisir", 14, Palette.TexteDoux);
            aide.pickingMode = PickingMode.Ignore;
            aide.style.unityTextAlign = TextAnchor.MiddleCenter;
            aide.style.marginBottom = 8;
            centre.Add(aide);

            var diagnostic = Panneau();
            centre.Add(diagnostic);
            var enTete = new VisualElement();
            enTete.style.flexDirection = FlexDirection.Row;
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.style.alignItems = Align.Center;
            diagnostic.Add(enTete);
            enTete.Add(Texte("Diagnostic", 20, Palette.Texte, true));
            textePuissance = Texte("", 15, Palette.TexteDoux);
            enTete.Add(textePuissance);

            var ligneScore = new VisualElement();
            ligneScore.style.flexDirection = FlexDirection.Row;
            ligneScore.style.alignItems = Align.Center;
            ligneScore.style.marginTop = 8;
            diagnostic.Add(ligneScore);
            titreScore = Texte("", 15, Palette.TexteDoux);
            titreScore.style.width = 150;
            ligneScore.Add(titreScore);
            var rail = new VisualElement();
            rail.style.flexGrow = 1;
            rail.style.height = 12;
            rail.style.backgroundColor = Palette.Etabli;
            Arrondir(rail, 6);
            ligneScore.Add(rail);
            barreScore = new VisualElement();
            barreScore.style.height = 12;
            Arrondir(barreScore, 6);
            rail.Add(barreScore);
            texteScore = Texte("0", 20, Palette.Texte, true);
            texteScore.style.width = 80;
            texteScore.style.unityTextAlign = TextAnchor.MiddleRight;
            ligneScore.Add(texteScore);

            listeMessages = new VisualElement();
            listeMessages.style.marginTop = 8;
            diagnostic.Add(listeMessages);

            // Droite : catalogue
            var droite = Panneau();
            droite.style.width = 430;
            titreCategorie = Texte("", 22, Palette.Accent, true);
            droite.Add(titreCategorie);
            texteRole = Texte("", 15, Palette.Texte);
            texteRole.style.whiteSpace = WhiteSpace.Normal;
            texteRole.style.marginTop = 6;
            texteRole.style.marginBottom = 10;
            droite.Add(texteRole);
            var defilement = new ScrollView(ScrollViewMode.Vertical);
            defilement.style.flexGrow = 1;
            droite.Add(defilement);
            listePieces = defilement.contentContainer;
            milieu.Add(droite);
        }

        // ------------------------------------------------------------ mise a jour

        void Rafraichir()
        {
            var config = atelier.Config;
            var rapport = Diagnostic.Analyser(config);

            Activer(boutonGamer, config.Objectif == Objectif.Gamer);
            Activer(boutonIA, config.Objectif == Objectif.IA);
            texteBudget.text = $"{rapport.prixTotal:N0} €".Replace(',', ' ');

            // Etapes
            listeEtapes.Clear();
            int numero = 1;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
                listeEtapes.Add(LigneEtape(numero++, e));

            // Catalogue de l'emplacement choisi
            var choix = atelier.Selection;
            titreCategorie.text = Catalogue.Nom(choix);
            texteRole.text = Catalogue.Role(choix);
            listePieces.Clear();
            bool possible = config.PeutInstaller(choix, out string raison);
            if (!possible)
            {
                var blocage = Texte(raison, 15, Palette.Attention, true);
                blocage.style.whiteSpace = WhiteSpace.Normal;
                blocage.style.marginBottom = 8;
                listePieces.Add(blocage);
            }
            foreach (var piece in Catalogue.Pour(choix))
                listePieces.Add(CartePiece(piece, config.Obtenir(choix) == piece, possible));

            // Diagnostic
            titreScore.text = config.Objectif == Objectif.Gamer ? "Aptitude au jeu" : "Aptitude à l'IA";
            texteScore.text = $"{rapport.score} / 100";
            barreScore.style.width = Length.Percent(rapport.score);
            barreScore.style.backgroundColor = rapport.erreurs > 0 ? Palette.Erreur : rapport.score >= 70 ? Palette.Valide : rapport.score >= 40 ? Palette.Attention : Palette.Accent;
            var alim = config.Obtenir(Emplacement.Alimentation);
            textePuissance.text = $"Consommation en charge : {rapport.consommation} W" + (alim != null ? $"  ·  Alimentation : {alim.puissanceW} W" : "");

            listeMessages.Clear();
            foreach (var m in rapport.messages) listeMessages.Add(LigneMessage(m));
        }

        VisualElement LigneEtape(int numero, Emplacement e)
        {
            var piece = atelier.Config.Obtenir(e);
            bool choisi = atelier.Selection == e;
            bool accessible = atelier.Config.PeutInstaller(e, out _);

            var ligne = new Button(() => atelier.Selectionner(e));
            Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.paddingLeft = ligne.style.paddingRight = 10;
            ligne.style.paddingTop = ligne.style.paddingBottom = 8;
            ligne.style.marginBottom = 4;
            Arrondir(ligne, 8);
            Color repos = choisi ? Palette.Panneau : Color.clear;
            ligne.style.backgroundColor = repos;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.borderLeftWidth = choisi ? 4 : 0;
            ligne.style.paddingLeft = choisi ? 6 : 10;
            ligne.style.borderLeftColor = Palette.Accent;
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);

            var pastille = new VisualElement();
            pastille.pickingMode = PickingMode.Ignore;
            pastille.style.width = pastille.style.height = 26;
            Arrondir(pastille, 13);
            pastille.style.backgroundColor = piece != null ? Palette.Valide : accessible ? Palette.Or : Palette.Etabli;
            pastille.style.alignItems = Align.Center;
            pastille.style.justifyContent = Justify.Center;
            pastille.style.marginRight = 10;
            var chiffre = Texte(numero.ToString(), 14, piece != null || accessible ? Palette.Ombre : Palette.TexteDoux, true);
            chiffre.style.unityTextAlign = TextAnchor.MiddleCenter;
            chiffre.pickingMode = PickingMode.Ignore;
            pastille.Add(chiffre);
            ligne.Add(pastille);

            var textes = new VisualElement();
            textes.pickingMode = PickingMode.Ignore;
            textes.style.flexShrink = 1;
            textes.style.alignItems = Align.FlexStart;
            var nom = Texte(Catalogue.Nom(e), 16, Palette.Texte, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            var detail = Texte(piece != null ? piece.nom : accessible ? "À choisir" : "Pas encore accessible", 13, piece != null ? Palette.Valide : Palette.TexteDoux);
            detail.pickingMode = PickingMode.Ignore;
            textes.Add(detail);
            ligne.Add(textes);
            return ligne;
        }

        VisualElement CartePiece(Piece piece, bool installee, bool possible)
        {
            var carte = new VisualElement();
            carte.style.backgroundColor = FondCarte;
            carte.style.paddingLeft = carte.style.paddingRight = 12;
            carte.style.paddingTop = carte.style.paddingBottom = 10;
            carte.style.marginBottom = 8;
            Arrondir(carte, 10);
            carte.style.borderLeftWidth = 4;
            carte.style.borderLeftColor = installee ? Palette.Valide : Color.clear;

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

        VisualElement LigneMessage(Message m)
        {
            var ligne = new VisualElement();
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.FlexStart;
            ligne.style.marginTop = 4;
            Color couleur = m.niveau == Niveau.Erreur ? Palette.Erreur : m.niveau == Niveau.Attention ? Palette.Attention : m.niveau == Niveau.Ok ? Palette.Valide : Palette.Accent;
            var point = new VisualElement();
            point.style.width = point.style.height = 10;
            point.style.marginTop = 5;
            point.style.marginRight = 8;
            point.style.flexShrink = 0;
            Arrondir(point, 5);
            point.style.backgroundColor = couleur;
            ligne.Add(point);
            string prefixe = m.niveau == Niveau.Erreur ? "Incompatible : " : m.niveau == Niveau.Attention ? "Attention : " : "";
            var texte = Texte(prefixe + m.texte, 15, m.niveau == Niveau.Conseil ? Palette.TexteDoux : Palette.Texte);
            texte.style.whiteSpace = WhiteSpace.Normal;
            texte.style.flexShrink = 1;
            ligne.Add(texte);
            return ligne;
        }

        // ------------------------------------------------------------ briques de style

        static VisualElement Panneau()
        {
            var p = new VisualElement();
            p.style.backgroundColor = Fond;
            p.style.paddingLeft = p.style.paddingRight = 16;
            p.style.paddingTop = p.style.paddingBottom = 14;
            Arrondir(p, 14);
            return p;
        }

        static Label Texte(string contenu, int taille, Color couleur, bool gras = false)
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

        static Button Bouton(string libelle, Action action)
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
        static void Activer(Button b, bool actif)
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

        static void Arrondir(VisualElement e, float rayon)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = rayon;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = rayon;
        }
    }
}
