namespace PCArchitecte
{
    // Reglages du micrologiciel (BIOS/UEFI) de la carte mere.
    // Les valeurs par defaut sont celles qu'un monteur soigneux choisit : profil memoire active,
    // ventilateurs equilibres, demarrage sur le SSD, processeur a pleine puissance.
    public class ReglagesBios
    {
        public bool profilMemoire = true;   // EXPO (AMD) ou XMP (Intel) : la memoire a sa frequence annoncee
        public int courbe = 1;              // ventilateurs : 0 silencieux, 1 equilibre, 2 performance
        public int disqueDemarrage;         // 0 le SSD, 1 le second disque
        public bool eco;                    // limite de puissance du processeur (mode economie)

        public ReglagesBios Copie() => (ReglagesBios)MemberwiseClone();

        public bool ParDefaut => profilMemoire && courbe == 1 && disqueDemarrage == 0 && !eco;

        // Frequence a laquelle la memoire tourne vraiment.
        public static int FrequenceReelle(Piece ram, ReglagesBios b)
        {
            if (ram == null) return 0;
            if (b.profilMemoire || ram.typeMemoire != "DDR5") return ram.frequence;
            return System.Math.Min(ram.frequence, 4800);
        }

        // Consommation du processeur une fois la limite de puissance appliquee.
        public static int WattsProcesseur(Piece cpu, ReglagesBios b) => cpu == null ? 0 : b.eco ? UnityEngine.Mathf.RoundToInt(cpu.watts * 0.6f) : cpu.watts;
    }
}
