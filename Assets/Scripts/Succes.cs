using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum CategorieSucces { Montage, Defis, Carriere, Ingenierie, Academie, Studio }

    // Petites recompenses qui saluent une decouverte ou une reussite (25 historiques + 21 V5 = 46 succes).
    public static class Succes
    {
        public struct Fiche
        {
            public string id;
            public string titre;
            public string description;
            public CategorieSucces categorie;
            public string icone;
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

        public static Fiche? Trouver(string id)
        {
            foreach (var f in Liste)
                if (f.id == id) return f;
            return null;
        }

        public static List<Fiche> PourCategorie(CategorieSucces cat)
        {
            var res = new List<Fiche>();
            foreach (var f in Liste)
                if (f.categorie == cat) res.Add(f);
            return res;
        }

        public static string NomCategorie(CategorieSucces cat)
        {
            switch (cat)
            {
                case CategorieSucces.Montage: return Tr.T("Montage");
                case CategorieSucces.Defis: return Tr.T("Défis");
                case CategorieSucces.Carriere: return Tr.T("Carrière");
                case CategorieSucces.Ingenierie: return Tr.T("Ingénierie & OC");
                case CategorieSucces.Academie: return Tr.T("Académie");
                default: return Tr.T("Studio & OS");
            }
        }

        static void Construire()
        {
            liste = new List<Fiche>();
            void S(string id, string titre, string description, CategorieSucces cat, string icone) =>
                liste.Add(new Fiche { id = id, titre = Tr.T(titre), description = Tr.T(description), categorie = cat, icone = icone });

            // ================= 25 SUCCES HISTORIQUES (V1-V4, 100 % CONSERVES) =================
            S("premier-demarrage", "Ça tourne !", "Un PC que tu as monté a démarré sur le banc d'essai.", CategorieSucces.Montage, "allumer");
            S("panne", "On apprend de ses erreurs", "Tu as vu une panne au démarrage, et ce qui la causait.", CategorieSucces.Montage, "attention");
            S("complet", "Douze emplacements remplis", "Un PC complet qui démarre avec au moins douze emplacements équipés.", CategorieSucces.Montage, "boitier");
            S("silencieux", "Chut", "Un PC qui démarre et reste sous 30 dB en charge.", CategorieSucces.Ingenierie, "son");
            S("monstre", "La bête", "Une aptitude de 95 ou plus.", CategorieSucces.Montage, "flamme");
            S("econome", "Malin", "Un PC qui démarre pour moins de 1 300 €.", CategorieSucces.Montage, "prix");
            S("curieux", "Tout vu", "Tous les scénarios du mode Comprendre suivis jusqu'au bout.", CategorieSucces.Academie, "livre");
            S("explorateur", "Sous le capot", "Les six pièces ouvertes pour voir leur intérieur.", CategorieSucces.Academie, "loupe");
            S("savant", "Sans faute", "Un quiz réussi sans aucune erreur.", CategorieSucces.Academie, "etoile");
            S("premier-defi", "Premier défi", "Un défi réussi.", CategorieSucces.Defis, "trophee");
            S("trois-etoiles", "Le sans-faute", "Un défi réussi avec trois étoiles.", CategorieSucces.Defis, "etoile");
            S("champion", "Tour complet", "Tous les défis réussis.", CategorieSucces.Defis, "couronne");
            S("detective", "Détective", "Une panne mystère trouvée du premier coup.", CategorieSucces.Defis, "loupe");
            S("bios", "Sous le capot du BIOS", "Des réglages du BIOS enregistrés.", CategorieSucces.Ingenierie, "bios");
            S("bricoleur", "Travail propre", "Les câbles rangés derrière le plateau d'un PC qui démarre.", CategorieSucces.Montage, "outil");
            S("photographe", "Photographe", "Une photo prise en mode photo.", CategorieSucces.Studio, "photo");
            S("oeil", "Œil de lynx", "Dix pièces reconnues sur dix.", CategorieSucces.Academie, "oeil");
            S("visionnaire", "Visionnaire", "Un PC qui a suivi les trois années de la mise à niveau.", CategorieSucces.Defis, "calendrier");
            S("liste", "Liste de courses", "Ta configuration copiée ou enregistrée avec ses références et ses prix.", CategorieSucces.Montage, "liste");
            S("systeme", "Premier démarrage", "Un système installé sur le PC que tu as monté.", CategorieSucces.Studio, "systeme");
            S("pilotes", "À jour", "Tous les pilotes installés depuis le bureau.", CategorieSucces.Studio, "telecharger");
            S("assistant", "Il répond", "Un assistant d'IA qui tourne sur ton propre PC t'a répondu.", CategorieSucces.Studio, "ia");
            S("multi", "Deux valent mieux qu'une", "Un PC à deux cartes graphiques qui démarre.", CategorieSucces.Montage, "carte-graphique");
            S("setup", "Chez soi", "Un setup complet : bureau, chaise, clavier et souris.", CategorieSucces.Studio, "setup");
            S("ergonome", "Dos droit", "Une ergonomie de 90 ou plus dans ton setup.", CategorieSucces.Studio, "chaise");

            // ================= 20 NOUVEAUX SUCCES VERSION 5.0 (TOTAL = 45) =================
            S("carriere-premier", "Premier client ravi", "Première commande client livrée avec succès en mode Carrière.", CategorieSucces.Carriere, "client");
            S("carriere-trois-etoiles", "Client conquis", "Une commande client réussie avec trois étoiles et un bonus d'excellence.", CategorieSucces.Carriere, "etoile");
            S("carriere-palier-expert", "Atelier réputé", "Débloque le palier Expert dans le mode Carrière.", CategorieSucces.Carriere, "carriere");
            S("carriere-legende", "Légende PC Architecte", "Atteins le rang suprême de Légende PC Architecte.", CategorieSucces.Carriere, "couronne");
            S("carriere-tous", "Carnet plein", "Toutes les seize commandes clients du mode Carrière réussies.", CategorieSucces.Carriere, "trophee");

            S("oc-premier", "Touche d'ingénieur", "Un premier profil d'overclocking validé jusqu'au bout du stress test.", CategorieSucces.Ingenierie, "overclock");
            S("oc-undervolt", "Maître de l'undervolt", "Réduis consommation et températures grâce à un undervolt stable.", CategorieSucces.Ingenierie, "eclair");
            S("oc-extreme", "Aux limites du silicium", "Réussis un stress test de 20 secondes avec un gain FPS d'au moins 8 %.", CategorieSucces.Ingenierie, "flamme");
            S("oc-bsod", "Écran bleu pédagogique", "Pousse le silicium trop loin jusqu'au crash de sécurité pendant un stress test.", CategorieSucces.Ingenierie, "attention");
            S("goulot-maitre", "Équilibre chirurgical", "Monte un PC de jeu qui démarre avec un équilibre CPU/GPU d'au moins 95 %.", CategorieSucces.Ingenierie, "cible");

            S("thermique-vision", "Vision infrarouge", "Active le mode Vision Thermique 3D pour observer la chaleur de chaque composant.", CategorieSucces.Studio, "thermique");
            S("rgb-artiste", "Architecte lumière", "Personnalise l'éclairage ou applique un preset dans le Studio Esthétique.", CategorieSucces.Studio, "lumiere");
            S("vitre-ouverte", "Cœur à nu", "Change l'aspect de la vitre latérale dans le Studio Esthétique.", CategorieSucces.Studio, "boitier");
            S("os-explorateur", "Maître du bureau", "Lance au moins cinq applications différentes sur le bureau virtuel du PC.", CategorieSucces.Studio, "ecran");

            S("galerie-preset", "Curateur 2026", "Charge une configuration d'exposition depuis la Galerie 2026.", CategorieSucces.Montage, "diamant");
            S("blanc-pur", "Glacier immaculé", "Monte un PC complet qui démarre dans un boîtier blanc.", CategorieSucces.Montage, "boitier");
            S("sff-compact", "Mini mais musclé", "Monte un PC compact (mini-tour) qui démarre avec une aptitude de 70 ou plus.", CategorieSucces.Montage, "fusee");

            S("academie-glossaire", "Encyclopédie vivante", "Explore l'Académie Matériel et son glossaire technique illustré.", CategorieSucces.Academie, "livre");
            S("examen-certifie", "Architecte certifié", "Réussis l'Examen d'Architecte avec au moins 10 bonnes réponses sur 15.", CategorieSucces.Academie, "valide");
            S("examen-maitre", "Mention Maître", "Décroche la certification Maître (14 ou 15 sur 15) à l'Examen d'Architecte.", CategorieSucces.Academie, "couronne");
            S("diplome-guide", "Premiers pas d'Architecte", "Le guide Masterclass terminé de bout en bout.", CategorieSucces.Academie, "diplome");
        }

        // Debloque un succes s'il ne l'etait pas, et l'annonce (barre d'atelier + notification toast globale).
        public static void Debloquer(string id, Atelier atelier)
        {
            if (!Sauvegardes.AjouterSucces(id)) return;
            var fiche = Liste.Find(f => f.id == id);
            if (atelier == null) return;
            atelier.Dire(Tr.T("Succès débloqué : {0}. {1}", fiche.titre, fiche.description), Niveau.Ok);
            atelier.NotifierToast(Tr.T("Succès débloqué · {0}", fiche.titre), fiche.description,
                Pictos.Existe(fiche.icone) ? fiche.icone : "trophee", Palette.OrAccent);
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

            // Succes V5 de montage et d'equilibre
            if (Carriere.RespecteTheme(config, "blanc")) Debloquer("blanc-pur", atelier);
            if (Carriere.RespecteTheme(config, "compact") && rapport.score >= 70) Debloquer("sff-compact", atelier);
            var cpu = config.Obtenir(Emplacement.Processeur);
            var gpu = config.Obtenir(Emplacement.CarteGraphique);
            if (config.Objectif == Objectif.Gamer && cpu != null && gpu != null && Mathf.Abs(cpu.indiceJeu - gpu.indiceJeu) <= 5)
                Debloquer("goulot-maitre", atelier);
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

        // Succes V5 lies au mode Carriere.
        public static void VerifierCarriere(int xpTotal, int commandesReussies, int etoilesCommande, Atelier atelier)
        {
            if (commandesReussies >= 1) Debloquer("carriere-premier", atelier);
            if (etoilesCommande >= 3) Debloquer("carriere-trois-etoiles", atelier);
            if (Carriere.PalierDebloque(PalierCarriere.Expert, xpTotal, commandesReussies)) Debloquer("carriere-palier-expert", atelier);
            if (Carriere.RangPourXp(xpTotal).niveau >= 6) Debloquer("carriere-legende", atelier);
            if (commandesReussies >= Carriere.Commandes.Count) Debloquer("carriere-tous", atelier);
        }

        // Succes V5 lies a l'Overclocking / Undervolting.
        public static void VerifierOverclock(ReglagesOC oc, ResultatOC res, bool stressReussi, bool crash, Atelier atelier)
        {
            if (crash) Debloquer("oc-bsod", atelier);
            if (!stressReussi || oc == null || res == null) return;
            if (!oc.EstStock) Debloquer("oc-premier", atelier);
            if (oc.EstUndervolt && res.deltaWatts <= -15) Debloquer("oc-undervolt", atelier);
            if (res.gainFpsPct >= 8f) Debloquer("oc-extreme", atelier);
        }

        // Succes V5 lies a l'Examen d'Architecte (Academie).
        public static void VerifierExamen(int bonnes, int total, Atelier atelier)
        {
            if (total <= 0) return;
            if (bonnes >= 10) Debloquer("examen-certifie", atelier);
            if (bonnes >= 14) Debloquer("examen-maitre", atelier);
        }
    }
}
