using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Ecrans poses par-dessus l'interface de l'atelier : titre, pause, liste des defis, defi reussi,
    // et les deux vues plein ecran de la version 3 (ecran du PC, piece du setup).
    // L'ecran titre montre la scene du jeu en fond, camera en orbite lente.
    public class InterfaceMenus : MonoBehaviour
    {
        const float DureeFondu = 0.3f;

        static InterfaceMenus instance;

        Atelier atelier;
        VisualElement racine, ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup, fondu, fiche;
        VueEcran vueEcran;
        VueSetup vueSetup;
        string messageCode;
        float opaciteFondu = 1f;
        string messagePause;
        EtatJeu dernierEtat = EtatJeu.Titre;
        bool entree = true;     // l'ecran vient de changer : ses elements entrent en scene

        static readonly Color VoileFort = Palette.Alpha(Ui.Encre, 0.9f);

        void Start()
        {
            instance = this;
            atelier = FindAnyObjectByType<Atelier>();
            racine = GetComponent<UIDocument>().rootVisualElement;
            // Tout bouton de l'interface se fait entendre, a la souris comme au clavier : un clic pour la plupart,
            // un son a part pour les onglets, les fermetures et les ajouts (classes posees par Ui).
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
            vueEcran = gameObject.AddComponent<VueEcran>();
            vueSetup = gameObject.AddComponent<VueSetup>();
            Construire();
            atelier.EtatChange += SurChangementEtat;
            atelier.PhotoChange += Rafraichir;
            Setup.Change += () => { if (atelier.Etat == EtatJeu.Titre) Rafraichir(); };
        }

        // Reconstruit les ecrans (changement de langue).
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
            foreach (var e in new[] { ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup, fondu })
                if (e != null) e.RemoveFromHierarchy();
            ecranTitre = PleinEcran(Color.clear);
            ecranPause = PleinEcran(VoileFort);
            ecranDefis = PleinEcran(Palette.Alpha(Ui.Encre, 0.94f));
            ecranFin = PleinEcran(VoileFort);
            ecranPC = PleinEcran(Color.black);
            ecranSetup = PleinEcran(Color.clear);
            ecranSetup.pickingMode = PickingMode.Ignore;
            // Voile sombre qui s'efface a chaque changement d'ecran.
            fondu = PleinEcran(Ui.Encre);
            fondu.pickingMode = PickingMode.Ignore;
            foreach (var e in new[] { ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup, fondu }) racine.Add(e);
            vueEcran.Lier(atelier, ecranPC);
            vueSetup.Lier(atelier, ecranSetup);
            entree = true;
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
            else if (retour && atelier.Etat == EtatJeu.Atelier && atelier.OutilOuvert != Outil.Aucun) { atelier.Ouvrir(Outil.Aucun); retour = false; }
            else if (retour && atelier.Eclatee.Actif && atelier.Etat == EtatJeu.Atelier) { atelier.Eclatee.Quitter(); retour = false; }
            // B de la manette : revenir en arriere dans les menus.
            if (manette != null && manette.buttonEast.wasPressedThisFrame && atelier.Etat != EtatJeu.Atelier && atelier.Etat != EtatJeu.Titre && atelier.Etat != EtatJeu.Fin) retour = true;
            if (retour && !InterfaceAtelier.SaisieEnCours)
            {
                switch (atelier.Etat)
                {
                    case EtatJeu.Atelier: atelier.AllerA(EtatJeu.Pause); break;
                    case EtatJeu.Pause: atelier.AllerA(EtatJeu.Atelier); break;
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
            VueExport.Oublier();
            VueRecap.Oublier();
            entree = atelier.Etat != dernierEtat;
            dernierEtat = atelier.Etat;
            Rafraichir();
        }

        void Rafraichir()
        {
            // Pendant la photo, seule la fiche est a l'ecran.
            if (fiche != null) fiche.RemoveFromHierarchy();
            fiche = null;
            if (atelier.FichePhoto != null)
            {
                foreach (var e in new[] { ecranTitre, ecranPause, ecranDefis, ecranFin, ecranPC, ecranSetup }) e.style.display = DisplayStyle.None;
                fiche = VueExport.Fiche(atelier.FichePhoto, atelier.Config);
                racine.Add(fiche);
                return;
            }
            Montrer(ecranTitre, EtatJeu.Titre);
            Montrer(ecranPause, EtatJeu.Pause);
            Montrer(ecranDefis, EtatJeu.Defis);
            Montrer(ecranFin, EtatJeu.Fin);
            Montrer(ecranPC, EtatJeu.Ecran);
            Montrer(ecranSetup, EtatJeu.Setup);
            vueEcran.Activer(atelier.Etat == EtatJeu.Ecran);
            vueSetup.Activer(atelier.Etat == EtatJeu.Setup);
            switch (atelier.Etat)
            {
                case EtatJeu.Titre: RemplirTitre(); FocaliserPourManette(ecranTitre); break;
                case EtatJeu.Pause: RemplirPause(); FocaliserPourManette(ecranPause); break;
                case EtatJeu.Defis: RemplirDefis(); FocaliserPourManette(ecranDefis); break;
                case EtatJeu.Fin: RemplirFin(); FocaliserPourManette(ecranFin); break;
            }
            entree = false;
        }

        void Montrer(VisualElement ecran, EtatJeu etat) => ecran.style.display = atelier.Etat == etat ? DisplayStyle.Flex : DisplayStyle.None;

        // Fait entrer l'element en scene quand l'ecran vient de s'ouvrir (pas a chaque redessin).
        void Entrer(VisualElement e, float retard)
        {
            if (entree) Ui.Apparaitre(e, retard);
        }

        // ------------------------------------------------------------ ecran titre

        void RemplirTitre()
        {
            ecranTitre.Clear();
            ecranTitre.style.flexDirection = FlexDirection.Row;
            ecranTitre.style.alignItems = Align.Stretch;

            var ombre = new VisualElement { pickingMode = PickingMode.Ignore };
            ombre.style.position = Position.Absolute;
            ombre.style.left = ombre.style.bottom = ombre.style.top = 0;
            ombre.style.width = Length.Percent(74);
            Ui.Voile(ombre, Palette.Alpha(Ui.Encre, 0.995f), 0.39f);
            ecranTitre.Add(ombre);
            var bas = new VisualElement { pickingMode = PickingMode.Ignore };
            bas.style.position = Position.Absolute;
            bas.style.left = bas.style.right = bas.style.bottom = 0;
            bas.style.height = Length.Percent(33);
            Ui.FondDegrade(bas, Palette.Alpha(Ui.Encre, 0), Palette.Alpha(Ui.Encre, 0.98f), true);
            ecranTitre.Add(bas);

            var volet = new VisualElement();
            volet.style.width = 560;
            volet.style.marginLeft = Length.Percent(6);
            volet.style.paddingTop = 42;
            volet.style.paddingBottom = 32;
            ecranTitre.Add(volet);

            var signature = Ui.Ligne();
            signature.Add(Pictos.Creer(Pictos.De(Emplacement.Processeur), 29, Palette.Accent));
            var studio = Ui.Texte(Tr.T("SIMULATEUR DE MONTAGE"), 14, Palette.Accent, true);
            studio.style.letterSpacing = 3.5f;
            studio.style.marginLeft = 12;
            signature.Add(studio);
            volet.Add(signature);
            volet.Add(Ui.Ressort());

            var marque = new VisualElement();
            var logotype = Ui.Ligne();
            var sigle = Ui.Texte("PC", 79, Palette.Accent, true);
            sigle.style.letterSpacing = -2;
            sigle.style.marginRight = 16;
            logotype.Add(sigle);
            var nomJeu = Ui.Texte("ARCHITECTE", 79, Palette.Texte, true);
            nomJeu.style.letterSpacing = -2.7f;
            logotype.Add(nomJeu);
            marque.Add(logotype);
            var accroche = Ui.Texte(Tr.T("Choisis tes pièces. Monte la tour. Lance le premier test."), 20, Palette.TexteDoux);
            accroche.style.marginTop = -6;
            marque.Add(accroche);
            marque.style.marginBottom = 33;
            volet.Add(marque);
            Entrer(marque, 0f);

            bool enCours = Sauvegardes.MontageEnCours;
            bool premiereFois = !enCours && !Sauvegardes.Reglages.tutorielVu;
            float retard = 0.06f;
            VisualElement tuile;
            if (enCours)
            {
                var essai = new Configuration();
                Sauvegardes.Appliquer(Sauvegardes.EnCours, essai);
                var rapport = Diagnostic.Analyser(essai);
                tuile = Tuile("jouer", Tr.T("Continuer le montage"), Tr.T("{0} pièces  ·  {1}", essai.Nombre, Tr.Prix(rapport.prixTotal)) + (rapport.Pret ? "  ·  " + Tr.T("Montage vérifié") : ""), () =>
                {
                    Sauvegardes.Appliquer(Sauvegardes.EnCours, atelier.Config);
                    atelier.AllerA(EtatJeu.Atelier);
                }, true);
                volet.Add(tuile);
                Entrer(tuile, retard); retard += 0.05f;
            }
            if (premiereFois)
            {
                tuile = Tuile("livre", Tr.T("Premier montage guidé"), Tr.T("16 étapes pour monter ton premier PC, pas à pas."), () => atelier.CommencerTutoriel(), true);
                volet.Add(tuile);
                Entrer(tuile, retard); retard += 0.05f;
            }

            var grille = new VisualElement();
            grille.style.flexDirection = FlexDirection.Row;
            grille.style.flexWrap = Wrap.Wrap;
            grille.style.justifyContent = Justify.SpaceBetween;
            volet.Add(grille);
            void Petite(string picto, string titre, string detail, Action action)
            {
                var t = Tuile(picto, titre, detail, action, false);
                t.style.width = Length.Percent(49.15f);
                grille.Add(t);
                Entrer(t, retard); retard += 0.04f;
            }
            Petite("plus", Tr.T("Nouveau montage"), Tr.T("Établi vide, tout le catalogue."), () =>
            {
                atelier.Reinitialiser();
                atelier.AllerA(EtatJeu.Atelier);
            });
            if (!premiereFois) Petite("livre", Tr.T("Montage guidé"), Tr.T("16 étapes, pas à pas."), () => atelier.CommencerTutoriel());
            Petite("trophee", Tr.T("Défis"), Tr.T("{0} étoiles sur {1}", Sauvegardes.TotalEtoiles, Defis.Liste.Count * 3), () => atelier.AllerA(EtatJeu.Defis));
            int setup = Setup.Total();
            Petite("setup", Tr.T("Mon setup"), setup > 0 ? Tr.T("Ta pièce : {0}", Tr.Prix(setup)) : Tr.T("Bureau, chaise, clavier, souris…"), () => atelier.AllerA(EtatJeu.Setup));
            if (premiereFois) Petite("jouer", Tr.T("Explorer le PC exposé"), Tr.T("Tester et modifier cette machine."), ExplorerVitrine);
            var utilitaires = Ui.Ligne();
            utilitaires.style.marginTop = 4;
            void Option(string icone, string texte, Action clic)
            {
                var bouton = Ui.BoutonPicto(icone, texte, clic);
                bouton.style.marginRight = 8;
                utilitaires.Add(bouton);
            }
            Option("reglages", Tr.T("Réglages"), () => { ongletPause = 1; depuisTitre = true; atelier.AllerA(EtatJeu.Pause); });
            Option("allumer", Tr.T("Quitter"), Application.Quit);
            volet.Add(utilitaires);

            volet.Add(Ui.Ressort());

            // Ouvrir un montage recu sous forme de code de partage
            var blocCode = new VisualElement();
            blocCode.style.width = 472;
            blocCode.Add(Ui.TitreSection(Tr.T("Ouvrir un montage partagé")));
            var ligneCode = Ui.Ligne();
            ligneCode.style.marginTop = 6;
            var champ = ChampTexte("");
            champ.textEdition.placeholder = Tr.T("Code de partage (PCA1 ou PCA2)");
            ligneCode.Add(champ);
            ligneCode.Add(Ui.BoutonPicto("fleche-droite", Tr.T("Ouvrir"), () =>
            {
                string erreur = Export.Appliquer(champ.value, atelier.Config);
                if (erreur == null) atelier.AllerA(EtatJeu.Atelier);
                else
                {
                    messageCode = erreur;
                    RemplirTitre();
                }
            }));
            blocCode.Add(ligneCode);
            if (!string.IsNullOrEmpty(messageCode))
            {
                var m = Ui.Paragraphe(messageCode, 14, Palette.Attention, true);
                m.style.marginTop = 6;
                blocCode.Add(m);
            }
            volet.Add(blocCode);
            var version = Ui.Texte(Tr.T("Version {0}  ·  Catalogue du {1}  ·  Prix indicatifs", Application.version, References.DateEnClair()), 13, Palette.Alpha(Palette.TexteDoux, 0.8f));
            version.style.marginTop = 14;
            volet.Add(version);

            ecranTitre.Add(Ui.Ressort());

            var commandes = Ui.Ligne();
            commandes.style.position = Position.Absolute;
            commandes.style.top = 38;
            commandes.style.right = 48;
            var ouvrir = Ui.BoutonPicto("profil", NomProfil(Sauvegardes.Profil), () =>
            {
                bibliothequeOuverte = !bibliothequeOuverte;
                profilsOuverts = false;
                Rafraichir();
            }, bibliothequeOuverte, 20);
            commandes.Add(ouvrir);
            var sauvegardes = Ui.BoutonPicto("enregistrer", Tr.T("Mes configurations") + "   " + Sauvegardes.Liste.Count, () =>
            {
                bibliothequeOuverte = true;
                profilsOuverts = false;
                Rafraichir();
            });
            sauvegardes.style.marginLeft = 8;
            commandes.Add(sauvegardes);
            ecranTitre.Add(commandes);
            if (!bibliothequeOuverte)
            {
                var machine = new VisualElement();
                machine.style.position = Position.Absolute;
                machine.style.right = 48;
                machine.style.bottom = 40;
                machine.style.alignItems = Align.FlexEnd;
                var config = atelier.Vitrine;
                var liste = Ui.Ligne();
                var serie = Ui.Texte(config.Objectif == Objectif.Gamer ? Tr.T("01   /   JEU 4K") : Tr.T("02   /   STATION IA"), 16, Palette.Accent, true);
                serie.style.letterSpacing = 2;
                serie.style.marginRight = 14;
                liste.Add(serie);
                liste.Add(Ui.BoutonPicto("fleche-droite", Tr.T("Changer de PC"), () => { atelier.ChangerVitrine(); RemplirTitre(); }));
                machine.Add(liste);
                var modele = Ui.Texte(config.Obtenir(Emplacement.CarteGraphique).genre, 32, Palette.Texte, true);
                modele.style.marginTop = 6;
                machine.Add(modele);
                machine.Add(Ui.Texte(config.Obtenir(Emplacement.Processeur).genre + "    /    " + config.Obtenir(Emplacement.Memoire).genre, 16, Palette.TexteDoux));
                if (!enCours && !premiereFois)
                {
                    var explorer = Ui.BoutonPicto("jouer", Tr.T("Explorer le PC exposé"), ExplorerVitrine);
                    explorer.style.marginTop = 12;
                    machine.Add(explorer);
                }
                ecranTitre.Add(machine);
                Entrer(machine, 0.2f);
                return;
            }

            var droite = new VisualElement();
            droite.style.width = 470;
            droite.style.flexShrink = 0;
            droite.style.paddingTop = 94;
            droite.style.paddingRight = 48;
            droite.style.paddingBottom = 30;
            ecranTitre.Add(droite);
            var profil = CarteProfil();
            droite.Add(profil);
            Entrer(profil, 0.1f);
            if (profilsOuverts)
            {
                var gestion = PanneauProfils();
                droite.Add(gestion);
            }
            else if (Sauvegardes.Liste.Count > 0)
            {
                var panneau = Ui.Panneau();
                panneau.style.marginTop = 14;
                panneau.style.flexShrink = 1;
                var enTete = Ui.Ligne();
                var picto = Pictos.Creer("enregistrer", 18, Palette.Accent);
                picto.style.marginRight = 8;
                enTete.Add(picto);
                enTete.Add(Ui.Texte(Tr.T("Mes configurations"), 20, Palette.Texte, true));
                panneau.Add(enTete);
                var defilement = Ui.Defilement();
                defilement.style.marginTop = 10;
                panneau.Add(defilement);
                foreach (var s in Sauvegardes.Liste) defilement.contentContainer.Add(CarteSauvegarde(s));
                droite.Add(panneau);
                Entrer(panneau, 0.18f);
            }
        }

        bool bibliothequeOuverte;

        void ExplorerVitrine()
        {
            if (Sauvegardes.MontageEnCours) return;
            Sauvegardes.Appliquer(Sauvegardes.Copier("", atelier.Vitrine), atelier.Config);
            atelier.Selectionner(Emplacement.CarteGraphique);
            atelier.AllerA(EtatJeu.Atelier);
        }

        // Tuile du menu : pictogramme, titre, une ligne d'explication. La tuile principale est en couleur.
        static Button Tuile(string picto, string titre, string detail, Action action, bool principale)
        {
            var b = new Button(action);
            Ui.Nettoyer(b);
            b.AddToClassList("entree-menu");
            b.focusable = true;
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.FlexStart;
            Ui.Remplissage(b, principale ? 18 : 14, principale ? 16 : 12);
            b.style.marginBottom = 10;
            Ui.Arrondir(b, 7);
            Ui.Douceur(b, 0.16f);
            Color repos = principale ? Color.clear : Palette.Alpha(Ui.FondCarte, 0.92f);
            if (principale) Ui.FondDegrade(b, Palette.Accent, Ui.AccentB);
            else b.style.backgroundColor = repos;
            Ui.Border(b, 1, principale ? Color.clear : Ui.Trait);
            Color encre = principale ? Ui.Encre : Palette.Texte;
            var pastille = Ui.Pastille(picto, principale ? 46 : 36, principale ? Palette.Alpha(Ui.Encre, 0.16f) : Palette.Alpha(Palette.Accent, 0.14f), principale ? Ui.Encre : Palette.Accent);
            pastille.style.marginRight = 14;
            b.Add(pastille);
            var textes = new VisualElement();
            textes.pickingMode = PickingMode.Ignore;
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.style.alignItems = Align.FlexStart;
            var nom = Ui.Texte(titre, principale ? 25 : 19, encre, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            var sous = Ui.Paragraphe(detail, principale ? 15 : 13, principale ? Palette.Alpha(Ui.Encre, 0.8f) : Palette.TexteDoux, principale);
            sous.pickingMode = PickingMode.Ignore;
            textes.Add(sous);
            b.Add(textes);
            if (principale) b.Add(Pictos.Creer("fleche-droite", 26, Ui.Encre));
            Action<bool> survol = dessus =>
            {
                b.style.scale = new Scale(dessus ? new Vector3(1.02f, 1.02f, 1f) : Vector3.one);
                if (principale) b.style.unityBackgroundImageTintColor = dessus ? Color.white : new Color(0.92f, 0.92f, 0.92f, 1f);
                else
                {
                    b.style.backgroundColor = dessus ? Ui.FondSurvol : repos;
                    Ui.Border(b, 1, dessus ? Palette.Alpha(Palette.Accent, 0.7f) : Ui.Trait);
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

        // Pastille ronde d'un profil : son embleme sur sa couleur.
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
            var avatar = Avatar(Sauvegardes.Profil, 60);
            avatar.style.marginRight = 14;
            ligne.Add(avatar);
            var textes = new VisualElement();
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.Add(Ui.TitreSection(Tr.T("Profil")));
            textes.Add(Ui.Texte(NomProfil(Sauvegardes.Profil), 24, Palette.Texte, true));
            ligne.Add(textes);
            ligne.Add(Ui.BoutonPicto(profilsOuverts ? "fermer" : "profil", profilsOuverts ? Tr.T("Fermer") : Tr.T("Profils"), () =>
            {
                profilsOuverts = !profilsOuverts;
                messageProfil = null;
                profilASupprimer = null;
                RemplirTitre();
            }, profilsOuverts, 16));
            carte.Add(ligne);
            var st = Sauvegardes.Stats;
            var chiffres = Ui.Ligne();
            chiffres.style.flexWrap = Wrap.Wrap;
            chiffres.style.marginTop = 12;
            void Chiffre(string picto, string valeur, string nom)
            {
                var bloc = new VisualElement();
                bloc.style.flexGrow = 1;
                bloc.style.flexBasis = 0;
                bloc.style.alignItems = Align.Center;
                bloc.Add(Pictos.Creer(picto, 18, Palette.TexteDoux));
                var v = Ui.Texte(valeur, 20, Palette.Texte, true);
                v.style.marginTop = 2;
                bloc.Add(v);
                bloc.Add(Ui.Texte(nom, 11, Palette.TexteDoux));
                chiffres.Add(bloc);
            }
            Chiffre("etoile", Sauvegardes.TotalEtoiles.ToString(), Tr.T("étoiles"));
            Chiffre("trophee", Sauvegardes.NombreSucces + "/" + Succes.Liste.Count, Tr.T("succès"));
            Chiffre("enregistrer", Sauvegardes.NombreConfigurations.ToString(), Tr.T("montages"));
            Chiffre("loupe", st.pannesTrouvees.ToString(), Tr.T("pannes trouvées"));
            carte.Add(chiffres);
            return carte;
        }

        VisualElement PanneauProfils()
        {
            var panneau = Ui.Panneau();
            panneau.style.marginTop = 14;
            panneau.style.flexShrink = 1;
            panneau.Add(Ui.Texte(Tr.T("Changer de profil"), 20, Palette.Texte, true));
            var defilement = Ui.Defilement();
            defilement.style.marginTop = 10;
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
                Ui.Arrondir(l, 12);
                Ui.Border(l, 1, courant ? Palette.Alpha(Palette.Accent, 0.6f) : Ui.Trait);
                var avatar = Avatar(profil, 40);
                avatar.style.marginRight = 10;
                l.Add(avatar);
                var nom = Ui.Texte(NomProfil(profil), 16, Palette.Texte, true);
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

            // Apparence du profil en cours
            var apparence = Ui.TitreSection(Tr.T("Emblème et couleur de « {0} »", NomProfil(Sauvegardes.Profil)));
            Ui.Marges(apparence, 10, 0, 6, 2);
            liste.Add(apparence);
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

            // Nouveau profil : un nom, un embleme, une couleur
            var nouveau = Ui.TitreSection(Tr.T("Nouveau profil"));
            Ui.Marges(nouveau, 14, 0, 6, 2);
            liste.Add(nouveau);
            var creation = Ui.Ligne();
            creation.style.flexShrink = 0;
            var apercu = Ui.Pastille(emblemeNouveau, 40, Palette.Alpha(Sauvegardes.CouleursProfil[couleurNouvelle], 0.2f), Sauvegardes.CouleursProfil[couleurNouvelle]);
            Ui.Arrondir(apercu, 20);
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
            grille.style.marginTop = 6;
            foreach (var e in Pictos.Emblemes)
            {
                string embleme = e;
                bool choisi = embleme == actuel;
                var b = new Button(() => choisir(embleme));
                Ui.Nettoyer(b);
                b.style.width = b.style.height = 44;
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                Ui.Marges(b, 0, 6, 6, 0);
                Ui.Arrondir(b, 22);
                Ui.Douceur(b);
                Color repos = choisi ? Palette.Alpha(couleur, 0.22f) : Ui.FondDiscret;
                b.style.backgroundColor = repos;
                Ui.Border(b, 2, choisi ? couleur : Color.clear);
                b.Add(Pictos.Creer(embleme, 24, choisi ? couleur : Palette.Texte));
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
                b.style.width = b.style.height = 30;
                Ui.Marges(b, 0, 8, 6, 0);
                Ui.Arrondir(b, 15);
                b.style.backgroundColor = Sauvegardes.CouleursProfil[i];
                Ui.Border(b, 3, i == actuelle ? Palette.Texte : Color.clear);
                ligne.Add(b);
            }
            return ligne;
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

        VisualElement CarteSauvegarde(ConfigurationSauvee s)
        {
            // On rejoue le diagnostic sur la configuration enregistree pour afficher sa note du moment.
            var essai = new Configuration();
            Sauvegardes.Appliquer(s, essai);
            var rapport = Diagnostic.Analyser(essai);

            var carte = Ui.Carte(Color.clear);
            carte.style.flexShrink = 0;
            var enTete = Ui.Ligne();
            enTete.style.alignItems = Align.FlexStart;
            var nom = Ui.Paragraphe(s.nom, 16, Palette.Texte, true);
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            enTete.Add(nom);
            enTete.Add(Ui.Texte(Tr.Prix(rapport.prixTotal), 17, Palette.Or, true));
            carte.Add(enTete);

            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 5;
            puces.Add(Ui.Puce(essai.Objectif == Objectif.Gamer ? Tr.T("Jeu") : Tr.T("IA"), Palette.Accent));
            if (!rapport.complet) puces.Add(Ui.Puce(Tr.T("incomplet ({0} pièces)", essai.Nombre), Palette.Attention));
            else if (rapport.erreurs > 0) puces.Add(Ui.Puce(Tr.T("ne démarre pas"), Palette.Erreur));
            else puces.Add(Ui.Puce(Tr.T("{0} / 100", rapport.score), Palette.Valide));
            puces.Add(Ui.Puce(s.date, Palette.TexteDoux));
            carte.Add(puces);

            var gpu = essai.Obtenir(Emplacement.CarteGraphique);
            var cpu = essai.Obtenir(Emplacement.Processeur);
            if (cpu != null || gpu != null)
            {
                var resume = Ui.Paragraphe((cpu != null ? cpu.genre : Tr.T("sans processeur")) + "  ·  " + (gpu != null ? gpu.genre : Tr.T("sans carte graphique")), 13, Palette.TexteDoux);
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
        static bool depuisTitre;    // les reglages ont ete ouverts depuis l'ecran titre : « Retour » y ramene

        void RemplirPause()
        {
            ecranPause.Clear();
            ecranPause.style.alignItems = Align.Center;
            ecranPause.style.justifyContent = Justify.Center;

            var panneau = Ui.Panneau();
            panneau.style.width = 1100;
            panneau.style.height = Length.Percent(76);
            panneau.style.flexDirection = FlexDirection.Row;
            Ui.Remplissage(panneau, 0, 0);
            panneau.style.overflow = Overflow.Hidden;
            ecranPause.Add(panneau);
            Entrer(panneau, 0f);

            // Colonne de navigation : les onglets en haut, les sorties en bas
            var nav = new VisualElement();
            nav.style.width = 270;
            nav.style.flexShrink = 0;
            nav.style.backgroundColor = Palette.Alpha(Ui.Encre, 0.55f);
            nav.style.borderRightWidth = 1;
            nav.style.borderRightColor = Ui.Trait;
            Ui.Remplissage(nav, 18, 24);
            panneau.Add(nav);
            var titre = Ui.Texte(depuisTitre ? Tr.T("Réglages") : Tr.T("Menu"), 30, Palette.Texte, true);
            titre.style.marginBottom = 18;
            titre.style.marginLeft = 8;
            nav.Add(titre);
            string[] noms = { Tr.T("Partie"), Tr.T("Son"), Tr.T("Image"), Tr.T("Confort"), Tr.T("Commandes"), Tr.T("Prix") };
            string[] pictos = { "enregistrer", "son", "image", "reglages", "clavier", "prix" };
            if (depuisTitre && ongletPause == 0) ongletPause = 1;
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
                var sortie = Ui.BoutonPicto("accueil", Tr.T("Écran titre"), () => atelier.AllerA(EtatJeu.Titre));
                sortie.style.marginTop = 8;
                nav.Add(sortie);
            }

            // Contenu de l'onglet choisi
            var zone = new VisualElement();
            zone.style.flexGrow = 1;
            zone.style.flexBasis = 0;
            Ui.Remplissage(zone, 30, 26);
            panneau.Add(zone);
            zone.Add(Ui.Texte(noms[ongletPause], 28, Palette.Texte, true));
            var defilement = Ui.Defilement();
            defilement.style.marginTop = 14;
            defilement.style.flexGrow = 1;
            zone.Add(defilement);
            var contenu = defilement.contentContainer;

            if (ongletPause == 5)
            {
                OngletPrix(contenu);
                return;
            }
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
                var m = Ui.Paragraphe(message, 15, vide ? Palette.TexteDoux : Palette.Valide);
                m.style.marginTop = 6;
                contenu.Add(m);
            }
            VueExport.Ajouter(contenu, atelier, () => RemplirPause());
            var rappel = Ui.Texte(Tr.T("Ton montage en cours est gardé automatiquement."), 14, Palette.TexteDoux);
            rappel.style.marginTop = 16;
            contenu.Add(rappel);
        }

        // Onglet Prix : d'ou viennent les prix, et comment les corriger soi-meme.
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
            contenu.Add(Ui.Paragraphe(Tr.T("Chaque pièce du catalogue est un vrai produit, avec sa référence exacte. Les prix ont été relevés en France le {0}, sur des sites de marchands et des comparateurs de prix.", References.DateEnClair()), 15, Palette.Texte));
            var chiffres = Ui.Ligne();
            chiffres.style.flexWrap = Wrap.Wrap;
            chiffres.style.marginTop = 10;
            chiffres.Add(Ui.Puce(Tr.T("{0} prix relevés", releves), Palette.Valide));
            if (anciens > 0) chiffres.Add(Ui.Puce(Tr.T("{0} derniers prix connus", anciens), Palette.Attention));
            if (estimes > 0) chiffres.Add(Ui.Puce(Tr.T("{0} prix estimés", estimes), Palette.Attention));
            if (References.PrixJoueur > 0) chiffres.Add(Ui.Puce(Tr.T("{0} prix corrigés par toi", References.PrixJoueur), Palette.Accent));
            contenu.Add(chiffres);
            contenu.Add(Ui.Paragraphe(Tr.T("Les prix bougent chaque semaine. Dans la fiche d'une pièce, « Voir les prix en ligne » ouvre une recherche du produit dans ton navigateur."), 14, Palette.TexteDoux));

            contenu.Add(Intertitre(Tr.T("Mettre les prix à jour toi-même")));
            contenu.Add(Ui.Paragraphe(Tr.T("Le jeu peut lire un fichier de prix que tu modifies avec un tableur ou le Bloc-notes : une ligne par pièce, avec son identifiant et son prix. Il se trouve dans tes Documents, dossier « PC Architecte », sous le nom « prix.tsv »."), 14, Palette.Texte));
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
                var m = Ui.Paragraphe(messagePrix, 14, Palette.Valide, true);
                m.style.marginTop = 6;
                contenu.Add(m);
            }
        }

        // Onglet de la colonne de navigation : pictogramme et nom, teinte de bleu quand il est choisi.
        static Button OngletMenu(string picto, string nom, bool choisi, Action action)
        {
            var b = new Button(action);
            Ui.Nettoyer(b);
            b.focusable = true;
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.FlexStart;
            var dessin = Pictos.Creer(picto, 19, choisi ? Palette.Accent : Palette.TexteDoux);
            dessin.style.marginRight = 12;
            b.Add(dessin);
            var texte = Ui.Texte(nom, 17, choisi ? Palette.Accent : Palette.Texte, true);
            texte.pickingMode = PickingMode.Ignore;
            b.Add(texte);
            Ui.Remplissage(b, 12, 10);
            b.style.marginBottom = 4;
            Ui.Arrondir(b, 11);
            Ui.Douceur(b);
            Color repos = choisi ? Palette.Alpha(Palette.Accent, 0.14f) : Color.clear;
            b.style.backgroundColor = repos;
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
            ecranDefis.style.paddingLeft = ecranDefis.style.paddingRight = 56;
            ecranDefis.style.paddingTop = ecranDefis.style.paddingBottom = 36;

            var enTete = Ui.Ligne();
            enTete.style.marginBottom = 18;
            var pastille = Ui.Pastille("trophee", 64, Palette.Alpha(Palette.Or, 0.16f), Palette.Or);
            pastille.style.marginRight = 18;
            enTete.Add(pastille);
            var titres = new VisualElement();
            titres.Add(Ui.Texte(Tr.T("Défis"), 40, Palette.Texte, true));
            titres.Add(Ui.Texte(Tr.T("{0} étoiles sur {1}. Réussir un défi ouvre le suivant.", Sauvegardes.TotalEtoiles, Defis.Liste.Count * 3), 16, Palette.TexteDoux));
            var progres = Ui.Ligne();
            progres.style.width = 460;
            progres.style.marginTop = 8;
            var plein = Ui.Jauge(progres, 8);
            plein.style.width = Length.Percent(100f * Sauvegardes.TotalEtoiles / Mathf.Max(1, Defis.Liste.Count * 3));
            plein.style.backgroundColor = Palette.Or;
            titres.Add(progres);
            enTete.Add(titres);
            enTete.Add(Ui.Ressort());
            enTete.Add(Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), () => atelier.AllerA(EtatJeu.Titre)));
            ecranDefis.Add(enTete);
            Entrer(enTete, 0f);

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.flexGrow = 1;
            corps.style.flexShrink = 1;
            ecranDefis.Add(corps);

            // Les defis, sur trois colonnes
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.flexBasis = 0;
            defilement.style.marginRight = 22;
            corps.Add(defilement);
            var grille = new VisualElement();
            grille.style.flexDirection = FlexDirection.Row;
            grille.style.flexWrap = Wrap.Wrap;
            defilement.contentContainer.Add(grille);
            for (int i = 0; i < Defis.Liste.Count; i++)
            {
                var carte = CarteDefi(i);
                grille.Add(carte);
                Entrer(carte, 0.04f + i * 0.025f);
            }

            // Succes
            var cote = Ui.Panneau();
            cote.style.width = 420;
            var teteSucces = Ui.Ligne();
            var etoile = Pictos.Creer("etoile", 20, Palette.Or);
            etoile.style.marginRight = 8;
            teteSucces.Add(etoile);
            teteSucces.Add(Ui.Texte(Tr.T("Succès ({0} sur {1})", Sauvegardes.NombreSucces, Succes.Liste.Count), 20, Palette.Texte, true));
            cote.Add(teteSucces);
            var liste = Ui.Defilement();
            liste.style.marginTop = 10;
            cote.Add(liste);
            foreach (var s in Succes.Liste)
            {
                bool obtenu = Sauvegardes.SuccesObtenu(s.id);
                var ligne = Ui.Ligne();
                ligne.style.alignItems = Align.FlexStart;
                ligne.style.marginBottom = 9;
                ligne.style.flexShrink = 0;
                ligne.style.opacity = obtenu ? 1f : 0.62f;
                var marque = Ui.Etoile(obtenu, 22);
                marque.style.marginRight = 10;
                ligne.Add(marque);
                var textes = Ui.Colonne();
                textes.style.flexGrow = 1;
                textes.style.flexBasis = 0;
                textes.Add(Ui.Paragraphe(s.titre, 15, Palette.Texte, true));
                textes.Add(Ui.Paragraphe(s.description, 13, Palette.TexteDoux));
                ligne.Add(textes);
                liste.contentContainer.Add(ligne);
            }
            corps.Add(cote);
            Entrer(cote, 0.1f);
        }

        VisualElement CarteDefi(int index)
        {
            var defi = Defis.Liste[index];
            bool ouvert = Defis.Ouvert(index);
            int etoiles = Sauvegardes.Etoiles(defi.id);

            var carte = Ui.Carte(Color.clear);
            carte.style.width = Length.Percent(32);
            carte.style.marginRight = Length.Percent(1.3f);
            carte.style.marginBottom = 12;
            Ui.Remplissage(carte, 14, 12);
            carte.style.backgroundColor = Ui.FondPlein;
            Ui.Border(carte, 1, etoiles >= 3 ? Palette.Alpha(Palette.Or, 0.7f) : ouvert && etoiles == 0 ? Palette.Alpha(Palette.Accent, 0.6f) : Ui.Trait);
            carte.style.opacity = ouvert ? 1f : 0.55f;
            if (ouvert) Ui.Elan(carte, 1.015f);

            var enTete = Ui.Ligne();
            enTete.style.alignItems = Align.FlexStart;
            var numero = Ui.Pastille(ouvert ? (defi.objectif == Objectif.Gamer ? "manette" : "ia") : "cadenas", 38, Palette.Alpha(etoiles > 0 ? Palette.Or : Palette.Accent, 0.14f), etoiles > 0 ? Palette.Or : Palette.Accent);
            numero.style.marginRight = 10;
            enTete.Add(numero);
            var titres = new VisualElement();
            titres.style.flexGrow = 1;
            titres.style.flexBasis = 0;
            titres.Add(Ui.TitreSection(Tr.T("Défi {0}", index + 1)));
            titres.Add(Ui.Paragraphe(defi.titre, 18, Palette.Texte, true));
            enTete.Add(titres);
            enTete.Add(VueDefi.Etoiles(etoiles, 18));
            carte.Add(enTete);
            var consigne = Ui.Paragraphe(defi.consigne, 13, Palette.TexteDoux);
            consigne.style.marginTop = 8;
            consigne.style.minHeight = 54;
            carte.Add(consigne);
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 6;
            puces.Add(Ui.Puce(defi.objectif == Objectif.Gamer ? Tr.T("PC gamer") : Tr.T("PC pour l'IA"), Palette.Accent));
            if (defi.budget > 0) puces.Add(Ui.Puce(Tr.T("budget {0}", Tr.Prix(defi.budget)), Palette.Or));
            if (defi.depart != null && defi.depart.Length > 1) puces.Add(Ui.Puce(Tr.T("montage fourni"), Palette.TexteDoux));
            carte.Add(puces);

            var bas = Ui.Ligne();
            bas.style.marginTop = 8;
            if (ouvert) bas.Add(Ui.BoutonPicto("jouer", etoiles > 0 ? Tr.T("Rejouer") : Tr.T("Relever le défi"), () => atelier.CommencerDefi(defi), etoiles == 0, 15));
            else bas.Add(Ui.Texte(Tr.T("Fermé : réussis d'abord le défi {0}.", index), 13, Palette.Attention, true));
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
            Ui.Remplissage(panneau, 34, 30);
            panneau.style.alignItems = Align.Center;
            ecranFin.Add(panneau);
            Entrer(panneau, 0f, 26f);

            var trophee = Ui.Pastille("trophee", 84, Palette.Alpha(Palette.Or, 0.16f), Palette.Or);
            Ui.Arrondir(trophee, 42);
            panneau.Add(trophee);
            var bravo = Ui.Texte(Tr.T("Défi réussi"), 44, Palette.Or, true);
            bravo.style.marginTop = 10;
            panneau.Add(bravo);
            var nom = Ui.Texte(defi.titre, 22, Palette.Texte, true);
            nom.style.marginTop = 2;
            nom.style.marginBottom = 14;
            panneau.Add(nom);
            var rangee = VueDefi.Etoiles(etoiles, 64);
            panneau.Add(rangee);
            Entrer(rangee, 0.25f, 0f);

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

        void Entrer(VisualElement e, float retard, float decalage)
        {
            if (entree) Ui.Apparaitre(e, retard, decalage);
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
            l.style.marginTop = 22;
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
                Ui.Border(saisie, 1, Ui.Trait);
                Ui.Remplissage(saisie, 10, 7);
                Ui.Arrondir(saisie, 10);
            }
            return champ;
        }
    }
}
