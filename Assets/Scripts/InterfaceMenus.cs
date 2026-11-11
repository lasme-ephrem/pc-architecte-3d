using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Ecrans poses par-dessus l'interface de l'atelier : titre, pause, liste des defis, defi reussi.
    // L'ecran titre montre la scene du jeu en fond, camera en orbite lente.
    public class InterfaceMenus : MonoBehaviour
    {
        const float DureeFondu = 0.3f;

        static InterfaceMenus instance;

        Atelier atelier;
        VisualElement racine, ecranTitre, ecranPause, ecranDefis, ecranFin, fondu, fiche;
        string messageCode;
        float opaciteFondu = 1f;
        string messagePause;

        static readonly Color Voile = Palette.Alpha(Palette.Ombre, 0.6f);
        static readonly Color VoileFort = Palette.Alpha(Palette.Ombre, 0.87f);

        void Start()
        {
            instance = this;
            atelier = FindFirstObjectByType<Atelier>();
            racine = GetComponent<UIDocument>().rootVisualElement;
            // Tout bouton de l'interface fait entendre le meme clic feutre, a la souris comme au clavier.
            var sons = FindFirstObjectByType<Sons>();
            System.Action<IEventHandler> clic = cible =>
            {
                for (var e = cible as VisualElement; e != null; e = e.parent)
                    if (e is Button)
                    {
                        if (sons != null) sons.Clic();
                        break;
                    }
            };
            racine.RegisterCallback<ClickEvent>(evt => clic(evt.target), TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationSubmitEvent>(evt => clic(evt.target), TrickleDown.TrickleDown);
            Construire();
            atelier.EtatChange += SurChangementEtat;
            atelier.PhotoChange += Rafraichir;
        }

        // Reconstruit les ecrans (changement de langue).
        public static void ToutReconstruire()
        {
            if (instance != null) instance.Construire();
        }

        void Construire()
        {
            foreach (var e in new[] { ecranTitre, ecranPause, ecranDefis, ecranFin, fondu })
                if (e != null) e.RemoveFromHierarchy();
            ecranTitre = PleinEcran(Voile);
            ecranPause = PleinEcran(VoileFort);
            ecranDefis = PleinEcran(VoileFort);
            ecranFin = PleinEcran(VoileFort);
            // Voile sombre qui s'efface a chaque changement d'ecran.
            fondu = PleinEcran(Palette.Ombre);
            fondu.pickingMode = PickingMode.Ignore;
            foreach (var e in new[] { ecranTitre, ecranPause, ecranDefis, ecranFin, fondu }) racine.Add(e);
            Rafraichir();
        }

        void Update()
        {
            // Temps reel : le fondu doit jouer meme en pause.
            opaciteFondu = Mathf.MoveTowards(opaciteFondu, 0f, Time.unscaledDeltaTime / DureeFondu);
            fondu.style.opacity = opaciteFondu;
            fondu.style.display = opaciteFondu > 0.001f ? DisplayStyle.Flex : DisplayStyle.None;

            var clavier = Keyboard.current;
            var manette = Gamepad.current;
            bool retour = (clavier != null && clavier.escapeKey.wasPressedThisFrame) || (manette != null && manette.startButton.wasPressedThisFrame);
            if (retour && atelier.Photo.Actif) { atelier.Photo.Quitter(); retour = false; }
            else if (retour && atelier.Eclatee.Actif && atelier.Etat == EtatJeu.Atelier) { atelier.Eclatee.Quitter(); retour = false; }
            // B de la manette : revenir en arriere dans les menus.
            if (manette != null && manette.buttonEast.wasPressedThisFrame && (atelier.Etat == EtatJeu.Pause || atelier.Etat == EtatJeu.Defis)) retour = true;
            if (retour)
            {
                if (atelier.Etat == EtatJeu.Atelier) atelier.AllerA(EtatJeu.Pause);
                else if (atelier.Etat == EtatJeu.Pause) atelier.AllerA(EtatJeu.Atelier);
                else if (atelier.Etat == EtatJeu.Defis) atelier.AllerA(EtatJeu.Titre);
            }
        }

        void SurChangementEtat()
        {
            opaciteFondu = 1f;
            messagePause = null;
            messageCode = null;
            VueExport.Oublier();
            Rafraichir();
        }

        void Rafraichir()
        {
            // Pendant la photo, seule la fiche est a l'ecran.
            if (fiche != null) fiche.RemoveFromHierarchy();
            fiche = null;
            if (atelier.FichePhoto != null)
            {
                foreach (var e in new[] { ecranTitre, ecranPause, ecranDefis, ecranFin }) e.style.display = DisplayStyle.None;
                fiche = VueExport.Fiche(atelier.FichePhoto, atelier.Config);
                racine.Add(fiche);
                return;
            }
            Montrer(ecranTitre, EtatJeu.Titre);
            Montrer(ecranPause, EtatJeu.Pause);
            Montrer(ecranDefis, EtatJeu.Defis);
            Montrer(ecranFin, EtatJeu.Fin);
            switch (atelier.Etat)
            {
                case EtatJeu.Titre: RemplirTitre(); FocaliserPourManette(ecranTitre); break;
                case EtatJeu.Pause: RemplirPause(); FocaliserPourManette(ecranPause); break;
                case EtatJeu.Defis: RemplirDefis(); FocaliserPourManette(ecranDefis); break;
                case EtatJeu.Fin: RemplirFin(); FocaliserPourManette(ecranFin); break;
            }
        }

        void Montrer(VisualElement ecran, EtatJeu etat) => ecran.style.display = atelier.Etat == etat ? DisplayStyle.Flex : DisplayStyle.None;

        // ------------------------------------------------------------ ecran titre

        void RemplirTitre()
        {
            ecranTitre.Clear();
            // L'atelier reste bien visible : seul le volet de gauche est assombri.
            ecranTitre.style.backgroundColor = Palette.Alpha(Palette.Ombre, 0.18f);
            ecranTitre.style.flexDirection = FlexDirection.Row;
            ecranTitre.style.alignItems = Align.Stretch;
            ecranTitre.style.justifyContent = Justify.SpaceBetween;
            ecranTitre.style.paddingLeft = 0;
            ecranTitre.style.paddingRight = 70;

            // Volet de verre sombre sur toute la hauteur
            var volet = new VisualElement();
            volet.style.width = 610;
            volet.style.backgroundColor = Palette.Alpha(Color.Lerp(Palette.Ombre, Color.black, 0.45f), 0.95f);
            volet.style.borderRightWidth = 1;
            volet.style.borderRightColor = Ui.Trait;
            volet.style.paddingLeft = 62;
            volet.style.paddingRight = 46;
            volet.style.paddingTop = 64;
            volet.style.paddingBottom = 30;
            ecranTitre.Add(volet);

            var marque = Ui.Ligne();
            var logo = new Image { image = Resources.Load<Texture2D>("Icone"), scaleMode = ScaleMode.ScaleToFit };
            logo.style.width = logo.style.height = 78;
            logo.style.marginRight = 18;
            logo.style.flexShrink = 0;
            marque.Add(logo);
            marque.Add(Ui.Texte("PC Architecte", 54, Palette.Texte, true));
            volet.Add(marque);
            var accroche = Ui.Paragraphe(Tr.T("Monte un ordinateur de 2026, pièce par pièce, et regarde ce qui se passe à l'intérieur."), 18, Palette.TexteDoux);
            accroche.style.marginTop = 16;
            accroche.style.marginBottom = 18;
            volet.Add(accroche);
            volet.Add(BlocProfil());

            bool enCours = Sauvegardes.MontageEnCours;
            bool premiereFois = !enCours && !Sauvegardes.Reglages.tutorielVu;
            if (enCours)
            {
                int nombre = Sauvegardes.EnCours.pieces.Count;
                volet.Add(EntreeMenu(Tr.T("Continuer le montage ({0} pièces)", nombre), Tr.T("Reprendre là où tu t'es arrêté."), () =>
                {
                    Sauvegardes.Appliquer(Sauvegardes.EnCours, atelier.Config);
                    atelier.AllerA(EtatJeu.Atelier);
                }, true));
            }
            volet.Add(EntreeMenu(Tr.T("Nouveau montage"), Tr.T("Table vide, toutes les pièces du catalogue."), () =>
            {
                atelier.Config.Vider();
                atelier.AllerA(EtatJeu.Atelier);
            }, !enCours && !premiereFois));
            volet.Add(EntreeMenu(Tr.T("Premier montage guidé"), Tr.T("15 étapes pour monter ton premier PC."), () => atelier.CommencerTutoriel(), premiereFois));
            volet.Add(EntreeMenu(Tr.T("Défis ({0} étoiles sur {1})", Sauvegardes.TotalEtoiles, Defis.Liste.Count * 3),
                Tr.T("12 situations à résoudre, de 1 à 3 étoiles."), () => atelier.AllerA(EtatJeu.Defis), false));
            volet.Add(EntreeMenu(Tr.T("Quitter"), Tr.T("Fermer le jeu."), Application.Quit, false));

            var ressort = new VisualElement();
            ressort.style.flexGrow = 1;
            volet.Add(ressort);

            // Ouvrir un montage recu sous forme de code de partage
            volet.Add(Intertitre(Tr.T("Ouvrir un montage partagé")));
            var ligneCode = Ui.Ligne();
            var champ = ChampTexte("");
            champ.textEdition.placeholder = Tr.T("Code de partage (PCA1-...)");
            ligneCode.Add(champ);
            ligneCode.Add(Ui.Bouton(Tr.T("Ouvrir un code"), () =>
            {
                string erreur = Export.Appliquer(champ.value, atelier.Config);
                if (erreur == null) atelier.AllerA(EtatJeu.Atelier);
                else
                {
                    messageCode = erreur;
                    RemplirTitre();
                }
            }));
            volet.Add(ligneCode);
            if (!string.IsNullOrEmpty(messageCode))
            {
                var m = Ui.Paragraphe(messageCode, 15, Palette.Attention, true);
                m.style.marginTop = 6;
                volet.Add(m);
            }
            var version = Ui.Texte("Version " + Application.version, 13, Palette.Alpha(Palette.TexteDoux, 0.7f));
            version.style.marginTop = 18;
            volet.Add(version);

            if (Sauvegardes.Liste.Count > 0)
            {
                var cadre = new VisualElement();
                cadre.style.justifyContent = Justify.Center;
                var panneau = Ui.Panneau();
                panneau.style.width = 520;
                panneau.style.maxHeight = Length.Percent(78);
                panneau.Add(Ui.Texte(Tr.T("Mes configurations"), 22, Palette.Texte, true));
                var defilement = Ui.Defilement();
                defilement.style.marginTop = 10;
                panneau.Add(defilement);
                foreach (var s in Sauvegardes.Liste) defilement.contentContainer.Add(CarteSauvegarde(s));
                cadre.Add(panneau);
                ecranTitre.Add(cadre);
            }
        }

        // ------------------------------------------------------------ profils

        static bool profilsOuverts;
        static string messageProfil;
        static string profilASupprimer;

        VisualElement BlocProfil()
        {
            var bloc = new VisualElement();
            bloc.style.marginBottom = 18;
            var ligne = Ui.Ligne();
            ligne.Add(Ui.Texte(Tr.T("Profil :"), 15, Palette.TexteDoux));
            var nom = Ui.Texte(NomProfil(Sauvegardes.Profil), 16, Palette.Texte, true);
            Ui.Marges(nom, 0, 12, 0, 6);
            ligne.Add(nom);
            ligne.Add(Ui.PetitBouton(profilsOuverts ? Tr.T("Fermer") : Tr.T("Changer de profil"), () => { profilsOuverts = !profilsOuverts; messageProfil = null; profilASupprimer = null; RemplirTitre(); }, profilsOuverts));
            bloc.Add(ligne);
            var st = Sauvegardes.Stats;
            var chiffres = Ui.Paragraphe(Tr.T("{0} étoiles  ·  {1} succès  ·  {2} montages enregistrés  ·  {3} pannes trouvées", Sauvegardes.TotalEtoiles, Sauvegardes.NombreSucces, Sauvegardes.NombreConfigurations, st.pannesTrouvees), 13, Palette.TexteDoux);
            chiffres.style.marginTop = 4;
            bloc.Add(chiffres);
            if (!profilsOuverts) return bloc;

            var panneau = Ui.Carte(Palette.Accent);
            panneau.style.marginTop = 8;
            foreach (var p in Sauvegardes.Profils)
            {
                string profil = p;
                bool courant = profil == Sauvegardes.Profil;
                var l = Ui.Ligne();
                l.style.marginBottom = 4;
                var b = Ui.PetitBouton(NomProfil(profil), () => { atelier.ChangerProfil(profil); profilsOuverts = false; }, courant);
                b.SetEnabled(!courant);
                l.Add(b);
                if (!courant)
                {
                    bool confirmer = profilASupprimer == profil;
                    var suppr = Ui.PetitBouton(confirmer ? Tr.T("Confirmer la suppression") : Tr.T("Supprimer"), () =>
                    {
                        if (profilASupprimer == profil) { Sauvegardes.SupprimerProfil(profil); profilASupprimer = null; }
                        else profilASupprimer = profil;
                        RemplirTitre();
                    });
                    if (confirmer) suppr.style.backgroundColor = Palette.Erreur;
                    suppr.style.marginLeft = 8;
                    l.Add(suppr);
                }
                panneau.Add(l);
            }
            var creation = Ui.Ligne();
            creation.style.marginTop = 6;
            var champ = ChampTexte("");
            champ.textEdition.placeholder = Tr.T("Nom du nouveau profil");
            creation.Add(champ);
            creation.Add(Ui.PetitBouton(Tr.T("Créer"), () =>
            {
                messageProfil = atelier.CreerProfil(champ.value);
                if (messageProfil == null) profilsOuverts = false;
                RemplirTitre();
            }, true));
            panneau.Add(creation);
            if (messageProfil != null) panneau.Add(Ui.Paragraphe(messageProfil, 13, Palette.Attention, true));
            if (profilASupprimer != null) panneau.Add(Ui.Paragraphe(Tr.T("Supprimer « {0} » efface ses montages, ses étoiles et ses réglages, sans retour possible.", profilASupprimer), 13, Palette.Attention));
            bloc.Add(panneau);
            return bloc;
        }

        // Le profil d'origine porte un nom du jeu, traduit ; les autres, le nom choisi par le joueur.
        static string NomProfil(string p) => p == "Joueur" ? Tr.T("Joueur") : p;

        // A la manette, le premier bouton d'un menu recoit le curseur pour que la croix puisse naviguer.
        void FocaliserPourManette(VisualElement ecran)
        {
            if (Gamepad.current == null) return;
            ecran.schedule.Execute(() =>
            {
                var premier = ecran.Q<Button>(className: "entree-menu") ?? ecran.Q<Button>();
                premier?.Focus();
            });
        }

        // Entree du menu principal : un titre, une ligne d'explication, un lisere bleu au survol.
        static Button EntreeMenu(string titre, string detail, System.Action action, bool principal)
        {
            var b = new Button(action);
            Ui.Nettoyer(b);
            b.AddToClassList("entree-menu");
            b.focusable = true;
            b.style.flexDirection = FlexDirection.Column;
            b.style.alignItems = Align.FlexStart;
            b.style.paddingLeft = b.style.paddingRight = 18;
            b.style.paddingTop = b.style.paddingBottom = 11;
            b.style.marginBottom = 8;
            Ui.Arrondir(b, 12);
            Ui.Douceur(b);
            Color repos = principal ? Palette.Alpha(Palette.Accent, 0.16f) : Color.clear;
            b.style.backgroundColor = repos;
            var trait = Lisere(b, principal);
            System.Action<bool> survol = dessus =>
            {
                b.style.backgroundColor = dessus ? (principal ? Palette.Alpha(Palette.Accent, 0.28f) : Ui.FondSurvol) : repos;
                trait.style.opacity = dessus || principal ? 1f : 0f;
            };
            b.RegisterCallback<MouseEnterEvent>(_ => survol(true));
            b.RegisterCallback<MouseLeaveEvent>(_ => survol(false));
            b.RegisterCallback<FocusInEvent>(_ => survol(true));
            b.RegisterCallback<FocusOutEvent>(_ => survol(false));
            var nom = Ui.Texte(titre, 22, principal ? Palette.Accent : Palette.Texte, true);
            nom.pickingMode = PickingMode.Ignore;
            b.Add(nom);
            var sous = Ui.Paragraphe(detail, 14, Palette.TexteDoux);
            sous.pickingMode = PickingMode.Ignore;
            sous.style.marginTop = 1;
            b.Add(sous);
            return b;
        }

        VisualElement CarteSauvegarde(ConfigurationSauvee s)
        {
            // On rejoue le diagnostic sur la configuration enregistree pour afficher sa note du moment.
            var essai = new Configuration();
            Sauvegardes.Appliquer(s, essai);
            var rapport = Diagnostic.Analyser(essai);

            var carte = Ui.Carte(Color.clear);
            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Paragraphe(s.nom, 18, Palette.Texte, true));
            enTete.Add(Ui.Texte(Tr.Prix(rapport.prixTotal), 18, Palette.Or, true));
            carte.Add(enTete);

            string objectif = essai.Objectif == Objectif.Gamer ? Tr.T("Aptitude au jeu") : Tr.T("Aptitude à l'IA");
            string etat = !rapport.complet ? Tr.T("montage incomplet ({0} pièces)", essai.Nombre)
                : rapport.erreurs > 0 ? Tr.T("ne démarre pas") : Tr.T("{0} : {1} sur 100", objectif, rapport.score);
            carte.Add(Ui.Paragraphe(etat + "  ·  " + Tr.T("enregistrée le {0}", s.date), 14, rapport.Pret ? Palette.Valide : Palette.Attention));

            var gpu = essai.Obtenir(Emplacement.CarteGraphique);
            var cpu = essai.Obtenir(Emplacement.Processeur);
            if (cpu != null || gpu != null)
            {
                var resume = Ui.Paragraphe((cpu != null ? cpu.nom : Tr.T("sans processeur")) + "  ·  " + (gpu != null ? gpu.nom : Tr.T("sans carte graphique")), 14, Palette.TexteDoux);
                resume.style.marginTop = 2;
                carte.Add(resume);
            }

            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            actions.Add(Ui.Bouton(Tr.T("Ouvrir"), () =>
            {
                Sauvegardes.Appliquer(s, atelier.Config);
                atelier.AllerA(EtatJeu.Atelier);
            }, true));
            var supprimer = Ui.Bouton(Tr.T("Supprimer"), () =>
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

        static int ongletPause;

        void RemplirPause()
        {
            ecranPause.Clear();
            ecranPause.style.alignItems = Align.Center;
            ecranPause.style.justifyContent = Justify.Center;

            var panneau = Ui.Panneau();
            panneau.style.width = 1040;
            panneau.style.height = Length.Percent(72);
            panneau.style.flexDirection = FlexDirection.Row;
            panneau.style.paddingLeft = panneau.style.paddingRight = panneau.style.paddingTop = panneau.style.paddingBottom = 0;
            panneau.style.overflow = Overflow.Hidden;
            ecranPause.Add(panneau);

            // Colonne de navigation : les onglets en haut, les sorties en bas
            var nav = new VisualElement();
            nav.style.width = 260;
            nav.style.flexShrink = 0;
            nav.style.backgroundColor = new Color(1f, 1f, 1f, 0.035f);
            nav.style.borderRightWidth = 1;
            nav.style.borderRightColor = Ui.Trait;
            nav.style.paddingLeft = nav.style.paddingRight = 20;
            nav.style.paddingTop = 26;
            nav.style.paddingBottom = 22;
            panneau.Add(nav);
            var titre = Ui.Texte(Tr.T("Menu"), 32, Palette.Texte, true);
            titre.style.marginBottom = 18;
            titre.style.marginLeft = 10;
            nav.Add(titre);
            string[] noms = { Tr.T("Partie"), Tr.T("Son"), Tr.T("Image"), Tr.T("Confort"), Tr.T("Commandes") };
            for (int i = 0; i < noms.Length; i++)
            {
                int index = i;
                nav.Add(OngletMenu(noms[i], i == ongletPause, () =>
                {
                    ongletPause = index;
                    RemplirPause();
                }));
            }
            var ressort = new VisualElement();
            ressort.style.flexGrow = 1;
            nav.Add(ressort);
            nav.Add(Ui.Bouton(Tr.T("Reprendre"), () => atelier.AllerA(EtatJeu.Atelier), true));
            if (atelier.DefiCourant != null)
            {
                var abandon = Ui.Bouton(Tr.T("Abandonner le défi"), () => atelier.AllerA(EtatJeu.Defis));
                abandon.style.marginTop = 8;
                nav.Add(abandon);
            }
            var sortie = Ui.Bouton(Tr.T("Retour à l'écran titre"), () => atelier.AllerA(EtatJeu.Titre));
            sortie.style.marginTop = 8;
            nav.Add(sortie);

            // Contenu de l'onglet choisi
            var zone = new VisualElement();
            zone.style.flexGrow = 1;
            zone.style.flexBasis = 0;
            zone.style.paddingLeft = zone.style.paddingRight = 30;
            zone.style.paddingTop = 28;
            zone.style.paddingBottom = 22;
            panneau.Add(zone);
            zone.Add(Ui.Texte(noms[ongletPause], 28, Palette.Texte, true));
            var defilement = Ui.Defilement();
            defilement.style.marginTop = 14;
            defilement.style.flexGrow = 1;
            zone.Add(defilement);
            var contenu = defilement.contentContainer;

            if (ongletPause != 0)
            {
                VueReglages.Ajouter(contenu, atelier, () => RemplirPause(), ongletPause);
                return;
            }

            // Onglet Partie : enregistrer et exporter (pas pendant un defi : le montage est celui du defi)
            if (atelier.DefiCourant != null)
            {
                contenu.Add(Ui.Paragraphe(Tr.T("Tu es en plein défi : {0}.", atelier.DefiCourant.titre), 17, Palette.Texte, true));
                return;
            }
            var debut = Intertitre(Tr.T("Enregistrer cette configuration"));
            debut.style.marginTop = 0;
            contenu.Add(debut);
            bool vide = atelier.Config.Nombre == 0;
            var bloc = Ui.Ligne();
            var champ = ChampTexte(vide ? "" : Sauvegardes.NomPropose(atelier.Config));
            bloc.Add(champ);
            bloc.Add(Ui.Bouton(Tr.T("Enregistrer"), () =>
            {
                string nom = string.IsNullOrWhiteSpace(champ.value) ? Sauvegardes.NomPropose(atelier.Config) : champ.value.Trim();
                Sauvegardes.Enregistrer(nom, atelier.Config);
                messagePause = Tr.T("« {0} » est enregistrée. Tu la retrouveras sur l'écran titre.", nom);
                RemplirPause();
            }, true));
            bloc.SetEnabled(!vide);
            contenu.Add(bloc);
            string message = vide ? Tr.T("Rien à enregistrer : aucune pièce n'est montée.") : messagePause;
            if (!string.IsNullOrEmpty(message))
            {
                var m = Ui.Paragraphe(message, 15, vide ? Palette.TexteDoux : Palette.Valide);
                m.style.marginTop = 6;
                contenu.Add(m);
            }
            VueExport.Ajouter(contenu, atelier, () => RemplirPause());
            var rappel = Ui.Texte(Tr.T("Ton montage en cours est gardé automatiquement."), 14, Palette.TexteDoux);
            rappel.style.marginTop = 16;
            contenu.Add(rappel);
        }

        // Petit trait bleu colle au bord gauche d'une entree de menu.
        static VisualElement Lisere(VisualElement parent, bool visible)
        {
            var trait = new VisualElement();
            trait.pickingMode = PickingMode.Ignore;
            trait.style.position = Position.Absolute;
            trait.style.left = 0;
            trait.style.top = trait.style.bottom = 9;
            trait.style.width = 3;
            trait.style.backgroundColor = Palette.Accent;
            trait.style.opacity = visible ? 1f : 0f;
            Ui.Arrondir(trait, 2);
            parent.Add(trait);
            return trait;
        }

        // Onglet de la colonne de navigation : plein et lisere de bleu quand il est choisi.
        static Button OngletMenu(string nom, bool choisi, System.Action action)
        {
            // Le nom est un texte pose dans le bouton : un bouton qui porte lui-meme son texte ne peut pas contenir le lisere.
            var b = new Button(action);
            Ui.Nettoyer(b);
            b.focusable = true;
            b.style.alignItems = Align.FlexStart;
            var texte = Ui.Texte(nom, 17, choisi ? Palette.Accent : Palette.Texte, true);
            texte.pickingMode = PickingMode.Ignore;
            b.Add(texte);
            b.style.paddingLeft = 14;
            b.style.paddingTop = b.style.paddingBottom = 10;
            b.style.marginBottom = 4;
            Ui.Arrondir(b, 10);
            Ui.Douceur(b);
            Color repos = choisi ? Ui.FondDiscret : Color.clear;
            b.style.backgroundColor = repos;
            Lisere(b, choisi);
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
            b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = repos);
            b.RegisterCallback<FocusInEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
            b.RegisterCallback<FocusOutEvent>(_ => b.style.backgroundColor = repos);
            return b;
        }

        // ------------------------------------------------------------ defis

        void RemplirDefis()
        {
            ecranDefis.Clear();
            ecranDefis.style.paddingLeft = ecranDefis.style.paddingRight = 60;
            ecranDefis.style.paddingTop = ecranDefis.style.paddingBottom = 40;

            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.style.marginBottom = 16;
            var titres = new VisualElement();
            titres.Add(Ui.Texte(Tr.T("Défis"), 40, Palette.Texte, true));
            titres.Add(Ui.Texte(Tr.T("{0} étoiles sur {1}. Réussir un défi ouvre le suivant.", Sauvegardes.TotalEtoiles, Defis.Liste.Count * 3), 17, Palette.TexteDoux));
            var progres = Ui.Ligne();
            progres.style.width = 460;
            progres.style.marginTop = 10;
            var plein = Ui.Jauge(progres, 8);
            plein.style.width = Length.Percent(100f * Sauvegardes.TotalEtoiles / Mathf.Max(1, Defis.Liste.Count * 3));
            plein.style.backgroundColor = Palette.Or;
            titres.Add(progres);
            enTete.Add(titres);
            enTete.Add(Ui.Bouton(Tr.T("Retour"), () => atelier.AllerA(EtatJeu.Titre)));
            ecranDefis.Add(enTete);

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.flexGrow = 1;
            corps.style.flexShrink = 1;
            ecranDefis.Add(corps);

            // Les douze defis, sur deux colonnes
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.flexBasis = 0;
            defilement.style.marginRight = 24;
            corps.Add(defilement);
            var grille = new VisualElement();
            grille.style.flexDirection = FlexDirection.Row;
            grille.style.flexWrap = Wrap.Wrap;
            defilement.contentContainer.Add(grille);
            for (int i = 0; i < Defis.Liste.Count; i++) grille.Add(CarteDefi(i));

            // Succes et quiz
            var cote = Ui.Panneau();
            cote.style.width = 430;
            cote.Add(Ui.Texte(Tr.T("Succès ({0} sur {1})", Sauvegardes.NombreSucces, Succes.Liste.Count), 22, Palette.Texte, true));
            var liste = Ui.Defilement();
            liste.style.marginTop = 8;
            cote.Add(liste);
            foreach (var s in Succes.Liste)
            {
                bool obtenu = Sauvegardes.SuccesObtenu(s.id);
                var ligne = Ui.Ligne();
                ligne.style.alignItems = Align.FlexStart;
                ligne.style.marginBottom = 8;
                var etoile = Ui.Etoile(obtenu, 22);
                etoile.style.marginRight = 10;
                etoile.style.flexShrink = 0;
                ligne.Add(etoile);
                var textes = Ui.Colonne();
                textes.Add(Ui.Paragraphe(s.titre + (obtenu ? "" : Tr.T(" (à obtenir)")), 16, obtenu ? Palette.Texte : Palette.TexteDoux, true));
                textes.Add(Ui.Paragraphe(s.description, 13, Palette.TexteDoux));
                ligne.Add(textes);
                liste.contentContainer.Add(ligne);
            }
            corps.Add(cote);
        }

        VisualElement CarteDefi(int index)
        {
            var defi = Defis.Liste[index];
            bool ouvert = Defis.Ouvert(index);
            int etoiles = Sauvegardes.Etoiles(defi.id);

            var carte = Ui.Carte(etoiles > 0 ? Palette.Or : ouvert ? Palette.Accent : Color.clear);
            carte.style.width = Length.Percent(48);
            carte.style.marginRight = Length.Percent(2);
            carte.style.marginBottom = 12;
            carte.style.backgroundColor = Ui.Fond;
            carte.style.opacity = ouvert ? 1f : 0.6f;

            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Paragraphe($"{index + 1}. {defi.titre}", 19, Palette.Texte, true));
            enTete.Add(VueDefi.Etoiles(etoiles, 20));
            carte.Add(enTete);
            var consigne = Ui.Paragraphe(defi.consigne, 14, Palette.TexteDoux);
            consigne.style.marginTop = 4;
            carte.Add(consigne);
            string cadre = (defi.objectif == Objectif.Gamer ? Tr.T("PC gamer") : Tr.T("PC pour l'IA"))
                + (defi.budget > 0 ? "  ·  " + Tr.T("budget {0}", Tr.Prix(defi.budget)) : "")
                + (defi.depart != null && defi.depart.Length > 1 ? "  ·  " + Tr.T("montage fourni") : "");
            var infos = Ui.Texte(cadre, 13, Palette.Accent);
            infos.style.marginTop = 4;
            carte.Add(infos);

            var bas = Ui.Ligne();
            bas.style.marginTop = 8;
            if (ouvert) bas.Add(Ui.Bouton(etoiles > 0 ? Tr.T("Rejouer") : Tr.T("Relever le défi"), () => atelier.CommencerDefi(defi), etoiles == 0));
            else bas.Add(Ui.Texte(Tr.T("Fermé : réussis d'abord le défi {0}.", index), 14, Palette.Attention, true));
            carte.Add(bas);
            return carte;
        }

        // ------------------------------------------------------------ defi reussi

        void RemplirFin()
        {
            ecranFin.Clear();
            ecranFin.style.alignItems = Align.Center;
            ecranFin.style.justifyContent = Justify.Center;
            var defi = atelier.DefiCourant;
            if (defi == null) return;
            var criteres = defi.criteres(atelier.BilanDefi());
            int etoiles = Defis.Etoiles(criteres);
            int index = Defis.Liste.IndexOf(defi);

            var panneau = Ui.Panneau();
            panneau.style.width = 720;
            panneau.style.paddingLeft = panneau.style.paddingRight = 32;
            panneau.style.paddingTop = panneau.style.paddingBottom = 28;
            panneau.style.alignItems = Align.Center;
            ecranFin.Add(panneau);

            panneau.Add(Ui.Texte(Tr.T("Défi réussi"), 44, Palette.Or, true));
            var nom = Ui.Texte(defi.titre, 22, Palette.Texte, true);
            nom.style.marginTop = 2;
            nom.style.marginBottom = 14;
            panneau.Add(nom);
            panneau.Add(VueDefi.Etoiles(etoiles, 64));

            var rapport = Diagnostic.Analyser(atelier.Config);
            var chiffres = Ui.Texte(Tr.T("Prix : {0}  ·  Aptitude : {1} sur 100", Tr.Prix(rapport.prixTotal), rapport.score), 18, Palette.TexteDoux);
            chiffres.style.marginTop = 14;
            panneau.Add(chiffres);

            var liste = VueDefi.ListeCriteres(criteres, 16);
            liste.style.marginTop = 14;
            liste.style.alignSelf = Align.Stretch;
            panneau.Add(liste);
            if (etoiles < 3)
            {
                var encore = Ui.Paragraphe(Tr.T("Il reste des étoiles à gagner : tu peux continuer à améliorer ce PC."), 15, Palette.TexteDoux);
                encore.style.marginTop = 10;
                panneau.Add(encore);
            }

            var boutons = Ui.Ligne();
            boutons.style.marginTop = 22;
            boutons.style.flexWrap = Wrap.Wrap;
            boutons.style.justifyContent = Justify.Center;
            bool suivantExiste = index + 1 < Defis.Liste.Count;
            if (suivantExiste)
            {
                var suivant = Ui.Bouton(Tr.T("Défi suivant"), () => atelier.CommencerDefi(Defis.Liste[index + 1]), true);
                suivant.style.marginRight = 8;
                boutons.Add(suivant);
            }
            var ameliorer = Ui.Bouton(Tr.T("Améliorer ce PC"), () => atelier.AllerA(EtatJeu.Atelier), !suivantExiste && etoiles < 3);
            ameliorer.style.marginRight = 8;
            boutons.Add(ameliorer);
            boutons.Add(Ui.Bouton(Tr.T("Tous les défis"), () => atelier.AllerA(EtatJeu.Defis)));
            panneau.Add(boutons);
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

        public static Label Intertitre(string contenu)
        {
            var l = Ui.Texte(contenu, 16, Palette.TexteDoux, true);
            l.style.marginTop = 20;
            l.style.marginBottom = 8;
            return l;
        }

        public static TextField ChampTexte(string valeur)
        {
            var champ = new TextField { value = valeur };
            champ.maxLength = 60;
            champ.style.flexGrow = 1;
            champ.style.flexBasis = 300;   // sans base explicite, le theme par defaut l'ecrase a zero
            champ.style.marginLeft = champ.style.marginTop = champ.style.marginBottom = 0;
            champ.style.marginRight = 8;
            champ.style.fontSize = 16;
            var saisie = champ.Q(className: "unity-base-text-field__input");
            if (saisie != null)
            {
                saisie.style.backgroundColor = Ui.FondDiscret;
                saisie.style.color = Palette.Texte;
                saisie.style.borderLeftColor = saisie.style.borderRightColor = saisie.style.borderTopColor = saisie.style.borderBottomColor = Ui.Trait;
                saisie.style.paddingLeft = saisie.style.paddingRight = 10;
                saisie.style.paddingTop = saisie.style.paddingBottom = 7;
                Ui.Arrondir(saisie, 8);
            }
            return champ;
        }

        static Button GrosBouton(string libelle, System.Action action, bool plein)
        {
            var b = Ui.Bouton(libelle, action, plein);
            b.style.fontSize = 20;
            b.style.paddingLeft = b.style.paddingRight = 26;
            b.style.paddingTop = b.style.paddingBottom = 12;
            b.style.marginBottom = 10;
            b.style.alignSelf = Align.FlexStart;
            return b;
        }
    }
}
