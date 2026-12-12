using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Une condition d'un defi. « etoile » dit a partir de combien d'etoiles elle compte (1, 2 ou 3).
    public struct Critere
    {
        public int etoile;
        public string texte;
        public bool rempli;
    }

    public class Defi
    {
        public string id;
        public string titre;
        public string consigne;
        public Objectif objectif;
        public int budget;                 // 0 = libre
        public string[] depart;            // pieces deja montees au debut (null = etabli vide)
        public Finition[] oublis;          // gestes volontairement non faits dans le montage de depart
        public Func<Bilan, List<Critere>> criteres;
    }

    // Tout ce qu'un defi peut regarder pour juger le montage.
    public class Bilan
    {
        public Configuration config;
        public Rapport rapport;
        public Mesures mesures;
        public bool testReussi;            // le PC a passe le test du banc d'essai pendant ce defi
        public int prixDepart;             // prix du montage fourni au debut

        public Piece Piece(Emplacement e) => config.Obtenir(e);
        public bool Monte(string id) { foreach (var p in config.Pieces) if (p.id == id) return true; return false; }
        public int ImagesAventure => mesures.jeux.Count > 1 ? mesures.jeux[1].imagesAffichees : 0;
        public LigneIA Modele(int index) => index < mesures.ia.Count ? mesures.ia[index] : default;
    }

    // Les défis du jeu.
    public static class Defis
    {
        static List<Defi> liste;

        public static List<Defi> Liste
        {
            get
            {
                if (liste == null) Construire();
                return liste;
            }
        }

        // A appeler quand la langue change : titres et consignes sont traduits a la construction.
        public static void Oublier() => liste = null;

        public static Defi Trouver(string id) => Liste.Find(d => d.id == id);

        // Etoiles obtenues : le plus haut niveau dont toutes les conditions (et celles d'avant) sont remplies.
        public static int Etoiles(List<Critere> criteres)
        {
            int etoiles = 0;
            for (int niveau = 1; niveau <= 3; niveau++)
            {
                foreach (var c in criteres)
                    if (c.etoile == niveau && !c.rempli) return etoiles;
                etoiles = niveau;
            }
            return etoiles;
        }

        // Un defi s'ouvre quand le precedent a au moins une etoile ; les trois premiers sont toujours ouverts.
        public static bool Ouvert(int index) => index < 3 || Sauvegardes.Etoiles(Liste[index - 1].id) > 0;

        static Critere C(int etoile, string texte, bool rempli) => new Critere { etoile = etoile, texte = texte, rempli = rempli };

        static void Construire()
        {
            liste = new List<Defi>
            {
                new Defi { id = "premier-pc", titre = Tr.T("Mon premier PC"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Monte un PC complet qui démarre. Toutes les pièces sont permises : l'important est de ne rien oublier."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre"), b.rapport.Pret),
                        C(2, Tr.T("Il coûte 1 800 € au plus"), b.rapport.Pret && b.rapport.prixTotal <= 1800),
                        C(3, Tr.T("Il coûte 1 400 € au plus"), b.rapport.Pret && b.rapport.prixTotal <= 1400) } },

                // L'identifiant date de la version 1 (budget de 1 200 €) : il est garde pour ne pas perdre les etoiles deja gagnees.
                new Defi { id = "gamer-1200", titre = Tr.T("Gamer à 1 800 €"), objectif = Objectif.Gamer, budget = 1800,
                    consigne = Tr.T("Un ami veut jouer sans se ruiner. Avec les prix de 2026, tire le meilleur d'un budget de 1 800 €."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre et respecte le budget"), b.rapport.Pret && b.rapport.prixTotal <= 1800),
                        C(2, Tr.T("Aptitude au jeu de 60 ou plus"), b.rapport.Pret && b.rapport.prixTotal <= 1800 && b.rapport.score >= 60),
                        C(3, Tr.T("Aptitude au jeu de 66 ou plus"), b.rapport.Pret && b.rapport.prixTotal <= 1800 && b.rapport.score >= 66) } },

                new Defi { id = "panne", titre = Tr.T("La panne mystère"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Ce PC vient d'être monté et refuse de démarrer. Allume-le, observe le symptôme, et répare sans rien racheter."),
                    depart = new[] { "boitier-moyen", "alim-850", "cm-x870e", "cpu-9800x3d", "refroid-double", "ram-32", "ssd-2", "gpu-5080" },
                    oublis = new[] { Finition.CableProcesseur, Finition.ClipsMemoire },
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre"), b.rapport.Pret),
                        C(2, Tr.T("Aucune pièce n'a été changée"), b.rapport.Pret && MemesPieces(b.config, Trouver("panne"))),
                        C(3, Tr.T("Il a passé le test du banc d'essai"), b.testReussi) } },

                new Defi { id = "silence", titre = Tr.T("Silence !"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Un PC pour jouer dans une chambre : on ne doit presque pas l'entendre, même en pleine partie."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre et reste à 38 dB au plus"), b.rapport.Pret && b.mesures.bruitDb <= 38f),
                        C(2, Tr.T("Il reste à 36 dB au plus"), b.rapport.Pret && b.mesures.bruitDb <= 36f),
                        C(3, Tr.T("36 dB au plus avec une aptitude au jeu de 70 ou plus"), b.rapport.Pret && b.mesures.bruitDb <= 36f && b.rapport.score >= 70) } },

                new Defi { id = "mise-a-niveau", titre = Tr.T("La mise à niveau"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Ce PC d'entrée de gamme a deux ans. Avec 600 € de plus, pas un de plus, rends-lui sa jeunesse. Revendre une pièce ne rapporte rien."),
                    depart = new[] { "boitier-moyen", "alim-550", "cm-b650", "cpu-7600", "refroid-tour", "ram-16", "ssd-500", "gpu-5060" },
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre, le surcoût ne dépasse pas 600 €, aptitude au jeu de 60 ou plus"), b.rapport.Pret && b.rapport.prixTotal <= b.prixDepart + 600 && b.rapport.score >= 60),
                        C(2, Tr.T("Aptitude au jeu de 66 ou plus"), b.rapport.Pret && b.rapport.prixTotal <= b.prixDepart + 600 && b.rapport.score >= 66),
                        C(3, Tr.T("Aptitude au jeu de 70 ou plus"), b.rapport.Pret && b.rapport.prixTotal <= b.prixDepart + 600 && b.rapport.score >= 70) } },

                new Defi { id = "ia-serree", titre = Tr.T("L'IA à prix serré"), objectif = Objectif.IA, budget = 2500,
                    consigne = Tr.T("Une étudiante veut faire tourner un modèle de langage chez elle. Elle a 2 500 € : chaque Go de mémoire vidéo compte."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre, respecte le budget et charge le modèle moyen (20 Go)"), b.rapport.Pret && b.rapport.prixTotal <= 2500 && b.Modele(1).seCharge),
                        C(2, Tr.T("Le modèle moyen tient en entier dans la mémoire vidéo"), b.rapport.Pret && b.rapport.prixTotal <= 2500 && b.Modele(1).toutEnMemoireVideo),
                        C(3, Tr.T("Aptitude à l'IA de 60 ou plus"), b.rapport.Pret && b.rapport.prixTotal <= 2500 && b.rapport.score >= 60) } },

                new Defi { id = "4k", titre = Tr.T("La 4K fluide"), objectif = Objectif.Gamer,
                    consigne = Tr.T("L'écran 32 pouces 4K 144 Hz est déjà sur l'établi. Construis le PC capable de le nourrir."),
                    depart = new[] { "ecran-32-4k" },
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre sur l'écran 4K et affiche 40 images par seconde en aventure"), b.rapport.Pret && b.Monte("ecran-32-4k") && b.ImagesAventure >= 40),
                        C(2, Tr.T("Il atteint 45 images par seconde"), b.rapport.Pret && b.Monte("ecran-32-4k") && b.ImagesAventure >= 45),
                        C(3, Tr.T("50 images par seconde pour 3 600 € au plus, écran compris"), b.rapport.Pret && b.Monte("ecran-32-4k") && b.ImagesAventure >= 50 && b.rapport.prixTotal <= 3600) } },

                new Defi { id = "petit", titre = Tr.T("Petit mais costaud"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Tout doit tenir dans la mini-tour compacte : carte mère micro-ATX, peu d'air, tout chauffe plus vite. Jusqu'où peut-on aller ?"),
                    depart = new[] { "boitier-mini" },
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre dans la mini-tour compacte"), b.rapport.Pret && b.Monte("boitier-mini")),
                        C(2, Tr.T("Aptitude au jeu de 65 ou plus"), b.rapport.Pret && b.Monte("boitier-mini") && b.rapport.score >= 65),
                        C(3, Tr.T("Aptitude de 80 ou plus, processeur sous 85 °C"), b.rapport.Pret && b.Monte("boitier-mini") && b.rapport.score >= 80 && b.mesures.temperatureProcesseur < 85f) } },

                new Defi { id = "au-frais", titre = Tr.T("Au frais"), objectif = Objectif.IA,
                    consigne = Tr.T("Ce PC de calcul étouffe : son gros processeur a un petit ventirad dans un boîtier fermé. Sauve-le sans changer le processeur."),
                    depart = new[] { "boitier-silence", "alim-850", "cm-z890", "cpu-285k", "refroid-tour", "ram-64", "ssd-2", "gpu-5070ti" },
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre avec le même processeur"), b.rapport.Pret && b.Monte("cpu-285k")),
                        C(2, Tr.T("Le processeur reste sous 80 °C en charge"), b.rapport.Pret && b.Monte("cpu-285k") && b.mesures.temperatureProcesseur < 80f),
                        C(3, Tr.T("Sous 78 °C et à 38 dB au plus"), b.rapport.Pret && b.Monte("cpu-285k") && b.mesures.temperatureProcesseur < 78f && b.mesures.bruitDb <= 38f) } },

                new Defi { id = "station-ia", titre = Tr.T("La station de travail"), objectif = Objectif.IA,
                    consigne = Tr.T("Un laboratoire veut faire tourner de grands modèles sur place. Le budget est libre, pas la physique."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre et charge le grand modèle (40 Go)"), b.rapport.Pret && b.Modele(2).seCharge),
                        C(2, Tr.T("Aptitude à l'IA de 85 ou plus"), b.rapport.Pret && b.rapport.score >= 85),
                        C(3, Tr.T("Le très grand modèle (70 Go) écrit à 2,5 jetons par seconde ou plus"), b.rapport.Pret && b.Modele(3).seCharge && b.Modele(3).jetonsParSeconde >= 2.5f) } },

                new Defi { id = "electricite", titre = Tr.T("La facture d'électricité"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Jouer oui, mais pas à n'importe quel prix à la prise. Construis un PC sobre."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre avec une aptitude au jeu de 55 ou plus"), b.rapport.Pret && b.rapport.score >= 55),
                        C(2, Tr.T("Il coûte 110 € d'électricité par an au plus"), b.rapport.Pret && b.rapport.score >= 55 && b.mesures.coutAnnuel <= 110f),
                        C(3, Tr.T("100 € par an au plus, avec une aptitude de 58 ou plus"), b.rapport.Pret && b.rapport.score >= 58 && b.mesures.coutAnnuel <= 100f) } },

                new Defi { id = "parfait", titre = Tr.T("Le PC sans reproche"), objectif = Objectif.Gamer, budget = 3600,
                    consigne = Tr.T("3 600 €, et pas une seule remarque du diagnostic : puissant, frais, discret, bien alimenté."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre, respecte le budget, aptitude au jeu de 75 ou plus"), b.rapport.Pret && b.rapport.prixTotal <= 3600 && b.rapport.score >= 75),
                        C(2, Tr.T("Aptitude de 80 ou plus et moins de 38 dB"), b.rapport.Pret && b.rapport.prixTotal <= 3600 && b.rapport.score >= 80 && b.mesures.bruitDb <= 38f),
                        C(3, Tr.T("Aucune remarque « Attention » dans le diagnostic"), b.rapport.Pret && b.rapport.prixTotal <= 3600 && b.rapport.score >= 80 && SansReserve(b.rapport)) } },

                // ---- Les trois defis de la version 3 : l'IA locale
                new Defi { id = "deux-cartes", titre = Tr.T("Deux cartes, un modèle"), objectif = Objectif.IA,
                    consigne = Tr.T("Le logiciel de ce défi sait répartir les poids du modèle. Choisis deux cartes dont la mémoire vidéo suffit à ce calcul."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre avec deux cartes graphiques"), b.rapport.Pret && b.config.Obtenir(Emplacement.CarteGraphique2) != null),
                        C(2, Tr.T("Le grand modèle (40 Go) tient en entier dans la mémoire vidéo"), b.rapport.Pret && b.config.Obtenir(Emplacement.CarteGraphique2) != null && b.Modele(2).toutEnMemoireVideo),
                        C(3, Tr.T("Le très grand modèle (70 Go) y tient aussi"), b.rapport.Pret && b.config.Obtenir(Emplacement.CarteGraphique2) != null && b.Modele(3).toutEnMemoireVideo) } },

                new Defi { id = "ia-70", titre = Tr.T("Un géant pour 3 500 €"), objectif = Objectif.IA, budget = 3500,
                    consigne = Tr.T("Faire tourner chez soi un très grand modèle (70 Go) sans se ruiner : ce qui ne tient pas en mémoire vidéo débordera dans la mémoire vive."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre, respecte le budget et charge le très grand modèle"), b.rapport.Pret && b.rapport.prixTotal <= 3500 && b.Modele(3).seCharge),
                        C(2, Tr.T("Il écrit à 2 jetons par seconde ou plus"), b.rapport.Pret && b.rapport.prixTotal <= 3500 && b.Modele(3).seCharge && b.Modele(3).jetonsParSeconde >= 2f),
                        C(3, Tr.T("Il écrit à 2,3 jetons par seconde ou plus"), b.rapport.Pret && b.rapport.prixTotal <= 3500 && b.Modele(3).seCharge && b.Modele(3).jetonsParSeconde >= 2.3f) } },

                new Defi { id = "ia-chuchote", titre = Tr.T("L'IA qui chuchote"), objectif = Objectif.IA,
                    consigne = Tr.T("Un assistant d'IA qui tourne toute la journée dans le salon : il doit rester discret, sans renoncer à la mémoire vidéo."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Le PC démarre, le modèle moyen (20 Go) tient en mémoire vidéo, 38 dB au plus"), b.rapport.Pret && b.Modele(1).toutEnMemoireVideo && b.mesures.bruitDb <= 38f),
                        C(2, Tr.T("37 dB au plus"), b.rapport.Pret && b.Modele(1).toutEnMemoireVideo && b.mesures.bruitDb <= 37f),
                        C(3, Tr.T("36 dB au plus, et le grand modèle (40 Go) se charge"), b.rapport.Pret && b.Modele(1).toutEnMemoireVideo && b.mesures.bruitDb <= 36f && b.Modele(2).seCharge) } },

                new Defi { id = "canicule", titre = Tr.T("Canicule à 32 °C"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Il fait 32 °C dans la pièce. Vérifie la température du processeur dans le labo et garde un jeu fluide malgré la chaleur."),
                    criteres = b =>
                    {
                        var chaud = Mesures.Calculer(b.config, 32f);
                        return new List<Critere> {
                            C(1, Tr.T("Montage vérifié avec un processeur à 80 °C maximum"), b.rapport.Pret && chaud.temperatureProcesseur <= 80),
                            C(2, Tr.T("Carte graphique à 80 °C maximum et au moins 60 images/s en aventure"), chaud.temperatureCarteGraphique <= 80 && b.ImagesAventure >= 60),
                            C(3, Tr.T("Processeur à 70 °C maximum et bruit sous 42 dB"), chaud.temperatureProcesseur <= 70 && chaud.bruitDb < 42) };
                    } },

                new Defi { id = "sobriete", titre = Tr.T("Sans changer une pièce"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Réduis la puissance du PC fourni dans le BIOS. Vérifie ensuite la stabilité sur le banc."),
                    depart = new[] { "boitier-moyen", "alim-850", "cm-x870e", "cpu-9800x3d", "refroid-aio", "ram-32", "ssd-2", "gpu-5080" },
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Activer le mode économie sans changer le matériel"), b.rapport.Pret && b.config.Bios.eco && MemesPieces(b.config, Trouver("sobriete"))),
                        C(2, Tr.T("Moins de 600 W à la prise et au moins 60 images/s en aventure"), b.mesures.wattsPrise < 600 && b.ImagesAventure >= 60),
                        C(3, Tr.T("Il a passé le test du banc d'essai"), b.testReussi) } },

                new Defi { id = "haute-frequence", titre = Tr.T("Chaque image compte"), objectif = Objectif.Gamer,
                    consigne = Tr.T("Le club de jeu veut un écran rapide. Trouve une carte et un écran qui affichent ensemble toutes les images utiles."),
                    criteres = b => new List<Critere> {
                        C(1, Tr.T("Montage vérifié et écran de 144 Hz ou plus"), b.rapport.Pret && b.mesures.ecran.hertz >= 144),
                        C(2, Tr.T("Afficher au moins 144 images/s en jeu compétitif"), b.mesures.jeux.Count > 0 && b.mesures.jeux[0].imagesAffichees >= 144),
                        C(3, Tr.T("Jouer en 1440p à 90 images/s ou plus en aventure"), b.mesures.ecran.definition.StartsWith("1440p") && b.ImagesAventure >= 90) } },
            };
        }

        static bool SansReserve(Rapport r)
        {
            foreach (var m in r.messages) if (m.niveau == Niveau.Attention || m.niveau == Niveau.Erreur) return false;
            return true;
        }

        public static bool MemesPieces(Configuration c, Defi defi)
        {
            var restantes = new List<string>(defi.depart ?? Array.Empty<string>());
            foreach (var p in c.Pieces)
                if (!restantes.Remove(p.id)) return false;
            return restantes.Count == 0;
        }

        // Charge dans la configuration le montage de depart et renvoie son prix.
        public static int Preparer(Defi d, Configuration c)
        {
            var pieces = new List<Piece>();
            if (d.depart != null)
                foreach (var id in d.depart)
                {
                    var p = Catalogue.Trouver(id);
                    if (p != null) pieces.Add(p);
                    else Debug.LogError($"[PC Architecte] Le défi « {d.id} » cite une pièce inconnue : {id}.");
                }
            var faites = new List<Finition>();
            c.Remplacer(pieces, d.objectif, null, d.budget);
            foreach (var f in Finitions.Toutes)
                if (c.Concerne(f) && !Finitions.Facultative(f) && (d.oublis == null || Array.IndexOf(d.oublis, f) < 0)) faites.Add(f);
            c.Remplacer(pieces, d.objectif, faites, d.budget);
            int prix = 0;
            foreach (var p in pieces) prix += p.prix;
            return prix;
        }
    }
}
