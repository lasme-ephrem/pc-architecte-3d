using System;
using UnityEngine;

namespace PCArchitecte
{
    public enum ModeRgb { Fixe, Respiration, ArcEnCiel, Thermique, Impulsion, Eteint }
    public enum EtatVitre { Claire, Fumee, Retiree }

    public struct PresetEsthetique
    {
        public string nom;
        public ModeRgb mode;
        public Color principale;
        public Color secondaire;
        public float luminosite;
        public EtatVitre vitre;
    }

    // Studio esthetique RGB & vitre laterale en temps reel.
    // Anime les zones lumineuses (ventilateurs, pompe AIO, RAM, GPU, carte mere, ruban d'etabli),
    // les lumieres interieures du boitier et la transparence/retrait de la vitre trempee.
    public class StudioEsthetique : MonoBehaviour
    {
        static StudioEsthetique instance;

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        public static readonly PresetEsthetique[] Presets =
        {
            new PresetEsthetique { nom = "Cyber Menthe", mode = ModeRgb.Respiration, principale = Hex("#63F5D0"), secondaire = Hex("#38BDF8"), luminosite = 1.0f, vitre = EtatVitre.Fumee },
            new PresetEsthetique { nom = "Glacier Blanc", mode = ModeRgb.Fixe, principale = Hex("#EAF6FF"), secondaire = Hex("#7DD3FC"), luminosite = 0.95f, vitre = EtatVitre.Claire },
            new PresetEsthetique { nom = "Forge Ambre", mode = ModeRgb.Impulsion, principale = Hex("#FFAE42"), secondaire = Hex("#FF5E3A"), luminosite = 1.0f, vitre = EtatVitre.Fumee },
            new PresetEsthetique { nom = "Néon Neural", mode = ModeRgb.ArcEnCiel, principale = Hex("#9E7BFF"), secondaire = Hex("#63F5D0"), luminosite = 1.05f, vitre = EtatVitre.Claire },
            new PresetEsthetique { nom = "Furtif Noir", mode = ModeRgb.Eteint, principale = Hex("#1F2937"), secondaire = Hex("#111827"), luminosite = 0.0f, vitre = EtatVitre.Fumee },
            new PresetEsthetique { nom = "Spectre Thermique", mode = ModeRgb.Thermique, principale = Hex("#38BDF8"), secondaire = Hex("#FF5E3A"), luminosite = 1.0f, vitre = EtatVitre.Claire },
        };

        public ModeRgb Mode { get; private set; } = ModeRgb.Respiration;
        public EtatVitre Vitre { get; private set; } = EtatVitre.Fumee;
        public Color CouleurPrincipale { get; private set; } = Palette.Accent;
        public Color CouleurSecondaire { get; private set; } = new Color(0.22f, 0.74f, 0.97f);
        public float Luminosite { get; private set; } = 1f;
        public string PresetActuel { get; private set; } = "Cyber Menthe";
        public event Action Change;

        Atelier atelier;
        float tempsTemp;
        float tempCpuCache = 48f;
        float tempGpuCache = 52f;

        void Awake()
        {
            instance = this;
            atelier = GetComponent<Atelier>();
            AppliquerVitre();
            AnimerZones(0f);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public void DefinirMode(ModeRgb mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            PresetActuel = "";
            AnimerZones(Time.unscaledTime);
            Change?.Invoke();
        }

        public void DefinirCouleurs(Color principale, Color secondaire)
        {
            CouleurPrincipale = principale;
            CouleurSecondaire = secondaire;
            Formes.CouleurEclairage = principale;
            PresetActuel = "";
            Ambiance.AppliquerHumeur(principale, Mode == ModeRgb.Eteint ? 0f : Luminosite);
            AnimerZones(Time.unscaledTime);
            Change?.Invoke();
        }

        public void DefinirCouleurPrincipale(Color c) => DefinirCouleurs(c, CouleurSecondaire);

        public void DefinirCouleurSecondaire(Color c) => DefinirCouleurs(CouleurPrincipale, c);

        public void DefinirLuminosite(float valeur01)
        {
            Luminosite = Mathf.Clamp(valeur01, 0f, 1.5f);
            PresetActuel = "";
            Ambiance.AppliquerHumeur(CouleurPrincipale, Mode == ModeRgb.Eteint ? 0f : Mathf.Clamp01(Luminosite));
            AnimerZones(Time.unscaledTime);
            Change?.Invoke();
        }

        public void DefinirVitre(EtatVitre etat)
        {
            if (Vitre == etat) return;
            Vitre = etat;
            PresetActuel = "";
            AppliquerVitre();
            Change?.Invoke();
        }

        public bool AppliquerPreset(string nom)
        {
            if (string.IsNullOrWhiteSpace(nom)) return false;
            for (int i = 0; i < Presets.Length; i++)
            {
                if (!string.Equals(Presets[i].nom, nom, StringComparison.OrdinalIgnoreCase)) continue;
                var p = Presets[i];
                Mode = p.mode;
                CouleurPrincipale = p.principale;
                CouleurSecondaire = p.secondaire;
                Luminosite = p.luminosite;
                Vitre = p.vitre;
                PresetActuel = p.nom;
                Formes.CouleurEclairage = p.mode == ModeRgb.Eteint ? Palette.TexteDoux : p.principale;
                Ambiance.AppliquerHumeur(p.principale, p.mode == ModeRgb.Eteint ? 0f : Mathf.Clamp01(p.luminosite));
                AppliquerVitre();
                AnimerZones(Time.unscaledTime);
                Change?.Invoke();
                return true;
            }
            return false;
        }

        public void ReappliquerApresReconstruction()
        {
            AppliquerVitre();
            AnimerZones(Time.unscaledTime);
        }

        public static void AppliquerEtatVitreActuel(GameObject vitre)
        {
            if (instance != null) instance.AppliquerVitre(vitre);
            else if (vitre != null) Formes.ConfigurerVerre(new Color(0.05f, 0.07f, 0.09f), 0.16f, 0.96f);
        }

        void AppliquerVitre(GameObject cible = null)
        {
            var vitre = cible ?? ModelesPieces.VitreCourante;
            switch (Vitre)
            {
                case EtatVitre.Claire:
                    Formes.ConfigurerVerre(new Color(0.75f, 0.88f, 0.96f), 0.07f, 0.86f);
                    break;
                case EtatVitre.Fumee:
                    Formes.ConfigurerVerre(new Color(0.04f, 0.06f, 0.09f), 0.20f, 0.84f);
                    break;
                case EtatVitre.Retiree:
                    break;
            }
            if (vitre != null && !VisionThermique.EstActif)
                vitre.SetActive(Vitre != EtatVitre.Retiree);
        }

        void Update()
        {
            if (VisionThermique.EstActif) return;
            float t = Time.unscaledTime;
            if (Mode == ModeRgb.Thermique && atelier != null && t >= tempsTemp)
            {
                tempsTemp = t + 0.5f;
                var m = Mesures.Calculer(atelier.Config);
                tempCpuCache = m.temperatureProcesseur > 1f ? m.temperatureProcesseur : 42f;
                tempGpuCache = m.temperatureCarteGraphique > 1f ? m.temperatureCarteGraphique : 45f;
            }
            AnimerZones(t);
        }

        void AnimerZones(float t)
        {
            if (VisionThermique.EstActif) return;
            float lum = Mode == ModeRgb.Eteint ? 0f : Mathf.Max(0f, Luminosite);
            float chargeVitesse = Mathf.Clamp(Rotor.Vitesse / 5f, 0.6f, 2.2f);

            Color cBoitier = EvaluerZone(t, 0.00f, chargeVitesse, tempCpuCache);
            Color cRefroid = EvaluerZone(t, 0.18f, chargeVitesse, tempCpuCache);
            Color cMemoire = EvaluerZone(t, 0.34f, chargeVitesse, (tempCpuCache + tempGpuCache) * 0.5f);
            Color cGpu = EvaluerZone(t, 0.52f, chargeVitesse, tempGpuCache);
            Color cCarteMere = EvaluerZone(t, 0.68f, chargeVitesse, tempCpuCache);
            Color cBureau = EvaluerZone(t, 0.84f, chargeVitesse, (tempCpuCache + tempGpuCache) * 0.5f);

            float iBase = EvaluerIntensite(t, chargeVitesse) * lum;
            Formes.MettreAJourRgb(ZoneRgb.Boitier, cBoitier, 3.8f * iBase);
            Formes.MettreAJourRgb(ZoneRgb.Refroidissement, cRefroid, 3.6f * iBase);
            Formes.MettreAJourRgb(ZoneRgb.Memoire, cMemoire, 3.1f * iBase);
            Formes.MettreAJourRgb(ZoneRgb.Gpu, cGpu, 3.4f * iBase);
            Formes.MettreAJourRgb(ZoneRgb.CarteMere, cCarteMere, 2.8f * iBase);
            Formes.MettreAJourRgb(ZoneRgb.Bureau, cBureau, 1.9f * iBase);

            // Lumieres interieures du boitier : dosee pour garder le bas net sans surexposer le verre ni les coques blanches.
            var haut = ModelesPieces.LumiereInterieureHaute;
            if (haut != null)
            {
                bool furtif = Mode == ModeRgb.Eteint || lum <= 0.02f;
                haut.color = furtif ? Color.Lerp(Palette.CielAmbiant, Color.white, 0.72f) : Color.Lerp(Palette.BlancMateriau, cBoitier, 0.42f);
                haut.intensity = furtif ? 5.8f : Mathf.Lerp(6.8f, 9.2f, Mathf.Clamp01(iBase * 0.85f));
            }
            var bas = ModelesPieces.LumiereInterieureBasse;
            if (bas != null)
            {
                bool furtif = Mode == ModeRgb.Eteint || lum <= 0.02f;
                bas.color = furtif ? Color.Lerp(Palette.LumiereCle, Color.white, 0.50f) : Color.Lerp(Palette.LumiereCle, cGpu, 0.22f);
                bas.intensity = furtif ? 3.8f : Mathf.Lerp(4.0f, 5.2f, Mathf.Clamp01(iBase * 0.85f));
            }
            Decor.TeinterReflet(cBureau, Mode == ModeRgb.Eteint ? 0f : 0.22f * Mathf.Clamp01(lum));
            Ambiance.AppliquerHumeur(cBoitier, Mode == ModeRgb.Eteint ? 0f : Mathf.Clamp01(lum));
        }

        Color EvaluerZone(float t, float decalage, float vitesse, float tempZone)
        {
            switch (Mode)
            {
                case ModeRgb.Fixe:
                    return Color.Lerp(CouleurPrincipale, CouleurSecondaire, decalage > 0.3f && decalage < 0.7f ? 0.55f : 0f);
                case ModeRgb.Respiration:
                {
                    float s = 0.5f + 0.5f * Mathf.Sin(t * 1.45f - decalage * 2.4f);
                    return Color.Lerp(CouleurPrincipale, CouleurSecondaire, s * 0.65f);
                }
                case ModeRgb.ArcEnCiel:
                {
                    float h = Mathf.Repeat(t * 0.14f + decalage * 0.85f, 1f);
                    return Color.HSVToRGB(h, 0.76f, 1f);
                }
                case ModeRgb.Thermique:
                    return VisionThermique.CouleurTemperature(tempZone);
                case ModeRgb.Impulsion:
                {
                    float onde = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 3.1f * vitesse - decalage * Mathf.PI * 2f), 2.5f);
                    return Color.Lerp(CouleurSecondaire, CouleurPrincipale, onde);
                }
                default:
                    return Palette.Graphite;
            }
        }

        float EvaluerIntensite(float t, float vitesse)
        {
            switch (Mode)
            {
                case ModeRgb.Fixe: return 1.0f;
                case ModeRgb.Respiration: return 0.58f + 0.46f * (0.5f + 0.5f * Mathf.Sin(t * 1.35f));
                case ModeRgb.ArcEnCiel: return 0.96f;
                case ModeRgb.Thermique: return 0.95f + 0.15f * Mathf.Sin(t * 2.4f);
                case ModeRgb.Impulsion: return 0.62f + 0.52f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.8f * vitesse), 2f);
                default: return 0f;
            }
        }
    }
}
