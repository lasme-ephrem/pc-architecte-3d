using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Ecran titre et menu de pause, poses par-dessus l'interface de l'atelier.
    // L'ecran titre montre la scene du jeu en fond, camera en orbite lente.
    public class InterfaceMenus : MonoBehaviour
    {
        const float DureeFondu = 0.3f;

        Atelier atelier;
        VisualElement ecranTitre, ecranPause, fondu;
        VisualElement boutonsTitre, listeSauvegardes, panneauSauvegardes;
        VisualElement blocEnregistrer;
        Label messagePause;
        TextField champNom;
        float opaciteFondu = 1f;

        static readonly Color Voile = Palette.Alpha(Palette.Ombre, 0.6f);

        void Start()
        {
            atelier = FindFirstObjectByType<Atelier>();
            var racine = GetComponent<UIDocument>().rootVisualElement;

            ecranTitre = PleinEcran(Voile);
            ConstruireTitre();
            racine.Add(ecranTitre);

            ecranPause = PleinEcran(Palette.Alpha(Palette.Ombre, 0.75f));
            ConstruirePause();
            racine.Add(ecranPause);

            // Voile sombre qui s'efface a chaque changement d'ecran.
            fondu = PleinEcran(Palette.Ombre);
            fondu.pickingMode = PickingMode.Ignore;
            racine.Add(fondu);

            atelier.EtatChange += SurChangementEtat;
            Rafraichir();
        }

        void Update()
        {
            // Temps reel : le fondu doit jouer meme en pause.
            opaciteFondu = Mathf.MoveTowards(opaciteFondu, 0f, Time.unscaledDeltaTime / DureeFondu);
            fondu.style.opacity = opaciteFondu;
            fondu.style.display = opaciteFondu > 0.001f ? DisplayStyle.Flex : DisplayStyle.None;

            var clavier = Keyboard.current;
            if (clavier != null && clavier.escapeKey.wasPressedThisFrame)
            {
                if (atelier.Etat == EtatJeu.Atelier) atelier.AllerA(EtatJeu.Pause);
                else if (atelier.Etat == EtatJeu.Pause) atelier.AllerA(EtatJeu.Atelier);
            }
        }

        void SurChangementEtat()
        {
            opaciteFondu = 1f;
            Rafraichir();
        }

        void Rafraichir()
        {
            ecranTitre.style.display = atelier.Etat == EtatJeu.Titre ? DisplayStyle.Flex : DisplayStyle.None;
            ecranPause.style.display = atelier.Etat == EtatJeu.Pause ? DisplayStyle.Flex : DisplayStyle.None;
            if (atelier.Etat == EtatJeu.Titre) RemplirTitre();
            if (atelier.Etat == EtatJeu.Pause) RemplirPause(null);
        }

        // ------------------------------------------------------------ ecran titre

        void ConstruireTitre()
        {
            ecranTitre.style.flexDirection = FlexDirection.Row;
            ecranTitre.style.alignItems = Align.Center;
            ecranTitre.style.justifyContent = Justify.SpaceBetween;
            ecranTitre.style.paddingLeft = 130;
            ecranTitre.style.paddingRight = 90;

            var gauche = new VisualElement();
            gauche.style.alignItems = Align.FlexStart;
            gauche.style.width = 540;
            ecranTitre.Add(gauche);

            var nom = InterfaceAtelier.Texte("PC Architecte", 80, Palette.Accent, true);
            nom.style.textShadow = new TextShadow { offset = new Vector2(0, 6), blurRadius = 18, color = Palette.Ombre };
            gauche.Add(nom);
            var accroche = InterfaceAtelier.Texte("Monte un ordinateur de 2026, pièce par pièce, et regarde ce qui se passe à l'intérieur.", 22, Palette.Alpha(Palette.Texte, 0.85f));
            accroche.style.whiteSpace = WhiteSpace.Normal;
            accroche.style.marginTop = 6;
            accroche.style.marginBottom = 34;
            gauche.Add(accroche);

            boutonsTitre = new VisualElement();
            boutonsTitre.style.alignItems = Align.FlexStart;
            gauche.Add(boutonsTitre);

            panneauSauvegardes = InterfaceAtelier.Panneau();
            panneauSauvegardes.style.width = 520;
            panneauSauvegardes.style.maxHeight = Length.Percent(78);
            panneauSauvegardes.Add(InterfaceAtelier.Texte("Mes configurations", 22, Palette.Texte, true));
            var defilement = new ScrollView(ScrollViewMode.Vertical);
            defilement.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            defilement.style.marginTop = 10;
            panneauSauvegardes.Add(defilement);
            listeSauvegardes = defilement.contentContainer;
            ecranTitre.Add(panneauSauvegardes);
        }

        void RemplirTitre()
        {
            boutonsTitre.Clear();
            if (Sauvegardes.MontageEnCours)
            {
                int nombre = Sauvegardes.EnCours.pieces.Count;
                var continuer = GrosBouton($"Continuer le montage ({nombre} pièce{(nombre > 1 ? "s" : "")} sur 8)", () =>
                {
                    Sauvegardes.Appliquer(Sauvegardes.EnCours, atelier.Config);
                    atelier.AllerA(EtatJeu.Atelier);
                }, true);
                boutonsTitre.Add(continuer);
            }
            boutonsTitre.Add(GrosBouton("Nouveau montage", () =>
            {
                atelier.Config.Vider();
                atelier.AllerA(EtatJeu.Atelier);
            }, !Sauvegardes.MontageEnCours));

            listeSauvegardes.Clear();
            panneauSauvegardes.style.display = Sauvegardes.Liste.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var s in Sauvegardes.Liste) listeSauvegardes.Add(CarteSauvegarde(s));
        }

        VisualElement CarteSauvegarde(ConfigurationSauvee s)
        {
            // On rejoue le diagnostic sur la configuration enregistree pour afficher sa note du moment.
            var essai = new Configuration();
            Sauvegardes.Appliquer(s, essai);
            var rapport = Diagnostic.Analyser(essai);

            var carte = new VisualElement();
            carte.style.backgroundColor = Palette.Alpha(Palette.Etabli, 0.95f);
            carte.style.paddingLeft = carte.style.paddingRight = 12;
            carte.style.paddingTop = carte.style.paddingBottom = 10;
            carte.style.marginBottom = 8;
            InterfaceAtelier.Arrondir(carte, 10);

            var enTete = InterfaceAtelier.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            var nom = InterfaceAtelier.Texte(s.nom, 18, Palette.Texte, true);
            nom.style.flexShrink = 1;
            nom.style.whiteSpace = WhiteSpace.Normal;
            enTete.Add(nom);
            enTete.Add(InterfaceAtelier.Texte($"{rapport.prixTotal} €", 18, Palette.Or, true));
            carte.Add(enTete);

            string objectif = essai.Objectif == Objectif.Gamer ? "Aptitude au jeu" : "Aptitude à l'IA";
            string etat = !rapport.complet ? $"montage incomplet ({essai.Nombre} sur 8)" : rapport.erreurs > 0 ? "pièces incompatibles" : $"{objectif} : {rapport.score} sur 100";
            carte.Add(InterfaceAtelier.Texte($"{etat}  ·  enregistrée le {s.date}", 14,
                rapport.complet && rapport.erreurs == 0 ? Palette.Valide : Palette.Attention));

            var gpu = essai.Obtenir(Emplacement.CarteGraphique);
            var cpu = essai.Obtenir(Emplacement.Processeur);
            if (cpu != null || gpu != null)
            {
                var resume = InterfaceAtelier.Texte((cpu != null ? cpu.nom : "sans processeur") + "  ·  " + (gpu != null ? gpu.nom : "sans carte graphique"), 14, Palette.TexteDoux);
                resume.style.whiteSpace = WhiteSpace.Normal;
                resume.style.marginTop = 2;
                carte.Add(resume);
            }

            var actions = InterfaceAtelier.Ligne();
            actions.style.marginTop = 8;
            var charger = InterfaceAtelier.Bouton("Ouvrir", () =>
            {
                Sauvegardes.Appliquer(s, atelier.Config);
                atelier.AllerA(EtatJeu.Atelier);
            });
            InterfaceAtelier.Activer(charger, true);
            actions.Add(charger);
            var supprimer = InterfaceAtelier.Bouton("Supprimer", () =>
            {
                Sauvegardes.Supprimer(s);
                RemplirTitre();
            });
            supprimer.style.marginLeft = 8;
            actions.Add(supprimer);
            carte.Add(actions);
            return carte;
        }

        // ------------------------------------------------------------ pause

        void ConstruirePause()
        {
            ecranPause.style.alignItems = Align.Center;
            ecranPause.style.justifyContent = Justify.Center;

            var panneau = InterfaceAtelier.Panneau();
            panneau.style.width = 560;
            panneau.style.paddingLeft = panneau.style.paddingRight = 28;
            panneau.style.paddingTop = panneau.style.paddingBottom = 24;
            ecranPause.Add(panneau);

            panneau.Add(InterfaceAtelier.Texte("Menu", 34, Palette.Texte, true));
            var reprendre = GrosBouton("Reprendre", () => atelier.AllerA(EtatJeu.Atelier), true);
            reprendre.style.marginTop = 14;
            panneau.Add(reprendre);

            // Enregistrer la configuration
            panneau.Add(Intertitre("Enregistrer cette configuration"));
            blocEnregistrer = InterfaceAtelier.Ligne();
            champNom = new TextField();
            champNom.maxLength = 40;
            champNom.style.flexGrow = 1;
            champNom.style.flexBasis = 300;   // sans base explicite, le theme par defaut l'ecrase a zero
            champNom.style.marginLeft = champNom.style.marginTop = champNom.style.marginBottom = 0;
            champNom.style.marginRight = 8;
            champNom.style.fontSize = 16;
            var saisie = champNom.Q(className: "unity-base-text-field__input");
            if (saisie != null)
            {
                saisie.style.backgroundColor = Palette.Etabli;
                saisie.style.color = Palette.Texte;
                saisie.style.borderLeftColor = saisie.style.borderRightColor = saisie.style.borderTopColor = saisie.style.borderBottomColor = Palette.Panneau;
                saisie.style.paddingLeft = saisie.style.paddingRight = 10;
                saisie.style.paddingTop = saisie.style.paddingBottom = 7;
                InterfaceAtelier.Arrondir(saisie, 8);
            }
            blocEnregistrer.Add(champNom);
            var enregistrer = InterfaceAtelier.Bouton("Enregistrer", () =>
            {
                string nom = string.IsNullOrWhiteSpace(champNom.value) ? Sauvegardes.NomPropose(atelier.Config) : champNom.value.Trim();
                Sauvegardes.Enregistrer(nom, atelier.Config);
                RemplirPause($"« {nom} » est enregistrée. Tu la retrouveras sur l'écran titre.");
            });
            InterfaceAtelier.Activer(enregistrer, true);
            blocEnregistrer.Add(enregistrer);
            panneau.Add(blocEnregistrer);
            messagePause = InterfaceAtelier.Texte("", 15, Palette.Valide);
            messagePause.style.whiteSpace = WhiteSpace.Normal;
            messagePause.style.marginTop = 6;
            panneau.Add(messagePause);

            // Volume
            panneau.Add(Intertitre("Volume des sons"));
            var volume = new Slider(0f, 1f) { value = Sauvegardes.Volume };
            volume.style.marginLeft = volume.style.marginRight = 0;
            volume.RegisterValueChangedCallback(evt =>
            {
                AudioListener.volume = evt.newValue;
                Sauvegardes.Volume = evt.newValue;
            });
            panneau.Add(volume);

            var titre = InterfaceAtelier.Bouton("Retour à l'écran titre", () => atelier.AllerA(EtatJeu.Titre));
            titre.style.marginTop = 22;
            titre.style.alignSelf = Align.FlexStart;
            panneau.Add(titre);
            var rappel = InterfaceAtelier.Texte("Ton montage en cours est gardé automatiquement.", 14, Palette.TexteDoux);
            rappel.style.marginTop = 6;
            panneau.Add(rappel);
        }

        void RemplirPause(string confirmation)
        {
            bool vide = atelier.Config.Nombre == 0;
            blocEnregistrer.SetEnabled(!vide);
            champNom.SetValueWithoutNotify(vide ? "" : Sauvegardes.NomPropose(atelier.Config));
            messagePause.text = vide ? "Rien à enregistrer : aucune pièce n'est montée." : confirmation ?? "";
            messagePause.style.color = vide ? Palette.TexteDoux : Palette.Valide;
        }

        // ------------------------------------------------------------ briques

        static VisualElement PleinEcran(Color fond)
        {
            var e = new VisualElement();
            e.style.position = Position.Absolute;
            e.style.left = e.style.top = e.style.right = e.style.bottom = 0;
            e.style.backgroundColor = fond;
            return e;
        }

        static Label Intertitre(string contenu)
        {
            var l = InterfaceAtelier.Texte(contenu, 16, Palette.TexteDoux, true);
            l.style.marginTop = 22;
            l.style.marginBottom = 8;
            return l;
        }

        static Button GrosBouton(string libelle, System.Action action, bool plein)
        {
            var b = InterfaceAtelier.Bouton(libelle, action);
            InterfaceAtelier.Activer(b, plein);
            b.style.fontSize = 20;
            b.style.paddingLeft = b.style.paddingRight = 26;
            b.style.paddingTop = b.style.paddingBottom = 13;
            b.style.marginBottom = 12;
            b.style.alignSelf = Align.FlexStart;
            return b;
        }
    }
}
