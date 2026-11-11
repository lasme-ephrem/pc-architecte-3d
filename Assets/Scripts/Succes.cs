using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Petites recompenses qui saluent une decouverte ou une reussite.
    public static class Succes
    {
        public struct Fiche
        {
            public string id;
            public string titre;
            public string description;
        }

        static List<Fiche> liste;

        public static List<Fiche> Liste
        {
            get
            {
                if (liste == null) Construire();
                return liste;
            }
        }

        public static void Oublier() => liste = null;

        static void Construire()
        {
            liste = new List<Fiche>();
            void S(string id, string titre, string description) => liste.Add(new Fiche { id = id, titre = Tr.T(titre), description = Tr.T(description) });
            S("premier-demarrage", "Ça tourne !", "Un PC que tu as monté a démarré sur le banc d'essai.");
            S("panne", "On apprend de ses erreurs", "Tu as vu une panne au démarrage, et ce qui la causait.");
            S("complet", "Douze sur douze", "Un PC qui démarre avec ses douze emplacements remplis.");
            S("silencieux", "Chut", "Un PC qui démarre et reste sous 30 dB en charge.");
            S("monstre", "La bête", "Une aptitude de 95 ou plus.");
            S("econome", "Malin", "Un PC qui démarre pour moins de 1 300 €.");
            S("curieux", "Tout vu", "Tous les scénarios du mode Comprendre suivis jusqu'au bout.");
            S("explorateur", "Sous le capot", "Les six pièces ouvertes pour voir leur intérieur.");
            S("savant", "Sans faute", "Un quiz réussi sans aucune erreur.");
            S("premier-defi", "Premier défi", "Un défi réussi.");
            S("trois-etoiles", "Le sans-faute", "Un défi réussi avec trois étoiles.");
            S("champion", "Tour complet", "Tous les défis réussis.");
            S("detective", "Détective", "Une panne mystère trouvée du premier coup.");
            S("bios", "Sous le capot du BIOS", "Des réglages du BIOS enregistrés.");
            S("bricoleur", "Travail propre", "Les câbles rangés derrière le plateau d'un PC qui démarre.");
            S("photographe", "Photographe", "Une photo prise en mode photo.");
            S("oeil", "Œil de lynx", "Dix pièces reconnues sur dix.");
            S("visionnaire", "Visionnaire", "Un PC qui a suivi les trois années de la mise à niveau.");
            S("liste", "Liste de courses", "Ta configuration copiée ou enregistrée avec ses références et ses prix.");
            S("systeme", "Premier démarrage", "Un système installé sur le PC que tu as monté.");
            S("pilotes", "À jour", "Tous les pilotes installés depuis le bureau.");
            S("assistant", "Il répond", "Un assistant d'IA qui tourne sur ton propre PC t'a répondu.");
            S("multi", "Deux valent mieux qu'une", "Un PC à deux cartes graphiques qui démarre.");
            S("setup", "Chez soi", "Un setup complet : bureau, chaise, clavier et souris.");
            S("ergonome", "Dos droit", "Une ergonomie de 90 ou plus dans ton setup.");
        }

        // Debloque un succes s'il ne l'etait pas, et l'annonce.
        public static void Debloquer(string id, Atelier atelier)
        {
            if (!Sauvegardes.AjouterSucces(id)) return;
            var fiche = Liste.Find(f => f.id == id);
            if (atelier == null) return;
            atelier.Dire(Tr.T("Succès débloqué : {0}. {1}", fiche.titre, fiche.description), Niveau.Ok);
            var sons = atelier.GetComponent<Sons>();
            if (sons) sons.Jouer(Sons.Type.Etoile);
        }

        // Succes qui dependent du montage : a verifier quand il change.
        public static void VerifierMontage(Atelier atelier)
        {
            var config = atelier.Config;
            var rapport = Diagnostic.Analyser(config);
            if (!rapport.Pret) return;
            if (rapport.score >= 95) Debloquer("monstre", atelier);
            if (rapport.prixTotal < 1300) Debloquer("econome", atelier);
            if (config.Nombre >= 12) Debloquer("complet", atelier);
            if (config.Obtenir(Emplacement.CarteGraphique2) != null) Debloquer("multi", atelier);
            if (Mesures.Calculer(config).bruitDb < 30f) Debloquer("silencieux", atelier);
            if (config.Faite(Finition.RangerCables)) Debloquer("bricoleur", atelier);
        }

        public static void VerifierDefis(Atelier atelier)
        {
            int reussis = 0;
            bool troisEtoiles = false;
            foreach (var d in Defis.Liste)
            {
                int e = Sauvegardes.Etoiles(d.id);
                if (e > 0) reussis++;
                if (e >= 3) troisEtoiles = true;
            }
            if (reussis > 0) Debloquer("premier-defi", atelier);
            if (troisEtoiles) Debloquer("trois-etoiles", atelier);
            if (reussis >= Defis.Liste.Count) Debloquer("champion", atelier);
        }
    }
}
