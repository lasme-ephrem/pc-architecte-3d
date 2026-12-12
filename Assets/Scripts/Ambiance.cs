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
        ParticleSystem poussiere;
        Camera cam;
        float prochainReflet = -1f;
        static readonly Vector3 Cible = new Vector3(-0.5f, 1.9f, 0f);

        void Awake()
        {
            instance = this;
            cam = Camera.main;

            // Panneaux lumineux de studio : jamais dans le champ (ils sont derriere la camera), seulement dans les reflets.
            Panneau("Panneau froid", new Vector3(-7f, 9f, -17f), new Vector3(12f, 7f, 0.2f), Color.Lerp(Palette.CielAmbiant, Color.white, 0.5f), 2.2f);
            Panneau("Panneau chaud", new Vector3(10f, 5f, -15f), new Vector3(5f, 6f, 0.2f), Palette.LumiereCle, 1.6f);
            Panneau("Plafond", new Vector3(0f, 14f, -4f), new Vector3(16f, 0.2f, 10f), Palette.HorizonAmbiant, 0.9f);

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
            sonde.intensity = 1f;

            Poussiere();

            var volume = FindAnyObjectByType<Volume>();
            if (volume != null)
            {
                var profil = volume.profile;
                profil.TryGet(out flou);
                if (profil.TryGet(out Bloom halo))
                {
                    halo.threshold.Override(0.98f);
                    halo.intensity.Override(0.48f);
                }
                if (profil.TryGet(out ChromaticAberration lentille)) lentille.intensity.Override(0.018f);
                if (profil.TryGet(out ColorAdjustments etalonnage))
                {
                    etalonnage.contrast.Override(10);
                    etalonnage.saturation.Override(-6);
                }
            }
            AppliquerQualite(Mathf.Clamp(Sauvegardes.Reglages.qualite, 0, 2));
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

        void Panneau(string nom, Vector3 position, Vector3 taille, Color couleur, float intensite)
        {
            var p = Formes.Bloc(transform, nom, position, taille, Formes.Lumineux(couleur, intensite));
            Destroy(p.GetComponent<Collider>());
            var rendu = p.GetComponent<Renderer>();
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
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
