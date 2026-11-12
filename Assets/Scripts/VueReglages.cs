using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Reglages du jeu, affiches dans le menu de pause : un onglet par famille (son, image, confort, clavier),
    // une rangee par reglage (son nom et son aide a gauche, sa commande a droite).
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
                Rangee(contenu, Tr.T("Effets sonores"), null, Curseur(r.volumeSons, v =>
                {
                    r.volumeSons = v;
                    sons.AppliquerVolumes();
                }, () => sons.Jouer(Sons.Type.Pose)));
                Rangee(contenu, Tr.T("Musique d'ambiance"), null, Curseur(r.volumeMusique, v =>
                {
                    r.volumeMusique = v;
                    sons.AppliquerVolumes();
                }, null));
            }

            if (section == Image)
            {
                Rangee(contenu, Tr.T("Qualité de l'image"), Tr.T("Légère pour une machine modeste, Belle pour le flou d'arrière-plan."),
                    Ui.Onglets(new[] { Tr.T("Légère"), Tr.T("Équilibrée"), Tr.T("Belle") }, r.qualite, i =>
                    {
                        r.qualite = i;
                        Sauvegardes.EnregistrerReglages();
                        Reglages.AppliquerQualite();
                        rafraichir();
                    }));
                Rangee(contenu, Tr.T("Affichage"), null, Ui.Onglets(new[] { Tr.T("Plein écran"), Tr.T("Fenêtre") }, r.pleinEcran ? 0 : 1, i =>
                {
                    if ((i == 0) != r.pleinEcran) Reglages.BasculerPleinEcran();
                    rafraichir();
                }));

                // Couleur des lumieres du PC : cinq pastilles
                var pastilles = Ui.Ligne();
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
                    b.style.borderBottomWidth = 4;
                    b.style.borderBottomColor = Reglages.CouleursEclairage[i];
                    if (choisie)
                    {
                        b.style.backgroundColor = Reglages.CouleursEclairage[i];
                        b.style.color = Palette.Ombre;
                    }
                    pastilles.Add(b);
                }
                Rangee(contenu, Tr.T("Couleur des lumières du PC"), Tr.T("Couleur du ruban, des ventilateurs et des liserés."), pastilles);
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
                Rangee(contenu, Tr.T("Taille du texte"), null,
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
                Rangee(contenu, Tr.T("Passer d'un bouton à l'autre"), null, Touches("Tab"));
                Rangee(contenu, Tr.T("Appuyer sur le bouton choisi"), null, Touches(Tr.T("Entrée")));
                Rangee(contenu, Tr.T("Passer de Monter à Comprendre"), null, Touches("1", "2"));
                Rangee(contenu, Tr.T("Tourner la vue"), null, Touches(Tr.T("Flèches")));
                Rangee(contenu, Tr.T("Zoomer"), null, Touches(Tr.T("Page haut"), Tr.T("Page bas")));
                Rangee(contenu, Tr.T("Ouvrir ou fermer ce menu"), null, Touches(Tr.T("Échap")));
                Rangee(contenu, Tr.T("Annuler, rétablir"), null, Touches("Ctrl+Z", "Ctrl+Y"));
                Rangee(contenu, Tr.T("Vue éclatée"), null, Touches("E"));
                Rangee(contenu, Tr.T("Mode photo"), Tr.T("Entrée enregistre l'image dans Documents, PC Architecte."), Touches("P"));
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

        // Une rangee : nom et aide a gauche, commande a droite.
        // Palette de sons : une carte par ambiance, sur deux colonnes. L'instrument des effets, le clic et la musique changent ensemble ;
        // un clic sur une carte la choisit et la fait entendre (son clic, puis son petit air de reussite).
        static VisualElement GrillePalettes(Sons sons, Action rafraichir)
        {
            var bloc = Ui.Carte(Color.clear);
            bloc.style.paddingTop = 12;
            bloc.Add(Ui.Paragraphe(Tr.T("Palette de sons"), 16, Palette.Texte, true));
            var aide = Ui.Paragraphe(Tr.T("Chaque palette change ensemble la musique, le clic et les effets. Clique sur une carte pour l'écouter."), 13, Palette.TexteDoux);
            Ui.Marges(aide, 2, 0, 10, 0);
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
                carte.AddToClassList(Ui.SonMuet);   // le son joue est celui de la palette choisie, pas celui d'avant
                carte.style.width = Length.Percent(49.3f);
                carte.style.marginBottom = 8;
                carte.style.flexDirection = FlexDirection.Column;
                carte.style.alignItems = Align.FlexStart;
                carte.style.justifyContent = Justify.FlexStart;
                Ui.Remplissage(carte, 12, 9);
                Ui.Arrondir(carte, 12);
                Ui.Douceur(carte);
                Color repos = active ? Palette.Alpha(Palette.Accent, 0.16f) : Ui.FondDiscret;
                carte.style.backgroundColor = repos;
                carte.style.borderLeftWidth = carte.style.borderRightWidth = carte.style.borderTopWidth = carte.style.borderBottomWidth = 2;
                Color bord = active ? Palette.Accent : Color.clear;
                carte.style.borderLeftColor = carte.style.borderRightColor = carte.style.borderTopColor = carte.style.borderBottomColor = bord;
                carte.RegisterCallback<MouseEnterEvent>(_ => carte.style.backgroundColor = Ui.FondSurvol);
                carte.RegisterCallback<MouseLeaveEvent>(_ => carte.style.backgroundColor = repos);
                carte.RegisterCallback<FocusInEvent>(_ =>
                {
                    carte.style.backgroundColor = Ui.FondSurvol;
                    carte.style.borderLeftColor = carte.style.borderRightColor = carte.style.borderTopColor = carte.style.borderBottomColor = Palette.Texte;
                });
                carte.RegisterCallback<FocusOutEvent>(_ =>
                {
                    carte.style.backgroundColor = repos;
                    carte.style.borderLeftColor = carte.style.borderRightColor = carte.style.borderTopColor = carte.style.borderBottomColor = bord;
                });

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
                    var marque = Ui.Texte(Tr.T("Choisie"), 12, Palette.Accent, true);
                    marque.pickingMode = PickingMode.Ignore;
                    tete.Add(marque);
                }
                carte.Add(tete);
                var detail = Ui.Paragraphe(Tr.T(Sons.Descriptions[i]), 12, Palette.TexteDoux);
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
            rangee.style.paddingTop = rangee.style.paddingBottom = 12;
            var textes = new VisualElement();
            textes.style.flexGrow = 1;
            textes.style.flexShrink = 1;
            textes.style.flexBasis = 0;
            textes.style.marginRight = 16;
            textes.Add(Ui.Paragraphe(titre, 16, Palette.Texte, true));
            if (!string.IsNullOrEmpty(aide))
            {
                var detail = Ui.Paragraphe(aide, 13, Palette.TexteDoux);
                detail.style.marginTop = 2;
                textes.Add(detail);
            }
            rangee.Add(textes);
            commande.style.flexShrink = 0;
            rangee.Add(commande);
            contenu.Add(rangee);
        }

        // Touches du clavier, dessinees comme des capuchons.
        static VisualElement Touches(params string[] noms)
        {
            var ligne = Ui.Ligne();
            foreach (var nom in noms)
            {
                var touche = Ui.Texte(nom, 14, Palette.Texte, true);
                touche.style.backgroundColor = Ui.FondDiscret;
                touche.style.paddingLeft = touche.style.paddingRight = 11;
                touche.style.paddingTop = touche.style.paddingBottom = 5;
                touche.style.marginLeft = 6;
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
            ligne.style.width = 380;
            var curseur = new Slider(0f, 1f) { value = valeur };
            curseur.style.flexGrow = 1;
            curseur.style.marginLeft = curseur.style.marginRight = 0;
            var pourcentage = Ui.Texte(Mathf.RoundToInt(valeur * 100f) + " %", 15, Palette.TexteDoux, true);
            pourcentage.style.width = 64;
            pourcentage.style.unityTextAlign = TextAnchor.MiddleRight;
            curseur.RegisterValueChangedCallback(evt =>
            {
                changer(evt.newValue);
                pourcentage.text = Mathf.RoundToInt(evt.newValue * 100f) + " %";
            });
            // On n'ecrit sur le disque et on ne fait entendre un essai qu'au relachement du curseur.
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
