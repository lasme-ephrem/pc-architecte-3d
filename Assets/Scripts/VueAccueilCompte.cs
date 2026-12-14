using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Assistant de bienvenue et de creation du compte / Passeport d'Architecte (EtatJeu.AccueilCompte).
    // Se lance automatiquement a la toute premiere ouverture du jeu, et reste accessible ensuite
    // depuis les Reglages ou le tiroir Profils pour creer un nouveau compte guide.
    public class VueAccueilCompte : MonoBehaviour
    {
        Atelier atelier;
        VisualElement racine;
        bool actif;
        bool modeNouveauProfil;

        int etape; // 0 = Ambiance (Langue, Theme, Son), 1 = Identite (Pseudo, Specialite, Embleme, Couleur), 2 = Depart
        string pseudo = "";
        string embleme = "fusee";
        int couleurIndex;
        int specialiteIndex;
        string langueChoisie = "fr";
        ThemeUi themeChoisi = ThemeUi.AtelierSombre;
        int paletteSonsChoisie;
        string messageErreur;

        // Palettes mises en avant lors de l'accueil (Atelier refondu par defaut, Aurore Boreale, Brise d'Ete, Bibliotheque & Bois)
        static readonly int[] PalettesVedettes = { 0, 10, 11, 13 };

        public void Lier(Atelier a, VisualElement conteneur)
        {
            atelier = a;
            racine = conteneur;
        }

        public void Preparer(bool nouveauProfil)
        {
            modeNouveauProfil = nouveauProfil;
            etape = nouveauProfil ? 1 : 0;
            messageErreur = null;
            langueChoisie = Sauvegardes.Reglages.langue == "en" ? "en" : "fr";
            themeChoisi = Palette.ThemeActuel;
            paletteSonsChoisie = Sons.Palette;
            embleme = Pictos.Emblemes[nouveauProfil ? (Sauvegardes.Profils.Count % Pictos.Emblemes.Length) : 0];
            couleurIndex = nouveauProfil ? (Sauvegardes.Profils.Count % Sauvegardes.CouleursProfil.Length) : 0;
            specialiteIndex = 0;

            if (!nouveauProfil)
            {
                string suggestion = ProposerPseudoSysteme();
                pseudo = suggestion;
            }
            else
            {
                pseudo = "";
            }
        }

        public void Activer(bool oui)
        {
            actif = oui;
            if (racine == null) return;
            racine.style.display = oui ? DisplayStyle.Flex : DisplayStyle.None;
            if (oui) Redessiner();
        }

        public void ChoisirEtapePourCapture(int index)
        {
            etape = Mathf.Clamp(index, 0, 2);
            if (string.IsNullOrWhiteSpace(pseudo)) pseudo = "Architecte";
            Redessiner();
        }

        static string ProposerPseudoSysteme()
        {
            try
            {
                string u = (Environment.UserName ?? "").Trim();
                if (u.Length >= 2 && u.Length <= 20 && !string.Equals(u, "User", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(u, "Admin", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(u, "Administrator", StringComparison.OrdinalIgnoreCase))
                {
                    return char.ToUpperInvariant(u[0]) + u.Substring(1);
                }
            }
            catch { }
            return "";
        }

        public void Redessiner()
        {
            if (racine == null || !actif) return;
            racine.Clear();
            racine.style.alignItems = Align.Center;
            racine.style.justifyContent = Justify.Center;
            Ui.Remplissage(racine, 24, 20);

            var carte = Ui.CarteVitree(Palette.Accent);
            carte.style.width = 960;
            carte.style.maxWidth = Length.Percent(94);
            carte.style.maxHeight = Length.Percent(92);
            Ui.Remplissage(carte, 30, 24);
            Ui.Arrondir(carte, 18);
            racine.Add(carte);

            // ---- En-tete : Badge + Stepper 3 etapes
            var tete = Ui.Ligne();
            tete.style.justifyContent = Justify.SpaceBetween;
            tete.style.marginBottom = 16;

            var gaucheTete = Ui.Ligne();
            var badgeTex = Ui.ChargerVisuel("badge_architecte");
            if (badgeTex != null)
            {
                var crest = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                crest.style.width = crest.style.height = 42;
                crest.style.marginRight = 12;
                Ui.Arrondir(crest, 10);
                Ui.Border(crest, 1, Palette.Alpha(Palette.Accent, 0.5f));
                gaucheTete.Add(crest);
            }
            var titres = Ui.Colonne();
            titres.Add(Ui.TitreSection(modeNouveauProfil ? Tr.T("NOUVEAU COMPTE ARCHITECTE") : Tr.T("BIENVENUE DANS PC ARCHITECTE"), Palette.Accent));
            string titreEtape = etape == 0 ? Tr.T("Personnalise ton atelier")
                              : etape == 1 ? Tr.T("Crée ton Passeport d'Architecte")
                              : Tr.T("Ton atelier est prêt, {0} !", string.IsNullOrWhiteSpace(pseudo) ? Tr.T("Architecte") : pseudo.Trim());
            titres.Add(Ui.Texte(titreEtape, 26, Palette.Texte, true));
            gaucheTete.Add(titres);
            tete.Add(gaucheTete);

            // Stepper 3 pastilles
            var stepper = Ui.Ligne();
            string[] nomsEtapes = { Tr.T("1. Ambiance"), Tr.T("2. Passeport"), Tr.T("3. Départ") };
            for (int i = 0; i < 3; i++)
            {
                bool active = i == etape;
                bool faite = i < etape;
                var pill = Ui.Badge(nomsEtapes[i], active ? Palette.Accent : faite ? Palette.Valide : Palette.TexteDoux);
                pill.style.marginLeft = 6;
                if (active) Ui.Border(pill, 1, Palette.Accent);
                stepper.Add(pill);
            }
            tete.Add(stepper);
            carte.Add(tete);

            // ---- Contenu scrollable de l'etape active
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.flexShrink = 1;
            carte.Add(defilement);
            var corps = defilement.contentContainer;

            if (etape == 0) RemplirEtapeAmbiance(corps);
            else if (etape == 1) RemplirEtapeIdentite(corps);
            else RemplirEtapeDepart(corps);

            // ---- Pied de navigation
            var pied = Ui.Ligne();
            pied.style.marginTop = 18;
            pied.style.paddingTop = 14;
            pied.style.borderTopWidth = 1;
            pied.style.borderTopColor = Ui.Trait;
            pied.style.justifyContent = Justify.SpaceBetween;
            carte.Add(pied);

            if (etape == 0)
            {
                var passer = Ui.PetitBouton(Tr.T("Passer pour l'instant"), () =>
                {
                    Sauvegardes.IgnorerCreationCompte();
                    atelier.AllerA(EtatJeu.Titre);
                });
                pied.Add(passer);
                pied.Add(Ui.BoutonPicto("fleche-droite", Tr.T("Créer mon compte"), () => { etape = 1; Redessiner(); }, true, 16));
            }
            else if (etape == 1)
            {
                var gauchePied = Ui.Ligne();
                if (!modeNouveauProfil)
                {
                    var retour = Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), () => { etape = 0; messageErreur = null; Redessiner(); }, false, 15);
                    retour.style.marginRight = 8;
                    gauchePied.Add(retour);
                    gauchePied.Add(Ui.PetitBouton(Tr.T("Passer"), () =>
                    {
                        Sauvegardes.IgnorerCreationCompte();
                        atelier.AllerA(EtatJeu.Titre);
                    }));
                }
                else
                {
                    gauchePied.Add(Ui.BoutonPicto("fermer", Tr.T("Annuler"), () => atelier.AllerA(EtatJeu.Titre), false, 15));
                }
                pied.Add(gauchePied);
                pied.Add(Ui.BoutonPicto("valide", Tr.T("Valider mon passeport"), ValiderEtapeIdentite, true, 16));
            }
            else
            {
                pied.Add(Ui.BoutonPicto("fleche-gauche", Tr.T("Modifier mon passeport"), () => { etape = 1; Redessiner(); }, false, 15));
                pied.Add(Ui.Texte(Tr.T("Tu pourras changer tous ces réglages à tout moment dans Profils ou Réglages."), 12, Palette.TexteDoux));
            }
        }

        // ------------------------------------------------------------ Etape 0 : Langue, Theme, Ambiance sonore

        void RemplirEtapeAmbiance(VisualElement corps)
        {
            var intro = Ui.SansTroncature(Ui.Paragraphe(
                Tr.T("Avant de poser ton premier boîtier, règle la langue, le style visuel et l'ambiance sonore de ton atelier. Tout s'applique en direct !"),
                14, Palette.TexteDoux));
            intro.style.marginBottom = 14;
            corps.Add(intro);

            // Langue
            var blocLangue = Ui.Carte(Color.clear);
            blocLangue.style.flexDirection = FlexDirection.Row;
            blocLangue.style.alignItems = Align.Center;
            blocLangue.style.justifyContent = Justify.SpaceBetween;
            blocLangue.style.marginBottom = 10;
            var lblLangue = Ui.Colonne();
            lblLangue.Add(Ui.Texte(Tr.T("Langue de l'interface"), 15, Palette.Texte, true));
            lblLangue.Add(Ui.Texte(Tr.T("Tout le jeu, le catalogue et le Guide sont bilingues FR / EN."), 12, Palette.TexteDoux));
            blocLangue.Add(lblLangue);
            blocLangue.Add(Ui.Onglets(new[] { "Français", "English" }, langueChoisie == "en" ? 1 : 0, i =>
            {
                langueChoisie = i == 1 ? "en" : "fr";
                Reglages.ChoisirLangue(langueChoisie);
                atelier.LangueChangee();
                Redessiner();
            }));
            corps.Add(blocLangue);

            // 4 Themes visuels en direct
            var blocTheme = Ui.Carte(Color.clear);
            blocTheme.style.marginBottom = 10;
            var teteTheme = Ui.Ligne();
            teteTheme.style.marginBottom = 8;
            teteTheme.Add(Ui.Texte(Tr.T("Thème visuel de l'atelier"), 15, Palette.Texte, true));
            teteTheme.Add(Ui.Ressort());
            teteTheme.Add(Ui.Badge(Palette.NomTheme(themeChoisi), Palette.Accent));
            blocTheme.Add(teteTheme);
            var options = new List<OptionVisuelle>();
            foreach (ThemeUi t in Enum.GetValues(typeof(ThemeUi)))
            {
                options.Add(new OptionVisuelle
                {
                    titre = Palette.NomTheme(t),
                    sousTitre = Palette.DescriptionTheme(t),
                    badge = t == themeChoisi ? Tr.T("Actif") : "",
                    picto = "theme",
                    couleurFond = Palette.ApercuThemeFond(t),
                    couleurAccent = Palette.ApercuThemeAccent(t)
                });
            }
            blocTheme.Add(Ui.SelecteurVisuel(options, (int)themeChoisi, i =>
            {
                themeChoisi = (ThemeUi)i;
                Reglages.ChoisirTheme(themeChoisi);
                Redessiner();
            }, 195));
            corps.Add(blocTheme);

            // 4 Ambiances sonores vedettes
            var blocSon = Ui.Carte(Color.clear);
            var teteSon = Ui.Ligne();
            teteSon.style.marginBottom = 8;
            teteSon.Add(Ui.Texte(Tr.T("Ambiance musicale ({0} palettes dans Réglages)", Sons.Palettes.Length), 15, Palette.Texte, true));
            blocSon.Add(teteSon);
            var ligneSons = Ui.Ligne();
            ligneSons.style.flexWrap = Wrap.Wrap;
            ligneSons.style.justifyContent = Justify.SpaceBetween;
            var sons = atelier != null ? atelier.Sons : null;
            for (int k = 0; k < PalettesVedettes.Length; k++)
            {
                int idxPalette = PalettesVedettes[k];
                bool choisie = paletteSonsChoisie == idxPalette;
                var b = new Button(() =>
                {
                    paletteSonsChoisie = idxPalette;
                    if (sons != null)
                    {
                        sons.ChoisirPalette(idxPalette);
                        sons.Clic();
                    }
                    Redessiner();
                });
                Ui.Nettoyer(b);
                b.style.width = Length.Percent(24.2f);
                b.style.flexDirection = FlexDirection.Column;
                b.style.alignItems = Align.FlexStart;
                Ui.Remplissage(b, 10, 9);
                Ui.Arrondir(b, 10);
                b.style.backgroundColor = choisie ? Palette.Alpha(Palette.Accent, 0.16f) : Ui.FondDiscret;
                Ui.Border(b, choisie ? 2 : 1, choisie ? Palette.Accent : Ui.Trait);
                b.Add(Ui.Texte(Tr.T(Sons.Palettes[idxPalette]), 14, choisie ? Palette.Accent : Palette.Texte, true));
                var desc = Ui.SansTroncature(Ui.Paragraphe(Tr.T(Sons.Descriptions[idxPalette]), 11, Palette.TexteDoux));
                desc.style.marginTop = 3;
                b.Add(desc);
                ligneSons.Add(b);
            }
            blocSon.Add(ligneSons);
            corps.Add(blocSon);
        }

        // ------------------------------------------------------------ Etape 1 : Pseudo, Specialite, Embleme, Couleur + Apercu Passeport

        void RemplirEtapeIdentite(VisualElement corps)
        {
            var rangee = Ui.Ligne();
            rangee.style.alignItems = Align.FlexStart;
            corps.Add(rangee);

            // Colonne gauche : formulaire
            var gauche = Ui.Colonne();
            gauche.style.flexGrow = 1;
            gauche.style.flexBasis = 0;
            gauche.style.marginRight = 22;
            rangee.Add(gauche);

            gauche.Add(Ui.TitreSection(Tr.T("Ton nom ou pseudo d'Architecte")));
            var champ = InterfaceMenus.ChampTexte(pseudo);
            champ.maxLength = 24;
            champ.style.marginTop = 6;
            champ.style.marginRight = 0;
            champ.style.flexGrow = 0;
            champ.style.flexBasis = StyleKeyword.Auto;
            champ.style.height = 42;
            champ.textEdition.placeholder = Tr.T("Ex. Alex, Nova, Architecte...");
            champ.RegisterValueChangedCallback(evt =>
            {
                pseudo = evt.newValue;
                messageErreur = null;
                MettreAJourApercuPseudo();
            });
            gauche.Add(champ);
            if (!string.IsNullOrEmpty(messageErreur))
            {
                var err = Ui.Avertissement(messageErreur, Palette.Attention);
                err.style.marginTop = 8;
                gauche.Add(err);
            }

            // Specialite d'atelier
            var titreSpec = Ui.TitreSection(Tr.T("Ta spécialité principale"));
            titreSpec.style.marginTop = 14;
            gauche.Add(titreSpec);
            var grilleSpec = Ui.Ligne();
            grilleSpec.style.flexWrap = Wrap.Wrap;
            grilleSpec.style.marginTop = 6;
            for (int i = 0; i < Sauvegardes.Specialites.Length; i++)
            {
                int idx = i;
                bool act = i == specialiteIndex;
                var b = Ui.PetitBouton(Tr.T(Sauvegardes.Specialites[i]), () => { specialiteIndex = idx; Redessiner(); }, act);
                b.style.marginRight = 6;
                b.style.marginBottom = 6;
                grilleSpec.Add(b);
            }
            gauche.Add(grilleSpec);

            // Embleme
            var titreEmb = Ui.TitreSection(Tr.T("Emblème & couleur signature"));
            titreEmb.style.marginTop = 10;
            gauche.Add(titreEmb);

            Color cActuelle = Sauvegardes.CouleursProfil[Mathf.Clamp(couleurIndex, 0, Sauvegardes.CouleursProfil.Length - 1)];
            var grilleEmb = Ui.Ligne();
            grilleEmb.style.flexWrap = Wrap.Wrap;
            grilleEmb.style.marginTop = 6;
            foreach (var e in Pictos.Emblemes)
            {
                string emb = e;
                bool choisi = emb == embleme;
                var b = new Button(() => { embleme = emb; Redessiner(); });
                Ui.Nettoyer(b);
                b.style.width = b.style.height = 40;
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                Ui.Marges(b, 0, 6, 6, 0);
                Ui.Arrondir(b, 20);
                b.style.backgroundColor = choisi ? Palette.Alpha(cActuelle, 0.24f) : Ui.FondDiscret;
                Ui.Border(b, 2, choisi ? cActuelle : Color.clear);
                b.Add(Pictos.Creer(emb, 22, choisi ? cActuelle : Palette.Texte));
                grilleEmb.Add(b);
            }
            gauche.Add(grilleEmb);

            var ligneCoul = Ui.Ligne();
            ligneCoul.style.marginTop = 6;
            for (int i = 0; i < Sauvegardes.CouleursProfil.Length; i++)
            {
                int idx = i;
                var b = new Button(() => { couleurIndex = idx; Redessiner(); });
                Ui.Nettoyer(b);
                b.style.width = b.style.height = 30;
                Ui.Marges(b, 0, 8, 4, 0);
                Ui.Arrondir(b, 15);
                b.style.backgroundColor = Sauvegardes.CouleursProfil[i];
                Ui.Border(b, 3, i == couleurIndex ? Palette.Texte : Color.clear);
                ligneCoul.Add(b);
            }
            gauche.Add(ligneCoul);

            // Colonne droite : Apercu en direct du Passeport d'Architecte
            var droite = Ui.CarteVitree(cActuelle);
            droite.style.width = 330;
            droite.style.flexShrink = 0;
            Ui.Remplissage(droite, 20, 18);
            droite.style.alignItems = Align.Center;
            rangee.Add(droite);

            var titrePasseport = Ui.TitreSection(Tr.T("PASSEPORT D'ARCHITECTE"), cActuelle);
            titrePasseport.style.letterSpacing = 2.2f;
            droite.Add(titrePasseport);

            var avatar = Ui.Pastille(embleme, 84, Palette.Alpha(cActuelle, 0.22f), cActuelle);
            Ui.Arrondir(avatar, 42);
            Ui.Border(avatar, 2.5f, cActuelle);
            avatar.style.marginTop = 14;
            avatar.style.marginBottom = 12;
            droite.Add(avatar);

            apercuNom = Ui.Texte(string.IsNullOrWhiteSpace(pseudo) ? Tr.T("Ton pseudo") : pseudo.Trim(), 24, Palette.Texte, true);
            apercuNom.style.unityTextAlign = TextAnchor.MiddleCenter;
            droite.Add(apercuNom);

            var pilSpec = Ui.Pilule(Tr.T(Sauvegardes.Specialites[specialiteIndex]), cActuelle, "processeur");
            pilSpec.style.marginTop = 8;
            droite.Add(pilSpec);

            var sep = Ui.Separateur();
            sep.style.alignSelf = Align.Stretch;
            sep.style.marginTop = 14;
            sep.style.marginBottom = 10;
            droite.Add(sep);

            var rang = Carriere.RangPourXp(0);
            droite.Add(Ui.Texte(rang.titre + "  ·  0 XP", 13, Palette.OrAccent, true));
            var date = Ui.Texte(Tr.T("Membre depuis le {0}", DateTime.Now.ToString("dd/MM/yyyy")), 12, Palette.TexteDoux);
            date.style.marginTop = 4;
            droite.Add(date);

            var info = Ui.SansTroncature(Ui.Paragraphe(
                Tr.T("Profil sauvegardé localement sur ton PC : tes configurations, étoiles, succès et réglages te suivent à chaque session."),
                11, Palette.TexteDoux));
            info.style.unityTextAlign = TextAnchor.MiddleCenter;
            info.style.marginTop = 12;
            droite.Add(info);
        }

        Label apercuNom;

        void MettreAJourApercuPseudo()
        {
            if (apercuNom != null)
                apercuNom.text = string.IsNullOrWhiteSpace(pseudo) ? Tr.T("Ton pseudo") : pseudo.Trim();
        }

        void ValiderEtapeIdentite()
        {
            string nomPropre = (pseudo ?? "").Trim();
            if (nomPropre.Length == 0)
            {
                messageErreur = Tr.T("Choisis un pseudo pour ton profil d'Architecte (ou clique sur « Passer »).");
                Redessiner();
                return;
            }
            if (modeNouveauProfil)
            {
                foreach (var p in Sauvegardes.Profils)
                    if (string.Equals(p, nomPropre, StringComparison.OrdinalIgnoreCase))
                    {
                        messageErreur = Tr.T("Ce profil existe déjà. Choisis un autre nom.");
                        Redessiner();
                        return;
                    }
            }
            messageErreur = null;
            etape = 2;
            if (atelier != null && atelier.Sons != null) atelier.Sons.Jouer(Sons.Type.Reussite);
            Redessiner();
        }

        // ------------------------------------------------------------ Etape 2 : Choix du point de depart

        void RemplirEtapeDepart(VisualElement corps)
        {
            Color cActuelle = Sauvegardes.CouleursProfil[Mathf.Clamp(couleurIndex, 0, Sauvegardes.CouleursProfil.Length - 1)];
            string nomFinal = string.IsNullOrWhiteSpace(pseudo) ? Tr.T("Architecte") : pseudo.Trim();

            var banniere = Ui.CarteVitree(cActuelle);
            banniere.style.flexDirection = FlexDirection.Row;
            banniere.style.alignItems = Align.Center;
            banniere.style.marginBottom = 16;
            Ui.Remplissage(banniere, 16, 14);
            var av = Ui.Pastille(embleme, 56, Palette.Alpha(cActuelle, 0.22f), cActuelle);
            Ui.Arrondir(av, 28);
            Ui.Border(av, 2, cActuelle);
            av.style.marginRight = 14;
            banniere.Add(av);
            var bTxt = Ui.Colonne();
            bTxt.style.flexGrow = 1;
            bTxt.Add(Ui.Texte(Tr.T("Bienvenue à l'atelier, {0} !", nomFinal), 20, Palette.Texte, true));
            bTxt.Add(Ui.SansTroncature(Ui.Paragraphe(
                Tr.T("Spécialité : {0}  ·  Thème : {1}  ·  Mises à jour automatiques activées.",
                    Tr.T(Sauvegardes.Specialites[specialiteIndex]), Palette.NomTheme(themeChoisi)),
                13, Palette.TexteDoux)));
            banniere.Add(bTxt);
            banniere.Add(Ui.Badge(Tr.T("Compte prêt"), Palette.Valide));
            corps.Add(banniere);

            corps.Add(Ui.TitreSection(Tr.T("Comment souhaites-tu commencer ta première session ?")));
            var grille = Ui.Ligne();
            grille.style.marginTop = 10;
            grille.style.justifyContent = Justify.SpaceBetween;
            grille.style.alignItems = Align.Stretch;
            corps.Add(grille);

            VisualElement CarteChoix(string picto, string badge, string titre, string desc, Color accent, bool principale, Action action)
            {
                var b = new Button(action);
                Ui.Nettoyer(b);
                b.style.width = Length.Percent(32.2f);
                b.style.flexDirection = FlexDirection.Column;
                b.style.alignItems = Align.FlexStart;
                b.style.justifyContent = Justify.FlexStart;
                Ui.Remplissage(b, 16, 15);
                Ui.Arrondir(b, 14);
                Ui.Douceur(b, 0.16f);
                Color repos = principale ? Palette.Alpha(accent, 0.18f) : Palette.Alpha(Ui.FondCarte, 0.94f);
                b.style.backgroundColor = repos;
                Ui.Border(b, principale ? 2 : 1, principale ? accent : Ui.Trait);

                var top = Ui.Ligne();
                top.style.alignSelf = Align.Stretch;
                top.style.justifyContent = Justify.SpaceBetween;
                top.Add(Ui.Pastille(picto, 42, Palette.Alpha(accent, 0.2f), accent));
                if (!string.IsNullOrEmpty(badge)) top.Add(Ui.Badge(badge, accent));
                b.Add(top);

                var t = Ui.SansTroncature(Ui.Paragraphe(titre, 17, Palette.Texte, true));
                t.style.marginTop = 12;
                b.Add(t);
                var d = Ui.SansTroncature(Ui.Paragraphe(desc, 13, Palette.TexteDoux));
                d.style.marginTop = 5;
                d.style.flexGrow = 1;
                b.Add(d);

                var cta = Ui.Ligne();
                cta.style.marginTop = 12;
                cta.Add(Ui.Texte(Tr.T("Démarrer"), 13, accent, true));
                var fl = Pictos.Creer("fleche-droite", 15, accent);
                fl.style.marginLeft = 6;
                cta.Add(fl);
                b.Add(cta);

                b.RegisterCallback<MouseEnterEvent>(_ => { b.style.backgroundColor = Ui.FondSurvol; b.style.scale = new Scale(new Vector3(1.015f, 1.015f, 1f)); });
                b.RegisterCallback<MouseLeaveEvent>(_ => { b.style.backgroundColor = repos; b.style.scale = new Scale(Vector3.one); });
                return b;
            }

            grille.Add(CarteChoix("livre", Tr.T("Recommandé"),
                Tr.T("Guide Masterclass (20 étapes)"),
                Tr.T("Assemble un vrai PC 2026 de A à Z et découvre la Vision IR, le Studio RGB, l'Overclocking et l'OS 2.0."),
                Palette.Accent, true, () => FinaliserCompte(DestinationDepart.Guide)));

            grille.Add(CarteChoix("accueil", Tr.T("Liberté"),
                Tr.T("Menu Principal"),
                Tr.T("Accède librement au Mode Carrière, aux 30 Défis, à la Galerie 2026, à Mon Setup et à l'Académie."),
                Palette.OrAccent, false, () => FinaliserCompte(DestinationDepart.Menu)));

            grille.Add(CarteChoix("flamme", Tr.T("Découverte"),
                Tr.T("Explorer le PC Vitrine"),
                Tr.T("Ouvre immédiatement la machine phare RTX 5080 / 9800X3D dans l'atelier pour l'inspecter en 3D."),
                Palette.AccentIA, false, () => FinaliserCompte(DestinationDepart.Vitrine)));
        }

        enum DestinationDepart { Guide, Menu, Vitrine }

        void FinaliserCompte(DestinationDepart destination)
        {
            string nomPropre = string.IsNullOrWhiteSpace(pseudo) ? Tr.T("Architecte") : pseudo.Trim();
            string spec = Sauvegardes.Specialites[Mathf.Clamp(specialiteIndex, 0, Sauvegardes.Specialites.Length - 1)];

            string erreur;
            if (modeNouveauProfil)
            {
                erreur = atelier.CreerProfil(nomPropre, embleme, couleurIndex);
                if (erreur == null)
                {
                    Sauvegardes.DefinirSpecialite(nomPropre, spec);
                    Reglages.ChoisirLangue(langueChoisie);
                    Reglages.ChoisirTheme(themeChoisi);
                    if (atelier.Sons != null) atelier.Sons.ChoisirPalette(paletteSonsChoisie);
                }
            }
            else
            {
                erreur = Sauvegardes.ConfigurerCompteInitial(nomPropre, embleme, couleurIndex, spec, langueChoisie, themeChoisi, paletteSonsChoisie);
                if (erreur == null)
                {
                    Reglages.ChoisirLangue(langueChoisie);
                    Reglages.ChoisirTheme(themeChoisi);
                    if (atelier.Sons != null) atelier.Sons.ChoisirPalette(paletteSonsChoisie);
                    atelier.LangueChangee();
                }
            }

            if (erreur != null)
            {
                messageErreur = erreur;
                etape = 1;
                Redessiner();
                return;
            }

            atelier.NotifierToast(
                Tr.T("Compte « {0} » créé !", nomPropre),
                Tr.T("Bienvenue dans ton atelier · {0}", Tr.T(spec)),
                embleme,
                Sauvegardes.CouleursProfil[Mathf.Clamp(couleurIndex, 0, Sauvegardes.CouleursProfil.Length - 1)]);

            if (destination == DestinationDepart.Guide)
            {
                atelier.CommencerTutoriel();
            }
            else if (destination == DestinationDepart.Vitrine)
            {
                Sauvegardes.Appliquer(Sauvegardes.Copier("", atelier.Vitrine), atelier.Config);
                atelier.Selectionner(Emplacement.CarteGraphique);
                atelier.AllerA(EtatJeu.Atelier);
            }
            else
            {
                atelier.AllerA(EtatJeu.Titre);
            }
        }
    }
}
