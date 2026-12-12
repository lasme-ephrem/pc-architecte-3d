using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum ModeUpscaling { Natif, Qualite, Equilibre, Performance }

    // Une ligne du tableau des performances en jeu (synthese historique a 3 profils).
    public struct LigneJeu
    {
        public string jeu;
        public int imagesCalculees;   // ce que le PC produit
        public int imagesAffichees;   // ce que l'ecran peut montrer
        public string limite;         // la piece qui retient les autres
    }

    // Benchmark detaille V5 pour un titre precis (12 profils, 1080p / 1440p / 4K + 1% Low + upscaling).
    public struct BenchmarkJeu
    {
        public string id;
        public string nom;
        public string categorie;
        public bool rayTracing;
        public bool lourdCpu;
        public int fps1080p, low1Pct1080p;
        public int fps1440p, low1Pct1440p;
        public int fps4K, low1Pct4K;
        public int fpsEcran, low1PctEcran;
        public int fpsAffiches;
        public string limite;
        public string technoUpscaling;
    }

    // Benchmark applicatif / creation V5 (4 charges de travail avec temps d'execution estime).
    public struct BenchmarkCreatif
    {
        public string id;
        public string nom;
        public string unite;
        public int score;
        public int scoreSur100;
        public float tempsSecondes;
        public string detail;
    }

    // Analyse approfondie des goulots d'etranglement, rendement electrique et thermique.
    public class AnalyseGoulot
    {
        public int equilibrePct;          // 0 a 100 % (100 = equilibre parfait CPU/GPU)
        public float goulotCpuPct;        // part de bridage CPU (0 si equilibre ou GPU-bound)
        public float goulotGpuPct;        // part de bridage GPU
        public string facteurPrincipal;   // Equilibre, Processeur, Carte graphique, Memoire vive, Memoire video, Thermique, PCIe
        public bool limiteRam;
        public bool limitePcie;
        public bool limiteThermique;
        public float penaliteThermiqueC;
        public float margeAlimPct;        // marge restante sur l'alimentation (%)
        public float rendementCourbePct;  // rendement reel estime sur la courbe de charge (%)
        public string explication;
    }

    // Empreinte carbone et cout total de possession (TCO) sur 5 ans.
    public class BilanEnergie
    {
        public int coutAchat;
        public float coutElectriciteAnnuel;
        public float coutElectricite5Ans;
        public float tco5Ans;
        public float kwhAnnuel;
        public float co2KgAnnuelFr;       // mix electrique France (~52 g CO2/kWh)
        public float co2KgAnnuelUe;       // moyenne UE (~230 g CO2/kWh)
        public float co2Kg5AnsFr;
        public string noteEco;            // A+, A, B, C, D, E
    }

    // Previsualisation avant installation d'une piece dans le catalogue.
    public struct ApercuChangement
    {
        public int deltaPrix;
        public int deltaScore;
        public int deltaWatts;
        public int deltaFps1440p;
        public float deltaTempCpu;
        public float deltaTempGpu;
        public float deltaBruitDb;
        public string refus;
    }

    // Une ligne du tableau des performances en IA.
    public struct LigneIA
    {
        public string modele;
        public float tailleGo;
        public bool seCharge;
        public bool toutEnMemoireVideo;
        public float jetonsParSeconde;
    }

    // Estimations chiffrees d'une configuration : chaleur par composant, bruit, electricite, TCO,
    // goulots d'etranglement, 12 jeux detailles, 4 benchmarks creatifs et IA locale.
    public class Mesures
    {
        public const float HeuresParJour = 4f;
        public const float Co2KgParKwhFrance = 0.052f;
        public const float Co2KgParKwhEurope = 0.230f;
        public static float PrixKwh => References.PrixKwh;   // tarif reglemente releve

        public int aeration;            // 0 a 100
        public float temperatureBoitier, temperatureProcesseur, temperatureCarteGraphique;
        public float bruitDb;
        public int wattsComposants, wattsPrise;
        public float rendement;
        public float chargeAlimentation; // part de la puissance de l'alimentation utilisee
        public float coutAnnuel;
        public Piece ecran;
        public readonly List<LigneJeu> jeux = new List<LigneJeu>();
        public readonly List<LigneIA> ia = new List<LigneIA>();

        // ---- Telemetrie thermique par composant V5 (utilisee par VisionThermique 3D & UI)
        public float TempCpu => temperatureProcesseur;
        public float TempGpu => temperatureCarteGraphique;
        public float TempGpu2;
        public float TempVrm;
        public float TempRam;
        public float TempSsd;
        public float TempAlim;
        public float TempBoitier => temperatureBoitier;

        // ---- Overclocking & Throttling V5
        public bool throttlingThermique;
        public float penaliteThrottlingC;
        public float penaliteThrottlingPct;
        public int scoreStabiliteOC = 100;
        public float gainFpsOcPct;
        public ModeUpscaling upscaling = ModeUpscaling.Natif;

        // ---- Suites de benchmarks & analyses V5
        public readonly List<BenchmarkJeu> jeuxDetailles = new List<BenchmarkJeu>();
        public readonly List<BenchmarkCreatif> creatif = new List<BenchmarkCreatif>();
        public AnalyseGoulot goulot = new AnalyseGoulot();
        public BilanEnergie energie = new BilanEnergie();

        public int FpsMoyen1080p => MoyenneJeux(j => j.fps1080p);
        public int FpsMoyen1440p => MoyenneJeux(j => j.fps1440p);
        public int FpsMoyen4K => MoyenneJeux(j => j.fps4K);

        int MoyenneJeux(System.Func<BenchmarkJeu, int> selecteur)
        {
            if (jeuxDetailles.Count == 0) return 0;
            int total = 0;
            for (int i = 0; i < jeuxDetailles.Count; i++) total += selecteur(jeuxDetailles[i]);
            return Mathf.RoundToInt(total / (float)jeuxDetailles.Count);
        }

        // Temperature estimee d'un emplacement donne (en degres C) pour la camera infrarouge 3D.
        public float TemperatureDe(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Processeur: return TempCpu;
                case Emplacement.CarteGraphique: return TempGpu;
                case Emplacement.CarteGraphique2: return TempGpu2 > 0f ? TempGpu2 : TempGpu;
                case Emplacement.CarteMere: return TempVrm;
                case Emplacement.Memoire: return TempRam;
                case Emplacement.Stockage: return TempSsd;
                case Emplacement.Alimentation: return TempAlim;
                case Emplacement.Boitier: return TempBoitier;
                case Emplacement.Refroidissement: return TempCpu > 0f ? Mathf.Lerp(TempBoitier, TempCpu, 0.55f) : TempBoitier;
                case Emplacement.StockageSecondaire: return TempBoitier + 7f;
                case Emplacement.Ventilation: return TempBoitier + 1.5f;
                case Emplacement.Reseau: return TempBoitier + 9f;
                case Emplacement.Ecran: return 34f;
            }
            return TempBoitier;
        }

        public static string MotBruit(float db) =>
            db < 28 ? Tr.T("presque inaudible") : db < 34 ? Tr.T("discret") : db < 40 ? Tr.T("audible") : Tr.T("bruyant");

        public static string NomUpscaling(ModeUpscaling mode)
        {
            switch (mode)
            {
                case ModeUpscaling.Qualite: return Tr.T("Qualité");
                case ModeUpscaling.Equilibre: return Tr.T("Équilibré");
                case ModeUpscaling.Performance: return Tr.T("Performance");
            }
            return Tr.T("Natif");
        }

        public static Mesures Calculer(Configuration c, float temperaturePiece = 25f, Piece ecranEssai = null) =>
            Calculer(c, temperaturePiece, ecranEssai, ModeUpscaling.Natif);

        public static Mesures Calculer(Configuration c, float temperaturePiece, Piece ecranEssai, ModeUpscaling modeUpscaling)
        {
            var m = new Mesures { upscaling = modeUpscaling };
            var boitier = c.Obtenir(Emplacement.Boitier);
            var alim = c.Obtenir(Emplacement.Alimentation);
            var carteMere = c.Obtenir(Emplacement.CarteMere);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var refroid = c.Obtenir(Emplacement.Refroidissement);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var ventilation = c.Obtenir(Emplacement.Ventilation);
            m.ecran = ecranEssai ?? c.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;

            // ---- Air : le boitier, plus les ventilateurs ajoutes ; sans branchement, presque rien ne circule.
            m.aeration = Mathf.Clamp((boitier?.fluxAir ?? 0) + (ventilation?.fluxAir ?? 0) + (c.Faite(Finition.RangerCables) ? 4 : 0), 0, 100);
            var bios = c.Bios;
            int wattsCpu = ReglagesBios.WattsProcesseur(cpu, bios);
            int wattsGpu = ReglagesBios.WattsGpu(gpu, bios);
            int wattsGpu2 = ReglagesBios.WattsGpu(gpu2, bios);
            float ecartCourbe = bios.EcartThermiqueVentilo();
            bool ventilateursBranches = c.Faite(Finition.CableVentilateurs);
            float airReel = ventilateursBranches ? m.aeration : m.aeration * 0.35f;

            // ---- Chaleur : la puissance degagee rechauffe l'air du boitier, d'autant plus qu'il se renouvelle mal.
            float tempAmbiante = Mathf.Clamp(temperaturePiece, 15f, 40f);
            m.wattsComposants = Charge(c);
            m.temperatureBoitier = tempAmbiante + m.wattsComposants / (airReel + 20f) * 1.8f;

            float tempCpuBrute = 0f;
            if (cpu != null)
            {
                float evacuation = refroid != null ? refroid.dissipationW : 25f;   // sans refroidisseur, le capot seul
                tempCpuBrute = m.temperatureBoitier + wattsCpu / evacuation * 48f + ecartCourbe;
                if (refroid != null && !c.Faite(Finition.PateThermique)) tempCpuBrute += 30f;
                // Au-dela de 100 degres le processeur ralentit de lui-meme pour ne pas depasser.
                m.temperatureProcesseur = Mathf.Min(tempCpuBrute, 105f);
            }

            float tempGpuBrute = 0f;
            if (gpu != null)
            {
                // Deux cartes serrees l'une contre l'autre : celle du haut aspire l'air chaud de celle du bas.
                tempGpuBrute = m.temperatureBoitier + 26f + wattsGpu * 0.025f + ecartCourbe * 0.8f + (gpu2 != null ? 7f : 0f);
                m.temperatureCarteGraphique = Mathf.Min(tempGpuBrute, 100f);
            }
            if (gpu2 != null)
                m.TempGpu2 = Mathf.Min(m.temperatureBoitier + 24f + wattsGpu2 * 0.025f + ecartCourbe * 0.8f, 98f);

            // ---- Carte thermique des autres composants V5
            float facteurVrm = carteMere == null ? 0.14f
                : (carteMere.id.Contains("x870") || carteMere.id.Contains("z890")) ? 0.10f
                : (carteMere.id.Contains("a620") || carteMere.id.Contains("h810")) ? 0.21f : 0.14f;
            m.TempVrm = carteMere != null
                ? Mathf.Clamp(m.temperatureBoitier + 10f + wattsCpu * facteurVrm + (bios.cpuOffsetMhz > 0 ? bios.cpuOffsetMhz * 0.015f : 0f), tempAmbiante, 105f)
                : m.temperatureBoitier;

            int freqRam = ReglagesBios.FrequenceReelle(ram, bios);
            m.TempRam = ram != null
                ? Mathf.Clamp(m.temperatureBoitier + 5f + freqRam * 0.0014f + (ram.barrettes >= 4 ? 4f : 0f), tempAmbiante, 75f)
                : m.temperatureBoitier;

            m.TempSsd = ssd != null
                ? Mathf.Clamp(m.temperatureBoitier + (ssd.generationPcie >= 5 ? 23f : 13f) + ssd.debitMo * 0.0004f, tempAmbiante, 85f)
                : m.temperatureBoitier;

            // ---- Throttling thermique & stabilite OC
            float depassementCpu = cpu != null ? Mathf.Max(0f, tempCpuBrute - 95f) : 0f;
            float depassementGpu = gpu != null ? Mathf.Max(0f, tempGpuBrute - 88f) : 0f;
            m.penaliteThrottlingC = depassementCpu + depassementGpu;
            m.throttlingThermique = m.penaliteThrottlingC > 0.5f;
            m.penaliteThrottlingPct = m.throttlingThermique ? Mathf.Clamp(m.penaliteThrottlingC * 1.35f, 2f, 35f) : 0f;
            m.scoreStabiliteOC = bios.ScoreStabilite(cpu, gpu, refroid, carteMere, m.temperatureProcesseur, m.temperatureCarteGraphique);

            // ---- Bruit : les sources s'additionnent en energie, pas en decibels.
            float energieBruit = 0f;
            void Source(Piece p) { if (p != null && p.bruitDb > 0) energieBruit += Mathf.Pow(10f, p.bruitDb / 10f); }
            Source(boitier); Source(alim); Source(refroid); Source(gpu); Source(gpu2); Source(ventilation);
            m.bruitDb = energieBruit > 0 ? 10f * Mathf.Log10(energieBruit) : 0f;
            if (energieBruit > 0) m.bruitDb += bios.EcartBruitVentilo();
            // Des pieces chaudes font tourner tous les ventilateurs plus vite.
            if (m.temperatureProcesseur > 85f || m.temperatureCarteGraphique > 85f) m.bruitDb += 3f;
            if (energieBruit > 0 && bios.gpuPowerLimitPct < 90) m.bruitDb -= (90 - bios.gpuPowerLimitPct) * 0.1f;

            // ---- Electricite : l'alimentation perd une part du courant en chaleur.
            m.rendement = Rendement(alim);
            m.wattsPrise = Mathf.RoundToInt(m.wattsComposants / m.rendement);
            m.chargeAlimentation = alim != null ? m.wattsComposants / (float)alim.puissanceW : 0f;
            m.coutAnnuel = m.wattsPrise * HeuresParJour * 365f / 1000f * PrixKwh;
            m.TempAlim = alim != null
                ? Mathf.Clamp(tempAmbiante + 7f + m.chargeAlimentation * 22f + (1f - m.rendement) * 80f, tempAmbiante, 72f)
                : m.temperatureBoitier;

            // ---- Performances en jeu (synthese 3 lignes + 12 benchmarks detailles)
            float facteurThrottle = 1f - m.penaliteThrottlingPct / 100f;
            float memoire = bios.profilMemoire || ram == null ? 1f : 0.94f;
            float bride = bios.eco ? 0.97f : 1f;
            float facteurCpuOc = bios.FacteurPerfCpu();
            float facteurGpuOc = bios.FacteurPerfGpu();

            if (cpu != null && gpu != null)
            {
                float multCpu = memoire * bride * facteurCpuOc * facteurThrottle;
                float multGpu = facteurGpuOc * facteurThrottle;
                Jeux(m, cpu, gpu, multCpu, multGpu);
                RemplirJeuxDetailles(m, cpu, gpu, ram, multCpu, multGpu, modeUpscaling);
                if (bios.EstOverclocke)
                {
                    float gainBrut = (Mathf.Lerp(facteurGpuOc, facteurCpuOc, 0.35f) * facteurThrottle - 1f) * 100f;
                    m.gainFpsOcPct = Mathf.Round(gainBrut * 10f) / 10f;
                }
            }
            if (gpu != null) Modeles(m, c);

            // ---- Benchmarks creatifs, analyse de goulot et bilan carbone/TCO
            RemplirCreatif(m, c, facteurCpuOc * facteurThrottle, facteurGpuOc * facteurThrottle);
            m.goulot = AnalyserGoulot(c, m);
            m.energie = CalculerEnergie(c, m);
            return m;
        }

        // Part des images que la carte graphique garde quand la definition augmente.
        static float FacteurDefinition(string definition)
        {
            if (definition == null) return 1f;
            if (definition.StartsWith("4K")) return 0.33f;
            if (definition.Contains("ultralarge")) return 0.5f;
            if (definition.StartsWith("1440p")) return 0.62f;
            return 1f;
        }

        static float FacteurUpscaling(Piece gpu, ModeUpscaling mode, out string nomTechno)
        {
            nomTechno = gpu == null ? "" : gpu.marque == "Nvidia" ? "DLSS 4" : gpu.marque == "AMD" ? "FSR 4" : "XeSS 2";
            if (mode == ModeUpscaling.Natif) { nomTechno = ""; return 1f; }
            bool nv = gpu != null && gpu.marque == "Nvidia";
            bool amd = gpu != null && gpu.marque == "AMD";
            switch (mode)
            {
                case ModeUpscaling.Qualite: return nv ? 1.32f : amd ? 1.28f : 1.24f;
                case ModeUpscaling.Equilibre: return nv ? 1.50f : amd ? 1.44f : 1.38f;
                case ModeUpscaling.Performance: return nv ? 1.72f : amd ? 1.64f : 1.55f;
            }
            return 1f;
        }

        static void Jeux(Mesures m, Piece cpu, Piece gpu, float multCpu, float multGpu)
        {
            float definition = FacteurDefinition(m.ecran.definition);
            // Peu de memoire video : les textures ne tiennent plus au-dela du 1080p.
            float penurie = gpu.vramGo <= 8 && definition < 1f ? 0.75f : 1f;
            void Jeu(string nom, float base1080, float plafondProcesseur, bool rayTracing)
            {
                float carte = base1080 * gpu.indiceJeu / 100f * definition * penurie * multGpu;
                if (rayTracing && gpu.marque != "Nvidia") carte *= 0.8f;
                float processeur = cpu.indiceJeu * plafondProcesseur * multCpu;
                int calculees = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(carte, processeur)));
                int affichees = Mathf.Min(calculees, m.ecran.hertz);
                string limite = calculees > m.ecran.hertz ? Tr.T("l'écran ({0} Hz)", m.ecran.hertz)
                    : processeur < carte ? Tr.T("le processeur") : Tr.T("la carte graphique");
                m.jeux.Add(new LigneJeu { jeu = nom, imagesCalculees = calculees, imagesAffichees = affichees, limite = limite });
            }
            Jeu(Tr.T("Jeu compétitif (e-sport)"), 420f, 5f, false);
            Jeu(Tr.T("Aventure à grand spectacle"), 190f, 2.2f, false);
            Jeu(Tr.T("Ray tracing poussé"), 105f, 1.6f, true);
        }

        struct ProfilJeu
        {
            public string id, nom, categorie;
            public float base1080, plafondCpu;
            public bool rt, lourdCpu;
            public int vramConseillee1440;
        }

        static readonly ProfilJeu[] ProfilsJeux =
        {
            new ProfilJeu { id = "valorant-cs2", nom = "Valorant / CS2", categorie = "Esport", base1080 = 560f, plafondCpu = 6.2f, rt = false, lourdCpu = true, vramConseillee1440 = 6 },
            new ProfilJeu { id = "fortnite-perf", nom = "Fortnite Compétitif", categorie = "Esport", base1080 = 380f, plafondCpu = 4.4f, rt = false, lourdCpu = true, vramConseillee1440 = 8 },
            new ProfilJeu { id = "cyberpunk-pt", nom = "Cyberpunk 2077 (Path Tracing)", categorie = "Ray Tracing", base1080 = 96f, plafondCpu = 1.65f, rt = true, lourdCpu = false, vramConseillee1440 = 16 },
            new ProfilJeu { id = "alan-wake-2", nom = "Alan Wake 2 (Ray Tracing)", categorie = "Ray Tracing", base1080 = 112f, plafondCpu = 1.75f, rt = true, lourdCpu = false, vramConseillee1440 = 12 },
            new ProfilJeu { id = "gta-openworld", nom = "Monde Ouvert AAA (Ultra)", categorie = "AAA", base1080 = 165f, plafondCpu = 2.0f, rt = true, lourdCpu = true, vramConseillee1440 = 12 },
            new ProfilJeu { id = "elden-ring", nom = "Elden Ring / Action RPG", categorie = "AAA", base1080 = 215f, plafondCpu = 2.6f, rt = false, lourdCpu = false, vramConseillee1440 = 8 },
            new ProfilJeu { id = "msfs-2024", nom = "Microsoft Flight Simulator", categorie = "Simulation", base1080 = 130f, plafondCpu = 1.45f, rt = false, lourdCpu = true, vramConseillee1440 = 16 },
            new ProfilJeu { id = "baldurs-gate-3", nom = "Baldur's Gate 3 (Acte 3)", categorie = "RPG", base1080 = 195f, plafondCpu = 1.85f, rt = false, lourdCpu = true, vramConseillee1440 = 10 },
            new ProfilJeu { id = "mh-wilds", nom = "Monster Hunter Wilds", categorie = "AAA", base1080 = 148f, plafondCpu = 1.9f, rt = false, lourdCpu = false, vramConseillee1440 = 12 },
            new ProfilJeu { id = "f1-sim", nom = "F1 Sim Racing", categorie = "Simulation", base1080 = 285f, plafondCpu = 3.2f, rt = true, lourdCpu = false, vramConseillee1440 = 10 },
            new ProfilJeu { id = "hl-alyx-vr", nom = "Half-Life: Alyx (VR)", categorie = "VR", base1080 = 240f, plafondCpu = 2.9f, rt = false, lourdCpu = false, vramConseillee1440 = 12 },
            new ProfilJeu { id = "indie-retro", nom = "Hades II / Indé 2D", categorie = "Indé", base1080 = 620f, plafondCpu = 6.8f, rt = false, lourdCpu = false, vramConseillee1440 = 4 },
        };

        public static List<BenchmarkJeu> CalculerJeuxDetailles(Configuration c, ModeUpscaling upscaling = ModeUpscaling.Natif, Piece ecranEssai = null)
        {
            var m = Calculer(c, 25f, ecranEssai, upscaling);
            return new List<BenchmarkJeu>(m.jeuxDetailles);
        }

        static void RemplirJeuxDetailles(Mesures m, Piece cpu, Piece gpu, Piece ram, float multCpu, float multGpu, ModeUpscaling modeUpscaling)
        {
            float facteurUp = FacteurUpscaling(gpu, modeUpscaling, out string technoUp);
            // Un gros cache L3 (3D V-Cache) et la DDR5 rapide ameliorent nettement les 1% Low.
            float bonusLow = (cpu.cacheMo >= 96 ? 0.07f : 0f) + (ram != null && ram.frequence >= 6000 ? 0.03f : 0f)
                - (ram != null && ram.capaciteGo < 16 ? 0.08f : 0f);
            float ratioLowBase = Mathf.Clamp(0.71f + bonusLow, 0.58f, 0.85f);

            int CalculerFps(ProfilJeu p, float facteurDef, bool hauteDef, out int low1, out bool limiteCpu)
            {
                float penurieVram = 1f;
                if (hauteDef && gpu.vramGo < p.vramConseillee1440)
                    penurieVram = gpu.vramGo <= 8 ? 0.70f : 0.86f;
                float facteurRt = p.rt && gpu.marque != "Nvidia" ? 0.80f : 1f;
                float bonusVcache = p.lourdCpu && cpu.cacheMo >= 96 ? 1.12f : 1f;
                float carte = p.base1080 * (gpu.indiceJeu / 100f) * facteurDef * penurieVram * facteurRt * multGpu * facteurUp;
                float proc = cpu.indiceJeu * p.plafondCpu * multCpu * bonusVcache;
                limiteCpu = proc < carte;
                int fps = Mathf.Max(5, Mathf.RoundToInt(Mathf.Min(carte, proc)));
                float ratio = ratioLowBase * (penurieVram < 0.9f ? 0.82f : 1f) * (limiteCpu ? 0.93f : 1f);
                low1 = Mathf.Max(3, Mathf.RoundToInt(fps * ratio));
                return fps;
            }

            float defEcran = FacteurDefinition(m.ecran.definition);
            bool ecranHauteDef = defEcran < 0.95f;
            for (int i = 0; i < ProfilsJeux.Length; i++)
            {
                var p = ProfilsJeux[i];
                int f1080 = CalculerFps(p, 1f, false, out int l1080, out _);
                int f1440 = CalculerFps(p, 0.62f, true, out int l1440, out _);
                int f4k = CalculerFps(p, 0.33f, true, out int l4k, out _);
                int fEcran = CalculerFps(p, defEcran, ecranHauteDef, out int lEcran, out bool limCpu);
                int affiches = Mathf.Min(fEcran, m.ecran.hertz);
                string limite = fEcran > m.ecran.hertz ? Tr.T("l'écran ({0} Hz)", m.ecran.hertz)
                    : limCpu ? Tr.T("le processeur") : Tr.T("la carte graphique");
                m.jeuxDetailles.Add(new BenchmarkJeu
                {
                    id = p.id, nom = Tr.T(p.nom), categorie = Tr.T(p.categorie),
                    rayTracing = p.rt, lourdCpu = p.lourdCpu,
                    fps1080p = f1080, low1Pct1080p = l1080,
                    fps1440p = f1440, low1Pct1440p = l1440,
                    fps4K = f4k, low1Pct4K = l4k,
                    fpsEcran = fEcran, low1PctEcran = lEcran,
                    fpsAffiches = affiches, limite = limite, technoUpscaling = technoUp
                });
            }
        }

        static void RemplirCreatif(Mesures m, Configuration c, float multCpu, float multGpu)
        {
            var cpu = c.Obtenir(Emplacement.Processeur);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            if (cpu == null && gpu == null) return;

            float cpuCalc = (cpu?.indiceCalcul ?? 15) * multCpu;
            float gpuIa = (gpu?.indiceIA ?? 15) * multGpu;
            float gpu2Ia = (gpu2?.indiceIA ?? 0) * multGpu * 0.85f;
            float optix = gpu != null && gpu.marque == "Nvidia" ? 1.25f : 0.88f;
            float facteurRam = ram == null ? 0.7f : ram.capaciteGo >= 64 ? 1.08f : ram.capaciteGo >= 32 ? 1f : 0.85f;
            float facteurSsd = ssd == null ? 0.85f : ssd.generationPcie >= 5 ? 1.08f : 1f;

            // 1. Rendu 3D Blender (Cycles OptiX / HIP)
            float brutBlender = ((gpuIa + gpu2Ia) * optix * 0.82f + cpuCalc * 0.25f) * facteurRam;
            int scoreBlender = Mathf.Max(100, Mathf.RoundToInt(brutBlender * 95f));
            int pctBlender = Mathf.Clamp(Mathf.RoundToInt(brutBlender * 0.85f), 5, 100);
            float tempsBlender = Mathf.Clamp(1850f / Mathf.Max(8f, brutBlender), 11f, 320f);
            m.creatif.Add(new BenchmarkCreatif
            {
                id = "blender-3d", nom = Tr.T("Rendu 3D Blender"), unite = "pts",
                score = scoreBlender, scoreSur100 = pctBlender, tempsSecondes = Mathf.Round(tempsBlender * 10f) / 10f,
                detail = Tr.T("Scène 3D Classroom 4K (Cycles)")
            });

            // 2. Montage Video 4K (DaVinci / Premiere)
            float brutVideo = (cpuCalc * 0.50f + (gpu?.indiceJeu ?? 15) * multGpu * 0.35f + facteurRam * 18f) * facteurSsd;
            int scoreVideo = Mathf.Max(100, Mathf.RoundToInt(brutVideo * 110f));
            int pctVideo = Mathf.Clamp(Mathf.RoundToInt(brutVideo * 0.92f), 5, 100);
            float tempsVideo = Mathf.Clamp(2600f / Mathf.Max(10f, brutVideo), 18f, 420f);
            m.creatif.Add(new BenchmarkCreatif
            {
                id = "video-4k", nom = Tr.T("Montage Vidéo 4K"), unite = "pts",
                score = scoreVideo, scoreSur100 = pctVideo, tempsSecondes = Mathf.Round(tempsVideo * 10f) / 10f,
                detail = Tr.T("Export 5 min 4K 60 ips H.265")
            });

            // 3. Compilation Code / Unreal Engine
            float brutCompil = (cpuCalc * 0.82f + (cpu?.coeurs ?? 4) * 1.1f) * facteurRam * facteurSsd;
            int scoreCompil = Mathf.Max(100, Mathf.RoundToInt(brutCompil * 100f));
            int pctCompil = Mathf.Clamp(Mathf.RoundToInt(brutCompil * 0.95f), 5, 100);
            float tempsCompil = Mathf.Clamp(4800f / Mathf.Max(10f, brutCompil), 32f, 680f);
            m.creatif.Add(new BenchmarkCreatif
            {
                id = "compilation", nom = Tr.T("Compilation Code / Unreal"), unite = "pts",
                score = scoreCompil, scoreSur100 = pctCompil, tempsSecondes = Mathf.Round(tempsCompil * 10f) / 10f,
                detail = Tr.T("Compilation C++ moteur complet")
            });

            // 4. Generation d'Image IA (Flux.1 / SDXL)
            int vramTotale = IA.MemoireVideo(c);
            float facteurVram = vramTotale >= 24 ? 1.12f : vramTotale >= 16 ? 1f : vramTotale >= 12 ? 0.72f : 0.38f;
            float brutFlux = (gpuIa * (gpu != null && gpu.marque == "Nvidia" ? 1.15f : 0.72f) + gpu2Ia * 0.5f) * facteurVram;
            int scoreFlux = Mathf.Max(50, Mathf.RoundToInt(brutFlux * 80f));
            int pctFlux = Mathf.Clamp(Mathf.RoundToInt(brutFlux * 0.88f), 5, 100);
            float tempsFlux = Mathf.Clamp(620f / Mathf.Max(4f, brutFlux), 4.5f, 240f);
            m.creatif.Add(new BenchmarkCreatif
            {
                id = "gen-ia-flux", nom = Tr.T("Génération d'Image IA (Flux)"), unite = "pts",
                score = scoreFlux, scoreSur100 = pctFlux, tempsSecondes = Mathf.Round(tempsFlux * 10f) / 10f,
                detail = Tr.T("Lot de 10 images 1024×1024 (28 étapes)")
            });
        }

        static AnalyseGoulot AnalyserGoulot(Configuration c, Mesures m)
        {
            var g = new AnalyseGoulot();
            var cpu = c.Obtenir(Emplacement.Processeur);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var carte = c.Obtenir(Emplacement.CarteMere);
            var alim = c.Obtenir(Emplacement.Alimentation);

            // Marge et courbe de rendement reelle de l'alimentation (pic autour de 50 % de charge).
            if (alim != null)
            {
                g.margeAlimPct = Mathf.Round((1f - m.chargeAlimentation) * 1000f) / 10f;
                float ecartPic = Mathf.Abs(m.chargeAlimentation - 0.5f);
                float perteCourbe = ecartPic * ecartPic * 0.10f;
                g.rendementCourbePct = Mathf.Round(Mathf.Clamp(m.rendement - perteCourbe, 0.75f, 0.96f) * 1000f) / 10f;
            }
            else
            {
                g.margeAlimPct = 0f;
                g.rendementCourbePct = m.rendement * 100f;
            }

            g.limiteRam = ram != null && ((c.Objectif == Objectif.Gamer && ram.capaciteGo < 32)
                || (c.Objectif == Objectif.IA && ram.capaciteGo < Mathf.Min(IA.MemoireVideo(c), 64))
                || ram.barrettes < 2 || !c.Bios.profilMemoire);
            g.limitePcie = ssd != null && carte != null && ssd.generationPcie > carte.generationPcie;
            g.limiteThermique = m.throttlingThermique;
            g.penaliteThermiqueC = m.penaliteThrottlingC;

            if (cpu == null || gpu == null)
            {
                g.equilibrePct = 0;
                g.facteurPrincipal = Tr.T("Incomplet");
                g.explication = Tr.T("Ajoute un processeur et une carte graphique pour analyser l'équilibre du montage.");
                return g;
            }

            // Equilibre CPU vs GPU ajuste selon la definition de l'ecran :
            // en 1080p le processeur travaille plus ; en 4K la carte graphique porte presque toute la charge.
            float def = FacteurDefinition(m.ecran.definition);
            float poidsCpuDef = def >= 0.95f ? 1.05f : def >= 0.58f ? 0.88f : 0.70f;
            float capaciteCpu = cpu.indiceJeu * c.Bios.FacteurPerfCpu() * (c.Bios.profilMemoire ? 1f : 0.94f);
            float demandeGpu = gpu.indiceJeu * c.Bios.FacteurPerfGpu() * poidsCpuDef;
            float ecart = (capaciteCpu - demandeGpu) / Mathf.Max(20f, Mathf.Max(capaciteCpu, demandeGpu));

            if (ecart < -0.08f)
            {
                g.goulotCpuPct = Mathf.Clamp(Mathf.Round(-ecart * 100f), 1f, 65f);
                g.equilibrePct = Mathf.Clamp(Mathf.RoundToInt(100f - g.goulotCpuPct * 1.15f), 25, 96);
            }
            else if (ecart > 0.22f)
            {
                g.goulotGpuPct = Mathf.Clamp(Mathf.Round((ecart - 0.14f) * 85f), 1f, 60f);
                g.equilibrePct = Mathf.Clamp(Mathf.RoundToInt(100f - g.goulotGpuPct * 0.95f), 35, 97);
            }
            else
            {
                g.equilibrePct = Mathf.Clamp(Mathf.RoundToInt(100f - Mathf.Abs(ecart) * 45f), 85, 100);
            }

            if (g.limiteThermique)
            {
                g.facteurPrincipal = Tr.T("Thermique");
                g.equilibrePct = Mathf.Min(g.equilibrePct, 72);
                g.explication = Tr.T("Surchauffe détectée (+{0} °C au-dessus du seuil) : les fréquences baissent pour protéger les puces.", Mathf.RoundToInt(g.penaliteThermiqueC));
            }
            else if (g.goulotCpuPct >= 15f)
            {
                g.facteurPrincipal = Tr.T("Processeur");
                g.explication = Tr.T("Le processeur bride la carte graphique d'environ {0} % en {1}. Un CPU plus rapide ou une définition plus haute rééquilibrera la charge.", Mathf.RoundToInt(g.goulotCpuPct), m.ecran.definition);
            }
            else if (gpu.vramGo <= 8 && def < 0.95f)
            {
                g.facteurPrincipal = Tr.T("Mémoire vidéo");
                g.equilibrePct = Mathf.Min(g.equilibrePct, 78);
                g.explication = Tr.T("Les 8 Go de mémoire vidéo saturent au-delà du 1080p, réduisant les images par seconde et les 1 % bas.");
            }
            else if (g.goulotGpuPct >= 18f)
            {
                g.facteurPrincipal = Tr.T("Carte graphique");
                g.explication = Tr.T("Le processeur a une large marge devant la carte graphique en {0} : idéal si tu prévois de monter un GPU plus puissant plus tard.", m.ecran.definition);
            }
            else if (g.limiteRam)
            {
                g.facteurPrincipal = Tr.T("Mémoire vive");
                g.explication = !c.Bios.profilMemoire
                    ? Tr.T("Active le profil EXPO/XMP dans le BIOS pour libérer toute la bande passante de la DDR5.")
                    : Tr.T("La capacité de mémoire vive commence à être juste pour exploiter confortablement le reste de la configuration.");
            }
            else if (g.limitePcie)
            {
                g.facteurPrincipal = "PCIe";
                g.explication = Tr.T("L'ensemble CPU/GPU est bien équilibré, mais ton SSD PCIe 5.0 est bridé à la vitesse du PCIe 4.0 par la carte mère.");
            }
            else
            {
                g.facteurPrincipal = Tr.T("Équilibré");
                g.explication = Tr.T("Excellent équilibre ({0} %) entre processeur et carte graphique en {1} : aucun composant majeur n'est gaspillé.", g.equilibrePct, m.ecran.definition);
            }
            return g;
        }

        static BilanEnergie CalculerEnergie(Configuration c, Mesures m)
        {
            var e = new BilanEnergie
            {
                coutAchat = c.PrixPieces,
                kwhAnnuel = m.wattsPrise * HeuresParJour * 365f / 1000f,
                coutElectriciteAnnuel = m.coutAnnuel
            };
            e.coutElectricite5Ans = e.coutElectriciteAnnuel * 5f;
            e.tco5Ans = e.coutAchat + e.coutElectricite5Ans;
            e.co2KgAnnuelFr = e.kwhAnnuel * Co2KgParKwhFrance;
            e.co2KgAnnuelUe = e.kwhAnnuel * Co2KgParKwhEurope;
            e.co2Kg5AnsFr = e.co2KgAnnuelFr * 5f;
            e.noteEco = m.wattsPrise <= 240 ? "A+" : m.wattsPrise <= 350 ? "A" : m.wattsPrise <= 480 ? "B"
                : m.wattsPrise <= 640 ? "C" : m.wattsPrise <= 850 ? "D" : "E";
            return e;
        }

        // Previsualise l'impact reel (prix, score, watts, FPS 1440p, temperatures, bruit) avant d'installer une piece.
        public static ApercuChangement PrevisualiserPiece(Configuration c, Piece candidate, Emplacement? ou = null)
        {
            var res = new ApercuChangement();
            if (c == null || candidate == null) return res;
            var cible = ou ?? candidate.emplacement;
            res.refus = Diagnostic.RaisonRefus(c, candidate, cible);
            if (res.refus != null) return res;

            var avant = Calculer(c);
            int scoreAvant = Diagnostic.Note(c);
            int prixAvant = c.PrixPieces;

            var copie = c.Cloner();
            if (!copie.Installer(candidate, cible)) return res;
            copie.FaireToutes();
            var apres = Calculer(copie);

            res.deltaPrix = copie.PrixPieces - prixAvant;
            res.deltaScore = Diagnostic.Note(copie) - scoreAvant;
            res.deltaWatts = apres.wattsPrise - avant.wattsPrise;
            res.deltaFps1440p = apres.FpsMoyen1440p - avant.FpsMoyen1440p;
            res.deltaTempCpu = Mathf.Round((apres.temperatureProcesseur - avant.temperatureProcesseur) * 10f) / 10f;
            res.deltaTempGpu = Mathf.Round((apres.temperatureCarteGraphique - avant.temperatureCarteGraphique) * 10f) / 10f;
            res.deltaBruitDb = Mathf.Round((apres.bruitDb - avant.bruitDb) * 10f) / 10f;
            return res;
        }

        // Vitesse d'une carte graphique en IA (jetons par seconde sur un petit modele).
        public static float VitesseIA(Piece gpu) => gpu.indiceIA * 1.1f * (gpu.marque == "Nvidia" ? 1f : 0.75f);

        public static int Charge(Configuration c) => 80
            + ReglagesBios.WattsProcesseur(c.Obtenir(Emplacement.Processeur), c.Bios)
            + ReglagesBios.WattsGpu(c.Obtenir(Emplacement.CarteGraphique), c.Bios)
            + ReglagesBios.WattsGpu(c.Obtenir(Emplacement.CarteGraphique2), c.Bios);

        public static float Rendement(Piece alim) => alim == null ? 0.9f : alim.certification == "Bronze" ? 0.85f :
            alim.certification == "Gold" ? 0.9f : alim.certification == "Platinum" ? 0.92f : 0.94f;

        static void Modeles(Mesures m, Configuration c)
        {
            void Modele(string nom, float go)
            {
                var b = IA.PourTaille(c, go);
                m.ia.Add(new LigneIA { modele = nom, tailleGo = go, seCharge = b.seCharge,
                    toutEnMemoireVideo = b.toutEnVideo, jetonsParSeconde = b.jetonsParSeconde });
            }
            Modele(Tr.T("Petit modèle"), 8f);
            Modele(Tr.T("Modèle moyen"), 20f);
            Modele(Tr.T("Grand modèle"), 40f);
            Modele(Tr.T("Très grand modèle"), 70f);
        }

        // La piece dont le remplacement fait gagner le plus de points par euro (null si rien a conseiller).
        public static string ConseilAmelioration(Configuration c)
        {
            var rapport = Diagnostic.Analyser(c);
            if (!rapport.complet || rapport.erreurs > 0) return null;
            int noteActuelle = Diagnostic.Note(c);
            Piece meilleure = null, remplacee = null;
            float meilleurRatio = 0f;
            int meilleurGain = 0;
            foreach (var e in new[] { Emplacement.Processeur, Emplacement.CarteGraphique, Emplacement.Memoire, Emplacement.Stockage })
            {
                var actuelle = c.Obtenir(e);
                if (actuelle == null) continue;
                foreach (var candidate in Catalogue.Pour(e))
                {
                    int surcout = candidate.prix - actuelle.prix;
                    if (surcout <= 0 || Diagnostic.RaisonRefus(c, candidate) != null) continue;
                    if (c.Budget > 0 && rapport.prixTotal + surcout > c.Budget) continue;
                    var essai = c.Cloner();
                    essai.Installer(candidate);
                    // On ne conseille pas un changement qui rendrait l'alimentation ou le refroidissement insuffisants.
                    essai.FaireToutes();
                    if (Diagnostic.Analyser(essai).erreurs > 0) continue;
                    int gain = Diagnostic.Note(essai) - noteActuelle;
                    float ratio = gain / (float)surcout;
                    if (gain >= 3 && ratio > meilleurRatio)
                    {
                        meilleurRatio = ratio;
                        meilleure = candidate;
                        remplacee = actuelle;
                        meilleurGain = gain;
                    }
                }
            }
            if (meilleure == null) return null;
            return Tr.T("La pièce à changer en premier : {0}. La remplacer par « {1} » ferait gagner {2} points pour {3} de plus.",
                Catalogue.Nom(meilleure.emplacement).ToLower(), Tr.T(meilleure.nom), meilleurGain, Tr.Prix(meilleure.prix - remplacee.prix));
        }
    }
}
