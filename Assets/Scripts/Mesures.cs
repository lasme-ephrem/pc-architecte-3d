using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Une ligne du tableau des performances en jeu.
    public struct LigneJeu
    {
        public string jeu;
        public int imagesCalculees;   // ce que le PC produit
        public int imagesAffichees;   // ce que l'ecran peut montrer
        public string limite;         // la piece qui retient les autres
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

    // Estimations chiffrees d'une configuration : chaleur, bruit, electricite, vitesse.
    // Ce sont des modeles simples, regles a la main pour donner les bons ordres de grandeur
    // et surtout les bonnes tendances (plus d'air = moins chaud) ; pas des mesures.
    public class Mesures
    {
        public const float HeuresParJour = 4f;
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

        public static string MotBruit(float db) =>
            db < 28 ? Tr.T("presque inaudible") : db < 34 ? Tr.T("discret") : db < 40 ? Tr.T("audible") : Tr.T("bruyant");

        public static Mesures Calculer(Configuration c)
        {
            var m = new Mesures();
            var boitier = c.Obtenir(Emplacement.Boitier);
            var alim = c.Obtenir(Emplacement.Alimentation);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var refroid = c.Obtenir(Emplacement.Refroidissement);
            var ram = c.Obtenir(Emplacement.Memoire);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var ventilation = c.Obtenir(Emplacement.Ventilation);
            m.ecran = c.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;

            // ---- Air : le boitier, plus les ventilateurs ajoutes ; sans branchement, presque rien ne circule.
            m.aeration = Mathf.Clamp((boitier?.fluxAir ?? 0) + (ventilation?.fluxAir ?? 0) + (c.Faite(Finition.RangerCables) ? 4 : 0), 0, 100);
            var bios = c.Bios;
            int wattsCpu = ReglagesBios.WattsProcesseur(cpu, bios);
            float ecartCourbe = bios.courbe == 0 ? 5f : bios.courbe == 2 ? -4f : 0f;
            bool ventilateursBranches = c.Faite(Finition.CableVentilateurs);
            float airReel = ventilateursBranches ? m.aeration : m.aeration * 0.35f;

            // ---- Chaleur : la puissance degagee rechauffe l'air du boitier, d'autant plus qu'il se renouvelle mal.
            m.wattsComposants = 80 + wattsCpu + (gpu?.watts ?? 0) + (gpu2?.watts ?? 0);
            m.temperatureBoitier = 25f + m.wattsComposants / (airReel + 20f) * 1.8f;
            if (cpu != null)
            {
                float evacuation = refroid != null ? refroid.dissipationW : 25f;   // sans refroidisseur, le capot seul
                m.temperatureProcesseur = m.temperatureBoitier + wattsCpu / evacuation * 48f + ecartCourbe;
                if (refroid != null && !c.Faite(Finition.PateThermique)) m.temperatureProcesseur += 30f;
                // Au-dela de 100 degres le processeur ralentit de lui-meme pour ne pas depasser.
                m.temperatureProcesseur = Mathf.Min(m.temperatureProcesseur, 105f);
            }
            // Deux cartes serrees l'une contre l'autre : celle du haut aspire l'air chaud de celle du bas.
            if (gpu != null) m.temperatureCarteGraphique = Mathf.Min(m.temperatureBoitier + 26f + gpu.watts * 0.025f + ecartCourbe * 0.8f + (gpu2 != null ? 7f : 0f), 100f);

            // ---- Bruit : les sources s'additionnent en energie, pas en decibels.
            float energie = 0f;
            void Source(Piece p) { if (p != null && p.bruitDb > 0) energie += Mathf.Pow(10f, p.bruitDb / 10f); }
            Source(boitier); Source(alim); Source(refroid); Source(gpu); Source(gpu2); Source(ventilation);
            m.bruitDb = energie > 0 ? 10f * Mathf.Log10(energie) : 0f;
            if (energie > 0) m.bruitDb += bios.courbe == 0 ? -3f : bios.courbe == 2 ? 3f : 0f;
            // Des pieces chaudes font tourner tous les ventilateurs plus vite.
            if (m.temperatureProcesseur > 85f || m.temperatureCarteGraphique > 85f) m.bruitDb += 3f;

            // ---- Electricite : l'alimentation perd une part du courant en chaleur.
            m.rendement = alim == null ? 0.9f : alim.certification == "Bronze" ? 0.85f : alim.certification == "Gold" ? 0.9f : alim.certification == "Platinum" ? 0.92f : 0.94f;
            m.wattsPrise = Mathf.RoundToInt(m.wattsComposants / m.rendement);
            m.chargeAlimentation = alim != null ? m.wattsComposants / (float)alim.puissanceW : 0f;
            m.coutAnnuel = m.wattsPrise * HeuresParJour * 365f / 1000f * PrixKwh;

            // Memoire sans son profil : plus lente ; processeur bride : un peu moins vite.
            float memoire = bios.profilMemoire || ram == null ? 1f : 0.94f;
            float bride = bios.eco ? 0.97f : 1f;
            if (cpu != null && gpu != null) Jeux(m, cpu, gpu, memoire * bride);
            if (gpu != null) IA(m, cpu, gpu, ram, (bios.eco ? 0.8f : 1f) * (bios.profilMemoire ? 1f : 0.85f), gpu2);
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

        static void Jeux(Mesures m, Piece cpu, Piece gpu, float freinProcesseur)
        {
            float definition = FacteurDefinition(m.ecran.definition);
            // Peu de memoire video : les textures ne tiennent plus au-dela du 1080p.
            float penurie = gpu.vramGo <= 8 && definition < 1f ? 0.75f : 1f;
            void Jeu(string nom, float base1080, float plafondProcesseur, bool rayTracing)
            {
                float carte = base1080 * gpu.indiceJeu / 100f * definition * penurie;
                if (rayTracing && gpu.marque != "Nvidia") carte *= 0.8f;
                float processeur = cpu.indiceJeu * plafondProcesseur * freinProcesseur;
                int calculees = Mathf.RoundToInt(Mathf.Min(carte, processeur));
                int affichees = Mathf.Min(calculees, m.ecran.hertz);
                string limite = calculees > m.ecran.hertz ? Tr.T("l'écran ({0} Hz)", m.ecran.hertz)
                    : processeur < carte ? Tr.T("le processeur") : Tr.T("la carte graphique");
                m.jeux.Add(new LigneJeu { jeu = nom, imagesCalculees = calculees, imagesAffichees = affichees, limite = limite });
            }
            Jeu(Tr.T("Jeu compétitif (e-sport)"), 420f, 5f, false);
            Jeu(Tr.T("Aventure à grand spectacle"), 190f, 2.2f, false);
            Jeu(Tr.T("Ray tracing poussé"), 105f, 1.6f, true);
        }

        // Vitesse d'une carte graphique en IA (jetons par seconde sur un petit modele).
        public static float VitesseIA(Piece gpu) => gpu.indiceIA * 1.1f * (gpu.marque == "Nvidia" ? 1f : 0.75f);

        static void IA(Mesures m, Piece cpu, Piece gpu, Piece ram, float freinProcesseur, Piece gpu2 = null)
        {
            float memoireVive = ram != null ? ram.capaciteGo : 0f;
            float vitesseCarte = VitesseIA(gpu);
            int vram = gpu.vramGo;
            if (gpu2 != null)
            {
                // Les couches du modele se partagent entre les deux cartes : la memoire s'additionne,
                // mais chaque mot traverse les deux cartes l'une apres l'autre, au rythme de la plus lente.
                vram += gpu2.vramGo;
                vitesseCarte = Mathf.Min(vitesseCarte, VitesseIA(gpu2)) * 0.92f;
            }
            float vitesseProcesseur = (cpu != null ? cpu.indiceCalcul : 30) * 0.08f * freinProcesseur;
            void Modele(string nom, float go)
            {
                // La vitesse baisse avec la taille : plus de nombres a parcourir pour chaque mot.
                float echelle = Mathf.Pow(8f / go, 0.7f);
                bool toutEnVideo = go <= vram;
                bool seCharge = toutEnVideo || go - vram + 6f <= memoireVive;
                float vitesse = 0f;
                if (seCharge)
                {
                    float part = Mathf.Clamp01(vram / go);
                    // Chaque mot traverse les deux parties : c'est la plus lente qui compte le plus.
                    vitesse = 1f / (part / (vitesseCarte * echelle) + (1f - part) / (vitesseProcesseur * echelle));
                }
                m.ia.Add(new LigneIA { modele = nom, tailleGo = go, seCharge = seCharge, toutEnMemoireVideo = toutEnVideo, jetonsParSeconde = vitesse });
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
