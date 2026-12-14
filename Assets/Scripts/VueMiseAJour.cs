using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Interface de mise a jour automatique (fenetre modale depuis l'accueil + onglet Systeme & Mises a jour dans Reglages).
    public static class VueMiseAJour
    {
        // Modale dediee lorsqu'une mise a jour est disponible ou en cours de telechargement.
        public static VisualElement ConstruireModale(Atelier atelier, Action fermer, Action rafraichir)
        {
            var maj = atelier.MiseAJour;
            var info = maj != null ? maj.Info : null;

            var carte = Ui.CarteVitree(Palette.Accent);
            carte.style.width = 660;
            carte.style.maxWidth = Length.Percent(92);
            carte.style.maxHeight = Length.Percent(86);
            Ui.Remplissage(carte, 26, 22);
            Ui.Arrondir(carte, 16);

            // En-tete
            var tete = Ui.Ligne();
            tete.style.justifyContent = Justify.SpaceBetween;
            var gauche = Ui.Ligne();
            var pastille = Ui.Pastille("telecharger", 44, Palette.Alpha(Palette.Accent, 0.18f), Palette.Accent);
            pastille.style.marginRight = 12;
            gauche.Add(pastille);
            var titres = Ui.Colonne();
            titres.Add(Ui.TitreSection(Tr.T("MISE À JOUR AUTOMATIQUE"), Palette.Accent));
            string titrePrincipal = info != null && maj.MajDisponible
                ? Tr.T("PC Architecte {0} est disponible", info.version)
                : maj != null && maj.Etat == EtatMaj.Telechargement ? Tr.T("Téléchargement de la mise à jour...")
                : maj != null && maj.Etat == EtatMaj.VerificationIntegrite ? Tr.T("Vérification de sécurité SHA-256...")
                : maj != null && maj.Etat == EtatMaj.PretAInstaller ? Tr.T("Mise à jour prête à être installée")
                : Tr.T("Mises à jour de PC Architecte");
            titres.Add(Ui.Texte(titrePrincipal, 22, Palette.Texte, true));
            gauche.Add(titres);
            tete.Add(gauche);
            if (maj == null || !maj.EnCours)
                tete.Add(Ui.BoutonPicto("fermer", null, fermer, false, 15));
            carte.Add(tete);

            // Comparaison de versions
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 12;
            puces.Add(Ui.Puce(Tr.T("Installée : v{0}", Application.version), Palette.TexteDoux));
            if (info != null)
            {
                puces.Add(Ui.Puce(Tr.T("Nouvelle : v{0}", info.version), Palette.Accent));
                if (!string.IsNullOrEmpty(info.datePublication))
                    puces.Add(Ui.Puce(info.datePublication, Palette.TexteDoux));
                if (info.tailleOctets > 0)
                    puces.Add(Ui.Puce(MiseAJour.FormaterTaille(info.tailleOctets), Palette.OrAccent));
            }
            carte.Add(puces);

            // Notes de version
            if (info != null && !string.IsNullOrWhiteSpace(info.notes))
            {
                var boiteNotes = Ui.Carte(Color.clear);
                boiteNotes.style.marginTop = 12;
                boiteNotes.style.maxHeight = 260;
                boiteNotes.Add(Ui.TitreSection(Tr.T("Notes de version")));
                var def = Ui.Defilement();
                def.style.marginTop = 6;
                string notesPropres = info.notes.Length > 1800 ? info.notes.Substring(0, 1800) + "\n…" : info.notes;
                def.contentContainer.Add(Ui.SansTroncature(Ui.Paragraphe(notesPropres, 13, Palette.Texte)));
                boiteNotes.Add(def);
                carte.Add(boiteNotes);
            }

            // Progression / statut en direct
            if (maj != null)
            {
                if (maj.Etat == EtatMaj.Telechargement)
                {
                    var blocProg = Ui.Colonne();
                    blocProg.style.marginTop = 14;
                    int pct = Mathf.RoundToInt(maj.Progression * 100f);
                    string detailOctets = info != null && info.tailleOctets > 0
                        ? $"{MiseAJour.FormaterTaille(maj.OctetsTelecharges)} / {MiseAJour.FormaterTaille(info.tailleOctets)}"
                        : MiseAJour.FormaterTaille(maj.OctetsTelecharges);
                    blocProg.Add(Ui.JaugeDegradee(Tr.T("Téléchargement depuis GitHub Releases"), maj.Progression, $"{pct} %  ·  {detailOctets}", Palette.Accent, Ui.AccentB, 9));
                    carte.Add(blocProg);
                }
                else if (maj.Etat == EtatMaj.VerificationIntegrite)
                {
                    var v = Ui.Avertissement(Tr.T("Contrôle cryptographique SHA-256 en cours avant lancement..."), Palette.Accent);
                    v.style.marginTop = 12;
                    carte.Add(v);
                }
                else if (maj.Etat == EtatMaj.PretAInstaller)
                {
                    var ok = Ui.Avertissement(Tr.T("Téléchargement vérifié ! L'installateur va mettre à jour les fichiers et relancer le jeu en conservant toutes tes sauvegardes."), Palette.Valide);
                    ok.style.marginTop = 12;
                    carte.Add(ok);
                }
                else if (maj.Etat == EtatMaj.Erreur && !string.IsNullOrEmpty(maj.MessageErreur))
                {
                    var err = Ui.Avertissement(maj.MessageErreur, Palette.Attention);
                    err.style.marginTop = 12;
                    carte.Add(err);
                }
            }

            var garantie = Ui.SansTroncature(Ui.Paragraphe(
                Tr.T("Tes profils, configurations sauvegardées, étoiles Carrière et réglages sont stockés séparément et ne sont jamais effacés par une mise à jour."),
                12, Palette.TexteDoux));
            garantie.style.marginTop = 12;
            carte.Add(garantie);

            // Actions
            var actions = Ui.Ligne();
            actions.style.flexWrap = Wrap.Wrap;
            actions.style.marginTop = 16;
            actions.style.justifyContent = Justify.SpaceBetween;

            var gaucheAct = Ui.Ligne();
            if (maj != null && maj.MajDisponible && !maj.EnCours)
            {
                var ignorer = Ui.PetitBouton(Tr.T("Ignorer cette version"), () =>
                {
                    maj.IgnorerVersionActuelle();
                    fermer();
                });
                ignorer.style.marginRight = 8;
                gaucheAct.Add(ignorer);
            }
            var github = Ui.BoutonPicto("lien", Tr.T("Voir sur GitHub"), () => maj?.OuvrirPageRelease(), false, 14);
            gaucheAct.Add(github);
            actions.Add(gaucheAct);

            var droiteAct = Ui.Ligne();
            if (maj != null && maj.Etat == EtatMaj.PretAInstaller)
            {
                droiteAct.Add(Ui.BoutonPicto("telecharger", Tr.T("Installer et redémarrer"), () =>
                {
                    string msg = maj.LancerInstallation();
                    if (!string.IsNullOrEmpty(msg)) atelier.NotifierToast(Tr.T("Mise à jour"), msg, "telecharger", Palette.Accent);
                    rafraichir();
                }, true, 15));
            }
            else if (maj != null && maj.MajDisponible && !maj.EnCours)
            {
                string libelle = info != null && !string.IsNullOrEmpty(info.urlInstallateur)
                    ? Tr.T("Télécharger et installer")
                    : Tr.T("Télécharger sur GitHub");
                droiteAct.Add(Ui.BoutonPicto("telecharger", libelle, () => maj.TelechargerEtInstaller(), true, 15));
            }
            else if (maj != null && !maj.EnCours)
            {
                droiteAct.Add(Ui.BoutonPicto("retablir", Tr.T("Vérifier à nouveau"), () => maj.Verifier(silencieuse: false), true, 15));
            }
            actions.Add(droiteAct);
            carte.Add(actions);

            return carte;
        }

        // Onglet « Système & MàJ » dans le menu Pause / Réglages.
        public static void RemplirOngletReglages(VisualElement contenu, Atelier atelier, Action rafraichir, Action ouvrirModaleMaj, Action ouvrirNouveautes)
        {
            var maj = atelier.MiseAJour;
            var r = Sauvegardes.Reglages;

            // Carte d'etat des mises a jour automatiques
            var blocMaj = Ui.CarteVitree(maj != null && maj.MajDisponible ? Palette.Accent : (Color?)null);
            blocMaj.style.marginBottom = 12;

            var tete = Ui.Ligne();
            tete.style.justifyContent = Justify.SpaceBetween;
            var g = Ui.Ligne();
            var pic = Pictos.Creer("telecharger", 20, Palette.Accent);
            pic.style.marginRight = 10;
            g.Add(pic);
            var txt = Ui.Colonne();
            txt.Add(Ui.Texte(Tr.T("Mises à jour automatiques"), 17, Palette.Texte, true));
            txt.Add(Ui.Texte(Tr.T("Version actuelle : v{0}  ·  Canal GitHub ({1})", Application.version, MiseAJour.DepotGithub), 12, Palette.TexteDoux));
            g.Add(txt);
            tete.Add(g);

            string badgeTxt;
            Color badgeCol;
            if (maj == null || maj.Etat == EtatMaj.Inactif) { badgeTxt = Tr.T("Prêt"); badgeCol = Palette.TexteDoux; }
            else if (maj.Etat == EtatMaj.Verification) { badgeTxt = Tr.T("Vérification..."); badgeCol = Palette.Accent; }
            else if (maj.MajDisponible) { badgeTxt = Tr.T("v{0} disponible", maj.Info.version); badgeCol = Palette.Accent; }
            else if (maj.Etat == EtatMaj.Telechargement) { badgeTxt = Tr.T("Téléchargement {0} %", Mathf.RoundToInt(maj.Progression * 100f)); badgeCol = Palette.Accent; }
            else if (maj.Etat == EtatMaj.AJour) { badgeTxt = Tr.T("À jour"); badgeCol = Palette.Valide; }
            else if (maj.Etat == EtatMaj.PretAInstaller) { badgeTxt = Tr.T("Prêt à installer"); badgeCol = Palette.Valide; }
            else { badgeTxt = Tr.T("Hors ligne"); badgeCol = Palette.Attention; }
            tete.Add(Ui.Badge(badgeTxt, badgeCol));
            blocMaj.Add(tete);

            if (maj != null && maj.Etat == EtatMaj.Erreur && !string.IsNullOrEmpty(maj.MessageErreur))
            {
                var err = Ui.Avertissement(maj.MessageErreur, Palette.Attention);
                err.style.marginTop = 8;
                blocMaj.Add(err);
            }
            else if (maj != null && maj.Etat == EtatMaj.AJour && maj.DerniereVerification.HasValue)
            {
                var ok = Ui.SansTroncature(Ui.Paragraphe(
                    Tr.T("Tu utilises déjà la dernière version publiée (vérifié à {0}).", maj.DerniereVerification.Value.ToString("HH:mm")),
                    13, Palette.Valide));
                ok.style.marginTop = 8;
                blocMaj.Add(ok);
            }
            else if (maj != null && maj.MajDisponible)
            {
                var disp = Ui.Avertissement(Tr.T("Une nouvelle version (v{0}) est prête à être téléchargée et installée automatiquement.", maj.Info.version), Palette.Accent);
                disp.style.marginTop = 8;
                blocMaj.Add(disp);
            }

            var boutonsMaj = Ui.Ligne();
            boutonsMaj.style.flexWrap = Wrap.Wrap;
            boutonsMaj.style.marginTop = 12;

            var btnVerif = Ui.BoutonPicto("retablir", Tr.T("Rechercher une mise à jour"), () => maj?.Verifier(silencieuse: false), !(maj != null && maj.MajDisponible), 15);
            btnVerif.SetEnabled(maj == null || !maj.EnCours);
            btnVerif.style.marginRight = 8;
            btnVerif.style.marginBottom = 6;
            boutonsMaj.Add(btnVerif);

            if (maj != null && (maj.MajDisponible || maj.Etat == EtatMaj.Telechargement || maj.Etat == EtatMaj.PretAInstaller))
            {
                var btnInst = Ui.BoutonPicto("telecharger", Tr.T("Installer v{0}", maj.Info != null ? maj.Info.version : ""), ouvrirModaleMaj, true, 15);
                btnInst.style.marginRight = 8;
                btnInst.style.marginBottom = 6;
                boutonsMaj.Add(btnInst);
            }

            var btnNotes = Ui.BoutonPicto("info", Tr.T("Nouveautés v{0}", Application.version), ouvrirNouveautes, false, 15);
            btnNotes.style.marginRight = 8;
            btnNotes.style.marginBottom = 6;
            boutonsMaj.Add(btnNotes);

            var btnGh = Ui.BoutonPicto("lien", Tr.T("Page GitHub"), () => maj?.OuvrirPageRelease(), false, 15);
            btnGh.style.marginBottom = 6;
            boutonsMaj.Add(btnGh);

            blocMaj.Add(boutonsMaj);
            contenu.Add(blocMaj);

            // Bascules d'experience autour du jeu
            RangeeOption(contenu,
                Tr.T("Vérifier les mises à jour au lancement"),
                Tr.T("Recherche discrètement en arrière-plan sur GitHub Releases sans jamais bloquer le démarrage hors ligne."),
                Ui.Onglets(new[] { Tr.T("Activée"), Tr.T("Désactivée") }, r.sansVerifMajAuto ? 1 : 0, i =>
                {
                    r.sansVerifMajAuto = i == 1;
                    Sauvegardes.EnregistrerReglages();
                    rafraichir();
                }));

            RangeeOption(contenu,
                Tr.T("Introduction cinématique au démarrage"),
                Tr.T("Joue l'ouverture studio 3D avec signature sonore avant l'écran d'accueil (toujours passable par clic ou Échap)."),
                Ui.Onglets(new[] { Tr.T("Activée"), Tr.T("Passer") }, r.sansIntro ? 1 : 0, i =>
                {
                    r.sansIntro = i == 1;
                    Sauvegardes.EnregistrerReglages();
                    rafraichir();
                }));

            // Raccourcis utiles autour du jeu
            var blocActions = Ui.Carte(Color.clear);
            blocActions.style.marginTop = 8;
            blocActions.Add(Ui.TitreSection(Tr.T("Expérience & profils")));
            var ligneOutils = Ui.Ligne();
            ligneOutils.style.flexWrap = Wrap.Wrap;
            ligneOutils.style.marginTop = 8;

            var btnIntro = Ui.BoutonPicto("jouer", Tr.T("Rejouer l'introduction"), () => atelier.RejouerIntro(), false, 15);
            btnIntro.style.marginRight = 8;
            btnIntro.style.marginBottom = 6;
            ligneOutils.Add(btnIntro);

            var btnCompte = Ui.BoutonPicto("profil", Tr.T("Assistant nouveau compte"), () => atelier.OuvrirAssistantCompte(nouveauProfil: true), false, 15);
            btnCompte.style.marginRight = 8;
            btnCompte.style.marginBottom = 6;
            ligneOutils.Add(btnCompte);

            var btnSave = Ui.BoutonPicto("enregistrer", Tr.T("Ouvrir les sauvegardes"), () => Application.OpenURL("file:///" + Sauvegardes.Dossier.Replace('\\', '/')), false, 15);
            btnSave.style.marginBottom = 6;
            ligneOutils.Add(btnSave);

            blocActions.Add(ligneOutils);
            var infoStats = Ui.SansTroncature(Ui.Paragraphe(
                Tr.T("Profil actif : {0} ({1})  ·  Temps à l'atelier : {2}  ·  {3} session(s)",
                    Sauvegardes.Profil == "Joueur" ? Tr.T("Joueur") : Sauvegardes.Profil,
                    Tr.T(Sauvegardes.Specialite(Sauvegardes.Profil)),
                    Sauvegardes.TempsJeuFormate(atelier.SecondesSessionEnCours),
                    Mathf.Max(1, Sauvegardes.Stats.sessionsJouees)),
                12, Palette.TexteDoux));
            infoStats.style.marginTop = 6;
            blocActions.Add(infoStats);
            contenu.Add(blocActions);
        }

        static void RangeeOption(VisualElement contenu, string titre, string aide, VisualElement commande)
        {
            var rangee = Ui.Carte(Color.clear);
            rangee.style.flexDirection = FlexDirection.Row;
            rangee.style.alignItems = Align.Center;
            rangee.style.justifyContent = Justify.SpaceBetween;
            rangee.style.paddingTop = rangee.style.paddingBottom = 11;
            rangee.style.marginBottom = 8;
            var gauche = new VisualElement();
            gauche.style.flexGrow = 1;
            gauche.style.flexBasis = 0;
            gauche.style.marginRight = 18;
            gauche.Add(Ui.Texte(titre, 15, Palette.Texte, true));
            if (!string.IsNullOrEmpty(aide))
            {
                var p = Ui.SansTroncature(Ui.Paragraphe(aide, 12, Palette.TexteDoux));
                p.style.marginTop = 2;
                gauche.Add(p);
            }
            rangee.Add(gauche);
            commande.style.flexShrink = 0;
            rangee.Add(commande);
            contenu.Add(rangee);
        }
    }
}
