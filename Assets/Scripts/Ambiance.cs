using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PCArchitecte
{
    // Ce qui rend l'image plus vraie : les reflets (une sonde qui photographie l'atelier),
    // deux grands panneaux lumineux derriere la camera qui se refletent dans le metal et le verre,
    // et le flou d'arriere-plan qui detache le PC du mur.
    public class Ambiance : MonoBehaviour
    {
        static Ambiance instance;
        ReflectionProbe sonde;
        DepthOfField flou;
        Bloom halo;
        Vignette vignettage;
        ColorAdjustments etalonnage;
        Tonemapping tonemapping;
        FilmGrain grain;
        ChromaticAberration lentille;
        ParticleSystem poussiere;
        Renderer panneauAccent;
        Material matPanneauAccent;
        static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
        Camera cam;
        Light soleil;
        float intensiteSoleilBase = 1.3f;
        Color solAmbiantBase;
        Color accentCible;
        Color accentActuel;
        float intensiteAccentCible = 1f;
        bool modeThermique;
        float prochainReflet = -1f;
        static readonly Vector3 Cible = new Vector3(-0.5f, 1.9f, 0f);

        void Awake()
        {
            instance = this;
            cam = Camera.main;
            accentCible = accentActuel = Palette.Accent;

            // Releve legerement la composante sol de l'ambiant pour eviter des ombres bouchees sous le boitier.
            solAmbiantBase = Color.Lerp(Palette.SolAmbiant, Palette.Bois, 0.24f);
            RenderSettings.ambientGroundColor = solAmbiantBase;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { soleil = l; intensiteSoleilBase = l.intensity; break; }

            // Panneaux lumineux de studio : jamais dans le champ (derriere/sous la camera), seulement dans les reflets.
            Panneau("Panneau froid", new Vector3(-7f, 9f, -17f), new Vector3(12f, 7f, 0.2f), Color.Lerp(Palette.CielAmbiant, Color.white, 0.5f), 2.1f);
            Panneau("Panneau chaud", new Vector3(10f, 5f, -15f), new Vector3(5f, 6f, 0.2f), Palette.LumiereCle, 1.65f);
            Panneau("Plafond", new Vector3(0f, 14f, -4f), new Vector3(16f, 0.2f, 10f), Palette.HorizonAmbiant, 0.95f);
            // Panneau de rebond bas de studio discret : releve les reflets metalliques sans creer de halo blanc sur la vitre.
            panneauAccent = Panneau(@"Reflet sol", new Vector3(0f, -3.6f, -11.5f), new Vector3(14f, 0.25f, 8f), Color.Lerp(Palette.LumiereCle, Palette.Accent, 0.22f), 0.55f);
            if (panneauAccent != null && panneauAccent.sharedMaterial != null)
            {
                matPanneauAccent = new Material(panneauAccent.sharedMaterial) { name = "RefletSolLive" };
                panneauAccent.sharedMaterial = matPanneauAccent;
            }

            var objet = new GameObject("Sonde de reflets");
            objet.transform.SetParent(transform, false);
            objet.transform.position = new Vector3(0f, 2.6f, -2.6f);
            sonde = objet.AddComponent<ReflectionProbe>();
            sonde.mode = ReflectionProbeMode.Realtime;
            sonde.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            sonde.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            sonde.size = new Vector3(44f, 30f, 44f);
            sonde.boxProjection = false;
            sonde.hdr = true;
            sonde.clearFlags = ReflectionProbeClearFlags.SolidColor;
            sonde.backgroundColor = Palette.Ombre;
            sonde.nearClipPlane = 0.3f;
            sonde.farClipPlane = 60f;
            sonde.intensity = 1.08f;

            Poussiere();

            var volume = FindAnyObjectByType<Volume>();
            if (volume != null)
            {
                var profil = volume.profile;
                profil.TryGet(out flou);
                if (!profil.TryGet(out tonemapping)) tonemapping = profil.Add<Tonemapping>(true);
                tonemapping.mode.Override(TonemappingMode.ACES);

                if (!profil.TryGet(out halo)) halo = profil.Add<Bloom>(true);
                halo.threshold.Override(1.14f);
                halo.intensity.Override(0.29f);
                halo.scatter.Override(0.62f);
                halo.highQualityFiltering.Override(true);

                if (!profil.TryGet(out vignettage)) vignettage = profil.Add<Vignette>(true);
                vignettage.intensity.Override(0.21f);
                vignettage.smoothness.Override(0.38f);
                vignettage.color.Override(new Color(0.03f, 0.05f, 0.08f, 1f));

                if (!profil.TryGet(out etalonnage)) etalonnage = profil.Add<ColorAdjustments>(true);
                etalonnage.postExposure.Override(0.10f);
                etalonnage.contrast.Override(7f);
                etalonnage.saturation.Override(6f);

                if (profil.TryGet(out lentille)) lentille.intensity.Override(0.012f);
                if (profil.TryGet(out grain)) grain.intensity.Override(0.07f);
            }
            AppliquerQualite(Mathf.Clamp(Sauvegardes.Reglages.qualite, 0, 2));
            Palette.ThemeChange += SurThemeChange;
            SurThemeChange(Palette.ThemeActuel);
            Rafraichir();
        }

        void OnDestroy()
        {
            Palette.ThemeChange -= SurThemeChange;
            if (instance == this) instance = null;
        }

        void SurThemeChange(ThemeUi theme)
        {
            if (modeThermique) return;
            switch (theme)
            {
                case ThemeUi.StudioClair:
                    accentCible = new Color(0.75f, 0.92f, 0.96f);
                    if (soleil != null) soleil.intensity = intensiteSoleilBase * 1.12f;
                    if (etalonnage != null) etalonnage.postExposure.Override(0.18f);
                    break;
                case ThemeUi.CarboneNeon:
                    accentCible = new Color(0.00f, 0.90f, 1.00f);
                    if (soleil != null) soleil.intensity = intensiteSoleilBase * 0.92f;
                    if (etalonnage != null) etalonnage.postExposure.Override(0.05f);
                    break;
                case ThemeUi.Blueprint:
                    accentCible = new Color(0.22f, 0.74f, 0.97f);
                    if (soleil != null) soleil.intensity = intensiteSoleilBase * 0.96f;
                    if (etalonnage != null) etalonnage.postExposure.Override(0.08f);
                    break;
                default:
                    accentCible = Palette.Accent;
                    if (soleil != null) soleil.intensity = intensiteSoleilBase;
                    if (etalonnage != null) etalonnage.postExposure.Override(0.10f);
                    break;
            }
            Rafraichir();
        }

        // Quelques grains de poussiere qui derivent dans le faisceau de la lampe.
        void Poussiere()
        {
            var objet = new GameObject("Poussiere");
            objet.transform.SetParent(transform, false);
            objet.transform.position = new Vector3(2.4f, 3.2f, 0.4f);
            poussiere = objet.AddComponent<ParticleSystem>();
            var principal = poussiere.main;
            principal.startLifetime = new ParticleSystem.MinMaxCurve(9f, 16f);
            principal.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            principal.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            principal.startColor = Palette.Alpha(Palette.LumiereCle, 0.5f);
            principal.maxParticles = 90;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.prewarm = true;
            var emission = poussiere.emission;
            emission.rateOverTime = 7f;
            var forme = poussiere.shape;
            forme.shapeType = ParticleSystemShapeType.Box;
            forme.scale = new Vector3(8f, 4.5f, 4f);
            var bruit = poussiere.noise;
            bruit.enabled = true;
            bruit.strength = 0.06f;
            bruit.frequency = 0.3f;
            var teinte = poussiere.colorOverLifetime;
            teinte.enabled = true;
            var degrade = new Gradient();
            degrade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            teinte.color = degrade;
            var rendu = objet.GetComponent<ParticleSystemRenderer>();
            rendu.sharedMaterial = Formes.Lumineux(Palette.LumiereCle, 0.6f);
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
        }

        Renderer Panneau(string nom, Vector3 position, Vector3 taille, Color couleur, float intensite)
        {
            var p = Formes.Bloc(transform, nom, position, taille, Formes.Lumineux(couleur, intensite));
            Destroy(p.GetComponent<Collider>());
            var rendu = p.GetComponent<Renderer>();
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            return rendu;
        }

        // Adapte doucement la lumiere d'ambiance et les particules au theme / humeur RGB choisi.
        public static void AppliquerHumeur(Color accentRgb, float intensite01 = 1f)
        {
            if (instance == null) return;
            instance.accentCible = accentRgb;
            instance.intensiteAccentCible = Mathf.Clamp01(intensite01);
        }

        // Bascule l'ambiance post-traitement / studio pour le mode Vision Thermique IR.
        public static void AppliquerModeThermique(bool actif)
        {
            if (instance == null) return;
            instance.modeThermique = actif;
            if (instance.soleil != null) instance.soleil.intensity = actif ? instance.intensiteSoleilBase * 0.25f : instance.intensiteSoleilBase;
            if (instance.halo != null)
            {
                instance.halo.threshold.Override(actif ? 0.94f : 1.14f);
                instance.halo.intensity.Override(actif ? 0.44f : 0.29f);
            }
            if (instance.vignettage != null) instance.vignettage.intensity.Override(actif ? 0.32f : 0.21f);
            if (instance.etalonnage != null)
            {
                instance.etalonnage.postExposure.Override(actif ? -0.10f : 0.10f);
                instance.etalonnage.contrast.Override(actif ? 14f : 7f);
                instance.etalonnage.saturation.Override(actif ? 12f : 6f);
            }
        }

        // Les reflets sont refaits un instant apres un changement, quand la piece a fini d'arriver.
        public static void Rafraichir()
        {
            if (instance != null) instance.prochainReflet = Time.unscaledTime + 0.7f;
        }

        // Le flou d'arriere-plan est regle pour l'atelier : on le coupe ailleurs (piece du setup).
        public static void FlouPermis(bool permis)
        {
            if (instance == null || instance.flou == null) return;
            instance.flou.active = permis && Mathf.Clamp(Sauvegardes.Reglages.qualite, 0, 2) == 2;
        }

        public static void AppliquerQualite(int niveau)
        {
            if (instance == null) return;
            instance.sonde.resolution = niveau == 0 ? 64 : niveau == 1 ? 128 : 256;
            if (instance.flou != null) instance.flou.active = niveau == 2;
            if (instance.poussiere != null) instance.poussiere.gameObject.SetActive(niveau > 0);
            Rafraichir();
        }

        void Update()
        {
            if (prochainReflet >= 0f && Time.unscaledTime >= prochainReflet)
            {
                prochainReflet = -1f;
                sonde.RenderProbe();
            }
            // Transition douce de la teinte d'ambiance selon le profil RGB / theme studio (sans allocation).
            float k = 1f - Mathf.Exp(-3.5f * Time.unscaledDeltaTime);
            accentActuel = Color.Lerp(accentActuel, accentCible, k);
            if (matPanneauAccent != null)
            {
                Color teinte = modeThermique ? new Color(0.08f, 0.14f, 0.28f) : Color.Lerp(Palette.LumiereCle, accentActuel, 0.22f * intensiteAccentCible);
                float intensite = modeThermique ? 0.35f : 0.55f;
                matPanneauAccent.SetColor(PropBaseColor, teinte);
                matPanneauAccent.SetColor(PropEmissionColor, teinte * (intensite * 0.5f));
            }
            if (poussiere != null)
            {
                var main = poussiere.main;
                main.startColor = Palette.Alpha(Color.Lerp(Palette.LumiereCle, accentActuel, 0.25f * intensiteAccentCible), modeThermique ? 0.15f : 0.48f);
            }
            // Le flou commence derriere le PC, quelle que soit la distance de la camera.
            if (flou != null && flou.active && cam != null)
            {
                float d = Vector3.Distance(cam.transform.position, Cible);
                flou.gaussianStart.value = d + 2.15f;
                flou.gaussianEnd.value = d + 7.5f;
            }
        }
    }
}
