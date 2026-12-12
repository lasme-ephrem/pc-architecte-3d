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

    // Une proposition d'amelioration rapide (impact chiffre sur le score et le prix).
    public class OptimisationRapide
    {
        public Emplacement emplacement;
        public Piece actuelle;
        public Piece proposee;
        public int deltaScore;
        public int deltaPrix;
        public string raison;
    }

    public class Rapport
    {
        public readonly List<Message> messages = new List<Message>();
        public readonly List<OptimisationRapide> optimisations = new List<OptimisationRapide>();
        public string noteHarmonie = "";
        public int score;          // 0 a 100, selon l'objectif
        public int consommation;   // watts en charge
        public int puissanceConseillee;
        public int prixTotal;
        public int erreurs;
        public bool complet;       // les huit pieces indispensables sont montees
        public bool Pret => complet && erreurs == 0;   // le PC demarre
    }

    // Verifie la compatibilite des pieces et note la configuration pour l'objectif choisi.
    public static class Diagnostic
    {
        const float MargeAlimentation = 1.2f;

        // Pourquoi cette piece ne peut physiquement pas etre montee sur le PC actuel (null si elle rentre).
        // « ou » : l'emplacement vise quand ce n'est pas celui de la piece (une carte graphique posee en seconde carte).
        public static string RaisonRefus(Configuration c, Piece p, Emplacement? ou = null)
        {
            var vise = ou ?? p.emplacement;
            if (!c.PeutInstaller(vise, out string raison)) return raison;

            var boitier = vise == Emplacement.Boitier ? p : c.Obtenir(Emplacement.Boitier);
            var carte = vise == Emplacement.CarteMere ? p : c.Obtenir(Emplacement.CarteMere);
            var cpu = vise == Emplacement.Processeur ? p : c.Obtenir(Emplacement.Processeur);
            var ram = vise == Emplacement.Memoire ? p : c.Obtenir(Emplacement.Memoire);
            var gpu = vise == Emplacement.CarteGraphique ? p : c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = vise == Emplacement.CarteGraphique2 ? p : c.Obtenir(Emplacement.CarteGraphique2);
            var refroid = vise == Emplacement.Refroidissement ? p : c.Obtenir(Emplacement.Refroidissement);

            if (boitier != null && carte != null && !boitier.AccepteFormat(carte.format))
                return Tr.T("La carte mère au format {0} ne rentre pas dans ce boîtier ({1}).", carte.format, boitier.formatsAcceptes.Replace(",", ", "));
            if (cpu != null && carte != null && cpu.socket != carte.socket)
                return Tr.T("Le processeur utilise le socket {0}, la carte mère le socket {1} : il ne s'emboîte pas.", cpu.socket, carte.socket);
            if (ram != null && carte != null && ram.typeMemoire != carte.typeMemoire)
                return Tr.T("Barrettes {0} sur une carte mère {1} : le détrompeur n'est pas au même endroit.", ram.typeMemoire, carte.typeMemoire);
            if (gpu != null && boitier != null && gpu.longueurMm > boitier.longueurGpuMaxMm)
                return Tr.T("Carte graphique trop longue : {0} mm pour {1} mm disponibles dans ce boîtier.", gpu.longueurMm, boitier.longueurGpuMaxMm);
            if (refroid != null && boitier != null)
            {
                if (refroid.typeRefroidissement == TypeRefroidissement.Watercooling && refroid.radiateurMm > boitier.radiateurMaxMm)
                    return Tr.T("Ce boîtier n'a pas la place pour un radiateur de {0} mm ({1} mm au plus).", refroid.radiateurMm, boitier.radiateurMaxMm);
                if (refroid.typeRefroidissement != TypeRefroidissement.Watercooling && refroid.hauteurMm > boitier.hauteurRefroidMaxMm)
                    return Tr.T("Ventirad trop haut : {0} mm pour {1} mm disponibles. Le panneau latéral ne fermerait pas.", refroid.hauteurMm, boitier.hauteurRefroidMaxMm);
            }
            if (gpu2 != null)
            {
                if (carte != null && !carte.deuxCartesGraphiques)
                    return Tr.T("Cette carte mère n'a qu'un port de carte graphique relié au processeur : pas de seconde carte. Il faut un modèle à deux ports (x8/x8).");
                if (boitier != null && boitier.hauteur < 4.6f)
                    return Tr.T("Une mini-tour n'a pas la hauteur pour deux cartes graphiques.");
                if (boitier != null && gpu2.longueurMm > boitier.longueurGpuMaxMm)
                    return Tr.T("Carte graphique trop longue : {0} mm pour {1} mm disponibles dans ce boîtier.", gpu2.longueurMm, boitier.longueurGpuMaxMm);
            }
            var ventilation = vise == Emplacement.Ventilation ? p : c.Obtenir(Emplacement.Ventilation);
            if (ventilation != null && refroid != null && refroid.typeRefroidissement == TypeRefroidissement.Watercooling)
                return Tr.T("Le haut du boîtier ne peut porter que l'un des deux : le radiateur du watercooling ou des ventilateurs.");
            var reseau = vise == Emplacement.Reseau ? p : c.Obtenir(Emplacement.Reseau);
            if (reseau != null && gpu2 != null)
                return Tr.T("La seconde carte graphique occupe le port de la carte d'extension : c'est l'une ou l'autre.");
            if (reseau != null && carte != null && carte.format != "ATX")
                return Tr.T("Sur une carte mère micro-ATX, la carte graphique recouvre le seul port libre : pas de place pour une carte d'extension.");
            var disque = vise == Emplacement.StockageSecondaire ? p : c.Obtenir(Emplacement.StockageSecondaire);
            if (disque != null && boitier != null && disque.EstDisqueDur && boitier.baies35 == 0)
                return Tr.T("Ce boîtier n'a aucun emplacement pour un disque dur de 3,5 pouces.");
            return null;
        }

        public static Rapport Analyser(Configuration c) => Analyser(c, false);

        public static Rapport Analyser(Configuration c, bool avecOptimisations)
        {
            var r = new Rapport();
            var boitier = c.Obtenir(Emplacement.Boitier);
            var alim = c.Obtenir(Emplacement.Alimentation);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var refroid = c.Obtenir(Emplacement.Refroidissement);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var ventilation = c.Obtenir(Emplacement.Ventilation);

            r.complet = true;
            foreach (Emplacement e in System.Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                if (p != null) r.prixTotal += p.prix;
                else if (Catalogue.Indispensable(e)) r.complet = false;
            }

            r.consommation = Mesures.Charge(c);
            r.puissanceConseillee = Mathf.CeilToInt(r.consommation * MargeAlimentation / 50f) * 50;

            // ---- Une piece qui ne rentre pas (configuration chargee ou fabriquee a la main)
            foreach (Emplacement e in System.Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                if (p == null) continue;
                string refus = RaisonRefus(c, p, e);
                if (refus != null && !Contient(r, refus)) Ajouter(r, Niveau.Erreur, refus);
            }

            // ---- Chaleur et electricite
            int wattsCpu = ReglagesBios.WattsProcesseur(cpu, c.Bios);
            if (refroid != null && cpu != null)
            {
                if (refroid.dissipationW < cpu.watts * 0.8f)
                    Ajouter(r, Niveau.Erreur, Tr.T("Refroidissement insuffisant : {0} W évacués pour un processeur de {1} W.", refroid.dissipationW, cpu.watts));
                else if (refroid.dissipationW < wattsCpu)
                    Ajouter(r, Niveau.Attention, Tr.T("Refroidissement juste : le processeur ({0} W) chauffera et ralentira en pleine charge.", wattsCpu));
            }

            if (alim != null && (cpu != null || gpu != null))
            {
                if (alim.puissanceW < r.consommation)
                    Ajouter(r, Niveau.Erreur, Tr.T("Alimentation trop faible : {0} W pour {1} W consommés. Le PC s'éteindra en charge.", alim.puissanceW, r.consommation));
                else if (alim.puissanceW < r.puissanceConseillee)
                    Ajouter(r, Niveau.Attention, Tr.T("Alimentation sans marge : {0} W conseillés pour {1} W consommés.", r.puissanceConseillee, r.consommation));

                // Verification ATX 3.1 / 12V-2x6 pour les cartes graphiques gourmandes
                bool besoin12v = gpu != null && (gpu.watts >= 300 || (!string.IsNullOrEmpty(gpu.connecteur) && gpu.connecteur.Contains("12V-2x6")));
                if (besoin12v && !alim.atx31)
                {
                    if (gpu.watts >= 450)
                        Ajouter(r, Niveau.Attention, Tr.T("Carte très gourmande ({0} W) sur une alimentation sans câble natif ATX 3.1 (12V-2x6) : privilégie un bloc ATX 3.1.", gpu.watts));
                    else
                        Ajouter(r, Niveau.Conseil, Tr.T("Une alimentation certifiée ATX 3.1 avec câble natif 12V-2x6 évite les adaptateurs pour cette carte graphique."));
                }
            }

            // ---- Verification double canal memoire
            if (ram != null && ram.barrettes == 1)
                Ajouter(r, Niveau.Attention, Tr.T("Une seule barrette de mémoire vive fonctionne en simple canal : deux barrettes doublent la bande passante."));

            Finir(r, c);

            // ---- Pieces qui se marchent sur les pieds
            var carteMere = c.Obtenir(Emplacement.CarteMere);
            var reseauMonte = c.Obtenir(Emplacement.Reseau);
            if (reseauMonte != null && reseauMonte.wifi && carteMere != null && carteMere.wifi)
                Ajouter(r, Niveau.Conseil, Tr.T("La carte mère a déjà le Wi-Fi : la carte Wi-Fi ajoutée fait doublon."));
            if (ssd != null && carteMere != null && ssd.generationPcie > carteMere.generationPcie)
                Ajouter(r, Niveau.Conseil, Tr.T("Ce SSD PCIe 5.0 sera bridé au débit du PCIe 4.0 par la carte mère : un SSD moins cher ferait aussi bien."));

            // ---- Adequation a l'objectif
            if (c.Objectif == Objectif.Gamer) NoterJeu(r, cpu, gpu, ram, ssd);
            else NoterIA(r, cpu, gpu, ram, ssd, gpu2);
            if (gpu2 != null)
            {
                if (c.Objectif == Objectif.Gamer)
                    Ajouter(r, Niveau.Conseil, Tr.T("Les jeux simulés utilisent la première carte. La seconde peut accueillir une partie d’un modèle d’IA."));
                else
                    Ajouter(r, Niveau.Conseil, Tr.T("Les deux cartes offrent {0} Go au total aux logiciels qui savent répartir un modèle. Les transferts entre cartes peuvent ralentir le calcul.", gpu.vramGo + gpu2.vramGo));
            }

            // ---- Equilibre flux d'air (aspiration / extraction)
            if (boitier != null && r.consommation >= 550 && boitier.fluxAir < 55 && ventilation == null
                && (refroid == null || refroid.typeRefroidissement != TypeRefroidissement.Watercooling))
            {
                Ajouter(r, Niveau.Conseil, Tr.T("Flux d'air déséquilibré : ce boîtier peu aéré avec {0} W en charge gagnerait à recevoir des ventilateurs d'extraction en haut.", r.consommation));
            }

            // ---- Chaleur estimee, overclocking et equilibre goulot
            Mesures mesures = null;
            if ((cpu != null && refroid != null && c.Faite(Finition.PateThermique)) || c.Bios.EstOverclocke || r.complet)
                mesures = Mesures.Calculer(c);

            if (mesures != null)
            {
                if (cpu != null && refroid != null && c.Faite(Finition.PateThermique)
                    && mesures.temperatureProcesseur >= 95f && refroid.dissipationW >= cpu.watts)
                    Ajouter(r, Niveau.Attention, Tr.T("Le processeur atteint {0} °C : le boîtier manque d'air, il ralentira pour se protéger.", Mathf.RoundToInt(mesures.temperatureProcesseur)));

                if (c.Bios.EstOverclocke)
                {
                    if (mesures.throttlingThermique)
                        Ajouter(r, Niveau.Attention, Tr.T("Overclocking freiné par la chaleur : réduis la tension ou renforce le refroidissement."));
                    else if (mesures.scoreStabiliteOC < 65)
                        Ajouter(r, Niveau.Attention, Tr.T("Overclocking risqué (stabilité estimée {0} %) : risque d'instabilité en charge prolongée.", mesures.scoreStabiliteOC));
                    else if (c.Bios.cpuUndervoltMv <= -15 && c.Bios.cpuOffsetMhz <= 100)
                        Ajouter(r, Niveau.Ok, Tr.T("Undervolt maîtrisé : températures et consommation en baisse sans sacrifier la fluidité."));
                }

                // Harmonie esthetique / acoustique V5
                r.noteHarmonie = EvaluerHarmonie(c, mesures);
                if (!string.IsNullOrEmpty(r.noteHarmonie))
                    Ajouter(r, Niveau.Conseil, r.noteHarmonie);
            }

            if (c.Budget > 0 && r.prixTotal > c.Budget)
                Ajouter(r, Niveau.Attention, Tr.T("Budget dépassé de {0} : {1} pour {2} prévus.", Tr.Prix(r.prixTotal - c.Budget), Tr.Prix(r.prixTotal), Tr.Prix(c.Budget)));

            foreach (var m in r.messages) if (m.niveau == Niveau.Erreur) r.erreurs++;

            if (!r.complet)
                Ajouter(r, Niveau.Conseil, Tr.T("Montage en cours : il manque encore {0}.", Manquantes(c)));
            else if (r.erreurs == 0)
                Ajouter(r, Niveau.Ok, Tr.T("Contrôle matériel réussi. Le banc d’essai vérifie le démarrage et la stabilité."));

            if (r.erreurs > 0) r.score = Mathf.Min(r.score, 20);
            if (avecOptimisations && r.Pret) r.optimisations.AddRange(OptimisationsRapides(c, 3));
            return r;
        }

        static string EvaluerHarmonie(Configuration c, Mesures m)
        {
            var boitier = c.Obtenir(Emplacement.Boitier);
            if (boitier == null) return "";
            int blancs = 0;
            foreach (var e in new[] { Emplacement.Boitier, Emplacement.CarteMere, Emplacement.Refroidissement, Emplacement.Memoire, Emplacement.CarteGraphique, Emplacement.Alimentation, Emplacement.Ventilation })
            {
                var p = c.Obtenir(e);
                if (p != null && p.EstBlanc) blancs++;
            }
            if (boitier.EstBlanc && blancs >= 4)
                return Tr.T("Harmonie esthétique : superbe montage blanc cohérent ({0} composants assortis).", blancs);
            if (boitier.EstCompact && c.Nombre >= 8)
                return Tr.T("Harmonie compacte SFF : une machine puissante dans un encombrement minimal.");
            if (boitier.EstSilencieux && m.bruitDb > 0f && m.bruitDb < 29f && c.Nombre >= 8)
                return Tr.T("Harmonie acoustique : configuration furtive et silencieuse ({0} dB).", Mathf.RoundToInt(m.bruitDb));
            if (boitier.EstPanoramique && c.Nombre >= 8)
                return Tr.T("Vitrine panoramique : tes composants sont parfaitement mis en valeur derrière le verre.");
            return "";
        }

        // Propose jusqu'a 3 ameliorations concretes triees par gain de score / euro.
        public static List<OptimisationRapide> OptimisationsRapides(Configuration c, int max = 3)
        {
            var resultat = new List<OptimisationRapide>();
            if (c == null) return resultat;
            var baseRapport = Analyser(c, false);
            if (!baseRapport.complet || baseRapport.erreurs > 0) return resultat;

            int noteActuelle = Note(c);
            foreach (var e in new[] { Emplacement.CarteGraphique, Emplacement.Processeur, Emplacement.Memoire, Emplacement.Stockage, Emplacement.Refroidissement })
            {
                var actuelle = c.Obtenir(e);
                if (actuelle == null) continue;
                OptimisationRapide meilleure = null;
                float meilleurRatio = 0f;
                foreach (var candidate in Catalogue.Pour(e))
                {
                    if (candidate == actuelle || candidate.occasion) continue;
                    int surcout = candidate.prix - actuelle.prix;
                    if (surcout <= 0 || RaisonRefus(c, candidate) != null) continue;
                    if (c.Budget > 0 && baseRapport.prixTotal + surcout > c.Budget) continue;
                    var essai = c.Cloner();
                    essai.Installer(candidate);
                    essai.FaireToutes();
                    var rap = Analyser(essai, false);
                    if (rap.erreurs > 0) continue;
                    int gain = Note(essai) - noteActuelle;
                    if (gain < 2) continue;
                    float ratio = gain / (float)surcout;
                    if (ratio > meilleurRatio)
                    {
                        meilleurRatio = ratio;
                        meilleure = new OptimisationRapide
                        {
                            emplacement = e, actuelle = actuelle, proposee = candidate,
                            deltaScore = gain, deltaPrix = surcout,
                            raison = Tr.T("+{0} pts pour +{1} : {2}", gain, Tr.Prix(surcout), Tr.T(candidate.pointFort ?? candidate.resume))
                        };
                    }
                }
                if (meilleure != null) resultat.Add(meilleure);
            }
            resultat.Sort((a, b) => (b.deltaScore / (float)Mathf.Max(1, b.deltaPrix)).CompareTo(a.deltaScore / (float)Mathf.Max(1, a.deltaPrix)));
            if (resultat.Count > max) resultat.RemoveRange(max, resultat.Count - max);
            return resultat;
        }

        // Note de 0 a 100 pour l'objectif choisi, sans regarder si le PC demarre.
        public static int Note(Configuration c)
        {
            var r = new Rapport();
            if (c.Objectif == Objectif.Gamer)
                NoterJeu(r, c.Obtenir(Emplacement.Processeur), c.Obtenir(Emplacement.CarteGraphique), c.Obtenir(Emplacement.Memoire), c.Obtenir(Emplacement.Stockage));
            else
                NoterIA(r, c.Obtenir(Emplacement.Processeur), c.Obtenir(Emplacement.CarteGraphique), c.Obtenir(Emplacement.Memoire), c.Obtenir(Emplacement.Stockage), c.Obtenir(Emplacement.CarteGraphique2));
            return r.score;
        }

        // Gestes de montage oublies.
        static void Finir(Rapport r, Configuration c)
        {
            if (c.PateOubliee)
                Ajouter(r, Niveau.Erreur, Tr.T("Pâte thermique oubliée : retire le refroidisseur, dépose la pâte, puis remonte-le. Sinon le processeur surchauffe en quelques secondes."));
            foreach (var f in Finitions.Toutes)
            {
                if (f == Finition.PateThermique || !c.Concerne(f) || c.Faite(f)) continue;
                switch (f)
                {
                    case Finition.LevierSocket:
                        Ajouter(r, Niveau.Erreur, Tr.T("Le levier du socket est resté ouvert : le processeur n'est pas maintenu sur ses contacts.")); break;
                    case Finition.ClipsMemoire:
                        Ajouter(r, Niveau.Erreur, Tr.T("Barrettes mal enclenchées : le PC émet des bips et ne démarre pas.")); break;
                    case Finition.Cable24Broches:
                        Ajouter(r, Niveau.Erreur, Tr.T("Le câble 24 broches n'est pas branché : la carte mère ne reçoit aucun courant.")); break;
                    case Finition.CableProcesseur:
                        Ajouter(r, Niveau.Erreur, Tr.T("Le câble du processeur n'est pas branché : les ventilateurs tournent, mais rien ne s'affiche.")); break;
                    case Finition.CableCarteGraphique:
                        Ajouter(r, Niveau.Erreur, Tr.T("La carte graphique n'a pas son câble d'alimentation : écran noir au démarrage.")); break;
                    case Finition.CableCarteGraphique2:
                        Ajouter(r, Niveau.Erreur, Tr.T("La seconde carte graphique n'a pas son câble d'alimentation : le PC refuse de démarrer.")); break;
                    case Finition.VisStockage:
                        Ajouter(r, Niveau.Attention, Tr.T("Le SSD n'est pas vissé : il se soulève et peut perdre le contact.")); break;
                    case Finition.VisCarteGraphique:
                        Ajouter(r, Niveau.Attention, Tr.T("La carte graphique n'est pas vissée : son poids tire sur le port.")); break;
                    case Finition.CableDisque:
                        Ajouter(r, Niveau.Attention, Tr.T("Le second disque n'est pas branché : le système ne le verra pas.")); break;
                    case Finition.CableEcran:
                        Ajouter(r, Niveau.Erreur, Tr.T("L'écran n'est pas relié à la carte graphique : aucune image ne s'affichera.")); break;
                    case Finition.CableVentilateurs:
                        Ajouter(r, Niveau.Attention, Tr.T("Les ventilateurs du boîtier ne sont pas branchés : l'air ne circule pas, tout chauffe davantage.")); break;
                    case Finition.RangerCables:
                        if (c.Disponible(f)) Ajouter(r, Niveau.Conseil, Tr.T("Les câbles pendent devant la carte mère : range-les derrière le plateau, l'air circulera mieux.")); break;
                }
            }
        }

        static void NoterJeu(Rapport r, Piece cpu, Piece gpu, Piece ram, Piece ssd)
        {
            float noteRam = ram == null ? 0 : Mathf.Clamp01(ram.capaciteGo / 32f) * 100f;
            r.score = Mathf.RoundToInt(0.6f * (gpu?.indiceJeu ?? 0) + 0.3f * (cpu?.indiceJeu ?? 0) + 0.1f * noteRam);

            if (gpu != null && cpu != null && cpu.indiceJeu < gpu.indiceJeu - 15)
                Ajouter(r, Niveau.Attention, Tr.T("Goulot d'étranglement : le processeur ne suit pas la carte graphique, qui attendra ses instructions."));
            if (gpu != null && gpu.indiceJeu < 50)
                Ajouter(r, Niveau.Conseil, Tr.T("Carte graphique d'entrée de gamme : confortable en 1080p, limitée au-delà."));
            if (ram != null && ram.capaciteGo > 64)
                Ajouter(r, Niveau.Conseil, Tr.T("Plus de 64 Go de mémoire n'apporte rien en jeu : ce budget serait mieux placé dans la carte graphique."));
            if (ssd != null && ssd.capaciteGo < 2000)
                Ajouter(r, Niveau.Conseil, Tr.T("1 To se remplit vite : les gros jeux dépassent 100 Go chacun."));
        }

        static void NoterIA(Rapport r, Piece cpu, Piece gpu, Piece ram, Piece ssd, Piece gpu2 = null)
        {
            int vram = (gpu?.vramGo ?? 0) + (gpu2?.vramGo ?? 0);
            float noteVram = gpu == null ? 0 : Mathf.Clamp01(Mathf.InverseLerp(4f, 32f, vram)) * 100f;
            float noteRam = ram == null ? 0 : Mathf.Clamp01(Mathf.InverseLerp(8f, 128f, ram.capaciteGo)) * 60f + (ram.capaciteGo >= 64 ? 40f : 0f);
            float noteSsd = ssd == null ? 0 : Mathf.Clamp01(ssd.capaciteGo / 4000f) * 100f;
            r.score = Mathf.RoundToInt(0.55f * noteVram + 0.2f * noteRam + 0.15f * (cpu?.indiceCalcul ?? 0) + 0.1f * noteSsd);

            if (gpu != null && vram < 24)
                Ajouter(r, Niveau.Attention, Tr.T("{0} Go de mémoire vidéo : les grands modèles de langage n'y tiendront pas en entier et tourneront lentement.", vram));
            if (gpu != null && gpu.marque != "Nvidia")
                Ajouter(r, Niveau.Conseil, Tr.T("La plupart des outils d'IA sont d'abord optimisés pour les cartes Nvidia (CUDA) : plus de réglages à prévoir avec une autre marque."));
            // Avec le prix de la memoire, on vise au moins autant de memoire vive que de memoire video (64 Go suffisent au-dela).
            if (gpu != null && ram != null && ram.capaciteGo < Mathf.Min(vram, 64))
                Ajouter(r, Niveau.Attention, Tr.T("Mémoire vive trop juste : vise au moins autant de mémoire vive que de mémoire vidéo ({0} Go) pour charger les modèles.", Mathf.Min(vram, 64)));
            if (ssd != null && ssd.capaciteGo < 2000)
                Ajouter(r, Niveau.Conseil, Tr.T("Stockage serré : chaque modèle pèse de 5 à 80 Go, prévois 2 To ou plus."));
        }

        static string Manquantes(Configuration c)
        {
            var noms = new List<string>();
            foreach (Emplacement e in System.Enum.GetValues(typeof(Emplacement)))
                if (Catalogue.Indispensable(e) && c.Obtenir(e) == null) noms.Add(Catalogue.Nom(e).ToLower());
            return string.Join(", ", noms);
        }

        static bool Contient(Rapport r, string texte)
        {
            foreach (var m in r.messages) if (m.texte == texte) return true;
            return false;
        }

        static void Ajouter(Rapport r, Niveau n, string texte) => r.messages.Add(new Message { niveau = n, texte = texte });
    }
}
