using System;
using UnityEngine;

namespace PCArchitecte
{
    // Les musiques du jeu, une par palette de sons, fabriquees par le code : aucun fichier audio.
    // Parti pris : des airs gais. Tonalite majeure, un rythme qui avance, une melodie simple qu'on retient,
    // et une boucle qui se referme sans couture (la fin de chaque note deborde sur le debut).
    // Composer() ne touche a aucun objet de Unity : on peut l'appeler hors du fil principal.
    public static class Musique
    {
        public const int Frequence = 32000;
        const float Tau = 2f * Mathf.PI;

        // Rend la boucle en stereo entrelacee (gauche, droite, gauche, droite...).
        public static float[] Composer(int palette, out int images)
        {
            Bande b;
            switch (palette)
            {
                case 1: b = Arcade(); break;
                case 2: b = Detente(); break;
                case 3: b = Neon(); break;
                default: b = Atelier(); break;
            }
            Niveler(b.donnees);
            images = b.images;
            return b.donnees;
        }

        // ------------------------------------------------------------ la bande

        sealed class Bande
        {
            public readonly float[] donnees;
            public readonly int images;

            public Bande(double duree)
            {
                images = (int)Math.Round(duree * Frequence);
                donnees = new float[images * 2];
            }

            // Pose une note : « onde » donne sa forme de 0 a « duree », « pan » la place de -1 (gauche) a 1 (droite).
            // Une note qui depasse la fin de la bande continue au debut : la boucle n'a pas de couture.
            public void Note(double debut, float duree, Func<float, float> onde, float volume, float pan = 0f)
            {
                int depart = (int)Math.Round(debut * Frequence);
                int longueur = Mathf.Max(1, (int)(duree * Frequence));
                float gauche = volume * Mathf.Sqrt(0.5f * (1f - pan)), droite = volume * Mathf.Sqrt(0.5f * (1f + pan));
                int fondu = Mathf.Min(longueur / 2, Frequence / 200);
                for (int i = 0; i < longueur; i++)
                {
                    float v = onde(i / (float)Frequence);
                    if (i >= longueur - fondu) v *= (longueur - 1 - i) / (float)fondu;
                    int k = (((depart + i) % images) + images) % images * 2;
                    donnees[k] += v * gauche;
                    donnees[k + 1] += v * droite;
                }
            }
        }

        // Meme volume ressenti pour toutes les palettes, sans jamais saturer.
        static void Niveler(float[] d)
        {
            double somme = 0;
            for (int i = 0; i < d.Length; i++) somme += d[i] * d[i];
            float moyenne = (float)Math.Sqrt(somme / Math.Max(1, d.Length));
            if (moyenne < 1e-6f) return;
            float gain = 0.105f / moyenne;
            for (int i = 0; i < d.Length; i++)
            {
                float v = d[i] * gain;
                // Les pointes (grosse caisse) sont arrondies au lieu d'etre coupees.
                float a = Mathf.Abs(v);
                if (a > 0.7f) v = Mathf.Sign(v) * (0.7f + 0.25f * (float)Math.Tanh((a - 0.7f) / 0.25f));
                d[i] = v;
            }
        }

        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        // ------------------------------------------------------------ instruments

        static float Attaque(float t, float duree) => 1f - Mathf.Exp(-t / duree);

        // Marimba : une fondamentale ronde et deux partiels brefs, comme une lame de bois frappee.
        static Func<float, float> Marimba(float h, float extinction)
        {
            float w = Tau * h;
            return t => (Mathf.Sin(w * t) * Mathf.Exp(-t / extinction)
                       + Mathf.Sin(w * 4f * t) * Mathf.Exp(-t / (extinction * 0.14f)) * 0.3f
                       + Mathf.Sin(w * 9.2f * t) * Mathf.Exp(-t / (extinction * 0.05f)) * 0.1f) * Attaque(t, 0.002f);
        }

        // Basse ronde : presque une sinusoide, avec un peu de mordant au debut de la note.
        static Func<float, float> Basse(float h, float extinction)
        {
            float w = Tau * h;
            return t => (Mathf.Sin(w * t) + Mathf.Sin(w * 2f * t) * 0.35f * Mathf.Exp(-t / 0.09f) + Mathf.Sin(w * 3f * t) * 0.12f * Mathf.Exp(-t / 0.05f))
                       * Attaque(t, 0.004f) * Mathf.Exp(-t / extinction);
        }

        // Onde carree adoucie (consoles de jeu) : quelques harmoniques impaires seulement, rien de criard.
        static Func<float, float> Carre(float h, float extinction)
        {
            float w = Tau * h;
            int n = h * 7f < 7000f ? 4 : h * 5f < 7000f ? 3 : 2;
            return t =>
            {
                float s = 0f;
                for (int k = 0; k < n; k++) s += Mathf.Sin(w * (2 * k + 1) * t) / (2 * k + 1);
                return s * 0.8f * Attaque(t, 0.002f) * Mathf.Exp(-t / extinction);
            };
        }

        // Triangle : la basse et les arpeges des consoles.
        static Func<float, float> Triangle(float h, float extinction)
        {
            float w = Tau * h;
            return t => (Mathf.Sin(w * t) - Mathf.Sin(w * 3f * t) / 9f + Mathf.Sin(w * 5f * t) / 25f) * Attaque(t, 0.003f) * Mathf.Exp(-t / extinction);
        }

        // Piano electrique : la note s'ouvre brillante puis s'arrondit, avec le petit tintement de la lame.
        static Func<float, float> PianoElectrique(float h, float extinction)
        {
            float w = Tau * h;
            return t => (Mathf.Sin(w * t + 1.1f * Mathf.Exp(-t / 0.28f) * Mathf.Sin(w * t)) * Mathf.Exp(-t / extinction)
                       + Mathf.Sin(w * 2f * t) * 0.18f * Mathf.Exp(-t / (extinction * 0.5f))
                       + Mathf.Sin(w * 11f * t) * 0.05f * Mathf.Exp(-t / 0.02f)) * Attaque(t, 0.004f);
        }

        // Dents de scie pincees (synthetiseur) : les harmoniques hautes s'eteignent les premieres.
        static Func<float, float> Scie(float h, float extinction, float eclat = 1f)
        {
            float w = Tau * h;
            int n = Mathf.Clamp((int)(8000f / h), 2, 7);
            return t =>
            {
                float s = 0f;
                for (int k = 1; k <= n; k++) s += Mathf.Sin(w * k * t) / k * Mathf.Exp(-t * (k - 1) / (extinction * 1.6f * eclat));
                return s * 0.7f * Attaque(t, 0.003f) * Mathf.Exp(-t / extinction);
            };
        }

        // Note tenue : montee douce, plateau, relachement. Sert aux nappes et aux melodies chantees.
        static Func<float, float> Tenue(float h, float duree, float montee, float descente, float harmoniques, float vibrato = 0f)
        {
            float w = Tau * h;
            return t =>
            {
                float enveloppe = Mathf.Clamp01(t / montee) * Mathf.Clamp01((duree - t) / descente);
                enveloppe = enveloppe * enveloppe * (3f - 2f * enveloppe);
                float phase = w * t + (vibrato > 0f ? vibrato * Mathf.Clamp01((t - 0.18f) / 0.3f) * Mathf.Sin(Tau * 5.4f * t) : 0f);
                return (Mathf.Sin(phase) + Mathf.Sin(2f * phase) * 0.4f * harmoniques + Mathf.Sin(3f * phase) * 0.2f * harmoniques + Mathf.Sin(4f * phase) * 0.08f * harmoniques) * enveloppe;
            };
        }

        static Func<float, float> GrosseCaisse(float extinction = 0.13f) =>
            t => Mathf.Sin(Tau * (48f * t + 66f * 0.028f * (1f - Mathf.Exp(-t / 0.028f)))) * Mathf.Exp(-t / extinction) * Attaque(t, 0.0015f);

        // Bruit filtre : « vivacite » regle l'aigu (1 = bruit blanc), « creux » retire le grave.
        static Func<float, float> Bruit(int graine, float vivacite, float creux, float extinction, float attaque = 0.0006f)
        {
            var alea = new System.Random(graine);
            float lisse = 0f, grave = 0f;
            return t =>
            {
                lisse += ((float)alea.NextDouble() * 2f - 1f - lisse) * vivacite;
                grave += (lisse - grave) * creux;
                return (lisse - grave) * Attaque(t, attaque) * Mathf.Exp(-t / extinction);
            };
        }

        // Claquement de doigts ou de mains : trois petites bouffees de bruit tres rapprochees.
        static Func<float, float> Claquement(int graine)
        {
            var bruit = Bruit(graine, 0.55f, 0.12f, 10f);
            return t =>
            {
                float b = bruit(t);
                float e = Mathf.Exp(-t / 0.006f) * 0.7f + (t > 0.011f ? Mathf.Exp(-(t - 0.011f) / 0.007f) * 0.8f : 0f) + (t > 0.022f ? Mathf.Exp(-(t - 0.022f) / 0.06f) : 0f);
                return b * e;
            };
        }

        static Func<float, float> CaisseClaire(int graine, float queue)
        {
            var bruit = Bruit(graine, 0.75f, 0.1f, queue);
            return t => bruit(t) + Mathf.Sin(Tau * (185f + 60f * Mathf.Exp(-t / 0.02f)) * t) * Mathf.Exp(-t / 0.05f) * 0.5f * Attaque(t, 0.001f);
        }

        // ------------------------------------------------------------ Atelier : marimba, basse qui rebondit, claquements de doigts

        static readonly int[] Do = { 60, 64, 67 }, Fa = { 60, 65, 69 }, Sol = { 59, 62, 67 }, Lam = { 60, 64, 69 }, Mim = { 59, 64, 67 };

        static Bande Atelier()
        {
            double pas = 60.0 / 112.0 / 2.0;   // une croche
            int[][] accords = { Do, Fa, Sol, Fa, Do, Fa, Sol, Sol, Lam, Fa, Do, Sol, Do, Fa, Sol, Do };
            int[] basses = { 48, 41, 43, 41, 48, 41, 43, 43, 45, 41, 48, 43, 48, 41, 43, 48 };
            int[][] melodie =
            {
                new[] { 76, 0, 79, 0, 81, 79, 76, 0 }, new[] { 77, 0, 81, 0, 84, 81, 77, 0 }, new[] { 79, 0, 83, 0, 86, 83, 79, 0 }, new[] { 81, 79, 77, 0, 76, 0, 74, 0 },
                new[] { 76, 0, 79, 0, 81, 79, 76, 0 }, new[] { 77, 0, 81, 0, 84, 81, 77, 0 }, new[] { 79, 0, 83, 0, 86, 83, 79, 0 }, new[] { 79, 0, 83, 86, 0, 83, 79, 74 },
                new[] { 72, 0, 76, 0, 81, 0, 76, 0 }, new[] { 72, 0, 77, 0, 81, 0, 77, 0 }, new[] { 76, 0, 79, 0, 84, 0, 79, 0 }, new[] { 74, 0, 79, 0, 83, 79, 74, 0 },
                new[] { 76, 0, 79, 0, 81, 79, 76, 0 }, new[] { 77, 0, 81, 0, 84, 81, 77, 0 }, new[] { 79, 0, 83, 0, 86, 83, 79, 0 }, new[] { 84, 0, 79, 0, 76, 0, 72, 0 },
            };
            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                bool fin = m % 4 == 3;
                // Rythme : grosse caisse sur 1 et 3, claquement de doigts sur 2 et 4, maracas en croches.
                b.Note(t0, 0.5f, GrosseCaisse(), 0.34f);
                b.Note(t0 + 4 * pas, 0.5f, GrosseCaisse(), 0.31f);
                if (m % 2 == 1) b.Note(t0 + 7 * pas, 0.4f, GrosseCaisse(0.09f), 0.2f);
                b.Note(t0 + 2 * pas, 0.3f, Claquement(m * 7 + 1), 0.2f, 0.2f);
                b.Note(t0 + 6 * pas, 0.3f, Claquement(m * 7 + 2), 0.2f, 0.2f);
                if (fin) b.Note(t0 + 7 * pas, 0.3f, Claquement(m * 7 + 3), 0.13f, -0.2f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, 0.12f, Bruit(m * 16 + s, 0.9f, 0.45f, 0.028f, 0.004f), s % 2 == 1 ? 0.075f : 0.045f, s % 2 == 1 ? 0.4f : -0.4f);
                // Basse : fondamentale, octave, quinte, comme un pas de danse.
                float grave = Hz(basses[m]);
                b.Note(t0, (float)(1.6 * pas), Basse(grave, 0.3f), 0.22f);
                b.Note(t0 + 3 * pas, (float)pas, Basse(grave * 2f, 0.16f), 0.16f);
                b.Note(t0 + 4 * pas, (float)(1.4 * pas), Basse(grave * 1.5f, 0.25f), 0.19f);
                b.Note(t0 + 6 * pas, (float)pas, Basse(grave * 2f, 0.16f), 0.16f);
                b.Note(t0 + 7 * pas, (float)pas, Basse(grave, 0.14f), 0.16f);
                // Accords de marimba sur les contretemps, et une nappe tres discrete pour lier le tout.
                foreach (int n in accords[m])
                {
                    for (int s = 1; s < 8; s += 2) b.Note(t0 + s * pas, 0.5f, Marimba(Hz(n), 0.14f), 0.075f, -0.3f);
                    b.Note(t0, (float)(8.6 * pas), Tenue(Hz(n), (float)(8.6 * pas), 0.5f, 0.6f, 0.5f), 0.018f, 0.1f);
                }
                // Melodie, doublee a l'octave dans la derniere phrase.
                for (int s = 0; s < 8; s++)
                {
                    int n = melodie[m][s];
                    if (n == 0) continue;
                    b.Note(t0 + s * pas, 1.1f, Marimba(Hz(n), 0.3f), 0.23f, 0.12f);
                    if (m >= 12) b.Note(t0 + s * pas, 0.8f, Marimba(Hz(n + 12), 0.2f), 0.06f, -0.15f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Arcade : ondes carrees, arpeges rapides, echo qui rebondit

        static Bande Arcade()
        {
            double pas = 60.0 / 126.0 / 2.0;
            int[] La = { 57, 60, 64 }, FaBas = { 57, 60, 65 };
            int[][] accords = { Do, Sol, La, FaBas, Do, Sol, La, FaBas, FaBas, Sol, Mim, La, FaBas, Sol, Do, Do };
            int[] basses = { 48, 43, 45, 41, 48, 43, 45, 41, 41, 43, 40, 45, 41, 43, 48, 48 };
            int[][] melodie =
            {
                new[] { 72, 76, 79, 76, 84, 0, 79, 0 }, new[] { 71, 74, 79, 74, 83, 0, 79, 0 }, new[] { 72, 76, 81, 76, 84, 0, 81, 0 }, new[] { 72, 77, 81, 77, 84, 81, 77, 0 },
                new[] { 79, 0, 76, 79, 84, 0, 88, 0 }, new[] { 79, 0, 74, 79, 83, 0, 86, 0 }, new[] { 81, 0, 76, 81, 84, 0, 88, 0 }, new[] { 81, 0, 77, 81, 84, 86, 88, 0 },
                new[] { 77, 0, 81, 0, 84, 0, 81, 0 }, new[] { 79, 0, 83, 0, 86, 0, 83, 0 }, new[] { 76, 0, 79, 0, 83, 0, 79, 0 }, new[] { 81, 0, 84, 0, 88, 0, 84, 0 },
                new[] { 77, 81, 84, 81, 77, 81, 84, 89 }, new[] { 79, 83, 86, 83, 79, 83, 86, 91 }, new[] { 84, 0, 79, 0, 76, 0, 72, 0 }, new[] { 84, 84, 0, 84, 0, 0, 0, 0 },
            };
            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                b.Note(t0, 0.4f, GrosseCaisse(0.1f), 0.25f);
                b.Note(t0 + 4 * pas, 0.4f, GrosseCaisse(0.1f), 0.23f);
                if (m % 2 == 1) b.Note(t0 + 5 * pas, 0.3f, GrosseCaisse(0.08f), 0.2f);
                b.Note(t0 + 2 * pas, 0.3f, CaisseClaire(m * 5 + 1, 0.05f), 0.2f, 0.1f);
                b.Note(t0 + 6 * pas, 0.3f, CaisseClaire(m * 5 + 2, 0.05f), 0.2f, 0.1f);
                if (m % 4 == 3)
                    for (int s = 12; s < 16; s++) b.Note(t0 + s * pas / 2, 0.2f, CaisseClaire(m * 9 + s, 0.03f), 0.08f + 0.03f * (s - 12), -0.1f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, 0.08f, Bruit(m * 16 + s, 1f, 0.55f, 0.018f), s % 2 == 1 ? 0.055f : 0.035f, 0.35f);
                // Basse qui saute d'une octave a chaque croche.
                float grave = Hz(basses[m]);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, (float)(0.9 * pas), Triangle(s % 2 == 0 ? grave : grave * 2f, 0.14f), 0.11f);
                // Arpege en doubles croches.
                int[] a = accords[m];
                int[] ordre = { a[0] + 12, a[1] + 12, a[2] + 12, a[1] + 12 };
                for (int s = 0; s < 16; s++)
                    b.Note(t0 + s * pas / 2, 0.14f, Triangle(Hz(ordre[s % 4]), 0.05f), 0.07f, 0.45f);
                // Melodie, avec un echo plus doux de l'autre cote.
                for (int s = 0; s < 8; s++)
                {
                    int n = melodie[m][s];
                    if (n == 0) continue;
                    b.Note(t0 + s * pas, (float)(0.95 * pas), Carre(Hz(n), 0.16f), 0.14f, -0.15f);
                    b.Note(t0 + (s + 1.5) * pas, (float)(0.9 * pas), Carre(Hz(n), 0.1f), 0.035f, 0.5f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Detente : piano electrique, rythme tranquille et balance

        static Bande Detente()
        {
            double pas = 60.0 / 84.0 / 2.0;
            double balance = 0.2 * pas;   // les contretemps arrivent un peu en retard : le rythme se balance
            int[] FaM7 = { 53, 57, 60, 64 }, Mim7 = { 52, 55, 59, 62 }, Rem7 = { 50, 53, 57, 60 }, DoM7 = { 48, 52, 55, 59 }, Sol7 = { 53, 55, 59, 62 };
            int[][] accords = { FaM7, Mim7, Rem7, DoM7, FaM7, Sol7, DoM7, DoM7 };
            int[] basses = { 41, 40, 38, 48, 41, 43, 48, 48 };
            int[][] melodie =
            {
                new[] { 0, 0, 76, 0, 79, 0, 81, 0 }, new[] { 79, 0, 0, 74, 0, 0, 71, 0 }, new[] { 0, 0, 72, 0, 77, 0, 81, 0 }, new[] { 79, 0, 0, 76, 0, 0, 0, 0 },
                new[] { 0, 0, 81, 0, 84, 0, 81, 0 }, new[] { 83, 0, 0, 79, 0, 0, 74, 0 }, new[] { 76, 0, 79, 0, 84, 0, 79, 0 }, new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            };
            int[] reprise = { 0, 0, 72, 74, 76, 0, 79, 0 };
            int mesures = 16;
            var b = new Bande(mesures * 8 * pas);
            Func<int, double> instant = s => s * pas + (s % 2 == 1 ? balance : 0.0);
            for (int m = 0; m < mesures; m++)
            {
                double t0 = m * 8 * pas;
                int c = m % 8;
                b.Note(t0, 0.5f, GrosseCaisse(0.15f), 0.28f);
                b.Note(t0 + instant(5), 0.5f, GrosseCaisse(0.13f), 0.24f);
                if (m % 2 == 1) b.Note(t0 + instant(3), 0.4f, GrosseCaisse(0.1f), 0.17f);
                b.Note(t0 + 2 * pas, 0.3f, CaisseClaire(m * 5 + 1, 0.045f), 0.15f, 0.12f);
                b.Note(t0 + 6 * pas, 0.3f, CaisseClaire(m * 5 + 2, 0.045f), 0.15f, 0.12f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + instant(s), 0.1f, Bruit(m * 16 + s, 0.95f, 0.5f, 0.02f, 0.002f), s % 2 == 1 ? 0.04f : 0.028f, -0.3f);
                float grave = Hz(basses[c]);
                b.Note(t0, (float)(2.6 * pas), Basse(grave, 0.5f), 0.2f);
                b.Note(t0 + instant(5), (float)pas, Basse(grave * 1.5f, 0.2f), 0.13f);
                b.Note(t0 + 6 * pas, (float)(1.6 * pas), Basse(grave, 0.3f), 0.17f);
                // Accords : poses sur le premier temps, puis repousses doucement.
                for (int i = 0; i < accords[c].Length; i++)
                {
                    float h = Hz(accords[c][i] + 12);
                    double egrene = i * 0.014;
                    b.Note(t0 + egrene, (float)(3.2 * pas), PianoElectrique(h, 0.9f), 0.085f, -0.15f);
                    b.Note(t0 + instant(3) + egrene, (float)(2.4 * pas), PianoElectrique(h, 0.6f), 0.05f, -0.15f);
                    b.Note(t0 + 6 * pas + egrene, (float)(1.8 * pas), PianoElectrique(h, 0.5f), 0.04f, -0.15f);
                }
                int[] phrase = m == mesures - 1 ? reprise : melodie[c];
                for (int s = 0; s < 8; s++)
                {
                    int n = phrase[s];
                    if (n == 0) continue;
                    b.Note(t0 + instant(s), 1.6f, PianoElectrique(Hz(n), 0.55f), 0.15f, 0.2f);
                    b.Note(t0 + instant(s) + 3 * pas, 1.2f, PianoElectrique(Hz(n), 0.4f), 0.03f, -0.45f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Neon : synthetiseurs, basse en croches, arpeges qui passent d'un cote a l'autre

        static Bande Neon()
        {
            double pas = 60.0 / 104.0 / 2.0;
            int[] FaN = { 53, 57, 60 }, SolN = { 55, 59, 62 }, LamN = { 57, 60, 64 }, DoN = { 55, 60, 64 };
            int[][] accords = { FaN, SolN, LamN, DoN, FaN, SolN, DoN, DoN };
            int[] basses = { 41, 43, 45, 48, 41, 43, 48, 48 };
            // Melodie chantee : (depart en croches, longueur en croches, note).
            int[][][] melodie =
            {
                new[] { new[] { 0, 6, 81 }, new[] { 6, 2, 84 } }, new[] { new[] { 0, 6, 83 }, new[] { 6, 2, 86 } },
                new[] { new[] { 0, 4, 88 }, new[] { 4, 4, 84 } }, new[] { new[] { 0, 8, 79 } },
                new[] { new[] { 0, 6, 81 }, new[] { 6, 2, 84 } }, new[] { new[] { 0, 6, 86 }, new[] { 6, 2, 83 } },
                new[] { new[] { 0, 4, 84 }, new[] { 4, 2, 79 }, new[] { 6, 2, 76 } }, new[] { new[] { 0, 7, 72 } },
            };
            int mesures = 16;
            var b = new Bande(mesures * 8 * pas);
            for (int m = 0; m < mesures; m++)
            {
                double t0 = m * 8 * pas;
                int c = m % 8;
                bool seconde = m >= 8;
                // Grosse caisse sur chaque temps, caisse claire longue sur 2 et 4, charleston en doubles croches.
                for (int s = 0; s < 8; s += 2) b.Note(t0 + s * pas, 0.4f, GrosseCaisse(0.11f), 0.32f);
                b.Note(t0 + 2 * pas, 0.5f, CaisseClaire(m * 5 + 1, 0.11f), 0.2f, 0.05f);
                b.Note(t0 + 6 * pas, 0.5f, CaisseClaire(m * 5 + 2, 0.11f), 0.2f, 0.05f);
                for (int s = 0; s < 16; s++)
                    b.Note(t0 + s * pas / 2, 0.1f, Bruit(m * 32 + s, 1f, 0.6f, s % 4 == 2 ? 0.045f : 0.012f), s % 4 == 2 ? 0.05f : 0.022f, s % 2 == 0 ? -0.3f : 0.3f);
                // Basse en croches, une octave plus haut sur certains contretemps.
                float grave = Hz(basses[c]);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, (float)(0.9 * pas), Scie(s == 2 || s == 6 ? grave * 2f : grave, 0.17f, 0.7f), 0.15f);
                // Nappe : elle respire avec la grosse caisse.
                foreach (int n in accords[c])
                {
                    var tenue = Tenue(Hz(n), (float)(8.4 * pas), 0.25f, 0.5f, 1f);
                    double temps = 2 * pas;
                    b.Note(t0, (float)(8.4 * pas), t => tenue(t) * (0.4f + 0.6f * Mathf.Clamp01((float)(t % temps / temps) * 1.6f)), 0.03f, n % 2 == 0 ? -0.35f : 0.35f);
                }
                // Arpege sur deux octaves, tantot a gauche, tantot a droite.
                int[] a = accords[c];
                int[] ordre = { a[0] + 12, a[1] + 12, a[2] + 12, a[0] + 24, a[1] + 24, a[2] + 24, a[1] + 24, a[0] + 24 };
                for (int s = 0; s < 16; s++)
                    b.Note(t0 + s * pas / 2, 0.3f, Scie(Hz(ordre[s % 8]), 0.09f), seconde ? 0.06f : 0.045f, s % 2 == 0 ? -0.55f : 0.55f);
                foreach (var note in melodie[c])
                {
                    float duree = (float)(note[1] * pas);
                    b.Note(t0 + note[0] * pas, duree + 0.25f, Tenue(Hz(note[2]), duree + 0.2f, 0.03f, 0.22f, 0.9f, 0.035f), 0.105f, 0.1f);
                    if (seconde) b.Note(t0 + note[0] * pas, duree + 0.25f, Tenue(Hz(note[2] - 12), duree + 0.2f, 0.05f, 0.22f, 0.5f), 0.05f, -0.2f);
                }
            }
            return b;
        }
    }
}
