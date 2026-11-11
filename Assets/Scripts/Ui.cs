using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Briques de style de l'interface : tout element visible passe par ici,
    // pour que couleurs, arrondis et tailles restent ceux de la palette.
    public static class Ui
    {
        // Panneaux en verre sombre, bordes d'un trait clair ; cartes et boutons discrets en blanc tres leger.
        public static readonly Color Fond = Palette.Alpha(Color.Lerp(Palette.Ombre, Color.black, 0.4f), 0.9f);
        public static readonly Color FondCarte = new Color(1f, 1f, 1f, 0.055f);
        public static readonly Color FondSurvol = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color FondDiscret = new Color(1f, 1f, 1f, 0.085f);
        public static readonly Color Trait = new Color(1f, 1f, 1f, 0.1f);

        // ------------------------------------------------------------ polices
        // Polices de Windows, lues sur la machine du joueur (rien n'est embarque dans le jeu) :
        // Bahnschrift pour les titres, Segoe UI pour le texte. Si elles manquent, la police de Unity reste en place.
        static bool policesCherchees;
        static FontAsset policeTexte, policeTitre;

        static FontAsset Creer(string famille, string style)
        {
            try { return FontAsset.CreateFontAsset(famille, style, 90); }
            catch (Exception) { return null; }
        }

        static void ChercherPolices()
        {
            if (policesCherchees) return;
            policesCherchees = true;
            policeTexte = Creer("Segoe UI", "Regular");
            var gras = Creer("Segoe UI", "Bold");
            if (policeTexte != null && gras != null) policeTexte.fontWeightTable[7].regularTypeface = gras;
            policeTitre = Creer("Bahnschrift", "SemiBold") ?? Creer("Bahnschrift", "Bold") ?? Creer("Bahnschrift", "Regular");
        }

        // A appeler sur la racine de l'interface : tous les textes en heritent.
        public static void AppliquerPolice(VisualElement racine)
        {
            ChercherPolices();
            if (policeTexte != null) racine.style.unityFontDefinition = new FontDefinition { fontAsset = policeTexte };
        }

        public static void Douceur(VisualElement e)
        {
            e.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("background-color"), new StylePropertyName("border-color") };
            e.style.transitionDuration = new List<TimeValue> { new TimeValue(0.12f, TimeUnit.Second) };
        }

        static void Border(VisualElement e, float epaisseur, Color couleur)
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = epaisseur;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = couleur;
        }

        public static VisualElement Panneau()
        {
            var p = new VisualElement();
            p.style.backgroundColor = Fond;
            p.style.paddingLeft = p.style.paddingRight = 18;
            p.style.paddingTop = p.style.paddingBottom = 16;
            Arrondir(p, 18);
            Border(p, 1, Trait);
            return p;
        }

        public static VisualElement Carte(Color lisere)
        {
            var carte = new VisualElement();
            carte.style.backgroundColor = FondCarte;
            carte.style.paddingLeft = carte.style.paddingRight = 12;
            carte.style.paddingTop = carte.style.paddingBottom = 10;
            carte.style.marginBottom = 8;
            Arrondir(carte, 12);
            Border(carte, 1, Trait);
            carte.style.borderLeftWidth = 3;
            carte.style.borderLeftColor = lisere == Color.clear ? Trait : lisere;
            return carte;
        }

        public static VisualElement Ligne()
        {
            var l = new VisualElement();
            l.style.flexDirection = FlexDirection.Row;
            l.style.alignItems = Align.Center;
            return l;
        }

        public static VisualElement Colonne()
        {
            var c = new VisualElement();
            c.style.flexShrink = 1;
            return c;
        }

        // Ajoute un rail a la ligne et renvoie sa partie remplie.
        public static VisualElement Jauge(VisualElement ligne, int hauteur = 12)
        {
            var rail = new VisualElement();
            rail.style.flexGrow = 1;
            rail.style.height = hauteur;
            rail.style.backgroundColor = FondDiscret;
            Arrondir(rail, hauteur / 2);
            ligne.Add(rail);
            var remplissage = new VisualElement();
            remplissage.style.height = hauteur;
            Arrondir(remplissage, hauteur / 2);
            rail.Add(remplissage);
            return remplissage;
        }

        // Ligne « nom  [jauge]  valeur ».
        public static VisualElement LigneJauge(string nom, float part, Color couleur, string valeur, Color? couleurValeur = null, int largeurNom = 190, int largeurValeur = 150)
        {
            var ligne = Ligne();
            ligne.style.marginTop = 6;
            var etiquette = Texte(nom, 15, Palette.TexteDoux);
            etiquette.style.width = largeurNom;
            ligne.Add(etiquette);
            var remplissage = Jauge(ligne);
            remplissage.style.width = Length.Percent(Mathf.Clamp01(part) * 100f);
            remplissage.style.backgroundColor = couleur;
            var v = Texte(valeur, 15, couleurValeur ?? Palette.Texte, true);
            v.style.width = largeurValeur;
            v.style.unityTextAlign = TextAnchor.MiddleRight;
            ligne.Add(v);
            return ligne;
        }

        public static VisualElement LignePoint(string contenu, Color couleurPoint, Color couleurTexte)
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
            // Largeur fixee avant la mesure : un texte sur plusieurs lignes agrandit bien sa ligne.
            texte.style.flexGrow = 1;
            texte.style.flexBasis = 0;
            ligne.Add(texte);
            return ligne;
        }

        public static Label Avertissement(string contenu, Color couleur)
        {
            var l = Texte(contenu, 15, couleur, true);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginBottom = 8;
            return l;
        }

        public static Label Texte(string contenu, int taille, Color couleur, bool gras = false)
        {
            var l = new Label(contenu);
            l.style.fontSize = taille;
            l.style.color = couleur;
            l.style.unityTextAlign = TextAnchor.UpperLeft;
            l.style.unityFontStyleAndWeight = gras ? FontStyle.Bold : FontStyle.Normal;
            ChercherPolices();
            if (gras && taille >= 20 && policeTitre != null)
            {
                // Les titres ont leur propre police, deja demi-grasse.
                l.style.unityFontDefinition = new FontDefinition { fontAsset = policeTitre };
                l.style.unityFontStyleAndWeight = FontStyle.Normal;
                l.style.letterSpacing = 0.5f;
            }
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            return l;
        }

        public static Label Paragraphe(string contenu, int taille, Color couleur, bool gras = false)
        {
            var l = Texte(contenu, taille, couleur, gras);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.flexShrink = 1;
            return l;
        }

        public static Button Bouton(string libelle, Action action, bool plein = false)
        {
            var b = new Button(action) { text = libelle };
            Nettoyer(b);
            b.style.fontSize = 15;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.paddingLeft = b.style.paddingRight = 18;
            b.style.paddingTop = b.style.paddingBottom = 9;
            Arrondir(b, 10);
            Douceur(b);
            Activer(b, plein);
            SuivreFocus(b);
            return b;
        }

        public static Button PetitBouton(string libelle, Action action, bool plein = false)
        {
            var b = Bouton(libelle, action, plein);
            b.style.fontSize = 13;
            b.style.paddingLeft = b.style.paddingRight = 10;
            b.style.paddingTop = b.style.paddingBottom = 5;
            return b;
        }

        // Bouton "plein" (actif) ou "discret".
        public static void Activer(Button b, bool actif)
        {
            Color repos = actif ? Palette.Accent : FondDiscret;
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
            if (evt.target is Button b && b.userData is Color c) b.style.backgroundColor = c.a < 0.5f ? FondSurvol : Color.Lerp(c, Color.white, 0.22f);
        }

        static void SurvolSortie(MouseLeaveEvent evt)
        {
            if (evt.target is Button b && b.userData is Color c) b.style.backgroundColor = c;
        }

        // Contour visible quand l'element a le focus du clavier.
        public static void SuivreFocus(VisualElement e)
        {
            e.focusable = true;
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = 2;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = Color.clear;
            e.RegisterCallback<FocusInEvent>(_ => Contour(e, Palette.Texte));
            e.RegisterCallback<FocusOutEvent>(_ => Contour(e, Color.clear));
        }

        static void Contour(VisualElement e, Color c)
        {
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c;
        }

        public static void Nettoyer(Button b)
        {
            b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = b.style.borderBottomWidth = 0;
            b.style.marginLeft = b.style.marginRight = b.style.marginTop = b.style.marginBottom = 0;
            b.style.backgroundColor = Color.clear;
        }

        public static void Arrondir(VisualElement e, float rayon)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = rayon;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = rayon;
        }

        public static void Marges(VisualElement e, float haut, float droite, float bas, float gauche)
        {
            e.style.marginTop = haut;
            e.style.marginRight = droite;
            e.style.marginBottom = bas;
            e.style.marginLeft = gauche;
        }

        // Ligne cliquable « (pastille numero) titre / detail », utilisee pour les etapes et les scenarios.
        public static Button LigneNumerotee(string numero, string titre, string detail, bool choisi, Color couleurPastille, Color couleurDetail, Action clic)
        {
            var ligne = new Button(clic);
            Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.paddingRight = 10;
            ligne.style.paddingTop = ligne.style.paddingBottom = 7;
            ligne.style.marginBottom = 3;
            Arrondir(ligne, 10);
            Douceur(ligne);
            Color repos = choisi ? FondDiscret : Color.clear;
            ligne.style.backgroundColor = repos;
            ligne.style.borderLeftWidth = choisi ? 4 : 0;
            ligne.style.paddingLeft = choisi ? 6 : 10;
            ligne.style.borderLeftColor = Palette.Accent;
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
            ligne.RegisterCallback<FocusInEvent>(_ => ligne.style.backgroundColor = FondSurvol);
            ligne.RegisterCallback<FocusOutEvent>(_ => ligne.style.backgroundColor = repos);

            var pastille = new VisualElement();
            pastille.pickingMode = PickingMode.Ignore;
            pastille.style.width = pastille.style.height = 26;
            pastille.style.flexShrink = 0;
            Arrondir(pastille, 13);
            pastille.style.backgroundColor = couleurPastille;
            pastille.style.alignItems = Align.Center;
            pastille.style.justifyContent = Justify.Center;
            pastille.style.marginRight = 10;
            bool sombre = couleurPastille == Palette.Etabli;
            var chiffre = Texte(numero, 14, sombre ? Palette.TexteDoux : Palette.Ombre, true);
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
            if (!string.IsNullOrEmpty(detail))
            {
                var sous = Paragraphe(detail, 13, couleurDetail);
                sous.pickingMode = PickingMode.Ignore;
                textes.Add(sous);
            }
            ligne.Add(textes);
            return ligne;
        }

        // Etoile a cinq branches, pleine (obtenue) ou creuse (a gagner). Dessinee, pour ne dependre d'aucune police.
        public static VisualElement Etoile(bool pleine, int taille)
        {
            var e = new VisualElement();
            e.style.width = e.style.height = taille;
            e.generateVisualContent += ctx =>
            {
                var trait = ctx.painter2D;
                float centre = taille * 0.5f, grand = taille * 0.48f, petit = grand * 0.42f;
                trait.BeginPath();
                for (int i = 0; i < 10; i++)
                {
                    float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                    float rayon = i % 2 == 0 ? grand : petit;
                    var point = new Vector2(centre + Mathf.Cos(angle) * rayon, centre + Mathf.Sin(angle) * rayon);
                    if (i == 0) trait.MoveTo(point); else trait.LineTo(point);
                }
                trait.ClosePath();
                trait.fillColor = pleine ? Palette.Or : Palette.Etabli;
                trait.Fill();
                trait.strokeColor = pleine ? Palette.Or : Palette.TexteDoux;
                trait.lineWidth = Mathf.Max(1f, taille / 16f);
                trait.Stroke();
            };
            return e;
        }

        // Zone qui defile verticalement, sans barre horizontale.
        public static ScrollView Defilement()
        {
            var d = new ScrollView(ScrollViewMode.Vertical);
            d.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            d.style.flexShrink = 1;
            // Barre fine et sombre, sans les fleches du theme par defaut.
            var barre = d.verticalScroller;
            barre.style.width = 10;
            barre.style.marginLeft = 6;
            barre.style.borderLeftWidth = barre.style.borderRightWidth = barre.style.borderTopWidth = barre.style.borderBottomWidth = 0;
            barre.style.backgroundColor = Color.clear;
            barre.lowButton.style.display = DisplayStyle.None;
            barre.highButton.style.display = DisplayStyle.None;
            barre.slider.style.marginTop = barre.slider.style.marginBottom = 0;
            var rail = barre.slider.Q(className: "unity-base-slider__tracker");
            if (rail != null)
            {
                rail.style.backgroundColor = new Color(1f, 1f, 1f, 0.04f);
                rail.style.borderLeftWidth = rail.style.borderRightWidth = rail.style.borderTopWidth = rail.style.borderBottomWidth = 0;
                Arrondir(rail, 5);
            }
            var poignee = barre.slider.Q(className: "unity-base-slider__dragger");
            if (poignee != null)
            {
                poignee.style.backgroundColor = new Color(1f, 1f, 1f, 0.2f);
                poignee.style.borderLeftWidth = poignee.style.borderRightWidth = poignee.style.borderTopWidth = poignee.style.borderBottomWidth = 0;
                poignee.style.width = 10;
                poignee.style.left = 0;
                Arrondir(poignee, 5);
            }
            return d;
        }

        // Rangee d'onglets : renvoie la ligne, l'onglet actif est plein.
        public static VisualElement Onglets(string[] noms, int actif, Action<int> choisir)
        {
            var ligne = Ligne();
            ligne.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < noms.Length; i++)
            {
                int index = i;
                var b = PetitBouton(noms[i], () => choisir(index), i == actif);
                b.style.marginRight = 6;
                b.style.marginBottom = 4;
                ligne.Add(b);
            }
            return ligne;
        }
    }
}
