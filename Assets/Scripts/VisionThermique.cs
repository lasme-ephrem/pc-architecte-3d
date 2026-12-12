using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Point de mesure thermique projetable en 2D par l'interface (etiquettes °C flottantes).
    public struct PointThermique
    {
        public Emplacement emplacement;
        public string nom;
        public float temperatureC;
        public Vector3 positionMonde;
        public Color couleur;
    }

    // Mode Vision Thermique infrarouge (FLIR) temps reel sur le PC assemble.
    // Remplace temporairement les materiaux des pieces montees par une carte thermique scientifique
    // et restaure les materiaux d'origine sans aucune perte a la desactivation.
    public class VisionThermique : MonoBehaviour
    {
        static VisionThermique instance;
        public static bool EstActif => instance != null && instance.Actif;

        public bool Actif { get; private set; }
        public float TempMin { get; private set; } = 25f;
        public float TempMax { get; private set; } = 90f;
        public IReadOnlyList<PointThermique> Points => points;
        public event Action Change;

        readonly List<PointThermique> points = new List<PointThermique>();
        readonly Dictionary<Renderer, Material[]> originaux = new Dictionary<Renderer, Material[]>();
        readonly Dictionary<Emplacement, float> temperatures = new Dictionary<Emplacement, float>();

        Atelier atelier;
        StudioEsthetique studio;
        bool abonne;
        bool besoinRafraichir;
        float tempsActualisation;

        // Palette scientifique infrarouge : bleu profond (25 C) -> cyan (40 C) -> emeraude (52 C) -> ambre (68 C) -> cramoisi (82 C) -> blanc incandescent (92 C+).
        static readonly (float t, Color c)[] PaliersIR =
        {
            (25f, new Color(0.07f, 0.14f, 0.48f)),
            (36f, new Color(0.05f, 0.56f, 0.88f)),
            (45f, new Color(0.04f, 0.80f, 0.68f)),
            (54f, new Color(0.32f, 0.86f, 0.36f)),
            (64f, new Color(0.96f, 0.78f, 0.14f)),
            (74f, new Color(0.98f, 0.42f, 0.10f)),
            (84f, new Color(0.94f, 0.14f, 0.18f)),
            (94f, new Color(1.00f, 0.94f, 0.84f)),
        };

        void Awake()
        {
            instance = this;
            atelier = GetComponent<Atelier>();
            studio = GetComponent<StudioEsthetique>();
        }

        void Start()
        {
            if (atelier == null) atelier = GetComponent<Atelier>();
            if (studio == null) studio = GetComponent<StudioEsthetique>();
            SAbbonner();
        }

        void SAbbonner()
        {
            if (abonne || atelier == null) return;
            abonne = true;
            atelier.Config.Changee += SurChangementConfig;
            atelier.Config.BiosChange += SurChangementBios;
            atelier.EtatChange += SurChangementEtat;
        }

        void OnDestroy()
        {
            if (Actif) Activer(false);
            if (abonne && atelier != null)
            {
                atelier.Config.Changee -= SurChangementConfig;
                atelier.Config.BiosChange -= SurChangementBios;
                atelier.EtatChange -= SurChangementEtat;
            }
            if (instance == this) instance = null;
        }

        void SurChangementConfig(Emplacement? _) { if (Actif) besoinRafraichir = true; }
        void SurChangementBios() { if (Actif) besoinRafraichir = true; }

        void SurChangementEtat()
        {
            if (Actif && atelier != null && atelier.Etat != EtatJeu.Atelier && atelier.Etat != EtatJeu.Pause)
                Activer(false);
        }

        public void Basculer() => Activer(!Actif);

        public void Activer(bool etat)
        {
            if (Actif == etat) return;
            Actif = etat;
            if (Actif)
            {
                Decor.Attenuer(0.22f);
                Ambiance.AppliquerModeThermique(true);
                if (ModelesPieces.LumiereInterieureHaute != null) ModelesPieces.LumiereInterieureHaute.intensity = 2.2f;
                if (ModelesPieces.LumiereInterieureBasse != null) ModelesPieces.LumiereInterieureBasse.intensity = 2.5f;
                AppliquerVisibiliteVitre(ModelesPieces.VitreCourante);
                if (atelier != null) Rafraichir(atelier.Config);
                if (atelier != null && atelier.Sons != null) atelier.Sons.Jouer(Sons.Type.Thermique);
            }
            else
            {
                RestaurerMateriaux();
                points.Clear();
                Decor.Attenuer(1f);
                Ambiance.AppliquerModeThermique(false);
                if (studio == null && atelier != null) studio = atelier.GetComponent<StudioEsthetique>();
                if (studio != null) studio.ReappliquerApresReconstruction();
                else if (ModelesPieces.VitreCourante != null) ModelesPieces.VitreCourante.SetActive(true);
                if (atelier != null && atelier.Sons != null) atelier.Sons.Jouer(Sons.Type.Fermer);
            }
            Change?.Invoke();
        }

        public static void AppliquerVisibiliteVitre(GameObject vitre)
        {
            if (vitre == null) return;
            if (EstActif) vitre.SetActive(false);
        }

        // Convertit une temperature (°C) en couleur scientifique infrarouge.
        public static Color CouleurTemperature(float tempC)
        {
            if (tempC <= PaliersIR[0].t) return PaliersIR[0].c;
            int dernier = PaliersIR.Length - 1;
            if (tempC >= PaliersIR[dernier].t) return PaliersIR[dernier].c;
            for (int i = 0; i < dernier; i++)
            {
                if (tempC <= PaliersIR[i + 1].t)
                {
                    float u = (tempC - PaliersIR[i].t) / (PaliersIR[i + 1].t - PaliersIR[i].t);
                    return Color.Lerp(PaliersIR[i].c, PaliersIR[i + 1].c, u);
                }
            }
            return PaliersIR[dernier].c;
        }

        // Calcule la carte thermique de chaque piece et met a jour les materiaux 3D ainsi que les points d'etiquettes.
        public void Rafraichir(Configuration config, Mesures mesures = null)
        {
            points.Clear();
            temperatures.Clear();
            if (config == null) return;
            var m = mesures ?? Mesures.Calculer(config);
            CalculerTemperatures(config, m);

            if (!Actif) return;

            NettoyerOriginauxDetruits();
            Transform racinePieces = transform.Find("Pieces");
            if (racinePieces == null)
            {
                // En mode test sans scene 3D, on remplit tout de meme les points theoriques.
                RemplirPointsTheoriques(config);
                return;
            }

            float minT = 999f, maxT = -999f;
            foreach (Transform enfant in racinePieces)
            {
                var cible = enfant.GetComponent<CibleEmplacement>();
                if (cible == null)
                {
                    // La seconde carte graphique est enveloppee dans un groupe support.
                    cible = enfant.GetComponentInChildren<CibleEmplacement>();
                }
                if (cible == null) continue;
                var e = cible.emplacement;
                var piece = config.Obtenir(e);
                if (piece == null) continue;

                float temp = temperatures.TryGetValue(e, out float t) ? t : m.temperatureBoitier;
                if (temp < minT) minT = temp;
                if (temp > maxT) maxT = temp;
                Color couleur = CouleurTemperature(temp);

                // Teinte tous les renderers de cette piece (en sauvegardant leurs materiaux d'origine).
                bool boitier = e == Emplacement.Boitier;
                float emission = boitier ? 0.55f : Mathf.Lerp(0.85f, 1.85f, Mathf.InverseLerp(30f, 92f, temp));
                int clePalier = (boitier ? 1000 : 0) + Mathf.RoundToInt(temp * 0.5f);
                var matIr = Formes.Thermique(couleur, emission, clePalier);

                var bornes = new Bounds();
                bool premier = true;
                foreach (var rendu in enfant.GetComponentsInChildren<Renderer>())
                {
                    if (!originaux.ContainsKey(rendu))
                        originaux[rendu] = (Material[])rendu.sharedMaterials.Clone();
                    int nb = rendu.sharedMaterials.Length;
                    var remplaces = new Material[nb];
                    for (int i = 0; i < nb; i++) remplaces[i] = matIr;
                    rendu.sharedMaterials = remplaces;
                    if (premier) { bornes = rendu.bounds; premier = false; }
                    else bornes.Encapsulate(rendu.bounds);
                }

                // On expose les etiquettes pour les composants majeurs sans chevauchement (en excluant l'ecran externe).
                if (e != Emplacement.Ecran && !premier)
                {
                    Vector3 pos = PositionEtiquette(e, bornes, config);
                    points.Add(new PointThermique
                    {
                        emplacement = e,
                        nom = Catalogue.Nom(e),
                        temperatureC = temp,
                        positionMonde = pos,
                        couleur = couleur
                    });
                }
            }

            if (minT < maxT)
            {
                TempMin = Mathf.Min(25f, Mathf.Floor(minT));
                TempMax = Mathf.Max(85f, Mathf.Ceil(maxT));
            }
            if (ModelesPieces.VitreCourante != null) ModelesPieces.VitreCourante.SetActive(false);
        }

        static Vector3 PositionEtiquette(Emplacement e, Bounds bornes, Configuration c)
        {
            switch (e)
            {
                case Emplacement.Processeur: return ModelesPieces.PositionSocket + new Vector3(-0.32f, 0.12f, -0.45f);
                case Emplacement.Refroidissement: return ModelesPieces.PositionSocket + new Vector3(0.42f, 0.72f, -0.35f);
                case Emplacement.CarteMere: return new Vector3(-1.45f, 3.65f, 0.35f);
                case Emplacement.Memoire: return new Vector3(0.18f, 3.15f, 0.25f);
                case Emplacement.Stockage: return new Vector3(-1.05f, 2.55f, 0.35f);
                case Emplacement.CarteGraphique: return new Vector3(-0.55f, 1.98f, -0.55f);
                case Emplacement.CarteGraphique2: return new Vector3(-0.55f, 1.98f - ModelesPieces.EcartSecondeCarte, -0.55f);
                case Emplacement.Alimentation: return new Vector3(-1.45f, 0.58f, -0.55f);
                case Emplacement.Boitier: return new Vector3(1.85f, 3.65f, -0.55f);
                default: return bornes.center;
            }
        }

        void RemplirPointsTheoriques(Configuration config)
        {
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                if (e == Emplacement.Ecran || config.Obtenir(e) == null) continue;
                float temp = temperatures.TryGetValue(e, out float t) ? t : 32f;
                points.Add(new PointThermique
                {
                    emplacement = e,
                    nom = Catalogue.Nom(e),
                    temperatureC = temp,
                    positionMonde = ModelesPieces.PositionRepere(e, config),
                    couleur = CouleurTemperature(temp)
                });
            }
        }

        // Lit directement la carte thermique V5 de Mesures (exacte au dixieme de degre avec l'interface et l'overclocking).
        void CalculerTemperatures(Configuration c, Mesures m)
        {
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                float t = m.TemperatureDe(e);
                if (t < 15f) t = m.temperatureBoitier > 15f ? m.temperatureBoitier : 28f;
                temperatures[e] = t;
            }
        }

        void RestaurerMateriaux()
        {
            foreach (var paire in originaux)
                if (paire.Key != null && paire.Value != null)
                    paire.Key.sharedMaterials = paire.Value;
            originaux.Clear();
        }

        void NettoyerOriginauxDetruits()
        {
            List<Renderer> morts = null;
            foreach (var cle in originaux.Keys)
            {
                if (cle != null) continue;
                if (morts == null) morts = new List<Renderer>();
                morts.Add(cle);
            }
            if (morts != null)
                foreach (var r in morts) originaux.Remove(r);
        }

        void LateUpdate()
        {
            if (!Actif || atelier == null) return;
            if (besoinRafraichir)
            {
                besoinRafraichir = false;
                Rafraichir(atelier.Config);
                Change?.Invoke();
                return;
            }
            // Rafraichissement periodique leger (toutes les 0.75s) quand le PC tourne ou en stress test OC.
            if (Time.unscaledTime >= tempsActualisation)
            {
                tempsActualisation = Time.unscaledTime + 0.75f;
                Rafraichir(atelier.Config);
            }
        }
    }
}
