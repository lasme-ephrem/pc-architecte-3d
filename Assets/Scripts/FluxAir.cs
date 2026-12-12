using UnityEngine;

namespace PCArchitecte
{
    // Simulation 3D des flux d'air : filets d'air frais bleu/cyan entrant par la facade (et le bas en boitier panoramique),
    // qui se rechauffent en ambre/corail au contact du CPU et du GPU avant de sortir par l'arriere et le haut.
    // Debit, vitesse et teinte suivent en direct le nombre de ventilateurs, le type de refroidissement, la courbe BIOS et VisionThermique.
    public class FluxAir : MonoBehaviour
    {
        public bool ForceVisible { get; set; }

        Atelier atelier;
        ParticleSystem entreeFrontale, entreeBasse, echappementHaut, echappementArriere;
        Material matFrais, matChaud;
        Mesh mailleFilet;
        float tempsMesure;
        Mesures mesuresCache;

        static readonly Color BleuFrais = new Color(0.18f, 0.80f, 1.00f);
        static readonly Color CyanFrais = new Color(0.32f, 0.96f, 0.86f);
        static readonly Color AmbreChaud = new Color(1.00f, 0.72f, 0.24f);
        static readonly Color CorailChaud = new Color(1.00f, 0.36f, 0.28f);
        static readonly Color RougeCritique = new Color(1.00f, 0.18f, 0.16f);

        void Start()
        {
            atelier = GetComponent<Atelier>();
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mailleFilet = sphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(sphere);

            matFrais = new Material(Formes.Lumineux(BleuFrais, 2.6f)) { name = "FluxAirFrais" };
            matChaud = new Material(Formes.Lumineux(AmbreChaud, 2.6f)) { name = "FluxAirChaud" };

            // Entree d'air frais par la facade (+X -> centre)
            entreeFrontale = Creer(@"Air frais facade", matFrais, BleuFrais, CyanFrais,
                new Vector3(2.05f, 2.35f, -0.05f), new Vector3(0.14f, 3.2f, 1.15f),
                new Vector3(-2.15f, 0.12f, 0f), 1.45f, 0.14f);

            // Entree basse (boitier panoramique / flux vertical vers le GPU)
            entreeBasse = Creer(@"Air frais bas", matFrais, BleuFrais, CyanFrais,
                new Vector3(0.95f, 0.35f, -0.10f), new Vector3(1.55f, 0.10f, 0.95f),
                new Vector3(-0.45f, 1.45f, 0f), 1.35f, 0.12f);

            // Extraction chaude superieure (radiateur AIO / ventilateurs haut)
            echappementHaut = Creer(@"Air chaud haut", matChaud, AmbreChaud, CorailChaud,
                new Vector3(-0.35f, 2.85f, -0.08f), new Vector3(2.2f, 1.0f, 0.95f),
                new Vector3(-0.35f, 1.75f, 0f), 1.35f, 0.18f);

            // Extraction chaude arriere (ventirad tour / ventilateur arriere)
            echappementArriere = Creer(@"Air chaud arriere", matChaud, AmbreChaud, CorailChaud,
                new Vector3(-0.85f, 2.45f, -0.10f), new Vector3(1.1f, 1.8f, 0.95f),
                new Vector3(-2.05f, 0.52f, 0f), 1.25f, 0.15f);
        }

        ParticleSystem Creer(string nom, Material mat, Color debut, Color fin, Vector3 centre, Vector3 volume, Vector3 vitesse, float duree, float turbulence)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = centre;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var principal = ps.main;
            principal.loop = true;
            principal.playOnAwake = false;
            principal.startLifetime = new ParticleSystem.MinMaxCurve(duree * 0.82f, duree * 1.12f);
            principal.startSpeed = 0f;
            principal.startSize3D = true;
            principal.startSizeX = 0.042f;
            principal.startSizeY = 0.042f;
            principal.startSizeZ = 0.32f;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = 240;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var forme = ps.shape;
            forme.shapeType = ParticleSystemShapeType.Box;
            forme.scale = volume;

            var mouvement = ps.velocityOverLifetime;
            mouvement.enabled = true;
            mouvement.space = ParticleSystemSimulationSpace.World;
            mouvement.x = vitesse.x;
            mouvement.y = vitesse.y;
            mouvement.z = vitesse.z;

            var bruit = ps.noise;
            bruit.enabled = true;
            bruit.strength = turbulence;
            bruit.frequency = 0.75f;
            bruit.scrollSpeed = 0.4f;

            var taille = ps.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.18f, 1f), new Keyframe(0.80f, 0.9f), new Keyframe(1f, 0f)));

            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(debut, 0f), new GradientColorKey(fin, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.2f), new GradientAlphaKey(0.85f, 0.8f), new GradientAlphaKey(0f, 1f) });
            couleur.color = grad;

            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Mesh;
            rendu.mesh = mailleFilet;
            rendu.alignment = ParticleSystemRenderSpace.Velocity;
            rendu.sharedMaterial = mat;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            return ps;
        }

        void Update()
        {
            if (atelier == null) return;
            var config = atelier.Config;
            var boitier = config.Obtenir(Emplacement.Boitier);
            bool thermique = VisionThermique.EstActif;
            bool visibleAtelier = atelier.Etat == EtatJeu.Atelier || atelier.Etat == EtatJeu.Pause;
            bool tourne = boitier != null && visibleAtelier && (Rotor.Vitesse > 0.1f || thermique || ForceVisible);

            if (!tourne)
            {
                Regler(entreeFrontale, 0f, 1f);
                Regler(entreeBasse, 0f, 1f);
                Regler(echappementHaut, 0f, 1f);
                Regler(echappementArriere, 0f, 1f);
                return;
            }

            if (mesuresCache == null || Time.unscaledTime >= tempsMesure)
            {
                tempsMesure = Time.unscaledTime + 0.45f;
                mesuresCache = Mesures.Calculer(config);
            }

            // Calcul dynamique du debit et de la vitesse selon les ventilateurs, le refroidisseur et la courbe BIOS.
            var refroid = config.Obtenir(Emplacement.Refroidissement);
            var ventilation = config.Obtenir(Emplacement.Ventilation);
            bool aio = refroid != null && refroid.typeRefroidissement == TypeRefroidissement.Watercooling;
            bool panoramique = boitier.EstPanoramique || (boitier.modele != null && boitier.modele.StartsWith("boitier-panoramique"));
            int nbVentilos = (boitier.hauteur > 4.5f ? 4 : 3) + (ventilation != null ? ventilation.ventilateurs : 0) + (aio ? (refroid.radiateurMm >= 360 ? 3 : 2) : 1);

            float facteurCable = config.Faite(Finition.CableVentilateurs) ? 1f : 0.35f;
            float air = Mathf.Max(18f, mesuresCache.aeration) * facteurCable;
            float courbeBios = config.Bios.courbeVentiloAgressive ? 1.38f : config.Bios.courbe == 0 ? 0.78f : config.Bios.courbe == 2 ? 1.28f : 1.0f;
            float facteurRotor = Rotor.Vitesse > 0.1f ? Mathf.Clamp(Rotor.Vitesse / 4f, 0.65f, 1.85f) : 0.72f;
            float vitesseSim = Mathf.Clamp(courbeBios * facteurRotor * (0.78f + nbVentilos * 0.04f), 0.55f, 2.2f);
            float debitBase = air * 0.40f * facteurRotor * (0.75f + nbVentilos * 0.05f);

            // Chaleur d'echappement : teinte dynamique selon la temperature reelle CPU/GPU.
            float tempMax = Mathf.Max(mesuresCache.temperatureProcesseur, mesuresCache.temperatureCarteGraphique);
            float chaleur01 = Mathf.InverseLerp(45f, 88f, tempMax);
            Color teinteChaude = Color.Lerp(AmbreChaud, tempMax >= 82f ? RougeCritique : CorailChaud, chaleur01);
            if (matChaud != null)
            {
                matChaud.SetColor("_BaseColor", teinteChaude);
                matChaud.SetColor("_EmissionColor", teinteChaude * (thermique ? 1.65f : 1.3f));
            }

            // En boitier panoramique, le flux lateral + flux bas remplacent la facade grillagee classique.
            Regler(entreeFrontale, debitBase * (panoramique ? 0.7f : 1.0f), vitesseSim);
            Regler(entreeBasse, panoramique ? debitBase * 0.65f : (ventilation != null ? debitBase * 0.25f : 0f), vitesseSim * 0.92f);

            // Un AIO ou des ventilateurs hauts concentrent l'extraction par le plafond ; un ventirad pousse surtout vers l'arriere.
            float partHaut = aio || ventilation != null ? 0.85f : 0.30f;
            float partArriere = aio ? 0.45f : 0.95f;
            Regler(echappementHaut, debitBase * partHaut, vitesseSim);
            Regler(echappementArriere, debitBase * partArriere, vitesseSim);
        }

        static void Regler(ParticleSystem ps, float debit, float vitesseSim)
        {
            if (ps == null) return;
            var main = ps.main;
            main.simulationSpeed = vitesseSim;
            var emission = ps.emission;
            emission.rateOverTime = debit;
            if (debit > 0.5f && !ps.isPlaying) ps.Play();
            else if (debit <= 0.5f && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
