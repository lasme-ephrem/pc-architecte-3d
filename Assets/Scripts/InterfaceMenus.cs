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
        static readonly Color VoileFort = Palette.Alpha(Palette.Ombre, 0.8f);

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
            if (clavier != null && clavier.escapeKey.wasPressedThisFrame)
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
                case EtatJeu.Titre: RemplirTitre(); break;
                case EtatJeu.Pause: RemplirPause(); break;
                case EtatJeu.Defis: RemplirDefis(); break;
                case EtatJeu.Fin: RemplirFin(); break;
            }
        }

        void Montrer(VisualElement ecran, EtatJeu etat) => ecran.style.display = atelier.Etat == etat ? DisplayStyle.Flex : DisplayStyle.None;

        // ------------------------------------------------------------ ecran titre

        void RemplirTitre()
        {
            ecranTitre.Clear();
            ecranTitre.style.flexDirection = FlexDirection.Row;
            ecranTitre.style.alignItems = Align.Center;
            ecranTitre.style.justifyContent = Justify.SpaceBetween;
            ecranTitre.style.paddingLeft = 130;
            ecranTitre.style.paddingRight = 90;

            var gauche = new VisualElement();
            gauche.style.alignItems = Align.FlexStart;
            gauche.style.width = 560;
            ecranTitre.Add(gauche);

            var logo = new Image { image = Resources.Load<Texture2D>("Icone"), scaleMode = ScaleMode.ScaleToFit };
            logo.style.width = logo.style.height = 104;
            logo.style.marginBottom = 14;
            gauche.Add(logo);
            var nom = Ui.Texte("PC Architecte", 84, Palette.Texte, true);
            nom.style.textShadow = new TextShadow { offset = new Vector2(0, 6), blurRadius = 18, color = Palette.Ombre };
            gauche.Add(nom);
            var accroche = Ui.Paragraphe(Tr.T("Monte un ordinateur de 2026, pièce par pièce, et regarde ce qui se passe à l'intérieur."), 22, Palette.Alpha(Palette.Texte, 0.85f));
            accroche.style.marginTop = 6;
            accroche.style.marginBottom = 30;
            gauche.Add(accroche);

            bool enCours = Sauvegardes.MontageEnCours;
            bool premiereFois = !enCours && !Sauvegardes.Reglages.tutorielVu;
            if (enCours)
            {
                int nombre = Sauvegardes.EnCours.pieces.Count;
                gauche.Add(GrosBouton(Tr.T("Continuer le montage ({0} pièces)", nombre), () =>
                {
                    Sauvegardes.Appliquer(Sauvegardes.EnCours, atelier.Config);
                    atelier.AllerA(EtatJeu.Atelier);
                }, true));
            }
            gauche.Add(GrosBouton(Tr.T("Nouveau montage"), () =>
            {
                atelier.Config.Vider();
                atelier.AllerA(EtatJeu.Atelier);
            }, !enCours && !premiereFois));
            gauche.Add(GrosBouton(Tr.T("Premier montage guidé"), () => atelier.CommencerTutoriel(), premiereFois));
            gauche.Add(GrosBouton(Tr.T("Défis ({0} étoiles sur {1})", Sauvegardes.TotalEtoiles, Defis.Liste.Count * 3), () => atelier.AllerA(EtatJeu.Defis), false));
            gauche.Add(GrosBouton(Tr.T("Quitter"), Application.Quit, false));

            // Ouvrir un montage recu sous forme de code de partage
            var ligneCode = Ui.Ligne();
            ligneCode.style.marginTop = 14;
            ligneCode.style.width = 520;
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
            gauche.Add(ligneCode);
            if (!string.IsNullOrEmpty(messageCode))
            {
                var m = Ui.Paragraphe(messageCode, 15, Palette.Attention, true);
                m.style.marginTop = 6;
                gauche.Add(m);
            }

            if (Sauvegardes.Liste.Count > 0)
            {
                var panneau = Ui.Panneau();
                panneau.style.width = 520;
                panneau.style.maxHeight = Length.Percent(78);
                panneau.Add(Ui.Texte(Tr.T("Mes configurations"), 22, Palette.Texte, true));
                var defilement = Ui.Defilement();
                defilement.style.marginTop = 10;
                panneau.Add(defilement);
                foreach (var s in Sauvegardes.Liste) defilement.contentContainer.Add(CarteSauvegarde(s));
                ecranTitre.Add(panneau);
            }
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

        void RemplirPause()
        {
            ecranPause.Clear();
            ecranPause.style.alignItems = Align.Center;
            ecranPause.style.justifyContent = Justify.Center;

            var panneau = Ui.Panneau();
            panneau.style.width = 620;
            panneau.style.maxHeight = Length.Percent(92);
            panneau.style.paddingLeft = panneau.style.paddingRight = 28;
            panneau.style.paddingTop = panneau.style.paddingBottom = 24;
            ecranPause.Add(panneau);

            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Texte(Tr.T("Menu"), 34, Palette.Texte, true));
            enTete.Add(Ui.Bouton(Tr.T("Reprendre"), () => atelier.AllerA(EtatJeu.Atelier), true));
            panneau.Add(enTete);

            var defilement = Ui.Defilement();
            defilement.style.marginTop = 6;
            panneau.Add(defilement);
            var contenu = defilement.contentContainer;

            // Enregistrer la configuration (pas pendant un defi : le montage est celui du defi)
            if (atelier.DefiCourant == null)
            {
                contenu.Add(Intertitre(Tr.T("Enregistrer cette configuration")));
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
            }

            VueReglages.Ajouter(contenu, atelier, () => RemplirPause());

            var sortie = Ui.Ligne();
            sortie.style.marginTop = 22;
            sortie.style.flexWrap = Wrap.Wrap;
            if (atelier.DefiCourant != null)
            {
                var abandon = Ui.Bouton(Tr.T("Abandonner le défi"), () => atelier.AllerA(EtatJeu.Defis));
                abandon.style.marginRight = 8;
                sortie.Add(abandon);
            }
            sortie.Add(Ui.Bouton(Tr.T("Retour à l'écran titre"), () => atelier.AllerA(EtatJeu.Titre)));
            contenu.Add(sortie);
            if (atelier.DefiCourant == null)
            {
                var rappel = Ui.Texte(Tr.T("Ton montage en cours est gardé automatiquement."), 14, Palette.TexteDoux);
                rappel.style.marginTop = 6;
                contenu.Add(rappel);
            }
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
                saisie.style.backgroundColor = Palette.Etabli;
                saisie.style.color = Palette.Texte;
                saisie.style.borderLeftColor = saisie.style.borderRightColor = saisie.style.borderTopColor = saisie.style.borderBottomColor = Palette.Panneau;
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
