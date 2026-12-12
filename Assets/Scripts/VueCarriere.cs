using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Mode Carriere V5 : Bureau des commandes clients (16 commandes sur 4 paliers),
    // suivi en direct dans le panneau gauche (CarteSuivi) et bilan de livraison avec XP & progression de Rang Architecte.
    public static class VueCarriere
    {
        static int palierFiltre; // 0 = Tous, 1..4 = PalierCarriere

        // ---- Carte compacte de suivi dans le panneau gauche de l'atelier quand une commande est active
        public static VisualElement CarteSuivi(InterfaceAtelier ui)
        {
            var a = ui.atelier;
            var cmd = a.CommandeCourante;
            if (cmd == null) return new VisualElement();
            var bilan = Carriere.Evaluer(cmd, a.Config);
            Color cPalier = Carriere.CouleurPalier(cmd.palier);

            var carte = Ui.CarteVitree(cPalier);
            carte.style.marginBottom = 10;

            var tete = Ui.Ligne();
            tete.style.justifyContent = Justify.SpaceBetween;
            tete.Add(Ui.Badge(Carriere.NomPalier(cmd.palier), cPalier, "client"));
            tete.Add(Ui.Texte(Tr.T("{0} %", bilan.noteClient), 14, bilan.reussie ? Palette.Valide : Palette.OrAccent, true));
            carte.Add(tete);

            var titre = Ui.SansTroncature(Ui.Paragraphe(cmd.nomClient + " · " + cmd.titre, 14, Palette.Texte, true));
            titre.style.marginTop = 5;
            carte.Add(titre);

            var bud = Ui.Ligne();
            bud.style.marginTop = 3;
            bud.style.justifyContent = Justify.SpaceBetween;
            bud.Add(Ui.Texte(Tr.T("Budget max : {0}", Tr.Prix(cmd.budgetMax)), 12, Palette.OrAccent, true));
            bud.Add(Ui.Texte(bilan.margeBudget >= 0 ? Tr.T("Reste {0}", Tr.Prix(bilan.margeBudget)) : Tr.T("+{0} €", -bilan.margeBudget), 12,
                bilan.margeBudget >= 0 ? Palette.Valide : Palette.Erreur, true));
            carte.Add(bud);

            // Criteres en direct
            foreach (var cr in bilan.criteres)
            {
                var l = Ui.Ligne();
                l.style.alignItems = Align.FlexStart;
                l.style.marginTop = 3;
                var ic = Pictos.Creer(cr.rempli ? "valide" : "fermer", 12, cr.rempli ? Palette.Valide : cr.bonus ? Palette.OrAccent : Palette.Attention);
                ic.style.marginRight = 6;
                ic.style.marginTop = 2;
                l.Add(ic);
                var txt = Ui.SansTroncature(Ui.Paragraphe(cr.texte, 11, cr.rempli ? Palette.Texte : Palette.TexteDoux, cr.rempli));
                txt.style.flexGrow = 1;
                txt.style.flexBasis = 0;
                l.Add(txt);
                carte.Add(l);
            }

            if (!string.IsNullOrEmpty(cmd.indicePedagogique))
            {
                var ind = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Conseil : ") + cmd.indicePedagogique, 11, Palette.Accent));
                ind.style.marginTop = 5;
                carte.Add(ind);
            }

            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            actions.style.flexWrap = Wrap.Wrap;
            var livrer = Ui.PetitBouton(Tr.T("Livrer au client"), () => a.LivrerCommande(), bilan.reussie);
            livrer.style.marginRight = 6;
            livrer.style.marginBottom = 4;
            actions.Add(livrer);
            var quitter = Ui.PetitBouton(Tr.T("Abandonner"), () => a.QuitterCommande());
            quitter.style.marginBottom = 4;
            actions.Add(quitter);
            carte.Add(actions);
            return carte;
        }

        // ---- Fenetre modale complete du Mode Carriere
        public static void Remplir(VisualElement p, Atelier a)
        {
            // Si on vient de livrer une commande, on montre d'abord le bilan de livraison celebratoire !
            if (a.DernierBilanCommande != null)
            {
                AfficherBilanLivraison(p, a, a.DernierBilanCommande);
                return;
            }

            int xp = Sauvegardes.XpCarriere;
            int reussies = Sauvegardes.CommandesReussies;
            var rang = Carriere.RangPourXp(xp);
            var prochain = Carriere.ProchainRang(xp);

            var enTete = Ui.EnTete("carriere", Tr.T("Mode Carrière · Atelier Clients"), () => a.Ouvrir(Outil.Aucun),
                Tr.T("Conçois des PC sur mesure pour 16 clients exigeants, gagne de l'XP et deviens Légende PC Architecte."));
            enTete.style.flexShrink = 0;
            p.Add(enTete);

            // Bandeau Rang Architecte + barre XP
            var bandeau = Ui.CarteVitree(Palette.OrAccent);
            bandeau.style.flexDirection = FlexDirection.Row;
            bandeau.style.alignItems = Align.Center;
            bandeau.style.flexShrink = 0;
            bandeau.style.marginBottom = 12;
            var badgeTex = Ui.ChargerVisuel("badge_architecte");
            if (badgeTex != null)
            {
                var img = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                img.style.width = img.style.height = 54;
                img.style.marginRight = 14;
                Ui.Arrondir(img, 12);
                Ui.Border(img, 1, Palette.OrAccent);
                bandeau.Add(img);
            }
            else
            {
                var pas = Ui.Pastille("couronne", 52, Palette.Alpha(Palette.OrAccent, 0.18f), Palette.OrAccent);
                pas.style.marginRight = 14;
                bandeau.Add(pas);
            }
            var infoRang = new VisualElement();
            infoRang.style.flexGrow = 1;
            infoRang.style.flexBasis = 0;
            var hautRang = Ui.Ligne();
            hautRang.Add(Ui.Texte(rang.titre, 20, Palette.OrAccent, true));
            var pillNv = Ui.Badge(Tr.T("Rang {0} / 7", rang.niveau + 1), Palette.Accent);
            pillNv.style.marginLeft = 10;
            hautRang.Add(pillNv);
            infoRang.Add(hautRang);

            float prog = Carriere.ProgressionRang01(xp);
            string labelProg = prochain.HasValue
                ? Tr.T("{0} XP · Prochain rang : {1} (encore {2} XP)", xp, prochain.Value.titre, Carriere.XpPourProchainRang(xp))
                : Tr.T("{0} XP · Rang suprême atteint !", xp);
            var jauge = Ui.JaugeDegradee(labelProg, prog, Tr.T("{0} / {1} clients", reussies, Carriere.Commandes.Count), Palette.OrAccent, Palette.Accent, 8);
            jauge.style.marginTop = 5;
            infoRang.Add(jauge);
            bandeau.Add(infoRang);
            p.Add(bandeau);

            // Filtres par palier
            var onglets = Ui.OngletsPills(
                new[] { Tr.T("Toutes (16)"), Carriere.NomPalier(PalierCarriere.Debutant), Carriere.NomPalier(PalierCarriere.Confirme), Carriere.NomPalier(PalierCarriere.Expert), Carriere.NomPalier(PalierCarriere.Legende) },
                palierFiltre, i => { palierFiltre = i; a.RafraichirInterface(); });
            onglets.style.flexShrink = 0;
            onglets.style.marginBottom = 10;
            p.Add(onglets);

            // Grille des commandes clients
            var scroll = Ui.Defilement();
            scroll.style.flexGrow = 1;
            scroll.style.flexBasis = 0;
            scroll.style.minHeight = 0;
            p.Add(scroll);
            var grille = Ui.GrilleSouple(10);
            scroll.contentContainer.Add(grille);

            foreach (var cmd in Carriere.Commandes)
            {
                if (palierFiltre > 0 && cmd.palier != (PalierCarriere)(palierFiltre - 1)) continue;
                grille.Add(CarteCommande(cmd, a, xp, reussies));
            }
        }

        static string LibelleStyle(string theme)
        {
            switch (theme)
            {
                case "blanc": return Tr.T("Blanc");
                case "compact": return Tr.T("Compact");
                case "panoramique": return Tr.T("Panoramique");
                case "silencieux": return Tr.T("Silencieux");
                default: return Tr.T(theme);
            }
        }

        static VisualElement CarteCommande(CommandeClient cmd, Atelier a, int xp, int reussies)
        {
            bool debloque = Carriere.PalierDebloque(cmd.palier, xp, reussies);
            int etoiles = Sauvegardes.EtoilesCommande(cmd.id);
            int score = Sauvegardes.ScoreCommande(cmd.id);
            bool active = a.CommandeCourante != null && a.CommandeCourante.id == cmd.id;
            Color cPal = Carriere.CouleurPalier(cmd.palier);

            var carte = Ui.CarteVitree(active ? Palette.Accent : etoiles >= 3 ? Palette.OrAccent : debloque ? cPal : (Color?)null, debloque);
            carte.style.width = Length.Percent(48.8f);
            carte.style.minWidth = 340;
            carte.style.marginRight = Length.Percent(1.2f);
            carte.style.marginBottom = 10;
            carte.style.opacity = debloque ? 1f : 0.55f;

            var tete = Ui.Ligne();
            tete.style.alignItems = Align.FlexStart;
            string icone = Pictos.Existe(cmd.avatarTag) ? cmd.avatarTag : "client";
            var pastille = Ui.Pastille(debloque ? icone : "cadenas", 40, Palette.Alpha(cPal, 0.16f), cPal);
            pastille.style.marginRight = 10;
            tete.Add(pastille);

            var titres = new VisualElement();
            titres.style.flexGrow = 1;
            titres.style.flexBasis = 0;
            titres.Add(Ui.TitreSection(Carriere.NomPalier(cmd.palier) + " · " + cmd.nomClient + " (" + cmd.metier + ")", cPal));
            titres.Add(Ui.SansTroncature(Ui.Paragraphe(cmd.titre, 16, Palette.Texte, true)));
            tete.Add(titres);
            tete.Add(VueDefi.Etoiles(etoiles, 16));
            carte.Add(tete);

            var histoire = Ui.SansTroncature(Ui.Paragraphe(cmd.histoire, 13, Palette.TexteDoux));
            histoire.style.marginTop = 6;
            carte.Add(histoire);

            // Pilules d'exigences cles
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 6;
            puces.Add(Ui.Puce(Tr.T("Budget {0}", Tr.Prix(cmd.budgetMax)), Palette.OrAccent));
            puces.Add(Ui.Puce(cmd.objectif == Objectif.IA ? Tr.T("IA") : Tr.T("Jeu"), cmd.objectif == Objectif.IA ? Palette.AccentIA : Palette.Accent));
            if (cmd.scoreMin > 0) puces.Add(Ui.Puce(Tr.T("Score ≥ {0}", cmd.scoreMin), Palette.Valide));
            if (cmd.fps1440pMin > 0) puces.Add(Ui.Puce(Tr.T("{0}+ FPS 1440p", cmd.fps1440pMin), Palette.Accent));
            if (cmd.vramMinGo > 0) puces.Add(Ui.Puce(Tr.T("VRAM ≥ {0} Go", cmd.vramMinGo), Palette.AccentIA));
            if (cmd.ramMinGo > 0) puces.Add(Ui.Puce(Tr.T("RAM ≥ {0} Go", cmd.ramMinGo), Palette.TexteDoux));
            if (cmd.bruitMaxDb > 0) puces.Add(Ui.Puce(Tr.T("≤ {0} dB", Mathf.RoundToInt(cmd.bruitMaxDb)), Palette.Valide));
            if (cmd.consommationMaxW > 0) puces.Add(Ui.Puce(Tr.T("≤ {0} W", cmd.consommationMaxW), Palette.Valide));
            if (cmd.dualGpuRequis) puces.Add(Ui.Puce(Tr.T("Dual-GPU"), Palette.AccentIA));
            if (!string.IsNullOrEmpty(cmd.themeCouleur)) puces.Add(Ui.Puce(Tr.T("Style : {0}", LibelleStyle(cmd.themeCouleur)), Palette.Accent));
            if (cmd.doitAvoirSysteme) puces.Add(Ui.Puce(Tr.T("OS installé"), Palette.OrAccent));
            puces.Add(Ui.Puce(Tr.T("+{0} XP", cmd.recompenseXp), Palette.OrAccent));
            carte.Add(puces);

            var pied = Ui.Ligne();
            pied.style.marginTop = 8;
            pied.style.justifyContent = Justify.SpaceBetween;
            if (!debloque)
                pied.Add(Ui.Texte(Tr.T("Palier verrouillé : termine des commandes du palier précédent."), 12, Palette.Attention, true));
            else if (active)
            {
                pied.Add(Ui.Badge(Tr.T("Commande en cours sur l'établi"), Palette.Accent));
                pied.Add(Ui.PetitBouton(Tr.T("Reprendre"), () => a.Ouvrir(Outil.Aucun), true));
            }
            else
            {
                if (score > 0) pied.Add(Ui.Texte(Tr.T("Meilleure note : {0} %", score), 12, Palette.Valide, true));
                else pied.Add(new VisualElement());
                pied.Add(Ui.BoutonPicto("jouer", etoiles > 0 ? Tr.T("Refaire la commande") : Tr.T("Accepter la commande"), () => a.CommencerCommande(cmd), etoiles == 0, 14));
            }
            carte.Add(pied);
            return carte;
        }

        // ---- Bilan celebratoire de livraison client
        static void AfficherBilanLivraison(VisualElement p, Atelier a, BilanCommande bilan)
        {
            var cmd = bilan.commande;
            Color cVerdict = bilan.reussie ? Palette.Valide : Palette.Erreur;

            p.Add(Ui.EnTete("carriere", bilan.reussie ? Tr.T("Livraison réussie !") : Tr.T("Commande refusée par le client"),
                () => { a.EffacerBilanCommande(); a.Ouvrir(Outil.Aucun); },
                cmd.nomClient + " · " + cmd.titre));

            var scroll = Ui.Defilement();
            scroll.style.flexGrow = 1;
            p.Add(scroll);
            var corps = scroll.contentContainer;

            // Carte score & citation client
            var hero = Ui.CarteVitree(cVerdict);
            hero.style.alignItems = Align.Center;
            hero.style.marginBottom = 12;
            Ui.Remplissage(hero, 24, 18);

            var etoiles = VueDefi.Etoiles(bilan.etoiles, 46);
            hero.Add(etoiles);
            var noteLbl = Ui.Texte(Tr.T("Satisfaction client : {0} %", bilan.noteClient), 28, cVerdict, true);
            noteLbl.style.marginTop = 8;
            hero.Add(noteLbl);

            var quote = Ui.SansTroncature(Ui.Paragraphe("« " + bilan.commentaireClient + " »", 16, Palette.Texte));
            quote.style.unityTextAlign = TextAnchor.MiddleCenter;
            quote.style.maxWidth = 820;
            quote.style.marginTop = 8;
            hero.Add(quote);

            if (bilan.reussie)
            {
                var gains = Ui.Ligne();
                gains.style.marginTop = 12;
                gains.style.flexWrap = Wrap.Wrap;
                gains.style.justifyContent = Justify.Center;
                var pXp = Ui.Pilule(Tr.T("+{0} XP gagnés", bilan.xpGagne), Palette.OrAccent, "couronne", true);
                pXp.style.marginRight = 8;
                gains.Add(pXp);
                if (bilan.bonusExcellence.Count > 0)
                {
                    foreach (var bx in bilan.bonusExcellence)
                    {
                        var pb = Ui.Pilule(bx, Palette.Valide, "etoile");
                        pb.style.marginRight = 6;
                        gains.Add(pb);
                    }
                }
                hero.Add(gains);
            }
            corps.Add(hero);

            // Progression de rang mise a jour
            int xp = Sauvegardes.XpCarriere;
            var rang = Carriere.RangPourXp(xp);
            var carteRang = Ui.CarteVitree(Palette.OrAccent);
            carteRang.style.marginBottom = 12;
            carteRang.Add(Ui.JaugeDegradee(Tr.T("Rang actuel : {0}", rang.titre), Carriere.ProgressionRang01(xp), Tr.T("{0} XP", xp), Palette.OrAccent, Palette.Accent, 9));
            corps.Add(carteRang);

            // Detail des criteres
            var carteCrit = Ui.CarteVitree(Palette.Accent);
            carteCrit.style.marginBottom = 12;
            carteCrit.Add(Ui.TitreSection(Tr.T("Cahier des charges vérifié ({0} · Marge : {1})", Tr.Prix(bilan.prixTotal), Tr.Prix(bilan.margeBudget)), Palette.Accent));
            foreach (var cr in bilan.criteres)
                carteCrit.Add(Ui.LignePoint(cr.texte, cr.rempli ? Palette.Valide : Palette.Erreur, cr.rempli ? Palette.Texte : Palette.Erreur));
            corps.Add(carteCrit);

            var pied = Ui.Ligne();
            pied.style.marginTop = 8;
            pied.style.justifyContent = Justify.Center;
            if (!bilan.reussie)
            {
                var corriger = Ui.BoutonPicto("outil", Tr.T("Corriger le montage"), () => { a.EffacerBilanCommande(); a.Ouvrir(Outil.Aucun); }, true);
                corriger.style.marginRight = 10;
                pied.Add(corriger);
            }
            else
            {
                var autre = Ui.BoutonPicto("carriere", Tr.T("Voir les autres clients"), () => { a.QuitterCommande(); a.Ouvrir(Outil.Carriere); }, true);
                autre.style.marginRight = 10;
                pied.Add(autre);
                var continuer = Ui.BoutonPicto("outil", Tr.T("Retour à mon atelier libre"), () => { a.QuitterCommande(); a.Ouvrir(Outil.Aucun); });
                pied.Add(continuer);
            }
            corps.Add(pied);
        }
    }
}
