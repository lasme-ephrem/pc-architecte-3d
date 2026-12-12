using UnityEngine;

namespace PCArchitecte
{
    // Nom et debit de la liaison entre deux points du PC, selon les pieces montees.
    // Les debits sont les maximums theoriques de chaque norme, arrondis.
    public static class Debits
    {
        public struct Liaison
        {
            public string nom;      // « DDR5 double canal »
            public string debit;    // « 96 Go/s »
        }

        public static Liaison De(Lien l, Configuration c) => l.liaison ?? Entre(l.de, l.vers, c);

        public static Liaison Entre(Noeud a, Noeud b, Configuration c)
        {
            var carte = c.Obtenir(Emplacement.CarteMere);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var ecran = c.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;
            int pcie = carte != null ? carte.generationPcie : 4;

            if (a == Noeud.Alimentation || b == Noeud.Alimentation)
            {
                var autre = a == Noeud.Alimentation ? b : a;
                int watts = autre == Noeud.CarteGraphique ? ReglagesBios.WattsGpu(gpu, c.Bios)
                    : autre == Noeud.Processeur ? ReglagesBios.WattsProcesseur(cpu, c.Bios) : 80;
                string cable = autre == Noeud.CarteGraphique ? Tr.T("Câble 12V-2x6") : autre == Noeud.Processeur ? Tr.T("Câble 8 broches") : Tr.T("Câble 24 broches");
                return new Liaison { nom = cable, debit = Tr.T("jusqu'à {0} W", watts) };
            }
            if (Sont(a, b, Noeud.Memoire, Noeud.Processeur) && ram != null)
            {
                // Deux canaux de 8 octets par transfert : frequence reelle (EXPO/XMP) x 16 octets.
                int freqReelle = ReglagesBios.FrequenceReelle(ram, c.Bios);
                int go = Mathf.RoundToInt(freqReelle * 16f / 1000f * (ram.barrettes >= 2 ? 1f : 0.5f));
                return new Liaison { nom = ram.typeMemoire + (ram.barrettes >= 2 ? Tr.T(" double canal") : ""), debit = Tr.T("{0} Go/s", go) };
            }
            if ((a == Noeud.Stockage || b == Noeud.Stockage) && ssd != null)
            {
                // Un SSD plus recent que la carte mere est bride par elle.
                int generation = Mathf.Min(ssd.generationPcie, pcie);
                float go = generation < ssd.generationPcie ? 7f : ssd.debitMo / 1000f;
                return new Liaison { nom = Tr.T("PCIe {0}.0, 4 lignes", generation), debit = Tr.T("{0} Go/s", go.ToString("0.#")) };
            }
            if (a == Noeud.Ecran || b == Noeud.Ecran)
            {
                // Image non compressee : pixels x images par seconde x 30 bits.
                long pixels = ecran.definition.StartsWith("4K") ? 3840L * 2160 : ecran.definition.Contains("ultralarge") ? 3440L * 1440 : ecran.definition.StartsWith("1440p") ? 2560L * 1440 : 1920L * 1080;
                float go = pixels * ecran.hertz * 30f / 8f / 1e9f;
                return new Liaison { nom = Tr.T("Câble vidéo, {0} à {1} Hz", ecran.definition, ecran.hertz), debit = Tr.T("{0} Go/s", go.ToString("0.#")) };
            }
            if (a == Noeud.CarteGraphique || b == Noeud.CarteGraphique)
                return new Liaison { nom = Tr.T("PCIe {0}.0, 16 lignes", pcie), debit = Tr.T("{0} Go/s", pcie >= 5 ? 63 : 32) };
            if (a == Noeud.CarteMere || b == Noeud.CarteMere)
                return new Liaison { nom = Tr.T("Pistes de la carte mère"), debit = Tr.T("quelques Mo/s") };
            return new Liaison { nom = Tr.T("Pistes de la carte mère"), debit = "" };
        }

        static bool Sont(Noeud a, Noeud b, Noeud x, Noeud y) => (a == x && b == y) || (a == y && b == x);
    }
}
