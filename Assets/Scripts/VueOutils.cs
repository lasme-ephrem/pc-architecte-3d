using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    public enum Outil
    {
        Aucun,
        ComparerMontages,
        Conseiller,
        Bios,
        Recap,
        VueIA,
        Laboratoire,
        Carriere,
        Overclock,
        Academie,
        Presets,
        StudioRgb
    }

    // Barre d'outils V5 organisee sans debordement + routeur vers les fenetres modales et panneaux flottants
    // (Carriere, Overclock, Academie, Presets, StudioRgb, Conseiller 3 gammes + Optimiser, Comparer + Presets, BIOS, Labo, VueIA).
    public static class VueOutils
    {
        static bool extrasOuverts;
        static ModelePC presetCompare;

        public static void ComparerAvecPreset(ModelePC preset, Atelier a)
        {
            presetCompare = preset;
            a.Ouvrir(Outil.Aucun);
            a.Ouvrir(Outil.ComparerMontages);
        }

        // ------------------------------------------------------------ barre d'outils (compacte, zero debordement a 1536px)

        public static void RemplirBarre(InterfaceAtelier ui, Rapport rapport)
        {
            var a = ui.atelier;
            var barre = ui.barreOutils;
            barre.Clear();
            bool visible = !a.Comprendre.Actif && a.Etat == EtatJeu.Atelier;
            barre.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            bool activite = a.ActiviteEnCours;

            void OutilBtn(string picto, string nom, Action action, bool actif, bool permis, Color? teinteActif = null)
            {
                Color cAct = teinteActif ?? Palette.Accent;
                var b = new Button(action);
                Ui.Nettoyer(b);
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                b.style.minWidth = 58;
                b.style.maxWidth = 74;
                b.style.flexShrink = 1;
                Ui.Remplissage(b, 5, 5);
                Ui.Arrondir(b, 7);
                Ui.Douceur(b);
                Color repos = actif ? Palette.Alpha(cAct, 0.2f) : Color.clear;
                Color encre = actif ? cAct : Palette.Texte;
                b.style.backgroundColor = repos;
                b.Add(Pictos.Creer(picto, 19, encre));
                var texte = Ui.Texte(nom, 10, actif ? cAct : Palette.TexteDoux, true);
                texte.pickingMode = PickingMode.Ignore;
                texte.style.marginTop = 2;
                texte.style.unityTextAlign = TextAnchor.MiddleCenter;
                b.Add(texte);
                b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
                b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = repos);
                Ui.SuivreFocus(b);
                b.SetEnabled(permis);
                barre.Add(b);
            }
            void Sep() => barre.Add(Ui.SeparateurVertical(26, 3));

            OutilBtn("annuler", Tr.T("Annuler"), a.Historique.Annuler, false, a.Historique.PeutAnnuler && !a.Panne.Actif);
            OutilBtn("retablir", Tr.T("Rétablir"), a.Historique.Retablir, false, a.Historique.PeutRetablir && !a.Panne.Actif);
            Sep();
            OutilBtn("overclock", Tr.T("Overclock"), () => a.Ouvrir(PCArchitecte.Outil.Overclock), a.OutilOuvert == PCArchitecte.Outil.Overclock, !a.Panne.Actif && !a.Reconnaissance.Actif, Palette.ThermiqueChaud);
            OutilBtn("graphique", Tr.T("Labo"), () => a.Ouvrir(PCArchitecte.Outil.Laboratoire), a.OutilOuvert == PCArchitecte.Outil.Laboratoire, !a.Panne.Actif && !a.Reconnaissance.Actif);
            OutilBtn("couches", Tr.T("Studio IA"), () => a.Ouvrir(PCArchitecte.Outil.VueIA), a.OutilOuvert == PCArchitecte.Outil.VueIA, a.Config.Obtenir(Emplacement.CarteGraphique) != null, Palette.AccentIA);
            OutilBtn("bios", "BIOS", () => a.Ouvrir(PCArchitecte.Outil.Bios), a.OutilOuvert == PCArchitecte.Outil.Bios, rapport.Pret && !a.Panne.Actif);
            Sep();
            OutilBtn("carriere", Tr.T("Carrière"), () => a.Ouvrir(PCArchitecte.Outil.Carriere), a.OutilOuvert == PCArchitecte.Outil.Carriere || a.CommandeCourante != null, true, Palette.OrAccent);
            OutilBtn("galerie", Tr.T("Galerie"), () => a.Ouvrir(PCArchitecte.Outil.Presets), a.OutilOuvert == PCArchitecte.Outil.Presets, !activite, Palette.AccentIA);
            OutilBtn("conseiller", Tr.T("Conseiller"), () => a.Ouvrir(PCArchitecte.Outil.Conseiller), a.OutilOuvert == PCArchitecte.Outil.Conseiller, !activite);
            OutilBtn("comparer", Tr.T("Comparer"), () => { presetCompare = null; a.Ouvrir(PCArchitecte.Outil.ComparerMontages); }, a.OutilOuvert == PCArchitecte.Outil.ComparerMontages, true);
            Sep();
            bool jeuActif = a.Panne.Actif || a.Reconnaissance.Actif || a.Annees.Actif;
            OutilBtn(extrasOuverts ? "chevron-bas" : "plus", Tr.T("Ateliers"), () => { extrasOuverts = !extrasOuverts; a.RafraichirInterface(); }, extrasOuverts || jeuActif, true, Palette.OrAccent);

            // Rangee secondaire compacte (Photo, Panne, Quiz pieces, Trois ans) quand Ateliers est deplie
            if (extrasOuverts)
            {
                Sep();
                OutilBtn("photo", Tr.T("Photo"), a.Photo.Entrer, false, true);
                OutilBtn("loupe", Tr.T("Panne"), () => { if (a.Panne.Actif) a.Panne.Abandonner(); else a.Panne.Commencer(); }, a.Panne.Actif,
                    a.Panne.Actif || (!activite && PanneMystere.Possible(a.Config)));
                OutilBtn("oeil", Tr.T("Quiz"), () => { if (a.Reconnaissance.Actif) a.Reconnaissance.Arreter(); else a.Reconnaissance.Commencer(); }, a.Reconnaissance.Actif,
                    a.Reconnaissance.Actif || (!activite && Reconnaissance.Possible(a.Config)));
                OutilBtn("calendrier", Tr.T("3 ans"), () => { if (a.Annees.Actif) a.Annees.Arreter(); else a.Annees.Commencer(); }, a.Annees.Actif,
                    a.Annees.Actif || (!activite && rapport.Pret));
            }
        }

        // ------------------------------------------------------------ fenetres modales V5

        public static bool RemplirModale(InterfaceAtelier ui)
        {
            var a = ui.atelier;
            if (a.Comprendre.Actif && a.OutilOuvert != Outil.Academie) return false;
            switch (a.OutilOuvert)
            {
                case Outil.Laboratoire: VueLaboratoire.Remplir(ui.modale, a); return true;
                case Outil.Recap: VueRecap.Remplir(ui.modale, a); return true;
                case Outil.VueIA: VueIA.Remplir(ui.modale, a); return true;
                case Outil.Carriere: VueCarriere.Remplir(ui.modale, a); return true;
                case Outil.Overclock: VueOverclock.Remplir(ui.modale, a); return true;
                case Outil.Academie: VueAcademie.Remplir(ui.modale, a); return true;
                case Outil.Presets: VuePresets.Remplir(ui.modale, a); return true;
            }
            return false;
        }

        // ------------------------------------------------------------ panneau flottant central (laisse la 3D visible!)

        public static bool RemplirFlottant(InterfaceAtelier ui)
        {
            var a = ui.atelier;
            if (a.Comprendre.Actif || a.Etat != EtatJeu.Atelier) return false;
            VisualElement p = ui.panneauFlottant;
            switch (a.OutilOuvert)
            {
                case Outil.StudioRgb: Preparer(p); VueStudioRgb.Remplir(p, a); return true;
                case Outil.Conseiller: Preparer(p); Conseil(p, a); return true;
                case Outil.ComparerMontages: Preparer(p); Comparer(p, a); return true;
                case Outil.Bios: Preparer(p); VueBios.Remplir(p, a); return true;
            }
            return false;
        }

        static void Preparer(VisualElement p)
        {
            p.Clear();
            p.style.display = DisplayStyle.Flex;
        }

        static VisualElement EnTete(VisualElement p, string titre, Atelier a, string picto = null)
        {
            var ligne = Ui.EnTete(picto, titre, () => a.Ouvrir(Outil.Aucun));
            p.Add(ligne);
            return ligne;
        }

        static ScrollView Defilant(VisualElement p, int hauteur)
        {
            var d = Ui.Defilement();
            d.style.maxHeight = hauteur;
            p.Add(d);
            return d;
        }

        // ------------------------------------------------------------ conseiller V5 (8 usages, 3 gammes + 1-clic Optimiser)

        static int budgetConseil = 2500;
        static Usage usageConseil = Usage.Jeu1440;
        static TrioPropositions trio;
        static int gammeChoisie = 1; // 0 Econome, 1 Equilibre, 2 Perf Max
        static Proposition propOptimisation;
        static string messageConseil;

        static void Conseil(VisualElement p, Atelier a)
        {
            EnTete(p, Tr.T("Conseiller de budget V5"), a, "conseiller");

            var ligneBudget = Ui.Ligne();
            ligneBudget.style.flexWrap = Wrap.Wrap;
            ligneBudget.Add(Etiquette(Tr.T("Budget")));
            foreach (int b in Conseiller.Budgets)
            {
                int valeur = b;
                var bouton = Ui.PetitBouton(Tr.Prix(b), () => { budgetConseil = valeur; trio = null; propOptimisation = null; messageConseil = null; a.RafraichirInterface(); }, budgetConseil == b);
                Ui.Marges(bouton, 0, 5, 4, 0);
                ligneBudget.Add(bouton);
            }
            p.Add(ligneBudget);

            var ligneUsage = Ui.Ligne();
            ligneUsage.style.flexWrap = Wrap.Wrap;
            ligneUsage.style.marginTop = 2;
            ligneUsage.Add(Etiquette(Tr.T("Usage")));
            foreach (Usage u in Enum.GetValues(typeof(Usage)))
            {
                var valeur = u;
                var bouton = Ui.PetitBouton(Conseiller.Nom(u), () => { usageConseil = valeur; trio = null; propOptimisation = null; messageConseil = null; a.RafraichirInterface(); }, usageConseil == u);
                Ui.Marges(bouton, 0, 5, 4, 0);
                ligneUsage.Add(bouton);
            }
            p.Add(ligneUsage);

            var actions = Ui.Ligne();
            actions.style.flexWrap = Wrap.Wrap;
            actions.style.marginTop = 6;
            var chercher = Ui.BoutonPicto("conseiller", Tr.T("Générer 3 gammes"), () =>
            {
                propOptimisation = null;
                trio = Conseiller.ProposerTrio(budgetConseil, usageConseil);
                gammeChoisie = trio.equilibre != null ? 1 : trio.econome != null ? 0 : 2;
                bool ok = trio.econome != null || trio.equilibre != null || trio.performanceMax != null;
                messageConseil = !ok
                    ? (trio.minimum > 0 ? Tr.T("Budget trop serré pour cet usage : minimum {0}.", Tr.Prix(trio.minimum)) : Tr.T("Aucun montage ne convient."))
                    : null;
                if (ok) { Sauvegardes.Stats.propositions++; Sauvegardes.EnregistrerStats(); }
                a.RafraichirInterface();
            }, trio == null && propOptimisation == null, 15);
            chercher.style.marginRight = 8;
            chercher.style.marginBottom = 4;
            actions.Add(chercher);

            bool peutOpt = a.Config.Nombre >= 4 && Diagnostic.Analyser(a.Config).Pret;
            var optimiser = Ui.BoutonPicto("optimiser", Tr.T("Optimiser mon PC (+300 €)"), () =>
            {
                trio = null;
                propOptimisation = Conseiller.Optimiser(a.Config, 300);
                messageConseil = propOptimisation == null ? Tr.T("Ton PC est déjà optimal dans cette enveloppe !") : null;
                a.RafraichirInterface();
            }, false, 15);
            optimiser.SetEnabled(peutOpt);
            optimiser.style.marginBottom = 4;
            actions.Add(optimiser);
            p.Add(actions);

            if (messageConseil != null) p.Add(Ui.Avertissement(messageConseil, Palette.Attention));

            Proposition active = propOptimisation;
            if (trio != null)
            {
                var cartes = Ui.Ligne();
                cartes.style.marginTop = 6;
                cartes.style.alignItems = Align.Stretch;
                Proposition[] listeTrio = { trio.econome, trio.equilibre, trio.performanceMax };
                string[] titresTrio = { Tr.T("Économe (-15 %)"), Tr.T("Équilibré"), Tr.T("Perf Max") };
                Color[] couleursTrio = { Palette.Valide, Palette.Accent, Palette.OrAccent };
                for (int i = 0; i < 3; i++)
                {
                    int idx = i;
                    var pr = listeTrio[i];
                    var c = new Button(() => { if (pr != null) { gammeChoisie = idx; a.RafraichirInterface(); } });
                    Ui.Nettoyer(c);
                    c.style.flexGrow = 1;
                    c.style.flexBasis = 0;
                    c.style.marginRight = i < 2 ? 6 : 0;
                    c.style.alignItems = Align.FlexStart;
                    Ui.Remplissage(c, 10, 7);
                    Ui.Arrondir(c, 8);
                    bool sel = gammeChoisie == i && pr != null;
                    c.style.backgroundColor = sel ? Palette.Alpha(couleursTrio[i], 0.16f) : Ui.FondCarte;
                    Ui.Border(c, sel ? 2 : 1, sel ? couleursTrio[i] : Ui.Trait);
                    c.SetEnabled(pr != null);
                    c.Add(Ui.TitreSection(titresTrio[i], couleursTrio[i]));
                    if (pr != null)
                    {
                        c.Add(Ui.Texte(Tr.Prix(pr.prix), 18, Palette.OrAccent, true));
                        c.Add(Ui.Texte(Tr.T("Score {0}/100", pr.score), 12, Palette.TexteDoux));
                    }
                    else c.Add(Ui.Texte(Tr.T("Hors budget"), 13, Palette.TexteDiscret));
                    cartes.Add(c);
                }
                p.Add(cartes);
                active = listeTrio[Mathf.Clamp(gammeChoisie, 0, 2)] ?? trio.equilibre ?? trio.econome ?? trio.performanceMax;
            }
            if (active == null) return;

            var def = Defilant(p, 150);
            def.style.marginTop = 6;
            foreach (var r in active.raisons) def.contentContainer.Add(Ui.LignePoint(r, Palette.Accent, Palette.Texte));

            var monter = Ui.Bouton(Tr.T("Monter cette configuration ({0})", Tr.Prix(active.prix)), () =>
            {
                var objectif = active.usage == Usage.IA ? Objectif.IA : Objectif.Gamer;
                a.Config.Remplacer(active.pieces, objectif, Finitions.Toutes, active.budget);
                a.Ouvrir(Outil.Aucun);
                a.Dire(Tr.T("Proposition montée, gestes compris. « Annuler » rend le montage précédent."), Niveau.Ok);
            }, true);
            monter.style.alignSelf = Align.FlexStart;
            monter.style.marginTop = 6;
            p.Add(monter);
        }

        static Label Etiquette(string texte)
        {
            var l = Ui.Texte(texte, 13, Palette.TexteDoux, true);
            l.style.width = 62;
            l.style.marginBottom = 4;
            return l;
        }

        // ------------------------------------------------------------ comparer deux montages (sauvegardes + Presets 2026)

        static int sourceA, sourceB = 1;

        static void Comparer(VisualElement p, Atelier a)
        {
            EnTete(p, Tr.T("Comparer des montages"), a, "comparer");
            var noms = new List<string> { Tr.T("Montage en cours") };
            var configs = new List<Configuration> { a.Config };
            if (presetCompare != null)
            {
                noms.Add(Tr.T("Galerie : {0}", presetCompare.nom));
                configs.Add(Presets.Assembler(presetCompare));
            }
            foreach (var s in Sauvegardes.Liste)
            {
                var c = new Configuration();
                Sauvegardes.Appliquer(s, c);
                noms.Add(s.nom);
                configs.Add(c);
            }
            // Ajoute 2 presets phares si le joueur n'a pas encore de sauvegardes
            if (configs.Count < 2 && Presets.Liste.Count > 0)
            {
                for (int i = 0; i < Mathf.Min(3, Presets.Liste.Count); i++)
                {
                    noms.Add(Tr.T("Galerie : {0}", Presets.Liste[i].nom));
                    configs.Add(Presets.Assembler(Presets.Liste[i]));
                }
            }
            sourceA = Mathf.Clamp(sourceA, 0, configs.Count - 1);
            sourceB = presetCompare != null ? 1 : Mathf.Clamp(sourceB, 0, configs.Count - 1);
            if (sourceA == sourceB) sourceB = (sourceA + 1) % configs.Count;

            VisualElement Choix(string titre, int actuel, Action<int> choisir)
            {
                var ligne = Ui.Ligne();
                ligne.style.flexWrap = Wrap.Wrap;
                ligne.Add(Etiquette(titre));
                for (int i = 0; i < noms.Count; i++)
                {
                    int index = i;
                    var b = Ui.PetitBouton(noms[i], () => { presetCompare = null; choisir(index); a.RafraichirInterface(); }, actuel == i);
                    Ui.Marges(b, 0, 5, 4, 0);
                    ligne.Add(b);
                }
                return ligne;
            }
            p.Add(Choix("A", sourceA, i => sourceA = i));
            p.Add(Choix("B", sourceB, i => sourceB = i));

            var ca = configs[sourceA];
            var cb = configs[sourceB];
            var ra = Diagnostic.Analyser(ca);
            var rb = Diagnostic.Analyser(cb);
            var ma = Mesures.Calculer(ca);
            var mb = Mesures.Calculer(cb);

            var tableau = Defilant(p, 240).contentContainer;
            void Ligne(string nom, string va, string vb, float na, float nb, int sens)
            {
                var ligne = Ui.Ligne();
                ligne.style.paddingTop = ligne.style.paddingBottom = 3;
                ligne.style.borderBottomWidth = 1;
                ligne.style.borderBottomColor = Ui.Trait;
                var n = Ui.SansTroncature(Ui.Paragraphe(nom, 13, Palette.TexteDoux));
                n.style.width = 200;
                n.style.flexShrink = 0;
                ligne.Add(n);
                Color Couleur(float x, float y) => sens == 0 || Mathf.Approximately(x, y) ? Palette.Texte : (x - y) * sens > 0 ? Palette.Valide : Palette.TexteDoux;
                foreach (var (v, x, y) in new[] { (va, na, nb), (vb, nb, na) })
                {
                    var cellule = Ui.SansTroncature(Ui.Paragraphe(v, 13, Couleur(x, y), sens != 0 && (x - y) * sens > 0));
                    cellule.style.flexGrow = 1;
                    cellule.style.flexBasis = 0;
                    ligne.Add(cellule);
                }
                tableau.Add(ligne);
            }
            Ligne(Tr.T("Prix"), Tr.Prix(ra.prixTotal), Tr.Prix(rb.prixTotal), ra.prixTotal, rb.prixTotal, -1);
            Ligne(Tr.T("TCO 5 ans"), Tr.Prix(Mathf.RoundToInt(ma.energie.tco5Ans)), Tr.Prix(Mathf.RoundToInt(mb.energie.tco5Ans)), ma.energie.tco5Ans, mb.energie.tco5Ans, -1);
            Ligne(Tr.T("Aptitude"), ra.score + "/100", rb.score + "/100", ra.score, rb.score, 1);
            Ligne(Tr.T("Moyenne 1440p (12 jeux)"), ma.FpsMoyen1440p + " FPS", mb.FpsMoyen1440p + " FPS", ma.FpsMoyen1440p, mb.FpsMoyen1440p, 1);
            Ligne(Tr.T("Équilibre CPU/GPU"), ma.goulot.equilibrePct + " %", mb.goulot.equilibrePct + " %", ma.goulot.equilibrePct, mb.goulot.equilibrePct, 1);
            Ligne(Tr.T("CPU / GPU en charge"), Mathf.RoundToInt(ma.TempCpu) + " / " + Mathf.RoundToInt(ma.TempGpu) + " °C", Mathf.RoundToInt(mb.TempCpu) + " / " + Mathf.RoundToInt(mb.TempGpu) + " °C", ma.TempCpu + ma.TempGpu, mb.TempCpu + mb.TempGpu, -1);
            Ligne(Tr.T("Bruit en charge"), Mathf.RoundToInt(ma.bruitDb) + " dB", Mathf.RoundToInt(mb.bruitDb) + " dB", ma.bruitDb, mb.bruitDb, -1);
            Ligne(Tr.T("À la prise"), ma.wattsPrise + " W", mb.wattsPrise + " W", ma.wattsPrise, mb.wattsPrise, -1);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var pa = ca.Obtenir(e);
                var pb = cb.Obtenir(e);
                if (pa == null && pb == null) continue;
                Ligne(Catalogue.Nom(e), pa != null ? Tr.T(pa.nom) : "—", pb != null ? Tr.T(pb.nom) : "—", pa == pb ? 0 : 1, 0, 0);
            }
        }

        // ------------------------------------------------------------ reconnaissance & panne & 3 ans (conserves + polish V5)

        public static void Reconnaitre(InterfaceAtelier ui)
        {
            var a = ui.atelier;
            var r = a.Reconnaissance;
            ui.titreBas.text = Tr.T("Reconnais la pièce");
            ui.infoBas.text = Tr.T("Manche {0} sur {1}  ·  {2} bonne(s) réponse(s)", r.Manche, Reconnaissance.Manches, r.Bonnes);
            ui.infoBas.style.color = Palette.TexteDoux;
            ui.ligneScore.style.display = DisplayStyle.None;
            var p = ui.listeBas;
            if (r.Termine)
            {
                p.Add(Ui.Paragraphe(Tr.T("Résultat : {0} sur {1}.", r.Bonnes, Reconnaissance.Manches), 19, r.Bonnes >= 8 ? Palette.Valide : Palette.OrAccent, true));
                p.Add(Ui.Paragraphe(Tr.T("Meilleur score : {0} sur {1}.", Sauvegardes.Stats.meilleureReconnaissance, Reconnaissance.Manches), 14, Palette.TexteDoux));
                var fin = Ui.Ligne();
                fin.style.marginTop = 8;
                var rejouer = Ui.Bouton(Tr.T("Rejouer"), r.Commencer, true);
                rejouer.style.marginRight = 8;
                fin.Add(rejouer);
                fin.Add(Ui.Bouton(Tr.T("Fermer"), r.Arreter));
                p.Add(fin);
                return;
            }
            p.Add(Ui.Paragraphe(Tr.T("Quelle est la pièce qui brille en doré ?"), 16, Palette.OrAccent, true));
            var choix = Ui.Ligne();
            choix.style.flexWrap = Wrap.Wrap;
            choix.style.marginTop = 6;
            foreach (var e in r.Choix)
            {
                var emplacement = e;
                bool plein = r.Repondu && e == r.Cible;
                var b = Ui.Bouton(Catalogue.Nom(e), () => r.Repondre(emplacement), plein);
                Ui.Marges(b, 0, 8, 6, 0);
                b.SetEnabled(!r.Repondu || e == r.Cible);
                choix.Add(b);
            }
            p.Add(choix);
            if (!r.Repondu) return;
            p.Add(Ui.Paragraphe(r.Juste ? Tr.T("Exact !") : Tr.T("Non, c'était : {0}.", Catalogue.Nom(r.Cible).ToLower()), 16, r.Juste ? Palette.Valide : Palette.Erreur, true));
            string role = Catalogue.Role(r.Cible);
            int point = role.IndexOf(". ");
            p.Add(Ui.SansTroncature(Ui.Paragraphe(point > 0 ? role.Substring(0, point + 1) : role, 13, Palette.TexteDoux)));
            var suite = Ui.Bouton(r.Manche >= Reconnaissance.Manches ? Tr.T("Voir le résultat") : Tr.T("Pièce suivante"), r.Suivante, true);
            suite.style.alignSelf = Align.FlexStart;
            suite.style.marginTop = 6;
            p.Add(suite);
        }

        public static void Panne(InterfaceAtelier ui)
        {
            var a = ui.atelier;
            var panne = a.Panne;
            ui.titreBas.text = Tr.T("Panne mystère");
            ui.infoBas.text = panne.Essais > 0 ? Tr.T("{0} essai(s)", panne.Essais) : "";
            ui.infoBas.style.color = Palette.TexteDoux;
            ui.ligneScore.style.display = DisplayStyle.None;
            var l = ui.listeBas;
            if (!panne.Observee)
            {
                l.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Un geste du montage a été défait en secret. Comme un vrai réparateur, allume le PC et observe ce qu'il fait : voyants, bips, image, messages."), 14, Palette.Texte)));
                var allumer = Ui.Bouton(Tr.T("Allumer le PC"), a.Banc.Allumer, true);
                allumer.style.alignSelf = Align.FlexStart;
                allumer.style.marginTop = 8;
                l.Add(allumer);
            }
            else
            {
                l.Add(Ui.Paragraphe(Tr.T("D'après ce que tu as vu, quel geste manque ?"), 14, Palette.OrAccent, true));
                var choix = Ui.Ligne();
                choix.style.flexWrap = Wrap.Wrap;
                choix.style.marginTop = 6;
                foreach (var f in panne.Choix)
                {
                    var geste = f;
                    var b = Ui.PetitBouton(Finitions.Nom(f), () => panne.Repondre(geste), false);
                    Ui.Marges(b, 0, 6, 6, 0);
                    choix.Add(b);
                }
                l.Add(choix);
            }
            var abandon = Ui.PetitBouton(Tr.T("Abandonner et voir la réponse"), panne.Abandonner);
            abandon.style.alignSelf = Align.FlexStart;
            abandon.style.marginTop = 6;
            l.Add(abandon);
        }

        public static void Annees(VisualElement p, Atelier a)
        {
            p.Clear();
            var m = a.Annees;
            int annee = MiseANiveau.AnneeCalendrier(m.Annee);
            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Texte(m.Fini ? Tr.T("Trois ans plus tard : le bilan") : Tr.T("Trois ans plus tard  ·  nous sommes en {0}", annee), 17, Palette.OrAccent, true));
            enTete.Add(Ui.PetitBouton(m.Fini ? Tr.T("Terminer") : Tr.T("Arrêter"), m.Arreter));
            p.Add(enTete);

            var frise = Ui.Ligne();
            frise.style.marginTop = 5;
            for (int i = 0; i < MiseANiveau.Duree; i++)
            {
                bool jouee = i < m.Reussites.Count;
                var pastille = Ui.Texte(MiseANiveau.AnneeCalendrier(i + 1).ToString(), 12, jouee ? Ui.TexteSurAccent : Palette.TexteDoux, true);
                pastille.style.backgroundColor = !jouee ? Ui.FondDiscret : m.Reussites[i] ? Palette.Valide : Palette.Erreur;
                Ui.Remplissage(pastille, 9, 2);
                pastille.style.marginRight = 6;
                Ui.Arrondir(pastille, 9);
                frise.Add(pastille);
            }
            p.Add(frise);

            string unite = a.Config.Objectif == Objectif.Gamer ? Tr.T("images/s dans le jeu d'aventure") : Tr.T("jetons/s sur le modèle moyen");
            if (m.Fini)
            {
                int bonnes = m.Reussites.Count(x => x);
                p.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Ton PC a suivi {0} année(s) sur {1}, pour {2} dépensés en améliorations.", bonnes, MiseANiveau.Duree, Tr.Prix(m.TotalDepense)), 14, Palette.Texte)));
                p.Add(Ui.SansTroncature(Ui.Paragraphe(bonnes == MiseANiveau.Duree ? Tr.T("Bien joué : acheter équilibré au départ, puis changer la bonne pièce au bon moment, coûte moins cher que tout racheter.")
                    : Tr.T("Astuce : la carte graphique vieillit le plus vite en jeu, la mémoire vidéo en IA. C'est souvent elle qu'il faut changer en premier."), 13, Palette.TexteDoux)));
                return;
            }
            int perf = m.PerformanceAnneeSuivante();
            p.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Les nouveautés de {0} demandent environ 30 % de puissance en plus. Ton PC y ferait {1} {2} (objectif : {3}).",
                annee + 1, perf, unite, m.Cible), 13, perf >= m.Cible ? Palette.Valide : Palette.Attention)));
            p.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Cagnotte : {0}  ·  dépensé cette année : {1}. Les pièces retirées ne rapportent rien.", Tr.Prix(m.Cagnotte), Tr.Prix(m.Depenses)), 13, Palette.TexteDoux)));
            string raison = m.Raison();
            var suivant = Ui.Bouton(Tr.T("Passer en {0}", annee + 1), m.AnneeSuivante, raison == null);
            suivant.SetEnabled(raison == null);
            suivant.style.alignSelf = Align.FlexStart;
            suivant.style.marginTop = 5;
            p.Add(suivant);
            if (raison != null) p.Add(Ui.SansTroncature(Ui.Paragraphe(raison, 12, Palette.Attention)));
        }
    }
}
