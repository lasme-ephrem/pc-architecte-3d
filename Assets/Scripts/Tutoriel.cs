using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    public enum PhaseGuide { ChassisEnergie = 0, CoeurSilicium = 1, GraphiqueFinitions = 2, MaitriseV5 = 3 }

    // Guide interactif V5 « Masterclass » : 20 etapes concretes sur de vrais composants 2026,
    // avec resolution dynamique des noms du catalogue, cadrage camera automatique, astuces d'ingenieur,
    // mise en avant de la piece conseillee et decouverte des outils V5 (IR, RGB, Overclock, OS 2.0, Comprendre).
    public class Tutoriel : MonoBehaviour
    {
        public const int TotalEtapes = 20;

        public class EtapeGuide
        {
            public PhaseGuide phase;
            public string picto;
            public string titre;
            public string texte;
            public string astuce;
            public string pieceConseilleeId;     // ID catalogue reel (resolu dynamiquement : ne peut jamais se desynchroniser)
            public Emplacement? selection;       // emplacement a ouvrir dans le catalogue
            public AngleCamera? camera;          // cadrage 3D recommande a l'entree de l'etape
            public string libelleAction;         // bouton raccourci optionnel sur la carte du guide
            public Action actionRapide;
            public bool facultative;             // permet au joueur de passer une etape de decouverte V5 s'il le souhaite
            public Func<bool> rempli;
        }

        // References reelles 2026 conseillees par le guide (toutes verifiees par les tests automatiques).
        public static readonly string[] PiecesConseillees =
        {
            "boitier-pano-noir",
            "alim-1000-atx31",
            "cm-x870e",
            "cpu-9800x3d",
            "refroid-aio",
            "ram-32",
            "ssd-2-wd",
            "gpu-5070ti"
        };

        public bool Actif { get; private set; }
        public int Index { get; private set; }
        public int Nombre => pas.Count;
        public EtapeGuide Courante => Actif && Index >= 0 && Index < pas.Count ? pas[Index] : null;
        public string Titre => Courante != null ? Courante.titre : "";
        public string Texte => Courante != null ? Courante.texte : "";
        public string Astuce => Courante != null ? Courante.astuce : "";
        public string PieceConseilleeId => Courante != null ? Courante.pieceConseilleeId : null;
        public Emplacement? EmplacementCourant => Courante != null ? Courante.selection : null;
        public bool Reduit { get; private set; }
        public event Action Change;

        Atelier atelier;
        readonly List<EtapeGuide> pas = new List<EtapeGuide>();
        readonly HashSet<int> passees = new HashSet<int>();
        bool aVuDiagnostic, aVuThermique, aVuRgb, aVuOverclock;

        void Awake() => atelier = GetComponent<Atelier>();

        public static string NomPhase(PhaseGuide phase)
        {
            switch (phase)
            {
                case PhaseGuide.ChassisEnergie: return Tr.T("Phase 1/4 · Châssis & Énergie");
                case PhaseGuide.CoeurSilicium: return Tr.T("Phase 2/4 · Cœur Silicium");
                case PhaseGuide.GraphiqueFinitions: return Tr.T("Phase 3/4 · Graphique & Finitions");
                default: return Tr.T("Phase 4/4 · Maîtrise V5 & OS 2.0");
            }
        }

        public static Color CouleurPhase(PhaseGuide phase)
        {
            switch (phase)
            {
                case PhaseGuide.ChassisEnergie: return Palette.Accent;
                case PhaseGuide.CoeurSilicium: return Palette.OrAccent;
                case PhaseGuide.GraphiqueFinitions: return Palette.Valide;
                default: return Palette.AccentIA;
            }
        }

        // Resout le nom commercial exact d'une piece dans le catalogue vivant (zero desynchronisation possible).
        public static string NomPieceCatalogue(string id)
        {
            var p = Catalogue.Trouver(id);
            return p != null ? p.nom : id;
        }

        public void Commencer()
        {
            passees.Clear();
            aVuDiagnostic = aVuThermique = aVuRgb = aVuOverclock = false;
            Reduit = false;
            Construire();
            Actif = true;
            Index = 0;
            Entrer();
            Change?.Invoke();
        }

        // Reecrit les consignes dans la langue en cours, sans perdre l'etape ni les jalons V5 deja vus.
        public void Retraduire()
        {
            if (!Actif) return;
            int etape = Index;
            Construire();
            Index = Mathf.Min(etape, Mathf.Max(0, pas.Count - 1));
            Change?.Invoke();
        }

        public void Arreter()
        {
            if (!Actif) return;
            Actif = false;
            Sauvegardes.Reglages.tutorielVu = true;
            Sauvegardes.EnregistrerReglages();
            Change?.Invoke();
        }

        public void PasserEtape()
        {
            if (!Actif || Index >= pas.Count) return;
            passees.Add(Index);
            VerifierAvancement();
        }

        public void RevenirEtape()
        {
            if (!Actif || Index <= 0) return;
            Index--;
            passees.Remove(Index);
            Entrer();
            Change?.Invoke();
        }

        public void BasculerReduit()
        {
            Reduit = !Reduit;
            Change?.Invoke();
        }

        public void SignalerDiagnosticConsulte()
        {
            if (!Actif || aVuDiagnostic) return;
            aVuDiagnostic = true;
            VerifierAvancement();
        }

        void Update()
        {
            if (!Actif || atelier == null || atelier.Etat != EtatJeu.Atelier) return;
            if (atelier.Thermique != null && atelier.Thermique.Actif) aVuThermique = true;
            if (atelier.OutilOuvert == Outil.StudioRgb) aVuRgb = true;
            if (atelier.OutilOuvert == Outil.Overclock) aVuOverclock = true;
            VerifierAvancement();
        }

        public void VerifierAvancement()
        {
            if (!Actif || pas.Count == 0) return;
            bool avance = false;
            while (Index < pas.Count && (passees.Contains(Index) || pas[Index].rempli()))
            {
                Index++;
                avance = true;
            }
            if (!avance) return;
            if (Index >= pas.Count)
            {
                Arreter();
                Succes.Debloquer("diplome-guide", atelier);
                var sons = atelier != null ? atelier.Sons : null;
                if (sons) sons.Jouer(Sons.Type.CarriereFanfare);
                atelier?.Dire(Tr.T("Guide Masterclass terminé ! Essaie maintenant le Mode Carrière, les 30 Défis, la Galerie 2026 ou Mon Setup."), Niveau.Ok);
                return;
            }
            var sonsEtape = atelier != null ? atelier.Sons : null;
            if (sonsEtape) sonsEtape.Jouer(Sons.Type.Selection);
            Entrer();
            Change?.Invoke();
        }

        void Entrer()
        {
            if (Index < 0 || Index >= pas.Count || atelier == null) return;
            var e = pas[Index];
            if (e.selection.HasValue && !atelier.Comprendre.Actif)
                atelier.Selectionner(e.selection.Value);
            if (e.camera.HasValue && atelier.Orbite != null && !atelier.Comprendre.Actif)
                atelier.Orbite.AllerPreset(e.camera.Value);
        }

        // Construit la liste des 20 etapes. Utilisable aussi hors PlayMode (tests unitaires) avec atelier == null.
        public List<EtapeGuide> ConstruireListe(Configuration config, Atelier hote)
        {
            var liste = new List<EtapeGuide>();
            var c = config;
            bool Monte(Emplacement e) => c != null && c.Obtenir(e) != null;

            string boitierNom = NomPieceCatalogue("boitier-pano-noir");
            string alimNom = NomPieceCatalogue("alim-1000-atx31");
            string cmNom = NomPieceCatalogue("cm-x870e");
            string cpuNom = NomPieceCatalogue("cpu-9800x3d");
            string refroidNom = NomPieceCatalogue("refroid-aio");
            string ramNom = NomPieceCatalogue("ram-32");
            string ssdNom = NomPieceCatalogue("ssd-2-wd");
            string gpuNom = NomPieceCatalogue("gpu-5070ti");

            void P(PhaseGuide phase, string picto, string titre, string texte, string astuce,
                Emplacement? selection, string pieceId, AngleCamera? camera, Func<bool> rempli,
                bool facultative = false, string libelleAction = null, Action actionRapide = null)
            {
                liste.Add(new EtapeGuide
                {
                    phase = phase,
                    picto = picto,
                    titre = titre,
                    texte = texte,
                    astuce = astuce,
                    selection = selection,
                    pieceConseilleeId = pieceId,
                    camera = camera,
                    rempli = rempli,
                    facultative = facultative,
                    libelleAction = libelleAction,
                    actionRapide = actionRapide
                });
            }

            Action ActionPiece(Emplacement e, string id) => () =>
            {
                if (hote == null) return;
                VueMontage.PreparerCataloguePourGuide(e, id);
                hote.Selectionner(e);
            };

            // ==================== PHASE 1 : CHASSIS & ENERGIE ====================
            P(PhaseGuide.ChassisEnergie, "boitier",
                Tr.T("Choisir le boîtier"),
                Tr.T("Tout commence par le châssis. Dans le catalogue à droite, installe le « {0} » (mis en avant en doré) ou un autre boîtier compatible, par clic sur « Installer » ou en le glissant sur l'établi.", boitierNom),
                Tr.T("Le boîtier dicte la longueur maximale de carte graphique, la taille de radiateur AIO (240 à 420 mm) et le flux d'air. Utilise les filtres Panoramique, Blanc ou Compact et le tiroir Inspecter."),
                Emplacement.Boitier, "boitier-pano-noir", AngleCamera.TroisQuarts,
                () => Monte(Emplacement.Boitier), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.Boitier, "boitier-pano-noir"));

            P(PhaseGuide.ChassisEnergie, "alimentation",
                Tr.T("L'alimentation ATX 3.1"),
                Tr.T("Place le bloc d'alimentation au bas du boîtier. Nous conseillons la « {0} » (certifiée Gold et prête 12V-2x6), ou tout bloc de 750 W minimum.", alimNom),
                Tr.T("Prévois 25 à 35 % de marge au-dessus de la charge estimée : une alimentation atteint son rendement maximal vers 50-60 % de charge et encaisse les pics transitoires des GPU modernes."),
                Emplacement.Alimentation, "alim-1000-atx31", AngleCamera.TroisQuarts,
                () => Monte(Emplacement.Alimentation), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.Alimentation, "alim-1000-atx31"));

            P(PhaseGuide.ChassisEnergie, "carte-mere",
                Tr.T("La carte mère"),
                Tr.T("Installe la carte mère qui relie tous les bus (PCIe 5.0, DDR5, M.2, VRM). Choisis la « {0} » (socket AM5) ou une carte mère compatible avec ton boîtier.", cmNom),
                Tr.T("Le format (ATX ou mATX) doit entrer dans le boîtier, et le socket (AM5 pour AMD Ryzen 7000/9000, LGA1851 pour Intel Core Ultra 200) détermine les processeurs compatibles."),
                Emplacement.CarteMere, "cm-x870e", AngleCamera.FaceVitre,
                () => Monte(Emplacement.CarteMere), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.CarteMere, "cm-x870e"));

            // ==================== PHASE 2 : COEUR SILICIUM ====================
            P(PhaseGuide.CoeurSilicium, "processeur",
                Tr.T("Le processeur"),
                Tr.T("Pose le processeur dans le socket. Le « {0} » excelle en jeu grâce à son cache 3D V-Cache. Clique « Inspecter » sur une carte pour prévisualiser l'impact ΔScore, ΔFPS et ΔWatts avant d'installer.", cpuNom),
                Tr.T("Les processeurs d'un autre socket affichent en rouge pourquoi ils ne rentrent pas. Le filtre « Compatibles » masque automatiquement les pièces incompatibles."),
                Emplacement.Processeur, "cpu-9800x3d", AngleCamera.ZoomCpuRam,
                () => Monte(Emplacement.Processeur), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.Processeur, "cpu-9800x3d"));

            P(PhaseGuide.CoeurSilicium, "valide",
                Tr.T("Verrouiller le levier du socket"),
                Tr.T("Le processeur est posé mais pas encore en contact électrique : clique l'étiquette verte « Levier socket » sur le socket 3D, ou la ligne verte sous Processeur à gauche."),
                Tr.T("En vrai montage, on aligne le triangle doré du CPU avec le repère du socket sans jamais forcer, puis le levier ZIF assure la pression uniforme sur les broches."),
                null, null, AngleCamera.ZoomCpuRam,
                () => c != null && c.Faite(Finition.LevierSocket));

            P(PhaseGuide.CoeurSilicium, "thermique",
                Tr.T("Appliquer la pâte thermique"),
                Tr.T("Dépose la noisette de pâte thermique sur le capot du processeur avant de monter le refroidisseur (étiquette verte sur le CPU ou ligne verte à gauche)."),
                Tr.T("La pâte comble les micro-aspérités entre le métal du CPU et la semelle du refroidisseur. Si tu l'oublies, le PC atteint 100 °C et coupe en sécurité quelques secondes après l'allumage !"),
                null, null, AngleCamera.ZoomCpuRam,
                () => c != null && c.Faite(Finition.PateThermique));

            P(PhaseGuide.CoeurSilicium, "refroidissement",
                Tr.T("Le refroidissement"),
                Tr.T("Monte un refroidisseur capable de dissiper au moins le TDP du processeur. L'« {0} » (watercooling 360 mm) garde le CPU frais et silencieux même en charge.", refroidNom),
                Tr.T("Observe la noisette de pâte thermique s'étaler à la pose. Vérifie que la hauteur d'un ventirad ou la longueur du radiateur AIO (240/360/420 mm) passe dans ton boîtier."),
                Emplacement.Refroidissement, "refroid-aio", AngleCamera.ZoomCpuRam,
                () => Monte(Emplacement.Refroidissement), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.Refroidissement, "refroid-aio"));

            P(PhaseGuide.CoeurSilicium, "memoire",
                Tr.T("La mémoire vive DDR5 et ses clips"),
                Tr.T("Installe la mémoire vive — par exemple « {0} » — puis referme ses clips de verrouillage (étiquette verte en 3D ou à gauche).", ramNom),
                Tr.T("Deux barrettes en Dual-Channel (slots A2 et B2) doublent la bande passante mémoire. 32 Go DDR5-6000 CL30 est l'équilibre idéal en jeu, 64 à 128 Go pour l'IA locale et la création."),
                Emplacement.Memoire, "ram-32", AngleCamera.ZoomCpuRam,
                () => Monte(Emplacement.Memoire) && c.Faite(Finition.ClipsMemoire), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.Memoire, "ram-32"));

            P(PhaseGuide.CoeurSilicium, "stockage",
                Tr.T("Le SSD NVMe M.2 et sa vis"),
                Tr.T("Glisse un SSD NVMe directement sur la carte mère — par exemple « {0} » — puis fixe sa vis M.2.", ssdNom),
                Tr.T("Un SSD NVMe PCIe 4.0 ou 5.0 atteint 7 000 à 14 500 Mo/s (contre 550 Mo/s en SATA), accélérant le démarrage de l'OS, le chargement DirectStorage des jeux et des modèles d'IA."),
                Emplacement.Stockage, "ssd-2-wd", AngleCamera.FaceVitre,
                () => Monte(Emplacement.Stockage) && c.Faite(Finition.VisStockage), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.Stockage, "ssd-2-wd"));

            // ==================== PHASE 3 : GRAPHIQUE & FINITIONS ====================
            P(PhaseGuide.GraphiqueFinitions, "carte-graphique",
                Tr.T("La carte graphique et sa fixation"),
                Tr.T("Installe la pièce maîtresse pour le jeu et l'IA : la « {0} » (16 Go GDDR7) ou toute carte compatible, puis visse son équerre sur le châssis.", gpuNom),
                Tr.T("En 1440p/4K et en Ray Tracing, le GPU porte l'essentiel du calcul. Regarde le ratio « pts/100€ » sur chaque fiche et la longueur en millimètres pour éviter tout blocage."),
                Emplacement.CarteGraphique, "gpu-5070ti", AngleCamera.ZoomGpu,
                () => Monte(Emplacement.CarteGraphique) && c.Faite(Finition.VisCarteGraphique), false,
                Tr.T("Trouver la pièce"), ActionPiece(Emplacement.CarteGraphique, "gpu-5070ti"));

            P(PhaseGuide.GraphiqueFinitions, "eclair",
                Tr.T("Brancher tous les câbles essentiels"),
                Tr.T("Branche chaque câble d'alimentation et de ventilation surligné en vert : 24 broches (carte mère), 8 broches (CPU), 12V-2x6 / PCIe (GPU) et ventilateurs."),
                Tr.T("Oublier le câble CPU 8 broches provoque un écran noir avec ventilateurs qui tournent ; oublier le 24 broches coupe toute mise sous tension. Tu peux cliquer les étiquettes vertes en 3D ou à gauche."),
                null, null, AngleCamera.FaceVitre,
                () => c != null && c.FinitionsRestantes == 0);

            P(PhaseGuide.GraphiqueFinitions, "valide",
                Tr.T("Ranger les câbles (Cable management)"),
                Tr.T("Clique le geste vert « Ranger les câbles derrière le plateau » (à gauche ou sur la vue 3D) pour nettoyer l'intérieur du boîtier."),
                Tr.T("Des câbles rangés derrière le plateau libèrent le flux d'air entre l'avant et le GPU, abaissent légèrement les températures et débloquent le succès « Travail propre »."),
                null, null, AngleCamera.ArriereCables,
                () => c != null && (!c.Concerne(Finition.RangerCables) || c.Faite(Finition.RangerCables)), true);

            P(PhaseGuide.GraphiqueFinitions, "goulot",
                Tr.T("Contrôler le Diagnostic et le Goulot"),
                Tr.T("Vérifie en bas de l'écran que ton PC affiche « Montage vérifié », puis consulte les onglets Goulot, Jeux & Créatif, Thermique et Énergie & TCO."),
                Tr.T("L'onglet Goulot mesure l'équilibre réel CPU/GPU, détecte un éventuel bridage RAM/PCIe ou thermique, et propose des optimisations en 1 clic avec leur gain exact en points et en euros."),
                null, null, AngleCamera.TroisQuarts,
                () => c != null && Diagnostic.Analyser(c).Pret && aVuDiagnostic, true,
                Tr.T("Valider le diagnostic"), () => { aVuDiagnostic = true; VerifierAvancement(); });

            // ==================== PHASE 4 : MAITRISE V5 & OS 2.0 ====================
            P(PhaseGuide.MaitriseV5, "thermique",
                Tr.T("Observer la Vision Thermique IR (T)"),
                Tr.T("Active le bouton « IR » dans la barre caméra au-dessus du PC (ou appuie sur T) pour visualiser la carte de chaleur infrarouge 3D et les lignes de flux d'air."),
                Tr.T("En mode FLIR, chaque composant affiche sa température simulée en charge : bleu frais (30-45 °C), ambre soutenu (60-75 °C), rouge critique (85 °C+). Appuie de nouveau sur T pour revenir à la vue studio."),
                null, null, AngleCamera.TroisQuarts,
                () => aVuThermique || (hote != null && hote.Thermique != null && hote.Thermique.Actif), true,
                Tr.T("Activer Vision IR (T)"), () => { if (hote != null && hote.Thermique != null) { hote.Thermique.Activer(true); aVuThermique = true; VerifierAvancement(); } });

            P(PhaseGuide.MaitriseV5, "rgb",
                Tr.T("Personnaliser le Studio RGB & Vitre (G)"),
                Tr.T("Ouvre le Studio Esthétique avec le bouton « RGB » (ou la touche G) pour tester un preset lumineux (Cyber Menthe, Glacier Blanc, Spectre Thermique…) ou l'état de la vitre."),
                Tr.T("Le mode « Spectre Thermique » fait varier automatiquement l'éclairage de tes ventilateurs selon la température réelle du processeur et de la carte graphique."),
                null, null, AngleCamera.TroisQuarts,
                () => aVuRgb || (hote != null && hote.OutilOuvert == Outil.StudioRgb), true,
                Tr.T("Ouvrir Studio RGB (G)"), () => { if (hote != null) { if (hote.Thermique != null && hote.Thermique.Actif) hote.Thermique.Activer(false); hote.Ouvrir(Outil.StudioRgb); aVuRgb = true; VerifierAvancement(); } });

            P(PhaseGuide.MaitriseV5, "overclock",
                Tr.T("Découvrir l'Overclocking & Undervolting (O)"),
                Tr.T("Ouvre le Laboratoire « Overclock » dans la barre d'outils en bas (ou touche O) pour voir la qualité du silicium, tester l'Undervolt silencieux ou lancer le Stress Test 20 s."),
                Tr.T("Un léger undervolt (-20 à -30 mV CPU, 85 % limite GPU) réduit la chaleur et le bruit sans perdre d'images par seconde : la puissance varie avec le carré de la tension !"),
                null, null, null,
                () => aVuOverclock || (hote != null && hote.OutilOuvert == Outil.Overclock), true,
                Tr.T("Ouvrir Labo OC (O)"), () => { if (hote != null) { hote.Ouvrir(Outil.Overclock); aVuOverclock = true; VerifierAvancement(); } });

            P(PhaseGuide.MaitriseV5, "allumer",
                Tr.T("Allumer le PC (POST & démarrage)"),
                Tr.T("Le moment de vérité ! Ferme toute fenêtre ouverte si besoin, puis clique le bouton « Allumer » tout en haut à droite et observe la séquence de démarrage (POST)."),
                Tr.T("Le PC vérifie dans l'ordre : tensions d'alimentation, CPU, mémoire vive (et profil EXPO/XMP), carte graphique, refroidissement puis SSD de démarrage."),
                null, null, AngleCamera.TroisQuarts,
                () => hote != null && (hote.Banc.Etat == EtatBanc.Bureau || hote.Banc.Etat == EtatBanc.Test || hote.Banc.Etat == EtatBanc.Resultats), false,
                Tr.T("Allumer maintenant"), () =>
                {
                    if (hote == null) return;
                    if (hote.OutilOuvert != Outil.Aucun) hote.Ouvrir(Outil.Aucun);
                    if (hote.Thermique != null && hote.Thermique.Actif) hote.Thermique.Activer(false);
                    hote.Banc.Allumer();
                });

            P(PhaseGuide.MaitriseV5, "graphique",
                Tr.T("Lancer le banc d'essai"),
                Tr.T("Ton PC a démarré sans erreur ! Dans la fenêtre du banc d'essai, clique « Lancer le test de performance » pour mesurer CPU, SSD et FPS/IA sous charge."),
                Tr.T("Le banc détecte en direct une alimentation sous-dimensionnée (coupure de sécurité), un thermal throttling CPU ou une instabilité d'overclocking."),
                null, null, null,
                () => hote != null && hote.Banc.Etat == EtatBanc.Resultats);

            P(PhaseGuide.MaitriseV5, "ecran",
                Tr.T("Installer l'OS Virtuel 2.0 & explorer le bureau"),
                Tr.T("Ton SSD est vierge : clique « Écran » en haut à droite (ou « Voir l'écran » sur le banc), installe Windows 11, Linux ou les deux, puis profite des 10 applis du bureau (Pilotes, Moniteur live, 12 Jeux, IA Locale, SpeedTest…)."),
                Tr.T("Dans l'app « Matériel », installe tes pilotes graphiques et chipset pour débloquer le succès « À jour », et personnalise le fond d'écran dans l'app « Bureau » ! Reviens à l'atelier pour la dernière étape."),
                null, null, null,
                () => c != null && c.Systeme.Length > 0);

            P(PhaseGuide.MaitriseV5, "livre",
                Tr.T("Comprendre ce qui circule dans ton PC"),
                Tr.T("Dernière étape : clique « Comprendre » dans la barre du haut (ou appuie sur 2) pour voir les flux de données animés en 3D sur 16 scénarios et cliquer les pièces pour ouvrir leur intérieur."),
                Tr.T("Une fois le guide terminé, teste tes talents dans le Mode Carrière (16 clients), les 30 Défis, l'Académie (examen 15 questions) et aménage ta pièce dans Mon Setup !"),
                null, null, null,
                () => hote != null && hote.Comprendre.Actif, false,
                Tr.T("Passer en mode Comprendre"), () => { if (hote != null) { if (hote.OutilOuvert != Outil.Aucun) hote.Ouvrir(Outil.Aucun); hote.Comprendre.Activer(true); } });

            return liste;
        }

        void Construire()
        {
            pas.Clear();
            pas.AddRange(ConstruireListe(atelier != null ? atelier.Config : null, atelier));
        }

        // Carte interactive V5 du guide, affichee proprement sous la barre camera en haut de la vue 3D.
        public void Remplir(VisualElement panneau)
        {
            panneau.Clear();
            var e = Courante;
            if (e == null) return;

            Color accent = CouleurPhase(e.phase);
            panneau.style.borderLeftWidth = 4;
            panneau.style.borderLeftColor = accent;
            Ui.Remplissage(panneau, 14, 10);

            // Ligne 1 : phase + compteur + jauge + controles (Retour / Passer / Reduire / Quitter)
            var enTete = Ui.Ligne();
            enTete.style.alignItems = Align.Center;
            enTete.style.flexWrap = Wrap.NoWrap;

            var pillPhase = Ui.Pilule(NomPhase(e.phase), accent, e.picto);
            pillPhase.style.marginRight = 8;
            pillPhase.style.flexShrink = 0;
            enTete.Add(pillPhase);

            var compteur = Ui.Texte(Tr.T("Étape {0} / {1}", Index + 1, Nombre), 13, Palette.Texte, true);
            compteur.style.marginRight = 10;
            compteur.style.flexShrink = 0;
            enTete.Add(compteur);

            var jauge = Ui.BarreJauge((Index + 1f) / Mathf.Max(1, Nombre), accent, Palette.Valide, 6);
            jauge.style.flexGrow = 1;
            jauge.style.minWidth = 60;
            jauge.style.marginRight = 10;
            enTete.Add(jauge);

            if (Index > 0)
            {
                var prev = Ui.PetitBouton("←", RevenirEtape);
                prev.tooltip = Tr.T("Étape précédente");
                Ui.Remplissage(prev, 7, 3);
                prev.style.marginRight = 4;
                enTete.Add(prev);
            }
            if (e.facultative)
            {
                var passer = Ui.PetitBouton(Tr.T("Passer"), PasserEtape);
                Ui.Remplissage(passer, 8, 3);
                passer.style.marginRight = 4;
                enTete.Add(passer);
            }
            var reduire = Ui.PetitBouton(Reduit ? Tr.T("Déplier") : Tr.T("Réduire"), BasculerReduit);
            Ui.Remplissage(reduire, 8, 3);
            reduire.style.marginRight = 4;
            enTete.Add(reduire);

            var quitter = Ui.PetitBouton(Tr.T("Quitter"), Arreter);
            Ui.Remplissage(quitter, 8, 3);
            enTete.Add(quitter);
            panneau.Add(enTete);

            if (Reduit)
            {
                var ligneReduite = Ui.Ligne();
                ligneReduite.style.marginTop = 5;
                ligneReduite.Add(Ui.Texte(e.titre, 14, Palette.Texte, true));
                panneau.Add(ligneReduite);
                return;
            }

            // Ligne 2 : titre + bouton d'action rapide (si present)
            var ligneTitre = Ui.Ligne();
            ligneTitre.style.marginTop = 7;
            ligneTitre.style.alignItems = Align.Center;
            var titreLbl = Ui.SansTroncature(Ui.Paragraphe(e.titre, 16, Palette.Texte, true));
            titreLbl.style.flexGrow = 1;
            titreLbl.style.flexBasis = 0;
            ligneTitre.Add(titreLbl);

            if (!string.IsNullOrEmpty(e.libelleAction) && e.actionRapide != null)
            {
                var btnAction = Ui.PetitBouton(e.libelleAction, e.actionRapide, true);
                btnAction.style.marginLeft = 10;
                btnAction.style.flexShrink = 0;
                Ui.Remplissage(btnAction, 10, 4);
                ligneTitre.Add(btnAction);
            }
            panneau.Add(ligneTitre);

            // Ligne 3 : consigne principale
            var consigne = Ui.SansTroncature(Ui.Paragraphe(e.texte, 13, Palette.Alpha(Palette.Texte, 0.94f)));
            consigne.style.marginTop = 4;
            panneau.Add(consigne);

            // Ligne 4 : encart Astuce d'ingenieur
            if (!string.IsNullOrEmpty(e.astuce))
            {
                var blocAstuce = new VisualElement();
                blocAstuce.style.marginTop = 7;
                blocAstuce.style.backgroundColor = Ui.FondRail;
                blocAstuce.style.borderLeftWidth = 3;
                blocAstuce.style.borderLeftColor = accent;
                Ui.Remplissage(blocAstuce, 9, 5);
                Ui.Arrondir(blocAstuce, 6);
                var astuceLbl = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Astuce d'ingénieur : ") + e.astuce, 12, Palette.TexteDoux));
                blocAstuce.Add(astuceLbl);
                panneau.Add(blocAstuce);
            }
        }
    }
}
