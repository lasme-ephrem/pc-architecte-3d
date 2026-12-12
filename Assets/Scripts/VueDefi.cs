using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Affichage des defis dans l'atelier (carte de suivi) et du quiz de fin de scenario.
    public static class VueDefi
    {
        public static VisualElement Etoiles(int obtenues, int taille)
        {
            var ligne = Ui.Ligne();
            for (int i = 0; i < 3; i++)
            {
                var e = Ui.Etoile(i < obtenues, taille);
                e.style.marginRight = Mathf.Max(2, taille / 5);
                ligne.Add(e);
            }
            return ligne;
        }

        // Liste des conditions d'un defi : une etoile par niveau, cochee quand la condition est remplie.
        public static VisualElement ListeCriteres(List<Critere> criteres, int taille)
        {
            var bloc = new VisualElement();
            foreach (var c in criteres)
            {
                var ligne = Ui.Ligne();
                ligne.style.alignItems = Align.FlexStart;
                ligne.style.marginTop = 5;
                var etoile = Ui.Etoile(c.rempli, taille + 4);
                etoile.style.marginRight = 8;
                etoile.style.flexShrink = 0;
                ligne.Add(etoile);
                string niveau = c.etoile == 1 ? Tr.T("1 étoile") : Tr.T("{0} étoiles", c.etoile);
                var t = Ui.SansTroncature(Ui.Paragraphe(niveau + " : " + c.texte, taille, c.rempli ? Palette.Texte : Palette.TexteDoux, c.rempli));
                t.style.flexGrow = 1;
                t.style.flexBasis = 0;
                ligne.Add(t);
                bloc.Add(ligne);
            }
            return bloc;
        }

        // Carte de suivi du defi en cours, en tete du panneau de gauche.
        public static VisualElement Carte(InterfaceAtelier ui)
        {
            var atelier = ui.atelier;
            var defi = atelier.DefiCourant;
            var criteres = defi.criteres(atelier.BilanDefi());
            int etoiles = Defis.Etoiles(criteres);

            var carte = Ui.CarteVitree(Palette.OrAccent);
            carte.style.marginBottom = 10;
            var tete = Ui.Ligne();
            tete.style.justifyContent = Justify.SpaceBetween;
            tete.Add(Ui.Badge(Defis.NomCategorie(defi.categorie), Defis.CouleurCategorie(defi.categorie), "trophee"));
            tete.Add(Etoiles(etoiles, 16));
            carte.Add(tete);

            var titre = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Défi : {0}", defi.titre), 15, Palette.OrAccent, true));
            titre.style.marginTop = 6;
            carte.Add(titre);
            var consigne = Ui.SansTroncature(Ui.Paragraphe(defi.consigne, 12, Palette.TexteDoux));
            consigne.style.marginTop = 3;
            carte.Add(consigne);
            carte.Add(ListeCriteres(criteres, 12));

            var actions = Ui.Ligne();
            actions.style.marginTop = 9;
            actions.style.flexWrap = Wrap.Wrap;
            var valider = Ui.PetitBouton(Tr.T("Valider le défi"), atelier.ValiderDefi, etoiles > 0);
            valider.SetEnabled(etoiles > 0);
            valider.style.marginRight = 6;
            valider.style.marginBottom = 4;
            actions.Add(valider);
            var quitter = Ui.PetitBouton(Tr.T("Abandonner"), () => atelier.AllerA(EtatJeu.Defis));
            quitter.style.marginBottom = 4;
            actions.Add(quitter);
            carte.Add(actions);
            return carte;
        }

        // Quiz de fin de scenario, dans la zone flottante du mode Comprendre.
        public static void Quiz(VisualElement conteneur, Comprendre comprendre)
        {
            conteneur.Clear();
            var quiz = comprendre.Quiz;
            conteneur.Add(Ui.EnTete("academie", Tr.T("Quiz : {0}", comprendre.ScenarioCourant.nom), comprendre.FermerQuiz));

            if (quiz.Termine)
            {
                bool parfait = quiz.bonnes == quiz.questions.Count;
                var bilan = Ui.CarteVitree(parfait ? Palette.Valide : Palette.Accent);
                bilan.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("{0} bonnes réponses sur {1}.", quiz.bonnes, quiz.questions.Count) + " "
                    + (parfait ? Tr.T("Sans faute : tu as tout compris.") : Tr.T("Relis les étapes du scénario, puis retente ta chance.")), 16, parfait ? Palette.Valide : Palette.Texte, true)));
                var refaire = Ui.Bouton(Tr.T("Refaire le quiz"), comprendre.OuvrirQuiz, !parfait);
                refaire.style.marginTop = 10;
                refaire.style.alignSelf = Align.FlexStart;
                bilan.Add(refaire);
                conteneur.Add(bilan);
                return;
            }

            var q = quiz.Courante;
            var meta = Ui.Ligne();
            meta.style.marginBottom = 6;
            meta.Add(Ui.Badge(Tr.T("Question {0} / {1}", quiz.index + 1, quiz.questions.Count), Palette.Accent));
            var barre = Ui.BarreJauge((quiz.index + 1f) / Mathf.Max(1, quiz.questions.Count), Palette.Accent, Ui.AccentB, 6);
            barre.style.flexGrow = 1;
            barre.style.marginLeft = 10;
            meta.Add(barre);
            conteneur.Add(meta);

            var texte = Ui.SansTroncature(Ui.Paragraphe(q.texte, 17, Palette.Texte, true));
            texte.style.marginBottom = 10;
            conteneur.Add(texte);

            for (int i = 0; i < q.reponses.Length; i++)
            {
                int choix = i;
                bool repondu = quiz.reponse >= 0;
                var b = Ui.Bouton(q.reponses[i], () => comprendre.RepondreQuiz(choix));
                b.style.unityTextAlign = TextAnchor.MiddleLeft;
                b.style.whiteSpace = WhiteSpace.Normal;
                b.style.marginBottom = 6;
                b.style.fontSize = 15;
                if (repondu)
                {
                    b.SetEnabled(false);
                    if (i == q.bonne) { b.style.backgroundColor = Palette.Valide; b.style.color = Ui.TexteSurAccent; b.text = Tr.T("Juste : ") + q.reponses[i]; }
                    else if (i == quiz.reponse) { b.style.backgroundColor = Palette.Erreur; b.style.color = Ui.TexteSurAccent; b.text = Tr.T("Faux : ") + q.reponses[i]; }
                    b.style.opacity = 1f;
                }
                conteneur.Add(b);
            }

            if (quiz.reponse >= 0)
            {
                var exp = Ui.SansTroncature(Ui.Paragraphe(q.explication, 14, Palette.Texte));
                exp.style.marginTop = 6;
                conteneur.Add(exp);
                bool derniere = quiz.index >= quiz.questions.Count - 1;
                var suite = Ui.Bouton(derniere ? Tr.T("Voir mon résultat") : Tr.T("Question suivante"), comprendre.QuestionSuivante, true);
                suite.style.marginTop = 10;
                suite.style.alignSelf = Align.FlexStart;
                conteneur.Add(suite);
            }
        }
    }
}
