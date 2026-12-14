using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    public struct ToastMessage
    {
        public string titre;
        public string detail;
        public string picto;
        public Color accent;
        public Action action;
        public string libelleAction;
    }

    // Chef d'orchestre : garde la configuration, construit le decor et les pieces 3D,
    // coordonne les modes V5 (Vision Thermique, Studio Esthetique RGB, Carriere, Overclock, Presets),
    // le cycle de vie shell (Intro cinematique, Creation de compte, Mises a jour auto, Notifications Toast)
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
        public VisionThermique Thermique { get; private set; }
        public StudioEsthetique StudioRgb { get; private set; }
        public MiseAJour MiseAJour { get; private set; }
        public SessionOverclock SessionOC { get; } = new SessionOverclock();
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
        public event Action<ToastMessage> ToastEmis;   // notification flottante globale (succes, rang, maj, compte)
        public bool AssistantNouveauCompte { get; private set; }
        public Piece PieceGlissee { get; private set; }
        public Defi DefiCourant { get; private set; }
        public CommandeClient CommandeCourante { get; private set; }
        public BilanCommande DernierBilanCommande { get; private set; }
        public event Action CommandeChange;
        int prixDepartDefi;
        bool testReussiDefi;
        float derniereSauvegardeTemps;

        public static bool EstVitrine(EtatJeu e) => e == EtatJeu.Titre || e == EtatJeu.Intro || e == EtatJeu.AccueilCompte;
        public int SecondesSessionEnCours => Mathf.Max(0, Mathf.FloorToInt(Time.unscaledTime - derniereSauvegardeTemps));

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
            StudioRgb = gameObject.AddComponent<StudioEsthetique>();
            Thermique = gameObject.AddComponent<VisionThermique>();
            MiseAJour = gameObject.AddComponent<MiseAJour>();
            gameObject.AddComponent<Vignettes>();
            Salle = gameObject.AddComponent<PieceSetup>();
            gameObject.AddComponent<Pointeur>();
            Eclatee.Change += ReconstruireReperes;
            Photo.Change += ReconstruireReperes;
            Panne.Change += ReconstruireReperes;
            Reconnaissance.Change += ReconstruireReperes;
            Thermique.Change += SurChangementThermique;
            StudioRgb.Change += SurChangementStudioRgb;

            // Applique les preferences esthetiques sauvegardees
            if (!string.IsNullOrEmpty(Sauvegardes.Reglages.presetRgb))
                StudioRgb.AppliquerPreset(Sauvegardes.Reglages.presetRgb);
            StudioRgb.DefinirVitre((EtatVitre)Mathf.Clamp(Sauvegardes.Reglages.etatVitre, 0, 2));

            // Les reglages du BIOS font partie du montage garde.
            Config.BiosChange += () => { if (DefiCourant == null && CommandeCourante == null && !controle && !chargement) Sauvegardes.EnregistrerEnCours(Config); };
            Config.SystemeChange += () => { if (DefiCourant == null && CommandeCourante == null && !controle && !chargement) Sauvegardes.EnregistrerEnCours(Config); };
            gameObject.AddComponent<FluxAir>();
            EtatChange += ReconstruireReperes;
            cam = Camera.main;
            orbite = cam != null ? cam.GetComponent<CameraOrbite>() : null;
            // Etat d'ouverture : introduction cinematique (sauf si desactivee ou mode capture automatisee)
            if (controle) Etat = EtatJeu.Titre;
            else if (!Sauvegardes.Reglages.sansIntro) Etat = EtatJeu.Intro;
            else if (Sauvegardes.CompteACreer) Etat = EtatJeu.AccueilCompte;
            else Etat = EtatJeu.Titre;

            if (orbite)
            {
                if (Etat == EtatJeu.Intro)
                {
                    orbite.DemarrerIntro();
                }
                else
                {
                    orbite.cible = new Vector3(0.38f, 1.15f, 0f);
                    orbite.orbiteAuto = true;
                    orbite.Viser(29, 9, 11.2f);
                    orbite.Sauter();
                }
            }
            if (sons) sons.AppliquerVolumes();
            derniereSauvegardeTemps = Time.unscaledTime;
            if (!controle)
            {
                Sauvegardes.EnregistrerSession(0, nouvelleSession: true);
                if (!Sauvegardes.Reglages.sansVerifMajAuto && !Application.isBatchMode)
                    MiseAJour.Verifier(silencieuse: true);
            }
            // Le dernier montage sert de decor a l'ecran titre. Rien n'est enregistre pendant sa relecture :
            // sinon le montage, encore vide a ce moment, ecraserait celui du disque (defaut de la version 2.0).
            chargement = true;
            if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
            chargement = false;
            // Le montage en cours est garde a chaque changement.
            // (sauf pendant un defi ou une commande client, dont le montage ne doit pas ecraser celui du joueur)
            Config.Changee += _ => { if (DefiCourant == null && CommandeCourante == null && !controle && !chargement) Sauvegardes.EnregistrerEnCours(Config); };
            Config.Changee += _ => { testReussiDefi = false; if (!controle && !chargement) Succes.VerifierMontage(this); };
            Config.BiosChange += () => testReussiDefi = false;
            Config.Changee += SurChangement;
            Reconstruire(null);
            Debug.Log("PC Architecte " + Application.version + " : atelier pret.");
            if (controle) StartCoroutine(ControleVisuel.Executer(this, cam));
        }

        bool controle;
        bool chargement;

        void SurChangementThermique()
        {
            if (Thermique != null && Thermique.Actif && !controle)
            {
                Sauvegardes.Stats.sessionsThermiques++;
                Sauvegardes.EnregistrerStats();
                Succes.Debloquer("thermique-vision", this);
            }
            ReconstruireReperes();
            InterfaceChange?.Invoke();
        }

        void SurChangementStudioRgb()
        {
            if (!controle && StudioRgb != null)
            {
                if (!string.IsNullOrEmpty(StudioRgb.PresetActuel)) Sauvegardes.Reglages.presetRgb = StudioRgb.PresetActuel;
                Sauvegardes.Reglages.etatVitre = (int)StudioRgb.Vitre;
                Sauvegardes.EnregistrerReglages();
            }
            ReconstruireReperes();
            InterfaceChange?.Invoke();
        }

        public void AllerA(EtatJeu etat)
        {
            if (Etat == etat) return;
            AnnulerGlisser();
            SessionOC.ArreterStress(true);
            // Quitter un defi ou une commande client pour les menus rend au joueur son propre montage.
            if ((DefiCourant != null || CommandeCourante != null) && (etat == EtatJeu.Titre || etat == EtatJeu.Defis))
            {
                DefiCourant = null;
                CommandeCourante = null;
                DernierBilanCommande = null;
                Banc.Eteindre();
                Comprendre.Activer(false);
                if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
                else Reinitialiser();
                CommandeChange?.Invoke();
            }
            bool changeVitrine = EstVitrine(Etat) != EstVitrine(etat);
            Etat = etat;
            if (changeVitrine) Reconstruire(null);
            Time.timeScale = etat == EtatJeu.Pause ? 0f : 1f;
            // Les menus se montrent devant un atelier au repos.
            if (EstVitrine(etat) || etat == EtatJeu.Defis)
            {
                Comprendre.Activer(false);
                Banc.Eteindre();
                Tutoriel.Arreter();
                ArreterActivites();
                Historique.Vider();
            }
            if (orbite)
            {
                if (etat == EtatJeu.Intro)
                {
                    orbite.DemarrerIntro();
                }
                else
                {
                    bool etaitAuto = orbite.orbiteAuto || orbite.modeIntro;
                    orbite.modeIntro = false;
                    if (etaitAuto && !EstVitrine(etat)) orbite.VueDeFace();
                    orbite.orbiteAuto = EstVitrine(etat);
                }
            }
            EnregistrerTempsEcoule();
            if (sons && etat != EtatJeu.Intro) sons.Jouer(Sons.Type.Selection);
            EtatChange?.Invoke();
        }

        public void TerminerIntro()
        {
            AssistantNouveauCompte = false;
            AllerA(Sauvegardes.CompteACreer ? EtatJeu.AccueilCompte : EtatJeu.Titre);
        }

        public void RejouerIntro() => AllerA(EtatJeu.Intro);

        public void OuvrirAssistantCompte(bool nouveauProfil = false)
        {
            AssistantNouveauCompte = nouveauProfil;
            AllerA(EtatJeu.AccueilCompte);
        }

        public void NotifierToast(string titre, string detail, string picto, Color accent, Action action = null, string libelleAction = null)
        {
            if (controle) return;
            ToastEmis?.Invoke(new ToastMessage
            {
                titre = titre,
                detail = detail,
                picto = picto,
                accent = accent,
                action = action,
                libelleAction = libelleAction
            });
            if (sons != null) sons.Jouer(Sons.Type.SuccesToast);
        }

        void EnregistrerTempsEcoule()
        {
            if (controle) return;
            int sec = Mathf.FloorToInt(Time.unscaledTime - derniereSauvegardeTemps);
            if (sec >= 15)
            {
                derniereSauvegardeTemps = Time.unscaledTime;
                Sauvegardes.EnregistrerSession(sec);
            }
        }

        void OnApplicationQuit() => EnregistrerTempsEcoule();

        void OnDestroy()
        {
            EnregistrerTempsEcoule();
            Time.timeScale = 1f;
        }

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
            Thermique?.Activer(false);
            SessionOC.ArreterStress(true);
            OutilOuvert = Outil.Aucun;
        }

        // Ouvre un outil du panneau central ou d'une fenetre modale (ou le ferme s'il l'etait deja).
        public void Ouvrir(Outil o)
        {
            bool ouvert = OutilOuvert != Outil.Aucun;
            if (OutilOuvert == Outil.Overclock && o != Outil.Overclock) SessionOC.ArreterStress(true);
            OutilOuvert = OutilOuvert == o ? Outil.Aucun : o;
            if (OutilOuvert == Outil.Academie && !controle) Succes.Debloquer("academie-glossaire", this);
            if (OutilOuvert == Outil.StudioRgb && !controle)
            {
                Sauvegardes.Stats.sessionsRgb++;
                Sauvegardes.EnregistrerStats();
            }
            if (sons && OutilOuvert != Outil.Aucun) sons.Jouer(Sons.Type.Ouvrir);
            else if (sons && ouvert) sons.Jouer(Sons.Type.Fermer);
            InterfaceChange?.Invoke();
        }

        // Ouvre directement un outil V5 depuis l'ecran titre ou le menu.
        public void OuvrirDepuisMenu(Outil o)
        {
            if (Etat != EtatJeu.Atelier) AllerA(EtatJeu.Atelier);
            OutilOuvert = Outil.Aucun;
            Ouvrir(o);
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
            Palette.AppliquerTheme((ThemeUi)Mathf.Clamp(r.themeUi, 0, 3));
            Formes.CouleurEclairage = Reglages.CouleursEclairage[Mathf.Clamp(r.couleurEclairage, 0, Reglages.CouleursEclairage.Length - 1)];
            if (StudioRgb != null)
            {
                if (!string.IsNullOrEmpty(r.presetRgb)) StudioRgb.AppliquerPreset(r.presetRgb);
                StudioRgb.DefinirVitre((EtatVitre)Mathf.Clamp(r.etatVitre, 0, 2));
            }
            Reglages.AppliquerTexte();
            Reglages.AppliquerQualite();
            if (sons) sons.AppliquerVolumes();
            if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
            else Reinitialiser();
            Historique.Vider();
            LangueChangee();
        }

        // ------------------------------------------------------------ mode Carriere (commandes clients)

        public void CommencerCommande(CommandeClient commande)
        {
            if (commande == null) return;
            Banc.Eteindre();
            Comprendre.Activer(false);
            Tutoriel.Arreter();
            ArreterActivites();
            DefiCourant = null;
            CommandeCourante = commande;
            DernierBilanCommande = null;
            Config.DefinirBios(null);
            Config.Remplacer(Array.Empty<Piece>(), commande.objectif, null, commande.budgetMax);
            Historique.Vider();
            Selection = Emplacement.Boitier;
            OutilOuvert = Outil.Aucun;
            if (Etat == EtatJeu.Atelier) EtatChange?.Invoke(); else AllerA(EtatJeu.Atelier);
            SelectionChangee?.Invoke();
            CommandeChange?.Invoke();
            Dire(Tr.T("Commande acceptée : {0} ({1} max).", commande.titre, Tr.Prix(commande.budgetMax)), Niveau.Conseil);
        }

        public BilanCommande LivrerCommande()
        {
            if (CommandeCourante == null) return null;
            var bilan = Carriere.Evaluer(CommandeCourante, Config);
            DernierBilanCommande = bilan;
            if (bilan.reussie)
            {
                int rangAvant = Carriere.RangPourXp(Sauvegardes.XpCarriere).niveau;
                Sauvegardes.NoterCommande(CommandeCourante.id, bilan.etoiles, bilan.noteClient, bilan.xpGagne);
                var rangApres = Carriere.RangPourXp(Sauvegardes.XpCarriere);
                if (rangApres.niveau > rangAvant)
                    NotifierToast(Tr.T("Nouveau rang · {0}", rangApres.titre),
                        Tr.T("{0} XP cumulés — {1}", Sauvegardes.XpCarriere, rangApres.titreDebloque),
                        "couronne", Palette.OrAccent);
                Succes.VerifierCarriere(Sauvegardes.XpCarriere, Sauvegardes.CommandesReussies, bilan.etoiles, this);
                if (sons) sons.Jouer(Sons.Type.CarriereFanfare);
            }
            else if (sons) sons.Jouer(Sons.Type.Erreur);
            OutilOuvert = Outil.Carriere;
            CommandeChange?.Invoke();
            InterfaceChange?.Invoke();
            return bilan;
        }

        public void QuitterCommande()
        {
            if (CommandeCourante == null) return;
            CommandeCourante = null;
            DernierBilanCommande = null;
            Banc.Eteindre();
            if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
            else Reinitialiser();
            CommandeChange?.Invoke();
            InterfaceChange?.Invoke();
        }

        public void EffacerBilanCommande()
        {
            DernierBilanCommande = null;
            InterfaceChange?.Invoke();
        }

        // ------------------------------------------------------------ Galerie 2026 (Presets)

        public void ChargerPreset(ModelePC preset)
        {
            if (preset == null) return;
            Banc.Eteindre();
            Comprendre.Activer(false);
            Tutoriel.Arreter();
            ArreterActivites();
            DefiCourant = null;
            CommandeCourante = null;
            DernierBilanCommande = null;
            Presets.Appliquer(preset, Config);
            if (StudioRgb != null && !string.IsNullOrEmpty(preset.presetRgb))
                StudioRgb.AppliquerPreset(preset.presetRgb);
            if (!controle)
            {
                Sauvegardes.MarquerPresetVu(preset.id);
                Sauvegardes.Stats.presetsCharges++;
                Sauvegardes.EnregistrerStats();
                Succes.Debloquer("galerie-preset", this);
            }
            Selection = Emplacement.CarteGraphique;
            OutilOuvert = Outil.Aucun;
            if (Etat != EtatJeu.Atelier) AllerA(EtatJeu.Atelier);
            SelectionChangee?.Invoke();
            InterfaceChange?.Invoke();
            Dire(Tr.T("Modèle « {0} » chargé dans l'atelier, finitions et éclairage inclus.", preset.nom), Niveau.Ok);
        }

        // ------------------------------------------------------------ defis

        public void CommencerDefi(Defi defi)
        {
            Banc.Eteindre();
            Comprendre.Activer(false);
            Tutoriel.Arreter();
            ArreterActivites();
            CommandeCourante = null;
            DernierBilanCommande = null;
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
            CommandeCourante = null;
            DernierBilanCommande = null;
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
            if (Config.Faite(f))
            {
                Dire(Finitions.Role(f), Niveau.Conseil);
                return;
            }
            if (!Config.Faire(f))
            {
                if (f == Finition.PateThermique && Config.PateOubliee)
                    Dire(Tr.T("Trop tard pour la pâte : le refroidisseur est déjà posé. Retire-le d'abord."), Niveau.Attention);
                else if (f == Finition.RangerCables)
                    Dire(Tr.T("Branche d'abord tous les câbles verts avant de les ranger derrière le plateau."), Niveau.Attention);
                else
                    Dire(Tr.T("Ce geste n'est pas encore disponible à cette étape."), Niveau.Attention);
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

        // En mode libre, permet d'effectuer d'un coup tous les gestes disponibles (sauf pate deja oubliee).
        public void ToutFinaliser()
        {
            if (Panne.Actif || Tutoriel.Actif) return;
            int faits = 0;
            bool progres = true;
            while (progres)
            {
                progres = false;
                foreach (var f in Finitions.Toutes)
                {
                    if (Config.Disponible(f) && Config.Faire(f))
                    {
                        faits++;
                        progres = true;
                    }
                }
            }
            if (faits > 0)
            {
                if (sons) sons.Jouer(Sons.Type.Reussite);
                Dire(Tr.T("{0} finitions effectuées d'un coup.", faits), Niveau.Ok);
            }
            else if (Config.PateOubliee)
                Dire(Tr.T("Pâte thermique oubliée : retire le refroidisseur, dépose la pâte, puis remonte-le."), Niveau.Attention);
        }

        void SurChangement(Emplacement? pose) => Reconstruire(pose);

        // ------------------------------------------------------------ Vitrine d'accueil (carrousel 5 machines 2026)

        public const int NombreVitrines = 5;
        public int IndexVitrine { get; private set; }
        Configuration vitrine;
        public Configuration Vitrine => vitrine ??= AssemblerVitrine(IndexVitrine);

        public string TitreVitrine => NomVitrine(IndexVitrine);
        public string TagVitrine => SousTitreVitrine(IndexVitrine);

        public static string NomVitrine(int index)
        {
            switch (((index % NombreVitrines) + NombreVitrines) % NombreVitrines)
            {
                case 0: return Tr.T("01  /  GAMING 4K");
                case 1: return Tr.T("02  /  STATION IA DUAL-GPU");
                case 2: return Tr.T("03  /  VITRINE BLANCHE");
                case 3: return Tr.T("04  /  STUDIO SILENCIEUX");
                default: return Tr.T("05  /  COMPACT SFF");
            }
        }

        public static string SousTitreVitrine(int index)
        {
            switch (((index % NombreVitrines) + NombreVitrines) % NombreVitrines)
            {
                case 0: return Tr.T("Path Tracing 4K · Boîtier panoramique");
                case 1: return Tr.T("72 Go VRAM combinée · LLM 70B local");
                case 2: return Tr.T("Glacier intégral · AIO écran LCD");
                case 3: return Tr.T("Silence absolu < 30 dB · Création 4K");
                default: return Tr.T("Mini-tour performante · Empreinte réduite");
            }
        }

        static string PresetRgbVitrine(int index)
        {
            switch (((index % NombreVitrines) + NombreVitrines) % NombreVitrines)
            {
                case 0: return "Cyber Menthe";
                case 1: return "Néon Neural";
                case 2: return "Glacier Blanc";
                case 3: return "Forge Ambre";
                default: return "Cyber Menthe";
            }
        }

        static Piece TrouverOuSecours(params string[] ids)
        {
            foreach (var id in ids)
            {
                var p = Catalogue.Trouver(id);
                if (p != null) return p;
            }
            return null;
        }

        public static Configuration AssemblerVitrine(Objectif usage) =>
            AssemblerVitrine(usage == Objectif.IA ? 1 : 0);

        public static Configuration AssemblerVitrine(int index)
        {
            int idx = ((index % NombreVitrines) + NombreVitrines) % NombreVitrines;
            var c = new Configuration();
            var pieces = new List<Piece>();
            Piece seconde = null;
            Objectif obj = Objectif.Gamer;

            void Ajouter(params string[] ids)
            {
                var p = TrouverOuSecours(ids);
                if (p != null) pieces.Add(p);
            }

            switch (idx)
            {
                case 0: // Gaming 4K
                    Ajouter("boitier-pano-noir", "boitier-moyen");
                    Ajouter("alim-1000-atx31", "alim-850");
                    Ajouter("cm-x870e");
                    Ajouter("cpu-9800x3d");
                    Ajouter("ram-32-7200", "ram-32");
                    Ajouter("ssd-2-wd", "ssd-2");
                    Ajouter("gpu-5080-flagship", "gpu-5080");
                    break;
                case 1: // Station IA Dual-GPU (72 Go VRAM combinee)
                    obj = Objectif.IA;
                    Ajouter("boitier-grand");
                    Ajouter("alim-1300-titanium", "alim-1600", "alim-1200");
                    Ajouter("cm-x870e-creator");
                    Ajouter("cpu-9950x");
                    Ajouter("ram-128-2x64", "ram-64");
                    Ajouter("ssd-4-samsung-pcie5", "ssd-2");
                    Ajouter("gpu-pro-5000", "gpu-5090");
                    seconde = TrouverOuSecours("gpu-pro-4000", "gpu-3090-occasion");
                    break;
                case 2: // Vitrine Blanche
                    Ajouter("boitier-pano-blanc", "boitier-flux-blanc", "boitier-moyen");
                    Ajouter("alim-1000-blanc", "alim-850-blanc", "alim-850");
                    Ajouter("cm-x870-blanc", "cm-b850-blanc", "cm-x870e");
                    Ajouter("cpu-9800x3d");
                    Ajouter("ram-32-blanc", "ram-32");
                    Ajouter("ssd-2-wd", "ssd-2");
                    Ajouter("gpu-5080-blanc", "gpu-5080");
                    break;
                case 3: // Studio Silencieux
                    Ajouter("boitier-silence-pro", "boitier-grand");
                    Ajouter("alim-1000-atx31", "alim-850");
                    Ajouter("cm-x870e-tomahawk", "cm-x870e");
                    Ajouter("cpu-9950x");
                    Ajouter("ram-64-blanc", "ram-64");
                    Ajouter("ssd-4-wd", "ssd-2");
                    Ajouter("gpu-5070ti-blanc", "gpu-5080");
                    break;
                default: // Compact SFF
                    Ajouter("boitier-sff-compact", "boitier-mini");
                    Ajouter("alim-850");
                    Ajouter("cm-b850m-blanc", "cm-b650m");
                    Ajouter("cpu-9800x3d", "cpu-7700x");
                    Ajouter("ram-32");
                    Ajouter("ssd-2");
                    Ajouter("gpu-9070-compact", "gpu-5070-blanc", "gpu-5070");
                    break;
            }

            c.Remplacer(pieces, obj, null, 0, seconde);
            c.FaireToutes();
            Piece refroid = idx == 1 ? TrouverOuSecours("refroid-aio420", "refroid-aio")
                : idx == 2 ? TrouverOuSecours("refroid-aio360-ecran-blanc", "refroid-aio360-blanc", "refroid-aio")
                : idx == 3 ? TrouverOuSecours("refroid-double-noir", "refroid-double")
                : idx == 4 ? TrouverOuSecours("refroid-aio240", "refroid-tour-silence", "refroid-bas-noctua", "refroid-double")
                : TrouverOuSecours("refroid-aio");
            if (refroid != null && Diagnostic.RaisonRefus(c, refroid) == null) c.Installer(refroid);
            c.FaireToutes();
            return c;
        }

        public void ChoisirVitrine(int index)
        {
            IndexVitrine = ((index % NombreVitrines) + NombreVitrines) % NombreVitrines;
            vitrine = AssemblerVitrine(IndexVitrine);
            if (StudioRgb != null && EstVitrine(Etat)) StudioRgb.AppliquerPreset(PresetRgbVitrine(IndexVitrine));
            Reconstruire(null);
        }

        public void ChangerVitrine() => ChoisirVitrine(IndexVitrine + 1);
        public void ChangerVitrine(int delta) => ChoisirVitrine(IndexVitrine + delta);

        public void Reinitialiser()
        {
            Config.DefinirBios(null);
            Config.Remplacer(Array.Empty<Piece>(), Objectif.Gamer);
            Selection = Emplacement.Boitier;
            Historique.Vider();
        }

        void Reconstruire(Emplacement? pose)
        {
            var montage = EstVitrine(Etat) ? Vitrine : Config;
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
            if (EstVitrine(Etat))
                foreach (var rotor in racinePieces.GetComponentsInChildren<Rotor>()) rotor.presentation = true;
            ReconstruireVitre(pose, montage);
            Ambiance.Rafraichir();
            StudioRgb?.ReappliquerApresReconstruction();
            if (Thermique != null && Thermique.Actif) Thermique.Rafraichir(montage);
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
                if (vitre != null)
                {
                    StudioEsthetique.AppliquerEtatVitreActuel(vitre);
                    VisionThermique.AppliquerVisibiliteVitre(vitre);
                    if (!vitrePosee || pose != null)
                    {
                        var arrivee = vitre.AddComponent<ArriveePiece>();
                        arrivee.decalage = new Vector3(0f, 0.15f, -1.8f);
                        arrivee.duree = 0.6f;
                        arrivee.retard = pose != null ? 0.55f : 0.25f;
                    }
                }
            }
            vitrePosee = prete;
        }

        // Un emplacement est libre quand il est vide et que ce qu'il lui faut est deja monte.
        public bool EstLibre(Emplacement e) => Config.Obtenir(e) == null && Config.PeutInstaller(e, out _);

        // Les etiquettes des emplacements libres ne s'affichent que pendant le montage, PC eteint.
        public bool ReperesVisibles => Etat == EtatJeu.Atelier && !Comprendre.Actif && Banc.Etat == EtatBanc.Eteint
            && !Panne.Actif && !Reconnaissance.Actif && !Photo.Actif && !Eclatee.Actif && (Thermique == null || !Thermique.Actif);

        // Reperes : la silhouette transparente de la piece attendue a l'emplacement choisi
        // (les autres emplacements libres ont une etiquette, posee par l'interface),
        // et une petite sphere verte par geste de finition a faire.
        void ReconstruireReperes()
        {
            foreach (Transform enfant in racineReperes) Destroy(enfant.gameObject);
            // En mode Comprendre, Vision Thermique ou vitre retiree, la vitre s'efface.
            bool cacherVitre = (Comprendre != null && Comprendre.Actif)
                || (Thermique != null && Thermique.Actif)
                || (StudioRgb != null && StudioRgb.Vitre == EtatVitre.Retiree);
            if (racineVitre != null) racineVitre.gameObject.SetActive(!cacherVitre);
            if (Comprendre != null && Comprendre.Actif) return;
            if (Thermique != null && Thermique.Actif) return;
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
                    var matiere = Formes.Silhouette(PieceGlissee != null ? Palette.Valide : Palette.Accent, PieceGlissee != null ? 0.36f : 0.25f);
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
            // Geste a faire : ce qui sera pose (cable, vis, levier, pate, sangles...) apparait en vert transparent, a sa place.
            // Chaque forme recoit ses propres MeshColliders + zones spheriques genereuses afin que le clic fonctionne partout.
            var vert = Formes.Silhouette(Palette.Valide, 0.48f);
            foreach (var f in Finitions.Toutes)
            {
                // Pendant une panne mystere, aucun geste a faire n'est montre : ce serait donner la reponse.
                if (!Config.Disponible(f) || Panne.Actif) continue;
                var geste = Formes.Groupe(racineReperes, "Geste " + Finitions.Nom(f), Vector3.zero);
                ModelesFinitions.Construire(f, Config, geste.transform);
                var bornes = new Bounds();
                bool aBornes = false;
                foreach (var r in geste.GetComponentsInChildren<Renderer>())
                {
                    var liste = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < liste.Length; i++) liste[i] = vert;
                    r.sharedMaterials = liste;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    if (aBornes) bornes.Encapsulate(r.bounds);
                    else { bornes = r.bounds; aBornes = true; }

                    // Assure un collider exact sur chaque maillage vert (pate thermique, cables, vis, clips, sangles).
                    // Note : Formes.Sphere/Cylindre et Cable mettent Object.Destroy(collider) en file de fin de frame,
                    // donc GetComponent<Collider>() est encore non-null ici : on ajoute toujours un MeshCollider neuf !
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 0)
                    {
                        var mc = r.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
                // Zone de clic genereuse au repere (et au centre visuel s'il differe), pour les formes fines (cables, vis, pate).
                Vector3 repere = ModelesFinitions.PositionRepere(f, Config);
                var zone = geste.AddComponent<SphereCollider>();
                zone.center = repere;
                zone.radius = f == Finition.PateThermique ? 0.34f : 0.36f;
                if (aBornes && (bornes.center - repere).sqrMagnitude > 0.04f)
                {
                    var zoneCentre = geste.AddComponent<SphereCollider>();
                    zoneCentre.center = geste.transform.InverseTransformPoint(bornes.center);
                    zoneCentre.radius = Mathf.Clamp(bornes.extents.magnitude * 0.65f, 0.28f, 0.55f);
                }
                geste.AddComponent<CibleFinition>().finition = f;
                var pulsation = geste.AddComponent<Pulsation>();
                pulsation.matiere = vert;
                pulsation.fond = 0.44f;
            }
        }

        // ------------------------------------------------------------ glisser une piece

        Vector2 departGlisser;

        // Appele par le catalogue quand on attrape une carte de piece.
        public void CommencerGlisser(Piece p)
        {
            if (Etat != EtatJeu.Atelier || Comprendre.Actif || p == null) return;
            AnnulerGlisser();
            PieceGlissee = p;
            var souris = Mouse.current;
            departGlisser = souris != null ? souris.position.ReadValue() : Vector2.zero;
            if (Orbite != null) Orbite.verrou = true;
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
            ReconstruireReperes();   // la silhouette s'allume en vert pour indiquer la zone de depot
            SuivreSouris();
        }

        void AnnulerGlisser()
        {
            if (fantome) Destroy(fantome);
            fantome = null;
            PieceGlissee = null;
            if (Orbite != null && Etat == EtatJeu.Atelier) Orbite.verrou = false;
        }

        void SuivreSouris()
        {
            var souris = Mouse.current;
            if (fantome == null || souris == null || cam == null) return;
            // La piece suit le pointeur dans un plan face a la camera passant par la zone cible (marche sous tous les angles, dont vue arriere).
            var rayon = cam.ScreenPointToRay(souris.position.ReadValue());
            Vector3 ancre = PieceGlissee != null
                ? ModelesPieces.PositionRepere(Vise(PieceGlissee), Config)
                : new Vector3(0f, 2.2f, 0f);
            var plan = new Plane(-cam.transform.forward, ancre);
            if (!plan.Raycast(rayon, out float d) || d < 0.5f) return;
            Vector3 point = rayon.GetPoint(d);
            fantome.transform.position = point - centreFantome * fantome.transform.localScale.x;
        }

        // Fin du glisser : la piece est montee si elle est lachee sur la vue 3D ou sur une etiquette de zone verte/libre.
        public void Deposer(Vector2 pos)
        {
            var piece = PieceGlissee;
            float distancePx = (pos - departGlisser).magnitude;
            AnnulerGlisser();
            if (piece == null) return;
            // Relachee sur un panneau d'interface (catalogue, menu, diagnostic) : on repose dans le catalogue.
            if (InterfaceAtelier.PointeurSurPanneau(pos, out var etiquetteVisee))
            {
                if (sons) sons.Jouer(Sons.Type.Lacher);
                if (distancePx < 14f)
                    Dire(Tr.T("Maintiens le clic sur « Glisser » et relâche au-dessus du PC 3D (ou clique « Installer »)."), Niveau.Conseil);
                ReconstruireReperes();
                return;
            }
            // Si le joueur lache directement sur l'etiquette d'un emplacement compatible (ex. 2e carte graphique), on vise cet emplacement.
            if (etiquetteVisee.HasValue && (etiquetteVisee.Value == piece.emplacement
                || (etiquetteVisee.Value == Emplacement.CarteGraphique2 && piece.emplacement == Emplacement.CarteGraphique)))
                Selection = etiquetteVisee.Value;
            if (!Installer(piece)) ReconstruireReperes();
        }

        void Update()
        {
            if (SessionOC.StressActif && Etat == EtatJeu.Atelier)
            {
                bool avantTermine = SessionOC.Termine;
                SessionOC.AvancerStress(Config, Time.unscaledDeltaTime);
                if (!avantTermine && SessionOC.Termine)
                {
                    if (SessionOC.Reussi)
                    {
                        Sauvegardes.Stats.overclocksReussis++;
                        Sauvegardes.EnregistrerStats();
                        if (sons) sons.Jouer(Sons.Type.OverclockBoost);
                    }
                    else if (SessionOC.Crash && sons) sons.Jouer(Sons.Type.OverclockCrash);
                    Succes.VerifierOverclock(SessionOC.Reglages, SessionOC.DernierResultat, SessionOC.Reussi, SessionOC.Crash, this);
                }
            }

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

        // Agit sur ce qui se trouve sous ce point de l'ecran :
        // on traverse tous les colliders pour donner priorite absolue aux gestes verts (pate, cables, vis, levier, clips)
        // meme s'ils se trouvent derriere un montant de boitier, un radiateur ou une carte graphique.
        public void Cliquer(Vector2 pos)
        {
            var touches = Physics.RaycastAll(cam.ScreenPointToRay(pos), 100f);
            if (touches == null || touches.Length == 0) return;
            Array.Sort(touches, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < touches.Length; i++)
            {
                var geste = touches[i].collider.GetComponentInParent<CibleFinition>();
                if (geste != null)
                {
                    Faire(geste.finition);
                    return;
                }
            }
            for (int i = 0; i < touches.Length; i++)
            {
                var cible = touches[i].collider.GetComponentInParent<CibleEmplacement>();
                if (cible == null) continue;
                if (Comprendre.Actif) Comprendre.OuvrirInterieur(cible.emplacement);
                else Selectionner(cible.emplacement);
                return;
            }
        }
    }
}
