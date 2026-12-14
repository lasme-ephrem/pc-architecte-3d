using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Reglages du jeu, affiches dans le menu de pause : son (10 palettes), image & themes UI V5 (4 themes),
    // confort et raccourcis clavier/manette complets.
    public static class VueReglages
    {
        public const int Son = 1, Image = 2, Confort = 3, Clavier = 4;

        public static void Ajouter(VisualElement contenu, Atelier atelier, Action rafraichir, int section)
        {
            var r = Sauvegardes.Reglages;
            var sons = atelier.GetComponent<Sons>();

            if (section == Son)
            {
                contenu.Add(GrillePalettes(sons, rafraichir));
                Rangee(contenu, Tr.T("Effets sonores"), Tr.T("Clics, montage, ventilation, alertes et fanfares Carrière."), Curseur(r.volumeSons, v =>
                {
                    r.volumeSons = v;
                    sons.AppliquerVolumes();
                }, () => sons.Jouer(Sons.Type.Pose)));
                Rangee(contenu, Tr.T("Musique d'ambiance"), Tr.T("Boucle stéréo procédurale synchronisée à la palette choisie."), Curseur(r.volumeMusique, v =>
                {
                    r.volumeMusique = v;
                    sons.AppliquerVolumes();
                }, null));
            }

            if (section == Image)
            {
                // ---- Selecteur de themes UI V5 (4 themes en direct)
                var blocTheme = Ui.CarteVitree(Palette.Accent);
                blocTheme.style.marginBottom = 10;
                var teteTheme = Ui.Ligne();
                var pictoTheme = Pictos.Creer("theme", 18, Palette.Accent);
                pictoTheme.style.marginRight = 8;
                teteTheme.Add(pictoTheme);
                teteTheme.Add(Ui.Texte(Tr.T("Thème de l'interface"), 17, Palette.Texte, true));
                teteTheme.Add(Ui.Ressort());
                teteTheme.Add(Ui.Badge(Palette.NomTheme(Palette.ThemeActuel), Palette.Accent));
                blocTheme.Add(teteTheme);
                var aideTheme = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Change instantanément les couleurs, les verres dépolis et l'ambiance lumineuse de tous les écrans."), 13, Palette.TexteDoux));
                Ui.Marges(aideTheme, 4, 0, 10, 0);
                blocTheme.Add(aideTheme);

                var options = new List<OptionVisuelle>();
                foreach (ThemeUi t in Enum.GetValues(typeof(ThemeUi)))
                {
                    options.Add(new OptionVisuelle
                    {
                        titre = Palette.NomTheme(t),
                        sousTitre = Palette.DescriptionTheme(t),
                        badge = t == Palette.ThemeActuel ? Tr.T("Actif") : "",
                        picto = "theme",
                        couleurFond = Palette.ApercuThemeFond(t),
                        couleurAccent = Palette.ApercuThemeAccent(t)
                    });
                }
                blocTheme.Add(Ui.SelecteurVisuel(options, (int)Palette.ThemeActuel, i =>
                {
                    Reglages.ChoisirTheme((ThemeUi)i);
                }, 172));
                contenu.Add(blocTheme);

                Rangee(contenu, Tr.T("Qualité de l'image"), Tr.T("Légère pour une machine modeste, Belle pour le rendu studio et les ombres."),
                    Ui.Onglets(new[] { Tr.T("Légère"), Tr.T("Équilibrée"), Tr.T("Belle") }, r.qualite, i =>
                    {
                        r.qualite = i;
                        Sauvegardes.EnregistrerReglages();
                        Reglages.AppliquerQualite();
                        rafraichir();
                    }));
                Rangee(contenu, Tr.T("Affichage"), Tr.T("Plein écran exclusif natif (recommandé) ou fenêtre 1600×900."), Ui.Onglets(new[] { Tr.T("Plein écran"), Tr.T("Fenêtre") }, r.pleinEcran ? 0 : 1, i =>
                {
                    if ((i == 0) != r.pleinEcran) Reglages.BasculerPleinEcran();
                    rafraichir();
                }));

                // Couleur rapide des lumieres du PC (le Studio RGB complet est accessible dans l'atelier avec G)
                var pastilles = Ui.Ligne();
                pastilles.style.flexWrap = Wrap.Wrap;
                string[] noms = { Tr.T("Bleu"), Tr.T("Vert"), Tr.T("Ambre"), Tr.T("Corail"), Tr.T("Blanc") };
                for (int i = 0; i < Reglages.CouleursEclairage.Length; i++)
                {
                    int index = i;
                    bool choisie = r.couleurEclairage == i;
                    var b = Ui.PetitBouton(noms[i], () =>
                    {
                        Reglages.ChoisirCouleurEclairage(index, atelier);
                        rafraichir();
                    }, false);
                    b.style.marginLeft = 6;
                    b.style.marginBottom = 4;
                    b.style.borderBottomWidth = 4;
                    b.style.borderBottomColor = Reglages.CouleursEclairage[i];
                    if (choisie)
                    {
                        b.style.backgroundColor = Reglages.CouleursEclairage[i];
                        b.style.color = Palette.Ombre;
                    }
                    pastilles.Add(b);
                }
                Rangee(contenu, Tr.T("Couleur des lumières du PC"), Tr.T("Couleur rapide du ruban et des ventilateurs. Touche G dans l'atelier pour le Studio RGB complet."), pastilles);
            }

            if (section == Confort)
            {
                Rangee(contenu, Tr.T("Langue"), null, Ui.Onglets(new[] { "Français", "English" }, r.langue == "en" ? 1 : 0, i =>
                {
                    Reglages.ChoisirLangue(i == 1 ? "en" : "fr");
                    atelier.LangueChangee();
                    rafraichir();
                }));
                int taille = Mathf.Max(0, Array.IndexOf(Reglages.TaillesTexte, r.tailleTexte));
                Rangee(contenu, Tr.T("Taille du texte"), Tr.T("Adapte la lisibilité de toute l'interface, y compris sur les écrans compacts."),
                    Ui.Onglets(new[] { Tr.T("Petit"), Tr.T("Normal"), Tr.T("Grand"), Tr.T("Très grand") }, taille, i =>
                    {
                        r.tailleTexte = Reglages.TaillesTexte[i];
                        Sauvegardes.EnregistrerReglages();
                        Reglages.AppliquerTexte();
                        rafraichir();
                    }));
                Rangee(contenu, Tr.T("Distinguer les flux par leur forme"), Tr.T("Utile si l'on confond les couleurs."),
                    Ui.Onglets(new[] { Tr.T("Non"), Tr.T("Oui") }, r.formesRenforcees ? 1 : 0, i =>
                    {
                        r.formesRenforcees = i == 1;
                        Sauvegardes.EnregistrerReglages();
                        atelier.Comprendre.Redessiner();
                        rafraichir();
                    }));
            }

            if (section == Clavier)
            {
                Rangee(contenu, Tr.T("Passer de Monter à Comprendre"), null, Touches("1", "2"));
                Rangee(contenu, Tr.T("Angles de caméra rapides (3/4, Face, CPU, GPU, Câbles, Dessus)"), null, Touches("F1", "…", "F6"));
                Rangee(contenu, Tr.T("Vision Thermique infrarouge 3D"), Tr.T("Observe la carte de chaleur de chaque composant en direct."), Touches("T"));
                Rangee(contenu, Tr.T("Studio Esthétique RGB & Vitre"), Tr.T("Personnalise les LEDs, effets et vitre latérale."), Touches("G"));
                Rangee(contenu, Tr.T("Laboratoire Overclocking"), null, Touches("O"));
                Rangee(contenu, Tr.T("Mode Carrière (Clients)"), null, Touches("K"));
                Rangee(contenu, Tr.T("Académie Matériel & Examen"), null, Touches("A"));
                Rangee(contenu, Tr.T("Vue éclatée"), null, Touches("E"));
                Rangee(contenu, Tr.T("Ma configuration (liste)"), null, Touches("L"));
                Rangee(contenu, Tr.T("Mode photo"), Tr.T("Entrée enregistre l'image dans Documents, PC Architecte."), Touches("P"));
                Rangee(contenu, Tr.T("Annuler, rétablir"), null, Touches("Ctrl+Z", "Ctrl+Y"));
                Rangee(contenu, Tr.T("Tourner la vue, zoomer"), null, Touches(Tr.T("Flèches"), Tr.T("Page haut"), Tr.T("Page bas")));
                Rangee(contenu, Tr.T("Ouvrir ou fermer ce menu"), null, Touches(Tr.T("Échap")));

                contenu.Add(InterfaceMenus.Intertitre(Tr.T("À la manette")));
                Rangee(contenu, Tr.T("Naviguer, appuyer, revenir"), null, Touches(Tr.T("Croix"), "A", "B"));
                Rangee(contenu, Tr.T("Tourner la vue, zoomer"), null, Touches(Tr.T("Stick droit"), Tr.T("Gâchettes")));
                Rangee(contenu, Tr.T("Emplacement précédent, suivant"), null, Touches("LB", "RB"));
                Rangee(contenu, Tr.T("Allumer ou éteindre le PC"), null, Touches("Y"));
                Rangee(contenu, Tr.T("Vue éclatée"), null, Touches("X"));
                Rangee(contenu, Tr.T("Monter ou Comprendre"), null, Touches(Tr.T("Vue")));
                Rangee(contenu, Tr.T("Ouvrir ou fermer ce menu"), null, Touches("Menu"));
            }
        }

        // Palette de sons : 10 ambiances sur deux colonnes.
        static VisualElement GrillePalettes(Sons sons, Action rafraichir)
        {
            var bloc = Ui.CarteVitree(Palette.Accent);
            bloc.style.marginBottom = 10;
            var teteBloc = Ui.Ligne();
            var pictoSon = Pictos.Creer("son", 18, Palette.Accent);
            pictoSon.style.marginRight = 8;
            teteBloc.Add(pictoSon);
            teteBloc.Add(Ui.Texte(Tr.T("Palette de sons ({0} ambiances)", Sons.Palettes.Length), 16, Palette.Texte, true));
            bloc.Add(teteBloc);
            var aide = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Chaque palette change ensemble la musique, le clic et les effets. Clique sur une carte pour l'écouter."), 13, Palette.TexteDoux));
            Ui.Marges(aide, 3, 0, 10, 0);
            bloc.Add(aide);
            var grille = Ui.Ligne();
            grille.style.flexWrap = Wrap.Wrap;
            grille.style.justifyContent = Justify.SpaceBetween;
            grille.style.alignItems = Align.Stretch;
            int choisie = Sons.Palette;
            for (int i = 0; i < Sons.Palettes.Length; i++)
            {
                int index = i;
                bool active = i == choisie;
                var carte = new Button(() =>
                {
                    sons.ChoisirPalette(index);
                    sons.Clic();
                    sons.JouerDans(Sons.Type.Reussite, 0.15f);
                    rafraichir();
                });
                Ui.Nettoyer(carte);
                carte.AddToClassList(Ui.SonMuet);
                carte.style.width = Length.Percent(49.2f);
                carte.style.marginBottom = 8;
                carte.style.flexDirection = FlexDirection.Column;
                carte.style.alignItems = Align.FlexStart;
                carte.style.justifyContent = Justify.FlexStart;
                Ui.Remplissage(carte, 12, 9);
                Ui.Arrondir(carte, Ui.RayonCarte);
                Ui.Douceur(carte);
                Color repos = active ? Palette.Alpha(Palette.Accent, 0.16f) : Ui.FondDiscret;
                carte.style.backgroundColor = repos;
                Ui.Border(carte, active ? 2 : 1, active ? Palette.Accent : Ui.Trait);
                carte.RegisterCallback<MouseEnterEvent>(_ => carte.style.backgroundColor = Ui.FondSurvol);
                carte.RegisterCallback<MouseLeaveEvent>(_ => carte.style.backgroundColor = repos);
                carte.RegisterCallback<FocusInEvent>(_ => { carte.style.backgroundColor = Ui.FondSurvol; Ui.Border(carte, 2, Palette.Texte); });
                carte.RegisterCallback<FocusOutEvent>(_ => { carte.style.backgroundColor = repos; Ui.Border(carte, active ? 2 : 1, active ? Palette.Accent : Ui.Trait); });

                var tete = Ui.Ligne();
                tete.pickingMode = PickingMode.Ignore;
                tete.style.alignSelf = Align.Stretch;
                tete.style.justifyContent = Justify.SpaceBetween;
                tete.style.alignItems = Align.Center;
                var nom = Ui.Texte(Tr.T(Sons.Palettes[i]), 15, Palette.Texte, true);
                nom.pickingMode = PickingMode.Ignore;
                tete.Add(nom);
                if (active)
                {
                    var marque = Ui.Badge(Tr.T("Choisie"), Palette.Accent);
                    marque.pickingMode = PickingMode.Ignore;
                    tete.Add(marque);
                }
                else if (i == 0)
                {
                    var def = Ui.Badge(Tr.T("Par défaut"), Palette.Valide);
                    def.pickingMode = PickingMode.Ignore;
                    tete.Add(def);
                }
                else if (i >= 10)
                {
                    var nouv = Ui.Badge(Tr.T("Nouveau"), Palette.AccentIA);
                    nouv.pickingMode = PickingMode.Ignore;
                    tete.Add(nouv);
                }
                carte.Add(tete);
                var detail = Ui.SansTroncature(Ui.Paragraphe(Tr.T(Sons.Descriptions[i]), 12, Palette.TexteDoux));
                detail.pickingMode = PickingMode.Ignore;
                detail.style.marginTop = 3;
                carte.Add(detail);
                grille.Add(carte);
            }
            bloc.Add(grille);
            return bloc;
        }

        static void Rangee(VisualElement contenu, string titre, string aide, VisualElement commande)
        {
            var rangee = Ui.Carte(Color.clear);
            rangee.style.flexDirection = FlexDirection.Row;
            rangee.style.alignItems = Align.Center;
            rangee.style.justifyContent = Justify.SpaceBetween;
            rangee.style.paddingTop = rangee.style.paddingBottom = 11;
            var textes = new VisualElement();
            textes.style.flexGrow = 1;
            textes.style.flexShrink = 1;
            textes.style.flexBasis = 0;
            textes.style.marginRight = 16;
            textes.Add(Ui.SansTroncature(Ui.Paragraphe(titre, 15, Palette.Texte, true)));
            if (!string.IsNullOrEmpty(aide))
            {
                var detail = Ui.SansTroncature(Ui.Paragraphe(aide, 13, Palette.TexteDoux));
                detail.style.marginTop = 2;
                textes.Add(detail);
            }
            rangee.Add(textes);
            commande.style.flexShrink = 0;
            rangee.Add(commande);
            contenu.Add(rangee);
        }

        static VisualElement Touches(params string[] noms)
        {
            var ligne = Ui.Ligne();
            foreach (var nom in noms)
            {
                var touche = Ui.Texte(nom, 13, Palette.Texte, true);
                touche.style.backgroundColor = Ui.FondDiscret;
                touche.style.paddingLeft = touche.style.paddingRight = 10;
                touche.style.paddingTop = touche.style.paddingBottom = 4;
                touche.style.marginLeft = 5;
                touche.style.borderLeftWidth = touche.style.borderRightWidth = touche.style.borderTopWidth = 1;
                touche.style.borderBottomWidth = 3;
                touche.style.borderLeftColor = touche.style.borderRightColor = touche.style.borderTopColor = touche.style.borderBottomColor = Ui.Trait;
                Ui.Arrondir(touche, 7);
                ligne.Add(touche);
            }
            return ligne;
        }

        static VisualElement Curseur(float valeur, Action<float> changer, Action essayer)
        {
            var ligne = Ui.Ligne();
            ligne.style.width = 340;
            var curseur = new Slider(0f, 1f) { value = valeur };
            curseur.style.flexGrow = 1;
            curseur.style.marginLeft = curseur.style.marginRight = 0;
            var pourcentage = Ui.Texte(Mathf.RoundToInt(valeur * 100f) + " %", 14, Palette.TexteDoux, true);
            pourcentage.style.width = 58;
            pourcentage.style.unityTextAlign = TextAnchor.MiddleRight;
            curseur.RegisterValueChangedCallback(evt =>
            {
                changer(evt.newValue);
                pourcentage.text = Mathf.RoundToInt(evt.newValue * 100f) + " %";
            });
            curseur.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                Sauvegardes.EnregistrerReglages();
                essayer?.Invoke();
            });
            ligne.Add(curseur);
            ligne.Add(pourcentage);
            return ligne;
        }
    }
}
