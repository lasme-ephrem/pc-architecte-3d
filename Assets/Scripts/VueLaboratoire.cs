using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Laboratoire V5 : banc de simulation complet avec 12 jeux (1080p/1440p/4K + upscaling),
    // 4 benchmarks creatifs, courbes thermiques & acoustiques Painter2D, goulot et TCO 5 ans / CO2.
    public static class VueLaboratoire
    {
        static readonly int[] Temperatures = { 18, 25, 32 };
        static readonly int[] Heures = { 2, 4, 8, 24 };
        static readonly string[] Definitions = { "1080p", "1440p", "4K" };
        static int ambiance = 1, duree = 1, definition, profil;
        static ModeUpscaling upscaling = ModeUpscaling.Natif;
        static Configuration origine;

        public static float Cout(int watts, int heures) => watts / 1000f * Mathf.Clamp(heures, 0, 24) * 365 * Mesures.PrixKwh;

        public static void Remplir(VisualElement p, Atelier a)
        {
            var c = a.Config;
            if (origine != c || a.OutilOuvert != Outil.Laboratoire) { origine = c; profil = 0; }
            p.Add(Ui.EnTete("graphique", Tr.T("Laboratoire d'ingénierie"), () => a.Ouvrir(Outil.Aucun),
                Tr.T("Matrice 12 jeux, créatif, courbes thermiques & TCO 5 ans. Le montage reste intact pendant les simulations.")));

            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            p.Add(defilement);
            var contenu = defilement.contentContainer;

            // Carte materiel hote
            var materiel = Ui.CarteVitree(Ui.AccentB);
            materiel.style.marginBottom = 10;
            materiel.Add(Ui.TitreSection(Tr.T("Cet ordinateur · Détecté localement"), Ui.AccentB));
            var reel = Ui.SansTroncature(Ui.Paragraphe(SystemInfo.processorType.Trim() + "  ·  " + SystemInfo.graphicsDeviceName + "  ·  " +
                Tr.T("{0} Mo VRAM · {1} Mo RAM", SystemInfo.graphicsMemorySize, SystemInfo.systemMemorySize), 14, Palette.Texte, true));
            reel.style.marginTop = 3;
            materiel.Add(reel);
            contenu.Add(materiel);

            if (!Diagnostic.Analyser(c).Pret)
            {
                contenu.Add(Ui.Avertissement(Tr.T("Termine le montage et corrige les erreurs du diagnostic pour lancer une simulation complète."), Palette.Attention));
                return;
            }

            var simulation = c.Cloner();
            if (profil != 0) simulation.ChangerBios(b => { b.eco = profil == 1; b.courbe = profil == 1 ? 0 : 2; });
            var ecran = definition == 0 ? null : new Piece { definition = Definitions[definition - 1], hertz = 240 };
            var m = Mesures.Calculer(simulation, Temperatures[ambiance], ecran, upscaling);
            var basePC = Mesures.Calculer(c, Temperatures[ambiance], ecran, upscaling);

            var titre = Ui.Ligne();
            Ui.Marges(titre, 6, 0, 10, 0);
            titre.Add(Ui.Texte(c.Obtenir(Emplacement.CarteGraphique).genre + "  /  " + c.Obtenir(Emplacement.Processeur).genre, 21, Palette.Texte, true));
            titre.Add(Ui.Ressort());
            titre.Add(Ui.Badge(Tr.T("Équilibre {0} %", m.goulot.equilibrePct), Palette.CouleurScore(m.goulot.equilibrePct), "goulot"));
            var badgeEco = Ui.Badge(Tr.T("Éco {0}", m.energie.noteEco), Palette.Valide, "carbone");
            badgeEco.style.marginLeft = 6;
            titre.Add(badgeEco);
            contenu.Add(titre);

            var colonnes = Ui.Ligne();
            colonnes.style.alignItems = Align.Stretch;
            contenu.Add(colonnes);

            // Colonne gauche : parametres de simulation
            var controles = Ui.CarteVitree(Palette.Accent);
            controles.style.width = 330;
            controles.style.flexShrink = 0;
            controles.style.marginRight = 14;
            Ui.Remplissage(controles, 14, 12);
            colonnes.Add(controles);

            void Selecteur(string nom, string[] choix, int selection, System.Action<int> remplacer)
            {
                var l = Ui.TitreSection(nom);
                Ui.Marges(l, 2, 0, 5, 0);
                controles.Add(l);
                var options = Ui.Onglets(choix, selection, i => { remplacer(i); a.RafraichirInterface(); });
                options.style.alignSelf = Align.FlexStart;
                options.style.marginBottom = 12;
                controles.Add(options);
            }
            Selecteur(Tr.T("Définition de test (240 Hz)"), new[] { Tr.T("Actuel"), "1080p", "1440p", "4K" }, definition, i => definition = i);
            Selecteur(Tr.T("Upscaling IA (DLSS / FSR / XeSS)"), new[] { Tr.T("Natif"), Tr.T("Qualité"), Tr.T("Équilibré"), Tr.T("Perf") }, (int)upscaling, i => upscaling = (ModeUpscaling)i);
            Selecteur(Tr.T("Température de la pièce"), new[] { "18 °C", "25 °C", "32 °C" }, ambiance, i => ambiance = i);
            Selecteur(Tr.T("Pleine charge par jour"), new[] { "2 h", "4 h", "8 h", "24 h" }, duree, i => duree = i);
            Selecteur(Tr.T("Profil BIOS & ventilation"), new[] { Tr.T("Actuel"), Tr.T("Éco"), Tr.T("Perf") }, profil, i => profil = i);

            controles.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Éco limite le CPU à 60 % et calme les ventilateurs. Perf accélère le refroidissement pour limiter le throttling."), 12, Palette.TexteDoux)));

            // Courbe thermique & acoustique sur les 3 ambiances (18 / 25 / 32 °C)
            var tCourbe = Ui.TitreSection(Tr.T("Courbe thermique (18° → 32°C)"), Palette.ThermiqueChaud);
            Ui.Marges(tCourbe, 12, 0, 5, 0);
            controles.Add(tCourbe);
            float[] tCpuPts = new float[5], tGpuPts = new float[5], dbPts = new float[5];
            for (int k = 0; k < 5; k++)
            {
                float tAmb = Mathf.Lerp(18f, 34f, k / 4f);
                var mk = Mesures.Calculer(simulation, tAmb, ecran, upscaling);
                tCpuPts[k] = mk.TempCpu;
                tGpuPts[k] = mk.TempGpu;
                dbPts[k] = mk.bruitDb;
            }
            var courbe = Ui.GraphiqueCourbeMulti(new List<CourbeTelemetry.SerieCourbe>
            {
                new CourbeTelemetry.SerieCourbe { nom = "CPU °C", couleur = Palette.ThermiqueChaud, valeurs = tCpuPts },
                new CourbeTelemetry.SerieCourbe { nom = "GPU °C", couleur = Palette.Accent, valeurs = tGpuPts },
                new CourbeTelemetry.SerieCourbe { nom = "Bruit dB", couleur = Palette.AccentIA, valeurs = dbPts }
            }, 96, 20f, 100f, 88f, Palette.Erreur);
            controles.Add(courbe);

            controles.Add(Ui.Ressort());
            var appliquer = Ui.BoutonPicto("bios", Tr.T("Appliquer au BIOS"), () =>
            {
                int ch = profil;
                profil = 0;
                a.ChangerBios(b => { b.eco = ch == 1; b.courbe = ch == 1 ? 0 : 2; });
            }, true, 15);
            appliquer.style.marginTop = 10;
            appliquer.SetEnabled(profil != 0 && !a.ActiviteEnCours && a.Banc.Etat == EtatBanc.Eteint);
            controles.Add(appliquer);

            // Colonne droite : KPIs + Matrice 12 jeux + Creatif + Thermique + TCO/CO2
            var resultats = new VisualElement();
            resultats.style.flexGrow = 1;
            resultats.style.flexBasis = 0;
            colonnes.Add(resultats);

            // Rangee de 4 tuiles KPI
            float coutAn = Cout(m.wattsPrise, Heures[duree]);
            float tco5 = m.energie.coutAchat + coutAn * 5f;
            float co2AnFr = m.wattsPrise / 1000f * Heures[duree] * 365f * Mesures.Co2KgParKwhFrance;
            int ecart = Mathf.RoundToInt(coutAn - Cout(basePC.wattsPrise, Heures[duree]));

            var kpis = Ui.GrilleSouple(8);
            kpis.style.marginBottom = 10;
            VisualElement TuileKpi(string etiq, string val, string unit, string sub, string pic, Color col)
            {
                var t = Ui.TuileStat(etiq, val, unit, sub, pic, col);
                t.style.flexGrow = 1;
                t.style.flexBasis = 160;
                t.style.marginRight = 6;
                t.style.marginBottom = 6;
                return t;
            }
            kpis.Add(TuileKpi(Tr.T("À la prise"), m.wattsPrise.ToString(), "W", Tr.T("{0} W de pertes alim", m.wattsPrise - m.wattsComposants), "eclair", Palette.Accent));
            kpis.Add(TuileKpi(Tr.T("Électricité / an"), Tr.Prix(Mathf.RoundToInt(coutAn)), "", ecart == 0 ? Tr.T("TCO 5 ans : {0}", Tr.Prix(Mathf.RoundToInt(tco5))) : ecart.ToString("+0;-0") + " €/an", "prix", Palette.OrAccent));
            kpis.Add(TuileKpi(Tr.T("Bruit en charge"), m.bruitDb.ToString("0.0"), "dB", Mesures.MotBruit(m.bruitDb), "son", m.bruitDb < 34 ? Palette.Valide : Palette.Attention));
            kpis.Add(TuileKpi(Tr.T("Carbone / an"), Mathf.RoundToInt(co2AnFr).ToString(), "kg CO₂", Tr.T("Mix FR · UE : {0} kg", Mathf.RoundToInt(co2AnFr * 4.42f)), "carbone", Palette.Valide));
            resultats.Add(kpis);

            // Matrice 12 jeux (1080p / 1440p / 4K + 1% Low)
            var blocJeux = Ui.CarteVitree(Palette.Accent);
            blocJeux.style.marginBottom = 10;
            var teteJeux = Ui.Ligne();
            teteJeux.style.justifyContent = Justify.SpaceBetween;
            teteJeux.Add(Ui.TitreSection(Tr.T("Matrice 12 jeux · {0} · {1}", m.ecran.definition, Mesures.NomUpscaling(upscaling)), Palette.Accent));
            teteJeux.Add(Ui.Texte(Tr.T("Moy. 1080p: {0}  ·  1440p: {1}  ·  4K: {2} FPS", m.FpsMoyen1080p, m.FpsMoyen1440p, m.FpsMoyen4K), 12, Palette.Valide, true));
            blocJeux.Add(teteJeux);

            var barresJeux = new List<EntreeBarre>();
            foreach (var j in m.jeuxDetailles)
            {
                Color cj = j.fpsEcran >= 120 ? Palette.Valide : j.fpsEcran >= 60 ? Palette.Accent : j.fpsEcran >= 35 ? Palette.Attention : Palette.Erreur;
                barresJeux.Add(new EntreeBarre
                {
                    libelle = j.nom,
                    valeur = j.fpsEcran,
                    valeurSecondaire = j.low1PctEcran,
                    texteValeur = Tr.T("{0} FPS (1%: {1})", j.fpsEcran, j.low1PctEcran),
                    sousDetail = Tr.T("1080p: {0} · 1440p: {1} · 4K: {2} · Limite: {3}", j.fps1080p, j.fps1440p, j.fps4K, j.limite),
                    couleur = cj
                });
            }
            var chartJeux = Ui.BarresHorizontales(barresJeux, 260f, 185, 130, 8);
            chartJeux.style.marginTop = 6;
            blocJeux.Add(chartJeux);
            resultats.Add(blocJeux);

            // Ligne inferieure : 4 Benchmarks Creatifs + Thermique par composant
            var bas2 = Ui.Ligne();
            bas2.style.alignItems = Align.Stretch;
            resultats.Add(bas2);

            var blocCrea = Ui.CarteVitree(Palette.AccentIA);
            blocCrea.style.flexGrow = 1;
            blocCrea.style.flexBasis = 0;
            blocCrea.style.marginRight = 10;
            blocCrea.Add(Ui.TitreSection(Tr.T("Benchmarks créatifs & calcul"), Palette.AccentIA));
            var barresCrea = new List<EntreeBarre>();
            foreach (var cr in m.creatif)
            {
                barresCrea.Add(new EntreeBarre
                {
                    libelle = cr.nom,
                    valeur = cr.scoreSur100,
                    texteValeur = cr.tempsSecondes > 0 ? Tr.T("{0} s ({1}/100)", Mathf.RoundToInt(cr.tempsSecondes), cr.scoreSur100) : cr.scoreSur100 + "/100",
                    sousDetail = cr.detail,
                    couleur = Palette.AccentIA
                });
            }
            var chartCrea = Ui.BarresHorizontales(barresCrea, 100f, 160, 105, 7);
            chartCrea.style.marginTop = 6;
            blocCrea.Add(chartCrea);
            bas2.Add(blocCrea);

            var blocTherm = Ui.CarteVitree(Palette.ThermiqueChaud);
            blocTherm.style.flexGrow = 1;
            blocTherm.style.flexBasis = 0;
            blocTherm.Add(Ui.TitreSection(Tr.T("Températures détaillées à {0} °C", Temperatures[ambiance]), Palette.ThermiqueChaud));
            blocTherm.Add(Ui.JaugeThermique(Tr.T("Processeur (CPU)"), m.TempCpu));
            blocTherm.Add(Ui.JaugeThermique(Tr.T("Carte graphique (GPU)"), m.TempGpu));
            if (c.Obtenir(Emplacement.CarteGraphique2) != null) blocTherm.Add(Ui.JaugeThermique(Tr.T("Seconde carte (GPU 2)"), m.TempGpu2));
            blocTherm.Add(Ui.JaugeThermique(Tr.T("Étage VRM"), m.TempVrm));
            blocTherm.Add(Ui.JaugeThermique(Tr.T("SSD NVMe"), m.TempSsd));
            blocTherm.Add(Ui.JaugeThermique(Tr.T("Air boîtier"), m.TempBoitier));
            bas2.Add(blocTherm);

            var note = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Estimations pédagogiques V5 issues du moteur du jeu. Les barres claires indiquent le 1 % Low (fluidité minimale)."), 12, Palette.TexteDiscret));
            note.style.marginTop = 8;
            contenu.Add(note);
        }
    }
}
