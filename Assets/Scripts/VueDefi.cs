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
                e.style.marginRight = taille / 5;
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
                ligne.style.marginTop = 4;
                var etoile = Ui.Etoile(c.rempli, taille + 4);
                etoile.style.marginRight = 8;
                etoile.style.flexShrink = 0;
                ligne.Add(etoile);
                string niveau = c.etoile == 1 ? Tr.T("1 étoile") : Tr.T("{0} étoiles", c.etoile);
                ligne.Add(Ui.Paragraphe(niveau + " : " + c.texte, taille, c.rempli ? Palette.Texte : Palette.TexteDoux, c.rempli));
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

            var carte = Ui.Carte(Palette.Or);
            carte.style.marginBottom = 10;
            carte.Add(Ui.Paragraphe(Tr.T("Défi : {0}", defi.titre), 16, Palette.Or, true));
            var obtenues = Etoiles(etoiles, 18);
            obtenues.style.marginTop = 4;
            carte.Add(obtenues);
            var consigne = Ui.Paragraphe(defi.consigne, 13, Palette.Texte);
            consigne.style.marginTop = 4;
            carte.Add(consigne);
            carte.Add(ListeCriteres(criteres, 13));

            var actions = Ui.Ligne();
            actions.style.marginTop = 8;
            var valider = Ui.PetitBouton(Tr.T("Valider le défi"), atelier.ValiderDefi, etoiles > 0);
            valider.SetEnabled(etoiles > 0);
            valider.style.marginRight = 6;
            actions.Add(valider);
            actions.Add(Ui.PetitBouton(Tr.T("Abandonner"), () => atelier.AllerA(EtatJeu.Defis)));
            carte.Add(actions);
            return carte;
        }

        // Quiz de fin de scenario, dans la zone flottante du mode Comprendre.
        public static void Quiz(VisualElement conteneur, Comprendre comprendre)
        {
            conteneur.Clear();
            var quiz = comprendre.Quiz;
            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Paragraphe(Tr.T("Quiz : {0}", comprendre.ScenarioCourant.nom), 20, Palette.Accent, true));
            enTete.Add(Ui.Bouton(Tr.T("Fermer"), comprendre.FermerQuiz));
            conteneur.Add(enTete);

            if (quiz.Termine)
            {
                bool parfait = quiz.bonnes == quiz.questions.Count;
                var bilan = Ui.Paragraphe(Tr.T("{0} bonnes réponses sur {1}.", quiz.bonnes, quiz.questions.Count) + " "
                    + (parfait ? Tr.T("Sans faute : tu as tout compris.") : Tr.T("Relis les étapes du scénario, puis retente ta chance.")), 17, parfait ? Palette.Valide : Palette.Texte, true);
                bilan.style.marginTop = 10;
                conteneur.Add(bilan);
                var refaire = Ui.Bouton(Tr.T("Refaire le quiz"), comprendre.OuvrirQuiz);
                refaire.style.marginTop = 10;
                refaire.style.alignSelf = Align.FlexStart;
                conteneur.Add(refaire);
                return;
            }

            var q = quiz.Courante;
            var numero = Ui.Texte(Tr.T("Question {0} sur {1}", quiz.index + 1, quiz.questions.Count), 14, Palette.TexteDoux, true);
            numero.style.marginTop = 8;
            conteneur.Add(numero);
            var texte = Ui.Paragraphe(q.texte, 18, Palette.Texte, true);
            texte.style.marginTop = 4;
            texte.style.marginBottom = 8;
            conteneur.Add(texte);

            for (int i = 0; i < q.reponses.Length; i++)
            {
                int choix = i;
                bool repondu = quiz.reponse >= 0;
                var b = Ui.Bouton(q.reponses[i], () => comprendre.RepondreQuiz(choix));
                b.style.unityTextAlign = TextAnchor.MiddleLeft;
                b.style.whiteSpace = WhiteSpace.Normal;
                b.style.marginBottom = 6;
                b.style.fontSize = 16;
                if (repondu)
                {
                    // Apres la reponse : la bonne en vert, celle choisie a tort en rouge, et un mot devant pour ne pas dependre de la couleur.
                    b.SetEnabled(false);
                    if (i == q.bonne) { b.style.backgroundColor = Palette.Valide; b.style.color = Palette.Ombre; b.text = Tr.T("Juste : ") + q.reponses[i]; }
                    else if (i == quiz.reponse) { b.style.backgroundColor = Palette.Erreur; b.style.color = Palette.Ombre; b.text = Tr.T("Faux : ") + q.reponses[i]; }
                    b.style.opacity = 1f;
                }
                conteneur.Add(b);
            }

            if (quiz.reponse >= 0)
            {
                conteneur.Add(Ui.Paragraphe(q.explication, 15, Palette.Texte));
                bool derniere = quiz.index >= quiz.questions.Count - 1;
                var suite = Ui.Bouton(derniere ? Tr.T("Voir mon résultat") : Tr.T("Question suivante"), comprendre.QuestionSuivante, true);
                suite.style.marginTop = 8;
                suite.style.alignSelf = Align.FlexStart;
                conteneur.Add(suite);
            }
        }
    }
}
