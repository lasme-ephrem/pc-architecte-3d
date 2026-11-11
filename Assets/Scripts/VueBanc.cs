using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Fenetre du banc d'essai : ce que le moniteur afficherait (journal de demarrage, test, resultats).
    public static class VueBanc
    {
        // Elements mis a jour a chaque image pendant le test, sans reconstruire toute l'interface.
        static VisualElement barreEnCours;
        static Banc bancAffiche;
        static int epreuveAffichee = -2;
        static EtatBanc etatAffiche;
        static int lignesAffichees;

        // Vrai si la fenetre doit etre reconstruite (l'etat a change), faux si seule la barre avance.
        public static bool DoitReconstruire(Banc banc) =>
            banc != bancAffiche || banc.Etat != etatAffiche || banc.EpreuveCourante != epreuveAffichee || banc.Lignes.Count != lignesAffichees || barreEnCours == null;

        public static void Avancer(Banc banc)
        {
            if (barreEnCours == null || banc.EpreuveCourante < 0) return;
            var e = banc.Epreuves[banc.EpreuveCourante];
            barreEnCours.style.width = Length.Percent(Mathf.Clamp01(e.part) * banc.Avancement * 100f);
        }

        public static void Remplir(VisualElement conteneur, Banc banc)
        {
            conteneur.Clear();
            bancAffiche = banc;
            etatAffiche = banc.Etat;
            epreuveAffichee = banc.EpreuveCourante;
            lignesAffichees = banc.Lignes.Count;
            barreEnCours = null;

            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            string titre = banc.Etat == EtatBanc.Panne ? Tr.T("Banc d'essai : panne")
                : banc.Etat == EtatBanc.Demarrage ? Tr.T("Banc d'essai : démarrage")
                : banc.Etat == EtatBanc.Test ? Tr.T("Banc d'essai : test en cours")
                : banc.Etat == EtatBanc.Resultats ? Tr.T("Banc d'essai : résultats") : Tr.T("Banc d'essai : PC allumé");
            enTete.Add(Ui.Texte(titre, 20, banc.Etat == EtatBanc.Panne ? Palette.Erreur : Palette.Accent, true));
            var actions = Ui.Ligne();
            if (banc.Etat == EtatBanc.Bureau || banc.Etat == EtatBanc.Resultats)
            {
                var atelier = banc.GetComponent<Atelier>();
                var voir = Ui.BoutonPicto("ecran", Tr.T("Voir l'écran"), () => atelier.OuvrirEcran(), banc.Etat == EtatBanc.Resultats, 16);
                voir.style.marginRight = 8;
                actions.Add(voir);
                var test = Ui.Bouton(banc.Etat == EtatBanc.Resultats ? Tr.T("Refaire le test") : Tr.T("Lancer le test de performance"), banc.LancerTest, banc.Etat == EtatBanc.Bureau);
                test.style.marginRight = 8;
                actions.Add(test);
            }
            if (banc.Etat == EtatBanc.Panne)
            {
                var reessayer = Ui.Bouton(Tr.T("Réessayer"), banc.Allumer);
                reessayer.style.marginRight = 8;
                actions.Add(reessayer);
            }
            actions.Add(Ui.Bouton(Tr.T("Éteindre"), banc.Eteindre));
            enTete.Add(actions);
            conteneur.Add(enTete);

            // Le « moniteur » : fond sombre, texte clair.
            var ecran = new VisualElement();
            ecran.style.marginTop = 10;
            ecran.style.backgroundColor = Palette.Ombre;
            ecran.style.paddingLeft = ecran.style.paddingRight = 14;
            ecran.style.paddingTop = ecran.style.paddingBottom = 10;
            ecran.style.borderLeftWidth = ecran.style.borderRightWidth = ecran.style.borderTopWidth = ecran.style.borderBottomWidth = 2;
            ecran.style.borderLeftColor = ecran.style.borderRightColor = ecran.style.borderTopColor = ecran.style.borderBottomColor = Palette.Panneau;
            Ui.Arrondir(ecran, 8);
            conteneur.Add(ecran);

            if (banc.Etat == EtatBanc.Test || banc.Etat == EtatBanc.Resultats)
            {
                for (int i = 0; i < banc.Epreuves.Count; i++)
                {
                    var e = banc.Epreuves[i];
                    bool enCours = i == banc.EpreuveCourante;
                    var ligne = Ui.LigneJauge(e.nom, e.finie ? e.part : 0f, e.couleur, e.finie ? e.resultat : enCours ? Tr.T("mesure...") : "",
                        e.finie ? Palette.Texte : Palette.TexteDoux, 300, 240);
                    if (enCours)
                    {
                        // La barre de l'epreuve en cours est celle que Avancer() fait grandir.
                        barreEnCours = ligne.ElementAt(1).ElementAt(0);
                        barreEnCours.style.backgroundColor = e.couleur;
                    }
                    ecran.Add(ligne);
                }
                if (banc.Verdict != null)
                {
                    var verdict = Ui.Paragraphe(banc.Verdict, 16, Palette.Texte, true);
                    verdict.style.marginTop = 10;
                    ecran.Add(verdict);
                }
                Avancer(banc);
                return;
            }

            if (banc.Lignes.Count == 0) ecran.Add(Ui.Texte(Tr.T("Mise sous tension..."), 15, Palette.TexteDoux));
            foreach (var l in banc.Lignes)
                ecran.Add(Ui.LignePoint(l.texte, InterfaceAtelier.Couleur(l.niveau), l.niveau == Niveau.Erreur ? Palette.Erreur : Palette.Texte));
            if (banc.Etat == EtatBanc.Panne)
            {
                var conseil = Ui.Paragraphe(Tr.T("Éteins, corrige le montage, puis rallume. Toucher à une pièce coupe le courant automatiquement."), 14, Palette.TexteDoux);
                conseil.style.marginTop = 8;
                ecran.Add(conseil);
            }
        }
    }
}
