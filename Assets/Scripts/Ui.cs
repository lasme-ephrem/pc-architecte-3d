using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Charte graphique de l'interface (version 3) : tout element visible passe par ici,
    // pour que couleurs, arrondis, espacements et mouvements soient les memes sur tous les ecrans.
    //   - surfaces opaques en trois niveaux (panneau, carte, survol) : le decor ne se voit plus a travers ;
    //   - une seule couleur d'accent (bleu), l'or pour les prix, le vert pour ce qui est fait ;
    //   - boutons principaux en degrade, boutons secondaires sombres, pictogrammes dessines (Pictos).
    public static class Ui
    {
        public static readonly Color Encre = Hex("#0A0E14");          // voiles et fonds d'ecran
        public static readonly Color Fond = Palette.Alpha(Hex("#121922"), 0.97f);   // panneaux
        public static readonly Color FondPlein = Hex("#121922");
        public static readonly Color FondCarte = Hex("#1A232F");      // cartes posees sur un panneau
        public static readonly Color FondSurvol = Hex("#28364A");
        public static readonly Color FondDiscret = Hex("#222D3B");    // boutons secondaires, rails
        public static readonly Color Trait = new Color(1f, 1f, 1f, 0.09f);
        public static readonly Color TraitFort = new Color(1f, 1f, 1f, 0.2f);
        public static readonly Color AccentB = Hex("#5B8DFF");        // seconde couleur du degrade d'accent

        public const int Rayon = 16, RayonCarte = 14, RayonBouton = 11;

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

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

        public static void PoliceTitre(VisualElement e)
        {
            ChercherPolices();
            if (policeTitre == null) return;
            e.style.unityFontDefinition = new FontDefinition { fontAsset = policeTitre };
            e.style.unityFontStyleAndWeight = FontStyle.Normal;
        }

        // ------------------------------------------------------------ mouvements

        static readonly List<StylePropertyName> ProprietesDouces = new List<StylePropertyName>
        {
            new StylePropertyName("background-color"), new StylePropertyName("border-color"), new StylePropertyName("scale"),
            new StylePropertyName("translate"), new StylePropertyName("opacity"), new StylePropertyName("-unity-background-image-tint-color")
        };

        public static void Douceur(VisualElement e, float duree = 0.14f)
        {
            e.style.transitionProperty = ProprietesDouces;
            e.style.transitionDuration = new List<TimeValue> { new TimeValue(duree, TimeUnit.Second) };
            e.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOut) };
        }

        // L'element grossit un peu sous le pointeur (cartes, tuiles, boutons principaux).
        public static void Elan(VisualElement e, float echelle = 1.03f)
        {
            Douceur(e);
            e.RegisterCallback<MouseEnterEvent>(_ => e.style.scale = new Scale(new Vector3(echelle, echelle, 1f)));
            e.RegisterCallback<MouseLeaveEvent>(_ => e.style.scale = new Scale(Vector3.one));
        }

        // Entree en scene : l'element monte de quelques pixels en devenant opaque. A reserver aux ecrans
        // construits une fois (menus) : un contenu redessine sans cesse clignoterait.
        public static void Apparaitre(VisualElement e, float retard = 0f, float decalage = 14f)
        {
            e.style.opacity = 0f;
            e.style.translate = new Translate(0, decalage);
            e.style.transitionProperty = ProprietesDouces;
            e.style.transitionDuration = new List<TimeValue> { new TimeValue(0.32f, TimeUnit.Second) };
            e.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutCubic) };
            e.schedule.Execute(() =>
            {
                e.style.opacity = 1f;
                e.style.translate = new Translate(0, 0);
            }).StartingIn((long)(retard * 1000f) + 20);
        }

        // ------------------------------------------------------------ degrades

        static readonly Dictionary<string, Texture2D> degrades = new Dictionary<string, Texture2D>();

        // Petite texture en degrade (de a vers b : de gauche a droite, ou de haut en bas).
        public static Texture2D Degrade(Color a, Color b, bool vertical = false)
        {
            string cle = ColorUtility.ToHtmlStringRGBA(a) + ColorUtility.ToHtmlStringRGBA(b) + vertical;
            if (degrades.TryGetValue(cle, out var t) && t != null) return t;
            const int n = 64;
            t = new Texture2D(vertical ? 1 : n, vertical ? n : 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < n; i++)
            {
                float part = i / (float)(n - 1);
                var c = Color.Lerp(a, b, vertical ? 1f - part : part);
                if (vertical) t.SetPixel(0, i, c); else t.SetPixel(i, 0, c);
            }
            t.Apply(false, true);
            degrades[cle] = t;
            return t;
        }

        // Voile qui reste plein sur une part de la largeur (plateau), puis s'efface en douceur vers la droite.
        public static void Voile(VisualElement e, Color couleur, float plateau)
        {
            string cle = "voile" + ColorUtility.ToHtmlStringRGBA(couleur) + plateau.ToString("0.00");
            if (!degrades.TryGetValue(cle, out var t) || t == null)
            {
                const int n = 128;
                t = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < n; i++)
                {
                    float part = i / (float)(n - 1);
                    float fondu = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(plateau, 1f, part));
                    t.SetPixel(i, 0, new Color(couleur.r, couleur.g, couleur.b, couleur.a * fondu));
                }
                t.Apply(false, true);
                degrades[cle] = t;
            }
            e.style.backgroundImage = new StyleBackground(t);
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            e.style.backgroundColor = Color.clear;
        }

        public static void FondDegrade(VisualElement e, Color a, Color b, bool vertical = false)
        {
            e.style.backgroundImage = new StyleBackground(Degrade(a, b, vertical));
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            e.style.backgroundColor = Color.clear;
        }

        // ------------------------------------------------------------ surfaces

        public static void Border(VisualElement e, float epaisseur, Color couleur)
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = epaisseur;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = couleur;
        }

        public static void Remplissage(VisualElement e, float horizontal, float vertical)
        {
            e.style.paddingLeft = e.style.paddingRight = horizontal;
            e.style.paddingTop = e.style.paddingBottom = vertical;
        }

        public static VisualElement Panneau()
        {
            var p = new VisualElement();
            p.style.backgroundColor = Fond;
            Remplissage(p, 18, 16);
            Arrondir(p, Rayon);
            Border(p, 1, Trait);
            return p;
        }

        public static VisualElement Carte(Color lisere)
        {
            var carte = new VisualElement();
            carte.style.backgroundColor = FondCarte;
            Remplissage(carte, 12, 10);
            carte.style.marginBottom = 8;
            Arrondir(carte, RayonCarte);
            Border(carte, 1, Trait);
            if (lisere != Color.clear)
            {
                carte.style.borderLeftWidth = 3;
                carte.style.borderLeftColor = lisere;
            }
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

        public static VisualElement Ressort()
        {
            var r = new VisualElement();
            r.pickingMode = PickingMode.Ignore;
            r.style.flexGrow = 1;
            return r;
        }

        // Trait horizontal fin entre deux blocs.
        public static VisualElement Separateur(float marge = 10f)
        {
            var s = new VisualElement();
            s.style.height = 1;
            s.style.backgroundColor = Trait;
            s.style.marginTop = s.style.marginBottom = marge;
            s.style.flexShrink = 0;
            return s;
        }

        // Ajoute un rail a la ligne et renvoie sa partie remplie.
        public static VisualElement Jauge(VisualElement ligne, int hauteur = 10)
        {
            var rail = new VisualElement();
            rail.style.flexGrow = 1;
            rail.style.height = hauteur;
            rail.style.backgroundColor = FondDiscret;
            Arrondir(rail, hauteur / 2);
            rail.style.overflow = Overflow.Hidden;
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
            point.style.width = point.style.height = 8;
            point.style.marginTop = 6;
            point.style.marginRight = 9;
            point.style.flexShrink = 0;
            Arrondir(point, 4);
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
            var l = Texte(contenu, 14, couleur, true);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginBottom = 8;
            l.style.backgroundColor = Palette.Alpha(couleur, 0.12f);
            Remplissage(l, 10, 7);
            Arrondir(l, 9);
            return l;
        }

        // ------------------------------------------------------------ textes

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

        // Petit titre de rubrique, en capitales espacees.
        public static Label TitreSection(string contenu, Color? couleur = null)
        {
            var l = Texte(contenu.ToUpperInvariant(), 12, couleur ?? Palette.TexteDoux, true);
            l.style.letterSpacing = 1.6f;
            return l;
        }

        // Etiquette en forme de pilule : une caracteristique, un etat.
        public static Label Puce(string contenu, Color couleur, bool pleine = false)
        {
            var l = Texte(contenu, 12, pleine ? Encre : couleur, true);
            l.style.backgroundColor = pleine ? couleur : Palette.Alpha(couleur, 0.14f);
            Remplissage(l, 8, 2);
            l.style.marginRight = 5;
            l.style.marginBottom = 4;
            Arrondir(l, 20);
            l.style.flexShrink = 0;
            return l;
        }

        // ------------------------------------------------------------ boutons

        class EtatBouton { public bool plein; public Color repos; public VisualElement picto; }

        public static Button Bouton(string libelle, Action action, bool plein = false)
        {
            var b = new Button(action) { text = libelle };
            Nettoyer(b);
            b.style.fontSize = 15;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            Remplissage(b, 18, 9);
            Arrondir(b, RayonBouton);
            Douceur(b);
            Activer(b, plein);
            SuivreFocus(b);
            return b;
        }

        public static Button PetitBouton(string libelle, Action action, bool plein = false)
        {
            var b = Bouton(libelle, action, plein);
            b.style.fontSize = 13;
            Remplissage(b, 11, 5);
            Arrondir(b, 9);
            return b;
        }

        // Bouton « pictogramme + mot ».
        public static Button BoutonPicto(string picto, string libelle, Action action, bool plein = false, int taille = 18)
        {
            var b = new Button(action);
            Nettoyer(b);
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            Remplissage(b, string.IsNullOrEmpty(libelle) ? 9 : 14, 8);
            Arrondir(b, RayonBouton);
            Douceur(b);
            var dessin = Pictos.Creer(picto, taille, Palette.Texte);
            b.Add(dessin);
            if (!string.IsNullOrEmpty(libelle))
            {
                var texte = Texte(libelle, 14, Palette.Texte, true);
                texte.name = "libelle";
                texte.pickingMode = PickingMode.Ignore;
                texte.style.marginLeft = 7;
                b.Add(texte);
            }
            b.userData = new EtatBouton { picto = dessin };
            Activer(b, plein);
            SuivreFocus(b);
            return b;
        }

        // Bouton "plein" (actif) ou "discret".
        public static void Activer(Button b, bool actif)
        {
            var etat = b.userData as EtatBouton ?? new EtatBouton();
            bool premiereFois = !(b.userData is EtatBouton) || !b.ClassListContains("ui-bouton");
            etat.plein = actif;
            etat.repos = actif ? Palette.Accent : FondDiscret;
            b.userData = etat;
            Color encre = actif ? Encre : Palette.Texte;
            b.style.color = encre;
            var libelle = b.Q<Label>("libelle");
            if (libelle != null) libelle.style.color = encre;
            Pictos.Teinter(etat.picto, encre);
            Peindre(b, etat, false);
            if (premiereFois)
            {
                b.AddToClassList("ui-bouton");
                b.RegisterCallback<MouseEnterEvent>(_ => Peindre(b, b.userData as EtatBouton, true));
                b.RegisterCallback<MouseLeaveEvent>(_ => Peindre(b, b.userData as EtatBouton, false));
            }
        }

        static void Peindre(Button b, EtatBouton etat, bool survol)
        {
            if (etat == null) return;
            if (etat.plein)
            {
                FondDegrade(b, Palette.Accent, AccentB);
                b.style.unityBackgroundImageTintColor = survol ? Color.white : new Color(0.9f, 0.9f, 0.9f, 1f);
            }
            else
            {
                b.style.backgroundImage = StyleKeyword.None;
                b.style.backgroundColor = survol ? FondSurvol : etat.repos;
            }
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

        // Pastille ronde qui porte un pictogramme (famille de piece, embleme de profil).
        public static VisualElement Pastille(string picto, int taille, Color fond, Color couleurPicto)
        {
            var p = new VisualElement();
            p.pickingMode = PickingMode.Ignore;
            p.style.width = p.style.height = taille;
            p.style.flexShrink = 0;
            p.style.alignItems = Align.Center;
            p.style.justifyContent = Justify.Center;
            p.style.backgroundColor = fond;
            Arrondir(p, taille * 0.32f);
            p.Add(Pictos.Creer(picto, Mathf.RoundToInt(taille * 0.6f), couleurPicto));
            return p;
        }

        // Ligne cliquable « (pastille numero) titre / detail », utilisee pour les scenarios.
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
            Arrondir(ligne, 11);
            Douceur(ligne);
            Color repos = choisi ? FondCarte : Color.clear;
            ligne.style.backgroundColor = repos;
            ligne.style.borderLeftWidth = choisi ? 3 : 0;
            ligne.style.paddingLeft = choisi ? 7 : 10;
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
            var chiffre = Texte(numero, 14, sombre ? Palette.TexteDoux : Encre, true);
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
            e.style.flexShrink = 0;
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
                trait.fillColor = pleine ? Palette.Or : FondDiscret;
                trait.Fill();
                trait.strokeColor = pleine ? Palette.Or : Palette.Alpha(Palette.TexteDoux, 0.6f);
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
            barre.style.width = 8;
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
                Arrondir(rail, 4);
            }
            var poignee = barre.slider.Q(className: "unity-base-slider__dragger");
            if (poignee != null)
            {
                poignee.style.backgroundColor = new Color(1f, 1f, 1f, 0.22f);
                poignee.style.borderLeftWidth = poignee.style.borderRightWidth = poignee.style.borderTopWidth = poignee.style.borderBottomWidth = 0;
                poignee.style.width = 8;
                poignee.style.left = 0;
                Arrondir(poignee, 4);
            }
            return d;
        }

        // Rangee d'onglets reunis dans un meme rail : l'onglet actif est plein.
        // Classes qui disent quel son fait un bouton (voir InterfaceMenus) et comment le pointeur le montre (voir Pointeur).
        public const string SonMuet = "son-muet", SonOnglet = "son-onglet", SonFermer = "son-fermer", SonAjout = "son-ajout";
        public const string Saisissable = "saisissable";

        // Poignee de saisie : six points et un mot. Elle dit « attrape-moi » ; c'est l'element qui la porte qui reagit.
        public static VisualElement Poignee(string libelle)
        {
            var p = Ligne();
            p.AddToClassList(Saisissable);
            p.style.alignItems = Align.Center;
            p.style.flexShrink = 0;
            Remplissage(p, 9, 5);
            Arrondir(p, 9);
            Border(p, 1, Trait);
            p.style.backgroundColor = FondDiscret;
            Douceur(p);
            var picto = Pictos.Creer("poignee", 15, Palette.TexteDoux);
            picto.pickingMode = PickingMode.Ignore;
            p.Add(picto);
            Label texte = null;
            if (!string.IsNullOrEmpty(libelle))
            {
                picto.style.marginRight = 5;
                texte = Texte(libelle, 13, Palette.TexteDoux, true);
                texte.pickingMode = PickingMode.Ignore;
                p.Add(texte);
            }
            p.RegisterCallback<MouseEnterEvent>(_ => { Border(p, 1, Palette.Accent); Pictos.Teinter(picto, Palette.Accent); if (texte != null) texte.style.color = Palette.Texte; });
            p.RegisterCallback<MouseLeaveEvent>(_ => { Border(p, 1, Trait); Pictos.Teinter(picto, Palette.TexteDoux); if (texte != null) texte.style.color = Palette.TexteDoux; });
            return p;
        }

        public static VisualElement Onglets(string[] noms, int actif, Action<int> choisir)
        {
            var ligne = Ligne();
            ligne.style.flexWrap = Wrap.Wrap;
            ligne.style.alignSelf = Align.FlexStart;
            ligne.style.backgroundColor = FondDiscret;
            Remplissage(ligne, 3, 3);
            Arrondir(ligne, 12);
            for (int i = 0; i < noms.Length; i++)
            {
                int index = i;
                var b = PetitBouton(noms[i], () => choisir(index), i == actif);
                b.AddToClassList(SonOnglet);
                if (i != actif)
                {
                    // Dans le rail, un onglet au repos n'a pas de fond propre.
                    var etat = b.userData as EtatBouton;
                    etat.repos = Color.clear;
                    b.style.backgroundColor = Color.clear;
                    b.style.color = Palette.TexteDoux;
                }
                Remplissage(b, 13, 6);
                ligne.Add(b);
            }
            return ligne;
        }

        // Bouton rond de fermeture, en haut a droite d'un panneau.
        public static Button Fermer(Action action)
        {
            var b = BoutonPicto("fermer", null, action, false, 16);
            b.AddToClassList(SonFermer);
            Remplissage(b, 7, 7);
            Arrondir(b, 20);
            return b;
        }

        // En-tete d'un panneau : pictogramme, titre, et bouton de fermeture a droite si une action est donnee.
        public static VisualElement EnTete(string picto, string titre, Action fermer = null, string sousTitre = null)
        {
            var ligne = Ligne();
            ligne.style.marginBottom = 10;
            if (picto != null)
            {
                var pastille = Pastille(picto, 38, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent);
                pastille.style.marginRight = 12;
                ligne.Add(pastille);
            }
            var textes = Colonne();
            textes.style.flexGrow = 1;
            textes.Add(Texte(titre, 22, Palette.Texte, true));
            if (!string.IsNullOrEmpty(sousTitre)) textes.Add(Paragraphe(sousTitre, 14, Palette.TexteDoux));
            ligne.Add(textes);
            if (fermer != null) ligne.Add(Fermer(fermer));
            return ligne;
        }
    }
}
