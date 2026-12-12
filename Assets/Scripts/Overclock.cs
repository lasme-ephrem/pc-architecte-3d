using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum ProfilVentiloOC { Silencieux, Equilibre, Turbo, Personnalise }

    public enum QualiteSilicium { Bronze, Argent, Or, Platine }

    public enum RisqueInstabilite { Faible, Modere, Eleve, Critique }

    [Serializable]
    public class ReglagesOC
    {
        public int cpuOffsetMhz;                 // -200 a +500 MHz
        public int cpuUndervoltMv;               // -50 a +50 mV (negatif = undervolt / Curve Optimizer)
        public int gpuPowerLimitPct = 100;       // 70 a 120 %
        public int gpuCoreOffsetMhz;             // -150 a +300 MHz
        public int gpuVramOffsetMhz;             // 0 a +1500 MHz
        public ProfilVentiloOC profilVentilo = ProfilVentiloOC.Equilibre;
        public int[] courbeVentilo = { 30, 50, 75, 100 }; // % vitesse a 40°C, 60°C, 75°C, 85°C

        public bool EstStock =>
            cpuOffsetMhz == 0 && cpuUndervoltMv == 0 && gpuPowerLimitPct == 100 &&
            gpuCoreOffsetMhz == 0 && gpuVramOffsetMhz == 0 && profilVentilo == ProfilVentiloOC.Equilibre;

        public bool EstUndervolt => cpuUndervoltMv <= -10 || gpuPowerLimitPct <= 90;

        public bool EstOverclock => cpuOffsetMhz >= 100 || gpuCoreOffsetMhz >= 75 || gpuVramOffsetMhz >= 300 || gpuPowerLimitPct >= 105;

        public ReglagesOC Copie()
        {
            var c = new ReglagesOC
            {
                cpuOffsetMhz = cpuOffsetMhz,
                cpuUndervoltMv = cpuUndervoltMv,
                gpuPowerLimitPct = gpuPowerLimitPct,
                gpuCoreOffsetMhz = gpuCoreOffsetMhz,
                gpuVramOffsetMhz = gpuVramOffsetMhz,
                profilVentilo = profilVentilo,
                courbeVentilo = new int[4]
            };
            if (courbeVentilo != null && courbeVentilo.Length == 4)
                Array.Copy(courbeVentilo, c.courbeVentilo, 4);
            else
                c.courbeVentilo = new[] { 30, 50, 75, 100 };
            c.Normaliser();
            return c;
        }

        public void Normaliser()
        {
            cpuOffsetMhz = Mathf.Clamp(cpuOffsetMhz, -200, 500);
            cpuUndervoltMv = Mathf.Clamp(cpuUndervoltMv, -50, 50);
            gpuPowerLimitPct = Mathf.Clamp(gpuPowerLimitPct, 70, 120);
            gpuCoreOffsetMhz = Mathf.Clamp(gpuCoreOffsetMhz, -150, 300);
            gpuVramOffsetMhz = Mathf.Clamp(gpuVramOffsetMhz, 0, 1500);
            if (courbeVentilo == null || courbeVentilo.Length != 4)
                courbeVentilo = new[] { 30, 50, 75, 100 };
            int prec = 20;
            for (int i = 0; i < 4; i++)
            {
                courbeVentilo[i] = Mathf.Clamp(courbeVentilo[i], prec, 100);
                prec = courbeVentilo[i];
            }
        }

        // Evalue la vitesse cible des ventilateurs (0..1) a une temperature donnee.
        public float FacteurVitesseVentilo(float tempC)
        {
            switch (profilVentilo)
            {
                case ProfilVentiloOC.Silencieux:
                    return Mathf.Lerp(0.25f, 0.62f, Mathf.InverseLerp(35f, 90f, tempC));
                case ProfilVentiloOC.Turbo:
                    return Mathf.Lerp(0.55f, 1.00f, Mathf.InverseLerp(35f, 82f, tempC));
                case ProfilVentiloOC.Personnalise:
                    if (courbeVentilo == null || courbeVentilo.Length != 4) break;
                    float[] paliers = { 40f, 60f, 75f, 85f };
                    if (tempC <= paliers[0]) return courbeVentilo[0] / 100f;
                    for (int i = 0; i < 3; i++)
                    {
                        if (tempC <= paliers[i + 1])
                        {
                            float t = Mathf.InverseLerp(paliers[i], paliers[i + 1], tempC);
                            return Mathf.Lerp(courbeVentilo[i], courbeVentilo[i + 1], t) / 100f;
                        }
                    }
                    return courbeVentilo[3] / 100f;
            }
            return Mathf.Lerp(0.32f, 0.85f, Mathf.InverseLerp(35f, 88f, tempC));
        }
    }

    public struct PresetOC
    {
        public string id;
        public string nom;
        public string description;
        public ReglagesOC reglages;
    }

    public class ResultatOC
    {
        public QualiteSilicium qualiteCpu;
        public QualiteSilicium qualiteGpu;
        public QualiteSilicium qualiteGlobale;
        public float gainFpsPct;
        public float gainIaPct;
        public int deltaWatts;
        public float deltaTempCpu;
        public float deltaTempGpu;
        public float deltaBruitDb;
        public float tempCpuFinale;
        public float tempGpuFinale;
        public float bruitFinalDb;
        public int wattsPriseFinal;
        public int scoreStabilite;            // 0 a 100 %
        public RisqueInstabilite risqueInstabilite;
        public bool risqueThrottle;
        public bool crashPrevu;               // ecran bleu / reset pilote pendant le stress test
        public float momentCrash01;           // 0..1 (1 = aucun crash)
        public int freqCpuBaseMhz;
        public int freqCpuCibleMhz;
        public int freqGpuBaseMhz;
        public int freqGpuCibleMhz;
        public string conseilIngenieur;
        public string syntheseCourte;
    }

    public struct PointStress
    {
        public float progression01;
        public float tempsSecondes;
        public float tempCpuC;
        public float tempGpuC;
        public int clockCpuMhz;
        public int clockGpuMhz;
        public int watts;
        public int fanRpm;
        public bool throttleActif;
        public bool stabiliteOk;
        public bool crashIci;
        public float crashAt01;               // -1 si stable
        public string etatTexte;
    }

    // Session interactive de reglage et de stress test (20 secondes) pour la VueOverclock.
    public class SessionOverclock
    {
        public const float DureeStressDefaut = 20f;

        public ReglagesOC Reglages { get; private set; } = new ReglagesOC();
        public bool StressActif { get; private set; }
        public float Progression01 { get; private set; }
        public bool Termine { get; private set; }
        public bool Reussi { get; private set; }
        public bool Crash { get; private set; }
        public ResultatOC DernierResultat { get; private set; }
        public readonly List<PointStress> Historique = new List<PointStress>();
        public event Action Change;

        float accumulateurEchantillon;

        public void DefinirReglages(ReglagesOC reglages, Configuration config = null)
        {
            Reglages = reglages != null ? reglages.Copie() : new ReglagesOC();
            ArreterStress(silencieux: true);
            if (config != null) DernierResultat = Overclock.Simuler(config, Reglages);
            Change?.Invoke();
        }

        public void AppliquerPreset(string presetId, Configuration config = null)
        {
            var preset = Overclock.TrouverPreset(presetId);
            DefinirReglages(preset.reglages ?? new ReglagesOC(), config);
        }

        public void Reinitialiser(Configuration config = null) => DefinirReglages(new ReglagesOC(), config);

        public void DemarrerStress(Configuration config)
        {
            if (config == null) return;
            Reglages.Normaliser();
            DernierResultat = Overclock.Simuler(config, Reglages);
            Historique.Clear();
            StressActif = true;
            Termine = false;
            Reussi = false;
            Crash = false;
            Progression01 = 0f;
            accumulateurEchantillon = 0f;
            Historique.Add(Overclock.EchantillonStress(0f, config, Reglages, DernierResultat));
            Change?.Invoke();
        }

        public void AvancerStress(Configuration config, float deltaSecondes, float dureeTotale = DureeStressDefaut)
        {
            if (!StressActif || config == null) return;
            dureeTotale = Mathf.Max(1f, dureeTotale);
            Progression01 = Mathf.Clamp01(Progression01 + Mathf.Max(0f, deltaSecondes) / dureeTotale);
            accumulateurEchantillon += Mathf.Max(0f, deltaSecondes);

            var point = Overclock.EchantillonStress(Progression01, config, Reglages, DernierResultat);
            if (accumulateurEchantillon >= 0.25f || point.crashIci || Progression01 >= 1f)
            {
                accumulateurEchantillon = 0f;
                Historique.Add(point);
            }

            if (point.crashIci)
            {
                StressActif = false;
                Termine = true;
                Crash = true;
                Reussi = false;
            }
            else if (Progression01 >= 1f)
            {
                StressActif = false;
                Termine = true;
                Crash = false;
                Reussi = true;
            }
            Change?.Invoke();
        }

        public void ArreterStress(bool silencieux = false)
        {
            StressActif = false;
            Termine = false;
            Reussi = false;
            Crash = false;
            Progression01 = 0f;
            if (!silencieux) Change?.Invoke();
        }
    }

    // Moteur pedagogique d'overclocking, d'undervolting et de loterie du silicium.
    public static class Overclock
    {
        public static readonly int[] PaliersCourbeC = { 40, 60, 75, 85 };

        public static List<PresetOC> Presets => new List<PresetOC>
        {
            new PresetOC
            {
                id = "stock",
                nom = Tr.T("Stock (Usine)"),
                description = Tr.T("Réglages d'origine des fabricants : stabilité maximale, aucune prise de risque."),
                reglages = new ReglagesOC()
            },
            new PresetOC
            {
                id = "undervolt",
                nom = Tr.T("Undervolt Silencieux (-25 mV / 85 % GPU)"),
                description = Tr.T("Abaisse tension et limite de puissance pour réduire chaleur, bruit et facture électrique sans sacrifier la fluidité."),
                reglages = new ReglagesOC
                {
                    cpuOffsetMhz = 0,
                    cpuUndervoltMv = -25,
                    gpuPowerLimitPct = 85,
                    gpuCoreOffsetMhz = 75,
                    gpuVramOffsetMhz = 400,
                    profilVentilo = ProfilVentiloOC.Silencieux
                }
            },
            new PresetOC
            {
                id = "gaming",
                nom = Tr.T("Gaming PBO + OC"),
                description = Tr.T("Optimisation équilibrée : boost processeur avec léger undervolt et overclocking graphique maîtrisé."),
                reglages = new ReglagesOC
                {
                    cpuOffsetMhz = 200,
                    cpuUndervoltMv = -15,
                    gpuPowerLimitPct = 110,
                    gpuCoreOffsetMhz = 150,
                    gpuVramOffsetMhz = 800,
                    profilVentilo = ProfilVentiloOC.Equilibre
                }
            },
            new PresetOC
            {
                id = "extreme",
                nom = Tr.T("Record Benchmark Extrême"),
                description = Tr.T("Pousse fréquences, tension et ventilation au maximum : réserve cette courbe aux meilleurs refroidissements !"),
                reglages = new ReglagesOC
                {
                    cpuOffsetMhz = 400,
                    cpuUndervoltMv = 25,
                    gpuPowerLimitPct = 120,
                    gpuCoreOffsetMhz = 240,
                    gpuVramOffsetMhz = 1300,
                    profilVentilo = ProfilVentiloOC.Turbo
                }
            }
        };

        public static PresetOC TrouverPreset(string id)
        {
            foreach (var p in Presets)
                if (p.id == id) return p;
            return Presets[0];
        }

        public static string NomProfilVentilo(ProfilVentiloOC p)
        {
            switch (p)
            {
                case ProfilVentiloOC.Silencieux: return Tr.T("Silencieux");
                case ProfilVentiloOC.Turbo: return Tr.T("Turbo");
                case ProfilVentiloOC.Personnalise: return Tr.T("Courbe 4 points");
                default: return Tr.T("Équilibré");
            }
        }

        public static string NomSilicium(QualiteSilicium q)
        {
            switch (q)
            {
                case QualiteSilicium.Platine: return Tr.T("Platine");
                case QualiteSilicium.Or: return Tr.T("Or");
                case QualiteSilicium.Argent: return Tr.T("Argent");
                default: return Tr.T("Bronze");
            }
        }

        public static string DescriptionSilicium(QualiteSilicium q)
        {
            switch (q)
            {
                case QualiteSilicium.Platine: return Tr.T("Puce d'exception : tolère un fort undervolt et des fréquences record à basse tension.");
                case QualiteSilicium.Or: return Tr.T("Très bon silicium : solide marge en overclocking comme en undervolting.");
                case QualiteSilicium.Argent: return Tr.T("Silicium dans la moyenne : répond bien aux réglages modérés.");
                default: return Tr.T("Silicium sensible : demande davantage de tension pour monter en fréquence.");
            }
        }

        public static Color CouleurSilicium(QualiteSilicium q)
        {
            switch (q)
            {
                case QualiteSilicium.Platine: return Palette.Accent;
                case QualiteSilicium.Or: return Palette.Or;
                case QualiteSilicium.Argent: return Palette.Aluminium;
                default: return Palette.Attention;
            }
        }

        public static string NomRisque(RisqueInstabilite r)
        {
            switch (r)
            {
                case RisqueInstabilite.Faible: return Tr.T("Faible");
                case RisqueInstabilite.Modere: return Tr.T("Modéré");
                case RisqueInstabilite.Eleve: return Tr.T("Élevé");
                default: return Tr.T("Critique (écran bleu)");
            }
        }

        public static Color CouleurRisque(RisqueInstabilite r)
        {
            switch (r)
            {
                case RisqueInstabilite.Faible: return Palette.Valide;
                case RisqueInstabilite.Modere: return Palette.Or;
                case RisqueInstabilite.Eleve: return Palette.Attention;
                default: return Palette.Erreur;
            }
        }

        // Qualite deterministe du silicium derivee du modele de puce, du refroidissement et de la carte mere (VRM).
        public static QualiteSilicium EvaluerSilicium(Piece puce, Configuration config)
        {
            if (puce == null) return QualiteSilicium.Bronze;
            int hash = HashDeterministe(puce.id ?? "");
            int score = 38 + (hash % 36); // base deterministe 38..73

            // Les puces haut de gamme beneficient d'un tri (binning) plus strict en usine.
            int indice = puce.emplacement == Emplacement.Processeur
                ? Mathf.Max(puce.indiceJeu, puce.indiceCalcul)
                : Mathf.Max(puce.indiceJeu, puce.indiceIA);
            if (indice >= 90) score += 14;
            else if (indice >= 75) score += 8;
            else if (indice >= 60) score += 4;

            if (config != null)
            {
                var refroid = config.Obtenir(Emplacement.Refroidissement);
                var cpu = config.Obtenir(Emplacement.Processeur);
                var cm = config.Obtenir(Emplacement.CarteMere);

                // Qualite du refroidissement -> marge thermique qui aide le silicium.
                if (refroid != null && cpu != null && cpu.watts > 0)
                {
                    float ratio = refroid.dissipationW / (float)cpu.watts;
                    if (ratio >= 1.8f) score += 10;
                    else if (ratio >= 1.35f) score += 5;
                    else if (ratio < 1.0f) score -= 12;
                }

                // Etage d'alimentation (VRM) de la carte mere.
                if (cm != null && cm.id != null)
                {
                    if (cm.id.Contains("extreme") || cm.id.Contains("creator")) score += 8;
                    else if (cm.id.Contains("x870") || cm.id.Contains("z890")) score += 4;
                    else if (cm.id.Contains("a620") || cm.id.Contains("h810")) score -= 8;
                }
            }

            if (score >= 82) return QualiteSilicium.Platine;
            if (score >= 66) return QualiteSilicium.Or;
            if (score >= 50) return QualiteSilicium.Argent;
            return QualiteSilicium.Bronze;
        }

        // Lit les reglages d'overclocking / ventilation actuels depuis le BIOS de la configuration.
        public static ReglagesOC DepuisBios(ReglagesBios bios)
        {
            if (bios == null) return new ReglagesOC();
            var oc = new ReglagesOC
            {
                cpuOffsetMhz = bios.cpuOffsetMhz,
                cpuUndervoltMv = bios.cpuUndervoltMv,
                gpuPowerLimitPct = bios.gpuPowerLimitPct,
                gpuCoreOffsetMhz = bios.gpuCoreOffsetMhz,
                gpuVramOffsetMhz = bios.gpuVramOffsetMhz,
                profilVentilo = bios.courbeVentiloAgressive || bios.courbe == 2 ? ProfilVentiloOC.Turbo
                    : bios.courbe == 0 ? ProfilVentiloOC.Silencieux
                    : bios.courbe == 3 ? ProfilVentiloOC.Personnalise
                    : ProfilVentiloOC.Equilibre,
                courbeVentilo = bios.courbeVentilo != null && bios.courbeVentilo.Length == 4
                    ? (int[])bios.courbeVentilo.Clone()
                    : new[] { 30, 50, 75, 100 }
            };
            oc.Normaliser();
            return oc;
        }

        // Ecrit les reglages d'overclocking dans le BIOS de la configuration pour les rendre actifs partout.
        public static void AppliquerAuBios(Configuration config, ReglagesOC ocBrut)
        {
            if (config == null) return;
            var oc = ocBrut != null ? ocBrut.Copie() : new ReglagesOC();
            oc.Normaliser();
            config.ChangerBios(b =>
            {
                b.cpuOffsetMhz = oc.cpuOffsetMhz;
                b.cpuUndervoltMv = oc.cpuUndervoltMv;
                b.gpuPowerLimitPct = oc.gpuPowerLimitPct;
                b.gpuCoreOffsetMhz = oc.gpuCoreOffsetMhz;
                b.gpuVramOffsetMhz = oc.gpuVramOffsetMhz;
                b.courbeVentilo = (int[])oc.courbeVentilo.Clone();
                b.courbeVentiloAgressive = oc.profilVentilo == ProfilVentiloOC.Turbo;
                b.courbe = oc.profilVentilo == ProfilVentiloOC.Silencieux ? 0
                    : oc.profilVentilo == ProfilVentiloOC.Turbo ? 2
                    : oc.profilVentilo == ProfilVentiloOC.Personnalise ? 3
                    : 1;
                b.Borner();
            });
        }

        // Simulation physique complete des reglages d'overclocking / undervolting sur une configuration.
        public static ResultatOC Simuler(Configuration config, ReglagesOC ocBrut)
        {
            var oc = ocBrut != null ? ocBrut.Copie() : new ReglagesOC();
            oc.Normaliser();
            var res = new ResultatOC { momentCrash01 = 1f };
            if (config == null)
            {
                res.scoreStabilite = 100;
                res.risqueInstabilite = RisqueInstabilite.Faible;
                res.conseilIngenieur = Tr.T("Monte un PC complet pour explorer l'overclocking et l'undervolting.");
                res.syntheseCourte = Tr.T("Aucune configuration active");
                return res;
            }

            // Calculer la reference sur un clone sans OC pre-existant pour ne jamais compter deux fois les deltas.
            var refStock = config.Cloner();
            refStock.Bios.ReinitialiserOC();
            var baseM = Mesures.Calculer(refStock);
            var cpu = refStock.Obtenir(Emplacement.Processeur);
            var gpu = refStock.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = refStock.Obtenir(Emplacement.CarteGraphique2);
            var refroid = refStock.Obtenir(Emplacement.Refroidissement);
            var cm = refStock.Obtenir(Emplacement.CarteMere);
            var alim = refStock.Obtenir(Emplacement.Alimentation);

            res.qualiteCpu = EvaluerSilicium(cpu, config);
            res.qualiteGpu = EvaluerSilicium(gpu, config);
            res.qualiteGlobale = (QualiteSilicium)Mathf.Min((int)res.qualiteCpu, (int)res.qualiteGpu);
            if (cpu == null) res.qualiteGlobale = res.qualiteGpu;
            else if (gpu == null) res.qualiteGlobale = res.qualiteCpu;

            // Frequences de base realistes selon l'indice de la puce.
            res.freqCpuBaseMhz = cpu != null ? 4600 + Mathf.RoundToInt(Mathf.Max(cpu.indiceJeu, cpu.indiceCalcul) * 9.5f) : 0;
            res.freqGpuBaseMhz = gpu != null ? 2100 + Mathf.RoundToInt(gpu.indiceJeu * 7.5f) : 0;
            res.freqCpuCibleMhz = cpu != null ? Mathf.Max(2000, res.freqCpuBaseMhz + oc.cpuOffsetMhz) : 0;
            res.freqGpuCibleMhz = gpu != null ? Mathf.Max(1200, res.freqGpuBaseMhz + oc.gpuCoreOffsetMhz) : 0;

            float bonusSiliciumCpu = (int)res.qualiteCpu * 0.14f; // 0, 0.14, 0.28, 0.42
            float bonusSiliciumGpu = (int)res.qualiteGpu * 0.14f;

            // ---- 1. Puissance (Watts) : P ~ V^2 * f pour le CPU, Power Limit + OC pour le GPU.
            int wattsCpuBase = ReglagesBios.WattsProcesseur(cpu, refStock.Bios);
            float facteurFreqCpu = cpu != null ? (1f + oc.cpuOffsetMhz / 4800f) : 1f;
            float facteurVoltCpu = 1f + oc.cpuUndervoltMv / 1150f;
            float facteurPowerCpu = Mathf.Max(0.62f, facteurVoltCpu * facteurVoltCpu * facteurFreqCpu);
            int deltaWattsCpu = cpu != null ? Mathf.RoundToInt(wattsCpuBase * (facteurPowerCpu - 1f)) : 0;

            int wattsGpuBase = (gpu?.watts ?? 0) + (gpu2?.watts ?? 0);
            float plRatio = oc.gpuPowerLimitPct / 100f;
            float ocGpuDraw = Mathf.Max(0f, oc.gpuCoreOffsetMhz) * 0.00022f + oc.gpuVramOffsetMhz * 0.00003f;
            float facteurPowerGpu = Mathf.Clamp(plRatio + ocGpuDraw * plRatio, 0.65f, 1.28f);
            int deltaWattsGpu = gpu != null ? Mathf.RoundToInt(wattsGpuBase * (facteurPowerGpu - 1f)) : 0;

            int deltaWattsComposants = deltaWattsCpu + deltaWattsGpu;
            float rendement = Mesures.Rendement(alim);
            res.deltaWatts = Mathf.RoundToInt(deltaWattsComposants / rendement);
            res.wattsPriseFinal = Mathf.Max(40, baseM.wattsPrise + res.deltaWatts);

            // ---- 2. Ventilateurs et courbes thermiques.
            float deltaTempVentilo = 0f;
            float deltaBruitVentilo = 0f;
            switch (oc.profilVentilo)
            {
                case ProfilVentiloOC.Silencieux:
                    deltaTempVentilo = 4.0f;
                    deltaBruitVentilo = -3.4f;
                    break;
                case ProfilVentiloOC.Turbo:
                    deltaTempVentilo = -5.5f;
                    deltaBruitVentilo = 4.6f;
                    break;
                case ProfilVentiloOC.Personnalise:
                    float dutyCharge = (oc.courbeVentilo[2] * 0.55f + oc.courbeVentilo[3] * 0.45f) / 100f;
                    float ecartDuty = dutyCharge - 0.80f;
                    deltaTempVentilo = -ecartDuty * 22f;
                    deltaBruitVentilo = ecartDuty * 16f;
                    break;
            }

            // ---- 3. Temperatures CPU & GPU.
            float dissipation = refroid != null ? Mathf.Max(45f, refroid.dissipationW) : 35f;
            float deltaBoitier = deltaWattsComposants / (Mathf.Max(20f, baseM.aeration) + 25f) * 1.4f;

            float tempCpuBrute = cpu != null
                ? baseM.temperatureProcesseur + deltaBoitier + deltaWattsCpu / dissipation * 46f + deltaTempVentilo
                : 0f;
            float tempGpuBrute = gpu != null
                ? baseM.temperatureCarteGraphique + deltaBoitier + deltaWattsGpu * 0.048f + deltaTempVentilo * 0.8f
                : 0f;

            res.tempCpuFinale = cpu != null ? Mathf.Clamp(tempCpuBrute, 25f, 105f) : 0f;
            res.tempGpuFinale = gpu != null ? Mathf.Clamp(tempGpuBrute, 25f, 100f) : 0f;
            res.deltaTempCpu = cpu != null ? res.tempCpuFinale - baseM.temperatureProcesseur : 0f;
            res.deltaTempGpu = gpu != null ? res.tempGpuFinale - baseM.temperatureCarteGraphique : 0f;

            // ---- 4. Throttle thermique.
            res.risqueThrottle = (cpu != null && res.tempCpuFinale >= 95f) || (gpu != null && res.tempGpuFinale >= 88f);

            // ---- 5. Bruit final.
            float bruitChaleur = 0f;
            if (res.tempCpuFinale > 85f || res.tempGpuFinale > 83f) bruitChaleur += 2.2f;
            else if (res.deltaTempCpu <= -4f && res.deltaTempGpu <= -4f) bruitChaleur -= 1.2f;
            res.deltaBruitDb = deltaBruitVentilo + bruitChaleur + (deltaWattsComposants > 80 ? 1.0f : deltaWattsComposants < -50 ? -0.8f : 0f);
            res.bruitFinalDb = Mathf.Clamp(baseM.bruitDb + res.deltaBruitDb, 18f, 62f);
            res.deltaBruitDb = res.bruitFinalDb - baseM.bruitDb;

            // ---- 6. Stabilite (0 a 100 %) : VRM, silicium, undervolt excessif, OC sans tension, PSU.
            float stabilite = 100f;

            // Marge CPU MHz vs tension et qualite du silicium
            if (cpu != null)
            {
                bool vrmFaible = cm != null && cm.id != null && (cm.id.Contains("a620") || cm.id.Contains("h810"));
                bool vrmFort = cm != null && cm.id != null && (cm.id.Contains("x870e") || cm.id.Contains("z890"));
                bool estX3D = cpu.id != null && cpu.id.Contains("x3d");

                // Un CPU X3D est plus sensible au survoltage mais excelle en undervolt (-15 a -30 mV).
                float mhzSurplus = Mathf.Max(0f, oc.cpuOffsetMhz - (120f + bonusSiliciumCpu * 260f) - (vrmFort ? 40f : 0f) + (vrmFaible ? 80f : 0f));
                if (estX3D && oc.cpuOffsetMhz > 200) mhzSurplus += (oc.cpuOffsetMhz - 200) * 0.45f;

                // Tension requise pour stabiliser l'offset MHz (un overvolt positif aide ; un undervolt tire dans l'autre sens)
                float tensionEffectiveMv = oc.cpuUndervoltMv + 18f + bonusSiliciumCpu * 24f;
                float tensionDemandeeMv = Mathf.Max(0f, oc.cpuOffsetMhz) * 0.095f;
                float deficitTension = Mathf.Max(0f, tensionDemandeeMv - tensionEffectiveMv);

                stabilite -= deficitTension * 1.15f;
                stabilite -= mhzSurplus * 0.085f;

                // Undervolt trop profond meme a frequence stock
                float limiteUndervolt = -18f - bonusSiliciumCpu * 35f; // Bronze ~-18mV, Argent ~-23mV, Or ~-28mV, Platine ~-33mV
                if (oc.cpuUndervoltMv < limiteUndervolt)
                    stabilite -= (limiteUndervolt - oc.cpuUndervoltMv) * 1.9f;

                // Survoltage dangereux sur CPU X3D ou VRM bas de gamme
                if (estX3D && oc.cpuUndervoltMv > 20) stabilite -= (oc.cpuUndervoltMv - 20) * 0.8f;
                if (vrmFaible && deltaWattsCpu > 35) stabilite -= (deltaWattsCpu - 35) * 0.35f;
            }

            // Marge GPU Core & VRAM
            if (gpu != null)
            {
                float maxCoreStable = 125f + bonusSiliciumGpu * 180f + (oc.gpuPowerLimitPct - 100) * 1.2f;
                if (oc.gpuCoreOffsetMhz > maxCoreStable)
                    stabilite -= (oc.gpuCoreOffsetMhz - maxCoreStable) * 0.28f;

                float maxVramStable = 850f + bonusSiliciumGpu * 700f;
                if (oc.gpuVramOffsetMhz > maxVramStable)
                    stabilite -= (oc.gpuVramOffsetMhz - maxVramStable) * 0.045f;

                // Gros OC GPU avec power limit trop bas -> instabilite de courbe V/F
                if (oc.gpuPowerLimitPct < 80 && oc.gpuCoreOffsetMhz > 140)
                    stabilite -= (oc.gpuCoreOffsetMhz - 140) * 0.18f;
            }

            // Chaleur critique et surcharge alimentation
            if (res.tempCpuFinale >= 98f) stabilite -= (res.tempCpuFinale - 97f) * 4.5f;
            if (res.tempGpuFinale >= 92f) stabilite -= (res.tempGpuFinale - 91f) * 4.0f;

            int wattsComposantsFinal = baseM.wattsComposants + deltaWattsComposants;
            if (alim != null && wattsComposantsFinal > alim.puissanceW)
                stabilite -= 45f + (wattsComposantsFinal - alim.puissanceW) * 0.25f;

            res.scoreStabilite = Mathf.Clamp(Mathf.RoundToInt(stabilite), 0, 100);
            res.risqueInstabilite = res.scoreStabilite >= 85 ? RisqueInstabilite.Faible
                : res.scoreStabilite >= 65 ? RisqueInstabilite.Modere
                : res.scoreStabilite >= 45 ? RisqueInstabilite.Eleve
                : RisqueInstabilite.Critique;

            res.crashPrevu = res.scoreStabilite < 45;
            res.momentCrash01 = res.crashPrevu ? Mathf.Clamp(0.22f + res.scoreStabilite / 65f, 0.20f, 0.88f) : 1f;

            // ---- 7. Gains FPS et IA (%).
            float gainCpuPct = cpu != null ? oc.cpuOffsetMhz * 0.015f : 0f;
            // Un undervolt sain libere de la marge de boost (PBO/Thermal Velocity Boost).
            if (cpu != null && oc.cpuUndervoltMv < 0 && res.scoreStabilite >= 75)
                gainCpuPct += Mathf.Min(2.4f, Mathf.Abs(oc.cpuUndervoltMv) * 0.075f);

            float gainGpuCorePct = gpu != null ? oc.gpuCoreOffsetMhz * 0.036f : 0f;
            float gainGpuVramPct = gpu != null ? oc.gpuVramOffsetMhz * 0.0022f : 0f;
            float effetPl = gpu != null
                ? (oc.gpuPowerLimitPct >= 100 ? (oc.gpuPowerLimitPct - 100) * 0.22f : (oc.gpuPowerLimitPct - 100) * 0.28f)
                : 0f;

            // Penalite si throttle thermique
            float penaliteThrottle = 0f;
            if (cpu != null && res.tempCpuFinale >= 95f) penaliteThrottle += (res.tempCpuFinale - 94f) * 1.4f;
            if (gpu != null && res.tempGpuFinale >= 88f) penaliteThrottle += (res.tempGpuFinale - 87f) * 1.6f;

            res.gainFpsPct = Mathf.Clamp(gainGpuCorePct * 0.68f + gainGpuVramPct * 0.6f + effetPl * 0.72f + gainCpuPct * 0.35f - penaliteThrottle, -25f, 22f);
            // En IA locale, la bande passante VRAM pese lourd sur la vitesse en jetons/s.
            res.gainIaPct = Mathf.Clamp(gainGpuVramPct * 2.1f + gainGpuCorePct * 0.35f + effetPl * 0.55f + gainCpuPct * 0.12f - penaliteThrottle * 0.8f, -20f, 20f);

            // ---- 8. Conseil pedagogique d'ingenieur.
            res.conseilIngenieur = ConstruireConseil(config, oc, res, alim, wattsComposantsFinal, refroid, cm);
            res.syntheseCourte = ConstruireSynthese(oc, res);
            return res;
        }

        // Echantillon de telemetrie en temps reel pour le graphique de stress test (20 secondes).
        public static PointStress EchantillonStress(float progression01, Configuration config, ReglagesOC ocBrut, ResultatOC resultat = null)
        {
            float p = Mathf.Clamp01(progression01);
            var oc = ocBrut != null ? ocBrut.Copie() : new ReglagesOC();
            var res = resultat ?? Simuler(config, oc);
            var baseM = config != null ? Mesures.Calculer(config) : new Mesures();

            float tSec = p * SessionOverclock.DureeStressDefaut;
            bool crash = res.crashPrevu && p >= res.momentCrash01;

            // Montee thermique exponentielle realiste (CPU chauffe plus vite que la boucle GPU/AIO).
            float chauffeCpu = 1f - Mathf.Exp(-p * 4.8f);
            float chauffeGpu = 1f - Mathf.Exp(-p * 3.1f);
            float ondulation = Mathf.Sin(tSec * 2.3f) * 0.65f + Mathf.Cos(tSec * 4.7f) * 0.35f;

            float tempCpuRepos = Mathf.Max(28f, baseM.temperatureBoitier + 7f);
            float tempGpuRepos = Mathf.Max(28f, baseM.temperatureBoitier + 5f);
            float tempCpu = res.tempCpuFinale > 0f ? Mathf.Lerp(tempCpuRepos, res.tempCpuFinale, chauffeCpu) + ondulation * 0.7f : 0f;
            float tempGpu = res.tempGpuFinale > 0f ? Mathf.Lerp(tempGpuRepos, res.tempGpuFinale, chauffeGpu) + ondulation * 0.5f : 0f;

            bool throttle = (tempCpu >= 95f) || (tempGpu >= 88f);
            int baisseThrottleCpu = tempCpu >= 95f ? Mathf.RoundToInt((tempCpu - 94f) * 65f) : 0;
            int baisseThrottleGpu = tempGpu >= 88f ? Mathf.RoundToInt((tempGpu - 87f) * 40f) : 0;

            int clockCpu = crash ? 0 : Mathf.Max(0, res.freqCpuCibleMhz - baisseThrottleCpu + Mathf.RoundToInt(ondulation * 18f));
            int clockGpu = crash ? 0 : Mathf.Max(0, res.freqGpuCibleMhz - baisseThrottleGpu + Mathf.RoundToInt(ondulation * 12f));

            float monteeWatts = 1f - Mathf.Exp(-p * 7f);
            int wattsRepos = Mathf.Max(45, Mathf.RoundToInt(res.wattsPriseFinal * 0.22f));
            int watts = crash ? 0 : Mathf.RoundToInt(Mathf.Lerp(wattsRepos, res.wattsPriseFinal, monteeWatts) + ondulation * 6f);

            float tempMax = Mathf.Max(tempCpu, tempGpu);
            float duty = oc.FacteurVitesseVentilo(tempMax);
            int rpm = crash ? 0 : Mathf.RoundToInt(Mathf.Lerp(550f, 2400f, duty) + ondulation * 25f);

            string etat;
            if (crash)
                etat = Tr.T("ÉCRAN BLEU — Instabilité détectée : réduis la fréquence ou ajuste la tension !");
            else if (throttle)
                etat = Tr.T("Limitation thermique (throttle) : les fréquences baissent pour protéger les puces.");
            else if (p < 0.25f)
                etat = Tr.T("Montée en charge AVX2 + GPU en cours…");
            else if (p < 0.85f)
                etat = Tr.T("Régime thermique établi — surveillance des tensions et erreurs…");
            else
                etat = Tr.T("Validation finale : aucune erreur matérielle détectée.");

            return new PointStress
            {
                progression01 = p,
                tempsSecondes = tSec,
                tempCpuC = Mathf.Clamp(tempCpu, 0f, 105f),
                tempGpuC = Mathf.Clamp(tempGpu, 0f, 100f),
                clockCpuMhz = clockCpu,
                clockGpuMhz = clockGpu,
                watts = watts,
                fanRpm = rpm,
                throttleActif = throttle && !crash,
                stabiliteOk = !crash,
                crashIci = crash,
                crashAt01 = res.crashPrevu ? res.momentCrash01 : -1f,
                etatTexte = etat
            };
        }

        static string ConstruireSynthese(ReglagesOC oc, ResultatOC r)
        {
            if (oc.EstStock) return Tr.T("Profil usine : températures et stabilité de référence.");
            if (r.crashPrevu) return Tr.T("Instable ({0} %) : crash attendu sous charge soutenue.", r.scoreStabilite);
            if (r.risqueThrottle) return Tr.T("Surchauffe : la limitation thermique annule une partie des gains.");
            if (r.deltaWatts <= -20 && r.gainFpsPct >= -1f)
                return Tr.T("Undervolt exemplaire : {0} W et {1} dB tout en gardant les performances.", r.deltaWatts, r.deltaBruitDb.ToString("+0.#;-0.#;0"));
            if (r.gainFpsPct >= 5f)
                return Tr.T("Overclocking efficace : +{0} % en jeu, stabilité {1} %.", r.gainFpsPct.ToString("0.#"), r.scoreStabilite);
            return Tr.T("Réglage modéré : stabilité {0} %, {1} W.", r.scoreStabilite, r.deltaWatts >= 0 ? "+" + r.deltaWatts : r.deltaWatts.ToString());
        }

        static string ConstruireConseil(Configuration config, ReglagesOC oc, ResultatOC res, Piece alim, int wattsComposantsFinal, Piece refroid, Piece cm)
        {
            if (alim != null && wattsComposantsFinal > alim.puissanceW)
                return Tr.T("Surcharge alimentation : {0} W demandés pour une alimentation de {1} W. La protection OCP coupera le PC en charge : baisse la limite GPU ou passe sur un bloc plus puissant.", wattsComposantsFinal, alim.puissanceW);

            if (res.crashPrevu && oc.cpuUndervoltMv <= -25)
                return Tr.T("Undervolt trop agressif pour ce silicium ({0}) : à {1} mV, les cœurs manquent de tension lors des pics de boost. Remonte par paliers de 5 mV pour retrouver un PC stable.", NomSilicium(res.qualiteCpu), oc.cpuUndervoltMv);

            if (res.crashPrevu)
                return Tr.T("Instabilité critique ({0} %) : la fréquence visée dépasse ce que cette puce ({1}) encaisse avec cette tension. Réduis l'offset MHz ou passe sur une carte mère aux VRM plus costauds.", res.scoreStabilite, NomSilicium(res.qualiteGlobale));

            if (res.risqueThrottle)
            {
                bool petitRefroid = refroid != null && refroid.typeRefroidissement != TypeRefroidissement.Watercooling && refroid.dissipationW < 200;
                if (petitRefroid)
                    return Tr.T("Limitation thermique atteinte : l'overclocking génère plus de watts que ton ventirad ne peut en dissiper. Un watercooling 240/360 mm ou un undervolt de -20 mV réglerait le problème.");
                return Tr.T("Limitation thermique détectée : le silicium réduit sa fréquence pour rester sous le seuil critique. Augmente la courbe de ventilation ou diminue légèrement la tension.");
            }

            if (oc.EstStock)
                return Tr.T("Astuce d'ingénieur : essaie un undervolt (-20 à -30 mV CPU et 85 % de limite GPU). La puissance baisse avec le carré de la tension : moins de chaleur et de bruit, sans perdre de FPS !");

            if (oc.EstUndervolt && res.deltaWatts < -15 && res.gainFpsPct >= -1.5f)
                return Tr.T("Excellent rendement ! En réduisant la tension et la limite GPU, tu évites la zone inefficace de la courbe fréquence/tension : le PC reste frais, silencieux et presque aussi rapide.");

            if (oc.gpuVramOffsetMhz >= 600 && config.Objectif == Objectif.IA)
                return Tr.T("Bien pensé pour l'IA locale : la génération de jetons est limitée par la bande passante mémoire. L'overclocking de la VRAM (+{0} MHz) apporte ici +{1} % en IA.", oc.gpuVramOffsetMhz, res.gainIaPct.ToString("0.#"));

            if (cm != null && cm.id != null && (cm.id.Contains("a620") || cm.id.Contains("h810")) && oc.cpuOffsetMhz > 150)
                return Tr.T("Attention aux VRM : cette carte mère d'entrée de gamme chauffe vite en overclocking processeur. Privilégie un undervolt ou une carte B850/X870E/Z890 pour pousser plus loin.");

            return Tr.T("Réglage cohérent ({0} % de stabilité). Lance le stress test de 20 secondes pour vérifier que la température et les fréquences restent stables en charge soutenue.", res.scoreStabilite);
        }

        static int HashDeterministe(string texte)
        {
            unchecked
            {
                int h = 23;
                for (int i = 0; i < texte.Length; i++)
                    h = h * 31 + texte[i];
                return Math.Abs(h);
            }
        }
    }
}
