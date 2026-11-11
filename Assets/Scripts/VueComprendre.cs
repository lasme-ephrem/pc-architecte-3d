using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contenu de l'interface en mode Comprendre : scenarios a gauche, etapes expliquees a droite,
    // ce que la machine utilise en bas, interieur d'une piece dans la zone flottante.
    public static class VueComprendre
    {
        public static void Remplir(InterfaceAtelier ui)
        {
            var atelier = ui.atelier;
            var comprendre = ui.comprendre;

            ui.aide.text = Tr.T("Glisser : tourner la vue  ·  Molette : zoomer  ·  Clic sur une pièce : voir son intérieur");
            ui.titreGauche.text = Tr.T("Scénarios");
            ui.titreBas.text = Tr.T("Ce que la machine utilise");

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
                    choisi ? Palette.Accent : Palette.Or, Palette.TexteDoux, () => comprendre.ChoisirScenario(index)));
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
            var precedent = Ui.Bouton(Tr.T("Précédent"), comprendre.Precedent);
            precedent.SetEnabled(comprendre.IndexEtape > 0);
            bool derniere = comprendre.IndexEtape >= scenario.etapes.Count - 1;
            var suivant = Ui.Bouton(Tr.T("Suivant"), comprendre.Suivant, !derniere);
            suivant.SetEnabled(!derniere);
            suivant.style.marginLeft = 8;
            var auto = Ui.Bouton(comprendre.LectureAuto ? Tr.T("Mettre en pause") : Tr.T("Lecture auto"), comprendre.BasculerLectureAuto, comprendre.LectureAuto);
            auto.style.marginLeft = 8;
            commandes.Add(precedent);
            commandes.Add(suivant);
            commandes.Add(auto);
            ui.outilsDroite.Add(commandes);

            for (int i = 0; i < scenario.etapes.Count; i++)
                ui.listeDroite.Add(CarteEtape(comprendre, i, scenario.etapes[i], i == comprendre.IndexEtape));

            // Jauges
            var cpu = atelier.Config.Obtenir(Emplacement.Processeur);
            var ram = atelier.Config.Obtenir(Emplacement.Memoire);
            var gpu = atelier.Config.Obtenir(Emplacement.CarteGraphique);
            ui.infoBas.text = Tr.T("Étape {0} sur {1}", comprendre.IndexEtape + 1, scenario.etapes.Count);
            ui.listeBas.Add(LigneCoeurs(etape.coeurs, cpu.coeurs));
            ui.listeBas.Add(LigneMemoire(Tr.T("Mémoire vive"), etape.ramGo, ram.capaciteGo));
            ui.listeBas.Add(LigneMemoire(Tr.T("Mémoire vidéo"), etape.vramGo, gpu.vramGo));

            // Ouvrir une piece
            var ouvrir = Ui.Ligne();
            ouvrir.style.marginTop = 10;
            ouvrir.style.flexWrap = Wrap.Wrap;
            var invite = Ui.Texte(Tr.T("Voir l'intérieur :"), 15, Palette.TexteDoux);
            invite.style.width = 190;
            ouvrir.Add(invite);
            foreach (var e in VueInterieure.Pieces)
            {
                var emplacement = e;
                var bouton = Ui.PetitBouton(Catalogue.Nom(e), () => comprendre.OuvrirInterieur(emplacement), comprendre.Interieur == e);
                bouton.style.marginRight = 6;
                ouvrir.Add(bouton);
            }
            ui.listeBas.Add(ouvrir);

            if (comprendre.Interieur.HasValue)
            {
                ui.panneauFlottant.style.display = DisplayStyle.Flex;
                VueInterieure.Remplir(ui.panneauFlottant, atelier.Config.Obtenir(comprendre.Interieur.Value), etape, comprendre, comprendre.FermerInterieur);
            }
        }

        static VisualElement CarteEtape(Comprendre comprendre, int index, Etape etape, bool courante)
        {
            var carte = Ui.Carte(courante ? Palette.Accent : Color.clear);
            carte.RegisterCallback<ClickEvent>(_ => comprendre.ChoisirEtape(index));
            carte.Add(Ui.Paragraphe($"{index + 1}. {etape.titre}", 16, courante ? Palette.Texte : Palette.TexteDoux, true));
            if (!courante) return carte;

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
            bloc.Add(Ui.LignePoint(Tr.T("Énergie électrique"), Palette.Or, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Données"), Palette.Accent, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Image vers l'écran"), Palette.Valide, Palette.TexteDoux));
            bloc.Add(Ui.LignePoint(Tr.T("Goulot : ça bouchonne"), Palette.Erreur, Palette.TexteDoux));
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
