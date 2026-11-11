using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Chef d'orchestre : garde la configuration, construit le decor et les pieces 3D,
    // et gere la selection d'un emplacement au clic.
    public class Atelier : MonoBehaviour
    {
        [SerializeField] Material matiereBase;
        [SerializeField] Material matiereLumineuse;

        public Configuration Config { get; } = new Configuration();
        public Emplacement Selection { get; private set; } = Emplacement.Boitier;
        public event Action SelectionChangee;
        public Comprendre Comprendre { get; private set; }
        public EtatJeu Etat { get; private set; } = EtatJeu.Titre;
        public event Action EtatChange;

        Transform racinePieces;
        Transform racineReperes;
        Sons sons;
        Camera cam;
        CameraOrbite orbite;
        Vector2 appui;
        bool appuiValide;

        void Awake()
        {
            Formes.Initialiser(matiereBase, matiereLumineuse);
            Decor.Construire(transform);
            racinePieces = Formes.Groupe(transform, "Pieces", Vector3.zero).transform;
            racineReperes = Formes.Groupe(transform, "Reperes", Vector3.zero).transform;
            sons = GetComponent<Sons>();
            Comprendre = gameObject.AddComponent<Comprendre>();
            Comprendre.Change += ReconstruireReperes;
            cam = Camera.main;
            orbite = cam != null ? cam.GetComponent<CameraOrbite>() : null;
            if (orbite) orbite.orbiteAuto = true;
            Sauvegardes.Charger();
            AudioListener.volume = Sauvegardes.Volume;
            // Le dernier montage sert de decor a l'ecran titre.
            if (Sauvegardes.MontageEnCours) Sauvegardes.Appliquer(Sauvegardes.EnCours, Config);
            // Le montage en cours est garde a chaque changement.
            Config.Changee += _ => Sauvegardes.EnregistrerEnCours(Config);
            Config.Changee += SurChangement;
            Reconstruire(null);
        }

        public void AllerA(EtatJeu etat)
        {
            if (Etat == etat) return;
            Etat = etat;
            Time.timeScale = etat == EtatJeu.Pause ? 0f : 1f;
            if (etat == EtatJeu.Titre) Comprendre.Activer(false);
            if (orbite) orbite.orbiteAuto = etat == EtatJeu.Titre;
            if (sons) sons.Jouer(Sons.Type.Selection);
            EtatChange?.Invoke();
        }

        void OnDestroy() => Time.timeScale = 1f;

        public void Selectionner(Emplacement e)
        {
            if (Selection == e) return;
            Selection = e;
            if (sons) sons.Jouer(Sons.Type.Selection);
            ReconstruireReperes();
            SelectionChangee?.Invoke();
        }

        public void Installer(Piece p)
        {
            if (!Config.PeutInstaller(p.emplacement, out _))
            {
                if (sons) sons.Jouer(Sons.Type.Erreur);
                return;
            }
            Config.Installer(p);
            if (sons) sons.Jouer(Diagnostic.Analyser(Config).erreurs > 0 ? Sons.Type.Erreur : Sons.Type.Pose);
        }

        public void Retirer(Emplacement e)
        {
            Config.Retirer(e);
            if (sons) sons.Jouer(Sons.Type.Retrait);
        }

        void SurChangement(Emplacement? pose) => Reconstruire(pose);

        void Reconstruire(Emplacement? pose)
        {
            foreach (Transform enfant in racinePieces) Destroy(enfant.gameObject);
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var piece = Config.Obtenir(e);
                if (piece == null) continue;
                var go = ModelesPieces.Construire(piece, Config, racinePieces);
                go.AddComponent<CibleEmplacement>().emplacement = e;
                if (pose == e) go.AddComponent<ArriveePiece>();
            }
            ReconstruireReperes();
        }

        // Un repere lumineux par emplacement libre et accessible ; celui de la selection est plus gros.
        void ReconstruireReperes()
        {
            foreach (Transform enfant in racineReperes) Destroy(enfant.gameObject);
            if (Comprendre != null && Comprendre.Actif) return;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                if (Config.Obtenir(e) != null || !Config.PeutInstaller(e, out _)) continue;
                bool choisi = e == Selection;
                float taille = choisi ? 0.3f : 0.16f;
                var repere = Formes.Bloc(racineReperes, "Repere " + Catalogue.Nom(e), ModelesPieces.PositionRepere(e),
                    Vector3.one * taille, Formes.Lumineux(choisi ? Palette.Accent : Palette.Or, choisi ? 3.5f : 1.5f), new Vector3(45, 0, 45));
                repere.AddComponent<CibleEmplacement>().emplacement = e;
                repere.AddComponent<Flottement>();
            }
        }

        void Update()
        {
            var souris = Mouse.current;
            if (souris == null || cam == null || Etat != EtatJeu.Atelier) return;
            Vector2 pos = souris.position.ReadValue();

            if (souris.leftButton.wasPressedThisFrame)
            {
                appui = pos;
                appuiValide = !InterfaceAtelier.PointeurSurInterface(pos);
            }
            // Un clic sans glisser selectionne la piece ou le repere vise ;
            // en mode Comprendre, il ouvre la piece pour montrer son interieur.
            if (souris.leftButton.wasReleasedThisFrame && appuiValide && (pos - appui).sqrMagnitude < 36f)
            {
                if (Physics.Raycast(cam.ScreenPointToRay(pos), out var touche, 100f))
                {
                    var cible = touche.collider.GetComponentInParent<CibleEmplacement>();
                    if (cible == null) return;
                    if (Comprendre.Actif) Comprendre.OuvrirInterieur(cible.emplacement);
                    else Selectionner(cible.emplacement);
                }
            }
        }
    }
}
