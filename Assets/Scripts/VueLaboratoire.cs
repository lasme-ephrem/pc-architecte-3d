using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Banc virtuel. Le matériel hôte est lu localement, jamais utilisé pour calculer les scores du jeu.
    public static class VueLaboratoire
    {
        static readonly int[] Temperatures = { 18, 25, 32 };
        static readonly int[] Heures = { 2, 4, 8, 24 };
        static readonly string[] Definitions = { "1080p", "1440p", "4K" };
        static int ambiance = 1, duree = 1, definition, profil;
        static Configuration origine;

        public static float Cout(int watts, int heures) => watts / 1000f * Mathf.Clamp(heures, 0, 24) * 365 * Mesures.PrixKwh;

        public static void Remplir(VisualElement p, Atelier a)
        {
            var c = a.Config;
            if (origine != c || a.OutilOuvert != Outil.Laboratoire) { origine = c; profil = 0; }
            p.Add(Ui.EnTete("graphique", Tr.T("Laboratoire"), () => a.Ouvrir(Outil.Aucun),
                Tr.T("Compare des réglages à pleine charge. Le montage reste intact pendant les essais.")));
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            p.Add(defilement);
            var contenu = defilement.contentContainer;
            var materiel = Ui.Carte(Ui.AccentB);
            materiel.Add(Ui.TitreSection(Tr.T("Cet ordinateur · Détecté localement"), Ui.AccentB));
            var reel = Ui.Paragraphe(SystemInfo.processorType.Trim() + "    /    " + SystemInfo.graphicsDeviceName + "    /    " +
                Tr.T("{0} Mo de mémoire graphique déclarée · {1} Mo de RAM", SystemInfo.graphicsMemorySize, SystemInfo.systemMemorySize), 15, Palette.Texte, true);
            reel.style.marginTop = 4;
            materiel.Add(reel);
            contenu.Add(materiel);
            if (!Diagnostic.Analyser(c).Pret)
            {
                contenu.Add(Ui.Avertissement(Tr.T("Termine le montage et corrige les erreurs du diagnostic pour lancer une simulation."), Palette.Attention));
                return;
            }

            var simulation = c.Cloner();
            if (profil != 0) simulation.ChangerBios(b => { b.eco = profil == 1; b.courbe = profil == 1 ? 0 : 2; });
            var ecran = definition == 0 ? null : new Piece { definition = Definitions[definition - 1], hertz = 144 };
            var m = Mesures.Calculer(simulation, Temperatures[ambiance], ecran);
            var basePC = Mesures.Calculer(c, Temperatures[ambiance], ecran);
            var titre = Ui.Ligne();
            Ui.Marges(titre, 10, 0, 14, 0);
            titre.Add(Ui.Texte(c.Obtenir(Emplacement.CarteGraphique).genre + "   /   " + c.Obtenir(Emplacement.Processeur).genre, 24, Palette.Texte, true));
            titre.Add(Ui.Ressort());
            titre.Add(Ui.Puce(Tr.T("Simulation"), Palette.Accent));
            contenu.Add(titre);

            var colonnes = Ui.Ligne();
            colonnes.style.alignItems = Align.Stretch;
            contenu.Add(colonnes);
            var controles = Ui.Carte(Color.clear);
            controles.style.width = 350;
            controles.style.marginRight = 14;
            Ui.Remplissage(controles, 16, 14);
            colonnes.Add(controles);
            void Selecteur(string nom, string[] choix, int selection, System.Action<int> remplacer)
            {
                var l = Ui.TitreSection(nom);
                Ui.Marges(l, 4, 0, 8, 0);
                controles.Add(l);
                var options = Ui.Onglets(choix, selection, i => { remplacer(i); a.RafraichirInterface(); });
                options.style.alignSelf = Align.FlexStart;
                options.style.marginBottom = 18;
                controles.Add(options);
            }
            Selecteur(Tr.T("Écran de test · 144 Hz hors montage"), new[] { Tr.T("Actuel"), "1080p", "1440p", "4K" }, definition, i => definition = i);
            Selecteur(Tr.T("Température de la pièce"), new[] { "18 °C", "25 °C", "32 °C" }, ambiance, i => ambiance = i);
            Selecteur(Tr.T("Pleine charge par jour"), new[] { "2 h", "4 h", "8 h", "24 h" }, duree, i => duree = i);
            Selecteur(Tr.T("Processeur et ventilation"), new[] { Tr.T("Actuel"), Tr.T("Éco"), Tr.T("Performance") }, profil, i => profil = i);
            controles.Add(Ui.Paragraphe(Tr.T("Éco limite le processeur et ralentit les ventilateurs. Performance rétablit la puissance et accélère la ventilation."), 14, Palette.TexteDoux));
            controles.Add(Ui.Ressort());
            var appliquer = Ui.BoutonPicto("bios", Tr.T("Appliquer ce profil au BIOS"), () =>
            {
                int choix = profil;
                profil = 0;
                a.ChangerBios(b => { b.eco = choix == 1; b.courbe = choix == 1 ? 0 : 2; });
            }, true);
            appliquer.style.marginTop = 14;
            appliquer.SetEnabled(profil != 0 && !a.ActiviteEnCours && a.Banc.Etat == EtatBanc.Eteint);
            controles.Add(appliquer);

            var resultats = new VisualElement();
            resultats.style.flexGrow = 1;
            resultats.style.flexBasis = 0;
            colonnes.Add(resultats);
            var metriques = Ui.Ligne();
            resultats.Add(metriques);
            float cout = Cout(m.wattsPrise, Heures[duree]);
            int ecart = Mathf.RoundToInt(cout - Cout(basePC.wattsPrise, Heures[duree]));
            void Chiffre(string nom, string valeur, string detail, Color teinte)
            {
                var carte = Ui.Carte(Color.clear);
                carte.style.flexGrow = 1;
                carte.style.flexBasis = 0;
                carte.style.marginRight = 6;
                carte.Add(Ui.TitreSection(nom));
                carte.Add(Ui.Texte(valeur, 32, teinte, true));
                carte.Add(Ui.Texte(detail, 13, Palette.TexteDoux));
                metriques.Add(carte);
            }
            Chiffre(Tr.T("À la prise"), m.wattsPrise + " W", Tr.T("{0} W de pertes", m.wattsPrise - m.wattsComposants), Palette.Accent);
            Chiffre(Tr.T("Électricité par an"), Tr.Prix(Mathf.RoundToInt(cout)), ecart == 0 ? Mesures.PrixKwh.ToString("0.000") + " €/kWh" : ecart.ToString("+0;-0") + " € " + Tr.T("par rapport au BIOS"), Palette.Or);
            Chiffre(Tr.T("Bruit"), m.bruitDb.ToString("0.0") + " dB", Mesures.MotBruit(m.bruitDb), Palette.Texte);

            var jeux = Ui.Carte(Color.clear);
            jeux.Add(Ui.TitreSection(Tr.T("Images affichées / calculées par seconde") + "    ·    " + m.ecran.definition + "  " + m.ecran.hertz + " Hz", Palette.Accent));
            foreach (var jeu in m.jeux)
            {
                jeux.Add(Ui.LigneJauge(jeu.jeu, jeu.imagesAffichees / (float)m.ecran.hertz, Palette.Accent,
                    jeu.imagesAffichees + " / " + jeu.imagesCalculees, null, 226, 96));
                var limite = Ui.Texte(Tr.T("Limite actuelle · {0}", jeu.limite), 13, Palette.TexteDoux);
                jeux.Add(limite);
            }
            resultats.Add(jeux);
            var chaleur = Ui.Carte(Color.clear);
            chaleur.Add(Ui.TitreSection(Tr.T("Températures en charge")));
            void Mesure(string nom, float degres)
            {
                chaleur.Add(Ui.LigneJauge(nom, degres / 100, degres > 85 ? Palette.Attention : Ui.AccentB, degres.ToString("0") + " °C", null, 174, 76));
            }
            Mesure(Tr.T("Boîtier"), m.temperatureBoitier);
            Mesure(Tr.T("Processeur"), m.temperatureProcesseur);
            Mesure(Tr.T("Carte graphique"), m.temperatureCarteGraphique);
            resultats.Add(chaleur);
            var ia = Ui.Carte(Color.clear);
            ia.Add(Ui.TitreSection(Tr.T("IA locale · Mémoire vidéo utilisée par modèle"), Palette.Accent));
            int vram = IA.MemoireVideo(simulation);
            foreach (var taille in new[] { 20, 40 })
            {
                var bilan = IA.PourTaille(simulation, taille);
                string nom = Tr.T("{0} Go", taille) + "   /   " + (bilan.toutEnVideo ? "GPU" : bilan.seCharge ? "GPU + RAM" : Tr.T("Insuffisant"));
                ia.Add(Ui.LigneJauge(nom, bilan.dansVideoGo / Mathf.Max(1, vram), bilan.toutEnVideo ? Palette.Accent : Palette.Attention,
                    bilan.seCharge ? Tr.T("{0} jetons/s", bilan.jetonsParSeconde.ToString("0.0")) : "—", null, 186, 122));
            }
            resultats.Add(ia);
            contenu.Add(Ui.Paragraphe(Tr.T("Estimations pédagogiques issues du modèle du jeu. Le coût ne couvre que les heures de charge de la tour. Seul le profil BIOS peut être enregistré, en mode libre et PC éteint."), 14, Palette.TexteDoux));
        }
    }
}
