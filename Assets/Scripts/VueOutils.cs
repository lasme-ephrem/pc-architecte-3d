using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    public enum Outil { Aucun, ComparerMontages, Conseiller, Bios, Recap, VueIA, Laboratoire }

    // Barre d'outils de l'atelier (sous la vue 3D) et panneaux qu'elle ouvre au centre :
    // conseiller de budget, comparaison de montages, BIOS, reconnaissance des pieces, panne mystere, mise a niveau.
    public static class VueOutils
    {
        // ------------------------------------------------------------ barre

        public static void RemplirBarre(InterfaceAtelier ui, Rapport rapport)
        {
            var a = ui.atelier;
            var barre = ui.barreOutils;
            barre.Clear();
            bool visible = !a.Comprendre.Actif && a.Etat == EtatJeu.Atelier;
            barre.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            bool activite = a.ActiviteEnCours;

            // Un outil : son pictogramme au-dessus de son nom. L'outil en cours est teinte de bleu.
            void Outil(string picto, string nom, Action action, bool actif, bool permis)
            {
                var b = new Button(action);
                Ui.Nettoyer(b);
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                b.style.width = 76;
                b.style.flexShrink = 1;
                Ui.Remplissage(b, 2, 6);
                Ui.Arrondir(b, 6);
                Ui.Douceur(b);
                Color repos = actif ? Palette.Alpha(Palette.Accent, 0.18f) : Color.clear;
                Color encre = actif ? Palette.Accent : Palette.Texte;
                b.style.backgroundColor = repos;
                var dessin = Pictos.Creer(picto, 22, encre);
                b.Add(dessin);
                var texte = Ui.Texte(nom, 11, actif ? Palette.Accent : Palette.TexteDoux, true);
                texte.pickingMode = PickingMode.Ignore;
                texte.style.marginTop = 3;
                texte.style.unityTextAlign = TextAnchor.MiddleCenter;
                b.Add(texte);
                b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
                b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = repos);
                Ui.SuivreFocus(b);
                b.SetEnabled(permis);
                barre.Add(b);
            }
            void Separation()
            {
                var s = new VisualElement();
                s.style.width = 1;
                s.style.height = 30;
                s.style.backgroundColor = Ui.Trait;
                s.style.marginLeft = s.style.marginRight = 5;
                barre.Add(s);
            }

            Outil("annuler", Tr.T("Annuler"), a.Historique.Annuler, false, a.Historique.PeutAnnuler && !a.Panne.Actif);
            Outil("retablir", Tr.T("Rétablir"), a.Historique.Retablir, false, a.Historique.PeutRetablir && !a.Panne.Actif);
            Separation();
            Outil("eclatee", Tr.T("Vue éclatée"), a.Eclatee.Basculer, a.Eclatee.Actif, !a.Reconnaissance.Actif);
            if (a.Config.Objectif == Objectif.IA)
                Outil("couches", Tr.T("Vue IA"), () => a.Ouvrir(PCArchitecte.Outil.VueIA), a.OutilOuvert == PCArchitecte.Outil.VueIA, a.Config.Obtenir(Emplacement.CarteGraphique) != null);
            Outil("photo", Tr.T("Photo"), a.Photo.Entrer, false, true);
            Outil("bios", Tr.T("BIOS"), () => a.Ouvrir(PCArchitecte.Outil.Bios), a.OutilOuvert == PCArchitecte.Outil.Bios, rapport.Pret && !a.Panne.Actif);
            Separation();
            Outil("graphique", Tr.T("Labo"), () => a.Ouvrir(PCArchitecte.Outil.Laboratoire), a.OutilOuvert == PCArchitecte.Outil.Laboratoire, !a.Panne.Actif && !a.Reconnaissance.Actif);
            Outil("comparer", Tr.T("Comparer"), () => a.Ouvrir(PCArchitecte.Outil.ComparerMontages), a.OutilOuvert == PCArchitecte.Outil.ComparerMontages, true);
            Outil("conseiller", Tr.T("Conseiller"), () => a.Ouvrir(PCArchitecte.Outil.Conseiller), a.OutilOuvert == PCArchitecte.Outil.Conseiller, !activite);
            Separation();
            Outil("loupe", Tr.T("Panne"), () => { if (a.Panne.Actif) a.Panne.Abandonner(); else a.Panne.Commencer(); }, a.Panne.Actif,
                a.Panne.Actif || (!activite && PanneMystere.Possible(a.Config)));
            Outil("oeil", Tr.T("Quiz pièces"), () => { if (a.Reconnaissance.Actif) a.Reconnaissance.Arreter(); else a.Reconnaissance.Commencer(); }, a.Reconnaissance.Actif,
                a.Reconnaissance.Actif || (!activite && Reconnaissance.Possible(a.Config)));
            Outil("calendrier", Tr.T("Trois ans"), () => { if (a.Annees.Actif) a.Annees.Arreter(); else a.Annees.Commencer(); }, a.Annees.Actif,
                a.Annees.Actif || (!activite && rapport.Pret));
        }

        // ------------------------------------------------------------ fenetre modale

        // Remplit la grande fenetre du centre si un outil la demande. Renvoie vrai s'il l'a fait.
        public static bool RemplirModale(InterfaceAtelier ui)
        {
            var a = ui.atelier;
            if (a.Comprendre.Actif) return false;
            switch (a.OutilOuvert)
            {
                case PCArchitecte.Outil.Laboratoire: VueLaboratoire.Remplir(ui.modale, a); return true;
                case PCArchitecte.Outil.Recap: VueRecap.Remplir(ui.modale, a); return true;
                case PCArchitecte.Outil.VueIA: VueIA.Remplir(ui.modale, a); return true;
            }
            return false;
        }

        // ------------------------------------------------------------ panneau central

        // Remplit le panneau flottant si un outil ou un jeu le demande. Renvoie vrai s'il l'a fait.
        public static bool RemplirFlottant(InterfaceAtelier ui)
        {
            var a = ui.atelier;
            if (a.Comprendre.Actif || a.Etat != EtatJeu.Atelier) return false;
            VisualElement p = ui.panneauFlottant;
            switch (a.OutilOuvert)
            {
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

        // ------------------------------------------------------------ conseiller

        static int budgetConseil = 2500;
        static Usage usageConseil = Usage.Jeu1440;
        static Proposition proposition;
        static string messageConseil;

        static void Conseil(VisualElement p, Atelier a)
        {
            EnTete(p, Tr.T("Conseiller de budget"), a, "conseiller");
            p.Add(Ui.Paragraphe(Tr.T("Donne un budget et un usage : le conseiller cherche le montage le plus apte qui tient dedans, et explique chaque choix. Pour le jeu, l'écran est compris dans le budget."), 14, Palette.TexteDoux));

            var ligneBudget = Ui.Ligne();
            ligneBudget.style.marginTop = 10;
            ligneBudget.style.flexWrap = Wrap.Wrap;
            ligneBudget.Add(Etiquette(Tr.T("Budget")));
            foreach (int b in Conseiller.Budgets)
            {
                int valeur = b;
                var bouton = Ui.PetitBouton(Tr.Prix(b), () => { budgetConseil = valeur; proposition = null; messageConseil = null; a.RafraichirInterface(); }, budgetConseil == b);
                Ui.Marges(bouton, 0, 6, 4, 0);
                ligneBudget.Add(bouton);
            }
            p.Add(ligneBudget);

            var ligneUsage = Ui.Ligne();
            ligneUsage.style.flexWrap = Wrap.Wrap;
            ligneUsage.Add(Etiquette(Tr.T("Usage")));
            foreach (Usage u in Enum.GetValues(typeof(Usage)))
            {
                var valeur = u;
                var bouton = Ui.PetitBouton(Conseiller.Nom(u), () => { usageConseil = valeur; proposition = null; messageConseil = null; a.RafraichirInterface(); }, usageConseil == u);
                Ui.Marges(bouton, 0, 6, 4, 0);
                ligneUsage.Add(bouton);
            }
            p.Add(ligneUsage);

            var chercher = Ui.Bouton(Tr.T("Proposer un montage"), () =>
            {
                proposition = Conseiller.Proposer(budgetConseil, usageConseil, out int minimum);
                messageConseil = proposition == null
                    ? (minimum > 0 ? Tr.T("Budget trop serré pour cet usage : le montage le moins cher qui convient coûte {0}.", Tr.Prix(minimum)) : Tr.T("Aucun montage ne convient."))
                    : null;
                if (proposition != null) { Sauvegardes.Stats.propositions++; Sauvegardes.EnregistrerStats(); }
                a.RafraichirInterface();
            }, proposition == null);
            chercher.style.alignSelf = Align.FlexStart;
            chercher.style.marginTop = 6;
            p.Add(chercher);

            if (messageConseil != null) p.Add(Ui.Avertissement(messageConseil, Palette.Attention));
            if (proposition == null) return;

            var bilan = Ui.Ligne();
            bilan.style.marginTop = 10;
            bilan.Add(Ui.Texte(Tr.Prix(proposition.prix), 24, Palette.Or, true));
            var reste = Ui.Texte("  " + Tr.T("Il reste {0}", Tr.Prix(proposition.budget - proposition.prix)) + "  ·  " +
                (usageConseil == Usage.IA ? Tr.T("Aptitude à l'IA") : Tr.T("Aptitude au jeu")) + " " + Tr.T("{0} / 100", proposition.score), 15, Palette.TexteDoux);
            bilan.Add(reste);
            p.Add(bilan);
            if (usageConseil != Usage.IA && proposition.mesures.jeux.Count > 1)
                p.Add(Ui.Paragraphe(Tr.T("Jeu d'aventure : environ {0} images par seconde sur l'écran proposé.", proposition.mesures.jeux[1].imagesAffichees), 14, Palette.Valide));
            else if (proposition.mesures.ia.Count > 1)
                p.Add(Ui.Paragraphe(Tr.T("Modèle moyen : environ {0} jetons par seconde.", Mathf.RoundToInt(proposition.mesures.ia[1].jetonsParSeconde)), 14, Palette.Valide));

            var liste = Defilant(p, 230);
            liste.style.marginTop = 6;
            foreach (var r in proposition.raisons) liste.contentContainer.Add(Ui.LignePoint(r, Palette.Accent, Palette.Texte));

            var monter = Ui.Bouton(Tr.T("Monter cette proposition (remplace le montage en cours)"), () =>
            {
                var objectif = usageConseil == Usage.IA ? Objectif.IA : Objectif.Gamer;
                a.Config.Remplacer(proposition.pieces, objectif, Finitions.Toutes, budgetConseil);
                a.Ouvrir(Outil.Aucun);
                a.Dire(Tr.T("Proposition montée, gestes compris. « Annuler » rend le montage précédent."), Niveau.Ok);
            }, true);
            monter.style.alignSelf = Align.FlexStart;
            monter.style.marginTop = 8;
            p.Add(monter);
        }

        static Label Etiquette(string texte)
        {
            var l = Ui.Texte(texte, 14, Palette.TexteDoux, true);
            l.style.width = 70;
            l.style.marginBottom = 4;
            return l;
        }

        // ------------------------------------------------------------ comparer deux montages

        static int sourceA, sourceB = 1;

        static void Comparer(VisualElement p, Atelier a)
        {
            EnTete(p, Tr.T("Comparer des montages"), a, "comparer");
            var noms = new List<string> { Tr.T("Montage en cours") };
            var configs = new List<Configuration> { a.Config };
            foreach (var s in Sauvegardes.Liste)
            {
                var c = new Configuration();
                Sauvegardes.Appliquer(s, c);
                noms.Add(s.nom);
                configs.Add(c);
            }
            if (configs.Count < 2)
            {
                p.Add(Ui.Paragraphe(Tr.T("Enregistre au moins un montage (Menu, onglet Partie) pour le comparer au montage en cours."), 15, Palette.TexteDoux));
                return;
            }
            sourceA = Mathf.Clamp(sourceA, 0, configs.Count - 1);
            sourceB = Mathf.Clamp(sourceB, 0, configs.Count - 1);
            if (sourceA == sourceB) sourceB = (sourceA + 1) % configs.Count;

            VisualElement Choix(string titre, int actuel, Action<int> choisir)
            {
                var ligne = Ui.Ligne();
                ligne.style.flexWrap = Wrap.Wrap;
                ligne.Add(Etiquette(titre));
                for (int i = 0; i < noms.Count; i++)
                {
                    int index = i;
                    var b = Ui.PetitBouton(noms[i], () => { choisir(index); a.RafraichirInterface(); }, actuel == i);
                    Ui.Marges(b, 0, 6, 4, 0);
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

            var tableau = Defilant(p, 330).contentContainer;
            void Ligne(string nom, string va, string vb, float na, float nb, int sens)
            {
                var ligne = Ui.Ligne();
                ligne.style.paddingTop = ligne.style.paddingBottom = 3;
                ligne.style.borderBottomWidth = 1;
                ligne.style.borderBottomColor = Ui.Trait;
                var n = Ui.Paragraphe(nom, 14, Palette.TexteDoux);
                n.style.width = 230;
                ligne.Add(n);
                Color Couleur(float x, float y) => sens == 0 || Mathf.Approximately(x, y) ? Palette.Texte : (x - y) * sens > 0 ? Palette.Valide : Palette.TexteDoux;
                foreach (var (v, x, y) in new[] { (va, na, nb), (vb, nb, na) })
                {
                    var cellule = Ui.Paragraphe(v, 14, Couleur(x, y), sens != 0 && (x - y) * sens > 0);
                    cellule.style.flexGrow = 1;
                    cellule.style.flexBasis = 0;
                    ligne.Add(cellule);
                }
                tableau.Add(ligne);
            }
            Ligne(Tr.T("Prix"), Tr.Prix(ra.prixTotal), Tr.Prix(rb.prixTotal), ra.prixTotal, rb.prixTotal, -1);
            Ligne(Tr.T("Démarre"), ra.Pret ? Tr.T("oui") : Tr.T("non"), rb.Pret ? Tr.T("oui") : Tr.T("non"), ra.Pret ? 1 : 0, rb.Pret ? 1 : 0, 1);
            Ligne(Tr.T("Aptitude ({0})", ca.Objectif == Objectif.Gamer ? Tr.T("jeu") : Tr.T("IA")), ra.score.ToString(), rb.score.ToString(), ra.score, rb.score, 1);
            for (int i = 0; i < Mathf.Min(ma.jeux.Count, mb.jeux.Count); i++)
                Ligne(ma.jeux[i].jeu, Tr.T("{0} images/s", ma.jeux[i].imagesAffichees), Tr.T("{0} images/s", mb.jeux[i].imagesAffichees), ma.jeux[i].imagesAffichees, mb.jeux[i].imagesAffichees, 1);
            for (int i = 0; i < Mathf.Min(ma.ia.Count, mb.ia.Count); i++)
            {
                string Texte(LigneIA l) => !l.seCharge ? Tr.T("ne se charge pas") : Tr.T("{0} jetons/s", l.jetonsParSeconde >= 10 ? Mathf.RoundToInt(l.jetonsParSeconde).ToString() : l.jetonsParSeconde.ToString("0.0"));
                Ligne(ma.ia[i].modele, Texte(ma.ia[i]), Texte(mb.ia[i]), ma.ia[i].jetonsParSeconde, mb.ia[i].jetonsParSeconde, 1);
            }
            Ligne(Tr.T("Processeur en charge"), Mathf.RoundToInt(ma.temperatureProcesseur) + " °C", Mathf.RoundToInt(mb.temperatureProcesseur) + " °C", ma.temperatureProcesseur, mb.temperatureProcesseur, -1);
            Ligne(Tr.T("Carte graphique en charge"), Mathf.RoundToInt(ma.temperatureCarteGraphique) + " °C", Mathf.RoundToInt(mb.temperatureCarteGraphique) + " °C", ma.temperatureCarteGraphique, mb.temperatureCarteGraphique, -1);
            Ligne(Tr.T("Bruit en charge"), Mathf.RoundToInt(ma.bruitDb) + " dB", Mathf.RoundToInt(mb.bruitDb) + " dB", ma.bruitDb, mb.bruitDb, -1);
            Ligne(Tr.T("Consommation à la prise"), ma.wattsPrise + " W", mb.wattsPrise + " W", ma.wattsPrise, mb.wattsPrise, -1);
            Ligne(Tr.T("Électricité par an"), Tr.Prix(Mathf.RoundToInt(ma.coutAnnuel)), Tr.Prix(Mathf.RoundToInt(mb.coutAnnuel)), ma.coutAnnuel, mb.coutAnnuel, -1);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var pa = ca.Obtenir(e);
                var pb = cb.Obtenir(e);
                if (pa == null && pb == null) continue;
                bool pareil = pa == pb;
                Ligne(Catalogue.Nom(e), pa != null ? Tr.T(pa.nom) : "—", pb != null ? Tr.T(pb.nom) : "—", pareil ? 0 : 1, 0, 0);
            }
        }

        // ------------------------------------------------------------ reconnaissance

        // Dans le panneau du bas : la piece doree reste bien visible dans la vue 3D.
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
                p.Add(Ui.Paragraphe(Tr.T("Résultat : {0} sur {1}.", r.Bonnes, Reconnaissance.Manches), 20, r.Bonnes >= 8 ? Palette.Valide : Palette.Or, true));
                p.Add(Ui.Paragraphe(Tr.T("Meilleur score : {0} sur {1}.", Sauvegardes.Stats.meilleureReconnaissance, Reconnaissance.Manches), 14, Palette.TexteDoux));
                var fin = Ui.Ligne();
                fin.style.marginTop = 10;
                var rejouer = Ui.Bouton(Tr.T("Rejouer"), r.Commencer, true);
                rejouer.style.marginRight = 8;
                fin.Add(rejouer);
                fin.Add(Ui.Bouton(Tr.T("Fermer"), r.Arreter));
                p.Add(fin);
                return;
            }
            p.Add(Ui.Paragraphe(Tr.T("Quelle est la pièce qui brille en doré ?"), 17, Palette.Or, true));
            var choix = Ui.Ligne();
            choix.style.flexWrap = Wrap.Wrap;
            choix.style.marginTop = 8;
            foreach (var e in r.Choix)
            {
                var emplacement = e;
                bool plein = r.Repondu && e == r.Cible;
                var b = Ui.Bouton(Catalogue.Nom(e), () => r.Repondre(emplacement), plein);
                Ui.Marges(b, 0, 8, 8, 0);
                b.SetEnabled(!r.Repondu || e == r.Cible);
                choix.Add(b);
            }
            p.Add(choix);
            if (!r.Repondu) return;
            p.Add(Ui.Paragraphe(r.Juste ? Tr.T("Exact !") : Tr.T("Non, c'était : {0}.", Catalogue.Nom(r.Cible).ToLower()), 17, r.Juste ? Palette.Valide : Palette.Erreur, true));
            string role = Catalogue.Role(r.Cible);
            int point = role.IndexOf(". ");
            p.Add(Ui.Paragraphe(point > 0 ? role.Substring(0, point + 1) : role, 14, Palette.TexteDoux));
            var suite = Ui.Bouton(r.Manche >= Reconnaissance.Manches ? Tr.T("Voir le résultat") : Tr.T("Pièce suivante"), r.Suivante, true);
            suite.style.alignSelf = Align.FlexStart;
            suite.style.marginTop = 8;
            p.Add(suite);
        }

        // ------------------------------------------------------------ panne mystere (panneau du bas)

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
                l.Add(Ui.Paragraphe(Tr.T("Un geste du montage a été défait en secret. Comme un vrai réparateur, allume le PC et observe ce qu'il fait : voyants, bips, image, messages."), 15, Palette.Texte));
                var allumer = Ui.Bouton(Tr.T("Allumer le PC"), a.Banc.Allumer, true);
                allumer.style.alignSelf = Align.FlexStart;
                allumer.style.marginTop = 8;
                l.Add(allumer);
            }
            else
            {
                l.Add(Ui.Paragraphe(Tr.T("D'après ce que tu as vu, quel geste manque ?"), 15, Palette.Or, true));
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

        // ------------------------------------------------------------ mise a niveau (panneau du haut)

        public static void Annees(VisualElement p, Atelier a)
        {
            p.Clear();
            var m = a.Annees;
            int annee = MiseANiveau.AnneeCalendrier(m.Annee);
            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Texte(m.Fini ? Tr.T("Trois ans plus tard : le bilan") : Tr.T("Trois ans plus tard  ·  nous sommes en {0}", annee), 18, Palette.Or, true));
            enTete.Add(Ui.PetitBouton(m.Fini ? Tr.T("Terminer") : Tr.T("Arrêter"), m.Arreter));
            p.Add(enTete);

            // Une pastille par annee jouee : verte si le PC suivait, rouge sinon.
            var frise = Ui.Ligne();
            frise.style.marginTop = 6;
            for (int i = 0; i < MiseANiveau.Duree; i++)
            {
                bool jouee = i < m.Reussites.Count;
                var pastille = Ui.Texte(MiseANiveau.AnneeCalendrier(i + 1).ToString(), 13, jouee ? Palette.Ombre : Palette.TexteDoux, true);
                pastille.style.backgroundColor = !jouee ? Ui.FondDiscret : m.Reussites[i] ? Palette.Valide : Palette.Erreur;
                pastille.style.paddingLeft = pastille.style.paddingRight = 9;
                pastille.style.paddingTop = pastille.style.paddingBottom = 2;
                pastille.style.marginRight = 6;
                Ui.Arrondir(pastille, 9);
                frise.Add(pastille);
            }
            p.Add(frise);

            string unite = a.Config.Objectif == Objectif.Gamer ? Tr.T("images/s dans le jeu d'aventure") : Tr.T("jetons/s sur le modèle moyen");
            if (m.Fini)
            {
                int bonnes = m.Reussites.Count(x => x);
                p.Add(Ui.Paragraphe(Tr.T("Ton PC a suivi {0} année(s) sur {1}, pour {2} dépensés en améliorations.", bonnes, MiseANiveau.Duree, Tr.Prix(m.TotalDepense)), 15, Palette.Texte));
                p.Add(Ui.Paragraphe(bonnes == MiseANiveau.Duree ? Tr.T("Bien joué : acheter équilibré au départ, puis changer la bonne pièce au bon moment, coûte moins cher que tout racheter.")
                    : Tr.T("Astuce : la carte graphique vieillit le plus vite en jeu, la mémoire vidéo en IA. C'est souvent elle qu'il faut changer en premier."), 14, Palette.TexteDoux));
                return;
            }
            int perf = m.PerformanceAnneeSuivante();
            p.Add(Ui.Paragraphe(Tr.T("Les nouveautés de {0} demandent environ 30 % de puissance en plus. Ton PC y ferait {1} {2} (objectif : {3}).",
                annee + 1, perf, unite, m.Cible), 14, perf >= m.Cible ? Palette.Valide : Palette.Attention));
            p.Add(Ui.Paragraphe(Tr.T("Cagnotte : {0}  ·  dépensé cette année : {1}. Les pièces retirées ne rapportent rien.", Tr.Prix(m.Cagnotte), Tr.Prix(m.Depenses)), 14, Palette.TexteDoux));
            string raison = m.Raison();
            var suivant = Ui.Bouton(Tr.T("Passer en {0}", annee + 1), m.AnneeSuivante, raison == null);
            suivant.SetEnabled(raison == null);
            suivant.style.alignSelf = Align.FlexStart;
            suivant.style.marginTop = 6;
            p.Add(suivant);
            if (raison != null) p.Add(Ui.Paragraphe(raison, 13, Palette.Attention));
        }
    }
}
