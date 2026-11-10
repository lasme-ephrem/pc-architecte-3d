using UnityEngine;

namespace PCArchitecte
{
    // Petits sons fabriques par le code : aucun fichier audio a importer.
    [RequireComponent(typeof(AudioSource))]
    public class Sons : MonoBehaviour
    {
        public enum Type { Selection, Pose, Retrait, Erreur }

        const int Frequence = 44100;
        AudioSource source;
        AudioClip selection, pose, retrait, erreur;

        void Awake() => Preparer();

        // Refait aussi les sons si l'editeur a recharge les scripts en pleine lecture.
        void Preparer()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            selection = Creer("Selection", 0.06f, t => Mathf.Sin(2 * Mathf.PI * 880f * t) * Declin(t, 0.06f) * 0.25f);
            pose = Creer("Pose", 0.22f, t =>
                (Mathf.Sin(2 * Mathf.PI * 170f * t) * Declin(t, 0.22f) + Bruit(t) * Declin(t, 0.03f) * 0.8f) * 0.5f);
            retrait = Creer("Retrait", 0.18f, t => Mathf.Sin(2 * Mathf.PI * (320f - 900f * t) * t) * Declin(t, 0.18f) * 0.35f);
            erreur = Creer("Erreur", 0.32f, t =>
                Mathf.Sign(Mathf.Sin(2 * Mathf.PI * (t < 0.16f ? 196f : 147f) * t)) * Declin(t % 0.16f, 0.16f) * 0.18f);
        }

        public void Jouer(Type type)
        {
            if (selection == null) Preparer();
            switch (type)
            {
                case Type.Selection: source.PlayOneShot(selection); break;
                case Type.Pose: source.PlayOneShot(pose); break;
                case Type.Retrait: source.PlayOneShot(retrait); break;
                case Type.Erreur: source.PlayOneShot(erreur); break;
            }
        }

        static float Declin(float t, float duree) => Mathf.Pow(Mathf.Clamp01(1f - t / duree), 2f);

        static float Bruit(float t) => Mathf.PerlinNoise(t * 9000f, 0.3f) * 2f - 1f;

        static AudioClip Creer(string nom, float duree, System.Func<float, float> onde)
        {
            int n = Mathf.CeilToInt(duree * Frequence);
            var donnees = new float[n];
            for (int i = 0; i < n; i++) donnees[i] = onde(i / (float)Frequence);
            var clip = AudioClip.Create(nom, n, 1, Frequence, false);
            clip.SetData(donnees, 0);
            return clip;
        }
    }
}
