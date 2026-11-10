using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum Niveau { Erreur, Attention, Conseil, Ok }

    public struct Message
    {
        public Niveau niveau;
        public string texte;
    }

    public class Rapport
    {
        public readonly List<Message> messages = new List<Message>();
        public int score;          // 0 a 100, selon l'objectif
        public int consommation;   // watts en charge
        public int puissanceConseillee;
        public int prixTotal;
        public int erreurs;
        public bool complet;
    }

    // Verifie la compatibilite des pieces et note la configuration pour l'objectif choisi.
    public static class Diagnostic
    {
        const int ConsommationDeBase = 80; // carte mere, memoire, SSD, ventilateurs
        const float MargeAlimentation = 1.2f;

        public static Rapport Analyser(Configuration c)
        {
            var r = new Rapport();
            var boitier = c.Obtenir(Emplacement.Boitier);
            var alim = c.Obtenir(Emplacement.Alimentation);
            var carte = c.Obtenir(Emplacement.CarteMere);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var refroid = c.Obtenir(Emplacement.Refroidissement);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);

            foreach (Emplacement e in System.Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                if (p != null) r.prixTotal += p.prix;
            }
            r.complet = c.Nombre == System.Enum.GetValues(typeof(Emplacement)).Length;

            r.consommation = ConsommationDeBase + (cpu?.watts ?? 0) + (gpu?.watts ?? 0);
            r.puissanceConseillee = Mathf.CeilToInt(r.consommation * MargeAlimentation / 50f) * 50;

            // ---- Compatibilite physique et electrique ----
            if (carte != null && boitier != null && !boitier.formatsAcceptes.Contains(carte.format))
                Ajouter(r, Niveau.Erreur, $"La carte mère au format {carte.format} ne rentre pas dans ce boîtier ({boitier.formatsAcceptes.Replace(",", ", ")}).");

            if (cpu != null && carte != null && cpu.socket != carte.socket)
                Ajouter(r, Niveau.Erreur, $"Le processeur utilise le socket {cpu.socket}, la carte mère le socket {carte.socket} : il ne s'emboîte pas.");

            if (ram != null && carte != null && ram.typeMemoire != carte.typeMemoire)
                Ajouter(r, Niveau.Erreur, $"Barrettes {ram.typeMemoire} sur une carte mère {carte.typeMemoire} : le détrompeur n'est pas au même endroit.");

            if (gpu != null && boitier != null && gpu.longueurMm > boitier.longueurGpuMaxMm)
                Ajouter(r, Niveau.Erreur, $"Carte graphique trop longue : {gpu.longueurMm} mm pour {boitier.longueurGpuMaxMm} mm disponibles.");

            if (refroid != null && boitier != null && refroid.typeRefroidissement == TypeRefroidissement.Watercooling360 && !boitier.accepteRadiateur360)
                Ajouter(r, Niveau.Erreur, "Ce boîtier n'a pas la place pour un radiateur de 360 mm.");

            if (refroid != null && cpu != null)
            {
                if (refroid.dissipationW < cpu.watts * 0.8f)
                    Ajouter(r, Niveau.Erreur, $"Refroidissement insuffisant : {refroid.dissipationW} W évacués pour un processeur de {cpu.watts} W.");
                else if (refroid.dissipationW < cpu.watts)
                    Ajouter(r, Niveau.Attention, $"Refroidissement juste : le processeur ({cpu.watts} W) chauffera et ralentira en pleine charge.");
            }

            if (alim != null && (cpu != null || gpu != null))
            {
                if (alim.puissanceW < r.consommation)
                    Ajouter(r, Niveau.Erreur, $"Alimentation trop faible : {alim.puissanceW} W pour {r.consommation} W consommés. Le PC s'éteindra en charge.");
                else if (alim.puissanceW < r.puissanceConseillee)
                    Ajouter(r, Niveau.Attention, $"Alimentation sans marge : {r.puissanceConseillee} W conseillés pour {r.consommation} W consommés.");
            }

            // ---- Adequation a l'objectif ----
            if (c.Objectif == Objectif.Gamer) NoterJeu(r, cpu, gpu, ram, ssd);
            else NoterIA(r, cpu, gpu, ram, ssd);

            foreach (var m in r.messages) if (m.niveau == Niveau.Erreur) r.erreurs++;

            if (!r.complet)
                Ajouter(r, Niveau.Conseil, $"Montage en cours : {c.Nombre} pièces sur 8.");
            else if (r.erreurs == 0)
                Ajouter(r, Niveau.Ok, "Toutes les pièces sont compatibles : ce PC démarre.");

            if (r.erreurs > 0) r.score = Mathf.Min(r.score, 20);
            return r;
        }

        static void NoterJeu(Rapport r, Piece cpu, Piece gpu, Piece ram, Piece ssd)
        {
            float noteRam = ram == null ? 0 : Mathf.Clamp01(ram.capaciteGo / 32f) * 100f;
            r.score = Mathf.RoundToInt(0.6f * (gpu?.indiceJeu ?? 0) + 0.3f * (cpu?.indiceJeu ?? 0) + 0.1f * noteRam);

            if (gpu != null && cpu != null && cpu.indiceJeu < gpu.indiceJeu - 15)
                Ajouter(r, Niveau.Attention, "Goulot d'étranglement : le processeur ne suit pas la carte graphique, qui attendra ses instructions.");
            if (gpu != null && gpu.indiceJeu < 50)
                Ajouter(r, Niveau.Conseil, "Carte graphique d'entrée de gamme : confortable en 1080p, limitée au-delà.");
            if (ram != null && ram.capaciteGo > 64)
                Ajouter(r, Niveau.Conseil, "Plus de 64 Go de mémoire n'apporte rien en jeu : ce budget serait mieux placé dans la carte graphique.");
            if (ssd != null && ssd.capaciteGo < 2000)
                Ajouter(r, Niveau.Conseil, "1 To se remplit vite : les gros jeux dépassent 100 Go chacun.");
        }

        static void NoterIA(Rapport r, Piece cpu, Piece gpu, Piece ram, Piece ssd)
        {
            float noteVram = gpu == null ? 0 : Mathf.Clamp01(Mathf.InverseLerp(4f, 32f, gpu.vramGo)) * 100f;
            float noteRam = ram == null ? 0 : Mathf.Clamp01(Mathf.InverseLerp(8f, 128f, ram.capaciteGo)) * 60f + (ram.capaciteGo >= 64 ? 40f : 0f);
            float noteSsd = ssd == null ? 0 : Mathf.Clamp01(ssd.capaciteGo / 4000f) * 100f;
            r.score = Mathf.RoundToInt(0.55f * noteVram + 0.2f * noteRam + 0.15f * (cpu?.indiceCalcul ?? 0) + 0.1f * noteSsd);

            if (gpu != null && gpu.vramGo < 24)
                Ajouter(r, Niveau.Attention, $"{gpu.vramGo} Go de mémoire vidéo : les grands modèles de langage n'y tiendront pas en entier et tourneront lentement.");
            if (gpu != null && gpu.marque != "Nvidia")
                Ajouter(r, Niveau.Conseil, "La plupart des outils d'IA sont d'abord optimisés pour les cartes Nvidia (CUDA) : plus de réglages à prévoir avec une autre marque.");
            if (gpu != null && ram != null && ram.capaciteGo < gpu.vramGo * 2)
                Ajouter(r, Niveau.Attention, $"Mémoire vive trop juste : vise au moins le double de la mémoire vidéo ({gpu.vramGo * 2} Go) pour préparer les modèles.");
            if (ssd != null && ssd.capaciteGo < 2000)
                Ajouter(r, Niveau.Conseil, "Stockage serré : chaque modèle pèse de 5 à 80 Go, prévois 2 To ou plus.");
        }

        static void Ajouter(Rapport r, Niveau n, string texte) => r.messages.Add(new Message { niveau = n, texte = texte });
    }
}
