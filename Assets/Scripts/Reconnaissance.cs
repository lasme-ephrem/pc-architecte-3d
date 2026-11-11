using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    // Jeu « Reconnais la piece » : une piece du PC s'allume en dore, il faut dire laquelle. Dix manches.
    public class Reconnaissance : MonoBehaviour
    {
        public const int Manches = 10;

        public bool Actif { get; private set; }
        public int Manche { get; private set; }
        public int Bonnes { get; private set; }
        public Emplacement Cible { get; private set; }
        public bool Repondu { get; private set; }
        public bool Juste { get; private set; }
        public bool Termine { get; private set; }
        public readonly List<Emplacement> Choix = new List<Emplacement>();
        public event Action Change;

        Atelier atelier;
        Transform racine;
        readonly System.Random hasard = new System.Random();

        void Awake()
        {
            atelier = GetComponent<Atelier>();
            racine = Formes.Groupe(transform, "Piece a reconnaitre", Vector3.zero).transform;
        }

        void Start() => atelier.Config.Changee += _ => { if (Actif) Arreter(); };

        List<Emplacement> Montees() => atelier.Config.Pieces.Select(p => p.emplacement).Where(e => e != Emplacement.Boitier).ToList();

        public static bool Possible(Configuration c) => c.Pieces.Count(p => p.emplacement != Emplacement.Boitier) >= 4;

        public void Commencer()
        {
            if (!Possible(atelier.Config))
            {
                atelier.Dire(Tr.T("Monte au moins quatre pièces en plus du boîtier pour jouer."), Niveau.Attention);
                return;
            }
            atelier.Eclatee.Quitter();
            atelier.Banc.Eteindre();
            atelier.Orbite?.VueDeFace();
            Actif = true;
            Termine = false;
            Manche = 0;
            Bonnes = 0;
            Suivante();
        }

        public void Suivante()
        {
            if (!Actif) return;
            if (Manche >= Manches)
            {
                Termine = true;
                Vider();
                if (Bonnes > Sauvegardes.Stats.meilleureReconnaissance)
                {
                    Sauvegardes.Stats.meilleureReconnaissance = Bonnes;
                    Sauvegardes.EnregistrerStats();
                }
                if (Bonnes == Manches) Succes.Debloquer("oeil", atelier);
                Change?.Invoke();
                return;
            }
            Manche++;
            Repondu = false;
            var montees = Montees();
            // On evite de redemander la meme piece deux fois de suite.
            var possibles = montees.Where(e => e != Cible || montees.Count == 1).ToList();
            Cible = possibles[hasard.Next(possibles.Count)];
            var autres = Enum.GetValues(typeof(Emplacement)).Cast<Emplacement>().Where(e => e != Cible && e != Emplacement.Boitier).OrderBy(_ => hasard.Next()).Take(3);
            Choix.Clear();
            Choix.Add(Cible);
            Choix.AddRange(autres);
            for (int i = Choix.Count - 1; i > 0; i--)
            {
                int j = hasard.Next(i + 1);
                (Choix[i], Choix[j]) = (Choix[j], Choix[i]);
            }
            Montrer(Cible);
            Change?.Invoke();
        }

        public void Repondre(Emplacement e)
        {
            if (!Actif || Repondu || Termine) return;
            Repondu = true;
            Juste = e == Cible;
            if (Juste) Bonnes++;
            var sons = GetComponent<Sons>();
            if (sons) sons.Jouer(Juste ? Sons.Type.Etoile : Sons.Type.Erreur);
            Change?.Invoke();
        }

        public void Arreter()
        {
            if (!Actif) return;
            Actif = false;
            Vider();
            Change?.Invoke();
        }

        void Vider()
        {
            foreach (Transform enfant in racine) Destroy(enfant.gameObject);
        }

        // Double doree et transparente de la piece, un peu plus grosse pour ne pas se confondre avec elle.
        void Montrer(Emplacement e)
        {
            Vider();
            var piece = e == Emplacement.Ecran ? atelier.Config.Obtenir(e) ?? Atelier.EcranPrete : atelier.Config.Obtenir(e);
            if (piece == null) return;
            var double_ = ModelesPieces.Construire(piece, atelier.Config, racine);
            foreach (var c in double_.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var l in double_.GetComponentsInChildren<Light>()) Destroy(l.gameObject);
            foreach (var r in double_.GetComponentsInChildren<Rotor>()) Destroy(r);
            var matiere = Formes.Silhouette(Palette.Or, 0.5f);
            var bornes = new Bounds();
            bool premier = true;
            foreach (var r in double_.GetComponentsInChildren<Renderer>())
            {
                var liste = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < liste.Length; i++) liste[i] = matiere;
                r.sharedMaterials = liste;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (premier) bornes = r.bounds; else bornes.Encapsulate(r.bounds);
                premier = false;
            }
            // Grossir de 4 % autour du centre de la piece.
            double_.transform.localScale = Vector3.one * 1.04f;
            double_.transform.localPosition = bornes.center - bornes.center * 1.04f;
            var pulsation = double_.AddComponent<Pulsation>();
            pulsation.matiere = matiere;
            pulsation.fond = 0.45f;
        }
    }
}
