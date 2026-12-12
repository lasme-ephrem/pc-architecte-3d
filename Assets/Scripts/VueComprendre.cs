using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Mode Comprendre V5 : 16 scenarios animes a gauche, etapes expliquees + glossaire enrichi a droite,
    // jauges temps reel et vue interieure interactive en bas.
    public static class VueComprendre
    {
        static string termeOuvert;

        public static void Remplir(InterfaceAtelier ui)
        {
            var atelier = ui.atelier;
            var comprendre = ui.comprendre;

            ui.aide.text = Tr.T("Glisser : tourner la vue  ·  Molette : zoomer  ·  Clic sur une pièce : voir son intérieur");
            ui.titreGauche.text = Tr.T("Scénarios ({0})", comprendre.Scenarios.Count > 0 ? comprendre.Scenarios.Count : BibliothequeQuiz.NombreScenarios);
            ui.titreBas.text = Tr.T("Ce que la machine utilise");
            ui.infoBas.style.color = Palette.TexteDoux;

            if (comprendre.Blocage != null)
            {
                ui.titreDroite.text = Tr.T("PC éteint");
                ui.texteDroite.text = Tr.T("Le mode Comprendre montre un ordinateur en marche : il faut d'abord qu'il soit complet, compatible et branché.");
                ui.listeDroite.Add(Ui.Avertissement(comprendre.Blocage, Palette.Attention));
                var retour = Ui.Bouton(Tr.T("Retour au montage"), () => comprendre.Activer(false), true);
                retour.style.alignSelf = Align.FlexStart;
                ui.listeDroite.Add(retour);
                ui.infoBas.text = "";
                ui.listeBas.Add(Ui.LignePoint(Tr.T("Rien ne circule tant que le PC ne démarre pas."), Palette.TexteDoux, Palette.TexteDoux));
                return;
            }

            for (int i = 0; i < comprendre.Scenarios.Count; i++)
            {
                int index = i;
                var s = comprendre.Scenarios[i];
                bool choisi = i == comprendre.IndexScenario;
                int note = Sauvegardes.NoteQuiz(i);
                Color pastilleCol = choisi ? Palette.Accent : note >= 3 ? Palette.Valide : i >= 11 ? Palette.AccentIA : Palette.OrAccent;
                ui.listeGauche.Add(Ui.LigneNumerotee((i + 1).ToString(), s.nom, s.resume, choisi,
                    pastilleCol, Palette.TexteDoux, () => { termeOuvert = null; comprendre.ChoisirScenario(index); }));
            }
            ui.piedGauche.Add(Legende());

            var scenario = comprendre.ScenarioCourant;
            var etape = comprendre.EtapeCourante;
            ui.titreDroite.text = scenario.nom;
            ui.texteDroite.text = scenario.resume;

            var commandes = Ui.Ligne();
            commandes.style.marginBottom = 8;
            commandes.style.flexWrap = Wrap.Wrap;
            var precedent = Ui.PetitBouton(Tr.T("Précédent"), () => { termeOuvert = null; comprendre.Precedent(); });
            precedent.SetEnabled(comprendre.IndexEtape > 0);
            bool derniere = comprendre.IndexEtape >= scenario.etapes.Count - 1;
            var suivant = Ui.PetitBouton(Tr.T("Suivant"), () => { termeOuvert = null; comprendre.Suivant(); }, !derniere);
            suivant.SetEnabled(!derniere);
            suivant.style.marginLeft = 6;
            var auto = Ui.PetitBouton(comprendre.LectureAuto ? Tr.T("Pause") : Tr.T("Lecture auto"), comprendre.BasculerLectureAuto, comprendre.LectureAuto);
            auto.style.marginLeft = 6;
            commandes.Add(precedent);
            commandes.Add(suivant);
            commandes.Add(auto);
            ui.outilsDroite.Add(commandes);

            int meilleure = Sauvegardes.NoteQuiz(comprendre.IndexScenario);
            if (derniere || meilleure >= 0)
            {
                var ligneQuiz = Ui.Ligne();
                ligneQuiz.style.marginBottom = 8;
                var quiz = Ui.PetitBouton(Tr.T("Faire le quiz"), comprendre.OuvrirQuiz, derniere && meilleure < 3);
                quiz.style.marginRight = 8;
                ligneQuiz.Add(quiz);
                if (meilleure >= 0) ligneQuiz.Add(Ui.Pilule(Tr.T("Meilleur : {0}/3", meilleure), meilleure >= 3 ? Palette.Valide : Palette.TexteDoux));
                ui.outilsDroite.Add(ligneQuiz);
            }

            for (int i = 0; i < scenario.etapes.Count; i++)
                ui.listeDroite.Add(CarteEtape(ui, i, scenario.etapes[i], i == comprendre.IndexEtape));

            var cpu = atelier.Config.Obtenir(Emplacement.Processeur);
            var ram = atelier.Config.Obtenir(Emplacement.Memoire);
            var gpu = atelier.Config.Obtenir(Emplacement.CarteGraphique);
            ui.infoBas.text = Tr.T("Étape {0} sur {1}", comprendre.IndexEtape + 1, scenario.etapes.Count);
            ui.listeBas.Add(LigneCoeurs(etape.coeurs, cpu.coeurs));
            ui.listeBas.Add(LigneMemoire(Tr.T("Mémoire vive"), etape.ramGo, ram.capaciteGo));
            ui.listeBas.Add(LigneMemoire(Tr.T("Mémoire vidéo"), etape.vramGo, comprendre.ScenarioCourant.calculReparti ? IA.MemoireVideo(atelier.Config) : gpu.vramGo));

            var ouvrir = Ui.Ligne();
            ouvrir.style.marginTop = 8;
            ouvrir.style.flexWrap = Wrap.Wrap;
            var invite = Ui.Texte(Tr.T("Voir l'intérieur :"), 13, Palette.TexteDoux, true);
            invite.style.marginRight = 8;
            ouvrir.Add(invite);
            foreach (var e in VueInterieure.Pieces)
            {
                var emplacement = e;
                var bouton = Ui.PetitBouton(Catalogue.Nom(e), () => comprendre.OuvrirInterieur(emplacement), comprendre.Interieur == e);
                Ui.Marges(bouton, 0, 5, 4, 0);
                ouvrir.Add(bouton);
            }
            ui.listeBas.Add(ouvrir);

            if (comprendre.Quiz != null)
            {
                ui.panneauFlottant.style.display = DisplayStyle.Flex;
                VueDefi.Quiz(ui.panneauFlottant, comprendre);
            }
            else if (comprendre.Interieur.HasValue)
            {
                ui.panneauFlottant.style.display = DisplayStyle.Flex;
                VueInterieure.Remplir(ui.panneauFlottant, atelier.Config.Obtenir(comprendre.Interieur.Value), etape, comprendre, atelier.Config, comprendre.FermerInterieur);
            }
        }

        static VisualElement CarteEtape(InterfaceAtelier ui, int index, Etape etape, bool courante)
        {
            var comprendre = ui.comprendre;
            var carte = Ui.CarteVitree(courante ? Palette.Accent : (Color?)null, !courante);
            carte.style.marginBottom = 7;
            carte.Add(Ui.SansTroncature(Ui.Paragraphe($"{index + 1}. {etape.titre}", 15, courante ? Palette.Texte : Palette.TexteDoux, true)));
            if (!courante)
            {
                carte.AddToClassList(Pointeur.Cliquable);
                carte.RegisterCallback<ClickEvent>(_ => { termeOuvert = null; comprendre.ChoisirEtape(index); });
                return carte;
            }

            var texte = Ui.SansTroncature(Ui.Paragraphe(etape.texte, 14, Palette.Texte));
            texte.style.marginTop = 4;
            carte.Add(texte);
            if (!string.IsNullOrEmpty(etape.alerte))
            {
                var alerte = Ui.Avertissement(etape.alerte, Palette.Erreur);
                alerte.style.marginTop = 6;
                alerte.style.marginBottom = 0;
                carte.Add(alerte);
            }

            if (etape.liens.Count > 0)
            {
                var titre = Ui.TitreSection(Tr.T("Ce qui circule"));
                titre.style.marginTop = 7;
                carte.Add(titre);
                foreach (var lien in etape.liens)
                {
                    var liaison = Debits.De(lien, ui.atelier.Config);
                    string ligne = Tr.T("{0} vers {1} : {2}", Comprendre.Nom(lien.de), Comprendre.Nom(lien.vers).ToLower(), liaison.nom)
                        + (string.IsNullOrEmpty(liaison.debit) ? "" : ", " + liaison.debit);
                    carte.Add(Ui.LignePoint(ligne, lien.sature ? Palette.Erreur : lien.couleur, Palette.TexteDoux));
                }
            }

            var termes = Glossaire.Dans(etape.titre + " " + etape.texte + " " + etape.alerte);
            if (termes.Count > 0)
            {
                var mots = Ui.Ligne();
                mots.style.flexWrap = Wrap.Wrap;
                mots.style.marginTop = 8;
                var invite = Ui.Texte(Tr.T("Glossaire :"), 12, Palette.TexteDoux, true);
                invite.style.marginRight = 6;
                mots.Add(invite);
                foreach (var t in termes)
                {
                    string mot = t.mot;
                    var b = Ui.PetitBouton(mot, () => { termeOuvert = termeOuvert == mot ? null : mot; ui.Rafraichir(); }, termeOuvert == mot);
                    Ui.Remplissage(b, 8, 3);
                    Ui.Marges(b, 0, 4, 4, 0);
                    mots.Add(b);
                }
                carte.Add(mots);
                foreach (var t in termes)
                    if (t.mot == termeOuvert)
                    {
                        var defBox = new VisualElement();
                        defBox.style.backgroundColor = Ui.FondRail;
                        Ui.Remplissage(defBox, 10, 7);
                        Ui.Arrondir(defBox, 8);
                        defBox.style.marginTop = 4;
                        defBox.Add(Ui.SansTroncature(Ui.Paragraphe(t.mot + " : " + t.definition, 13, Palette.Texte)));
                        if (!string.IsNullOrEmpty(t.exemple))
                        {
                            var ex = Ui.SansTroncature(Ui.Paragraphe(t.exemple, 12, Palette.Accent));
                            ex.style.marginTop = 3;
                            defBox.Add(ex);
                        }
                        carte.Add(defBox);
                    }
            }
            return carte;
        }

        static VisualElement Legende()
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 8;
            bloc.style.paddingTop = 7;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Ui.Trait;
            bool formes = Reglages.FormesRenforcees;
            bloc.Add(Ui.LignePoint(Tr.T("Énergie électrique") + (formes ? Tr.T(" (cubes)") : ""), Palette.OrAccent, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Données") + (formes ? Tr.T(" (billes)") : ""), Palette.Accent, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Image vers l'écran") + (formes ? Tr.T(" (bâtonnets)") : ""), Palette.Valide, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Goulot : ça bouchonne") + (formes ? Tr.T(" (gros cubes)") : ""), Palette.Erreur, Palette.TexteDoux));
            return bloc;
        }

        static VisualElement LigneCoeurs(int actifs, int total)
        {
            var ligne = Ui.Ligne();
            ligne.style.marginTop = 5;
            var nom = Ui.Texte(Tr.T("Cœurs du processeur"), 13, Palette.TexteDoux);
            nom.style.width = 170;
            ligne.Add(nom);
            var cases = Ui.Ligne();
            cases.style.flexGrow = 1;
            cases.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < total; i++)
            {
                var c = new VisualElement();
                c.style.width = c.style.height = 12;
                c.style.marginRight = 3;
                c.style.marginBottom = 2;
                Ui.Arrondir(c, 3);
                c.style.backgroundColor = i < actifs ? Palette.Accent : Ui.FondDiscret;
                cases.Add(c);
            }
            ligne.Add(cases);
            var valeur = Ui.Texte(Tr.T("{0} / {1}", Mathf.Min(actifs, total), total), 13, Palette.Texte, true);
            valeur.style.width = 90;
            valeur.style.unityTextAlign = TextAnchor.MiddleRight;
            ligne.Add(valeur);
            return ligne;
        }

        static VisualElement LigneMemoire(string nom, float demande, float capacite)
        {
            float part = capacite <= 0 ? 0 : demande / capacite;
            bool deborde = part > 1.001f;
            return Ui.LigneJauge(nom, part, deborde ? Palette.Erreur : part > 0.85f ? Palette.Attention : Palette.Valide,
                Tr.T("{0} / {1} Go", Mathf.RoundToInt(demande), Mathf.RoundToInt(capacite)), deborde ? Palette.Erreur : Palette.Texte, 170, 120);
        }
    }
}
