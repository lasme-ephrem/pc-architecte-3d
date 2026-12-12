using System;
using UnityEngine;

namespace PCArchitecte
{
    // Reglages du micrologiciel (BIOS/UEFI) et du reglage fin (Overclocking / Undervolting).
    // Les valeurs par defaut sont celles qu'un monteur soigneux choisit : profil memoire active,
    // ventilateurs equilibres, demarrage sur le SSD, processeur et carte graphique aux valeurs d'usine.
    public class ReglagesBios
    {
        public bool profilMemoire = true;   // EXPO (AMD) ou XMP (Intel) : la memoire a sa frequence annoncee
        public int courbe = 1;              // ventilateurs : 0 silencieux, 1 equilibre, 2 performance, 3 personnalisee
        public int disqueDemarrage;         // 0 le SSD, 1 le second disque
        public bool eco;                    // limite de puissance du processeur (mode economie)

        // ---- Reglages V5 Overclocking / Undervolting / Ventilation fine (stock par defaut)
        public int cpuOffsetMhz;            // -200 a +500 MHz
        public int cpuUndervoltMv;          // -50 a +50 mV (negatif = undervolt / Curve Optimizer)
        public int gpuPowerLimitPct = 100;  // 70 a 120 %
        public int gpuCoreOffsetMhz;        // -150 a +300 MHz
        public int gpuVramOffsetMhz;        // 0 a +1500 MHz
        public int[] courbeVentilo = { 30, 50, 75, 100 }; // % PWM a 40 / 55 / 70 / 85 degres
        public bool courbeVentiloAgressive; // profil ventilation agressif pour l'overclocking
        public string modeRgbPreset = "";   // preset esthetique associe (optionnel)

        public ReglagesBios Copie()
        {
            var copie = (ReglagesBios)MemberwiseClone();
            copie.courbeVentilo = courbeVentilo != null && courbeVentilo.Length == 4
                ? (int[])courbeVentilo.Clone()
                : new[] { 30, 50, 75, 100 };
            return copie;
        }

        public bool EstOverclocke =>
            cpuOffsetMhz != 0 || cpuUndervoltMv != 0 || gpuPowerLimitPct != 100
            || gpuCoreOffsetMhz != 0 || gpuVramOffsetMhz != 0 || courbeVentiloAgressive || courbe == 3;

        public bool ParDefaut => profilMemoire && courbe == 1 && disqueDemarrage == 0 && !eco && !EstOverclocke;

        public void ReinitialiserOC()
        {
            cpuOffsetMhz = 0;
            cpuUndervoltMv = 0;
            gpuPowerLimitPct = 100;
            gpuCoreOffsetMhz = 0;
            gpuVramOffsetMhz = 0;
            courbeVentilo = new[] { 30, 50, 75, 100 };
            courbeVentiloAgressive = false;
            if (courbe == 3) courbe = 1;
        }

        public void Borner()
        {
            courbe = Mathf.Clamp(courbe, 0, 3);
            disqueDemarrage = Mathf.Clamp(disqueDemarrage, 0, 1);
            cpuOffsetMhz = Mathf.Clamp(cpuOffsetMhz, -200, 500);
            cpuUndervoltMv = Mathf.Clamp(cpuUndervoltMv, -50, 50);
            gpuPowerLimitPct = Mathf.Clamp(gpuPowerLimitPct, 70, 120);
            gpuCoreOffsetMhz = Mathf.Clamp(gpuCoreOffsetMhz, -150, 300);
            gpuVramOffsetMhz = Mathf.Clamp(gpuVramOffsetMhz, 0, 1500);
            if (courbeVentilo == null || courbeVentilo.Length != 4)
                courbeVentilo = new[] { 30, 50, 75, 100 };
            for (int i = 0; i < 4; i++)
                courbeVentilo[i] = Mathf.Clamp(courbeVentilo[i], 20, 100);
        }

        // Frequence a laquelle la memoire tourne vraiment.
        public static int FrequenceReelle(Piece ram, ReglagesBios b)
        {
            if (ram == null) return 0;
            if (b == null || b.profilMemoire || ram.typeMemoire != "DDR5") return ram.frequence;
            return Math.Min(ram.frequence, 4800);
        }

        // Multiplicateur de performance CPU apporte par l'overclocking / undervolting (1.0 au reglage d'usine).
        public float FacteurPerfCpu()
        {
            if (!EstOverclocke) return 1f;
            float gainFreq = cpuOffsetMhz * 0.00022f; // +500 MHz -> +11 %
            // Un leger undervolt libere de la marge thermique (boost tenu plus longtemps).
            float gainUv = cpuUndervoltMv < 0 && cpuUndervoltMv >= -35 ? Mathf.Abs(cpuUndervoltMv) * 0.0007f : 0f;
            return Mathf.Clamp(1f + gainFreq + gainUv, 0.90f, 1.15f);
        }

        // Multiplicateur de performance GPU apporte par power limit, frequence coeur et VRAM (1.0 au reglage d'usine).
        public float FacteurPerfGpu()
        {
            if (!EstOverclocke) return 1f;
            float deltaPl = gpuPowerLimitPct - 100;
            // Courbe realiste : baisser a 85 % ne fait perdre qu'environ 4 %, pousser a 120 % donne ~+5 %.
            float facteurPl = deltaPl >= 0f
                ? 1f + deltaPl * 0.0026f
                : 1f + deltaPl * (deltaPl >= -15f ? 0.0028f : 0.0044f);
            float gainCore = gpuCoreOffsetMhz * 0.00032f;
            float gainVram = gpuVramOffsetMhz * 0.00003f;
            return Mathf.Clamp(facteurPl * (1f + gainCore + gainVram), 0.78f, 1.18f);
        }

        // Consommation du processeur une fois la limite de puissance et l'OC/UV appliques.
        public static int WattsProcesseur(Piece cpu, ReglagesBios b)
        {
            if (cpu == null) return 0;
            if (b == null) return cpu.watts;
            float baseW = b.eco ? cpu.watts * 0.6f : cpu.watts;
            if (b.cpuOffsetMhz == 0 && b.cpuUndervoltMv == 0)
                return Mathf.RoundToInt(baseW);
            float multFreq = Mathf.Clamp(1f + b.cpuOffsetMhz * 0.00055f, 0.88f, 1.32f);
            float multVolt = Mathf.Clamp(1f + b.cpuUndervoltMv * 0.0045f, 0.78f, 1.25f);
            return Mathf.Max(20, Mathf.RoundToInt(baseW * multFreq * multVolt));
        }

        // Consommation d'une carte graphique apres power limit et overclocking.
        public static int WattsGpu(Piece gpu, ReglagesBios b)
        {
            if (gpu == null) return 0;
            if (b == null || (b.gpuPowerLimitPct == 100 && b.gpuCoreOffsetMhz == 0 && b.gpuVramOffsetMhz == 0))
                return gpu.watts;
            float pl = Mathf.Clamp(b.gpuPowerLimitPct, 70, 120) / 100f;
            float oc = Mathf.Clamp(1f + b.gpuCoreOffsetMhz * 0.00018f + b.gpuVramOffsetMhz * 0.00002f, 0.92f, 1.08f);
            return Mathf.Max(30, Mathf.RoundToInt(gpu.watts * pl * oc));
        }

        // Ecart de temperature (en degres C) du au profil de ventilation.
        public float EcartThermiqueVentilo()
        {
            if (courbeVentiloAgressive) return -5.5f;
            if (courbe == 3 && courbeVentilo != null && courbeVentilo.Length == 4)
            {
                float chargePwm = (courbeVentilo[2] + courbeVentilo[3]) * 0.5f;
                return Mathf.Clamp((87.5f - chargePwm) * 0.16f, -6f, 7f);
            }
            return courbe == 0 ? 5f : courbe == 2 ? -4f : 0f;
        }

        // Ecart de bruit (en dB) du au profil de ventilation.
        public float EcartBruitVentilo()
        {
            if (courbeVentiloAgressive) return 4.5f;
            if (courbe == 3 && courbeVentilo != null && courbeVentilo.Length == 4)
            {
                float chargePwm = (courbeVentilo[2] + courbeVentilo[3]) * 0.5f;
                return Mathf.Clamp((chargePwm - 87.5f) * 0.12f, -4f, 5f);
            }
            return courbe == 0 ? -3f : courbe == 2 ? 3f : 0f;
        }

        // Score de stabilite estime (0 a 100 %) pour les reglages d'overclocking / undervolting.
        public int ScoreStabilite(Piece cpu, Piece gpu, Piece refroid, Piece carteMere, float tempCpu, float tempGpu)
        {
            if (!EstOverclocke) return 100;
            float score = 100f;

            // Pousser la frequence CPU sans tension ou au-dela de la marge raisonnable reduit la stabilite.
            if (cpuOffsetMhz > 100) score -= (cpuOffsetMhz - 100) * 0.085f;
            if (cpuUndervoltMv < -20) score -= (Mathf.Abs(cpuUndervoltMv) - 20) * 1.15f;
            // Combiner gros OC CPU + gros undervolt est instable.
            if (cpuOffsetMhz >= 200 && cpuUndervoltMv <= -20) score -= 18f;

            if (gpuCoreOffsetMhz > 120) score -= (gpuCoreOffsetMhz - 120) * 0.16f;
            if (gpuVramOffsetMhz > 800) score -= (gpuVramOffsetMhz - 800) * 0.028f;

            // Carte mere entree de gamme limite l'etage VRM sous gros overclocking CPU.
            if (carteMere != null && cpuOffsetMhz > 150 && (carteMere.id.Contains("a620") || carteMere.id.Contains("h810")))
                score -= 18f;
            // Carte mere haut de gamme stabilise mieux l'alimentation.
            if (carteMere != null && (carteMere.id.Contains("x870") || carteMere.id.Contains("z890")))
                score += 5f;

            // Refroidissement et temperatures reelles.
            if (tempCpu > 90f) score -= (tempCpu - 90f) * 2.2f;
            if (tempGpu > 85f) score -= (tempGpu - 85f) * 1.8f;
            if (refroid != null && cpu != null && refroid.dissipationW >= WattsProcesseur(cpu, this) * 1.3f)
                score += 4f;

            return Mathf.Clamp(Mathf.RoundToInt(score), 5, 100);
        }
    }
}
