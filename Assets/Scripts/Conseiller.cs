using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    public enum Usage { Jeu1080, Jeu1440, Jeu4K, IA }

    // Une configuration proposee, avec la raison de chaque choix.
    public class Proposition
    {
        public readonly List<Piece> pieces = new List<Piece>();
        public readonly List<string> raisons = new List<string>();
        public Usage usage;
        public int budget, prix, score;
        public Mesures mesures;
    }

    // Conseiller de budget : pour un montant et un usage, cherche le montage le plus apte qui tient dans le budget.
    // Il essaie chaque couple processeur + carte graphique, complete avec les pieces les moins cheres qui conviennent,
    // et garde le meilleur. Le budget couvre tout, ecran compris pour le jeu (pour l'IA, l'ecran de l'atelier suffit).
    public static class Conseiller
    {
        // Paliers regles sur les prix constates fin 2026 : le PC le moins cher qui demarre coute environ 1 200 €.
        public static readonly int[] Budgets = { 1300, 1600, 2000, 2500, 3000, 3600, 4500, 6500, 11000 };

        public static string Nom(Usage u)
        {
            switch (u)
            {
                case Usage.Jeu1080: return Tr.T("Jouer en 1080p");
                case Usage.Jeu1440: return Tr.T("Jouer en 1440p");
                case Usage.Jeu4K: return Tr.T("Jouer en 4K");
            }
            return Tr.T("IA locale");
        }

        // Le conseiller ne propose que du neuf : une piece d'occasion n'a pas de garantie.
        static IEnumerable<Piece> Pour(Emplacement e) => Catalogue.Pour(e).Where(p => !p.occasion).OrderBy(p => p.prix);

        static Piece Ecran(Usage u)
        {
            switch (u)
            {
                case Usage.Jeu1080: return Pour(Emplacement.Ecran).First(p => p.definition == "1080p" && p.hertz >= 144);
                case Usage.Jeu1440: return Pour(Emplacement.Ecran).First(p => p.definition == "1440p" && p.hertz >= 144);
                case Usage.Jeu4K: return Pour(Emplacement.Ecran).First(p => p.definition == "4K" && p.hertz >= 120);
            }
            return null;
        }

        public static Proposition Proposer(int budget, Usage usage, out int minimum)
        {
            minimum = 0;
            var objectif = usage == Usage.IA ? Objectif.IA : Objectif.Gamer;
            var ecran = Ecran(usage);
            int memoire = usage == Usage.IA ? (budget >= 6500 ? 128 : budget >= 3000 ? 64 : 32) : budget < 1600 ? 16 : 32;
            int stockage = usage == Usage.IA ? (budget >= 4500 ? 4000 : budget >= 2500 ? 2000 : 1000) : budget >= 3000 ? 2000 : budget >= 1600 ? 1000 : 500;
            var ram = Pour(Emplacement.Memoire).First(p => p.typeMemoire == "DDR5" && p.capaciteGo >= memoire);
            var ssd = Pour(Emplacement.Stockage).First(p => p.capaciteGo >= stockage);

            Proposition meilleure = null;
            int moinsCher = int.MaxValue;
            foreach (var cpu in Pour(Emplacement.Processeur))
                foreach (var gpu in Pour(Emplacement.CarteGraphique))
                {
                    int socle = cpu.prix + gpu.prix + ram.prix + ssd.prix + (ecran?.prix ?? 0);
                    if (socle + 250 > budget && socle + 250 > moinsCher) continue;
                    var c = Assembler(cpu, gpu, ram, ssd, ecran, objectif);
                    if (c == null) continue;
                    var rapport = Diagnostic.Analyser(c);
                    if (!rapport.Pret) continue;
                    moinsCher = Mathf.Min(moinsCher, rapport.prixTotal);
                    if (rapport.prixTotal > budget) continue;
                    if (meilleure != null && (rapport.score < meilleure.score || (rapport.score == meilleure.score && rapport.prixTotal >= meilleure.prix))) continue;
                    meilleure = new Proposition { usage = usage, budget = budget, prix = rapport.prixTotal, score = rapport.score };
                    meilleure.pieces.AddRange(c.Pieces);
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

        // Complete un couple processeur + carte graphique avec les pieces les moins cheres qui conviennent.
        public static Configuration Assembler(Piece cpu, Piece gpu, Piece ram, Piece ssd, Piece ecran, Objectif objectif)
        {
            var carte = Pour(Emplacement.CarteMere).FirstOrDefault(p => p.socket == cpu.socket && p.typeMemoire == ram.typeMemoire);
            if (carte == null) return null;
            foreach (var boitier in Pour(Emplacement.Boitier))
            {
                if (!boitier.AccepteFormat(carte.format) || gpu.longueurMm > boitier.longueurGpuMaxMm) continue;
                var c = new Configuration();
                c.DefinirObjectif(objectif);
                c.Installer(boitier);
                // Alimentation provisoire : on choisira la bonne une fois la consommation connue.
                c.Installer(Catalogue.Pour(Emplacement.Alimentation).OrderByDescending(p => p.puissanceW).First());
                foreach (var p in new[] { carte, cpu, ram, ssd, gpu })
                    if (Diagnostic.RaisonRefus(c, p) != null || !c.Installer(p)) return null;
                var refroid = Pour(Emplacement.Refroidissement).FirstOrDefault(p => p.dissipationW >= cpu.watts * 1.1f && Diagnostic.RaisonRefus(c, p) == null);
                if (refroid == null) continue;
                c.Installer(refroid);
                if (ecran != null) c.Installer(ecran);
                c.FaireToutes();
                int conseille = Diagnostic.Analyser(c).puissanceConseillee;
                var alim = Pour(Emplacement.Alimentation).FirstOrDefault(p => p.puissanceW >= conseille);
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
                        pourquoi = jeu ? Tr.T("assez rapide pour nourrir la carte graphique, sans lui voler son budget.")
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
                        pourquoi = Tr.T("le moins cher qui accepte la carte mère, la carte graphique et le refroidisseur choisis.");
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
