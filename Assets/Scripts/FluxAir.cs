using UnityEngine;

namespace PCArchitecte
{
    // Rend l'air visible quand le PC tourne : des grains frais entrent par la facade,
    // traversent le boitier et ressortent rechauffes par l'arriere et le dessus.
    public class FluxAir : MonoBehaviour
    {
        Atelier atelier;
        ParticleSystem frais, chaud;

        void Start()
        {
            atelier = GetComponent<Atelier>();
            // Air frais : de la facade (x = +2) vers le centre du boitier.
            frais = Creer("Air frais", Palette.Accent, new Vector3(2.0f, 2.3f, 0f), new Vector3(0.1f, 3.4f, 1.3f), new Vector3(-1.5f, 0.05f, 0f), 1.9f);
            // Air chaud : du centre vers l'arriere, en montant.
            chaud = Creer("Air chaud", Palette.Attention, new Vector3(-0.4f, 2.6f, -0.1f), new Vector3(1.6f, 2.6f, 1.2f), new Vector3(-1.2f, 0.55f, 0f), 1.9f);
        }

        ParticleSystem Creer(string nom, Color couleur, Vector3 centre, Vector3 volume, Vector3 vitesse, float duree)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = centre;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var principal = ps.main;
            principal.loop = true;
            principal.playOnAwake = false;
            principal.startLifetime = duree;
            principal.startSpeed = 0f;
            principal.startSize = 0.07f;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = 300;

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

            // Les grains naissent et meurent en fondu de taille, sans apparition brusque.
            var taille = ps.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.2f, 1), new Keyframe(0.8f, 1), new Keyframe(1, 0)));

            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Mesh;
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rendu.mesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(sphere);
            rendu.sharedMaterial = Formes.Lumineux(couleur, 2.2f);
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        void Update()
        {
            var config = atelier.Config;
            bool boitier = config.Obtenir(Emplacement.Boitier) != null;
            bool tourne = Rotor.Vitesse > 0.1f && boitier && atelier.Etat != EtatJeu.Titre && atelier.Etat != EtatJeu.Defis;
            // Le debit visible suit l'aeration reelle : un boitier ferme ou des ventilateurs debranches laissent passer peu d'air.
            float air = tourne ? Mesures.Calculer(config).aeration * (config.Faite(Finition.CableVentilateurs) ? 1f : 0.35f) : 0f;
            float debit = air * 0.45f * Mathf.Clamp(Rotor.Vitesse / 4f, 0.5f, 1.8f);
            Regler(frais, debit);
            Regler(chaud, debit * 0.8f);
        }

        static void Regler(ParticleSystem ps, float debit)
        {
            var emission = ps.emission;
            emission.rateOverTime = debit;
            if (debit > 0.5f && !ps.isPlaying) ps.Play();
            else if (debit <= 0.5f && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
