using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Academie Materiel V5 :
    // - Onglet 0 : Encyclopedie & Glossaire consultable (65 termes, 8 categories, recherche live, exemples concrets)
    // - Onglet 1 : Examen de Certification d'Architecte (15 questions, 3 difficultes, score & diplome Bronze/Argent/Or/Maitre).
    public static class VueAcademie
    {
        static int onglet; // 0 = Encyclopedie, 1 = Examen d'Architecte
        static int categorieFiltre; // 0 = Toutes, 1..8 = CategorieGlossaire
        static string recherche = "";
        static Quiz examen;
        static int graineExamen = 1;

        public static void Remplir(VisualElement p, Atelier a)
        {
            int meilleur = Sauvegardes.MeilleurExamen;
            var gradeMeilleur = BibliothequeQuiz.EvaluerGrade(meilleur, BibliothequeQuiz.QuestionsExamen);

            var enTete = Ui.EnTete("academie", Tr.T("Académie Matériel & Certification"), () => a.Ouvrir(Outil.Aucun),
                Tr.T("{0} notions techniques expliquées clairement et l'Examen officiel d'Architecte en 15 questions.", Glossaire.Termes.Count));
            enTete.style.flexShrink = 0;
            enTete.style.marginBottom = 12;
            p.Add(enTete);

            var barreOnglets = Ui.Ligne();
            barreOnglets.style.justifyContent = Justify.SpaceBetween;
            barreOnglets.style.flexShrink = 0;
            barreOnglets.style.marginBottom = 10;
            barreOnglets.style.flexWrap = Wrap.Wrap;
            barreOnglets.Add(Ui.OngletsPills(
                new[] { Tr.T("Encyclopédie ({0})", Glossaire.Termes.Count), Tr.T("Examen d'Architecte (15 Q)") },
                onglet, i => { onglet = i; a.RafraichirInterface(); },
                new[] { "livre", "diplome" }));
            if (meilleur > 0)
                barreOnglets.Add(Ui.Pilule(Tr.T("Meilleur examen : {0}/15 ({1})", meilleur, BibliothequeQuiz.NomGrade(gradeMeilleur)),
                    BibliothequeQuiz.CouleurGrade(gradeMeilleur), "diplome", true));
            p.Add(barreOnglets);

            if (onglet == 0) RemplirEncyclopedie(p, a);
            else RemplirExamen(p, a);
        }

        // ---- Onglet 0 : Encyclopedie 65 termes
        static void RemplirEncyclopedie(VisualElement p, Atelier a)
        {
            var top = Ui.Ligne();
            top.style.flexShrink = 0;
            top.style.marginBottom = 8;
            var champ = InterfaceMenus.ChampTexte(recherche);
            champ.textEdition.placeholder = Tr.T("Rechercher un terme (ex. VRAM, VRM, PCIe 5.0, Curve Optimizer, OLED…)");
            champ.style.flexBasis = 0;
            top.Add(champ);
            var effacer = Ui.BoutonPicto("fermer", null, () => { champ.value = ""; }, false, 14);
            Ui.Remplissage(effacer, 8, 8);
            top.Add(effacer);
            p.Add(top);

            var nomsCat = new List<string> { Tr.T("Toutes") };
            foreach (CategorieGlossaire cat in Enum.GetValues(typeof(CategorieGlossaire)))
                nomsCat.Add(Glossaire.NomCategorie(cat));
            var pillsCat = Ui.OngletsPills(nomsCat.ToArray(), categorieFiltre, i => { categorieFiltre = i; a.RafraichirInterface(); });
            pillsCat.style.flexShrink = 0;
            pillsCat.style.marginBottom = 10;
            p.Add(pillsCat);

            var scroll = Ui.Defilement();
            scroll.style.flexGrow = 1;
            scroll.style.flexBasis = 0;
            scroll.style.minHeight = 0;
            p.Add(scroll);

            void RemplirResultats()
            {
                scroll.contentContainer.Clear();
                CategorieGlossaire? filtre = categorieFiltre == 0 ? (CategorieGlossaire?)null : (CategorieGlossaire)(categorieFiltre - 1);
                var liste = Glossaire.Rechercher(recherche, filtre);
                if (liste.Count == 0)
                {
                    scroll.contentContainer.Add(Ui.Avertissement(Tr.T("Aucun terme ne correspond à cette recherche."), Palette.Attention));
                    return;
                }
                var grille = Ui.GrilleSouple(8);
                foreach (var t in liste)
                {
                    Color cCat = CouleurCat(t.categorie);
                    var carte = Ui.CarteVitree(cCat);
                    carte.style.width = Length.Percent(48.8f);
                    carte.style.minWidth = 310;
                    carte.style.marginRight = Length.Percent(1.2f);
                    carte.style.marginBottom = 8;
                    var head = Ui.Ligne();
                    head.style.justifyContent = Justify.SpaceBetween;
                    head.Add(Ui.Texte(t.mot, 15, Palette.Texte, true));
                    head.Add(Ui.Badge(Glossaire.NomCategorie(t.categorie), cCat));
                    carte.Add(head);
                    var def = Ui.SansTroncature(Ui.Paragraphe(t.definition, 13, Palette.TexteDoux));
                    def.style.marginTop = 5;
                    carte.Add(def);
                    if (!string.IsNullOrEmpty(t.exemple))
                    {
                        var ex = Ui.SansTroncature(Ui.Paragraphe(t.exemple, 12, cCat));
                        ex.style.marginTop = 4;
                        carte.Add(ex);
                    }
                    grille.Add(carte);
                }
                scroll.contentContainer.Add(grille);
            }
            champ.RegisterValueChangedCallback(evt => { recherche = evt.newValue; RemplirResultats(); });
            RemplirResultats();
        }

        static Color CouleurCat(CategorieGlossaire c)
        {
            switch (c)
            {
                case CategorieGlossaire.Architecture: return Palette.Accent;
                case CategorieGlossaire.Graphique: return Palette.Valide;
                case CategorieGlossaire.IA: return Palette.AccentIA;
                case CategorieGlossaire.Refroidissement: return Palette.ThermiqueFroid;
                case CategorieGlossaire.Alimentation: return Palette.OrAccent;
                case CategorieGlossaire.Stockage: return Ui.AccentB;
                case CategorieGlossaire.Overclocking: return Palette.ThermiqueChaud;
                default: return Palette.Attention;
            }
        }

        // ---- Onglet 1 : Examen de Certification d'Architecte (15 questions)
        static void RemplirExamen(VisualElement p, Atelier a)
        {
            var scroll = Ui.Defilement();
            scroll.style.flexGrow = 1;
            scroll.style.flexBasis = 0;
            scroll.style.minHeight = 0;
            p.Add(scroll);
            var corps = scroll.contentContainer;

            // Ecran d'accueil de l'examen
            if (examen == null)
            {
                var intro = Ui.CarteVitree(Palette.OrAccent);
                intro.style.alignItems = Align.Center;
                Ui.Remplissage(intro, 28, 24);
                var badgeTex = Ui.ChargerVisuel("badge_architecte");
                if (badgeTex != null)
                {
                    var img = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                    img.style.width = img.style.height = 84;
                    Ui.Arrondir(img, 18);
                    Ui.Border(img, 2, Palette.OrAccent);
                    intro.Add(img);
                }
                else intro.Add(Ui.Pastille("diplome", 76, Palette.Alpha(Palette.OrAccent, 0.16f), Palette.OrAccent));

                var titre = Ui.Texte(Tr.T("Examen de Certification PC Architecte"), 26, Palette.Texte, true);
                titre.style.marginTop = 12;
                intro.Add(titre);
                var sous = Ui.SansTroncature(Ui.Paragraphe(Tr.T("15 questions progressives (5 faciles, 5 intermédiaires, 5 expert) couvrant l'architecture, le refroidissement, l'IA locale, le stockage et l'overclocking."), 14, Palette.TexteDoux));
                sous.style.unityTextAlign = TextAnchor.MiddleCenter;
                sous.style.maxWidth = 720;
                sous.style.marginTop = 6;
                intro.Add(sous);

                var paliers = Ui.Ligne();
                paliers.style.flexWrap = Wrap.Wrap;
                paliers.style.justifyContent = Justify.Center;
                paliers.style.marginTop = 14;
                void Palier(GradeExamen g, string seuil)
                {
                    var pill = Ui.Pilule(BibliothequeQuiz.NomGrade(g) + " (" + seuil + ")", BibliothequeQuiz.CouleurGrade(g), "diplome");
                    pill.style.marginRight = 8;
                    pill.style.marginBottom = 6;
                    paliers.Add(pill);
                }
                Palier(GradeExamen.Bronze, "10-11/15");
                Palier(GradeExamen.Argent, "12/15");
                Palier(GradeExamen.Or, "13/15");
                Palier(GradeExamen.Maitre, "14-15/15");
                intro.Add(paliers);

                var demarrer = Ui.BoutonPicto("jouer", Tr.T("Commencer l'examen (15 questions)"), () =>
                {
                    examen = Quiz.CreerExamen(graineExamen++);
                    a.RafraichirInterface();
                }, true, 18);
                demarrer.style.marginTop = 18;
                intro.Add(demarrer);
                corps.Add(intro);
                return;
            }

            // Diplome final une fois les 15 questions terminees
            if (examen.Termine)
            {
                Color cGrade = BibliothequeQuiz.CouleurGrade(examen.Grade);
                var diplome = Ui.CarteVitree(cGrade);
                diplome.style.alignItems = Align.Center;
                Ui.Remplissage(diplome, 30, 24);

                var badgeTex = Ui.ChargerVisuel("badge_architecte");
                if (badgeTex != null)
                {
                    var img = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                    img.style.width = img.style.height = 88;
                    Ui.Arrondir(img, 20);
                    Ui.Border(img, 2, cGrade);
                    diplome.Add(img);
                }
                else diplome.Add(Ui.Pastille("diplome", 80, Palette.Alpha(cGrade, 0.18f), cGrade));

                var mention = Ui.Texte(examen.Certifie
                    ? Tr.T("Certification obtenue : {0}", BibliothequeQuiz.NomGrade(examen.Grade))
                    : Tr.T("Session terminée · Non certifié"), 28, cGrade, true);
                mention.style.marginTop = 10;
                diplome.Add(mention);

                var scoreLbl = Ui.Texte(Tr.T("{0} / {1} bonnes réponses ({2} %)", examen.bonnes, examen.questions.Count, examen.Pourcentage), 20, Palette.Texte, true);
                scoreLbl.style.marginTop = 4;
                diplome.Add(scoreLbl);

                var desc = Ui.SansTroncature(Ui.Paragraphe(BibliothequeQuiz.DescriptionGrade(examen.Grade), 14, Palette.TexteDoux));
                desc.style.unityTextAlign = TextAnchor.MiddleCenter;
                desc.style.maxWidth = 720;
                desc.style.marginTop = 8;
                diplome.Add(desc);

                var boutons = Ui.Ligne();
                boutons.style.marginTop = 18;
                var refaire = Ui.BoutonPicto("retablir", Tr.T("Nouvelle session d'examen"), () =>
                {
                    examen = Quiz.CreerExamen(graineExamen++);
                    a.RafraichirInterface();
                }, true, 16);
                refaire.style.marginRight = 10;
                boutons.Add(refaire);
                boutons.Add(Ui.BoutonPicto("livre", Tr.T("Réviser dans l'encyclopédie"), () =>
                {
                    examen = null;
                    onglet = 0;
                    a.RafraichirInterface();
                }, false, 16));
                diplome.Add(boutons);
                corps.Add(diplome);
                return;
            }

            // Question en cours
            var q = examen.Courante;
            var carteQ = Ui.CarteVitree(Palette.Accent);
            Ui.Remplissage(carteQ, 22, 18);

            var headQ = Ui.Ligne();
            headQ.style.marginBottom = 10;
            headQ.Add(Ui.Badge(Tr.T("Question {0} / {1}", examen.index + 1, examen.questions.Count), Palette.Accent));
            var diffBadge = Ui.Badge(BibliothequeQuiz.NomDifficulte(q.difficulte),
                q.difficulte == DifficulteQuestion.Expert ? Palette.ThermiqueChaud : q.difficulte == DifficulteQuestion.Intermediaire ? Palette.OrAccent : Palette.Valide);
            diffBadge.style.marginLeft = 6;
            headQ.Add(diffBadge);
            if (!string.IsNullOrEmpty(q.theme))
            {
                var thBadge = Ui.Badge(q.theme, Palette.AccentIA);
                thBadge.style.marginLeft = 6;
                headQ.Add(thBadge);
            }
            headQ.Add(Ui.Ressort());
            headQ.Add(Ui.Texte(Tr.T("Score en cours : {0}", examen.bonnes), 14, Palette.Valide, true));
            carteQ.Add(headQ);

            var barreProg = Ui.BarreJauge((examen.index + 1f) / Mathf.Max(1, examen.questions.Count), Palette.Accent, Palette.AccentIA, 7);
            barreProg.style.marginBottom = 12;
            carteQ.Add(barreProg);

            var enonce = Ui.SansTroncature(Ui.Paragraphe(q.texte, 19, Palette.Texte, true));
            enonce.style.marginBottom = 14;
            carteQ.Add(enonce);

            for (int i = 0; i < q.reponses.Length; i++)
            {
                int choix = i;
                bool repondu = examen.reponse >= 0;
                var b = Ui.Bouton(q.reponses[i], () =>
                {
                    examen.Repondre(choix);
                    if (a.Sons) a.Sons.Jouer(choix == q.bonne ? Sons.Type.Pose : Sons.Type.Erreur);
                    a.RafraichirInterface();
                });
                b.style.unityTextAlign = TextAnchor.MiddleLeft;
                b.style.whiteSpace = WhiteSpace.Normal;
                b.style.marginBottom = 8;
                b.style.fontSize = 15;
                if (repondu)
                {
                    b.SetEnabled(false);
                    if (i == q.bonne) { b.style.backgroundColor = Palette.Valide; b.style.color = Ui.TexteSurAccent; b.text = Tr.T("Juste : ") + q.reponses[i]; }
                    else if (i == examen.reponse) { b.style.backgroundColor = Palette.Erreur; b.style.color = Ui.TexteSurAccent; b.text = Tr.T("Faux : ") + q.reponses[i]; }
                    b.style.opacity = 1f;
                }
                carteQ.Add(b);
            }

            if (examen.reponse >= 0)
            {
                var boxExp = Ui.Avertissement(q.explication, examen.reponse == q.bonne ? Palette.Valide : Palette.Accent);
                boxExp.style.marginTop = 8;
                carteQ.Add(boxExp);
                bool derniere = examen.index >= examen.questions.Count - 1;
                var suite = Ui.BoutonPicto("fleche-droite", derniere ? Tr.T("Voir mon diplôme") : Tr.T("Question suivante"), () =>
                {
                    examen.Suivante();
                    if (examen.Termine)
                    {
                        Sauvegardes.NoterExamen(examen.bonnes);
                        Succes.VerifierExamen(examen.bonnes, examen.questions.Count, a);
                        if (a.Sons && examen.Certifie) a.Sons.Jouer(Sons.Type.CarriereFanfare);
                    }
                    a.RafraichirInterface();
                }, true, 16);
                suite.style.alignSelf = Align.FlexStart;
                suite.style.marginTop = 8;
                carteQ.Add(suite);
            }
            corps.Add(carteQ);
        }
    }
}
