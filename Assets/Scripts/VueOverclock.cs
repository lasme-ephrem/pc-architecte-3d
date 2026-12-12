using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Console d'Overclocking & Undervolting V5 :
    // - Loterie du silicium deterministe (Bronze / Argent / Or / Platine)
    // - Curseurs fins (CPU MHz, Undervolt mV, GPU Power %, GPU Core/VRAM MHz, Profil ventilateurs)
    // - 4 presets 1-clic (Stock, Undervolt Silencieux, Gaming PBO+OC, Record Extreme)
    // - Jauge de risque stabilite + conseil d'ingenieur
    // - Stress test anime 20s avec graphique temps reel Painter2D (CPU °C, GPU °C, Watts, RPM, BSOD pedagogique !)
    public static class VueOverclock
    {
        public static bool IgnorerNotification { get; private set; }
        static bool initialisePourConfig;
        static Configuration derniereConfig;

        // Elements mis a jour a 60 FPS pendant le stress test sans reconstruire le DOM
        static CourbeTelemetry graphiqueStress;
        static VisualElement barreProgStress;
        static Label labelEtatStress, labelChronoStress;
        static VisualElement tuileCpuTemp, tuileGpuTemp, tuileWatts, tuileRpm;

        public static bool MettreAJourStress(Atelier a)
        {
            var s = a.SessionOC;
            if (!s.StressActif || graphiqueStress == null || graphiqueStress.panel == null) return false;

            if (s.Historique.Count > 0)
            {
                var dernier = s.Historique[s.Historique.Count - 1];
                int n = s.Historique.Count;
                float[] tCpu = new float[n], tGpu = new float[n];
                for (int i = 0; i < n; i++)
                {
                    tCpu[i] = s.Historique[i].tempCpuC;
                    tGpu[i] = s.Historique[i].tempGpuC;
                }
                graphiqueStress.DefinirSeries(new List<CourbeTelemetry.SerieCourbe>
                {
                    new CourbeTelemetry.SerieCourbe { nom = "CPU °C", couleur = Palette.ThermiqueChaud, valeurs = tCpu },
                    new CourbeTelemetry.SerieCourbe { nom = "GPU °C", couleur = Palette.Accent, valeurs = tGpu }
                }, 25f, 105f);

                Ui.MettreAJourBarreJauge(barreProgStress, s.Progression01,
                    dernier.throttleActif ? Palette.Attention : Palette.Accent,
                    dernier.throttleActif ? Palette.Erreur : Palette.Valide);
                if (labelEtatStress != null)
                {
                    labelEtatStress.text = dernier.etatTexte;
                    labelEtatStress.style.color = dernier.throttleActif ? Palette.Attention : Palette.Valide;
                }
                if (labelChronoStress != null)
                    labelChronoStress.text = Tr.T("{0:0.0} s / 20 s", dernier.tempsSecondes);

                Ui.MettreAJourTuileStat(tuileCpuTemp, Mathf.RoundToInt(dernier.tempCpuC) + " °C", dernier.clockCpuMhz + " MHz", Palette.CouleurThermique(dernier.tempCpuC));
                Ui.MettreAJourTuileStat(tuileGpuTemp, Mathf.RoundToInt(dernier.tempGpuC) + " °C", dernier.clockGpuMhz + " MHz", Palette.CouleurThermique(dernier.tempGpuC));
                Ui.MettreAJourTuileStat(tuileWatts, dernier.watts + " W", null, Palette.OrAccent);
                Ui.MettreAJourTuileStat(tuileRpm, dernier.fanRpm + " RPM", null, Palette.Accent);
            }
            return true;
        }

        public static void Remplir(VisualElement p, Atelier a)
        {
            var c = a.Config;
            var session = a.SessionOC;
            graphiqueStress = null;

            IgnorerNotification = true;
            try
            {
                if (!initialisePourConfig || derniereConfig != c)
                {
                    derniereConfig = c;
                    initialisePourConfig = true;
                    session.DefinirReglages(Overclock.DepuisBios(c.Bios), c);
                }
                p.Clear();
                RemplirContenu(p, a, c, session);
            }
            finally
            {
                IgnorerNotification = false;
            }
        }

        static void RemplirContenu(VisualElement p, Atelier a, Configuration c, SessionOverclock session)
        {
            var enTete = Ui.EnTete("overclock", Tr.T("Laboratoire Overclocking & Undervolting"), () => { session.ArreterStress(true); a.Ouvrir(Outil.Aucun); },
                Tr.T("Ajuste fréquences, tension et ventilation, puis valide la stabilité sur le banc de stress 20 secondes."));
            enTete.style.flexShrink = 0;
            p.Add(enTete);

            if (!Diagnostic.Analyser(c).Pret)
            {
                p.Add(Ui.Avertissement(Tr.T("Termine un montage fonctionnel (CPU, GPU, refroidissement, alimentation) pour accéder à la console silicium."), Palette.Attention));
                return;
            }

            var oc = session.Reglages;
            var res = Overclock.Simuler(c, oc);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.flexGrow = 1;
            corps.style.flexBasis = 0;
            corps.style.minHeight = 0;
            corps.style.flexShrink = 1;
            p.Add(corps);

            // ---- Colonne gauche : Qualite silicium + Presets 1-clic + Curseurs OC/UV
            var gaucheScroll = Ui.Defilement();
            gaucheScroll.style.width = 430;
            gaucheScroll.style.flexShrink = 0;
            gaucheScroll.style.minHeight = 0;
            gaucheScroll.style.marginRight = 16;
            corps.Add(gaucheScroll);
            var gauche = gaucheScroll.contentContainer;

            // Carte Loterie du Silicium
            Color cSil = Overclock.CouleurSilicium(res.qualiteGlobale);
            var carteSil = Ui.CarteVitree(cSil);
            carteSil.style.marginBottom = 10;
            var teteSil = Ui.Ligne();
            teteSil.style.justifyContent = Justify.SpaceBetween;
            teteSil.Add(Ui.Texte(Tr.T("Qualité du silicium"), 15, Palette.Texte, true));
            teteSil.Add(Ui.Pilule(Overclock.NomSilicium(res.qualiteGlobale), cSil, "silicium", true));
            carteSil.Add(teteSil);
            var subSil = Ui.SansTroncature(Ui.Paragraphe(Overclock.DescriptionSilicium(res.qualiteGlobale), 12, Palette.TexteDoux));
            subSil.style.marginTop = 4;
            carteSil.Add(subSil);
            var detailSil = Ui.Ligne();
            detailSil.style.marginTop = 6;
            var pCpu = Ui.Badge("CPU : " + Overclock.NomSilicium(res.qualiteCpu), Overclock.CouleurSilicium(res.qualiteCpu), "cpu_badge");
            pCpu.style.marginRight = 6;
            detailSil.Add(pCpu);
            detailSil.Add(Ui.Badge("GPU : " + Overclock.NomSilicium(res.qualiteGpu), Overclock.CouleurSilicium(res.qualiteGpu), "gpu_badge"));
            carteSil.Add(detailSil);
            gauche.Add(carteSil);

            // Presets 1-clic
            gauche.Add(Ui.TitreSection(Tr.T("Profils rapides (1 clic)")));
            var lignePresets = Ui.Ligne();
            lignePresets.style.flexWrap = Wrap.Wrap;
            lignePresets.style.marginTop = 5;
            lignePresets.style.marginBottom = 10;
            foreach (var pr in Overclock.Presets)
            {
                var preset = pr;
                var btn = Ui.PetitBouton(preset.nom, () =>
                {
                    session.AppliquerPreset(preset.id, c);
                    if (a.Sons) a.Sons.Jouer(Sons.Type.RgbClic);
                    a.RafraichirInterface();
                });
                btn.tooltip = preset.description;
                Ui.Marges(btn, 0, 6, 6, 0);
                btn.SetEnabled(!session.StressActif);
                lignePresets.Add(btn);
            }
            gauche.Add(lignePresets);

            // Curseurs de reglage fin
            var blocSliders = Ui.CarteVitree(Palette.Accent);
            blocSliders.style.marginBottom = 10;
            blocSliders.SetEnabled(!session.StressActif);

            void CurseurEntier(string nom, int min, int max, int pas, int valeur, string unite, Action<int> changer, Color couleurVal)
            {
                var wrap = new VisualElement();
                wrap.style.marginBottom = 8;
                var top = Ui.Ligne();
                top.style.justifyContent = Justify.SpaceBetween;
                top.Add(Ui.Texte(nom, 13, Palette.Texte, true));
                var lbl = Ui.Texte((valeur > 0 && min < 0 ? "+" : "") + valeur + " " + unite, 13, couleurVal, true);
                top.Add(lbl);
                wrap.Add(top);
                var sl = new Slider(min, max) { value = valeur };
                sl.style.marginTop = 2;
                sl.RegisterValueChangedCallback(evt =>
                {
                    int arrondi = Mathf.RoundToInt(evt.newValue / pas) * pas;
                    arrondi = Mathf.Clamp(arrondi, min, max);
                    lbl.text = (arrondi > 0 && min < 0 ? "+" : "") + arrondi + " " + unite;
                    IgnorerNotification = true;
                    try { changer(arrondi); }
                    finally { IgnorerNotification = false; }
                });
                sl.RegisterCallback<PointerCaptureOutEvent>(_ => a.RafraichirInterface());
                wrap.Add(sl);
                blocSliders.Add(wrap);
            }

            CurseurEntier(Tr.T("Fréquence CPU (Offset)"), -200, 500, 25, oc.cpuOffsetMhz, "MHz",
                v => { var n = session.Reglages.Copie(); n.cpuOffsetMhz = v; session.DefinirReglages(n, c); },
                oc.cpuOffsetMhz > 0 ? Palette.ThermiqueChaud : Palette.Accent);
            CurseurEntier(Tr.T("Undervolt CPU (Curve Optimizer)"), -50, 50, 5, oc.cpuUndervoltMv, "mV",
                v => { var n = session.Reglages.Copie(); n.cpuUndervoltMv = v; session.DefinirReglages(n, c); },
                oc.cpuUndervoltMv < 0 ? Palette.Valide : oc.cpuUndervoltMv > 0 ? Palette.Attention : Palette.TexteDoux);
            CurseurEntier(Tr.T("Limite puissance GPU (Power Limit)"), 70, 120, 5, oc.gpuPowerLimitPct, "%",
                v => { var n = session.Reglages.Copie(); n.gpuPowerLimitPct = v; session.DefinirReglages(n, c); },
                oc.gpuPowerLimitPct < 100 ? Palette.Valide : Palette.OrAccent);
            CurseurEntier(Tr.T("Fréquence Cœur GPU"), -150, 300, 15, oc.gpuCoreOffsetMhz, "MHz",
                v => { var n = session.Reglages.Copie(); n.gpuCoreOffsetMhz = v; session.DefinirReglages(n, c); },
                oc.gpuCoreOffsetMhz > 0 ? Palette.Accent : Palette.TexteDoux);
            CurseurEntier(Tr.T("Fréquence Mémoire VRAM"), 0, 1500, 100, oc.gpuVramOffsetMhz, "MHz",
                v => { var n = session.Reglages.Copie(); n.gpuVramOffsetMhz = v; session.DefinirReglages(n, c); },
                Palette.AccentIA);

            var tVent = Ui.TitreSection(Tr.T("Profil de ventilation"));
            tVent.style.marginTop = 4;
            blocSliders.Add(tVent);
            var vent = Ui.Onglets(new[] { Tr.T("Silencieux"), Tr.T("Équilibré"), Tr.T("Turbo") },
                Mathf.Clamp((int)oc.profilVentilo, 0, 2), i =>
                {
                    var n = session.Reglages.Copie();
                    n.profilVentilo = (ProfilVentiloOC)i;
                    IgnorerNotification = true;
                    try { session.DefinirReglages(n, c); }
                    finally { IgnorerNotification = false; }
                    a.RafraichirInterface();
                });
            vent.style.marginTop = 5;
            blocSliders.Add(vent);
            gauche.Add(blocSliders);

            // Boutons Appliquer au BIOS / Reset Stock
            var actionsOc = Ui.Ligne();
            actionsOc.style.flexWrap = Wrap.Wrap;
            var appliquerBios = Ui.BoutonPicto("bios", Tr.T("Appliquer au BIOS"), () =>
            {
                Overclock.AppliquerAuBios(c, oc);
                if (a.Sons) a.Sons.Jouer(Sons.Type.OverclockBoost);
                a.Dire(Tr.T("Profil OC/Undervolt enregistré dans le BIOS ({0:+#;-#;0} % FPS, {1:+#;-#;0} W).", Mathf.RoundToInt(res.gainFpsPct), res.deltaWatts), Niveau.Ok);
                a.RafraichirInterface();
            }, true, 15);
            appliquerBios.SetEnabled(!session.StressActif && res.risqueInstabilite != RisqueInstabilite.Critique);
            appliquerBios.style.marginRight = 8;
            appliquerBios.style.marginBottom = 6;
            actionsOc.Add(appliquerBios);

            var reset = Ui.Bouton(Tr.T("Remettre d'usine"), () =>
            {
                session.Reinitialiser(c);
                Overclock.AppliquerAuBios(c, session.Reglages);
                a.RafraichirInterface();
            });
            reset.SetEnabled(!session.StressActif);
            reset.style.marginBottom = 6;
            actionsOc.Add(reset);
            gauche.Add(actionsOc);

            // ---- Colonne droite : Impact live, Risque stabilite, Stress Test anime 20s et Conseil ingenieur
            var droiteScroll = Ui.Defilement();
            droiteScroll.style.flexGrow = 1;
            droiteScroll.style.flexBasis = 0;
            droiteScroll.style.minHeight = 0;
            corps.Add(droiteScroll);
            var droite = droiteScroll.contentContainer;

            // 4 tuiles KPI impact OC/UV
            var kpis = Ui.GrilleSouple(8);
            kpis.style.marginBottom = 10;
            VisualElement Stat(string etiq, string val, string unit, string sub, string pic, Color col)
            {
                var t = Ui.TuileStat(etiq, val, unit, sub, pic, col);
                t.style.flexGrow = 1;
                t.style.flexBasis = 150;
                t.style.marginRight = 6;
                t.style.marginBottom = 6;
                return t;
            }
            kpis.Add(Stat(Tr.T("Gain FPS"), (res.gainFpsPct >= 0 ? "+" : "") + res.gainFpsPct.ToString("0.0"), "%",
                Tr.T("IA : {0:+0.0;-0.0;0} %", res.gainIaPct), "eclair_oc", res.gainFpsPct >= 0 ? Palette.Valide : Palette.Attention));
            tuileCpuTemp = Stat(Tr.T("Temp. CPU"), Mathf.RoundToInt(res.tempCpuFinale) + " °C", "",
                Tr.T("{0} MHz ({1:+0;-0;0}°C)", res.freqCpuCibleMhz, Mathf.RoundToInt(res.deltaTempCpu)), "thermique", Palette.CouleurThermique(res.tempCpuFinale));
            kpis.Add(tuileCpuTemp);
            tuileGpuTemp = Stat(Tr.T("Temp. GPU"), Mathf.RoundToInt(res.tempGpuFinale) + " °C", "",
                Tr.T("{0} MHz ({1:+0;-0;0}°C)", res.freqGpuCibleMhz, Mathf.RoundToInt(res.deltaTempGpu)), "thermique", Palette.CouleurThermique(res.tempGpuFinale));
            kpis.Add(tuileGpuTemp);
            tuileWatts = Stat(Tr.T("À la prise"), res.wattsPriseFinal + " W", "",
                Tr.T("{0:+0;-0;0} W · {1:0.0} dB", res.deltaWatts, res.bruitFinalDb), "prise", res.deltaWatts <= 0 ? Palette.Valide : Palette.OrAccent);
            kpis.Add(tuileWatts);
            droite.Add(kpis);

            // Jauge de stabilite & risque
            Color cRisque = Overclock.CouleurRisque(res.risqueInstabilite);
            var blocStab = Ui.CarteVitree(cRisque);
            blocStab.style.marginBottom = 10;
            var teteStab = Ui.Ligne();
            teteStab.style.justifyContent = Justify.SpaceBetween;
            teteStab.Add(Ui.Texte(Tr.T("Stabilité estimée : {0} %", res.scoreStabilite), 16, Palette.Texte, true));
            teteStab.Add(Ui.Pilule(Tr.T("Risque : {0}", Overclock.NomRisque(res.risqueInstabilite)), cRisque, "stress", true));
            blocStab.Add(teteStab);
            var jaugeStab = Ui.BarreJauge(res.scoreStabilite / 100f, cRisque, Palette.Valide, 9);
            jaugeStab.style.marginTop = 6;
            blocStab.Add(jaugeStab);
            var conseil = Ui.SansTroncature(Ui.Paragraphe(res.conseilIngenieur, 13, Palette.TexteDoux));
            conseil.style.marginTop = 7;
            blocStab.Add(conseil);
            droite.Add(blocStab);

            // ---- Banc de Stress Test anime 20 secondes
            var blocStress = Ui.CarteVitree(session.Crash ? Palette.Erreur : session.Reussi ? Palette.Valide : Palette.Accent);
            blocStress.style.marginBottom = 10;
            var teteStress = Ui.Ligne();
            teteStress.style.justifyContent = Justify.SpaceBetween;
            teteStress.Add(Ui.Texte(Tr.T("Banc de Stress Test 20 s · Télémétrie temps réel"), 16, Palette.Texte, true));
            labelChronoStress = Ui.Texte(session.StressActif ? Tr.T("{0:0.0} s / 20 s", session.Progression01 * 20f) : session.Termine ? (session.Crash ? Tr.T("CRASH BSOD") : Tr.T("VALIDÉ 20 s")) : Tr.T("Prêt"), 13,
                session.Crash ? Palette.Erreur : session.Reussi ? Palette.Valide : Palette.Accent, true);
            teteStress.Add(labelChronoStress);
            blocStress.Add(teteStress);

            // Courbe live Painter2D (initialisee avec l'historique ou un apercu plat)
            float[] initCpu = new float[Mathf.Max(2, session.Historique.Count)];
            float[] initGpu = new float[Mathf.Max(2, session.Historique.Count)];
            if (session.Historique.Count >= 2)
            {
                for (int i = 0; i < session.Historique.Count; i++)
                {
                    initCpu[i] = session.Historique[i].tempCpuC;
                    initGpu[i] = session.Historique[i].tempGpuC;
                }
            }
            else
            {
                initCpu[0] = 36f; initCpu[1] = res.tempCpuFinale;
                initGpu[0] = 34f; initGpu[1] = res.tempGpuFinale;
            }
            graphiqueStress = Ui.GraphiqueCourbeMulti(new List<CourbeTelemetry.SerieCourbe>
            {
                new CourbeTelemetry.SerieCourbe { nom = "CPU °C", couleur = Palette.ThermiqueChaud, valeurs = initCpu },
                new CourbeTelemetry.SerieCourbe { nom = "GPU °C", couleur = Palette.Accent, valeurs = initGpu }
            }, 146, 25f, 105f, 92f, Palette.Erreur);
            graphiqueStress.style.marginTop = 8;
            blocStress.Add(graphiqueStress);

            barreProgStress = Ui.BarreJauge(session.Progression01, session.Crash ? Palette.Erreur : Palette.Accent, session.Crash ? Palette.Erreur : Palette.Valide, 8);
            barreProgStress.style.marginTop = 8;
            blocStress.Add(barreProgStress);

            var piedStress = Ui.Ligne();
            piedStress.style.marginTop = 10;
            piedStress.style.justifyContent = Justify.SpaceBetween;
            piedStress.style.flexWrap = Wrap.Wrap;
            labelEtatStress = Ui.SansTroncature(Ui.Paragraphe(
                session.Crash ? Tr.T("Écran bleu pédagogique ! Instabilité détectée : réduis l'offset ou l'undervolt, puis relance.")
                : session.Reussi ? Tr.T("Stress test réussi sans erreur ! Tu peux enregistrer ce profil dans le BIOS.")
                : session.StressActif ? Tr.T("Montée en charge CPU + GPU en cours…")
                : Tr.T("Lance le stress test de 20 secondes pour vérifier la tenue thermique et la stabilité."),
                13, session.Crash ? Palette.Erreur : session.Reussi ? Palette.Valide : Palette.TexteDoux, session.Crash || session.Reussi));
            labelEtatStress.style.flexGrow = 1;
            labelEtatStress.style.flexBasis = 0;
            labelEtatStress.style.marginRight = 10;
            piedStress.Add(labelEtatStress);

            tuileRpm = Ui.TuileStat(Tr.T("Ventilation"), Mathf.RoundToInt(900 + oc.FacteurVitesseVentilo(res.tempCpuFinale) * 1500) + " RPM", "", "", "ventilo_courbe", Palette.Accent);
            tuileRpm.style.width = 136;
            tuileRpm.style.marginRight = 10;
            piedStress.Add(tuileRpm);

            if (session.StressActif)
                piedStress.Add(Ui.Bouton(Tr.T("Arrêter"), () => { session.ArreterStress(); a.RafraichirInterface(); }));
            else
                piedStress.Add(Ui.BoutonPicto("stress", Tr.T("Lancer le Stress Test (20 s)"), () =>
                {
                    if (a.Sons) a.Sons.Jouer(res.crashPrevu ? Sons.Type.OverclockAlerte : Sons.Type.OverclockBoost);
                    session.DemarrerStress(c);
                    a.RafraichirInterface();
                }, true, 16));
            blocStress.Add(piedStress);
            droite.Add(blocStress);
        }
    }
}
