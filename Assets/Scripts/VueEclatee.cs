using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Vue eclatee : les pieces s'ecartent du boitier pour qu'on voie chacune, avec son nom.
    // Les cables et la vitre disparaissent le temps de la vue.
    public class VueEclatee : MonoBehaviour
    {
        // Ecart de chaque piece par rapport a sa place (unites de scene, 1 = 10 cm). Le boitier recule, le reste vient vers nous.
        static readonly Dictionary<Emplacement, Vector3> Ecarts = new Dictionary<Emplacement, Vector3>
        {
            { Emplacement.Boitier, new Vector3(0f, 0f, 1.8f) },
            { Emplacement.Alimentation, new Vector3(-1.3f, -0.3f, -1.5f) },
            { Emplacement.CarteMere, new Vector3(0f, 0f, -0.7f) },
            { Emplacement.Processeur, new Vector3(-1.3f, 0.7f, -1.9f) },
            { Emplacement.Refroidissement, new Vector3(1.0f, 1.2f, -2.8f) },
            { Emplacement.Memoire, new Vector3(1.9f, 0.3f, -1.7f) },
            { Emplacement.Stockage, new Vector3(-1.2f, -0.7f, -1.6f) },
            { Emplacement.CarteGraphique, new Vector3(0.2f, -1.0f, -2.7f) },
            { Emplacement.StockageSecondaire, new Vector3(1.6f, -0.4f, -1.5f) },
            { Emplacement.Ventilation, new Vector3(0f, 1.1f, 0.4f) },
            { Emplacement.Reseau, new Vector3(-0.9f, -1.7f, -2.1f) },
            { Emplacement.Ecran, new Vector3(-0.8f, 0f, 0f) },
            { Emplacement.CarteGraphique2, new Vector3(0.2f, -1.8f, -2.9f) },
        };

        public bool Actif { get; private set; }
        public float Part { get; private set; }    // 0 = monte, 1 = completement ecarte
        public event Action Change;

        // Centre de chaque piece a l'ecran du monde, pour y poser son etiquette.
        public readonly Dictionary<Emplacement, Vector3> Centres = new Dictionary<Emplacement, Vector3>();

        Atelier atelier;
        Transform pieces, finitions, vitre;

        public void Lier(Transform racinePieces, Transform racineFinitions, Transform racineVitre)
        {
            pieces = racinePieces;
            finitions = racineFinitions;
            vitre = racineVitre;
        }

        void Awake() => atelier = GetComponent<Atelier>();

        public void Basculer()
        {
            if (!Actif && atelier.Config.Obtenir(Emplacement.CarteMere) == null)
            {
                atelier.Dire(Tr.T("Monte au moins la carte mère pour voir la vue éclatée."), Niveau.Attention);
                return;
            }
            Actif = !Actif;
            if (Actif) atelier.Orbite?.Viser(32f, 20f, 15f);
            else atelier.Orbite?.VueDeFace();
            Change?.Invoke();
        }

        public void Quitter()
        {
            if (!Actif) return;
            Actif = false;
            atelier.Orbite?.VueDeFace();
            Change?.Invoke();
        }

        void Update()
        {
            if (pieces == null) return;
            float avant = Part;
            Part = Mathf.MoveTowards(Part, Actif ? 1f : 0f, Time.unscaledDeltaTime * 1.6f);
            if (Part <= 0f && avant <= 0f) return;
            float doux = Part * Part * (3f - 2f * Part);
            bool cache = Part > 0.02f;
            if (finitions) finitions.gameObject.SetActive(!cache);
            if (vitre && cache) vitre.gameObject.SetActive(false);
            Centres.Clear();
            foreach (Transform p in pieces)
            {
                var cible = p.GetComponent<CibleEmplacement>();
                if (cible == null || p.GetComponent<ArriveePiece>() != null) continue;
                if (!Ecarts.TryGetValue(cible.emplacement, out var ecart)) ecart = new Vector3(0f, 0f, -1.5f);
                p.localPosition = ecart * doux;
                var bornes = new Bounds();
                bool premier = true;
                foreach (var r in p.GetComponentsInChildren<Renderer>())
                {
                    if (premier) bornes = r.bounds; else bornes.Encapsulate(r.bounds);
                    premier = false;
                }
                if (!premier) Centres[cible.emplacement] = bornes.center;
            }
            // De retour en place : les cables et la vitre reviennent.
            if (Part <= 0f)
            {
                if (finitions) finitions.gameObject.SetActive(true);
                if (vitre) vitre.gameObject.SetActive(!atelier.Comprendre.Actif);
            }
        }
    }
}
