using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    public enum UsageIA { Discuter, Ajuster, Entrainer }

    public enum FamilleModeleIA { LLM, Image, Audio, Video }

    // Un modele d'IA locale reel (LLM, image, audio ou video) avec ses parametres memoire et KV-Cache.
    public class ModeleIA
    {
        public string id, nom, editeur, resume, casUsage;
        public FamilleModeleIA famille;
        public float milliardsParametres;
        public float milliardsActifs;       // pour les modeles MoE (Mixture of Experts)
        public bool estMoE;
        public int bitsParDefaut = 4;       // 4, 8 ou 16 bits
        public float taillePoidsQ4Go;       // poids de reference a la precision par defaut
        public float facteurKvParKTokensGo; // Go de KV-cache par tranche de 1 000 jetons de contexte
    }

    // Comparaison economique Cloud API / abonnements vs IA locale sur le PC du joueur.
    public class BilanRoiIA
    {
        public int prixPc;
        public float coutElectriciteMensuel;
        public float coutCloudMensuelEquivalent;
        public float economieMensuelle;
        public float moisAmortissement;
        public float economieSur3Ans;
        public string verdict;
    }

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

        // ---- Details V5 : ventilation memoire (Poids + KV-Cache + Surcharge) et latence
        public float poidsGo;
        public float kvCacheGo;
        public float surchargeGo;
        public int contexteTokens = 8192;
        public float prefillTokParSec;          // vitesse de lecture du prompt (jetons/s)
        public float ttftSecondes;              // temps avant le premier mot pour un prompt de 1 000 jetons
        public float tempsMediaSecondes;        // image / audio / video : temps par unite produite
        public string etiquetteVitesse = "";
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

    // Modele d'IA locale V5 : 17 modeles modernes (LLM 4B a 671B MoE, Image, Audio, Video),
    // decomposition Poids + KV-Cache + Surcharge selon le contexte (4K a 128K), Prefill/TTFT et ROI Cloud vs Local.
    public static class IA
    {
        public static readonly int[] Tailles = { 8, 14, 32, 70, 120 };     // milliards de parametres
        public static readonly int[] Precisions = { 16, 8, 4 };            // bits par parametre
        public static readonly int[] HeuresParJour = { 2, 8, 24 };
        public static readonly int[] Contextes = { 4096, 16384, 32768, 65536, 131072 };
        public const float ReserveSysteme = 6f;    // Go de memoire vive gardes pour le systeme

        public static readonly List<ModeleIA> Modeles = ConstruireModeles();

        static List<ModeleIA> ConstruireModeles() => new List<ModeleIA>
        {
            new ModeleIA { id = "gemma3-4b", nom = "Gemma 3 4B", editeur = "Google", famille = FamilleModeleIA.LLM,
                milliardsParametres = 4f, milliardsActifs = 4f, bitsParDefaut = 4, taillePoidsQ4Go = 2.8f, facteurKvParKTokensGo = 0.06f,
                casUsage = "Assistant ultra-rapide", resume = "Très léger et multimodal : tourne instantanément même sur un GPU de 8 Go." },
            new ModeleIA { id = "qwen3-8b", nom = "Qwen 3 8B", editeur = "Alibaba", famille = FamilleModeleIA.LLM,
                milliardsParametres = 8f, milliardsActifs = 8f, bitsParDefaut = 4, taillePoidsQ4Go = 5.2f, facteurKvParKTokensGo = 0.12f,
                casUsage = "Discussion et code léger", resume = "Modèle polyvalent avec mode raisonnement : idéal sur carte 8 à 12 Go." },
            new ModeleIA { id = "gemma3-12b", nom = "Gemma 3 12B", editeur = "Google", famille = FamilleModeleIA.LLM,
                milliardsParametres = 12f, milliardsActifs = 12f, bitsParDefaut = 4, taillePoidsQ4Go = 7.6f, facteurKvParKTokensGo = 0.16f,
                casUsage = "Assistant polyvalent 12 Go", resume = "Excellent équilibre entre qualité rédactionnelle et vitesse sur 12 à 16 Go." },
            new ModeleIA { id = "deepseek-r1-14b", nom = "DeepSeek-R1 14B", editeur = "DeepSeek", famille = FamilleModeleIA.LLM,
                milliardsParametres = 14f, milliardsActifs = 14f, bitsParDefaut = 4, taillePoidsQ4Go = 8.9f, facteurKvParKTokensGo = 0.18f,
                casUsage = "Raisonnement et maths", resume = "Modèle distillé spécialisé dans la logique étape par étape sur 12 à 16 Go." },
            new ModeleIA { id = "mistral-small-24b", nom = "Mistral Small 3.1 24B", editeur = "Mistral AI", famille = FamilleModeleIA.LLM,
                milliardsParametres = 24f, milliardsActifs = 24f, bitsParDefaut = 4, taillePoidsQ4Go = 14.2f, facteurKvParKTokensGo = 0.22f,
                casUsage = "Français natif et contexte long", resume = "Modèle européen rapide et très bon en français, taillé pour les cartes 16 à 24 Go." },
            new ModeleIA { id = "gemma3-27b", nom = "Gemma 3 27B", editeur = "Google", famille = FamilleModeleIA.LLM,
                milliardsParametres = 27f, milliardsActifs = 27f, bitsParDefaut = 4, taillePoidsQ4Go = 16.5f, facteurKvParKTokensGo = 0.24f,
                casUsage = "Qualité pro sur un seul GPU", resume = "Le sommet dense de Google : exploite pleinement une carte graphique de 24 Go." },
            new ModeleIA { id = "qwen3-32b", nom = "Qwen 3 32B", editeur = "Alibaba", famille = FamilleModeleIA.LLM,
                milliardsParametres = 32f, milliardsActifs = 32f, bitsParDefaut = 4, taillePoidsQ4Go = 19.4f, facteurKvParKTokensGo = 0.26f,
                casUsage = "Développement et analyse", resume = "Référence locale pour le code et le raisonnement sur GPU 24 à 32 Go." },
            new ModeleIA { id = "deepseek-r1-70b", nom = "DeepSeek-R1 70B", editeur = "DeepSeek", famille = FamilleModeleIA.LLM,
                milliardsParametres = 70f, milliardsActifs = 70f, bitsParDefaut = 4, taillePoidsQ4Go = 41.5f, facteurKvParKTokensGo = 0.34f,
                casUsage = "Raisonnement avancé", resume = "Exige 48 Go de VRAM (ou bi-GPU) pour raisonner vite sans déborder en RAM." },
            new ModeleIA { id = "qwen3-72b", nom = "Qwen 3 72B", editeur = "Alibaba", famille = FamilleModeleIA.LLM,
                milliardsParametres = 72f, milliardsActifs = 72f, bitsParDefaut = 4, taillePoidsQ4Go = 43.0f, facteurKvParKTokensGo = 0.36f,
                casUsage = "Station IA polyvalente", resume = "Grand modèle généraliste rivalisant avec les API cloud sur station 48 à 64 Go." },
            new ModeleIA { id = "llama4-scout", nom = "Llama 4 Scout (109B MoE)", editeur = "Meta", famille = FamilleModeleIA.LLM,
                milliardsParametres = 109f, milliardsActifs = 17f, estMoE = true, bitsParDefaut = 4, taillePoidsQ4Go = 61.0f, facteurKvParKTokensGo = 0.14f,
                casUsage = "Contexte géant rapide (MoE)", resume = "Architecture Mixture-of-Experts : 109 milliards au total mais seulement 17 actifs par mot, très rapide si toute la VRAM suit." },
            new ModeleIA { id = "mistral-large-123b", nom = "Mistral Large 2 123B", editeur = "Mistral AI", famille = FamilleModeleIA.LLM,
                milliardsParametres = 123f, milliardsActifs = 123f, bitsParDefaut = 4, taillePoidsQ4Go = 69.0f, facteurKvParKTokensGo = 0.48f,
                casUsage = "Expertise multi-GPU", resume = "Modèle dense massif : demande une station de travail 80 à 96 Go de mémoire vidéo." },
            new ModeleIA { id = "llama4-maverick", nom = "Llama 4 Maverick (400B MoE)", editeur = "Meta", famille = FamilleModeleIA.LLM,
                milliardsParametres = 400f, milliardsActifs = 17f, estMoE = true, bitsParDefaut = 4, taillePoidsQ4Go = 215.0f, facteurKvParKTokensGo = 0.18f,
                casUsage = "Station extrême 256 Go", resume = "128 experts spécialisés : nécessite une machine à mémoire unifiée 256 Go ou plusieurs cartes pro." },
            new ModeleIA { id = "deepseek-r1-671b", nom = "DeepSeek-R1 671B (MoE)", editeur = "DeepSeek", famille = FamilleModeleIA.LLM,
                milliardsParametres = 671f, milliardsActifs = 37f, estMoE = true, bitsParDefaut = 4, taillePoidsQ4Go = 355.0f, facteurKvParKTokensGo = 0.08f,
                casUsage = "Modèle frontière de cluster", resume = "Le géant open-weight complet : dépasse presque tous les PC domestiques même compressé en 4 bits." },
            new ModeleIA { id = "sdxl-turbo", nom = "Stable Diffusion XL (SDXL)", editeur = "Stability AI", famille = FamilleModeleIA.Image,
                milliardsParametres = 6.6f, milliardsActifs = 6.6f, bitsParDefaut = 16, taillePoidsQ4Go = 7.2f, facteurKvParKTokensGo = 0f,
                casUsage = "Génération d'images rapide", resume = "Crée des images 1024×1024 en quelques secondes sur n'importe quel GPU de 8 à 12 Go." },
            new ModeleIA { id = "flux1-dev", nom = "Flux.1 Dev (12B)", editeur = "Black Forest Labs", famille = FamilleModeleIA.Image,
                milliardsParametres = 12f, milliardsActifs = 12f, bitsParDefaut = 8, taillePoidsQ4Go = 13.5f, facteurKvParKTokensGo = 0f,
                casUsage = "Photoréalisme et typographie", resume = "Référence de la génération d'images locale : confortable dès 16 Go de VRAM." },
            new ModeleIA { id = "whisper-large-v3", nom = "Whisper Large v3", editeur = "OpenAI", famille = FamilleModeleIA.Audio,
                milliardsParametres = 1.55f, milliardsActifs = 1.55f, bitsParDefaut = 16, taillePoidsQ4Go = 3.4f, facteurKvParKTokensGo = 0f,
                casUsage = "Transcription audio locale", resume = "Transcrit et traduit l'audio plus vite que le temps réel avec seulement 4 Go de VRAM." },
            new ModeleIA { id = "wan-video-14b", nom = "Wan 2.1 Vidéo 14B", editeur = "Alibaba", famille = FamilleModeleIA.Video,
                milliardsParametres = 14f, milliardsActifs = 14f, bitsParDefaut = 8, taillePoidsQ4Go = 17.5f, facteurKvParKTokensGo = 0f,
                casUsage = "Génération vidéo 720p locale", resume = "Très gourmand en calcul et en VRAM (16 à 24 Go) pour générer des séquences vidéo de 5 secondes." },
        };

        public static ModeleIA TrouverModele(string id) => Modeles.FirstOrDefault(m => m.id == id);

        public static string NomFamille(FamilleModeleIA f)
        {
            switch (f)
            {
                case FamilleModeleIA.Image: return Tr.T("Image");
                case FamilleModeleIA.Audio: return Tr.T("Audio");
                case FamilleModeleIA.Video: return Tr.T("Vidéo");
            }
            return Tr.T("Langage (LLM)");
        }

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

        // Ventilation exacte en Go : Poids + KV-Cache (selon contexte) + Surcharge CUDA/framework.
        public static void CalculerMemoireModele(ModeleIA m, int bits, int contexteTokens, UsageIA usage, out float poidsGo, out float kvGo, out float surchargeGo)
        {
            int b = bits > 0 ? bits : m.bitsParDefaut;
            if (usage == UsageIA.Entrainer) b = 16;
            float ratioBits = b / (float)Mathf.Max(4, m.bitsParDefaut);
            poidsGo = m.taillePoidsQ4Go * ratioBits;
            kvGo = m.famille == FamilleModeleIA.LLM ? m.facteurKvParKTokensGo * (Mathf.Max(1024, contexteTokens) / 1000f) : 0f;
            surchargeGo = m.famille == FamilleModeleIA.Video ? 2.5f : m.famille == FamilleModeleIA.Image ? 1.8f : 1.2f;
            if (usage == UsageIA.Ajuster)
            {
                surchargeGo += poidsGo * 0.55f + 1.5f;
            }
            else if (usage == UsageIA.Entrainer)
            {
                surchargeGo += poidsGo * 2.8f + 3.0f;
            }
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

            // Ventilation par defaut si non renseignee par EvaluerModele.
            b.poidsGo = besoinGo * 0.84f;
            b.kvCacheGo = besoinGo * 0.08f;
            b.surchargeGo = Mathf.Max(0f, besoinGo - b.poidsGo - b.kvCacheGo);

            if (b.seCharge)
            {
                // Plus le modele est gros, plus il y a de nombres a parcourir pour chaque mot.
                float echelle = Mathf.Pow(8f / Mathf.Max(1f, besoinGo), 0.7f);
                int cartesUtiles = b.parCarte.Count(x => x > 0.01f);
                float vitesseCartes = lente == float.MaxValue ? 0f : lente * (cartesUtiles > 1 ? 0.92f : 1f);
                float part = b.dansVideoGo / Mathf.Max(0.01f, besoinGo);
                // Chaque mot traverse les deux parties : c'est la plus lente qui pese le plus.
                float inverse = 0f;
                if (part > 0.001f) inverse += part / Mathf.Max(0.01f, vitesseCartes * echelle);
                if (part < 0.999f) inverse += (1f - part) / Mathf.Max(0.01f, vitesseProcesseur * echelle);
                b.jetonsParSeconde = inverse > 0f ? 1f / inverse : 0f;
                b.prefillTokParSec = b.jetonsParSeconde * (b.toutEnVideo ? 8.5f : 3.2f);
                b.ttftSecondes = Mathf.Round((1000f / Mathf.Max(1f, b.prefillTokParSec) + 0.12f) * 100f) / 100f;
                b.etiquetteVitesse = Tr.T("{0} jetons/s", Vitesse(b.jetonsParSeconde));
                // Apprendre coute bien plus cher que repondre : chaque exemple est lu, puis corrige.
                if (usage == UsageIA.Ajuster) b.heuresPourAjuster = 10000f * 500f / Mathf.Max(0.01f, b.jetonsParSeconde * 6f) / 3600f;
                if (usage == UsageIA.Entrainer) b.heuresPourAjuster = 10000f * 500f / Mathf.Max(0.01f, b.jetonsParSeconde * 2f) / 3600f;
            }
            else
            {
                b.etiquetteVitesse = Tr.T("Ne tient pas");
            }
            b.coutMensuel = watts / 1000f * heuresParJour * 30f * References.PrixKwh;
            return b;
        }

        // Evaluation complete V5 d'un modele reel du catalogue IA (avec KV-Cache, MoE, Prefill, TTFT et temps media).
        public static BilanIA EvaluerModele(Configuration c, ModeleIA modele, int bits = 0, int contexteTokens = 8192, UsageIA usage = UsageIA.Discuter, int heuresParJour = 2)
        {
            if (modele == null) return new BilanIA();
            int bChoisis = bits > 0 ? bits : modele.bitsParDefaut;
            CalculerMemoireModele(modele, bChoisis, contexteTokens, usage, out float poids, out float kv, out float surcharge);
            float totalGo = poids + kv + surcharge;
            var bilan = PourTaille(c, totalGo, usage, heuresParJour);
            bilan.poidsGo = Mathf.Round(poids * 10f) / 10f;
            bilan.kvCacheGo = Mathf.Round(kv * 10f) / 10f;
            bilan.surchargeGo = Mathf.Round(surcharge * 10f) / 10f;
            bilan.contexteTokens = contexteTokens;

            if (!bilan.seCharge)
            {
                bilan.etiquetteVitesse = Tr.T("Mémoire insuffisante");
                return bilan;
            }

            // Pour un modele MoE, seuls les parametres actifs sont calcules par jeton -> nettement plus rapide !
            if (modele.estMoE && modele.milliardsActifs > 0f && modele.milliardsActifs < modele.milliardsParametres)
            {
                float ratioActif = modele.milliardsParametres / modele.milliardsActifs;
                float boostMoe = Mathf.Pow(ratioActif, 0.55f) * 0.85f;
                bilan.jetonsParSeconde *= boostMoe;
                bilan.prefillTokParSec = bilan.jetonsParSeconde * (bilan.toutEnVideo ? 7.5f : 3.0f);
                bilan.ttftSecondes = Mathf.Round((1000f / Mathf.Max(1f, bilan.prefillTokParSec) + 0.15f) * 100f) / 100f;
            }

            switch (modele.famille)
            {
                case FamilleModeleIA.LLM:
                    bilan.etiquetteVitesse = Tr.T("{0} jetons/s", Vitesse(bilan.jetonsParSeconde));
                    break;
                case FamilleModeleIA.Image:
                    float baseSecImg = modele.id == "flux1-dev" ? 185f : 72f;
                    bilan.tempsMediaSecondes = Mathf.Clamp(baseSecImg / Mathf.Max(2f, bilan.jetonsParSeconde), 0.8f, 360f);
                    bilan.etiquetteVitesse = Tr.T("{0} s / image", bilan.tempsMediaSecondes.ToString("0.0"));
                    break;
                case FamilleModeleIA.Audio:
                    bilan.tempsMediaSecondes = Mathf.Clamp(42f / Mathf.Max(3f, bilan.jetonsParSeconde), 0.3f, 60f);
                    bilan.etiquetteVitesse = Tr.T("{0} s / min audio", bilan.tempsMediaSecondes.ToString("0.0"));
                    break;
                case FamilleModeleIA.Video:
                    bilan.tempsMediaSecondes = Mathf.Clamp(2200f / Mathf.Max(2f, bilan.jetonsParSeconde), 18f, 1800f);
                    bilan.etiquetteVitesse = Tr.T("{0} s / clip 5 s", Mathf.RoundToInt(bilan.tempsMediaSecondes));
                    break;
            }
            return bilan;
        }

        // Calculateur de retour sur investissement : PC local vs abonnements / API Cloud mensuels.
        public static BilanRoiIA CalculerRoi(Configuration c, float coutCloudMensuel = 120f, int heuresParJour = 4)
        {
            var r = new BilanRoiIA
            {
                prixPc = c != null ? c.PrixPieces : 0,
                coutCloudMensuelEquivalent = Mathf.Max(10f, coutCloudMensuel)
            };
            var bilan = c != null ? PourTaille(c, 20f, UsageIA.Discuter, heuresParJour) : new BilanIA();
            r.coutElectriciteMensuel = bilan.coutMensuel;
            r.economieMensuelle = r.coutCloudMensuelEquivalent - r.coutElectriciteMensuel;
            if (r.economieMensuelle > 0.5f && r.prixPc > 0)
            {
                r.moisAmortissement = r.prixPc / r.economieMensuelle;
                r.economieSur3Ans = r.economieMensuelle * 36f - r.prixPc;
                if (r.moisAmortissement <= 24f)
                    r.verdict = Tr.T("Rentabilisé en {0} mois : l'IA locale bat largement le cloud sur la durée, avec confidentialité totale.", Mathf.CeilToInt(r.moisAmortissement));
                else if (r.moisAmortissement <= 48f)
                    r.verdict = Tr.T("Amorti en {0} mois : intéressant pour un usage intensif et des données privées.", Mathf.CeilToInt(r.moisAmortissement));
                else
                    r.verdict = Tr.T("Amortissement long ({0} mois) : rentable surtout si tu utilises aussi ce PC pour jouer ou créer.", Mathf.CeilToInt(r.moisAmortissement));
            }
            else
            {
                r.moisAmortissement = float.PositiveInfinity;
                r.economieSur3Ans = -r.prixPc;
                r.verdict = Tr.T("À ce budget cloud mensuel, l'électricité seule approche le prix du cloud : privilégie une carte plus sobre ou un usage ponctuel.");
            }
            return r;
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
            float ocGpu = c.Bios.FacteurPerfGpu();
            foreach (var g in new[] { gpu, gpu2 })
            {
                if (g == null) continue;
                memoires.Add(g.vramGo);
                vitesses.Add(Mesures.VitesseIA(g) * ocGpu);
            }
            float frein = (c.Bios.eco ? 0.8f : 1f) * (c.Bios.profilMemoire ? 1f : 0.85f) * c.Bios.FacteurPerfCpu();
            float vitesseProcesseur = (cpu != null ? cpu.indiceCalcul : 30) * 0.08f * frein;
            // En calcul d'IA, les cartes graphiques tournent a plein, le processeur beaucoup moins.
            int watts = 80 + Mathf.RoundToInt(ReglagesBios.WattsGpu(gpu, c.Bios) * 0.92f + ReglagesBios.WattsGpu(gpu2, c.Bios) * 0.92f + ReglagesBios.WattsProcesseur(cpu, c.Bios) * 0.45f);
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
