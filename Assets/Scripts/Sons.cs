using UnityEngine;

namespace PCArchitecte
{
    // Tous les sons du jeu sont fabriques par le code : aucun fichier audio a importer.
    // Trois sources : les effets, la musique d'ambiance, et le souffle des ventilateurs quand le PC tourne.
    // Parti pris : des sons doux. Chaque note s'installe en quelques millisecondes (pas de claquement),
    // s'eteint en s'arrondissant, et reste dans le medium : rien de strident, rien de carre.
    public class Sons : MonoBehaviour
    {
        public enum Type { Selection, Pose, Retrait, Erreur, Reussite, Etoile, Demarrage, Bip, Clic }

        const int Frequence = 44100;
        const int FrequenceMusique = 22050;
        const float Tau = 2f * Mathf.PI;

        AudioSource effets, musique, souffle;
        AudioClip[] clips;
        float dernierClic;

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

            // Clic d'interface : un petit « toc » feutre, tres court.
            clips[(int)Type.Clic] = Creer("Clic", 0.07f, t =>
                (Mathf.Sin(Tau * (1150f - 5000f * t) * t) * 0.6f + Souffle(0.35f) * 0.25f) * Note(t, 0.0015f, 0.016f) * 0.16f);

            // Selection : deux notes a la quinte, comme une goutte.
            clips[(int)Type.Selection] = Creer("Selection", 0.28f, t =>
                (Cloche(659.25f, t, 0.09f) + Cloche(987.77f, t - 0.035f, 0.11f) * 0.7f) * 0.13f);

            // Pose : un appui sourd et rond, suivi d'une note claire tres discrete (la piece est en place).
            clips[(int)Type.Pose] = Creer("Pose", 0.4f, t =>
                Mathf.Sin(Tau * (118f - 90f * t) * t) * Note(t, 0.003f, 0.07f) * 0.42f
                + Souffle(0.12f) * Note(t, 0.001f, 0.012f) * 0.22f
                + Cloche(523.25f, t - 0.03f, 0.12f) * 0.07f);

            // Retrait : la meme goutte, a l'envers (deux notes descendantes).
            clips[(int)Type.Retrait] = Creer("Retrait", 0.3f, t =>
                (Cloche(587.33f, t, 0.08f) + Cloche(392f, t - 0.05f, 0.12f) * 0.8f) * 0.12f);

            // Erreur : deux notes graves et rondes qui descendent. On comprend « non » sans sursauter.
            clips[(int)Type.Erreur] = Creer("Erreur", 0.5f, t =>
                (Ronde(233.08f, t, 0.12f) + Ronde(174.61f, t - 0.13f, 0.2f)) * 0.2f);

            // Reussite : quatre notes montantes qui resonnent ensemble (do, mi, sol, do).
            clips[(int)Type.Reussite] = Creer("Reussite", 1.3f, t =>
                (Cloche(523.25f, t, 0.3f) + Cloche(659.25f, t - 0.09f, 0.3f) + Cloche(783.99f, t - 0.18f, 0.32f) + Cloche(1046.5f, t - 0.27f, 0.42f)) * 0.11f);

            // Etoile : un scintillement, deux notes hautes et un echo plus doux.
            clips[(int)Type.Etoile] = Creer("Etoile", 0.9f, t =>
                (Cloche(1318.5f, t, 0.22f) + Cloche(1975.5f, t - 0.06f, 0.26f) * 0.6f + Cloche(1318.5f, t - 0.22f, 0.3f) * 0.3f) * 0.09f);

            // Demarrage : un souffle qui s'ouvre et une note grave qui monte, comme des ventilateurs qui se lancent.
            clips[(int)Type.Demarrage] = Creer("Demarrage", 1.4f, t =>
            {
                float forme = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.4f));
                return (Souffle(0.02f + 0.1f * t) * 0.5f + Mathf.Sin(Tau * (55f + 45f * t) * t) * 0.28f) * forme * forme * 0.32f;
            });

            // Bip de la carte mere : trois notes breves, arrondies au debut et a la fin.
            clips[(int)Type.Bip] = Creer("Bip", 0.9f, t =>
            {
                float local = t % 0.3f;
                return local < 0.18f ? Mathf.Sin(Tau * 880f * t) * Mathf.Sin(Mathf.PI * local / 0.18f) * 0.13f : 0f;
            });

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

        // Clic d'un bouton de l'interface. Deux clics tres rapproches n'en font qu'un.
        public void Clic()
        {
            if (Time.unscaledTime - dernierClic < 0.05f) return;
            dernierClic = Time.unscaledTime;
            Jouer(Type.Clic);
        }

        void Update()
        {
            if (souffle == null) return;
            // Le souffle suit la vitesse des ventilateurs : plus fort et plus aigu pendant le test.
            float cible = Mathf.Clamp01(Rotor.Vitesse / 9f);
            souffle.volume = Mathf.MoveTowards(souffle.volume, cible * 0.3f * Sauvegardes.Reglages.volumeSons, Time.unscaledDeltaTime * 0.4f);
            souffle.pitch = Mathf.Lerp(0.7f, 1.2f, cible);
        }

        // ------------------------------------------------------------ briques sonores

        // Enveloppe d'une note : montee douce (attaque), puis extinction qui s'arrondit.
        static float Note(float t, float attaque, float extinction) =>
            t < 0f ? 0f : (1f - Mathf.Exp(-t / attaque)) * Mathf.Exp(-t / extinction);

        // Note de cloche douce (type marimba) : une fondamentale et deux harmoniques qui s'eteignent plus vite.
        static float Cloche(float hauteur, float t, float extinction)
        {
            if (t < 0f) return 0f;
            return Mathf.Sin(Tau * hauteur * t) * Note(t, 0.004f, extinction)
                 + Mathf.Sin(Tau * hauteur * 2f * t) * Note(t, 0.003f, extinction * 0.45f) * 0.28f
                 + Mathf.Sin(Tau * hauteur * 4f * t) * Note(t, 0.002f, extinction * 0.18f) * 0.1f;
        }

        // Note grave et ronde : presque une sinusoide, a peine epaissie.
        static float Ronde(float hauteur, float t, float extinction)
        {
            if (t < 0f) return 0f;
            return (Mathf.Sin(Tau * hauteur * t) + Mathf.Sin(Tau * hauteur * 3f * t) * 0.08f) * Note(t, 0.012f, extinction);
        }

        // Bruit adouci : chaque valeur glisse vers un nouveau hasard. Plus « vivacite » est petit, plus le son est sourd.
        static readonly System.Random hasard = new System.Random(11);
        static float etatSouffle;

        static float Souffle(float vivacite)
        {
            etatSouffle = Mathf.Lerp(etatSouffle, (float)hasard.NextDouble() * 2f - 1f, Mathf.Clamp01(vivacite));
            return etatSouffle;
        }

        static AudioClip Creer(string nom, float duree, System.Func<float, float> onde)
        {
            int n = Mathf.CeilToInt(duree * Frequence);
            var donnees = new float[n];
            etatSouffle = 0f;
            // Les derniers millièmes de seconde sont ramenes a zero : aucun son ne se termine sur un claquement.
            int fin = Frequence / 200;
            for (int i = 0; i < n; i++)
            {
                float sortie = i >= n - fin ? (n - 1 - i) / (float)fin : 1f;
                donnees[i] = onde(i / (float)Frequence) * sortie;
            }
            var clip = AudioClip.Create(nom, n, 1, Frequence, false);
            clip.SetData(donnees, 0);
            return clip;
        }

        // Musique d'ambiance, en boucle de 40 secondes : une nappe chaude de quatre accords lents,
        // une basse tres douce, et quelques notes de cloche eparses par-dessus.
        static AudioClip CreerMusique()
        {
            const float dureeAccord = 10f;
            float[][] accords =
            {
                new[] { 130.81f, 196.00f, 246.94f, 329.63f },   // do majeur 7
                new[] { 110.00f, 164.81f, 196.00f, 261.63f },   // la mineur 7
                new[] { 87.31f, 130.81f, 164.81f, 220.00f },    // fa majeur 7
                new[] { 98.00f, 146.83f, 220.00f, 246.94f },    // sol 9
            };
            int parAccord = Mathf.RoundToInt(dureeAccord * FrequenceMusique);
            int total = parAccord * accords.Length;
            var donnees = new float[total];
            var alea = new System.Random(5);
            for (int a = 0; a < accords.Length; a++)
            {
                // Nappe : chaque note deborde sur l'accord suivant pour que rien ne claque (la boucle se referme sur elle-meme).
                foreach (float note in accords[a])
                {
                    int longueur = Mathf.RoundToInt(parAccord * 1.5f);
                    for (int i = 0; i < longueur; i++)
                    {
                        float t = i / (float)FrequenceMusique;
                        float enveloppe = Mathf.Sin(Mathf.PI * i / longueur);
                        enveloppe *= enveloppe;
                        // Deux oscillateurs a peine desaccordes et une lente respiration du volume.
                        float respiration = 0.85f + 0.15f * Mathf.Sin(Tau * 0.11f * t + note);
                        float s = Mathf.Sin(Tau * note * t) + Mathf.Sin(Tau * note * 1.003f * t) * 0.8f + Mathf.Sin(Tau * note * 2f * t) * 0.07f;
                        donnees[(a * parAccord + i) % total] += s * enveloppe * respiration * 0.036f;
                    }
                }
                // Basse : la fondamentale, une octave plus bas.
                {
                    float grave = accords[a][0] * 0.5f;
                    int longueur = Mathf.RoundToInt(parAccord * 1.2f);
                    for (int i = 0; i < longueur; i++)
                    {
                        float enveloppe = Mathf.Sin(Mathf.PI * i / longueur);
                        donnees[(a * parAccord + i) % total] += Mathf.Sin(Tau * grave * i / FrequenceMusique) * enveloppe * enveloppe * 0.05f;
                    }
                }
                // Cloches : trois ou quatre notes de l'accord, deux octaves plus haut, posees sans regularite.
                int cloches = 3 + alea.Next(2);
                for (int c = 0; c < cloches; c++)
                {
                    float hauteur = accords[a][alea.Next(accords[a].Length)] * 4f;
                    int depart = a * parAccord + Mathf.RoundToInt((float)(c + alea.NextDouble() * 0.6) / cloches * parAccord);
                    int longueur = FrequenceMusique * 3;
                    for (int i = 0; i < longueur; i++)
                        donnees[(depart + i) % total] += Cloche(hauteur, i / (float)FrequenceMusique, 0.9f) * 0.022f;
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
            var alea = new System.Random(7);
            float lisse = 0f;
            for (int i = 0; i < n; i++)
            {
                lisse = Mathf.Lerp(lisse, (float)alea.NextDouble() * 2f - 1f, 0.045f);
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
