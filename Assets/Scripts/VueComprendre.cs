using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contenu de l'interface en mode Comprendre : scenarios a gauche, etapes expliquees a droite,
    // ce que la machine utilise en bas, interieur d'une piece dans la zone flottante.
    public static class VueComprendre
    {
        // Mot du glossaire dont la definition est ouverte sous l'etape en cours.
        static string termeOuvert;

        public static void Remplir(InterfaceAtelier ui)
        {
            var atelier = ui.atelier;
            var comprendre = ui.comprendre;

            ui.aide.text = Tr.T("Glisser : tourner la vue  ·  Molette : zoomer  ·  Clic sur une pièce : voir son intérieur");
            ui.titreGauche.text = Tr.T("Scénarios");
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
                ui.listeGauche.Add(Ui.LigneNumerotee((i + 1).ToString(), s.nom, s.resume, choisi,
                    choisi ? Palette.Accent : Palette.Or, Palette.TexteDoux, () => { termeOuvert = null; comprendre.ChoisirScenario(index); }));
            }
            ui.piedGauche.Add(Legende());

            var scenario = comprendre.ScenarioCourant;
            var etape = comprendre.EtapeCourante;
            ui.titreDroite.text = scenario.nom;
            ui.texteDroite.text = scenario.resume;

            // Commandes de lecture
            var commandes = Ui.Ligne();
            commandes.style.marginBottom = 10;
            commandes.style.flexWrap = Wrap.Wrap;
            var precedent = Ui.Bouton(Tr.T("Précédent"), () => { termeOuvert = null; comprendre.Precedent(); });
            precedent.SetEnabled(comprendre.IndexEtape > 0);
            bool derniere = comprendre.IndexEtape >= scenario.etapes.Count - 1;
            var suivant = Ui.Bouton(Tr.T("Suivant"), () => { termeOuvert = null; comprendre.Suivant(); }, !derniere);
            suivant.SetEnabled(!derniere);
            suivant.style.marginLeft = 8;
            var auto = Ui.Bouton(comprendre.LectureAuto ? Tr.T("Mettre en pause") : Tr.T("Lecture auto"), comprendre.BasculerLectureAuto, comprendre.LectureAuto);
            auto.style.marginLeft = 8;
            commandes.Add(precedent);
            commandes.Add(suivant);
            commandes.Add(auto);
            ui.outilsDroite.Add(commandes);

            // Quiz du scenario : propose une fois arrive a la derniere etape, ou si deja tente.
            int meilleure = Sauvegardes.NoteQuiz(comprendre.IndexScenario);
            if (derniere || meilleure >= 0)
            {
                var ligneQuiz = Ui.Ligne();
                ligneQuiz.style.marginBottom = 10;
                var quiz = Ui.Bouton(Tr.T("Faire le quiz"), comprendre.OuvrirQuiz, derniere && meilleure < 3);
                quiz.style.marginRight = 10;
                ligneQuiz.Add(quiz);
                if (meilleure >= 0) ligneQuiz.Add(Ui.Texte(Tr.T("Meilleur résultat : {0} sur 3", meilleure), 14, meilleure >= 3 ? Palette.Valide : Palette.TexteDoux));
                ui.outilsDroite.Add(ligneQuiz);
            }

            for (int i = 0; i < scenario.etapes.Count; i++)
                ui.listeDroite.Add(CarteEtape(ui, i, scenario.etapes[i], i == comprendre.IndexEtape));

            // Jauges
            var cpu = atelier.Config.Obtenir(Emplacement.Processeur);
            var ram = atelier.Config.Obtenir(Emplacement.Memoire);
            var gpu = atelier.Config.Obtenir(Emplacement.CarteGraphique);
            ui.infoBas.text = Tr.T("Étape {0} sur {1}", comprendre.IndexEtape + 1, scenario.etapes.Count);
            ui.listeBas.Add(LigneCoeurs(etape.coeurs, cpu.coeurs));
            ui.listeBas.Add(LigneMemoire(Tr.T("Mémoire vive"), etape.ramGo, ram.capaciteGo));
            ui.listeBas.Add(LigneMemoire(Tr.T("Mémoire vidéo"), etape.vramGo, comprendre.ScenarioCourant.calculReparti ? IA.MemoireVideo(atelier.Config) : gpu.vramGo));

            // Ouvrir une piece
            var ouvrir = Ui.Ligne();
            ouvrir.style.marginTop = 10;
            ouvrir.style.flexWrap = Wrap.Wrap;
            var invite = Ui.Texte(Tr.T("Voir l'intérieur :"), 15, Palette.TexteDoux);
            invite.style.marginRight = 10;
            ouvrir.Add(invite);
            foreach (var e in VueInterieure.Pieces)
            {
                var emplacement = e;
                var bouton = Ui.PetitBouton(Catalogue.Nom(e), () => comprendre.OuvrirInterieur(emplacement), comprendre.Interieur == e);
                Ui.Marges(bouton, 0, 6, 4, 0);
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
            var carte = Ui.Carte(courante ? Palette.Accent : Color.clear);
            carte.Add(Ui.Paragraphe($"{index + 1}. {etape.titre}", 16, courante ? Palette.Texte : Palette.TexteDoux, true));
            if (!courante)
            {
                carte.AddToClassList(Pointeur.Cliquable);
                carte.RegisterCallback<ClickEvent>(_ => { termeOuvert = null; comprendre.ChoisirEtape(index); });
                return carte;
            }

            var texte = Ui.Paragraphe(etape.texte, 15, Palette.Texte);
            texte.style.marginTop = 4;
            carte.Add(texte);
            if (!string.IsNullOrEmpty(etape.alerte))
            {
                var alerte = Ui.Avertissement(etape.alerte, Palette.Erreur);
                alerte.style.marginTop = 6;
                alerte.style.marginBottom = 0;
                carte.Add(alerte);
            }

            // Liaisons actives et leur debit reel sur ce PC
            if (etape.liens.Count > 0)
            {
                var titre = Ui.Texte(Tr.T("Ce qui circule"), 13, Palette.TexteDoux, true);
                titre.style.marginTop = 8;
                carte.Add(titre);
                foreach (var lien in etape.liens)
                {
                    var liaison = Debits.De(lien, ui.atelier.Config);
                    string ligne = Tr.T("{0} vers {1} : {2}", Comprendre.Nom(lien.de), Comprendre.Nom(lien.vers).ToLower(), liaison.nom)
                        + (string.IsNullOrEmpty(liaison.debit) ? "" : ", " + liaison.debit);
                    carte.Add(Ui.LignePoint(ligne, lien.sature ? Palette.Erreur : lien.couleur, Palette.TexteDoux));
                }
            }

            // Mots du glossaire presents dans cette etape
            var termes = Glossaire.Dans(etape.titre + " " + etape.texte + " " + etape.alerte);
            if (termes.Count > 0)
            {
                var mots = Ui.Ligne();
                mots.style.flexWrap = Wrap.Wrap;
                mots.style.marginTop = 8;
                var invite = Ui.Texte(Tr.T("Ces mots :"), 13, Palette.TexteDoux, true);
                invite.style.marginRight = 8;
                mots.Add(invite);
                foreach (var t in termes)
                {
                    string mot = t.mot;
                    var b = Ui.PetitBouton(mot, () => { termeOuvert = termeOuvert == mot ? null : mot; ui.Rafraichir(); }, termeOuvert == mot);
                    Ui.Marges(b, 0, 5, 4, 0);
                    mots.Add(b);
                }
                carte.Add(mots);
                foreach (var t in termes)
                    if (t.mot == termeOuvert)
                    {
                        var definition = Ui.Paragraphe(t.mot + " : " + t.definition, 14, Palette.Texte);
                        definition.style.backgroundColor = Palette.Ombre;
                        definition.style.paddingLeft = definition.style.paddingRight = 10;
                        definition.style.paddingTop = definition.style.paddingBottom = 8;
                        Ui.Arrondir(definition, 8);
                        carte.Add(definition);
                    }
            }
            return carte;
        }

        // Explique les couleurs des flux.
        static VisualElement Legende()
        {
            var bloc = new VisualElement();
            bloc.style.marginTop = 10;
            bloc.style.paddingTop = 8;
            bloc.style.borderTopWidth = 1;
            bloc.style.borderTopColor = Palette.Panneau;
            bool formes = Reglages.FormesRenforcees;
            bloc.Add(Ui.LignePoint(Tr.T("Énergie électrique") + (formes ? Tr.T(" (cubes)") : ""), Palette.Or, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Données") + (formes ? Tr.T(" (billes)") : ""), Palette.Accent, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Image vers l'écran") + (formes ? Tr.T(" (bâtonnets)") : ""), Palette.Valide, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Goulot : ça bouchonne") + (formes ? Tr.T(" (gros cubes)") : ""), Palette.Erreur, Palette.TexteDoux));
            return bloc;
        }

        static VisualElement LigneCoeurs(int actifs, int total)
        {
            var ligne = Ui.Ligne();
            ligne.style.marginTop = 6;
            var nom = Ui.Texte(Tr.T("Cœurs du processeur"), 15, Palette.TexteDoux);
            nom.style.width = 190;
            ligne.Add(nom);
            var cases = Ui.Ligne();
            cases.style.flexGrow = 1;
            cases.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < total; i++)
            {
                var c = new VisualElement();
                c.style.width = c.style.height = 14;
                c.style.marginRight = 4;
                Ui.Arrondir(c, 3);
                c.style.backgroundColor = i < actifs ? Palette.Accent : Palette.Etabli;
                cases.Add(c);
            }
            ligne.Add(cases);
            var valeur = Ui.Texte(Tr.T("{0} sur {1}", Mathf.Min(actifs, total), total), 15, Palette.Texte, true);
            valeur.style.width = 150;
            valeur.style.unityTextAlign = TextAnchor.MiddleRight;
            ligne.Add(valeur);
            return ligne;
        }

        static VisualElement LigneMemoire(string nom, float demande, float capacite)
        {
            float part = capacite <= 0 ? 0 : demande / capacite;
            bool deborde = part > 1.001f;
            return Ui.LigneJauge(nom, part, deborde ? Palette.Erreur : part > 0.85f ? Palette.Attention : Palette.Valide,
                Tr.T("{0} sur {1} Go", Mathf.RoundToInt(demande), Mathf.RoundToInt(capacite)), deborde ? Palette.Erreur : Palette.Texte);
        }
    }
}
