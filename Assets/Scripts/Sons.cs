using UnityEngine;

namespace PCArchitecte
{
    // Tous les sons du jeu sont fabriques par le code : aucun fichier audio a importer.
    // Trois sources : les effets, la musique d'ambiance, et le souffle des ventilateurs quand le PC tourne.
    public class Sons : MonoBehaviour
    {
        public enum Type { Selection, Pose, Retrait, Erreur, Reussite, Etoile, Demarrage, Bip }

        const int Frequence = 44100;
        const int FrequenceMusique = 22050;

        AudioSource effets, musique, souffle;
        AudioClip[] clips;

        // Un autre composant peut avoir demande les sons avant notre Awake : on ne les cree qu'une fois.
        void Awake()
        {
            if (effets == null) Preparer();
        }

        // Refait aussi les sons si l'editeur a recharge les scripts en pleine lecture.
        void Preparer()
        {
            effets = Source("Effets", false);
            musique = Source("Musique", true);
            souffle = Source("Souffle", true);

            clips = new AudioClip[System.Enum.GetValues(typeof(Type)).Length];
            clips[(int)Type.Selection] = Creer("Selection", 0.06f, t => Mathf.Sin(2 * Mathf.PI * 880f * t) * Declin(t, 0.06f) * 0.25f);
            clips[(int)Type.Pose] = Creer("Pose", 0.22f, t =>
                (Mathf.Sin(2 * Mathf.PI * 170f * t) * Declin(t, 0.22f) + Bruit(t) * Declin(t, 0.03f) * 0.8f) * 0.5f);
            clips[(int)Type.Retrait] = Creer("Retrait", 0.18f, t => Mathf.Sin(2 * Mathf.PI * (320f - 900f * t) * t) * Declin(t, 0.18f) * 0.35f);
            clips[(int)Type.Erreur] = Creer("Erreur", 0.32f, t =>
                Mathf.Sign(Mathf.Sin(2 * Mathf.PI * (t < 0.16f ? 196f : 147f) * t)) * Declin(t % 0.16f, 0.16f) * 0.18f);
            // Reussite : trois notes montantes (do, mi, sol).
            clips[(int)Type.Reussite] = Creer("Reussite", 0.75f, t =>
            {
                int note = Mathf.Min(2, (int)(t / 0.16f));
                float hauteur = note == 0 ? 523.25f : note == 1 ? 659.25f : 783.99f;
                float local = t - note * 0.16f;
                return (Mathf.Sin(2 * Mathf.PI * hauteur * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * hauteur * 2f * t)) * Declin(local, note == 2 ? 0.43f : 0.2f) * 0.22f;
            });
            clips[(int)Type.Etoile] = Creer("Etoile", 0.5f, t =>
                (Mathf.Sin(2 * Mathf.PI * 1318.5f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * 1975.5f * t)) * Declin(t, 0.5f) * 0.16f);
            // Demarrage : un souffle qui monte, comme des ventilateurs qui se lancent.
            clips[(int)Type.Demarrage] = Creer("Demarrage", 1.1f, t =>
                (Bruit(t) * 0.35f + Mathf.Sin(2 * Mathf.PI * (60f + 90f * t) * t) * 0.3f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.1f)) * 0.3f);
            clips[(int)Type.Bip] = Creer("Bip", 0.9f, t => t % 0.3f < 0.2f ? Mathf.Sin(2 * Mathf.PI * 1000f * t) * 0.18f : 0f);

            musique.clip = CreerMusique();
            souffle.clip = CreerSouffle();
            souffle.volume = 0f;
            souffle.Play();
            AppliquerVolumes();
            musique.Play();
        }

        AudioSource Source(string nom, bool boucle)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = boucle;
            return s;
        }

        // A appeler quand les reglages de volume changent.
        public void AppliquerVolumes()
        {
            if (effets == null) Preparer();
            var r = Sauvegardes.Reglages;
            AudioListener.volume = 1f;
            effets.volume = r.volumeSons;
            musique.volume = r.volumeMusique * 0.5f;
        }

        public void Jouer(Type type)
        {
            if (effets == null || clips == null) Preparer();
            effets.PlayOneShot(clips[(int)type]);
        }

        void Update()
        {
            if (souffle == null) return;
            // Le souffle suit la vitesse des ventilateurs : plus fort et plus aigu pendant le test.
            float cible = Mathf.Clamp01(Rotor.Vitesse / 9f);
            souffle.volume = Mathf.MoveTowards(souffle.volume, cible * 0.35f * Sauvegardes.Reglages.volumeSons, Time.unscaledDeltaTime * 0.4f);
            souffle.pitch = Mathf.Lerp(0.7f, 1.25f, cible);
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

        // Nappe d'ambiance : quatre accords lents qui se fondent l'un dans l'autre, en boucle de 32 secondes.
        static AudioClip CreerMusique()
        {
            const float dureeAccord = 8f;
            float[][] accords =
            {
                new[] { 110.00f, 164.81f, 196.00f, 261.63f },   // la mineur 7
                new[] { 87.31f, 130.81f, 164.81f, 220.00f },    // fa majeur 7
                new[] { 130.81f, 164.81f, 196.00f, 246.94f },   // do majeur 7
                new[] { 98.00f, 146.83f, 196.00f, 246.94f },    // sol
            };
            int parAccord = Mathf.RoundToInt(dureeAccord * FrequenceMusique);
            int total = parAccord * accords.Length;
            var donnees = new float[total];
            for (int a = 0; a < accords.Length; a++)
            {
                foreach (float note in accords[a])
                {
                    // Chaque note deborde sur l'accord suivant pour que rien ne claque (la boucle se referme sur elle-meme).
                    int longueur = Mathf.RoundToInt(parAccord * 1.5f);
                    for (int i = 0; i < longueur; i++)
                    {
                        float t = i / (float)FrequenceMusique;
                        float enveloppe = Mathf.Sin(Mathf.PI * i / longueur);
                        enveloppe *= enveloppe;
                        // Deux oscillateurs legerement desaccordes : le son respire.
                        float s = Mathf.Sin(2 * Mathf.PI * note * t) + Mathf.Sin(2 * Mathf.PI * note * 1.004f * t) * 0.8f + Mathf.Sin(2 * Mathf.PI * note * 2f * t) * 0.15f;
                        donnees[(a * parAccord + i) % total] += s * enveloppe * 0.045f;
                    }
                }
            }
            var clip = AudioClip.Create("Ambiance", total, 1, FrequenceMusique, false);
            clip.SetData(donnees, 0);
            return clip;
        }

        // Souffle d'air : bruit adouci (chaque echantillon moyenne avec les precedents), en boucle de 2 secondes.
        static AudioClip CreerSouffle()
        {
            int n = FrequenceMusique * 2;
            var donnees = new float[n];
            var hasard = new System.Random(7);
            float lisse = 0f;
            for (int i = 0; i < n; i++)
            {
                lisse = Mathf.Lerp(lisse, (float)hasard.NextDouble() * 2f - 1f, 0.06f);
                donnees[i] = lisse;
            }
            // Fondu entre la fin et le debut pour que la boucle ne s'entende pas.
            int fondu = FrequenceMusique / 10;
            for (int i = 0; i < fondu; i++)
            {
                float k = i / (float)fondu;
                donnees[i] = Mathf.Lerp(donnees[n - fondu + i], donnees[i], k);
            }
            var boucle = new float[n - fondu];
            System.Array.Copy(donnees, boucle, boucle.Length);
            var clip = AudioClip.Create("Souffle", boucle.Length, 1, FrequenceMusique, false);
            clip.SetData(boucle, 0);
            return clip;
        }
    }
}
