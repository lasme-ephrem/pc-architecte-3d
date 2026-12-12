using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Panneau du bas en mode Monter : quatre onglets sur la configuration en cours.
    public static class VueDiagnostic
    {
        public static void Remplir(InterfaceAtelier ui, Rapport rapport)
        {
            var config = ui.atelier.Config;
            ui.titreBas.text = Tr.T("Diagnostic");
            ui.titreScore.text = config.Objectif == Objectif.Gamer ? Tr.T("Aptitude au jeu") : Tr.T("Aptitude à l'IA");
            ui.texteScore.text = Tr.T("{0} / 100", rapport.score);
            ui.barreScore.style.width = Length.Percent(rapport.score);
            ui.barreScore.style.backgroundColor = rapport.erreurs > 0 ? Palette.Erreur : rapport.score >= 70 ? Palette.Valide : rapport.score >= 40 ? Palette.Attention : Palette.Accent;
            ui.infoBas.text = rapport.Pret ? Tr.T("Montage vérifié") : rapport.complet ? Tr.T("Ce PC ne démarre pas encore") : Tr.T("Montage en cours");
            ui.infoBas.style.color = rapport.Pret ? Palette.Valide : rapport.erreurs > 0 ? Palette.Erreur : Palette.TexteDoux;

            ui.ongletsBas.Add(Ui.Onglets(new[] { Tr.T("Compatibilité"), Tr.T("Performances"), Tr.T("Chaleur et bruit"), Tr.T("Électricité") },
                ui.ongletBas, i => { ui.ongletBas = i; ui.Rafraichir(); }));

            var mesures = Mesures.Calculer(config);
            switch (ui.ongletBas)
            {
                case 1: Performances(ui.listeBas, config, mesures); break;
                case 2: Chaleur(ui.listeBas, config, mesures); break;
                case 3: Electricite(ui.listeBas, config, mesures, rapport); break;
                default:
                    Messages(ui.listeBas, rapport);
                    string conseil = Mesures.ConseilAmelioration(config);
                    if (conseil != null) ui.listeBas.Add(Ui.LignePoint(conseil, Palette.Or, Palette.Texte));
                    break;
            }
        }

        public static void Messages(VisualElement liste, Rapport rapport)
        {
            foreach (var m in rapport.messages)
            {
                string prefixe = m.niveau == Niveau.Erreur ? Tr.T("Bloquant : ") : m.niveau == Niveau.Attention ? Tr.T("Attention : ") : "";
                liste.Add(Ui.LignePoint(prefixe + m.texte, InterfaceAtelier.Couleur(m.niveau), m.niveau == Niveau.Conseil ? Palette.TexteDoux : Palette.Texte));
            }
        }

        static void Vide(VisualElement liste, string texte) => liste.Add(Ui.LignePoint(texte, Palette.TexteDoux, Palette.TexteDoux));

        static void Performances(VisualElement liste, Configuration config, Mesures m)
        {
            if (config.Objectif == Objectif.Gamer)
            {
                if (m.jeux.Count == 0) { Vide(liste, Tr.T("Monte un processeur et une carte graphique pour voir les images par seconde.")); return; }
                liste.Add(Ui.Paragraphe(Tr.T("Images par seconde sur : {0}.", Tr.T(m.ecran.nom)), 14, Palette.TexteDoux));
                foreach (var j in m.jeux)
                {
                    Color couleur = j.imagesAffichees >= 100 ? Palette.Valide : j.imagesAffichees >= 55 ? Palette.Accent : j.imagesAffichees >= 30 ? Palette.Attention : Palette.Erreur;
                    string valeur = j.imagesCalculees > j.imagesAffichees
                        ? Tr.T("{0} affichées ({1} calculées)", j.imagesAffichees, j.imagesCalculees)
                        : Tr.T("{0} images/s", j.imagesAffichees);
                    liste.Add(Ui.LigneJauge(j.jeu, j.imagesAffichees / 240f, couleur, valeur, null, 230, 230));
                    var limite = Ui.Texte(Tr.T("Retenu par {0}", j.limite), 13, Palette.TexteDoux);
                    limite.style.marginLeft = 230;
                    liste.Add(limite);
                }
            }
            else
            {
                if (m.ia.Count == 0) { Vide(liste, Tr.T("Monte une carte graphique pour voir la vitesse des modèles d'IA.")); return; }
                liste.Add(Ui.Paragraphe(Tr.T("Vitesse d'écriture d'un modèle de langage, en jetons par seconde (un jeton vaut environ trois quarts de mot)."), 14, Palette.TexteDoux));
                foreach (var l in m.ia)
                {
                    string nom = Tr.T("{0} ({1} Go)", l.modele, Mathf.RoundToInt(l.tailleGo));
                    if (!l.seCharge)
                        liste.Add(Ui.LigneJauge(nom, 0f, Palette.Erreur, Tr.T("ne se charge pas"), Palette.Erreur, 230, 230));
                    else
                    {
                        Color couleur = l.jetonsParSeconde >= 30 ? Palette.Valide : l.jetonsParSeconde >= 10 ? Palette.Accent : l.jetonsParSeconde >= 3 ? Palette.Attention : Palette.Erreur;
                        string valeur = Tr.T("{0} jetons/s", l.jetonsParSeconde >= 10 ? Mathf.RoundToInt(l.jetonsParSeconde).ToString() : l.jetonsParSeconde.ToString("0.0"))
                            + (l.toutEnMemoireVideo ? "" : Tr.T(" (déborde)"));
                        liste.Add(Ui.LigneJauge(nom, l.jetonsParSeconde / 110f, couleur, valeur, l.toutEnMemoireVideo ? Palette.Texte : Palette.Attention, 230, 230));
                    }
                }
                liste.Add(Ui.Texte(Tr.T("« Déborde » : le modèle ne tient pas dans la mémoire vidéo, le reste tourne sur le processeur."), 13, Palette.TexteDoux));
            }
        }

        static void Chaleur(VisualElement liste, Configuration config, Mesures m)
        {
            if (config.Obtenir(Emplacement.Boitier) == null) { Vide(liste, Tr.T("Choisis un boîtier pour estimer la chaleur et le bruit.")); return; }
            liste.Add(Ui.LigneJauge(Tr.T("Aération du boîtier"), m.aeration / 100f, m.aeration >= 70 ? Palette.Valide : m.aeration >= 45 ? Palette.Accent : Palette.Attention,
                Tr.T("{0} sur 100", m.aeration) + (config.Concerne(Finition.CableVentilateurs) && !config.Faite(Finition.CableVentilateurs) ? Tr.T(" (débranchés)") : "")));
            if (config.Obtenir(Emplacement.Processeur) != null) liste.Add(LigneTemperature(Tr.T("Processeur en charge"), m.temperatureProcesseur, 95f));
            if (config.Obtenir(Emplacement.CarteGraphique) != null) liste.Add(LigneTemperature(Tr.T("Carte graphique en charge"), m.temperatureCarteGraphique, 88f));
            liste.Add(Ui.LigneJauge(Tr.T("Bruit en charge"), Mathf.InverseLerp(20f, 50f, m.bruitDb), m.bruitDb < 34 ? Palette.Valide : m.bruitDb < 40 ? Palette.Accent : Palette.Attention,
                Tr.T("{0} dB, {1}", Mathf.RoundToInt(m.bruitDb), Mesures.MotBruit(m.bruitDb)), null, 190, 190));
        }

        static VisualElement LigneTemperature(string nom, float degres, float seuil)
        {
            bool tropChaud = degres >= seuil;
            Color couleur = tropChaud ? Palette.Erreur : degres >= seuil - 12f ? Palette.Attention : Palette.Valide;
            string valeur = Tr.T("{0} °C", Mathf.RoundToInt(degres)) + (tropChaud ? Tr.T(" : ralentit") : "");
            return Ui.LigneJauge(nom, Mathf.InverseLerp(25f, 105f, degres), couleur, valeur, tropChaud ? Palette.Erreur : Palette.Texte);
        }

        static void Electricite(VisualElement liste, Configuration config, Mesures m, Rapport rapport)
        {
            var alim = config.Obtenir(Emplacement.Alimentation);
            liste.Add(Ui.LigneJauge(Tr.T("Consommé par les pièces"), m.wattsComposants / 1000f, Palette.Accent, Tr.T("{0} W en charge", m.wattsComposants)));
            if (alim == null) { Vide(liste, Tr.T("Choisis une alimentation pour voir sa charge et la consommation à la prise.")); return; }
            float charge = m.chargeAlimentation;
            Color couleur = charge > 1f ? Palette.Erreur : charge > 0.85f ? Palette.Attention : Palette.Valide;
            liste.Add(Ui.LigneJauge(Tr.T("Charge de l'alimentation"), charge, couleur, Tr.T("{0} % de {1} W", Mathf.RoundToInt(charge * 100f), alim.puissanceW), charge > 1f ? Palette.Erreur : Palette.Texte));
            liste.Add(Ui.LigneJauge(Tr.T("Tiré à la prise"), m.wattsPrise / 1000f, Palette.Or,
                Tr.T("{0} W", m.wattsPrise), null, 190, 190));
            liste.Add(Ui.Paragraphe(Tr.T("L'alimentation {0} rend {1} % du courant : le reste part en chaleur. À {2} heures de jeu par jour et {3} € le kilowattheure, ce PC coûte environ {4} d'électricité par an.",
                alim.certification, Mathf.RoundToInt(m.rendement * 100f), Mathf.RoundToInt(Mesures.HeuresParJour), Mesures.PrixKwh.ToString("0.00"), Tr.Prix(Mathf.RoundToInt(m.coutAnnuel))), 14, Palette.TexteDoux));
        }
    }
}
