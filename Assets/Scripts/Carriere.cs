using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum PalierCarriere { Debutant, Confirme, Expert, Legende }

    public class CommandeClient
    {
        public string id;
        public PalierCarriere palier;
        public string nomClient;
        public string metier;
        public string avatarTag;
        public string titre;
        public string histoire;
        public int budgetMax;
        public Objectif objectif;

        // Contraintes strictes (0 / false / vide = non impose)
        public int scoreMin;
        public float bruitMaxDb;
        public float tempMaxC;
        public int vramMinGo;
        public int ramMinGo;
        public int stockageMinTo;
        public int fps1440pMin;
        public bool dualGpuRequis;
        public string themeCouleur;        // "", "blanc", "compact", "panoramique", "silencieux"
        public bool doitAvoirSysteme;
        public int consommationMaxW;
        public bool ecranRequis;
        public int ecranHzMin;

        // Recompenses & pedagogie
        public int recompenseXp;
        public int recompenseBudget;       // credits de reputation atelier
        public string indicePedagogique;
    }

    public struct CritereCommande
    {
        public string texte;
        public bool rempli;
        public bool bonus;
    }

    public class BilanCommande
    {
        public CommandeClient commande;
        public readonly List<CritereCommande> criteres = new List<CritereCommande>();
        public readonly List<string> bonusExcellence = new List<string>();
        public bool reussie;
        public int noteClient;             // 0 a 100 %
        public int etoiles;                // 0 a 3
        public string commentaireClient;
        public int xpBase;
        public int xpBonus;
        public int xpGagne;
        public int creditsGagnes;
        public int prixTotal;
        public int margeBudget;            // positif = economie sous le budget
    }

    public struct RangArchitecte
    {
        public int niveau;                 // 0 a 6
        public string titre;
        public int xpMin;
        public string badgeId;
        public string titreDebloque;
    }

    // Mode Carriere / Atelier Client : 16 commandes reparties sur 4 paliers, moteur d'evaluation et 7 rangs d'architecte.
    public static class Carriere
    {
        static List<CommandeClient> commandes;

        static readonly Piece EcranReference1440p = new Piece
        {
            id = "ref-1440p",
            nom = "Référence 1440p 240 Hz",
            emplacement = Emplacement.Ecran,
            pouces = 27,
            definition = "1440p",
            hertz = 240
        };

        public static List<CommandeClient> Commandes
        {
            get
            {
                if (commandes == null) Construire();
                return commandes;
            }
        }

        public static void Oublier() => commandes = null;

        public static CommandeClient Trouver(string id) => Commandes.Find(c => c.id == id);

        public static List<CommandeClient> PourPalier(PalierCarriere palier)
        {
            var res = new List<CommandeClient>();
            foreach (var c in Commandes)
                if (c.palier == palier) res.Add(c);
            return res;
        }

        public static string NomPalier(PalierCarriere p)
        {
            switch (p)
            {
                case PalierCarriere.Debutant: return Tr.T("Débutant");
                case PalierCarriere.Confirme: return Tr.T("Confirmé");
                case PalierCarriere.Expert: return Tr.T("Expert");
                default: return Tr.T("Légende");
            }
        }

        public static Color CouleurPalier(PalierCarriere p)
        {
            switch (p)
            {
                case PalierCarriere.Debutant: return Palette.Valide;
                case PalierCarriere.Confirme: return Palette.Accent;
                case PalierCarriere.Expert: return Palette.Or;
                default: return Palette.Attention;
            }
        }

        public static bool PalierDebloque(PalierCarriere p, int xp, int commandesReussies)
        {
            switch (p)
            {
                case PalierCarriere.Debutant: return true;
                case PalierCarriere.Confirme: return commandesReussies >= 2 || xp >= 300;
                case PalierCarriere.Expert: return commandesReussies >= 5 || xp >= 1100;
                default: return commandesReussies >= 9 || xp >= 2600;
            }
        }

        // ------------------------------------------------------------ rangs d'architecte (7 niveaux)

        public static RangArchitecte[] Rangs => new[]
        {
            new RangArchitecte { niveau = 0, titre = Tr.T("Apprenti Monteur"), xpMin = 0, badgeId = "outil", titreDebloque = Tr.T("Badge Tournevis") },
            new RangArchitecte { niveau = 1, titre = Tr.T("Technicien"), xpMin = 350, badgeId = "carte-mere", titreDebloque = Tr.T("Atelier Confirmé") },
            new RangArchitecte { niveau = 2, titre = Tr.T("Assembleur Confirmé"), xpMin = 900, badgeId = "processeur", titreDebloque = Tr.T("Spécialiste Compatibilité") },
            new RangArchitecte { niveau = 3, titre = Tr.T("Ingénieur Matériel"), xpMin = 1800, badgeId = "thermique", titreDebloque = Tr.T("Accès Contrats Experts") },
            new RangArchitecte { niveau = 4, titre = Tr.T("Architecte 3D"), xpMin = 3100, badgeId = "boitier", titreDebloque = Tr.T("Maîtrise Thermique & Flux") },
            new RangArchitecte { niveau = 5, titre = Tr.T("Maître Silicium"), xpMin = 4800, badgeId = "overclock", titreDebloque = Tr.T("Certification Haute Précision") },
            new RangArchitecte { niveau = 6, titre = Tr.T("Légende PC Architecte"), xpMin = 6800, badgeId = "couronne", titreDebloque = Tr.T("Couronne d'Or de l'Atelier") }
        };

        public static RangArchitecte RangPourXp(int xp)
        {
            var rangs = Rangs;
            var courant = rangs[0];
            for (int i = 0; i < rangs.Length; i++)
                if (xp >= rangs[i].xpMin) courant = rangs[i];
            return courant;
        }

        public static RangArchitecte? ProchainRang(int xp)
        {
            var rangs = Rangs;
            for (int i = 0; i < rangs.Length; i++)
                if (rangs[i].xpMin > xp) return rangs[i];
            return null;
        }

        public static float ProgressionRang01(int xp)
        {
            var courant = RangPourXp(xp);
            var prochain = ProchainRang(xp);
            if (!prochain.HasValue) return 1f;
            int etendue = Mathf.Max(1, prochain.Value.xpMin - courant.xpMin);
            return Mathf.Clamp01((xp - courant.xpMin) / (float)etendue);
        }

        public static int XpPourProchainRang(int xp)
        {
            var prochain = ProchainRang(xp);
            return prochain.HasValue ? Mathf.Max(0, prochain.Value.xpMin - xp) : 0;
        }

        // ------------------------------------------------------------ evaluation d'une commande

        public static BilanCommande Evaluer(CommandeClient commande, Configuration config)
        {
            var bilan = new BilanCommande { commande = commande };
            if (commande == null || config == null)
            {
                bilan.commentaireClient = Tr.T("Aucune commande active à évaluer.");
                return bilan;
            }

            // Evaluer le score sur l'objectif demande par le client meme si le joueur a oublie de basculer l'onglet.
            var copieEval = config.Cloner();
            copieEval.DefinirObjectif(commande.objectif);

            var rapport = Diagnostic.Analyser(copieEval);
            var mesures = Mesures.Calculer(copieEval);
            var mesures1440 = Mesures.Calculer(copieEval, 25f, EcranReference1440p);

            bilan.prixTotal = rapport.prixTotal;
            bilan.margeBudget = commande.budgetMax > 0 ? commande.budgetMax - rapport.prixTotal : 0;

            void Critere(string texte, bool ok) => bilan.criteres.Add(new CritereCommande { texte = texte, rempli = ok, bonus = false });

            // 1. Demarrage & compatibilite
            Critere(Tr.T("Le PC est complet, compatible et démarre sans erreur"), rapport.Pret);

            // 2. Budget
            if (commande.budgetMax > 0)
                Critere(Tr.T("Respecte le budget maximal ({0})", Tr.Prix(commande.budgetMax)), rapport.Pret && rapport.prixTotal <= commande.budgetMax);

            // 3. Score objectif
            if (commande.scoreMin > 0)
            {
                string libelle = commande.objectif == Objectif.IA ? Tr.T("Aptitude IA d'au moins {0}/100", commande.scoreMin) : Tr.T("Aptitude jeu d'au moins {0}/100", commande.scoreMin);
                Critere(libelle, rapport.Pret && rapport.score >= commande.scoreMin);
            }

            // 4. Bruit maximal
            if (commande.bruitMaxDb > 0f)
                Critere(Tr.T("Niveau sonore de {0} dB au plus (actuel : {1} dB)", Mathf.RoundToInt(commande.bruitMaxDb), Mathf.RoundToInt(mesures.bruitDb)),
                    rapport.Pret && mesures.bruitDb <= commande.bruitMaxDb);

            // 5. Temperature maximale
            if (commande.tempMaxC > 0f)
            {
                float tempMax = Mathf.Max(mesures.temperatureProcesseur, mesures.temperatureCarteGraphique);
                Critere(Tr.T("Températures CPU/GPU sous {0} °C (max actuel : {1} °C)", Mathf.RoundToInt(commande.tempMaxC), Mathf.RoundToInt(tempMax)),
                    rapport.Pret && tempMax <= commande.tempMaxC);
            }

            // 6. VRAM minimale
            if (commande.vramMinGo > 0)
            {
                int vram = IA.MemoireVideo(copieEval);
                Critere(Tr.T("Au moins {0} Go de mémoire vidéo (actuel : {1} Go)", commande.vramMinGo, vram), vram >= commande.vramMinGo);
            }

            // 7. RAM minimale
            if (commande.ramMinGo > 0)
            {
                int ram = copieEval.Obtenir(Emplacement.Memoire)?.capaciteGo ?? 0;
                Critere(Tr.T("Au moins {0} Go de mémoire vive (actuel : {1} Go)", commande.ramMinGo, ram), ram >= commande.ramMinGo);
            }

            // 8. Stockage total minimal (en To)
            if (commande.stockageMinTo > 0)
            {
                int goTotal = (copieEval.Obtenir(Emplacement.Stockage)?.capaciteGo ?? 0) + (copieEval.Obtenir(Emplacement.StockageSecondaire)?.capaciteGo ?? 0);
                Critere(Tr.T("Au moins {0} To de stockage total (actuel : {1} To)", commande.stockageMinTo, (goTotal / 1000f).ToString("0.#")),
                    goTotal >= commande.stockageMinTo * 1000);
            }

            // 9. FPS 1440p minimum
            if (commande.fps1440pMin > 0)
            {
                int fps1440 = mesures1440.jeux.Count > 1 ? mesures1440.jeux[1].imagesCalculees : 0;
                Critere(Tr.T("Au moins {0} images/s en 1440p Aventure (actuel : {1})", commande.fps1440pMin, fps1440),
                    rapport.Pret && fps1440 >= commande.fps1440pMin);
            }

            // 10. Dual-GPU
            if (commande.dualGpuRequis)
                Critere(Tr.T("Deux cartes graphiques installées et alimentées"),
                    rapport.Pret && copieEval.Obtenir(Emplacement.CarteGraphique2) != null);

            // 11. Theme couleur / format
            if (!string.IsNullOrEmpty(commande.themeCouleur))
                Critere(LibelleTheme(commande.themeCouleur), RespecteTheme(copieEval, commande.themeCouleur));

            // 12. Systeme d'exploitation installe
            if (commande.doitAvoirSysteme)
                Critere(Tr.T("Système d'exploitation installé sur le PC (depuis l'écran)"),
                    !string.IsNullOrEmpty(copieEval.Systeme));

            // 13. Consommation maximale a la prise
            if (commande.consommationMaxW > 0)
                Critere(Tr.T("Consommation à la prise de {0} W au plus (actuel : {1} W)", commande.consommationMaxW, mesures.wattsPrise),
                    rapport.Pret && mesures.wattsPrise <= commande.consommationMaxW);

            // 14. Ecran requis
            if (commande.ecranRequis)
            {
                var ecran = copieEval.Obtenir(Emplacement.Ecran);
                if (commande.ecranHzMin > 0)
                    Critere(Tr.T("Écran inclus d'au moins {0} Hz", commande.ecranHzMin), ecran != null && ecran.hertz >= commande.ecranHzMin);
                else
                    Critere(Tr.T("Un écran dédié est inclus dans la configuration"), ecran != null);
            }

            // ---- Calcul reussite & note de base
            int remplis = 0;
            foreach (var c in bilan.criteres)
                if (c.rempli) remplis++;

            bilan.reussie = bilan.criteres.Count > 0 && remplis == bilan.criteres.Count;
            float ratioBase = bilan.criteres.Count > 0 ? remplis / (float)bilan.criteres.Count : 0f;

            // ---- Bonus d'excellence (si la commande est reussie)
            int pointsBonus = 0;
            if (bilan.reussie)
            {
                if (commande.budgetMax > 0 && rapport.prixTotal <= Mathf.RoundToInt(commande.budgetMax * 0.90f))
                {
                    bilan.bonusExcellence.Add(Tr.T("Gestion budgétaire exemplaire (-10 % ou plus sous le plafond)"));
                    pointsBonus += 6;
                }
                if (mesures.bruitDb <= 33.5f)
                {
                    bilan.bonusExcellence.Add(Tr.T("Machine remarquablement silencieuse ({0} dB)", Mathf.RoundToInt(mesures.bruitDb)));
                    pointsBonus += 5;
                }
                if (copieEval.Faite(Finition.RangerCables))
                {
                    bilan.bonusExcellence.Add(Tr.T("Câblage propre rangé derrière le plateau"));
                    pointsBonus += 5;
                }
                bool sansAlerte = true;
                foreach (var m in rapport.messages)
                    if (m.niveau == Niveau.Attention || m.niveau == Niveau.Erreur) { sansAlerte = false; break; }
                if (sansAlerte)
                {
                    bilan.bonusExcellence.Add(Tr.T("Diagnostic irréprochable (zéro avertissement)"));
                    pointsBonus += 5;
                }
                if (copieEval.Pilotes)
                {
                    bilan.bonusExcellence.Add(Tr.T("Système prêt à l'emploi avec tous les pilotes à jour"));
                    pointsBonus += 4;
                }
            }

            bilan.noteClient = bilan.reussie
                ? Mathf.Clamp(82 + pointsBonus, 82, 100)
                : Mathf.Clamp(Mathf.RoundToInt(ratioBase * 72f), 0, 72);

            bilan.etoiles = !bilan.reussie ? 0
                : bilan.noteClient >= 93 || bilan.bonusExcellence.Count >= 3 ? 3
                : bilan.noteClient >= 87 || bilan.bonusExcellence.Count >= 1 ? 2
                : 1;

            if (bilan.reussie)
            {
                bilan.xpBase = commande.recompenseXp;
                bilan.xpBonus = bilan.etoiles == 3 ? Mathf.RoundToInt(commande.recompenseXp * 0.35f)
                    : bilan.etoiles == 2 ? Mathf.RoundToInt(commande.recompenseXp * 0.15f) : 0;
                bilan.xpGagne = bilan.xpBase + bilan.xpBonus;
                bilan.creditsGagnes = commande.recompenseBudget + (bilan.etoiles == 3 ? Mathf.RoundToInt(commande.recompenseBudget * 0.25f) : 0);
            }

            bilan.commentaireClient = ConstruireCommentaire(commande, bilan, rapport, mesures);
            return bilan;
        }

        public static bool RespecteTheme(Configuration config, string theme)
        {
            var boitier = config.Obtenir(Emplacement.Boitier);
            if (boitier == null || string.IsNullOrEmpty(theme)) return false;
            string t = theme.ToLowerInvariant();
            string id = (boitier.id ?? "").ToLowerInvariant();
            string coul = (boitier.couleur ?? "").ToLowerInvariant();
            string nom = (boitier.nom ?? "").ToLowerInvariant();

            switch (t)
            {
                case "blanc":
                    return boitier.EstBlanc || coul.Contains("blanc") || coul.Contains("white") || id.Contains("blanc") || nom.Contains("white") || nom.Contains("blanc");
                case "compact":
                    return boitier.EstCompact || boitier.hauteur <= 4.4f || id.Contains("mini") || id.Contains("sff") || id.Contains("compact");
                case "panoramique":
                    return boitier.EstPanoramique || id.Contains("pano") || id.Contains("vitre") || (boitier.modele != null && boitier.modele.Contains("panoramique"));
                case "silencieux":
                    return boitier.EstSilencieux || boitier.facadePleine || id.Contains("silence");
            }
            return true;
        }

        static string LibelleTheme(string theme)
        {
            switch ((theme ?? "").ToLowerInvariant())
            {
                case "blanc": return Tr.T("Boîtier blanc assorti à l'esthétique demandée");
                case "compact": return Tr.T("Format compact / mini-tour (boîtier réduit)");
                case "panoramique": return Tr.T("Boîtier vitré ou panoramique pour exposer le montage");
                case "silencieux": return Tr.T("Boîtier insonorisé à façade pleine");
                default: return Tr.T("Respecte le thème esthétique demandé");
            }
        }

        static string ConstruireCommentaire(CommandeClient cmd, BilanCommande b, Rapport r, Mesures m)
        {
            if (!b.reussie)
            {
                string premierManque = null;
                foreach (var c in b.criteres)
                    if (!c.rempli) { premierManque = c.texte; break; }
                if (!r.Pret)
                    return Tr.T("« Merci pour l'essai, mais le PC ne démarre pas encore correctement. Vérifie la compatibilité et les câbles ! »");
                if (cmd.budgetMax > 0 && r.prixTotal > cmd.budgetMax)
                    return Tr.T("« Belle machine, mais on dépasse mon budget de {0}. Peux-tu ajuster certaines pièces ? »", Tr.Prix(r.prixTotal - cmd.budgetMax));
                return Tr.T("« On y est presque ! Il manque encore un point clé du cahier des charges : {0}. »", premierManque ?? Tr.T("un critère"));
            }

            if (b.etoiles == 3)
            {
                if (b.margeBudget >= 150)
                    return Tr.T("« Travail magistral ! Livré avec {0} d'économie, un montage soigné et une qualité digne d'un atelier de référence. Je recommande à 100 % ! »", Tr.Prix(b.margeBudget));
                return Tr.T("« Bluffant ! Tout dépasse mes attentes : performances impeccables, finition exemplaire ({0} dB). C'est exactement le PC dont je rêvais ! »", Mathf.RoundToInt(m.bruitDb));
            }

            if (b.etoiles == 2)
                return Tr.T("« Très beau boulot ! Le PC répond parfaitement à ma demande et tourne à merveille. Quelques finitions ou économies auraient encore pu grappiller la troisième étoile. »");

            return Tr.T("« Contrat rempli ! Le PC respecte bien toutes mes exigences. Pense au rangement des câbles ou à optimiser silence et budget pour viser l'excellence. »");
        }

        // ------------------------------------------------------------ les 16 commandes clients

        static void Construire()
        {
            commandes = new List<CommandeClient>
            {
                // ================= PALIER 1 : DEBUTANT =================
                new CommandeClient
                {
                    id = "client-01-lucas",
                    palier = PalierCarriere.Debutant,
                    nomClient = "Lucas Martin",
                    metier = Tr.T("Étudiant en informatique"),
                    avatarTag = "livre",
                    titre = Tr.T("Premier PC polyvalent & jeu"),
                    histoire = Tr.T("« Je rentre en école d'informatique et j'aimerais enfin troquer mon vieux portable contre une vraie tour. Je veux pouvoir coder, lancer des jeux récents en 1080p et recevoir le PC avec son système déjà installé. »"),
                    budgetMax = 1750,
                    objectif = Objectif.Gamer,
                    scoreMin = 52,
                    ramMinGo = 16,
                    stockageMinTo = 1,
                    doitAvoirSysteme = true,
                    recompenseXp = 150,
                    recompenseBudget = 300,
                    indicePedagogique = Tr.T("Un processeur 6 cœurs moderne, un SSD NVMe de 1 To et une carte milieu de gamme 1080p suffisent. N'oublie pas d'allumer le PC et d'installer Windows ou Linux depuis l'écran !")
                },
                new CommandeClient
                {
                    id = "client-02-claire",
                    palier = PalierCarriere.Debutant,
                    nomClient = "Claire Moreau",
                    metier = Tr.T("Comptable en télétravail"),
                    avatarTag = "plante",
                    titre = Tr.T("Tour de bureau discrète et économe"),
                    histoire = Tr.T("« Mon PC reste allumé huit heures par jour dans le salon. Je veux une machine sobre en électricité, presque inaudible, prête à l'emploi avec un système installé, et capable d'un peu de jeu le week-end. »"),
                    budgetMax = 1850,
                    objectif = Objectif.Gamer,
                    scoreMin = 45,
                    bruitMaxDb = 36f,
                    consommationMaxW = 400,
                    doitAvoirSysteme = true,
                    recompenseXp = 160,
                    recompenseBudget = 320,
                    indicePedagogique = Tr.T("Un processeur 65 W, un boîtier silencieux, un ventirad discret et une carte graphique sobre gardent la prise sous 400 W et le bruit sous 36 dB.")
                },
                new CommandeClient
                {
                    id = "client-03-yanis",
                    palier = PalierCarriere.Debutant,
                    nomClient = "Yanis Benali",
                    metier = Tr.T("Joueur compétitif Esport"),
                    avatarTag = "manette",
                    titre = Tr.T("Poste Esport 1080p haute fréquence"),
                    histoire = Tr.T("« Je joue en tournoi amateur sur des FPS compétitifs où chaque milliseconde compte. Il me faut 32 Go de mémoire vive, un bon duo processeur/GPU et un écran 144 Hz minimum dans le budget ! »"),
                    budgetMax = 2250,
                    objectif = Objectif.Gamer,
                    scoreMin = 62,
                    ramMinGo = 32,
                    ecranRequis = true,
                    ecranHzMin = 144,
                    recompenseXp = 180,
                    recompenseBudget = 380,
                    indicePedagogique = Tr.T("En Esport 1080p, un processeur véloce couplé à un écran 144 Hz ou 180 Hz transforme la réactivité sans exploser le budget.")
                },
                new CommandeClient
                {
                    id = "client-04-ines",
                    palier = PalierCarriere.Debutant,
                    nomClient = "Inès Laurent",
                    metier = Tr.T("Développeuse web & IA junior"),
                    avatarTag = "ia",
                    titre = Tr.T("Première station d'IA locale"),
                    histoire = Tr.T("« Je veux exécuter des assistants de code open-source directement sur ma machine, sans abonnement cloud. Il me faut au moins 16 Go de mémoire vidéo, 32 Go de RAM et un SSD de 1 To pour mes premiers modèles. »"),
                    budgetMax = 2500,
                    objectif = Objectif.IA,
                    scoreMin = 38,
                    vramMinGo = 16,
                    ramMinGo = 32,
                    stockageMinTo = 1,
                    recompenseXp = 190,
                    recompenseBudget = 420,
                    indicePedagogique = Tr.T("En IA locale, la capacité de VRAM passe avant tout : une carte 16 Go (ou une RTX 3090 24 Go d'occasion) change radicalement la donne.")
                },

                // ================= PALIER 2 : CONFIRME =================
                new CommandeClient
                {
                    id = "client-05-thomas",
                    palier = PalierCarriere.Confirme,
                    nomClient = "Thomas Girard",
                    metier = Tr.T("Photographe & monteur vidéo"),
                    avatarTag = "image",
                    titre = Tr.T("Station créative 4 To bien refroidie"),
                    histoire = Tr.T("« Mes rushs 4K et catalogues RAW remplissent mes disques à vue d'œil. J'ai besoin d'au moins 4 To de stockage au total, d'un bon confort en jeu 1440p le soir et de températures maîtrisées lors de mes longs exports. »"),
                    budgetMax = 2950,
                    objectif = Objectif.Gamer,
                    scoreMin = 70,
                    ramMinGo = 32,
                    stockageMinTo = 4,
                    tempMaxC = 82f,
                    recompenseXp = 280,
                    recompenseBudget = 600,
                    indicePedagogique = Tr.T("Associer un SSD NVMe rapide pour le système à un second disque de grande capacité permet d'atteindre 4 To+ à coût maîtrisé.")
                },
                new CommandeClient
                {
                    id = "client-06-camille",
                    palier = PalierCarriere.Confirme,
                    nomClient = "Camille Petit",
                    metier = Tr.T("Streameuse & créatrice vidéo"),
                    avatarTag = "micro",
                    titre = Tr.T("PC vitrine blanc pour mon studio"),
                    histoire = Tr.T("« Mon PC est visible en arrière-plan sur toutes mes vidéos : je veux absolument un boîtier blanc épuré ! Côté puissance, il doit tenir 72 images/s en 1440p et embarquer 2 To de SSD pour mes captures. »"),
                    budgetMax = 3650,
                    objectif = Objectif.Gamer,
                    scoreMin = 74,
                    fps1440pMin = 72,
                    stockageMinTo = 2,
                    themeCouleur = "blanc",
                    recompenseXp = 310,
                    recompenseBudget = 680,
                    indicePedagogique = Tr.T("Choisis un boîtier blanc bien ventilé et marie-le à un processeur solide + carte graphique 16 Go pour atteindre aisément 72 FPS en 1440p.")
                },
                new CommandeClient
                {
                    id = "client-07-mehdi",
                    palier = PalierCarriere.Confirme,
                    nomClient = "Mehdi Kacem",
                    metier = Tr.T("Architecte d'intérieur"),
                    avatarTag = "boitier",
                    titre = Tr.T("Concentré de puissance compact"),
                    histoire = Tr.T("« Mon appartement est minuscule, impossible de poser une tour géante sur le bureau. Construis-moi une configuration au format compact qui reste fraîche et discrète malgré de belles performances en jeu et 3D. »"),
                    budgetMax = 3250,
                    objectif = Objectif.Gamer,
                    scoreMin = 68,
                    tempMaxC = 84f,
                    bruitMaxDb = 39f,
                    themeCouleur = "compact",
                    recompenseXp = 320,
                    recompenseBudget = 720,
                    indicePedagogique = Tr.T("Dans une mini-tour, chaque millimètre compte : vérifie la longueur maximale du GPU et opte pour un processeur au TDP raisonnable avec un bon flux d'air.")
                },
                new CommandeClient
                {
                    id = "client-08-sophie",
                    palier = PalierCarriere.Confirme,
                    nomClient = "Sophie Renaud",
                    metier = Tr.T("Ingénieure son & compositrice"),
                    avatarTag = "casque",
                    titre = Tr.T("PC de mastering quasi inaudible"),
                    histoire = Tr.T("« J'enregistre des voix et des instruments avec des micros à condensateur ultra-sensibles : le moindre souffle de ventilateur ruine une prise ! Je veux une machine sous 34 dB, fraîche, avec 2 To et son OS prêt. »"),
                    budgetMax = 3150,
                    objectif = Objectif.Gamer,
                    scoreMin = 66,
                    bruitMaxDb = 34f,
                    tempMaxC = 80f,
                    stockageMinTo = 2,
                    doitAvoirSysteme = true,
                    recompenseXp = 340,
                    recompenseBudget = 760,
                    indicePedagogique = Tr.T("Combine boîtier silencieux, alimentation Platinum, refroidissement discret et courbe ventilateurs « Silencieux » dans le BIOS pour descendre sous 34 dB.")
                },

                // ================= PALIER 3 : EXPERT =================
                new CommandeClient
                {
                    id = "client-09-antoine",
                    palier = PalierCarriere.Expert,
                    nomClient = "Antoine Lefèvre",
                    metier = Tr.T("Passionné AAA & Ray Tracing"),
                    avatarTag = "ecran",
                    titre = Tr.T("Expérience QHD / 4K haute fluidité"),
                    histoire = Tr.T("« Je veux redécouvrir les plus grands jeux d'aventure avec tous les curseurs à fond. Fournis-moi un PC musclé, un écran 144 Hz minimum, au moins 16 Go de VRAM et un refroidissement irréprochable. »"),
                    budgetMax = 4700,
                    objectif = Objectif.Gamer,
                    scoreMin = 82,
                    fps1440pMin = 82,
                    vramMinGo = 16,
                    tempMaxC = 80f,
                    ecranRequis = true,
                    ecranHzMin = 144,
                    recompenseXp = 480,
                    recompenseBudget = 1100,
                    indicePedagogique = Tr.T("Vise une carte graphique haut de gamme 16 Go+ associée à un processeur X3D pour éviter tout goulot d'étranglement et dépasser 82 FPS en 1440p.")
                },
                new CommandeClient
                {
                    id = "client-10-nadia",
                    palier = PalierCarriere.Expert,
                    nomClient = "Nadia Chérif",
                    metier = Tr.T("Chercheuse en IA & NLP"),
                    avatarTag = "robot",
                    titre = Tr.T("Station LLM 24 Go VRAM & 64 Go RAM"),
                    histoire = Tr.T("« J'expérimente des modèles 27B à 32B quantifiés et du fine-tuning LoRA en local. Il me faut impérativement 24 Go de VRAM minimum, 64 Go de mémoire vive, 2 To de stockage et un châssis bien refroidi. »"),
                    budgetMax = 4400,
                    objectif = Objectif.IA,
                    scoreMin = 68,
                    vramMinGo = 24,
                    ramMinGo = 64,
                    stockageMinTo = 2,
                    tempMaxC = 82f,
                    recompenseXp = 520,
                    recompenseBudget = 1200,
                    indicePedagogique = Tr.T("Une carte 24 Go de VRAM permet de loger un modèle moyen intégralement en mémoire vidéo, tandis que 64 Go de RAM sécurisent le chargement des jeux de données.")
                },
                new CommandeClient
                {
                    id = "client-11-julien",
                    palier = PalierCarriere.Expert,
                    nomClient = "Julien Faure",
                    metier = Tr.T("Ingénieur Green IT"),
                    avatarTag = "eclair",
                    titre = Tr.T("Champion d'efficience sous 450 W"),
                    histoire = Tr.T("« Je veux prouver à mes collègues qu'on peut avoir une excellente machine de jeu 1440p sans transformer le bureau en radiateur électrique. Moins de 450 W à la prise, discret et sous 78 °C ! »"),
                    budgetMax = 3500,
                    objectif = Objectif.Gamer,
                    scoreMin = 68,
                    consommationMaxW = 450,
                    bruitMaxDb = 36f,
                    tempMaxC = 78f,
                    ramMinGo = 32,
                    recompenseXp = 540,
                    recompenseBudget = 1250,
                    indicePedagogique = Tr.T("Un processeur 65 W (ou le mode Éco du BIOS), une alimentation 80 Plus Platinum et une carte graphique efficiente offrent un rendement par watt remarquable.")
                },
                new CommandeClient
                {
                    id = "client-12-lea",
                    palier = PalierCarriere.Expert,
                    nomClient = "Léa Mercier",
                    metier = Tr.T("Directrice artistique 3D"),
                    avatarTag = "fusee",
                    titre = Tr.T("Vitrine panoramique pour showroom"),
                    histoire = Tr.T("« Notre studio expose sa station de rendu temps réel en vitrine : il nous faut un boîtier panoramique spectaculaire, 64 Go de RAM, 4 To de stockage, un système prêt et un score jeu/3D d'au moins 84. »"),
                    budgetMax = 5500,
                    objectif = Objectif.Gamer,
                    scoreMin = 84,
                    ramMinGo = 64,
                    stockageMinTo = 4,
                    themeCouleur = "panoramique",
                    doitAvoirSysteme = true,
                    recompenseXp = 580,
                    recompenseBudget = 1350,
                    indicePedagogique = Tr.T("Les boîtiers vitrés ou panoramiques mettent en valeur un watercooling 360 mm et un GPU haut de gamme : soigne le câblage pour décrocher le bonus d'excellence !")
                },

                // ================= PALIER 4 : LEGENDE =================
                new CommandeClient
                {
                    id = "client-13-romain",
                    palier = PalierCarriere.Legende,
                    nomClient = "Romain Delacroix",
                    metier = Tr.T("Responsable laboratoire IA"),
                    avatarTag = "ia",
                    titre = Tr.T("Serveur local Dual-GPU 48 Go VRAM"),
                    histoire = Tr.T("« Nous déployons des modèles 70B en interne pour nos doctorants. Il nous faut absolument une architecture à deux cartes graphiques cumulant au moins 48 Go de VRAM, 64 Go de RAM et 4 To de stockage. »"),
                    budgetMax = 7500,
                    objectif = Objectif.IA,
                    scoreMin = 84,
                    dualGpuRequis = true,
                    vramMinGo = 48,
                    ramMinGo = 64,
                    stockageMinTo = 4,
                    recompenseXp = 780,
                    recompenseBudget = 1800,
                    indicePedagogique = Tr.T("Pense aux trois règles du Dual-GPU : carte mère x8/x8 (Creator/Extreme), grande tour assez haute et alimentation largement dimensionnée avec les deux câbles GPU branchés !")
                },
                new CommandeClient
                {
                    id = "client-14-elena",
                    palier = PalierCarriere.Legende,
                    nomClient = "Élena Kovacs",
                    metier = Tr.T("Testeuse matériel & Pro Gamer"),
                    avatarTag = "flamme",
                    titre = Tr.T("Machine ultime 4K Path Tracing"),
                    histoire = Tr.T("« Je veux le PC de référence de ma chaîne pour tester les jeux les plus exigeants en 4K Path Tracing : au moins 24 Go de VRAM, 96 FPS en 1440p, écran rapide inclus, système installé et températures sous 80 °C. »"),
                    budgetMax = 13500,
                    objectif = Objectif.Gamer,
                    scoreMin = 91,
                    fps1440pMin = 96,
                    vramMinGo = 24,
                    tempMaxC = 80f,
                    ecranRequis = true,
                    ecranHzMin = 144,
                    doitAvoirSysteme = true,
                    recompenseXp = 860,
                    recompenseBudget = 2100,
                    indicePedagogique = Tr.T("Associe un processeur X3D à une carte 24–32 Go de VRAM, un grand boîtier très aéré et un watercooling 360 ou 420 mm pour dompter la chaleur.")
                },
                new CommandeClient
                {
                    id = "client-15-marc",
                    palier = PalierCarriere.Legende,
                    nomClient = "Marc-Antoine Vasseur",
                    metier = Tr.T("Producteur cinéma 8K & IA"),
                    avatarTag = "diamant",
                    titre = Tr.T("Station silencieuse 128 Go & 8 To"),
                    histoire = Tr.T("« Dans notre salle d'étalonnage, nous manipulons des projets 8K et de la génération vidéo IA. Je demande 128 Go de RAM, 32 Go de VRAM minimum, 8 To de stockage total et un niveau sonore sous 39 dB. »"),
                    budgetMax = 11500,
                    objectif = Objectif.IA,
                    scoreMin = 88,
                    vramMinGo = 32,
                    ramMinGo = 128,
                    stockageMinTo = 8,
                    bruitMaxDb = 39f,
                    tempMaxC = 82f,
                    recompenseXp = 920,
                    recompenseBudget = 2300,
                    indicePedagogique = Tr.T("Une grande tour silencieuse, un watercooling 420 mm, une alimentation Platinum et un réglage BIOS « Silencieux » permettent d'allier 128 Go de RAM et calme olympien.")
                },
                new CommandeClient
                {
                    id = "client-16-aria",
                    palier = PalierCarriere.Legende,
                    nomClient = "Dr. Aria Chen",
                    metier = Tr.T("Directrice Recherche Modèles 70B+"),
                    avatarTag = "couronne",
                    titre = Tr.T("Supercalculateur de bureau Ultime"),
                    histoire = Tr.T("« C'est la commande de prestige de votre atelier : bâtissez-nous un monstre Dual-GPU avec au moins 64 Go de VRAM cumulée, 128 Go de RAM, 4 To de stockage rapide, prêt avec son système d'exploitation. »"),
                    budgetMax = 26000,
                    objectif = Objectif.IA,
                    scoreMin = 94,
                    dualGpuRequis = true,
                    vramMinGo = 64,
                    ramMinGo = 128,
                    stockageMinTo = 4,
                    tempMaxC = 84f,
                    doitAvoirSysteme = true,
                    recompenseXp = 1100,
                    recompenseBudget = 3000,
                    indicePedagogique = Tr.T("Deux cartes professionnelles 32 Go ou 48 Go sur une carte mère Creator, 128 Go de DDR5 et un bloc 1300–1600 W forment le sommet absolu de l'IA locale sur bureau.")
                }
            };
        }
    }
}
