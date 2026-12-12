using System.Linq;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Chef d'orchestre : garde la configuration, construit le decor et les pieces 3D,
    // et gere les gestes de la souris dans la vue 3D (choisir, glisser une piece, faire une finition).
    public class Atelier : MonoBehaviour
    {
        [SerializeField] Material matiereBase;
        [SerializeField] Material matiereLumineuse;

        public Configuration Config { get; } = new Configuration();
        public Emplacement Selection { get; private set; } = Emplacement.Boitier;
        public event Action SelectionChangee;
        public Comprendre Comprendre { get; private set; }
        public Banc Banc { get; private set; }
        public Tutoriel Tutoriel { get; private set; }
        public Historique Historique { get; private set; }
        public VueEclatee Eclatee { get; private set; }
        public ModePhoto Photo { get; private set; }
        public PanneMystere Panne { get; private set; }
        public MiseANiveau Annees { get; private set; }
        public Reconnaissance Reconnaissance { get; private set; }
        public CameraOrbite Orbite => orbite;
        public Sons Sons => sons;
        public PieceSetup Salle { get; private set; }
        public Outil OutilOuvert { get; private set; }
        public event Action InterfaceChange;   // une vue de l'interface doit etre redessinee
        public string FichePhoto { get; private set; }     // nom de la fiche en cours de photo (null sinon)
        public event Action PhotoChange;
        public EtatJeu Etat { get; private set; } = EtatJeu.Titre;
        public event Action EtatChange;
        public event Action<string, Niveau> Message;   // phrase courte a montrer au joueur
        public Piece PieceGlissee { get; private set; }
        public Defi DefiCourant { get; private set; }
        int prixDepartDefi;
        bool testReussiDefi;

        // L'ecran de l'atelier, utilise tant que le joueur n'en a pas choisi un.
        public static readonly Piece EcranPrete = new Piece { id = "ecran-atelier", nom = "Vieil écran de l'atelier", emplacement = Emplacement.Ecran,
            pouces = 24, definition = "1080p", hertz = 60, teinte = Palette.Graphite };

        Transform racinePieces, racineReperes, racineFinitions, racineFantome, racineVitre;
        bool vitrePosee;
        Sons sons;
        Camera cam;
        CameraOrbite orbite;
        Vector2 appui;
        bool appuiValide;
        GameObject fantome;
        Vector3 centreFantome;

        void Awake()
        {
            controle = ControleVisuel.Demande;
            if (controle) ControleVisuel.Parametrer();
            else Sauvegardes.Charger();
            Formes.Initialiser(matiereBase, matiereLumineuse);
            Decor.Construire(transform);
            racinePieces = Formes.Groupe(transform, "Pieces", Vector3.zero).transform;
            racineFinitions = Formes.Groupe(transform, "Finitions", Vector3.zero).transform;
            racineReperes = Formes.Groupe(transform, "Reperes", Vector3.zero).transform;
            racineFantome = Formes.Groupe(transform, "Piece glissee", Vector3.zero).transform;
            racineVitre = Formes.Groupe(transform, "Vitre", Vector3.zero).transform;
            gameObject.AddComponent<Ambiance>();
            sons = GetComponent<Sons>();
            Comprendre = gameObject.AddComponent<Comprendre>();
            Comprendre.Change += ReconstruireReperes;
            Banc = gameObject.AddComponent<Banc>();
            Tutoriel = gameObject.AddComponent<Tutoriel>();
            Historique = gameObject.AddComponent<Historique>();
            Eclatee = gameObject.AddComponent<VueEclatee>();
            Eclatee.Lier(racinePieces, racineFinitions, racineVitre);
            Photo = gameObject.AddComponent<ModePhoto>();
            Panne = gameObject.AddComponent<PanneMystere>();
            Annees = gameObject.AddComponent<MiseANiveau>();
            Reconnaissance = gameObject.AddComponent<Reconnaissance>();
            gameObject.AddComponent<Vignettes>();
            Salle = gameObject.AddComponent<PieceSetup>();
            gameObject.AddComponent<Pointeur>();
            Eclatee.Change += ReconstruireReperes;
            Photo.Change += ReconstruireReperes;
            Panne.Change += ReconstruireReperes;
            Reconnaissance.Change += ReconstruireReperes;
            // Les reglages du BIOS font partie du montage garde.
            Config.BiosChange += () => { if (DefiCourant == null && !controle && !chargement) Sauvegardes.EnregistrerEnCours(Config); };
            Config.SystemeChange += () => { if (DefiCourant == null && !controle && !chargement) Sauvegardes.EnregistrerEnCours(Config); };
            gameObject.AddComponent<FluxAir>();
            EtatChange += ReconstruireReperes;
            cam = Camera.main;
            orbite = cam != null ? cam.GetComponent<CameraOrbite>() : null;
            if (orbite)
            {
                orbite.cible = new Vector3(0.38f, 1.15f, 0f);
                orbite.orbiteAuto = true;
                orbite.Viser(29, 9, 11.2f);
                orbite.Sauter();
            }
            if (sons) sons.AppliquerVolumes();
            // Le dernier montage sert de decor a l'ecran titre. Rien n'est enregistre pendant sa relecture :
            // sinon le montage, encore vide a ce moment, ecraserait celui du disque (defaut de la version 2.0).
            chargement = true;
            if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
            chargement = false;
            // Le montage en cours est garde a chaque changement.
            // (sauf pendant un defi, dont le montage ne doit pas ecraser celui du joueur)
            Config.Changee += _ => { if (DefiCourant == null && !controle && !chargement) Sauvegardes.EnregistrerEnCours(Config); };
            Config.Changee += _ => { testReussiDefi = false; if (!controle && !chargement) Succes.VerifierMontage(this); };
            Config.BiosChange += () => testReussiDefi = false;
            Config.Changee += SurChangement;
            Reconstruire(null);
            Debug.Log("PC Architecte " + Application.version + " : atelier pret.");
            if (controle) StartCoroutine(ControleVisuel.Executer(this, cam));
        }

        bool controle;
        bool chargement;

        public void AllerA(EtatJeu etat)
        {
            if (Etat == etat) return;
            AnnulerGlisser();
            // Quitter un defi pour les menus rend au joueur son propre montage.
            if (DefiCourant != null && (etat == EtatJeu.Titre || etat == EtatJeu.Defis))
            {
                DefiCourant = null;
                Banc.Eteindre();
                Comprendre.Activer(false);
                if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
                else Reinitialiser();
            }
            bool changeVitrine = Etat == EtatJeu.Titre || etat == EtatJeu.Titre;
            Etat = etat;
            if (changeVitrine) Reconstruire(null);
            Time.timeScale = etat == EtatJeu.Pause ? 0f : 1f;
            // Les menus se montrent devant un atelier au repos.
            if (etat == EtatJeu.Titre || etat == EtatJeu.Defis)
            {
                Comprendre.Activer(false);
                Banc.Eteindre();
                Tutoriel.Arreter();
                ArreterActivites();
                Historique.Vider();
            }
            if (orbite)
            {
                if (orbite.orbiteAuto && etat != EtatJeu.Titre) orbite.VueDeFace();
                orbite.orbiteAuto = etat == EtatJeu.Titre;
            }
            if (sons) sons.Jouer(Sons.Type.Selection);
            EtatChange?.Invoke();
        }

        void OnDestroy() => Time.timeScale = 1f;

        // ------------------------------------------------------------ outils et activites

        // Une activite guidee occupe l'atelier : une seule a la fois.
        public bool ActiviteEnCours => DefiCourant != null || Tutoriel.Actif || Panne.Actif || Annees.Actif || Reconnaissance.Actif;

        void ArreterActivites()
        {
            Panne.Arreter();
            Annees.Arreter();
            Reconnaissance.Arreter();
            Eclatee.Quitter();
            Photo.Quitter();
            OutilOuvert = Outil.Aucun;
        }

        // Ouvre un outil du panneau central (ou le ferme s'il l'etait deja).
        public void Ouvrir(Outil o)
        {
            bool ouvert = OutilOuvert != Outil.Aucun;
            OutilOuvert = OutilOuvert == o ? Outil.Aucun : o;
            if (sons && OutilOuvert != Outil.Aucun) sons.Jouer(Sons.Type.Ouvrir);
            else if (sons && ouvert) sons.Jouer(Sons.Type.Fermer);
            InterfaceChange?.Invoke();
        }

        public void RafraichirInterface() => InterfaceChange?.Invoke();

        // Le PC a demarre : on peut s'asseoir devant son ecran.
        public bool EcranDisponible => Banc.Etat == EtatBanc.Bureau || Banc.Etat == EtatBanc.Test || Banc.Etat == EtatBanc.Resultats;

        public void OuvrirEcran()
        {
            if (!EcranDisponible) return;
            OutilOuvert = Outil.Aucun;
            AllerA(EtatJeu.Ecran);
        }

        public void ChangerBios(Action<ReglagesBios> changer) => Config.ChangerBios(changer);

        // Passe a un autre profil de joueur : sauvegardes, reglages et montage en cours changent ensemble.
        public void ChangerProfil(string nom)
        {
            ArreterActivites();
            Banc.Eteindre();
            Sauvegardes.ChangerProfil(nom);
            ProfilCharge();
        }

        public string CreerProfil(string nom, string embleme = null, int couleur = -1)
        {
            ArreterActivites();
            Banc.Eteindre();
            string erreur = Sauvegardes.CreerProfil(nom, embleme, couleur);
            if (erreur == null) ProfilCharge();
            return erreur;
        }

        void ProfilCharge()
        {
            var r = Sauvegardes.Reglages;
            Reglages.ChoisirLangue(r.langue);
            Formes.CouleurEclairage = Reglages.CouleursEclairage[Mathf.Clamp(r.couleurEclairage, 0, Reglages.CouleursEclairage.Length - 1)];
            Reglages.AppliquerTexte();
            Reglages.AppliquerQualite();
            if (sons) sons.AppliquerVolumes();
            if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
            else Reinitialiser();
            Historique.Vider();
            LangueChangee();
        }

        // ------------------------------------------------------------ defis

        public void CommencerDefi(Defi defi)
        {
            Banc.Eteindre();
            Comprendre.Activer(false);
            Tutoriel.Arreter();
            ArreterActivites();
            DefiCourant = defi;
            testReussiDefi = false;
            Config.DefinirBios(null);
            prixDepartDefi = Defis.Preparer(defi, Config);
            Historique.Vider();
            Selection = Emplacement.Boitier;
            if (Etat == EtatJeu.Atelier) EtatChange?.Invoke(); else AllerA(EtatJeu.Atelier);
            SelectionChangee?.Invoke();
        }

        // Ce que le defi en cours peut juger.
        public Bilan BilanDefi() => new Bilan
        {
            config = Config, rapport = Diagnostic.Analyser(Config), mesures = Mesures.Calculer(Config),
            testReussi = testReussiDefi, prixDepart = prixDepartDefi
        };

        // Appele par le banc d'essai quand le test de performance va jusqu'au bout.
        public void SignalerTestReussi()
        {
            testReussiDefi = true;
            Succes.Debloquer("premier-demarrage", this);
        }

        public void ValiderDefi()
        {
            if (DefiCourant == null) return;
            int etoiles = Defis.Etoiles(DefiCourant.criteres(BilanDefi()));
            if (etoiles == 0) return;
            Sauvegardes.NoterDefi(DefiCourant.id, etoiles);
            Succes.VerifierDefis(this);
            AllerA(EtatJeu.Fin);
            if (sons) sons.Jouer(Sons.Type.Reussite);
        }

        // Lance le premier montage guide, sur un etabli vide.
        public void CommencerTutoriel()
        {
            Banc.Eteindre();
            Comprendre.Activer(false);
            ArreterActivites();
            DefiCourant = null;
            Reinitialiser();
            AllerA(EtatJeu.Atelier);
            Tutoriel.Commencer();
        }

        // Affiche la fiche de la configuration, photographie l'ecran, puis revient au menu.
        public void PhotographierFiche(string nom)
        {
            if (FichePhoto != null) return;
            StartCoroutine(Export.Photographier(nom,
                () => { FichePhoto = nom; PhotoChange?.Invoke(); },
                chemin =>
                {
                    FichePhoto = null;
                    VueExport.Dire(Tr.T("Image écrite : {0}", chemin), false);
                    PhotoChange?.Invoke();
                }));
        }

        // Redessine les pieces (apres un changement de couleur d'eclairage).
        public void RafraichirModeles() => Reconstruire(null);

        // Tout ce qui affiche du texte se reconstruit dans la nouvelle langue.
        public void LangueChangee()
        {
            Comprendre.Activer(false);
            Banc.Eteindre();
            Tutoriel.Retraduire();
            InterfaceAtelier.ToutReconstruire();
            InterfaceMenus.ToutReconstruire();
        }

        public void Dire(string texte, Niveau niveau = Niveau.Conseil) => Message?.Invoke(texte, niveau);

        public void Selectionner(Emplacement e)
        {
            if (Selection == e) return;
            Selection = e;
            if (sons) sons.Jouer(Sons.Type.Selection);
            ReconstruireReperes();
            SelectionChangee?.Invoke();
        }

        // L'emplacement que vise une piece : le sien, ou la seconde carte graphique si c'est elle qui est choisie.
        public Emplacement Vise(Piece p) =>
            p.emplacement == Emplacement.CarteGraphique && Selection == Emplacement.CarteGraphique2 ? Emplacement.CarteGraphique2 : p.emplacement;

        // Monte la piece si elle rentre ; sinon explique pourquoi.
        public bool Installer(Piece p)
        {
            var ou = Vise(p);
            string refus = Diagnostic.RaisonRefus(Config, p, ou);
            if (refus != null)
            {
                if (sons) sons.Jouer(Sons.Type.Erreur);
                Dire(refus, Niveau.Erreur);
                return false;
            }
            Config.Installer(p, ou);
            if (Selection != ou) Selectionner(ou);
            if (sons) sons.Jouer(Sons.Type.Pose);
            return true;
        }

        public void Retirer(Emplacement e)
        {
            Config.Retirer(e);
            if (sons) sons.Jouer(Sons.Type.Retrait);
        }

        public void Faire(Finition f)
        {
            if (!Config.Faire(f))
            {
                if (f == Finition.PateThermique && Config.PateOubliee)
                    Dire(Tr.T("Trop tard pour la pâte : le refroidisseur est déjà posé. Retire-le d'abord."), Niveau.Attention);
                return;
            }
            if (sons) sons.Geste(f);
            Dire(Finitions.Role(f), Niveau.Ok);
            // Ranger les cables : chacun se redeploie sur son nouveau trajet, derriere le plateau.
            if (f == Finition.RangerCables)
            {
                foreach (var cable in Finitions.Cables)
                {
                    string nomCable = Finitions.Nom(cable);
                    foreach (Transform enfant in racineFinitions)
                        if (enfant.name == nomCable && enfant.GetComponent<AnimationGeste>() == null)
                            enfant.gameObject.AddComponent<AnimationGeste>().finition = Finition.RangerCables;
                }
                return;
            }
            // Le geste qui vient d'etre fait est joue : c'est le dernier groupe construit a ce nom.
            string nom = Finitions.Nom(f);
            for (int i = racineFinitions.childCount - 1; i >= 0; i--)
                if (racineFinitions.GetChild(i).name == nom)
                {
                    racineFinitions.GetChild(i).gameObject.AddComponent<AnimationGeste>().finition = f;
                    break;
                }
        }

        void SurChangement(Emplacement? pose) => Reconstruire(pose);

        // Les machines exposées sont indépendantes de la partie et de ses sauvegardes.
        Configuration vitrine;
        public Configuration Vitrine => vitrine ??= AssemblerVitrine(Objectif.Gamer);

        public static Configuration AssemblerVitrine(Objectif usage)
        {
            var c = new Configuration();
            string ids = usage == Objectif.Gamer
                ? "boitier-moyen alim-850 cm-x870e cpu-9800x3d ram-32 ssd-2 gpu-5080"
                : "boitier-grand alim-1200 cm-x870e cpu-9950x ram-64 ssd-2 gpu-5090";
            c.Remplacer(ids.Split(' ').Select(Catalogue.Trouver), usage);
            c.FaireToutes();
            c.Installer(Catalogue.Trouver("refroid-aio"));
            c.FaireToutes();
            return c;
        }

        public void ChangerVitrine()
        {
            vitrine = AssemblerVitrine(Vitrine.Objectif == Objectif.Gamer ? Objectif.IA : Objectif.Gamer);
            Reconstruire(null);
        }

        public void Reinitialiser()
        {
            Config.DefinirBios(null);
            Config.Remplacer(Array.Empty<Piece>(), Objectif.Gamer);
            Selection = Emplacement.Boitier;
            Historique.Vider();
        }

        void Reconstruire(Emplacement? pose)
        {
            var montage = Etat == EtatJeu.Titre ? Vitrine : Config;
            foreach (Transform enfant in racinePieces) Destroy(enfant.gameObject);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var piece = montage.Obtenir(e);
                if (piece == null) continue;
                var go = ModelesPieces.Construire(piece, montage, racinePieces);
                go.AddComponent<CibleEmplacement>().emplacement = e;
                if (e == Emplacement.CarteGraphique2)
                {
                    // Meme modele que la premiere carte, glisse dans le port du bas.
                    var support = Formes.Groupe(racinePieces, "Seconde carte graphique", new Vector3(0f, -ModelesPieces.EcartSecondeCarte, 0f));
                    go.transform.SetParent(support.transform, false);
                }
                if (pose == e) go.AddComponent<ArriveePiece>().Pour(e);
            }
            // Sans ecran choisi, l'atelier prete son vieil ecran : on peut cliquer dessus pour en choisir un.
            if (montage.Obtenir(Emplacement.Ecran) == null)
                ModelesPieces.Construire(EcranPrete, montage, racinePieces).AddComponent<CibleEmplacement>().emplacement = Emplacement.Ecran;
            foreach (Transform enfant in racineFinitions) Destroy(enfant.gameObject);
            foreach (var f in Finitions.Toutes)
                if (montage.Faite(f) && montage.Concerne(f)) ModelesFinitions.Construire(f, montage, racineFinitions);
            // Le refroidisseur qui vient d'etre pose ecrase la noisette de pate.
            if (pose == Emplacement.Refroidissement && montage.Faite(Finition.PateThermique))
                foreach (var t in racineFinitions.GetComponentsInChildren<Transform>())
                    if (t.name == "Pate thermique")
                    {
                        var etalement = t.gameObject.AddComponent<EtalementPate>();
                        etalement.depart = ModelesFinitions.PateNoisette;
                        etalement.arrivee = ModelesFinitions.PateEtalee;
                    }
            if (Etat == EtatJeu.Titre)
                foreach (var rotor in racinePieces.GetComponentsInChildren<Rotor>()) rotor.presentation = true;
            ReconstruireVitre(pose, montage);
            Ambiance.Rafraichir();
            ReconstruireReperes();
        }

        // La vitre laterale se referme sur le boitier quand le PC est complet, fixe et branche.
        // Elle s'ecarte un instant quand on ajoute encore une piece.
        void ReconstruireVitre(Emplacement? pose, Configuration montage)
        {
            foreach (Transform enfant in racineVitre) Destroy(enfant.gameObject);
            var boitier = montage.Obtenir(Emplacement.Boitier);
            bool prete = boitier != null && Diagnostic.Analyser(montage).Pret;
            if (prete)
            {
                var vitre = ModelesPieces.ConstruireVitre(boitier, racineVitre);
                if (vitre != null && (!vitrePosee || pose != null))
                {
                    var arrivee = vitre.AddComponent<ArriveePiece>();
                    arrivee.decalage = new Vector3(0f, 0.15f, -1.8f);
                    arrivee.duree = 0.6f;
                    arrivee.retard = pose != null ? 0.55f : 0.25f;
                }
            }
            vitrePosee = prete;
        }

        // Un emplacement est libre quand il est vide et que ce qu'il lui faut est deja monte.
        public bool EstLibre(Emplacement e) => Config.Obtenir(e) == null && Config.PeutInstaller(e, out _);

        // Les etiquettes des emplacements libres ne s'affichent que pendant le montage, PC eteint.
        public bool ReperesVisibles => Etat == EtatJeu.Atelier && !Comprendre.Actif && Banc.Etat == EtatBanc.Eteint
            && !Panne.Actif && !Reconnaissance.Actif && !Photo.Actif && !Eclatee.Actif;

        // Reperes : la silhouette transparente de la piece attendue a l'emplacement choisi
        // (les autres emplacements libres ont une etiquette, posee par l'interface),
        // et une petite sphere verte par geste de finition a faire.
        void ReconstruireReperes()
        {
            foreach (Transform enfant in racineReperes) Destroy(enfant.gameObject);
            // En mode Comprendre, la vitre s'efface pour laisser voir les flux.
            racineVitre.gameObject.SetActive(Comprendre == null || !Comprendre.Actif);
            if (Comprendre != null && Comprendre.Actif) return;
            if (Etat != EtatJeu.Atelier && Etat != EtatJeu.Pause) return;   // pas de reperes derriere les menus
            if (Photo.Actif || Reconnaissance.Actif || Eclatee.Actif) return;
            // L'ecran prete occupe deja la place de l'ecran : pas de silhouette par-dessus.
            if (EstLibre(Selection) && Selection != Emplacement.Ecran)
            {
                // La piece glissee si elle va ici, sinon la premiere du catalogue qui rentre.
                Piece modele = PieceGlissee != null && Vise(PieceGlissee) == Selection && Diagnostic.RaisonRefus(Config, PieceGlissee, Selection) == null
                    ? PieceGlissee
                    : Catalogue.Pour(Selection).FirstOrDefault(p => Diagnostic.RaisonRefus(Config, p, Selection) == null);
                if (modele != null)
                {
                    var silhouette = ModelesPieces.Construire(modele, Config, racineReperes);
                    if (Selection == Emplacement.CarteGraphique2) silhouette.transform.localPosition = new Vector3(0f, -ModelesPieces.EcartSecondeCarte, 0f);
                    silhouette.name = "Silhouette " + Catalogue.Nom(Selection);
                    foreach (var c in silhouette.GetComponentsInChildren<Collider>()) Destroy(c);
                    foreach (var l in silhouette.GetComponentsInChildren<Light>()) Destroy(l.gameObject);
                    foreach (var r in silhouette.GetComponentsInChildren<Rotor>()) Destroy(r);
                    var matiere = Formes.Silhouette(Palette.Accent);
                    foreach (var r in silhouette.GetComponentsInChildren<Renderer>())
                    {
                        var liste = new Material[r.sharedMaterials.Length];
                        for (int i = 0; i < liste.Length; i++) liste[i] = matiere;
                        r.sharedMaterials = liste;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                    silhouette.AddComponent<Pulsation>().matiere = matiere;
                }
            }
            // Geste a faire : ce qui sera pose (cable, vis, levier...) apparait en vert transparent, a sa place.
            // On clique sur cette forme ou sur son etiquette.
            var vert = Formes.Silhouette(Palette.Valide, 0.42f);
            foreach (var f in Finitions.Toutes)
            {
                // Pendant une panne mystere, aucun geste a faire n'est montre : ce serait donner la reponse.
                if (!Config.Disponible(f) || Panne.Actif) continue;
                var geste = Formes.Groupe(racineReperes, "Geste " + Finitions.Nom(f), Vector3.zero);
                ModelesFinitions.Construire(f, Config, geste.transform);
                foreach (var r in geste.GetComponentsInChildren<Renderer>())
                {
                    var liste = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < liste.Length; i++) liste[i] = vert;
                    r.sharedMaterials = liste;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                // Zone de clic autour du repere, pour les formes trop fines (cables, vis).
                var zone = geste.AddComponent<SphereCollider>();
                zone.center = ModelesFinitions.PositionRepere(f, Config);
                zone.radius = 0.2f;
                geste.AddComponent<CibleFinition>().finition = f;
                var pulsation = geste.AddComponent<Pulsation>();
                pulsation.matiere = vert;
                pulsation.fond = 0.4f;
            }
        }

        // ------------------------------------------------------------ glisser une piece

        // Appele par le catalogue quand on attrape une carte de piece.
        public void CommencerGlisser(Piece p)
        {
            if (Etat != EtatJeu.Atelier || Comprendre.Actif || p == null) return;
            AnnulerGlisser();
            PieceGlissee = p;
            fantome = ModelesPieces.Construire(p, Config, racineFantome);
            foreach (var c in fantome.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var l in fantome.GetComponentsInChildren<Light>()) Destroy(l.gameObject);
            var bornes = new Bounds();
            bool premier = true;
            foreach (var r in fantome.GetComponentsInChildren<Renderer>())
            {
                if (premier) bornes = r.bounds; else bornes.Encapsulate(r.bounds);
                premier = false;
            }
            centreFantome = bornes.center;
            // Les grosses pieces sont reduites pour ne pas masquer la vue pendant le trajet.
            float echelle = Mathf.Clamp(1.6f / Mathf.Max(0.5f, bornes.size.magnitude), 0.35f, 1f);
            fantome.transform.localScale = Vector3.one * echelle;
            if (Selection != Vise(p)) Selectionner(p.emplacement);
            if (sons) sons.Jouer(Sons.Type.Saisir);
            ReconstruireReperes();   // la silhouette prend la forme de la piece glissee
            SuivreSouris();
        }

        void AnnulerGlisser()
        {
            if (fantome) Destroy(fantome);
            fantome = null;
            PieceGlissee = null;
        }

        void SuivreSouris()
        {
            var souris = Mouse.current;
            if (fantome == null || souris == null || cam == null) return;
            // La piece suit le pointeur dans un plan situe juste devant l'ouverture du boitier.
            var rayon = cam.ScreenPointToRay(souris.position.ReadValue());
            var plan = new Plane(Vector3.back, new Vector3(0, 0, -1.6f));
            if (!plan.Raycast(rayon, out float d)) return;
            Vector3 point = rayon.GetPoint(d);
            fantome.transform.position = point - centreFantome * fantome.transform.localScale.x;
        }

        // Fin du glisser : la piece est montee si elle est lachee sur la vue 3D.
        public void Deposer(Vector2 pos)
        {
            var piece = PieceGlissee;
            AnnulerGlisser();
            // Relachee sur un panneau : on la repose dans le catalogue, sans rien dire.
            if (piece == null || InterfaceAtelier.PointeurSurInterface(pos))
            {
                if (sons && piece != null) sons.Jouer(Sons.Type.Lacher);
                ReconstruireReperes();
                return;
            }
            if (!Installer(piece)) ReconstruireReperes();
        }

        void Update()
        {
            var souris = Mouse.current;
            if (souris == null || cam == null || Etat != EtatJeu.Atelier) return;
            Vector2 pos = souris.position.ReadValue();

            if (PieceGlissee != null)
            {
                SuivreSouris();
                if (!souris.leftButton.isPressed) Deposer(pos);
                return;
            }

            if (souris.leftButton.wasPressedThisFrame)
            {
                appui = pos;
                appuiValide = !InterfaceAtelier.PointeurSurInterface(pos);
            }
            // Un clic sans glisser agit sur ce qui est vise : geste de finition, piece ou repere ;
            // en mode Comprendre, il ouvre la piece pour montrer son interieur.
            if (souris.leftButton.wasReleasedThisFrame && appuiValide && (pos - appui).sqrMagnitude < 36f)
                Cliquer(pos);
        }

        // Agit sur ce qui se trouve sous ce point de l'ecran.
        public void Cliquer(Vector2 pos)
        {
            if (!Physics.Raycast(cam.ScreenPointToRay(pos), out var touche, 100f)) return;
            var geste = touche.collider.GetComponentInParent<CibleFinition>();
            if (geste != null)
            {
                Faire(geste.finition);
                return;
            }
            var cible = touche.collider.GetComponentInParent<CibleEmplacement>();
            if (cible == null) return;
            if (Comprendre.Actif) Comprendre.OuvrirInterieur(cible.emplacement);
            else Selectionner(cible.emplacement);
        }
    }
}
