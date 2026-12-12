using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    public enum Usage
    {
        Jeu1080,
        Jeu1440,
        Jeu4K,
        IA,
        StreamingEsport,
        Creation3D,
        StationSilencieuse,
        CompactSFF
    }

    public enum NiveauGamme { Econome, Equilibre, PerformanceMax }

    // Une configuration proposee, avec la raison de chaque choix.
    public class Proposition
    {
        public readonly List<Piece> pieces = new List<Piece>();
        public readonly List<string> raisons = new List<string>();
        public Usage usage;
        public NiveauGamme gamme = NiveauGamme.Equilibre;
        public int budget, prix, score;
        public Mesures mesures;
    }

    // Trois paliers generes d'un coup pour un budget donne (-15 %, Equilibre, +15 % Performance Max).
    public class TrioPropositions
    {
        public Proposition econome;
        public Proposition equilibre;
        public Proposition performanceMax;
        public int minimum;
    }

    // Conseiller de budget V5 : 8 profils d'usage, generation en 3 gammes et optimisation en 1 clic.
    public static class Conseiller
    {
        // Paliers regles sur les prix constates fin 2026 : le PC le moins cher qui demarre coute environ 1 200 EUR.
        public static readonly int[] Budgets = { 1300, 1600, 2000, 2500, 3000, 3600, 4500, 6500, 11000 };

        public static string Nom(Usage u)
        {
            switch (u)
            {
                case Usage.Jeu1080: return Tr.T("Jouer en 1080p");
                case Usage.Jeu1440: return Tr.T("Jouer en 1440p");
                case Usage.Jeu4K: return Tr.T("Jouer en 4K");
                case Usage.IA: return Tr.T("IA locale");
                case Usage.StreamingEsport: return Tr.T("Streaming / E-sport");
                case Usage.Creation3D: return Tr.T("Création 3D / Vidéo");
                case Usage.StationSilencieuse: return Tr.T("Station silencieuse");
                case Usage.CompactSFF: return Tr.T("Compact SFF");
            }
            return Tr.T("IA locale");
        }

        public static string NomGamme(NiveauGamme g)
        {
            switch (g)
            {
                case NiveauGamme.Econome: return Tr.T("Économe (-15 %)");
                case NiveauGamme.PerformanceMax: return Tr.T("Performance Max");
            }
            return Tr.T("Équilibré");
        }

        // Le conseiller ne propose que du neuf : une piece d'occasion n'a pas de garantie.
        static IEnumerable<Piece> Pour(Emplacement e) => Catalogue.Pour(e).Where(p => !p.occasion).OrderBy(p => p.prix);

        static Piece Ecran(Usage u)
        {
            switch (u)
            {
                case Usage.Jeu1080: return Pour(Emplacement.Ecran).First(p => p.definition == "1080p" && p.hertz >= 144);
                case Usage.Jeu1440:
                case Usage.CompactSFF:
                case Usage.StationSilencieuse:
                    return Pour(Emplacement.Ecran).First(p => p.definition == "1440p" && p.hertz >= 144);
                case Usage.Jeu4K:
                case Usage.Creation3D:
                    return Pour(Emplacement.Ecran).First(p => p.definition == "4K" && p.hertz >= 120);
                case Usage.StreamingEsport:
                    return Pour(Emplacement.Ecran).First(p => p.definition == "1080p" && p.hertz >= 180);
            }
            return null;
        }

        public static TrioPropositions ProposerTrio(int budget, Usage usage)
        {
            int bEco = Mathf.Max(1000, Mathf.RoundToInt(budget * 0.85f / 50f) * 50);
            int bMax = Mathf.RoundToInt(budget * 1.15f / 50f) * 50;
            var eq = Proposer(budget, usage, out int min);
            var eco = Proposer(bEco, usage, out _);
            var max = Proposer(bMax, usage, out _);
            if (eco != null) eco.gamme = NiveauGamme.Econome;
            if (eq != null) eq.gamme = NiveauGamme.Equilibre;
            if (max != null) max.gamme = NiveauGamme.PerformanceMax;
            return new TrioPropositions { econome = eco, equilibre = eq, performanceMax = max, minimum = min };
        }

        public static Proposition Proposer(int budget, Usage usage, out int minimum)
        {
            minimum = 0;
            var objectif = usage == Usage.IA ? Objectif.IA : Objectif.Gamer;
            var ecran = Ecran(usage);

            int memoireMin = usage == Usage.IA ? (budget >= 6500 ? 128 : budget >= 3000 ? 64 : 32) : budget < 1600 ? 16 : 32;
            int stockageMin = usage == Usage.IA ? (budget >= 4500 ? 4000 : budget >= 2500 ? 2000 : 1000) : budget >= 3000 ? 2000 : budget >= 1600 ? 1000 : 500;
            var ram = Pour(Emplacement.Memoire).First(p => p.typeMemoire == "DDR5" && p.capaciteGo >= memoireMin);
            var ssd = Pour(Emplacement.Stockage).First(p => p.capaciteGo >= stockageMin);

            // Pour Creation3D a gros budget, on garde un ram/ssd superieur seulement s'il ne penalise pas la note.
            bool compact = usage == Usage.CompactSFF;
            bool silencieux = usage == Usage.StationSilencieuse;

            Proposition meilleure = null;
            float meilleurBonus = float.MinValue;
            int moinsCher = int.MaxValue;

            foreach (var cpu in Pour(Emplacement.Processeur))
                foreach (var gpu in Pour(Emplacement.CarteGraphique))
                {
                    int socle = cpu.prix + gpu.prix + ram.prix + ssd.prix + (ecran?.prix ?? 0);
                    if (socle + 220 > budget && socle + 220 > moinsCher) continue;
                    var c = AssemblerPourUsage(cpu, gpu, ram, ssd, ecran, objectif, compact, silencieux);
                    if (c == null) continue;
                    var rapport = Diagnostic.Analyser(c);
                    if (!rapport.Pret) continue;
                    moinsCher = Mathf.Min(moinsCher, rapport.prixTotal);
                    if (rapport.prixTotal > budget) continue;

                    float bonus = BonusUsage(usage, cpu, gpu, c);
                    if (meilleure != null)
                    {
                        if (rapport.score < meilleure.score) continue;
                        if (rapport.score == meilleure.score)
                        {
                            if (bonus < meilleurBonus - 0.01f) continue;
                            if (Mathf.Abs(bonus - meilleurBonus) <= 0.01f && rapport.prixTotal >= meilleure.prix) continue;
                        }
                    }
                    meilleure = new Proposition { usage = usage, budget = budget, prix = rapport.prixTotal, score = rapport.score };
                    meilleure.pieces.AddRange(c.Pieces);
                    meilleurBonus = bonus;
                }

            if (meilleure == null)
            {
                minimum = moinsCher == int.MaxValue ? 0 : moinsCher;
                return null;
            }
            var essai = new Configuration();
            essai.Remplacer(meilleure.pieces, objectif, Finitions.Toutes);
            meilleure.mesures = Mesures.Calculer(essai);
            Expliquer(meilleure, essai);
            return meilleure;
        }

        // Critere de departage a note egale selon l'usage demande (garantit la monotonie stricte du score).
        static float BonusUsage(Usage usage, Piece cpu, Piece gpu, Configuration c)
        {
            switch (usage)
            {
                case Usage.StreamingEsport:
                    return cpu.indiceJeu * 2f + (gpu.marque == "Nvidia" ? 15f : 0f);
                case Usage.Creation3D:
                    return cpu.indiceCalcul * 2.2f + gpu.vramGo * 1.5f + (gpu.marque == "Nvidia" ? 12f : 0f);
                case Usage.StationSilencieuse:
                    return -Mesures.Calculer(c).bruitDb * 4f - cpu.watts * 0.05f;
                case Usage.CompactSFF:
                    return -gpu.longueurMm * 0.05f - cpu.watts * 0.05f;
            }
            return 0f;
        }

        // Optimisation en 1 clic du montage actuel dans une enveloppe supplementaire donnee.
        public static Proposition Optimiser(Configuration actuelle, int budgetSupplementaire = 300)
        {
            if (actuelle == null) return null;
            var copie = actuelle.Cloner();
            int prixDepart = copie.PrixPieces;
            int budgetCible = prixDepart + Mathf.Max(0, budgetSupplementaire);
            var changements = new List<string>();

            for (int passe = 0; passe < 3; passe++)
            {
                int reste = budgetCible - copie.PrixPieces;
                if (reste <= 20) break;
                var opts = Diagnostic.OptimisationsRapides(copie, 5);
                var choisie = opts.FirstOrDefault(o => o.deltaPrix <= reste);
                if (choisie == null) break;
                copie.Installer(choisie.proposee);
                copie.FaireToutes();
                changements.Add(Tr.T("{0} : {1} → {2} (+{3} pts, +{4})",
                    Catalogue.Nom(choisie.emplacement), Tr.T(choisie.actuelle.nom), Tr.T(choisie.proposee.nom),
                    choisie.deltaScore, Tr.Prix(choisie.deltaPrix)));
            }

            var rap = Diagnostic.Analyser(copie);
            var prop = new Proposition
            {
                usage = copie.Objectif == Objectif.IA ? Usage.IA : Usage.Jeu1440,
                gamme = NiveauGamme.Equilibre,
                budget = budgetCible,
                prix = rap.prixTotal,
                score = rap.score,
                mesures = Mesures.Calculer(copie)
            };
            prop.pieces.AddRange(copie.Pieces);
            if (changements.Count == 0)
                prop.raisons.Add(Tr.T("Ton montage est déjà très bien équilibré dans cette enveloppe de {0}.", Tr.Prix(budgetSupplementaire)));
            else
                prop.raisons.AddRange(changements);
            return prop;
        }

        // Complete un couple processeur + carte graphique avec les pieces les moins cheres qui conviennent.
        public static Configuration Assembler(Piece cpu, Piece gpu, Piece ram, Piece ssd, Piece ecran, Objectif objectif) =>
            AssemblerPourUsage(cpu, gpu, ram, ssd, ecran, objectif, false, false);

        static Configuration AssemblerPourUsage(Piece cpu, Piece gpu, Piece ram, Piece ssd, Piece ecran, Objectif objectif, bool compact, bool silencieux)
        {
            var cartes = Pour(Emplacement.CarteMere).Where(p => p.socket == cpu.socket && p.typeMemoire == ram.typeMemoire);
            var carte = compact ? cartes.FirstOrDefault(p => p.format == "mATX") : cartes.FirstOrDefault();
            if (carte == null) return null;

            var boitiers = Pour(Emplacement.Boitier);
            if (compact) boitiers = boitiers.Where(b => b.EstCompact);
            else if (silencieux) boitiers = boitiers.Where(b => b.EstSilencieux);

            foreach (var boitier in boitiers)
            {
                if (!boitier.AccepteFormat(carte.format) || gpu.longueurMm > boitier.longueurGpuMaxMm) continue;
                var c = new Configuration();
                c.DefinirObjectif(objectif);
                c.Installer(boitier);
                // Alimentation provisoire : on choisira la bonne une fois la consommation connue.
                c.Installer(Catalogue.Pour(Emplacement.Alimentation).OrderByDescending(p => p.puissanceW).First());
                foreach (var p in new[] { carte, cpu, ram, ssd, gpu })
                    if (Diagnostic.RaisonRefus(c, p) != null || !c.Installer(p)) return null;

                var refroidisseurs = Pour(Emplacement.Refroidissement)
                    .Where(p => p.dissipationW >= cpu.watts * 1.1f && Diagnostic.RaisonRefus(c, p) == null);
                var refroid = silencieux
                    ? (refroidisseurs.FirstOrDefault(p => p.bruitDb <= 28) ?? refroidisseurs.FirstOrDefault())
                    : refroidisseurs.FirstOrDefault();
                if (refroid == null) continue;

                c.Installer(refroid);
                if (ecran != null) c.Installer(ecran);
                c.FaireToutes();
                int conseille = Diagnostic.Analyser(c).puissanceConseillee;
                var alims = Pour(Emplacement.Alimentation).Where(p => p.puissanceW >= conseille);
                var alim = silencieux ? (alims.FirstOrDefault(p => p.bruitDb <= 24) ?? alims.FirstOrDefault()) : alims.FirstOrDefault();
                if (alim == null) return null;
                c.Installer(alim);
                c.FaireToutes();
                return c;
            }
            return null;
        }

        static void Expliquer(Proposition p, Configuration c)
        {
            bool jeu = p.usage != Usage.IA;
            var rapport = Diagnostic.Analyser(c);
            foreach (var piece in p.pieces)
            {
                string pourquoi;
                switch (piece.emplacement)
                {
                    case Emplacement.CarteGraphique:
                        pourquoi = jeu ? Tr.T("la pièce qui compte le plus en jeu : la plus forte que permet le budget.")
                                       : Tr.T("{0} Go de mémoire vidéo : c'est elle qui fixe la taille des modèles qui tournent vite.", piece.vramGo);
                        break;
                    case Emplacement.Processeur:
                        pourquoi = p.usage == Usage.Creation3D ? Tr.T("{0} cœurs pour accélérer rendu 3D, montage vidéo et compilation.", piece.coeurs)
                                 : jeu ? Tr.T("assez rapide pour nourrir la carte graphique, sans lui voler son budget.")
                                       : Tr.T("{0} cœurs pour préparer les données et aider quand un modèle déborde de la mémoire vidéo.", piece.coeurs);
                        break;
                    case Emplacement.CarteMere:
                        pourquoi = Tr.T("la moins chère au socket {0} : une carte plus chère n'ajoute pas d'images par seconde.", piece.socket);
                        break;
                    case Emplacement.Memoire:
                        pourquoi = jeu ? Tr.T("{0} Go suffisent pour jouer en 2026.", piece.capaciteGo)
                                       : Tr.T("{0} Go pour accueillir la partie d'un modèle qui ne tient pas en mémoire vidéo.", piece.capaciteGo);
                        break;
                    case Emplacement.Stockage:
                        pourquoi = Tr.T("{0} de place pour le système, les logiciels et {1}.", piece.capaciteGo >= 1000 ? (piece.capaciteGo / 1000) + " To" : piece.capaciteGo + " Go", jeu ? Tr.T("les jeux") : Tr.T("les modèles"));
                        break;
                    case Emplacement.Alimentation:
                        pourquoi = Tr.T("{0} W pour {1} W consommés en charge : la marge conseillée, sans payer de puissance inutile.", piece.puissanceW, rapport.consommation);
                        break;
                    case Emplacement.Refroidissement:
                        var cpu = c.Obtenir(Emplacement.Processeur);
                        pourquoi = Tr.T("évacue {0} W pour un processeur qui en dégage {1}.", piece.dissipationW, cpu != null ? cpu.watts : 0);
                        break;
                    case Emplacement.Boitier:
                        pourquoi = p.usage == Usage.CompactSFF ? Tr.T("format compact SFF qui accueille toutes les pièces choisies.")
                                 : p.usage == Usage.StationSilencieuse ? Tr.T("châssis isolé choisi pour limiter le bruit en charge.")
                                 : Tr.T("le moins cher qui accepte la carte mère, la carte graphique et le refroidisseur choisis.");
                        break;
                    case Emplacement.Ecran:
                        pourquoi = Tr.T("{0} à {1} Hz : ce que l'usage demande.", piece.definition, piece.hertz);
                        break;
                    default:
                        pourquoi = piece.resume;
                        break;
                }
                p.raisons.Add(Catalogue.Nom(piece.emplacement) + " : " + Tr.T(piece.nom) + " — " + pourquoi);
            }
        }
    }
}
