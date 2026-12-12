using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    public enum UsageIA { Discuter, Ajuster, Entrainer }

    // Ou se range un modele de langage dans une machine, et a quelle vitesse il y tourne.
    public class BilanIA
    {
        public float besoinGo;                  // memoire demandee par le modele pour cet usage
        public readonly List<float> parCarte = new List<float>();   // Go ranges dans chaque carte graphique
        public float memoireVideoGo;            // total des cartes
        public float dansVideoGo;               // ce qui tient en memoire video
        public float dansViveGo;                // ce qui deborde dans la memoire vive
        public float horsMemoireGo;             // ce qui ne tient nulle part
        public bool seCharge => horsMemoireGo <= 0.01f;
        public bool toutEnVideo => seCharge && dansViveGo <= 0.01f;
        public float jetonsParSeconde;
        public int watts;                       // consommation pendant le calcul
        public float coutMensuel;               // euros d'electricite par mois
        public float heuresPourAjuster;         // duree d'un ajustement sur 10 000 exemples (usage Ajuster ou Entrainer)
    }

    // Une machine toute faite, comparee au PC du joueur dans la Vue IA.
    public class MachineIA
    {
        public string nom, detail;
        public int prix;
        public float memoireGo;     // memoire disponible pour le modele
        public float vitesse;       // jetons par seconde sur un petit modele (8 Go)
        public int watts;
        public string fiabilite;
    }

    // Modele simple de l'IA locale. Comme pour le reste du jeu, il donne des ordres de grandeur et les bonnes tendances :
    // ce qui tient en memoire video va vite, ce qui deborde va lentement, ce qui ne tient pas ne tourne pas.
    public static class IA
    {
        public static readonly int[] Tailles = { 8, 14, 32, 70, 120 };     // milliards de parametres
        public static readonly int[] Precisions = { 16, 8, 4 };            // bits par parametre
        public static readonly int[] HeuresParJour = { 2, 8, 24 };
        public const float ReserveSysteme = 6f;    // Go de memoire vive gardes pour le systeme

        public static string NomUsage(UsageIA u) =>
            u == UsageIA.Discuter ? Tr.T("Discuter") : u == UsageIA.Ajuster ? Tr.T("Ajuster") : Tr.T("Entraîner");

        public static string ExplicationUsage(UsageIA u)
        {
            switch (u)
            {
                case UsageIA.Ajuster: return Tr.T("Ajuster (« fine-tuning ») : on apprend au modèle ton vocabulaire ou ton style avec quelques milliers d'exemples. Il faut garder en mémoire, en plus du modèle, les calculs intermédiaires : environ 60 % de plus.");
                case UsageIA.Entrainer: return Tr.T("Entraîner en entier : tous les nombres du modèle sont corrigés à chaque exemple. Il faut le modèle, ses corrections et l'état de l'apprentissage : environ quatre fois sa taille, en pleine précision. C'est le travail d'un centre de calcul.");
            }
            return Tr.T("Discuter (« inférence ») : le modèle lit ta question et écrit sa réponse mot après mot. Il suffit qu'il tienne en mémoire.");
        }

        public static string QualitePrecision(int bits) =>
            bits >= 16 ? Tr.T("pleine précision : la référence") : bits >= 8 ? Tr.T("deux fois plus petit, réponses quasi identiques") : Tr.T("quatre fois plus petit, très légère perte de finesse");

        // Memoire demandee, en Go : les parametres, plus le contexte de la conversation et un peu de marge.
        public static float Besoin(int milliards, int bits, UsageIA usage)
        {
            // Un entrainement complet se fait en pleine precision, quelle que soit la precision choisie pour discuter.
            float poids = milliards * (usage == UsageIA.Entrainer ? 16 : bits) / 8f;
            float discuter = poids * 1.08f + 1.5f;
            switch (usage)
            {
                case UsageIA.Ajuster: return discuter * 1.6f + 2f;
                case UsageIA.Entrainer: return poids * 4f + 4f;
            }
            return discuter;
        }

        // Range le modele dans une machine faite de cartes graphiques (leur memoire, leur vitesse) et de memoire vive.
        public static BilanIA Ranger(float besoinGo, IList<float> memoiresVideo, IList<float> vitesses, float memoireViveGo, float vitesseProcesseur, UsageIA usage, int watts, int heuresParJour)
        {
            var b = new BilanIA { besoinGo = besoinGo, watts = watts };
            float reste = besoinGo;
            float lente = float.MaxValue;
            for (int i = 0; i < memoiresVideo.Count; i++)
            {
                float pris = Mathf.Min(reste, memoiresVideo[i]);
                b.parCarte.Add(pris);
                b.memoireVideoGo += memoiresVideo[i];
                b.dansVideoGo += pris;
                reste -= pris;
                if (pris > 0.01f) lente = Mathf.Min(lente, vitesses[i]);
            }
            float vive = Mathf.Max(0f, memoireViveGo - ReserveSysteme);
            b.dansViveGo = Mathf.Min(reste, vive);
            b.horsMemoireGo = reste - b.dansViveGo;

            if (b.seCharge)
            {
                // Plus le modele est gros, plus il y a de nombres a parcourir pour chaque mot.
                float echelle = Mathf.Pow(8f / Mathf.Max(1f, besoinGo), 0.7f);
                int cartesUtiles = b.parCarte.Count(x => x > 0.01f);
                float vitesseCartes = lente == float.MaxValue ? 0f : lente * (cartesUtiles > 1 ? 0.92f : 1f);
                float part = b.dansVideoGo / besoinGo;
                // Chaque mot traverse les deux parties : c'est la plus lente qui pese le plus.
                float inverse = 0f;
                if (part > 0.001f) inverse += part / Mathf.Max(0.01f, vitesseCartes * echelle);
                if (part < 0.999f) inverse += (1f - part) / Mathf.Max(0.01f, vitesseProcesseur * echelle);
                b.jetonsParSeconde = inverse > 0f ? 1f / inverse : 0f;
                // Apprendre coute bien plus cher que repondre : chaque exemple est lu, puis corrige.
                if (usage == UsageIA.Ajuster) b.heuresPourAjuster = 10000f * 500f / Mathf.Max(0.01f, b.jetonsParSeconde * 6f) / 3600f;
                if (usage == UsageIA.Entrainer) b.heuresPourAjuster = 10000f * 500f / Mathf.Max(0.01f, b.jetonsParSeconde * 2f) / 3600f;
            }
            b.coutMensuel = watts / 1000f * heuresParJour * 30f * References.PrixKwh;
            return b;
        }

        // Le PC du joueur.
        public static BilanIA PourConfiguration(Configuration c, int milliards, int bits, UsageIA usage, int heuresParJour)
            => PourTaille(c, Besoin(milliards, bits, usage), usage, heuresParJour);

        public static int MemoireVideo(Configuration c) =>
            (c.Obtenir(Emplacement.CarteGraphique)?.vramGo ?? 0) + (c.Obtenir(Emplacement.CarteGraphique2)?.vramGo ?? 0);

        // Même modèle pour le banc, les défis, la vue IA et les scénarios.
        public static BilanIA PourTaille(Configuration c, float go, UsageIA usage = UsageIA.Discuter, int heuresParJour = 2)
        {
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var ram = c.Obtenir(Emplacement.Memoire);
            var memoires = new List<float>();
            var vitesses = new List<float>();
            foreach (var g in new[] { gpu, gpu2 })
            {
                if (g == null) continue;
                memoires.Add(g.vramGo);
                vitesses.Add(Mesures.VitesseIA(g));
            }
            float frein = (c.Bios.eco ? 0.8f : 1f) * (c.Bios.profilMemoire ? 1f : 0.85f);
            float vitesseProcesseur = (cpu != null ? cpu.indiceCalcul : 30) * 0.08f * frein;
            // En calcul d'IA, les cartes graphiques tournent a plein, le processeur beaucoup moins.
            int watts = 80 + Mathf.RoundToInt((gpu?.watts ?? 0) * 0.92f + (gpu2?.watts ?? 0) * 0.92f + ReglagesBios.WattsProcesseur(cpu, c.Bios) * 0.45f);
            var alim = c.Obtenir(Emplacement.Alimentation);
            float rendement = Mesures.Rendement(alim);
            return Ranger(go, memoires, vitesses, ram != null ? ram.capaciteGo : 0f, vitesseProcesseur, usage, Mathf.RoundToInt(watts / rendement), heuresParJour);
        }

        // ------------------------------------------------------------ machines toutes faites

        static List<MachineIA> machines;

        // Vitesses : ordres de grandeur regles a la main, comme les indices des cartes graphiques du catalogue.
        static readonly Dictionary<string, float> Vitesses = new Dictionary<string, float>
        {
            { "machine-mac-mini-m4pro", 34f }, { "machine-mac-studio-m4max", 58f }, { "machine-mac-studio-m3ultra", 72f },
            { "machine-dgx-spark", 44f }, { "machine-framework-desktop", 27f }, { "machine-mini-ryzen-ai-max", 27f },
        };

        static readonly Dictionary<string, int> WattsParDefaut = new Dictionary<string, int>
        {
            { "machine-mac-mini-m4pro", 140 }, { "machine-mac-studio-m4max", 270 }, { "machine-mac-studio-m3ultra", 370 }, { "machine-framework-desktop", 200 },
        };

        public static List<MachineIA> Machines
        {
            get
            {
                if (machines != null) return machines;
                machines = new List<MachineIA>();
                foreach (var r in References.Machines)
                {
                    if (!r.id.StartsWith("machine-") || !Vitesses.ContainsKey(r.id)) continue;
                    int watts = r.Entier("watts_max");
                    if (watts <= 0) WattsParDefaut.TryGetValue(r.id, out watts);
                    machines.Add(new MachineIA
                    {
                        nom = r.Nom, detail = Tr.T("{0} Go de mémoire unifiée  ·  {1}", r.Entier("memoire_unifiee_go"), r.Texte("puce")),
                        prix = Mathf.RoundToInt(r.prix), memoireGo = Mathf.Max(0f, r.Entier("memoire_unifiee_go") - 8f), vitesse = Vitesses[r.id], watts = watts, fiabilite = r.fiabilite
                    });
                }
                // Station de travail a quatre cartes d'occasion : la « ferme » classique des passionnes.
                var cpu = References.Machine("cpu-9970x");
                var carte = References.Machine("cm-trx50");
                var ram = References.Machine("ram-trx50-128");
                var occasion = Catalogue.Trouver("gpu-3090-occasion");
                var alim = Catalogue.Trouver("alim-1600");
                var boitier = Catalogue.Trouver("boitier-grand");
                if (cpu != null && carte != null && ram != null && occasion != null && alim != null && boitier != null)
                    machines.Add(new MachineIA
                    {
                        nom = Tr.T("Station à 4 cartes d'occasion"), detail = Tr.T("4 × RTX 3090 (96 Go de mémoire vidéo)  ·  {0}  ·  {1}", cpu.Nom, carte.Nom),
                        prix = Mathf.RoundToInt(cpu.prix + carte.prix + ram.prix) + 4 * occasion.prix + alim.prix + boitier.prix,
                        memoireGo = 4 * occasion.vramGo, vitesse = Mesures.VitesseIA(occasion) * 0.85f, watts = 1700, fiabilite = "estime"
                    });
                machines.Sort((a, b) => a.prix.CompareTo(b.prix));
                return machines;
            }
        }

        // Une machine toute faite n'a qu'une memoire, partagee : le modele y tient ou n'y tient pas.
        public static BilanIA PourMachine(MachineIA m, int milliards, int bits, UsageIA usage, int heuresParJour) =>
            Ranger(Besoin(milliards, bits, usage), new[] { m.memoireGo }, new[] { m.vitesse }, 0f, 1f, usage, m.watts, heuresParJour);

        public static string Vitesse(float jetons) => jetons >= 10f ? Mathf.RoundToInt(jetons).ToString() : jetons.ToString("0.0");
    }
}
