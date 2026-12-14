using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Ecrans plein-ecran V5 poses par-dessus l'atelier : accueil (carrousel 5 machines + rang Architecte + tuiles V5),
    // pause & reglages, defis (30 defis filtres par categorie + 45 succes), fin de defi, ecran du PC (OS 2.0) et Mon setup.
    public class InterfaceMenus : MonoBehaviour
    {
        const float DureeFondu = 0.28f;

        static InterfaceMenus instance;

        Atelier atelier;
        VisualElement racine, ecranIntro, ecranCompte, ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup, coucheModaleMenu, fondu, fiche;
        VueIntro vueIntro;
        VueAccueilCompte vueCompte;
        VueEcran vueEcran;
        VueSetup vueSetup;
        NotificationsToast toasts;
        string messageCode;
        float opaciteFondu = 1f;
        string messagePause;
        EtatJeu dernierEtat = EtatJeu.Intro;
        bool entree = true;
        bool modaleMajOuverte;
        bool modaleNouveautesOuverte;
        bool nouveautesVerifiees;
        static string nouveauNomEdition = "";
        static string messageEditionProfil;

        static int filtreDefi;    // 0 = Tous, 1..5 = CategorieDefi
        static int filtreSucces;  // 0 = Tous, 1..6 = CategorieSucces

        static Color VoileFort => Palette.Alpha(Ui.Encre, Palette.EstClair ? 0.78f : 0.92f);

        void Start()
        {
            instance = this;
            atelier = FindAnyObjectByType<Atelier>();
            racine = GetComponent<UIDocument>().rootVisualElement;
            var sons = FindAnyObjectByType<Sons>();
            Action<IEventHandler> clic = cible =>
            {
                for (var e = cible as VisualElement; e != null; e = e.parent)
                    if (e is Button)
                    {
                        if (sons == null || e.ClassListContains(Ui.SonMuet)) break;
                        if (e.ClassListContains(Ui.SonOnglet)) sons.Jouer(Sons.Type.Onglet);
                        else if (e.ClassListContains(Ui.SonFermer)) sons.Jouer(Sons.Type.Fermer);
                        else if (e.ClassListContains(Ui.SonAjout)) sons.Jouer(Sons.Type.Ajout);
                        else sons.Clic();
                        break;
                    }
            };
            racine.RegisterCallback<ClickEvent>(evt => clic(evt.target), TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationSubmitEvent>(evt => clic(evt.target), TrickleDown.TrickleDown);
            vueIntro = gameObject.AddComponent<VueIntro>();
            vueCompte = gameObject.AddComponent<VueAccueilCompte>();
            vueEcran = gameObject.AddComponent<VueEcran>();
            vueSetup = gameObject.AddComponent<VueSetup>();
            toasts = gameObject.AddComponent<NotificationsToast>();
            dernierEtat = atelier.Etat;
            if (atelier.Etat == EtatJeu.AccueilCompte) vueCompte.Preparer(atelier.AssistantNouveauCompte);
            Construire();
            atelier.EtatChange += SurChangementEtat;
            atelier.PhotoChange += Rafraichir;
            atelier.ToastEmis += msg => toasts?.Afficher(msg);
            if (atelier.MiseAJour != null)
            {
                atelier.MiseAJour.Change += SurChangementMaj;
                atelier.MiseAJour.NouvelleVersionDetectee += SurNouvelleVersionDetectee;
            }
            Setup.Change += () => { if (atelier.Etat == EtatJeu.Titre) Rafraichir(); };
        }

        void SurChangementMaj()
        {
            if (modaleMajOuverte) { RafraichirModaleMenu(); return; }
            if (atelier.Etat == EtatJeu.Titre || (atelier.Etat == EtatJeu.Pause && ongletPause == 6))
                Rafraichir();
        }

        void SurNouvelleVersionDetectee(InfoMiseAJour info)
        {
            if (info == null) return;
            atelier.NotifierToast(
                Tr.T("Mise à jour v{0} disponible", info.version),
                Tr.T("Une nouvelle version de PC Architecte est prête sur GitHub."),
                "telecharger",
                Palette.Accent,
                OuvrirModaleMaj,
                Tr.T("Voir & Installer"));
        }

        public void OuvrirModaleMaj()
        {
            modaleNouveautesOuverte = false;
            modaleMajOuverte = true;
            RafraichirModaleMenu();
        }

        public void OuvrirModaleNouveautes()
        {
            modaleMajOuverte = false;
            modaleNouveautesOuverte = true;
            RafraichirModaleMenu();
        }

        public void FermerModalesMenu()
        {
            bool etaitNouveautes = modaleNouveautesOuverte;
            modaleMajOuverte = false;
            modaleNouveautesOuverte = false;
            if (etaitNouveautes) Sauvegardes.MarquerNouveautesVues(Application.version);
            RafraichirModaleMenu();
        }

        public static void ToutReconstruire()
        {
            if (instance != null) instance.Construire();
        }

        public static void Redessiner()
        {
            if (instance != null) instance.Rafraichir();
        }

        void Construire()
        {
            foreach (var e in new[] { ecranIntro, ecranCompte, ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup, coucheModaleMenu, fondu })
                if (e != null) e.RemoveFromHierarchy();
            ecranIntro = PleinEcran(Color.clear);
            ecranCompte = PleinEcran(Palette.Alpha(Ui.Encre, Palette.EstClair ? 0.65f : 0.78f));
            ecranTitre = PleinEcran(Color.clear);
            ecranPause = PleinEcran(VoileFort);
            ecranDefis = PleinEcran(Palette.Alpha(Ui.Encre, Palette.EstClair ? 0.88f : 0.95f));
            ecranFin = PleinEcran(VoileFort);
            ecranPC = PleinEcran(Color.black);
            ecranSetup = PleinEcran(Color.clear);
            ecranSetup.pickingMode = PickingMode.Ignore;
            coucheModaleMenu = PleinEcran(Palette.Alpha(Ui.Encre, Palette.EstClair ? 0.65f : 0.78f));
            coucheModaleMenu.style.alignItems = Align.Center;
            coucheModaleMenu.style.justifyContent = Justify.Center;
            coucheModaleMenu.style.display = DisplayStyle.None;
            fondu = PleinEcran(Ui.Encre);
            fondu.pickingMode = PickingMode.Ignore;
            foreach (var e in new[] { ecranIntro, ecranCompte, ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup, coucheModaleMenu, fondu })
                racine.Add(e);
            toasts.Lier(racine);
            vueIntro.Lier(atelier, ecranIntro);
            vueCompte.Lier(atelier, ecranCompte);
            vueEcran.Lier(atelier, ecranPC);
            vueSetup.Lier(atelier, ecranSetup);
            entree = true;
            Rafraichir();
        }

        void Update()
        {
            opaciteFondu = Mathf.MoveTowards(opaciteFondu, 0f, Time.unscaledDeltaTime / DureeFondu);
            fondu.style.opacity = opaciteFondu;
            fondu.style.display = opaciteFondu > 0.001f ? DisplayStyle.Flex : DisplayStyle.None;

            var clavier = Keyboard.current;
            var manette = Gamepad.current;
            bool retour = (clavier != null && clavier.escapeKey.wasPressedThisFrame) || (manette != null && manette.startButton.wasPressedThisFrame);
            if (retour && (modaleMajOuverte || modaleNouveautesOuverte))
            {
                if (atelier.MiseAJour == null || !atelier.MiseAJour.EnCours) FermerModalesMenu();
                retour = false;
            }
            else if (retour && atelier.Photo.Actif) { atelier.Photo.Quitter(); retour = false; }
            else if (retour && atelier.Etat == EtatJeu.Atelier && atelier.OutilOuvert != Outil.Aucun) { atelier.Ouvrir(Outil.Aucun); retour = false; }
            else if (retour && atelier.Thermique != null && atelier.Thermique.Actif && atelier.Etat == EtatJeu.Atelier) { atelier.Thermique.Activer(false); retour = false; }
            else if (retour && atelier.Eclatee.Actif && atelier.Etat == EtatJeu.Atelier) { atelier.Eclatee.Quitter(); retour = false; }
            if (manette != null && manette.buttonEast.wasPressedThisFrame && atelier.Etat != EtatJeu.Atelier && atelier.Etat != EtatJeu.Titre && atelier.Etat != EtatJeu.Fin && atelier.Etat != EtatJeu.Intro && atelier.Etat != EtatJeu.AccueilCompte) retour = true;
            if (retour && !InterfaceAtelier.SaisieEnCours)
            {
                switch (atelier.Etat)
                {
                    case EtatJeu.Atelier: atelier.AllerA(EtatJeu.Pause); break;
                    case EtatJeu.Pause: atelier.AllerA(depuisTitre ? EtatJeu.Titre : EtatJeu.Atelier); depuisTitre = false; break;
                    case EtatJeu.Defis: atelier.AllerA(EtatJeu.Titre); break;
                    case EtatJeu.Ecran: atelier.AllerA(EtatJeu.Atelier); break;
                    case EtatJeu.Setup: if (!vueSetup.Retour()) atelier.AllerA(EtatJeu.Titre); break;
                    case EtatJeu.Titre: if (bibliothequeOuverte) { profilsOuverts = bibliothequeOuverte = false; Rafraichir(); } break;
                }
            }
        }

        void SurChangementEtat()
        {
            opaciteFondu = 1f;
            messagePause = null;
            messageCode = null;
            modaleMajOuverte = false;
            modaleNouveautesOuverte = false;
            VueExport.Oublier();
            VueRecap.Oublier();
            if (atelier.Etat == EtatJeu.AccueilCompte) vueCompte.Preparer(atelier.AssistantNouveauCompte);
            entree = atelier.Etat != dernierEtat;
            dernierEtat = atelier.Etat;
            Rafraichir();
        }

        void RafraichirModaleMenu()
        {
            if (coucheModaleMenu == null) return;
            coucheModaleMenu.Clear();
            if (modaleMajOuverte)
            {
                coucheModaleMenu.style.display = DisplayStyle.Flex;
                coucheModaleMenu.Add(VueMiseAJour.ConstruireModale(atelier, FermerModalesMenu, RafraichirModaleMenu));
            }
            else if (modaleNouveautesOuverte)
            {
                coucheModaleMenu.style.display = DisplayStyle.Flex;
                coucheModaleMenu.Add(VueNouveautes.ConstruireModale(FermerModalesMenu));
            }
            else
            {
                coucheModaleMenu.style.display = DisplayStyle.None;
            }
        }

        void Rafraichir()
        {
            if (fiche != null) fiche.RemoveFromHierarchy();
            fiche = null;
            if (atelier.FichePhoto != null)
            {
                foreach (var e in new[] { ecranIntro, ecranCompte, ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup }) e.style.display = DisplayStyle.None;
                coucheModaleMenu.style.display = DisplayStyle.None;
                fiche = VueExport.Fiche(atelier.FichePhoto, atelier.Config);
                racine.Add(fiche);
                return;
            }
            Montrer(ecranIntro, EtatJeu.Intro);
            Montrer(ecranCompte, EtatJeu.AccueilCompte);
            Montrer(ecranTitre, EtatJeu.Titre);
            Montrer(ecranPause, EtatJeu.Pause);
            Montrer(ecranDefis, EtatJeu.Defis);
            Montrer(ecranFin, EtatJeu.Fin);
            Montrer(ecranPC, EtatJeu.Ecran);
            Montrer(ecranSetup, EtatJeu.Setup);
            vueIntro.Activer(atelier.Etat == EtatJeu.Intro);
            vueCompte.Activer(atelier.Etat == EtatJeu.AccueilCompte);
            vueEcran.Activer(atelier.Etat == EtatJeu.Ecran);
            vueSetup.Activer(atelier.Etat == EtatJeu.Setup);
            switch (atelier.Etat)
            {
                case EtatJeu.Titre:
                    RemplirTitre();
                    FocaliserPourManette(ecranTitre);
                    if (!nouveautesVerifiees && !ControleVisuel.Demande)
                    {
                        nouveautesVerifiees = true;
                        if (Sauvegardes.EstNouveautesAAfficher(Application.version))
                            modaleNouveautesOuverte = true;
                    }
                    break;
                case EtatJeu.Pause: RemplirPause(); FocaliserPourManette(ecranPause); break;
                case EtatJeu.Defis: RemplirDefis(); FocaliserPourManette(ecranDefis); break;
                case EtatJeu.Fin: RemplirFin(); FocaliserPourManette(ecranFin); break;
            }
            RafraichirModaleMenu();
            entree = false;
        }

        void Montrer(VisualElement ecran, EtatJeu etat) => ecran.style.display = atelier.Etat == etat ? DisplayStyle.Flex : DisplayStyle.None;

        void Entrer(VisualElement e, float retard) { if (entree) Ui.Apparaitre(e, retard); }
        void Entrer(VisualElement e, float retard, float decalage) { if (entree) Ui.Apparaitre(e, retard, decalage); }

        // ------------------------------------------------------------ ecran titre V5

        void RemplirTitre()
        {
            ecranTitre.Clear();
            ecranTitre.style.flexDirection = FlexDirection.Row;
            ecranTitre.style.alignItems = Align.Stretch;

            // Voile de contraste doux sur la gauche et le bas pour laisser respirer la tour 3D a droite
            Color encreVoile = Palette.EstClair ? new Color(0.93f, 0.96f, 0.99f) : Ui.Encre;
            var ombre = new VisualElement { pickingMode = PickingMode.Ignore };
            ombre.style.position = Position.Absolute;
            ombre.style.left = ombre.style.bottom = ombre.style.top = 0;
            ombre.style.width = Length.Percent(72);
            Ui.Voile(ombre, Palette.Alpha(encreVoile, 0.97f), 0.42f);
            ecranTitre.Add(ombre);
            var bas = new VisualElement { pickingMode = PickingMode.Ignore };
            bas.style.position = Position.Absolute;
            bas.style.left = bas.style.right = bas.style.bottom = 0;
            bas.style.height = Length.Percent(30);
            Ui.FondDegrade(bas, Palette.Alpha(encreVoile, 0f), Palette.Alpha(encreVoile, 0.95f), true);
            ecranTitre.Add(bas);

            var volet = new VisualElement();
            volet.style.width = 610;
            volet.style.maxWidth = Length.Percent(58);
            volet.style.marginLeft = Length.Percent(4.5f);
            volet.style.paddingTop = 30;
            volet.style.paddingBottom = 24;
            ecranTitre.Add(volet);

            // Signature + embleme badge_architecte + pilule Rang Architecte
            var signature = Ui.Ligne();
            signature.style.flexWrap = Wrap.Wrap;
            var badgeTex = Ui.ChargerVisuel("badge_architecte");
            if (badgeTex != null)
            {
                var crest = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                crest.style.width = crest.style.height = 38;
                crest.style.marginRight = 10;
                Ui.Arrondir(crest, 10);
                Ui.Border(crest, 1, Palette.Alpha(Palette.Accent, 0.45f));
                signature.Add(crest);
            }
            else
            {
                var pictoSig = Pictos.Creer(Pictos.De(Emplacement.Processeur), 26, Palette.Accent);
                pictoSig.style.marginRight = 10;
                signature.Add(pictoSig);
            }
            var studio = Ui.Texte(Tr.T("ÉDITION ULTIME {0}", Application.version), 13, Palette.Accent, true);
            studio.style.letterSpacing = 3f;
            studio.style.marginRight = 12;
            signature.Add(studio);

            var rang = Carriere.RangPourXp(Sauvegardes.XpCarriere);
            var piluleRang = Ui.Pilule(rang.titre + " · " + Tr.T("{0} XP", Sauvegardes.XpCarriere), Palette.OrAccent, "couronne");
            signature.Add(piluleRang);
            volet.Add(signature);

            // Salutation contextuelle personnalisee + specialite du joueur
            var accueilPerso = Ui.Ligne();
            accueilPerso.style.flexWrap = Wrap.Wrap;
            accueilPerso.style.marginTop = 10;
            int heure = DateTime.Now.Hour;
            string salut = heure >= 18 || heure < 5
                ? Tr.T("Bonsoir, {0}", NomProfil(Sauvegardes.Profil))
                : Tr.T("Bonjour, {0}", NomProfil(Sauvegardes.Profil));
            var txtSalut = Ui.Texte(salut, 14, Palette.Texte, true);
            txtSalut.style.marginRight = 10;
            accueilPerso.Add(txtSalut);
            accueilPerso.Add(Ui.Puce(Tr.T(Sauvegardes.Specialite(Sauvegardes.Profil)), Sauvegardes.CouleurProfil(Sauvegardes.Profil)));
            accueilPerso.Add(Ui.Puce(Sauvegardes.TempsJeuFormate(atelier.SecondesSessionEnCours), Palette.TexteDoux));
            volet.Add(accueilPerso);

            // Banniere discrete de mise a jour disponible (si nouvelle release GitHub detectee et non ignoree)
            if (atelier.MiseAJour != null && atelier.MiseAJour.MajDisponibleNonIgnoree)
            {
                var infoMaj = atelier.MiseAJour.Info;
                var banniereMaj = Ui.CarteVitree(Palette.Accent);
                banniereMaj.style.flexDirection = FlexDirection.Row;
                banniereMaj.style.alignItems = Align.Center;
                banniereMaj.style.marginTop = 10;
                Ui.Remplissage(banniereMaj, 12, 8);
                var pMaj = Pictos.Creer("telecharger", 18, Palette.Accent);
                pMaj.style.marginRight = 10;
                banniereMaj.Add(pMaj);
                var txtMaj = Ui.Colonne();
                txtMaj.style.flexGrow = 1;
                txtMaj.style.flexBasis = 0;
                txtMaj.Add(Ui.Texte(Tr.T("Mise à jour v{0} disponible", infoMaj.version), 13, Palette.Accent, true));
                txtMaj.Add(Ui.Texte(Tr.T("Téléchargement vérifié et redémarrage automatique."), 11, Palette.TexteDoux));
                banniereMaj.Add(txtMaj);
                banniereMaj.Add(Ui.PetitBouton(Tr.T("Mettre à jour"), OuvrirModaleMaj, true));
                volet.Add(banniereMaj);
            }

            volet.Add(Ui.Ressort());

            // Logotype
            var marque = new VisualElement();
            var logotype = Ui.Ligne();
            var sigle = Ui.Texte("PC", 64, Palette.Accent, true);
            sigle.style.letterSpacing = -2;
            sigle.style.marginRight = 14;
            logotype.Add(sigle);
            var nomJeu = Ui.Texte("ARCHITECTE", 64, Palette.Texte, true);
            nomJeu.style.letterSpacing = -2.2f;
            logotype.Add(nomJeu);
            marque.Add(logotype);
            var accroche = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Assemble, overclocke, analyse en infrarouge et livre tes PC de 2026."), 17, Palette.TexteDoux));
            accroche.style.marginTop = -2;
            marque.Add(accroche);
            marque.style.marginBottom = 20;
            volet.Add(marque);
            Entrer(marque, 0f);

            bool enCours = Sauvegardes.MontageEnCours;
            bool premiereFois = !enCours && !Sauvegardes.Reglages.tutorielVu;
            float retard = 0.05f;
            VisualElement tuile;
            if (enCours)
            {
                var essai = new Configuration();
                Sauvegardes.Appliquer(Sauvegardes.EnCours, essai);
                var rapport = Diagnostic.Analyser(essai);
                tuile = Tuile("jouer", Tr.T("Continuer le montage"),
                    Tr.T("{0} pièces  ·  {1}", essai.Nombre, Tr.Prix(rapport.prixTotal)) + (rapport.Pret ? "  ·  " + Tr.T("Montage vérifié") : ""),
                    () =>
                    {
                        Sauvegardes.Appliquer(Sauvegardes.EnCours, atelier.Config);
                        atelier.AllerA(EtatJeu.Atelier);
                    }, true);
                volet.Add(tuile);
                Entrer(tuile, retard); retard += 0.04f;
            }
            if (premiereFois)
            {
                tuile = Tuile("livre", Tr.T("Premier montage guidé"), Tr.T("{0} étapes : montage 2026, thermique IR, overclocking et OS 2.0.", Tutoriel.TotalEtapes), () => atelier.CommencerTutoriel(), true);
                volet.Add(tuile);
                Entrer(tuile, retard); retard += 0.04f;
            }

            // Grille 2 colonnes des 6 modes phares V5
            var grille = new VisualElement();
            grille.style.flexDirection = FlexDirection.Row;
            grille.style.flexWrap = Wrap.Wrap;
            grille.style.justifyContent = Justify.SpaceBetween;
            volet.Add(grille);
            void Petite(string picto, string titreT, string detail, Action action, Color? accent = null)
            {
                var t = Tuile(picto, titreT, detail, action, false, accent);
                t.style.width = Length.Percent(49.1f);
                grille.Add(t);
                Entrer(t, retard); retard += 0.03f;
            }
            Petite("plus", Tr.T("Montage libre"), Tr.T("Établi vierge · {0} pièces", Catalogue.Pieces.Count), () =>
            {
                atelier.Reinitialiser();
                atelier.AllerA(EtatJeu.Atelier);
            }, Palette.Accent);
            Petite("carriere", Tr.T("Mode Carrière"), Tr.T("{0}/{1} clients · {2}", Sauvegardes.CommandesReussies, Carriere.Commandes.Count, rang.titre),
                () => atelier.OuvrirDepuisMenu(Outil.Carriere), Palette.OrAccent);
            Petite("trophee", Tr.T("Défis"), Tr.T("{0}/{1} étoiles · {2} défis", Sauvegardes.TotalEtoiles, Defis.Liste.Count * 3, Defis.Liste.Count),
                () => atelier.AllerA(EtatJeu.Defis), Palette.Attention);
            Petite("galerie", Tr.T("Galerie 2026"), Tr.T("{0} configs prêtes à charger", Presets.Liste.Count),
                () => atelier.OuvrirDepuisMenu(Outil.Presets), Palette.AccentIA);
            int setup = Setup.Total();
            Petite("setup", Tr.T("Mon setup"), setup > 0 ? Tr.T("Ta pièce : {0}", Tr.Prix(setup)) : Tr.T("{0} articles 3D · 5 ambiances", Setup.Catalogue.Count),
                () => atelier.AllerA(EtatJeu.Setup), Palette.Valide);
            Petite("academie", Tr.T("Académie"), Tr.T("{0} termes · Examen {1}/15", Glossaire.Termes.Count, Sauvegardes.MeilleurExamen),
                () => atelier.OuvrirDepuisMenu(Outil.Academie), Palette.Accent);

            // Utilitaires
            var utilitaires = Ui.Ligne();
            utilitaires.style.flexWrap = Wrap.Wrap;
            utilitaires.style.marginTop = 2;
            void Option(string icone, string texte, Action clic)
            {
                var bouton = Ui.BoutonPicto(icone, texte, clic, false, 16);
                Ui.Remplissage(bouton, 12, 7);
                bouton.style.marginRight = 8;
                bouton.style.marginBottom = 4;
                utilitaires.Add(bouton);
            }
            if (!premiereFois) Option("livre", Tr.T("Guide"), () => atelier.CommencerTutoriel());
            Option("info", Tr.T("Nouveautés"), OuvrirModaleNouveautes);
            bool majPrete = atelier.MiseAJour != null && atelier.MiseAJour.MajDisponible;
            var btnMaj = Ui.BoutonPicto("telecharger", majPrete ? Tr.T("MàJ v{0}", atelier.MiseAJour.Info.version) : Tr.T("Mises à jour"),
                () => { if (majPrete) OuvrirModaleMaj(); else { ongletPause = 6; depuisTitre = true; atelier.AllerA(EtatJeu.Pause); } },
                majPrete, 16);
            Ui.Remplissage(btnMaj, 12, 7);
            btnMaj.style.marginRight = 8;
            btnMaj.style.marginBottom = 4;
            utilitaires.Add(btnMaj);
            Option("reglages", Tr.T("Réglages"), () => { ongletPause = 1; depuisTitre = true; atelier.AllerA(EtatJeu.Pause); });
            Option("allumer", Tr.T("Quitter"), Application.Quit);
            volet.Add(utilitaires);

            volet.Add(Ui.Ressort());

            // Import code de partage PCA1 / PCA2
            var blocCode = new VisualElement();
            blocCode.style.width = 500;
            blocCode.style.maxWidth = Length.Percent(100);
            blocCode.Add(Ui.TitreSection(Tr.T("Ouvrir un montage partagé")));
            var ligneCode = Ui.Ligne();
            ligneCode.style.marginTop = 5;
            var champ = ChampTexte("");
            champ.textEdition.placeholder = Tr.T("Code de partage (PCA1 ou PCA2)");
            ligneCode.Add(champ);
            ligneCode.Add(Ui.BoutonPicto("fleche-droite", Tr.T("Ouvrir"), () =>
            {
                string erreur = Export.Appliquer(champ.value, atelier.Config);
                if (erreur == null) atelier.AllerA(EtatJeu.Atelier);
                else { messageCode = erreur; RemplirTitre(); }
            }));
            blocCode.Add(ligneCode);
            if (!string.IsNullOrEmpty(messageCode))
            {
                var m = Ui.SansTroncature(Ui.Paragraphe(messageCode, 13, Palette.Attention, true));
                m.style.marginTop = 5;
                blocCode.Add(m);
            }
            volet.Add(blocCode);

            var version = Ui.Texte(Tr.T("Version {0}  ·  {1} produits 2026 ({2})  ·  Prix indicatifs", Application.version, Catalogue.Pieces.Count, References.DateEnClair()), 12, Palette.TexteDoux);
            version.style.marginTop = 10;
            volet.Add(version);

            ecranTitre.Add(Ui.Ressort());

            // Commandes haut droite : Profil + Mes configurations
            var commandes = Ui.Ligne();
            commandes.style.position = Position.Absolute;
            commandes.style.top = 28;
            commandes.style.right = 38;
            var ouvrir = Ui.BoutonPicto("profil", NomProfil(Sauvegardes.Profil), () =>
            {
                bibliothequeOuverte = !bibliothequeOuverte;
                profilsOuverts = false;
                Rafraichir();
            }, bibliothequeOuverte, 18);
            commandes.Add(ouvrir);
            var sauvegardes = Ui.BoutonPicto("enregistrer", Tr.T("Mes configurations") + "  " + Sauvegardes.Liste.Count, () =>
            {
                bibliothequeOuverte = true;
                profilsOuverts = false;
                Rafraichir();
            }, false, 18);
            sauvegardes.style.marginLeft = 8;
            commandes.Add(sauvegardes);
            ecranTitre.Add(commandes);

            if (!bibliothequeOuverte)
            {
                // ---- Carrousel 5 machines d'exposition (bas-droite)
                var machine = Ui.CarteVitree(atelier.IndexVitrine == 1 ? Palette.AccentIA : Palette.Accent);
                machine.style.position = Position.Absolute;
                machine.style.right = 38;
                machine.style.bottom = 30;
                machine.style.minWidth = 370;
                machine.style.maxWidth = 460;
                Ui.Remplissage(machine, 16, 13);

                var config = atelier.Vitrine;
                var hautCarrousel = Ui.Ligne();
                hautCarrousel.style.justifyContent = Justify.SpaceBetween;
                var serie = Ui.Texte(atelier.TitreVitrine, 13, atelier.IndexVitrine == 1 ? Palette.AccentIA : Palette.Accent, true);
                serie.style.letterSpacing = 1.6f;
                hautCarrousel.Add(serie);
                var navCarrousel = Ui.Ligne();
                var prev = Ui.BoutonPicto("fleche-gauche", null, () => { atelier.ChangerVitrine(-1); RemplirTitre(); }, false, 14);
                Ui.Remplissage(prev, 7, 5);
                prev.style.marginRight = 5;
                var next = Ui.BoutonPicto("fleche-droite", null, () => { atelier.ChangerVitrine(1); RemplirTitre(); }, false, 14);
                Ui.Remplissage(next, 7, 5);
                navCarrousel.Add(prev);
                navCarrousel.Add(next);
                hautCarrousel.Add(navCarrousel);
                machine.Add(hautCarrousel);

                var gpu = config.Obtenir(Emplacement.CarteGraphique);
                var gpu2 = config.Obtenir(Emplacement.CarteGraphique2);
                var cpu = config.Obtenir(Emplacement.Processeur);
                var ram = config.Obtenir(Emplacement.Memoire);
                string titreGpu = gpu != null ? (gpu2 != null ? "2× " + gpu.genre : gpu.genre) : "PC 2026";
                var modele = Ui.Texte(titreGpu, 24, Palette.Texte, true);
                modele.style.marginTop = 4;
                machine.Add(modele);
                if (cpu != null && ram != null)
                    machine.Add(Ui.SansTroncature(Ui.Paragraphe(cpu.genre + "  ·  " + ram.genre, 13, Palette.TexteDoux)));
                var tag = Ui.SansTroncature(Ui.Paragraphe(atelier.TagVitrine, 12, Palette.Alpha(Palette.Texte, 0.72f)));
                tag.style.marginTop = 2;
                machine.Add(tag);

                var piedCarrousel = Ui.Ligne();
                piedCarrousel.style.marginTop = 10;
                piedCarrousel.style.justifyContent = Justify.SpaceBetween;
                var points = Ui.Ligne();
                for (int i = 0; i < Atelier.NombreVitrines; i++)
                {
                    int idx = i;
                    bool act = i == atelier.IndexVitrine;
                    var dot = new Button(() => { atelier.ChoisirVitrine(idx); RemplirTitre(); });
                    Ui.Nettoyer(dot);
                    dot.style.width = act ? 22 : 8;
                    dot.style.height = 8;
                    dot.style.marginRight = 5;
                    Ui.Arrondir(dot, 4);
                    dot.style.backgroundColor = act ? Palette.Accent : Ui.TraitFort;
                    points.Add(dot);
                }
                piedCarrousel.Add(points);
                var explorer = Ui.PetitBouton(Tr.T("Explorer ce PC"), ExplorerVitrine, true);
                piedCarrousel.Add(explorer);
                machine.Add(piedCarrousel);

                ecranTitre.Add(machine);
                Entrer(machine, 0.16f);
                return;
            }

            // Tiroir Profil & Sauvegardes a droite
            var droite = new VisualElement();
            droite.style.width = 470;
            droite.style.flexShrink = 0;
            droite.style.paddingTop = 82;
            droite.style.paddingRight = 38;
            droite.style.paddingBottom = 26;
            ecranTitre.Add(droite);
            var profil = CarteProfil();
            droite.Add(profil);
            Entrer(profil, 0.08f);
            if (profilsOuverts)
            {
                droite.Add(PanneauProfils());
            }
            else if (Sauvegardes.Liste.Count > 0)
            {
                var panneau = Ui.Panneau();
                panneau.style.marginTop = 12;
                panneau.style.flexShrink = 1;
                var enTete = Ui.Ligne();
                var picto = Pictos.Creer("enregistrer", 18, Palette.Accent);
                picto.style.marginRight = 8;
                enTete.Add(picto);
                enTete.Add(Ui.Texte(Tr.T("Mes configurations"), 19, Palette.Texte, true));
                panneau.Add(enTete);
                var defilement = Ui.Defilement();
                defilement.style.marginTop = 8;
                panneau.Add(defilement);
                foreach (var s in Sauvegardes.Liste) defilement.contentContainer.Add(CarteSauvegarde(s));
                droite.Add(panneau);
                Entrer(panneau, 0.14f);
            }
        }

        bool bibliothequeOuverte;

        void ExplorerVitrine()
        {
            Sauvegardes.Appliquer(Sauvegardes.Copier("", atelier.Vitrine), atelier.Config);
            atelier.Selectionner(Emplacement.CarteGraphique);
            atelier.AllerA(EtatJeu.Atelier);
        }

        static Button Tuile(string picto, string titre, string detail, Action action, bool principale, Color? accent = null)
        {
            Color cAccent = accent ?? Palette.Accent;
            var b = new Button(action);
            Ui.Nettoyer(b);
            b.AddToClassList("entree-menu");
            b.focusable = true;
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.FlexStart;
            Ui.Remplissage(b, principale ? 16 : 12, principale ? 14 : 10);
            b.style.marginBottom = 9;
            Ui.Arrondir(b, Ui.RayonCarte);
            Ui.Douceur(b, 0.16f);
            Color repos = principale ? Color.clear : Palette.Alpha(Ui.FondCarte, 0.94f);
            if (principale) Ui.FondDegrade(b, Palette.Accent, Ui.AccentB);
            else b.style.backgroundColor = repos;
            Ui.Border(b, 1, principale ? Color.clear : Ui.Trait);
            if (!principale)
            {
                b.style.borderTopColor = Ui.LueurHaut;
            }
            Color encre = principale ? Ui.TexteSurAccent : Palette.Texte;
            var pastille = Ui.Pastille(picto, principale ? 42 : 34,
                principale ? Palette.Alpha(Ui.TexteSurAccent, 0.16f) : Palette.Alpha(cAccent, 0.15f),
                principale ? Ui.TexteSurAccent : cAccent);
            pastille.style.marginRight = 11;
            b.Add(pastille);
            var textes = new VisualElement { pickingMode = PickingMode.Ignore };
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.style.alignItems = Align.FlexStart;
            var nom = Ui.SansTroncature(Ui.Paragraphe(titre, principale ? 21 : 16, encre, true));
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            var sous = Ui.SansTroncature(Ui.Paragraphe(detail, principale ? 13 : 12, principale ? Palette.Alpha(Ui.TexteSurAccent, 0.84f) : Palette.TexteDoux, principale));
            sous.pickingMode = PickingMode.Ignore;
            textes.Add(sous);
            b.Add(textes);
            if (principale) b.Add(Pictos.Creer("fleche-droite", 22, Ui.TexteSurAccent));
            Action<bool> survol = dessus =>
            {
                b.style.scale = new Scale(dessus ? new Vector3(1.018f, 1.018f, 1f) : Vector3.one);
                if (principale) b.style.unityBackgroundImageTintColor = dessus ? Color.white : new Color(0.92f, 0.92f, 0.92f, 1f);
                else
                {
                    b.style.backgroundColor = dessus ? Ui.FondSurvol : repos;
                    Ui.Border(b, 1, dessus ? Palette.Alpha(cAccent, 0.72f) : Ui.Trait);
                }
            };
            survol(false);
            b.RegisterCallback<MouseEnterEvent>(_ => survol(true));
            b.RegisterCallback<MouseLeaveEvent>(_ => survol(false));
            b.RegisterCallback<FocusInEvent>(_ => survol(true));
            b.RegisterCallback<FocusOutEvent>(_ => survol(false));
            return b;
        }

        // ------------------------------------------------------------ profils

        static bool profilsOuverts;
        static string messageProfil;
        static string profilASupprimer;
        static string emblemeNouveau = "fusee";
        static int couleurNouvelle = 1;

        public static VisualElement Avatar(string profil, int taille)
        {
            var couleur = Sauvegardes.CouleurProfil(profil);
            var p = Ui.Pastille(Sauvegardes.Embleme(profil), taille, Palette.Alpha(couleur, 0.2f), couleur);
            Ui.Arrondir(p, taille * 0.5f);
            Ui.Border(p, 2, couleur);
            return p;
        }

        VisualElement CarteProfil()
        {
            var carte = Ui.Panneau();
            Ui.Remplissage(carte, 16, 14);
            var ligne = Ui.Ligne();
            var avatar = Avatar(Sauvegardes.Profil, 56);
            avatar.style.marginRight = 14;
            ligne.Add(avatar);
            var textes = new VisualElement();
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            var rang = Carriere.RangPourXp(Sauvegardes.XpCarriere);
            textes.Add(Ui.TitreSection(rang.titre, Palette.OrAccent));
            textes.Add(Ui.Texte(NomProfil(Sauvegardes.Profil), 22, Palette.Texte, true));
            var metaProfil = Ui.SansTroncature(Ui.Paragraphe(
                Tr.T("{0}  ·  {1} à l'atelier  ·  Depuis {2}",
                    Tr.T(Sauvegardes.Specialite(Sauvegardes.Profil)),
                    Sauvegardes.TempsJeuFormate(atelier.SecondesSessionEnCours),
                    Sauvegardes.DateCreation(Sauvegardes.Profil)),
                11, Palette.TexteDoux));
            metaProfil.style.marginTop = 2;
            textes.Add(metaProfil);
            ligne.Add(textes);
            ligne.Add(Ui.BoutonPicto(profilsOuverts ? "fermer" : "profil", profilsOuverts ? Tr.T("Fermer") : Tr.T("Profils"), () =>
            {
                profilsOuverts = !profilsOuverts;
                messageProfil = null;
                messageEditionProfil = null;
                profilASupprimer = null;
                nouveauNomEdition = NomProfil(Sauvegardes.Profil);
                RemplirTitre();
            }, profilsOuverts, 15));
            carte.Add(ligne);

            // Barre de progression de rang Carriere
            float prog = Carriere.ProgressionRang01(Sauvegardes.XpCarriere);
            int resteXp = Carriere.XpPourProchainRang(Sauvegardes.XpCarriere);
            var jaugeRang = Ui.JaugeDegradee(
                resteXp > 0 ? Tr.T("Rang suivant dans {0} XP", resteXp) : Tr.T("Rang suprême atteint"),
                prog, Tr.T("{0} XP", Sauvegardes.XpCarriere), Palette.OrAccent, Palette.Accent, 7);
            jaugeRang.style.marginTop = 10;
            carte.Add(jaugeRang);

            var chiffres = Ui.Ligne();
            chiffres.style.flexWrap = Wrap.Wrap;
            chiffres.style.marginTop = 12;
            void Chiffre(string picto, string valeur, string nom)
            {
                var bloc = new VisualElement();
                bloc.style.flexGrow = 1;
                bloc.style.flexBasis = 0;
                bloc.style.alignItems = Align.Center;
                bloc.Add(Pictos.Creer(picto, 17, Palette.TexteDoux));
                var v = Ui.Texte(valeur, 18, Palette.Texte, true);
                v.style.marginTop = 2;
                bloc.Add(v);
                bloc.Add(Ui.Texte(nom, 11, Palette.TexteDoux));
                chiffres.Add(bloc);
            }
            Chiffre("client", Sauvegardes.CommandesReussies + "/" + Carriere.Commandes.Count, Tr.T("clients"));
            Chiffre("etoile", Sauvegardes.TotalEtoiles.ToString(), Tr.T("étoiles"));
            Chiffre("trophee", Sauvegardes.NombreSucces + "/" + Succes.Liste.Count, Tr.T("succès"));
            Chiffre("enregistrer", Sauvegardes.NombreConfigurations.ToString(), Tr.T("montages"));
            carte.Add(chiffres);
            return carte;
        }

        VisualElement PanneauProfils()
        {
            var panneau = Ui.Panneau();
            panneau.style.marginTop = 12;
            panneau.style.flexShrink = 1;
            panneau.Add(Ui.Texte(Tr.T("Changer de profil"), 19, Palette.Texte, true));
            var defilement = Ui.Defilement();
            defilement.style.marginTop = 8;
            panneau.Add(defilement);
            var liste = defilement.contentContainer;
            foreach (var p in Sauvegardes.Profils)
            {
                string profil = p;
                bool courant = profil == Sauvegardes.Profil;
                var l = Ui.Ligne();
                l.style.flexShrink = 0;
                l.style.backgroundColor = Ui.FondCarte;
                Ui.Remplissage(l, 10, 8);
                l.style.marginBottom = 6;
                Ui.Arrondir(l, 10);
                Ui.Border(l, 1, courant ? Palette.Alpha(Palette.Accent, 0.6f) : Ui.Trait);
                var avatar = Avatar(profil, 38);
                avatar.style.marginRight = 10;
                l.Add(avatar);
                var nom = Ui.Texte(NomProfil(profil), 15, Palette.Texte, true);
                nom.style.flexGrow = 1;
                nom.style.flexBasis = 0;
                l.Add(nom);
                if (courant) l.Add(Ui.Puce(Tr.T("en cours"), Palette.Accent));
                else
                {
                    l.Add(Ui.PetitBouton(Tr.T("Choisir"), () => { atelier.ChangerProfil(profil); profilsOuverts = false; Rafraichir(); }, true));
                    bool confirmer = profilASupprimer == profil;
                    var suppr = Ui.BoutonPicto("corbeille", confirmer ? Tr.T("Confirmer") : null, () =>
                    {
                        if (profilASupprimer == profil) { Sauvegardes.SupprimerProfil(profil); profilASupprimer = null; }
                        else profilASupprimer = profil;
                        RemplirTitre();
                    }, false, 15);
                    Ui.Remplissage(suppr, 8, 6);
                    if (confirmer) suppr.style.backgroundColor = Palette.Alpha(Palette.Erreur, 0.6f);
                    suppr.style.marginLeft = 6;
                    l.Add(suppr);
                }
                liste.Add(l);
            }
            if (profilASupprimer != null)
                liste.Add(Ui.Avertissement(Tr.T("Supprimer « {0} » efface ses montages, ses étoiles et ses réglages, sans retour possible.", profilASupprimer), Palette.Attention));

            var apparence = Ui.TitreSection(Tr.T("Passeport & apparence de « {0} »", NomProfil(Sauvegardes.Profil)));
            Ui.Marges(apparence, 10, 0, 6, 2);
            liste.Add(apparence);

            // Renommer le profil actif
            var ligneRenom = Ui.Ligne();
            ligneRenom.style.flexShrink = 0;
            ligneRenom.style.marginBottom = 6;
            var champRenom = ChampTexte(string.IsNullOrEmpty(nouveauNomEdition) ? NomProfil(Sauvegardes.Profil) : nouveauNomEdition);
            champRenom.maxLength = 24;
            champRenom.style.flexBasis = 140;
            champRenom.RegisterValueChangedCallback(evt => nouveauNomEdition = evt.newValue);
            ligneRenom.Add(champRenom);
            ligneRenom.Add(Ui.PetitBouton(Tr.T("Renommer"), () =>
            {
                messageEditionProfil = Sauvegardes.RenommerProfil(Sauvegardes.Profil, champRenom.value);
                if (messageEditionProfil == null)
                {
                    nouveauNomEdition = NomProfil(Sauvegardes.Profil);
                    atelier.NotifierToast(Tr.T("Profil mis à jour"), Tr.T("Ton passeport porte désormais le nom « {0} ».", nouveauNomEdition), "profil", Palette.Accent);
                }
                RemplirTitre();
            }));
            liste.Add(ligneRenom);
            if (!string.IsNullOrEmpty(messageEditionProfil))
                liste.Add(Ui.Avertissement(messageEditionProfil, Palette.Attention));

            // Changer de specialite
            string specActuelle = Sauvegardes.Specialite(Sauvegardes.Profil);
            var grilleSpecs = Ui.Ligne();
            grilleSpecs.style.flexWrap = Wrap.Wrap;
            grilleSpecs.style.marginBottom = 4;
            foreach (var sp in Sauvegardes.Specialites)
            {
                string spec = sp;
                bool active = spec == specActuelle;
                var bs = Ui.PetitBouton(Tr.T(spec), () => { Sauvegardes.DefinirSpecialite(Sauvegardes.Profil, spec); RemplirTitre(); }, active);
                bs.style.marginRight = 5;
                bs.style.marginBottom = 5;
                grilleSpecs.Add(bs);
            }
            liste.Add(grilleSpecs);

            liste.Add(ChoixEmbleme(Sauvegardes.Embleme(Sauvegardes.Profil), Sauvegardes.CouleurProfil(Sauvegardes.Profil), e =>
            {
                Sauvegardes.DefinirApparence(Sauvegardes.Profil, e, Sauvegardes.IndiceCouleurProfil(Sauvegardes.Profil));
                RemplirTitre();
            }));
            liste.Add(ChoixCouleur(Sauvegardes.IndiceCouleurProfil(Sauvegardes.Profil), i =>
            {
                Sauvegardes.DefinirApparence(Sauvegardes.Profil, Sauvegardes.Embleme(Sauvegardes.Profil), i);
                RemplirTitre();
            }));

            var teteNouveau = Ui.Ligne();
            teteNouveau.style.justifyContent = Justify.SpaceBetween;
            teteNouveau.style.marginTop = 12;
            teteNouveau.style.marginBottom = 6;
            teteNouveau.Add(Ui.TitreSection(Tr.T("Nouveau profil")));
            teteNouveau.Add(Ui.PetitBouton(Tr.T("Assistant complet"), () =>
            {
                profilsOuverts = false;
                bibliothequeOuverte = false;
                atelier.OuvrirAssistantCompte(nouveauProfil: true);
            }, true));
            liste.Add(teteNouveau);
            var creation = Ui.Ligne();
            creation.style.flexShrink = 0;
            var apercu = Ui.Pastille(emblemeNouveau, 38, Palette.Alpha(Sauvegardes.CouleursProfil[couleurNouvelle], 0.2f), Sauvegardes.CouleursProfil[couleurNouvelle]);
            Ui.Arrondir(apercu, 19);
            apercu.style.marginRight = 8;
            creation.Add(apercu);
            var champ = ChampTexte(nomNouveau);
            champ.textEdition.placeholder = Tr.T("Nom du nouveau profil");
            champ.style.flexBasis = 120;
            champ.RegisterValueChangedCallback(evt => nomNouveau = evt.newValue);
            creation.Add(champ);
            creation.Add(Ui.PetitBouton(Tr.T("Créer"), () =>
            {
                messageProfil = atelier.CreerProfil(champ.value, emblemeNouveau, couleurNouvelle);
                if (messageProfil == null) { profilsOuverts = false; nomNouveau = ""; }
                Rafraichir();
            }, true));
            liste.Add(creation);
            liste.Add(ChoixEmbleme(emblemeNouveau, Sauvegardes.CouleursProfil[couleurNouvelle], e => { emblemeNouveau = e; RemplirTitre(); }));
            liste.Add(ChoixCouleur(couleurNouvelle, i => { couleurNouvelle = i; RemplirTitre(); }));
            if (messageProfil != null) liste.Add(Ui.Avertissement(messageProfil, Palette.Attention));
            return panneau;
        }

        static string nomNouveau = "";

        static VisualElement ChoixEmbleme(string actuel, Color couleur, Action<string> choisir)
        {
            var grille = Ui.Ligne();
            grille.style.flexWrap = Wrap.Wrap;
            grille.style.flexShrink = 0;
            grille.style.marginTop = 5;
            foreach (var e in Pictos.Emblemes)
            {
                string embleme = e;
                bool choisi = embleme == actuel;
                var b = new Button(() => choisir(embleme));
                Ui.Nettoyer(b);
                b.style.width = b.style.height = 40;
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                Ui.Marges(b, 0, 5, 5, 0);
                Ui.Arrondir(b, 20);
                Ui.Douceur(b);
                Color repos = choisi ? Palette.Alpha(couleur, 0.22f) : Ui.FondDiscret;
                b.style.backgroundColor = repos;
                Ui.Border(b, 2, choisi ? couleur : Color.clear);
                b.Add(Pictos.Creer(embleme, 22, choisi ? couleur : Palette.Texte));
                b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
                b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = repos);
                grille.Add(b);
            }
            return grille;
        }

        static VisualElement ChoixCouleur(int actuelle, Action<int> choisir)
        {
            var ligne = Ui.Ligne();
            ligne.style.flexShrink = 0;
            ligne.style.marginTop = 2;
            for (int i = 0; i < Sauvegardes.CouleursProfil.Length; i++)
            {
                int index = i;
                var b = new Button(() => choisir(index));
                Ui.Nettoyer(b);
                b.style.width = b.style.height = 28;
                Ui.Marges(b, 0, 7, 5, 0);
                Ui.Arrondir(b, 14);
                b.style.backgroundColor = Sauvegardes.CouleursProfil[i];
                Ui.Border(b, 3, i == actuelle ? Palette.Texte : Color.clear);
                ligne.Add(b);
            }
            return ligne;
        }

        static string NomProfil(string p) => p == "Joueur" ? Tr.T("Joueur") : p;

        void FocaliserPourManette(VisualElement ecran)
        {
            if (Gamepad.current == null) return;
            ecran.schedule.Execute(() =>
            {
                var premier = ecran.Q<Button>(className: "entree-menu") ?? ecran.Q<Button>();
                premier?.Focus();
            });
        }

        VisualElement CarteSauvegarde(ConfigurationSauvee s)
        {
            var essai = new Configuration();
            Sauvegardes.Appliquer(s, essai);
            var rapport = Diagnostic.Analyser(essai);

            var carte = Ui.Carte(Color.clear);
            carte.style.flexShrink = 0;
            var enTete = Ui.Ligne();
            enTete.style.alignItems = Align.FlexStart;
            var nom = Ui.SansTroncature(Ui.Paragraphe(s.nom, 15, Palette.Texte, true));
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            enTete.Add(nom);
            enTete.Add(Ui.Texte(Tr.Prix(rapport.prixTotal), 16, Palette.OrAccent, true));
            carte.Add(enTete);

            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 5;
            puces.Add(Ui.Puce(essai.Objectif == Objectif.Gamer ? Tr.T("Jeu") : Tr.T("IA"), essai.Objectif == Objectif.IA ? Palette.AccentIA : Palette.Accent));
            if (!rapport.complet) puces.Add(Ui.Puce(Tr.T("incomplet ({0} pièces)", essai.Nombre), Palette.Attention));
            else if (rapport.erreurs > 0) puces.Add(Ui.Puce(Tr.T("ne démarre pas"), Palette.Erreur));
            else puces.Add(Ui.Puce(Tr.T("{0} / 100", rapport.score), Palette.Valide));
            puces.Add(Ui.Puce(s.date, Palette.TexteDoux));
            carte.Add(puces);

            var gpu = essai.Obtenir(Emplacement.CarteGraphique);
            var cpu = essai.Obtenir(Emplacement.Processeur);
            if (cpu != null || gpu != null)
            {
                var resume = Ui.SansTroncature(Ui.Paragraphe((cpu != null ? cpu.genre : Tr.T("sans processeur")) + "  ·  " + (gpu != null ? gpu.genre : Tr.T("sans carte graphique")), 12, Palette.TexteDoux));
                resume.style.marginTop = 2;
                carte.Add(resume);
            }

            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            actions.Add(Ui.PetitBouton(Tr.T("Ouvrir"), () =>
            {
                Sauvegardes.Appliquer(s, atelier.Config);
                atelier.AllerA(EtatJeu.Atelier);
            }, true));
            actions.Add(Ui.Ressort());
            var supprimer = Ui.BoutonPicto("corbeille", null, () =>
            {
                Sauvegardes.Supprimer(s);
                RemplirTitre();
            }, false, 15);
            Ui.Remplissage(supprimer, 8, 6);
            supprimer.tooltip = Tr.T("Supprimer");
            actions.Add(supprimer);
            carte.Add(actions);
            return carte;
        }

        // ------------------------------------------------------------ pause et reglages

        static int ongletPause;
        static bool depuisTitre;

        void RemplirPause()
        {
            ecranPause.Clear();
            ecranPause.style.alignItems = Align.Center;
            ecranPause.style.justifyContent = Justify.Center;

            var panneau = Ui.Panneau();
            panneau.style.width = 1160;
            panneau.style.maxWidth = Length.Percent(92);
            panneau.style.height = Length.Percent(82);
            panneau.style.flexDirection = FlexDirection.Row;
            Ui.Remplissage(panneau, 0, 0);
            panneau.style.overflow = Overflow.Hidden;
            ecranPause.Add(panneau);
            Entrer(panneau, 0f);

            var nav = new VisualElement();
            nav.style.width = 250;
            nav.style.flexShrink = 0;
            nav.style.backgroundColor = Ui.FondRail;
            nav.style.borderRightWidth = 1;
            nav.style.borderRightColor = Ui.Trait;
            Ui.Remplissage(nav, 16, 22);
            panneau.Add(nav);
            var titre = Ui.Texte(depuisTitre ? Tr.T("Réglages") : Tr.T("Menu"), 26, Palette.Texte, true);
            titre.style.marginBottom = 16;
            titre.style.marginLeft = 8;
            nav.Add(titre);
            string[] noms = { Tr.T("Partie"), Tr.T("Son"), Tr.T("Image & Thème"), Tr.T("Confort"), Tr.T("Commandes"), Tr.T("Prix"), Tr.T("Système & MàJ") };
            string[] pictos = { "enregistrer", "son", "theme", "reglages", "clavier", "prix", "telecharger" };
            if (depuisTitre && ongletPause == 0) ongletPause = 1;
            ongletPause = Mathf.Clamp(ongletPause, depuisTitre ? 1 : 0, noms.Length - 1);
            for (int i = depuisTitre ? 1 : 0; i < noms.Length; i++)
            {
                int index = i;
                nav.Add(OngletMenu(pictos[i], noms[i], i == ongletPause, () =>
                {
                    ongletPause = index;
                    RemplirPause();
                }));
            }
            nav.Add(Ui.Ressort());
            if (depuisTitre)
                nav.Add(Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), () => { depuisTitre = false; atelier.AllerA(EtatJeu.Titre); }, true));
            else
            {
                nav.Add(Ui.BoutonPicto("jouer", Tr.T("Reprendre"), () => atelier.AllerA(EtatJeu.Atelier), true));
                if (atelier.DefiCourant != null)
                {
                    var abandon = Ui.BoutonPicto("fermer", Tr.T("Abandonner le défi"), () => atelier.AllerA(EtatJeu.Defis));
                    abandon.style.marginTop = 8;
                    nav.Add(abandon);
                }
                if (atelier.CommandeCourante != null)
                {
                    var quitterCmd = Ui.BoutonPicto("fermer", Tr.T("Quitter la commande"), () => { atelier.QuitterCommande(); atelier.AllerA(EtatJeu.Atelier); });
                    quitterCmd.style.marginTop = 8;
                    nav.Add(quitterCmd);
                }
                var sortie = Ui.BoutonPicto("accueil", Tr.T("Écran titre"), () => atelier.AllerA(EtatJeu.Titre));
                sortie.style.marginTop = 8;
                nav.Add(sortie);
            }

            var zone = new VisualElement();
            zone.style.flexGrow = 1;
            zone.style.flexBasis = 0;
            Ui.Remplissage(zone, 26, 22);
            panneau.Add(zone);
            zone.Add(Ui.Texte(noms[ongletPause], 26, Palette.Texte, true));
            var defilement = Ui.Defilement();
            defilement.style.marginTop = 12;
            defilement.style.flexGrow = 1;
            zone.Add(defilement);
            var contenu = defilement.contentContainer;

            if (ongletPause == 6) { VueMiseAJour.RemplirOngletReglages(contenu, atelier, () => RemplirPause(), OuvrirModaleMaj, OuvrirModaleNouveautes); return; }
            if (ongletPause == 5) { OngletPrix(contenu); return; }
            if (ongletPause != 0) { VueReglages.Ajouter(contenu, atelier, () => RemplirPause(), ongletPause); return; }

            if (atelier.DefiCourant != null)
            {
                contenu.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Tu es en plein défi : {0}.", atelier.DefiCourant.titre), 16, Palette.Texte, true)));
                return;
            }
            if (atelier.CommandeCourante != null)
            {
                contenu.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Tu travailles sur la commande client : {0}.", atelier.CommandeCourante.titre), 16, Palette.OrAccent, true)));
                return;
            }
            var debut = Intertitre(Tr.T("Enregistrer cette configuration"));
            debut.style.marginTop = 0;
            contenu.Add(debut);
            bool vide = atelier.Config.Nombre == 0;
            var bloc = Ui.Ligne();
            var champ = ChampTexte(vide ? "" : Sauvegardes.NomPropose(atelier.Config));
            bloc.Add(champ);
            bloc.Add(Ui.BoutonPicto("enregistrer", Tr.T("Enregistrer"), () =>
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
                var m = Ui.SansTroncature(Ui.Paragraphe(message, 14, vide ? Palette.TexteDoux : Palette.Valide));
                m.style.marginTop = 6;
                contenu.Add(m);
            }
            VueExport.Ajouter(contenu, atelier, () => RemplirPause());
            var rappel = Ui.Texte(Tr.T("Ton montage en cours est gardé automatiquement."), 13, Palette.TexteDoux);
            rappel.style.marginTop = 14;
            contenu.Add(rappel);
        }

        static string messagePrix;

        void OngletPrix(VisualElement contenu)
        {
            int releves = 0, anciens = 0, estimes = 0;
            foreach (var p in Catalogue.Pieces)
            {
                if (p.fiabilite == "ancien") anciens++;
                else if (p.fiabilite == "estime") estimes++;
                else if (p.fiabilite == "releve") releves++;
            }
            contenu.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Chaque pièce du catalogue ({0} produits 2026) est un vrai produit commercial, avec sa référence exacte. Les prix ont été relevés en France le {1}.", Catalogue.Pieces.Count, References.DateEnClair()), 15, Palette.Texte)));
            var chiffres = Ui.Ligne();
            chiffres.style.flexWrap = Wrap.Wrap;
            chiffres.style.marginTop = 10;
            chiffres.Add(Ui.Puce(Tr.T("{0} prix relevés", releves), Palette.Valide));
            if (anciens > 0) chiffres.Add(Ui.Puce(Tr.T("{0} derniers prix connus", anciens), Palette.Attention));
            if (estimes > 0) chiffres.Add(Ui.Puce(Tr.T("{0} prix estimés", estimes), Palette.Attention));
            if (References.PrixJoueur > 0) chiffres.Add(Ui.Puce(Tr.T("{0} prix corrigés par toi", References.PrixJoueur), Palette.Accent));
            contenu.Add(chiffres);
            contenu.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Les prix bougent chaque semaine. Dans la fiche d'une pièce, « Voir les prix en ligne » ouvre une recherche du produit dans ton navigateur."), 14, Palette.TexteDoux)));

            contenu.Add(Intertitre(Tr.T("Mettre les prix à jour toi-même")));
            contenu.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Le jeu peut lire un fichier de prix que tu modifies avec un tableur ou le Bloc-notes : une ligne par pièce, avec son identifiant et son prix. Il se trouve dans tes Documents, dossier « PC Architecte », sous le nom « prix.tsv »."), 14, Palette.Texte)));
            var boutons = Ui.Ligne();
            boutons.style.flexWrap = Wrap.Wrap;
            boutons.style.marginTop = 10;
            var creer = Ui.BoutonPicto("telecharger", Tr.T("Créer mon fichier de prix"), () =>
            {
                try { messagePrix = Tr.T("Fichier prêt : {0}", References.PreparerPrixJoueur()); }
                catch (Exception e) { messagePrix = Tr.T("Impossible d'écrire le fichier : {0}", e.Message); }
                RemplirPause();
            });
            creer.style.marginRight = 8;
            creer.style.marginBottom = 6;
            boutons.Add(creer);
            var ouvrir = Ui.BoutonPicto("lien", Tr.T("Ouvrir le dossier"), () => Application.OpenURL("file:///" + Export.Dossier.Replace('\\', '/')));
            ouvrir.style.marginRight = 8;
            ouvrir.style.marginBottom = 6;
            boutons.Add(ouvrir);
            var relire = Ui.BoutonPicto("retablir", Tr.T("Relire mes prix"), () =>
            {
                References.RelirePrixJoueur();
                messagePrix = References.PrixJoueur > 0 ? Tr.T("{0} prix corrigés d'après ton fichier.", References.PrixJoueur) : Tr.T("Aucun prix différent dans ton fichier : les prix relevés sont utilisés.");
                atelier.RafraichirInterface();
                RemplirPause();
            }, true);
            relire.style.marginBottom = 6;
            boutons.Add(relire);
            contenu.Add(boutons);
            if (messagePrix != null)
            {
                var m = Ui.SansTroncature(Ui.Paragraphe(messagePrix, 14, Palette.Valide, true));
                m.style.marginTop = 6;
                contenu.Add(m);
            }
        }

        static Button OngletMenu(string picto, string nom, bool choisi, Action action)
        {
            var b = new Button(action);
            Ui.Nettoyer(b);
            b.focusable = true;
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.FlexStart;
            var dessin = Pictos.Creer(picto, 18, choisi ? Palette.Accent : Palette.TexteDoux);
            dessin.style.marginRight = 10;
            b.Add(dessin);
            var texte = Ui.Texte(nom, 15, choisi ? Palette.Accent : Palette.Texte, true);
            texte.pickingMode = PickingMode.Ignore;
            b.Add(texte);
            Ui.Remplissage(b, 12, 9);
            b.style.marginBottom = 4;
            Ui.Arrondir(b, 10);
            Ui.Douceur(b);
            Color repos = choisi ? Palette.Alpha(Palette.Accent, 0.14f) : Color.clear;
            b.style.backgroundColor = repos;
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
            b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = repos);
            b.RegisterCallback<FocusInEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
            b.RegisterCallback<FocusOutEvent>(_ => b.style.backgroundColor = repos);
            return b;
        }

        // ------------------------------------------------------------ defis (30 defis + 45 succes filtres)

        void RemplirDefis()
        {
            ecranDefis.Clear();
            ecranDefis.style.paddingLeft = ecranDefis.style.paddingRight = 40;
            ecranDefis.style.paddingTop = ecranDefis.style.paddingBottom = 26;

            var enTete = Ui.Ligne();
            enTete.style.flexShrink = 0;
            enTete.style.marginBottom = 12;
            var pastille = Ui.Pastille("trophee", 58, Palette.Alpha(Palette.OrAccent, 0.16f), Palette.OrAccent);
            pastille.style.marginRight = 16;
            enTete.Add(pastille);
            var titres = new VisualElement();
            titres.style.flexGrow = 1;
            titres.style.flexBasis = 0;
            titres.style.flexShrink = 0;
            var titreDefis = Ui.Texte(Tr.T("Défis ({0})", Defis.Liste.Count), 34, Palette.Texte, true);
            titreDefis.style.marginBottom = 2;
            titres.Add(titreDefis);
            var sousDefis = Ui.SansTroncature(Ui.Paragraphe(Tr.T("{0} étoiles sur {1}. Filtre par catégorie ou enchaîne les paliers.", Sauvegardes.TotalEtoiles, Defis.Liste.Count * 3), 15, Palette.TexteDoux));
            sousDefis.style.flexShrink = 0;
            titres.Add(sousDefis);
            var progres = Ui.Ligne();
            progres.style.width = 440;
            progres.style.maxWidth = Length.Percent(100);
            progres.style.flexShrink = 0;
            progres.style.marginTop = 8;
            var barre = Ui.BarreJauge(Sauvegardes.TotalEtoiles / (float)Mathf.Max(1, Defis.Liste.Count * 3), Palette.OrAccent, Palette.Accent, 8);
            barre.style.flexGrow = 1;
            progres.Add(barre);
            titres.Add(progres);
            enTete.Add(titres);
            enTete.Add(Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), () => atelier.AllerA(EtatJeu.Titre)));
            ecranDefis.Add(enTete);
            Entrer(enTete, 0f);

            // Filtre par categorie de defis
            var cats = new List<string> { Tr.T("Tous") };
            foreach (CategorieDefi c in Enum.GetValues(typeof(CategorieDefi))) cats.Add(Defis.NomCategorie(c));
            var barreFiltres = Ui.OngletsPills(cats.ToArray(), filtreDefi, i => { filtreDefi = i; RemplirDefis(); });
            barreFiltres.style.flexShrink = 0;
            barreFiltres.style.marginBottom = 12;
            ecranDefis.Add(barreFiltres);

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.flexGrow = 1;
            corps.style.flexBasis = 0;
            corps.style.minHeight = 0;
            corps.style.flexShrink = 1;
            ecranDefis.Add(corps);

            // Les defis sur 3 colonnes
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.flexBasis = 0;
            defilement.style.minHeight = 0;
            defilement.style.marginRight = 18;
            corps.Add(defilement);
            var grille = new VisualElement();
            grille.style.flexDirection = FlexDirection.Row;
            grille.style.flexWrap = Wrap.Wrap;
            defilement.contentContainer.Add(grille);
            int affiches = 0;
            for (int i = 0; i < Defis.Liste.Count; i++)
            {
                if (filtreDefi > 0 && Defis.Liste[i].categorie != (CategorieDefi)(filtreDefi - 1)) continue;
                var carte = CarteDefi(i);
                grille.Add(carte);
                Entrer(carte, 0.02f + Mathf.Min(affiches, 12) * 0.02f);
                affiches++;
            }

            // Panneau des 45 succes a droite avec filtre
            var cote = Ui.Panneau();
            cote.style.width = 410;
            cote.style.flexShrink = 0;
            cote.style.minHeight = 0;
            var teteSucces = Ui.Ligne();
            teteSucces.style.flexShrink = 0;
            var etoile = Pictos.Creer("etoile", 19, Palette.OrAccent);
            etoile.style.marginRight = 8;
            teteSucces.Add(etoile);
            teteSucces.Add(Ui.Texte(Tr.T("Succès ({0} / {1})", Sauvegardes.NombreSucces, Succes.Liste.Count), 18, Palette.Texte, true));
            cote.Add(teteSucces);

            var catSucces = new List<string> { Tr.T("Tous") };
            foreach (CategorieSucces cs in Enum.GetValues(typeof(CategorieSucces))) catSucces.Add(Succes.NomCategorie(cs));
            var pillsSucces = Ui.OngletsPills(catSucces.ToArray(), filtreSucces, i => { filtreSucces = i; RemplirDefis(); });
            pillsSucces.style.flexShrink = 0;
            pillsSucces.style.marginTop = 8;
            pillsSucces.style.marginBottom = 8;
            cote.Add(pillsSucces);

            var liste = Ui.Defilement();
            liste.style.flexGrow = 1;
            liste.style.flexBasis = 0;
            liste.style.minHeight = 0;
            liste.style.marginTop = 4;
            cote.Add(liste);
            foreach (var s in Succes.Liste)
            {
                if (filtreSucces > 0 && s.categorie != (CategorieSucces)(filtreSucces - 1)) continue;
                bool obtenu = Sauvegardes.SuccesObtenu(s.id);
                var ligne = Ui.Ligne();
                ligne.style.alignItems = Align.FlexStart;
                ligne.style.marginBottom = 8;
                ligne.style.flexShrink = 0;
                ligne.style.opacity = obtenu ? 1f : 0.6f;
                var icone = Ui.Pastille(Pictos.Existe(s.icone) ? s.icone : "etoile", 28,
                    obtenu ? Palette.Alpha(Palette.OrAccent, 0.18f) : Ui.FondDiscret,
                    obtenu ? Palette.OrAccent : Palette.TexteDoux);
                icone.style.marginRight = 10;
                ligne.Add(icone);
                var textes = Ui.Colonne();
                textes.style.flexGrow = 1;
                textes.style.flexBasis = 0;
                textes.Add(Ui.SansTroncature(Ui.Paragraphe(s.titre, 14, Palette.Texte, true)));
                textes.Add(Ui.SansTroncature(Ui.Paragraphe(s.description, 12, Palette.TexteDoux)));
                ligne.Add(textes);
                liste.contentContainer.Add(ligne);
            }
            corps.Add(cote);
            Entrer(cote, 0.08f);
        }

        VisualElement CarteDefi(int index)
        {
            var defi = Defis.Liste[index];
            bool ouvert = Defis.Ouvert(index);
            int etoiles = Sauvegardes.Etoiles(defi.id);
            Color cCat = Defis.CouleurCategorie(defi.categorie);

            var carte = Ui.CarteVitree(etoiles >= 3 ? Palette.OrAccent : ouvert ? cCat : (Color?)null, ouvert);
            carte.style.width = Length.Percent(32);
            carte.style.minWidth = 240;
            carte.style.marginRight = Length.Percent(1.2f);
            carte.style.marginBottom = 10;
            Ui.Remplissage(carte, 13, 11);
            carte.style.opacity = ouvert ? 1f : 0.56f;

            var enTete = Ui.Ligne();
            enTete.style.alignItems = Align.FlexStart;
            var numero = Ui.Pastille(ouvert ? (defi.objectif == Objectif.Gamer ? "manette" : "ia") : "cadenas", 34,
                Palette.Alpha(etoiles > 0 ? Palette.OrAccent : cCat, 0.15f), etoiles > 0 ? Palette.OrAccent : cCat);
            numero.style.marginRight = 9;
            enTete.Add(numero);
            var titres = new VisualElement();
            titres.style.flexGrow = 1;
            titres.style.flexBasis = 0;
            titres.Add(Ui.TitreSection(Tr.T("Défi {0}", index + 1) + " · " + Defis.NomCategorie(defi.categorie), cCat));
            titres.Add(Ui.SansTroncature(Ui.Paragraphe(defi.titre, 16, Palette.Texte, true)));
            enTete.Add(titres);
            enTete.Add(VueDefi.Etoiles(etoiles, 16));
            carte.Add(enTete);

            var consigne = Ui.SansTroncature(Ui.Paragraphe(defi.consigne, 12, Palette.TexteDoux));
            consigne.style.marginTop = 7;
            consigne.style.minHeight = 46;
            carte.Add(consigne);

            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 5;
            puces.Add(Ui.Puce(defi.objectif == Objectif.Gamer ? Tr.T("PC gamer") : Tr.T("PC pour l'IA"), defi.objectif == Objectif.IA ? Palette.AccentIA : Palette.Accent));
            if (defi.budget > 0) puces.Add(Ui.Puce(Tr.T("budget {0}", Tr.Prix(defi.budget)), Palette.OrAccent));
            if (defi.depart != null && defi.depart.Length > 1) puces.Add(Ui.Puce(Tr.T("montage fourni"), Palette.TexteDoux));
            carte.Add(puces);

            var bas = Ui.Ligne();
            bas.style.marginTop = 8;
            if (ouvert) bas.Add(Ui.BoutonPicto("jouer", etoiles > 0 ? Tr.T("Rejouer") : Tr.T("Relever le défi"), () => atelier.CommencerDefi(defi), etoiles == 0, 14));
            else bas.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Fermé : réussis d'abord le défi précédent."), 12, Palette.Attention, true)));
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
            panneau.style.width = 740;
            panneau.style.maxWidth = Length.Percent(92);
            Ui.Remplissage(panneau, 32, 26);
            panneau.style.alignItems = Align.Center;
            ecranFin.Add(panneau);
            Entrer(panneau, 0f, 24f);

            var trophee = Ui.Pastille("trophee", 80, Palette.Alpha(Palette.OrAccent, 0.16f), Palette.OrAccent);
            Ui.Arrondir(trophee, 40);
            panneau.Add(trophee);
            var bravo = Ui.Texte(Tr.T("Défi réussi"), 40, Palette.OrAccent, true);
            bravo.style.marginTop = 8;
            panneau.Add(bravo);
            var nom = Ui.Texte(defi.titre, 21, Palette.Texte, true);
            nom.style.marginTop = 2;
            nom.style.marginBottom = 12;
            panneau.Add(nom);
            var rangee = VueDefi.Etoiles(etoiles, 58);
            panneau.Add(rangee);
            Entrer(rangee, 0.2f, 0f);

            var rapport = Diagnostic.Analyser(atelier.Config);
            var chiffres = Ui.Texte(Tr.T("Prix : {0}  ·  Aptitude : {1} sur 100", Tr.Prix(rapport.prixTotal), rapport.score), 17, Palette.TexteDoux);
            chiffres.style.marginTop = 12;
            panneau.Add(chiffres);

            var liste = VueDefi.ListeCriteres(criteres, 15);
            liste.style.marginTop = 12;
            liste.style.alignSelf = Align.Stretch;
            panneau.Add(liste);
            if (etoiles < 3)
            {
                var encore = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Il reste des étoiles à gagner : tu peux continuer à améliorer ce PC."), 14, Palette.TexteDoux));
                encore.style.marginTop = 10;
                panneau.Add(encore);
            }

            var boutons = Ui.Ligne();
            boutons.style.marginTop = 20;
            boutons.style.flexWrap = Wrap.Wrap;
            boutons.style.justifyContent = Justify.Center;
            bool suivantExiste = index + 1 < Defis.Liste.Count;
            if (suivantExiste)
            {
                var suivant = Ui.BoutonPicto("fleche-droite", Tr.T("Défi suivant"), () => atelier.CommencerDefi(Defis.Liste[index + 1]), true);
                suivant.style.marginRight = 8;
                boutons.Add(suivant);
            }
            var ameliorer = Ui.BoutonPicto("outil", Tr.T("Améliorer ce PC"), () => atelier.AllerA(EtatJeu.Atelier), !suivantExiste && etoiles < 3);
            ameliorer.style.marginRight = 8;
            boutons.Add(ameliorer);
            boutons.Add(Ui.BoutonPicto("trophee", Tr.T("Tous les défis"), () => atelier.AllerA(EtatJeu.Defis)));
            panneau.Add(boutons);
        }

        // ------------------------------------------------------------ briques

        public static VisualElement PleinEcran(Color fond)
        {
            var e = new VisualElement();
            e.style.position = Position.Absolute;
            e.style.left = e.style.top = e.style.right = e.style.bottom = 0;
            e.style.backgroundColor = fond;
            return e;
        }

        public static Label Intertitre(string contenu)
        {
            var l = Ui.TitreSection(contenu);
            l.style.marginTop = 20;
            l.style.marginBottom = 8;
            return l;
        }

        public static TextField ChampTexte(string valeur)
        {
            var champ = new TextField { value = valeur };
            champ.maxLength = 60;
            champ.style.flexGrow = 1;
            champ.style.flexBasis = 220;
            champ.style.marginLeft = champ.style.marginTop = champ.style.marginBottom = 0;
            champ.style.marginRight = 8;
            champ.style.fontSize = 15;
            var saisie = champ.Q(className: "unity-base-text-field__input");
            if (saisie != null)
            {
                saisie.style.backgroundColor = Ui.FondDiscret;
                saisie.style.color = Palette.Texte;
                Ui.Border(saisie, 1, Ui.Trait);
                Ui.Remplissage(saisie, 10, 6);
                Ui.Arrondir(saisie, 9);
            }
            return champ;
        }
    }
}
