using System;
using UnityEngine;

namespace PCArchitecte
{
    // Les musiques du jeu, une par palette de sons, fabriquees par le code : aucun fichier audio.
    // Atelier est gai et entrainant ; les autres sont des ambiances calmes, pour monter son PC sans se presser.
    // Chaque musique est une boucle qui se referme sans couture : la fin de chaque note, et l'echo de la salle, debordent sur le debut.
    // Composer() ne touche a aucun objet de Unity : on peut l'appeler hors du fil principal.
    public static class Musique
    {
        public const int Frequence = 32000;
        const float Tau = 2f * Mathf.PI;

        // Rend la boucle en stereo entrelacee (gauche, droite, gauche, droite...).
        public static float[] Composer(int palette, out int images)
        {
            Bande b;
            string code = Sons.Codes[Mathf.Clamp(palette, 0, Sons.Codes.Length - 1)];
            switch (code)
            {
                case "detente": b = Detente(); break;
                case "lofi": b = Lofi(); break;
                case "cafe": b = Cafe(); break;
                case "nuage": b = Nuage(); break;
                case "jardin": b = Jardin(); break;
                case "lagon": b = Lagon(); break;
                case "veillee": b = Veillee(); break;
                case "synth": b = StudioSynth(); break;
                case "pluie": b = PluieNocturne(); break;
                default: b = Atelier(); break;
            }
            // Nuage et Studio Synth resonnent dans une belle salle ; Atelier et Detente n'ont pas d'echo.
            if (code == "nuage") b.Reverberer(0.88f, 0.25f);
            else if (code == "synth") b.Reverberer(0.86f, 0.28f, 0.64f);
            else if (code == "pluie") b.Reverberer(0.82f, 0.42f, 0.50f);
            else b.Reverberer();
            Niveler(b.donnees);
            images = b.images;
            return b.donnees;
        }

        // ------------------------------------------------------------ la bande

        sealed class Bande
        {
            public readonly float[] donnees;
            public readonly int images;
            float[] envoi;      // ce qui part dans l'echo de la salle (null : pas d'echo du tout)

            public Bande(double duree)
            {
                images = (int)Math.Round(duree * Frequence);
                donnees = new float[images * 2];
            }

            // Pose une note : « onde » donne sa forme de 0 a « duree », « pan » la place de -1 (gauche) a 1 (droite),
            // « echo » la part qui resonne dans la salle. L'onde est lue dans l'ordre, du debut a la fin, une seule fois.
            // Une note qui depasse la fin de la bande continue au debut : la boucle n'a pas de couture.
            public void Note(double debut, float duree, Func<float, float> onde, float volume, float pan = 0f, float echo = 0f)
            {
                int depart = (int)Math.Round(debut * Frequence);
                int longueur = Mathf.Max(1, (int)(duree * Frequence));
                float gauche = volume * Mathf.Sqrt(0.5f * (1f - pan)), droite = volume * Mathf.Sqrt(0.5f * (1f + pan));
                int fondu = Mathf.Min(longueur / 2, Frequence / 200);
                if (echo > 0f && envoi == null) envoi = new float[donnees.Length];
                for (int i = 0; i < longueur; i++)
                {
                    float v = onde(i / (float)Frequence);
                    if (i >= longueur - fondu) v *= (longueur - 1 - i) / (float)fondu;
                    int k = (((depart + i) % images) + images) % images * 2;
                    donnees[k] += v * gauche;
                    donnees[k + 1] += v * droite;
                    if (echo > 0f)
                    {
                        envoi[k] += v * gauche * echo;
                        envoi[k + 1] += v * droite * echo;
                    }
                }
            }

            // L'echo d'une piece (a la maniere de Freeverb) : huit filtres en peigne puis quatre passe-tout, de chaque cote.
            // La bande y passe deux fois : l'echo de la fin retombe sur le debut, et la boucle reste sans couture.
            public void Reverberer(float salle = 0.84f, float amorti = 0.3f, float niveau = 0.6f)
            {
                if (envoi == null) return;
                int[] peignes = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
                int[] passeTout = { 556, 441, 341, 225 };
                float echelle = Frequence / 44100f;
                var sortie = new float[images];
                for (int canal = 0; canal < 2; canal++)
                {
                    int ecart = canal == 0 ? 0 : 23;   // les deux cotes un peu differents : l'echo s'ouvre en stereo
                    var lignes = new float[peignes.Length][];
                    var places = new int[peignes.Length];
                    var filtres = new float[peignes.Length];
                    for (int c = 0; c < peignes.Length; c++) lignes[c] = new float[(int)((peignes[c] + ecart) * echelle)];
                    var tampons = new float[passeTout.Length][];
                    var placesTampons = new int[passeTout.Length];
                    for (int a = 0; a < passeTout.Length; a++) tampons[a] = new float[(int)((passeTout[a] + ecart) * echelle)];
                    for (int passe = 0; passe < 2; passe++)
                        for (int i = 0; i < images; i++)
                        {
                            float entree = envoi[i * 2 + canal] * 0.015f;
                            float s = 0f;
                            for (int c = 0; c < lignes.Length; c++)
                            {
                                var l = lignes[c];
                                int j = places[c];
                                float y = l[j];
                                filtres[c] = y * (1f - amorti) + filtres[c] * amorti;
                                l[j] = entree + filtres[c] * salle;
                                places[c] = j + 1 == l.Length ? 0 : j + 1;
                                s += y;
                            }
                            for (int a = 0; a < tampons.Length; a++)
                            {
                                var l = tampons[a];
                                int j = placesTampons[a];
                                float retenu = l[j];
                                l[j] = s + retenu * 0.5f;
                                placesTampons[a] = j + 1 == l.Length ? 0 : j + 1;
                                s = retenu - s;
                            }
                            sortie[i] = s;   // la seconde passe remplace la premiere
                        }
                    for (int i = 0; i < images; i++) donnees[i * 2 + canal] += sortie[i] * niveau * 3f;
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

        // Piano electrique : la note s'ouvre brillante puis s'arrondit, avec le petit tintement de la lame.
        static Func<float, float> PianoElectrique(float h, float extinction)
        {
            float w = Tau * h;
            return t => (Mathf.Sin(w * t + 1.1f * Mathf.Exp(-t / 0.28f) * Mathf.Sin(w * t)) * Mathf.Exp(-t / extinction)
                       + Mathf.Sin(w * 2f * t) * 0.18f * Mathf.Exp(-t / (extinction * 0.5f))
                       + Mathf.Sin(w * 11f * t) * 0.05f * Mathf.Exp(-t / 0.02f)) * Attaque(t, 0.004f);
        }

        // Note tenue : montee douce, plateau, relachement. Sert aux nappes et aux melodies chantees.
        // « vibrato » est l'ecart de phase en radians : pour un vibrato qui s'entende, h * 0.004 / 5.4 environ.
        static Func<float, float> Tenue(float h, float duree, float montee, float descente, float harmoniques, float vibrato = 0f)
        {
            float w = Tau * h;
            return t =>
            {
                float enveloppe = Mathf.Clamp01(t / montee) * Mathf.Clamp01((duree - t) / descente);
                enveloppe = enveloppe * enveloppe * (3f - 2f * enveloppe);
                float phase = w * t + (vibrato > 0f ? vibrato * Mathf.Clamp01((t - 0.18f) / 0.3f) * Mathf.Sin(Tau * 5.4f * t) : 0f);
                // Les harmoniques se deduisent du sinus et du cosinus de la note : deux calculs au lieu de quatre.
                float s1 = Mathf.Sin(phase), c1 = Mathf.Cos(phase);
                float s2 = 2f * s1 * c1, c2 = 1f - 2f * s1 * s1;
                float s3 = s1 * (3f - 4f * s1 * s1), s4 = 2f * s2 * c2;
                return (s1 + s2 * 0.4f * harmoniques + s3 * 0.2f * harmoniques + s4 * 0.08f * harmoniques) * enveloppe;
            };
        }

        // Somme de partiels qui s'eteignent chacun a son rythme : p = (rapport a la note, amplitude, extinction) pour chaque partiel.
        // Calculee par rotation (aucun sinus par echantillon) : rapide, meme pour des milliers de notes.
        static Func<float, float> Partiels(float h, float attaque, params float[] p)
        {
            int n = p.Length / 3;
            var re = new double[n];
            var im = new double[n];
            var cr = new double[n];
            var ci = new double[n];
            var a = new double[n];
            for (int k = 0; k < n; k++)
            {
                double f = h * p[3 * k];
                if (f > Frequence * 0.45) continue;   // au-dela, le partiel se replierait en un sifflement : on le laisse
                double w = 2.0 * Math.PI * f / Frequence, rho = Math.Exp(-1.0 / (p[3 * k + 2] * Frequence));
                cr[k] = rho * Math.Cos(w);
                ci[k] = rho * Math.Sin(w);
                re[k] = 1.0;
                a[k] = p[3 * k + 1];
            }
            return t =>
            {
                double s = 0.0;
                for (int k = 0; k < n; k++)
                {
                    double r = re[k] * cr[k] - im[k] * ci[k];
                    im[k] = re[k] * ci[k] + im[k] * cr[k];
                    re[k] = r;
                    s += im[k] * a[k];
                }
                return (float)s * Attaque(t, attaque);
            };
        }

        // Piano feutre : deux cordes un rien desaccordees (la note respire), et des aigus qui s'eteignent vite.
        static Func<float, float> PianoFeutre(float h, float extinction) =>
            Partiels(h, 0.006f, 1f, 0.6f, extinction, 1.0012f, 0.45f, extinction * 0.9f, 2.002f, 0.26f, extinction * 0.5f,
                     3.006f, 0.1f, extinction * 0.32f, 4.012f, 0.04f, extinction * 0.2f);

        // Corde pincee (guitare nylon, ukulele, harpe) : « position » dit ou le doigt pince la corde (pres du bord : plus brillant),
        // « douceur » arrondit les aigus ; les harmoniques hautes s'eteignent avant la fondamentale.
        static Func<float, float> Corde(float h, float extinction, float position, float douceur, int harmoniques = 8)
        {
            var p = new float[harmoniques * 3];
            float premiere = Mathf.Abs(Mathf.Sin(Mathf.PI * position));
            for (int k = 1; k <= harmoniques; k++)
            {
                p[3 * k - 3] = k * (1f + 0.0001f * k * k);   // une vraie corde est un rien plus raide dans l'aigu
                p[3 * k - 2] = Mathf.Abs(Mathf.Sin(Mathf.PI * k * position)) / Mathf.Pow(k, douceur) / premiere;
                p[3 * k - 1] = extinction / (1f + 0.55f * (k - 1));
            }
            return Partiels(h, 0.0025f, p);
        }

        // Cloche de verre (celesta douce) : presque pure, avec une octave et une douzieme legeres.
        static Func<float, float> Verre(float h, float extinction) =>
            Partiels(h, 0.004f, 1f, 1f, extinction, 2f, 0.22f, extinction * 0.45f, 3.01f, 0.07f, extinction * 0.25f, 4.2f, 0.04f, extinction * 0.1f);

        // Kalimba : la lame de metal pincee, ronde, avec un tintement aigu tres bref.
        static Func<float, float> Kalimba(float h, float extinction) =>
            Partiels(h, 0.0012f, 1f, 1f, extinction, 5.93f, 0.28f, 0.035f, 2f, 0.06f, extinction * 0.3f);

        // Steel-drum : l'octave chante presque autant que la note.
        static Func<float, float> SteelPan(float h, float extinction) =>
            Partiels(h, 0.003f, 1f, 1f, extinction, 2f, 0.55f, extinction * 0.75f, 3f, 0.22f, extinction * 0.45f,
                     4f, 0.09f, extinction * 0.3f, 5.03f, 0.04f, extinction * 0.2f);

        // Flute douce : un son presque pur, un vibrato qui s'installe, et un souffle au debut de la note.
        static Func<float, float> Flute(float h, float duree, int graine)
        {
            var son = Tenue(h, duree, 0.07f, 0.25f, 0.3f, h * 0.0045f / 5.4f);
            var souffle = Bruit(graine, 0.4f, 0.1f, 0.09f, 0.008f);
            return t => son(t) + souffle(t) * 0.18f;
        }

        // Violoncelle : un son chaud et riche, qui s'installe et chante avec un vibrato.
        static Func<float, float> Violoncelle(float h, float duree) => Tenue(h, duree, 0.12f, 0.35f, 1f, h * 0.005f / 5.4f);

        // Cordes d'orchestre : trois instruments a peine desaccordes jouent la meme note, avec un vibrato lent.
        static Func<float, float> Cordes(float h, float duree, float montee)
        {
            var a = Tenue(h * 0.997f, duree, montee, 0.6f, 0.7f, h * 0.003f / 5.4f);
            var b = Tenue(h, duree, montee * 1.2f, 0.6f, 0.7f, h * 0.0035f / 5.4f);
            var c = Tenue(h * 1.003f, duree, montee * 0.9f, 0.6f, 0.7f, h * 0.003f / 5.4f);
            return t => (a(t) + b(t) + c(t)) / 3f;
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

        // Caisse claire jouee tout doucement (etouffee, presque un balai) : un souffle court et un corps tres discret.
        static Func<float, float> CaisseDouce(int graine, float queue)
        {
            var bruit = Bruit(graine, 0.45f, 0.12f, queue, 0.002f);
            return t => bruit(t) + Mathf.Sin(Tau * 190f * t) * Mathf.Exp(-t / 0.04f) * 0.35f * Attaque(t, 0.002f);
        }

        // Baguette sur le bord de la caisse (bossa-nova) : un « toc » de bois, sec et clair.
        static Func<float, float> Baguette(int graine)
        {
            var bruit = Bruit(graine, 0.8f, 0.3f, 0.004f, 0.0003f);
            return t => (Mathf.Sin(Tau * 1650f * t) * Mathf.Exp(-t / 0.01f) + Mathf.Sin(Tau * 3800f * t) * 0.3f * Mathf.Exp(-t / 0.004f)) * Attaque(t, 0.0004f)
                       + bruit(t) * 0.5f;
        }

        // Tambour a main (conga, djembe joue doucement) : une note ronde qui descend un peu, et la claque de la paume.
        static Func<float, float> Tambour(float h, float extinction, int graine)
        {
            var paume = Bruit(graine, 0.45f, 0.2f, 0.01f, 0.0005f);
            return t => Mathf.Sin(Tau * (h * t + h * 0.3f * 0.025f * (1f - Mathf.Exp(-t / 0.025f)))) * Mathf.Exp(-t / extinction) * Attaque(t, 0.001f)
                       + paume(t) * 0.35f;
        }

        // ------------------------------------------------------------ Atelier : marimba, basse qui rebondit, claquements de doigts

        static readonly int[] Do = { 60, 64, 67 }, Fa = { 60, 65, 69 }, Sol = { 59, 62, 67 }, Lam = { 60, 64, 69 };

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

        // ------------------------------------------------------------ Lo-fi : piano feutre, batterie douce, basse ronde (re majeur)

        static Bande Lofi()
        {
            double pas = 60.0 / 76.0 / 2.0;
            double balance = 0.22 * pas;
            int[] Mim9 = { 55, 59, 62, 66 }, La13 = { 55, 61, 66, 71 }, ReM9 = { 54, 57, 61, 64 }, Sim9 = { 50, 54, 57, 61 };
            int[][] accords = { Mim9, La13, ReM9, Sim9 };
            int[] basses = { 40, 45, 38, 47 };
            int[][] melodie =
            {
                new[] { 0, 0, 74, 0, 76, 0, 78, 0 }, new[] { 0, 76, 0, 0, 73, 0, 0, 0 }, new[] { 0, 0, 69, 0, 71, 73, 76, 0 }, new[] { 74, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0, 0, 78, 0, 81, 0, 78, 76 }, new[] { 0, 0, 0, 0, 76, 0, 73, 0 }, new[] { 0, 0, 78, 0, 76, 0, 73, 0 }, new[] { 71, 0, 0, 69, 0, 0, 0, 0 },
            };
            int mesures = 16;
            var b = new Bande(mesures * 8 * pas);
            Func<int, double> instant = s => s * pas + (s % 2 == 1 ? balance : 0.0);
            for (int m = 0; m < mesures; m++)
            {
                double t0 = m * 8 * pas;
                int c = m % 4;
                // Batterie douce : grosse caisse sur 1 et sur le « et » de 3, caisse claire etouffee sur 2 et 4, charleston feutre.
                b.Note(t0, 0.5f, GrosseCaisse(0.16f), 0.24f);
                b.Note(t0 + instant(5), 0.5f, GrosseCaisse(0.13f), 0.18f);
                if (c == 3) b.Note(t0 + instant(7), 0.4f, GrosseCaisse(0.1f), 0.12f);
                b.Note(t0 + 2 * pas, 0.4f, CaisseDouce(m * 5 + 1, 0.07f), 0.16f, 0.1f, 0.2f);
                b.Note(t0 + 6 * pas, 0.4f, CaisseDouce(m * 5 + 2, 0.07f), 0.16f, 0.1f, 0.2f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + instant(s), 0.1f, Bruit(m * 16 + s, 0.7f, 0.5f, 0.018f, 0.003f), s % 2 == 1 ? 0.03f : 0.022f, 0.3f);
                // Basse : la fondamentale longue, une petite reponse a la quinte.
                float grave = Hz(basses[c]);
                b.Note(t0, (float)(3.5 * pas), Basse(grave, 0.6f), 0.17f);
                b.Note(t0 + instant(5), (float)(1.2 * pas), Basse(grave * 1.5f, 0.25f), 0.1f);
                b.Note(t0 + 6 * pas, (float)(1.8 * pas), Basse(grave, 0.35f), 0.12f);
                // Accords de piano feutre : poses, puis rejoues tout doucement sur le contretemps.
                for (int i = 0; i < accords[c].Length; i++)
                {
                    float h = Hz(accords[c][i]);
                    double egrene = i * 0.018;
                    b.Note(t0 + egrene, (float)(5 * pas), PianoFeutre(h, 1.6f), 0.07f, -0.2f, 0.35f);
                    b.Note(t0 + instant(5) + egrene, (float)(3 * pas), PianoFeutre(h, 0.9f), 0.035f, -0.2f, 0.35f);
                }
                // Melodie au piano, dans l'aigu ; la seconde fois avec un echo de l'autre cote.
                int[] phrase = melodie[m % 8];
                for (int s = 0; s < 8; s++)
                {
                    int n = phrase[s];
                    if (n == 0) continue;
                    b.Note(t0 + instant(s), 2.2f, PianoFeutre(Hz(n), 1.1f), 0.13f, 0.2f, 0.4f);
                    if (m >= 8) b.Note(t0 + instant(s) + 3 * pas, 1.6f, PianoFeutre(Hz(n), 0.8f), 0.035f, -0.5f, 0.4f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Cafe : bossa-nova, guitare nylon, contrebasse, flute (do majeur)

        static Bande Cafe()
        {
            double pas = 60.0 / 120.0 / 2.0;
            int[] DoM7 = { 55, 59, 64 }, Rem7 = { 57, 60, 65 }, Sol7 = { 53, 59, 62 }, Mim7 = { 55, 59, 62 }, La7 = { 55, 61, 64 }, FaM7 = { 57, 60, 64 };
            int[][] accords = { DoM7, DoM7, Rem7, Sol7, Mim7, La7, Rem7, Sol7, FaM7, FaM7, Mim7, La7, Rem7, Sol7, DoM7, DoM7 };
            int[] basses = { 36, 36, 38, 43, 40, 45, 38, 43, 41, 41, 40, 45, 38, 43, 36, 36 };
            // Melodie de flute : (depart en croches, longueur en croches, note).
            int[][][] melodie =
            {
                new[] { new[] { 0, 6, 76 }, new[] { 6, 2, 79 } }, new[] { new[] { 0, 6, 83 }, new[] { 6, 2, 81 } },
                new[] { new[] { 0, 4, 77 }, new[] { 4, 4, 81 } }, new[] { new[] { 0, 6, 79 }, new[] { 6, 2, 77 } },
                new[] { new[] { 0, 6, 79 }, new[] { 6, 2, 76 } }, new[] { new[] { 0, 4, 73 }, new[] { 4, 4, 76 } },
                new[] { new[] { 0, 6, 77 }, new[] { 6, 2, 74 } }, new[] { new[] { 0, 8, 71 } },
                new[] { new[] { 0, 6, 76 }, new[] { 6, 2, 72 } }, new[] { new[] { 0, 8, 81 } },
                new[] { new[] { 0, 4, 79 }, new[] { 4, 4, 74 } }, new[] { new[] { 0, 6, 73 }, new[] { 6, 2, 76 } },
                new[] { new[] { 0, 4, 77 }, new[] { 4, 4, 81 } }, new[] { new[] { 0, 4, 79 }, new[] { 4, 4, 74 } },
                new[] { new[] { 0, 8, 76 } }, new[] { new[] { 6, 2, 74 } },
            };
            // Le rythme de la bossa-nova, sur deux mesures : les accords de guitare et le « toc » de la baguette.
            int[] bossa = { 0, 3, 6, 10, 13 };
            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                // Grosse caisse tres douce qui suit la basse, maracas en croches.
                b.Note(t0, 0.4f, GrosseCaisse(0.1f), 0.13f);
                b.Note(t0 + 4 * pas, 0.4f, GrosseCaisse(0.1f), 0.11f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, 0.12f, Bruit(m * 16 + s, 0.95f, 0.5f, 0.024f, 0.006f), s % 2 == 1 ? 0.045f : 0.025f, 0.35f);
                // Contrebasse : la fondamentale sur 1, la quinte sur 3.
                float grave = Hz(basses[m]);
                b.Note(t0, (float)(3.6 * pas), Basse(grave, 0.45f), 0.17f, -0.05f);
                b.Note(t0 + 4 * pas, (float)(3.6 * pas), Basse(grave * 1.5f, 0.45f), 0.14f, -0.05f);
                // Guitare nylon et baguette sur le rythme de la bossa ; les cordes graves d'abord, comme un pouce qui gratte.
                foreach (int k in bossa)
                {
                    int s = k - (m % 2) * 8;
                    if (s < 0 || s >= 8) continue;
                    double debut = t0 + s * pas;
                    for (int i = 0; i < accords[m].Length; i++)
                        b.Note(debut + i * 0.008, (float)(2.6 * pas), Corde(Hz(accords[m][i]), 0.9f, 0.18f, 1.4f), 0.06f, -0.25f + 0.1f * i, 0.25f);
                    b.Note(debut, 0.1f, Baguette(m * 9 + s), 0.06f, 0.25f, 0.15f);
                }
                foreach (var note in melodie[m])
                {
                    float duree = (float)(note[1] * pas);
                    b.Note(t0 + note[0] * pas, duree + 0.3f, Flute(Hz(note[2]), duree + 0.25f, m * 3 + note[0]), 0.1f, 0.18f, 0.35f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Nuage : nappes qui flottent, cloches de verre, pas de batterie (re majeur)

        static Bande Nuage()
        {
            double pas = 60.0 / 60.0 / 2.0;
            // Accords : la basse puis la nappe.
            int[][] accords =
            {
                new[] { 50, 57, 61, 64, 66 }, new[] { 47, 54, 57, 62, 64 }, new[] { 43, 50, 54, 57, 59 }, new[] { 45, 52, 57, 59, 64 },
                new[] { 42, 50, 57, 61, 64 }, new[] { 43, 50, 54, 59, 62 }, new[] { 40, 47, 55, 62, 66 }, new[] { 45, 52, 57, 62, 64 },
            };
            // Cloches : (depart en croches, note).
            int[][][] cloches =
            {
                new[] { new[] { 0, 78 }, new[] { 3, 81 }, new[] { 6, 76 } }, new[] { new[] { 2, 74 }, new[] { 4, 78 } },
                new[] { new[] { 0, 83 }, new[] { 3, 81 }, new[] { 6, 78 } }, new[] { new[] { 1, 76 }, new[] { 4, 71 } },
                new[] { new[] { 0, 78 }, new[] { 2, 81 }, new[] { 4, 85 }, new[] { 6, 83 } }, new[] { new[] { 0, 86 }, new[] { 3, 83 }, new[] { 6, 81 } },
                new[] { new[] { 0, 78 }, new[] { 4, 76 }, new[] { 6, 71 } }, new[] { new[] { 2, 74 }, new[] { 4, 76 } },
            };
            int mesures = 16;
            var b = new Bande(mesures * 8 * pas);
            for (int m = 0; m < mesures; m++)
            {
                double t0 = m * 8 * pas;
                int c = m % 8;
                int[] a = accords[c];
                float duree = (float)(8 * pas + 1.6);
                // Basse tres douce, presque une respiration.
                b.Note(t0, duree, Tenue(Hz(a[0]), duree, 1.2f, 1.6f, 0.15f), 0.065f, 0f, 0.2f);
                // Nappe : chaque note jouee deux fois, un rien desaccordee, une a gauche, une a droite.
                for (int i = 1; i < a.Length; i++)
                {
                    float h = Hz(a[i]);
                    b.Note(t0, duree, Tenue(h * 0.998f, duree, 1.4f, 1.6f, 0.3f), 0.03f, -0.5f, 0.6f);
                    b.Note(t0, duree, Tenue(h * 1.002f, duree, 1.7f, 1.6f, 0.3f), 0.03f, 0.5f, 0.6f);
                }
                // Cloches de verre, avec leur echo de l'autre cote ; une octave plus bas la seconde fois.
                foreach (var n in cloches[c])
                {
                    int note = m >= 8 ? n[1] - 12 : n[1];
                    float pan = n[0] % 2 == 0 ? 0.3f : -0.3f;
                    b.Note(t0 + n[0] * pas, 3.5f, Verre(Hz(note), 1.4f), 0.12f, pan, 0.7f);
                    b.Note(t0 + (n[0] + 3) * pas, 2.5f, Verre(Hz(note), 1f), 0.035f, -pan, 0.7f);
                }
                // La seconde fois, une pluie de notes tres douce dans l'aigu.
                if (m >= 8)
                    for (int s = 0; s < 8; s++)
                        b.Note(t0 + s * pas, 2f, Verre(Hz(a[1 + s % 4] + 24), 0.8f), 0.018f, s % 2 == 0 ? -0.6f : 0.6f, 0.8f);
            }
            return b;
        }

        // ------------------------------------------------------------ Jardin zen : kalimba, flute douce, carillon a vent (do pentatonique)

        static Bande Jardin()
        {
            double pas = 60.0 / 80.0 / 2.0;
            // Accords : la basse puis quatre lames de kalimba.
            int[][] accords =
            {
                new[] { 48, 60, 67, 74, 76 }, new[] { 45, 57, 64, 67, 72 }, new[] { 41, 53, 60, 64, 69 }, new[] { 43, 55, 62, 69, 74 },
                new[] { 48, 60, 67, 74, 76 }, new[] { 45, 57, 64, 67, 72 }, new[] { 41, 53, 60, 64, 67 }, new[] { 43, 55, 62, 67, 72 },
            };
            // Ordre des lames, d'un pouce a l'autre (rang dans l'accord, sans la basse).
            int[] lames = { 0, 2, 1, 3, 0, 2, 1, 3 };
            // Flute : (depart en croches, longueur en croches, note).
            int[][][] flute =
            {
                new[] { new[] { 2, 6, 76 } }, new[] { new[] { 0, 4, 79 }, new[] { 4, 4, 76 } }, new[] { new[] { 0, 6, 74 }, new[] { 6, 2, 72 } }, new[] { new[] { 0, 8, 74 } },
                new[] { new[] { 2, 4, 79 }, new[] { 6, 2, 81 } }, new[] { new[] { 0, 6, 84 }, new[] { 6, 2, 81 } }, new[] { new[] { 0, 4, 79 }, new[] { 4, 4, 76 } }, new[] { new[] { 0, 6, 74 } },
                new[] { new[] { 0, 4, 72 }, new[] { 4, 4, 74 } }, new[] { new[] { 0, 8, 76 } }, new[] { new[] { 0, 4, 81 }, new[] { 4, 4, 79 } }, new[] { new[] { 0, 6, 74 }, new[] { 6, 2, 76 } },
                new[] { new[] { 0, 6, 79 }, new[] { 6, 2, 76 } }, new[] { new[] { 0, 4, 74 }, new[] { 4, 4, 72 } }, new[] { new[] { 0, 6, 72 }, new[] { 6, 2, 74 } }, new[] { new[] { 0, 8, 72 } },
            };
            int[] carillon = { 84, 86, 88, 91, 93, 96 };
            var hasard = new System.Random(5);
            int mesures = 16;
            var b = new Bande(mesures * 8 * pas);
            for (int m = 0; m < mesures; m++)
            {
                double t0 = m * 8 * pas;
                int[] a = accords[m % 8];
                // Tambour a main : un coup grave sur 1, deux petits coups plus loin.
                b.Note(t0, 0.6f, Tambour(98f, 0.25f, m * 3), 0.2f, -0.1f, 0.2f);
                b.Note(t0 + 3 * pas, 0.4f, Tambour(196f, 0.12f, m * 3 + 1), 0.07f, 0.2f, 0.2f);
                b.Note(t0 + 6 * pas, 0.4f, Tambour(196f, 0.12f, m * 3 + 2), 0.08f, 0.2f, 0.2f);
                // Note grave tenue, tres douce.
                float duree = (float)(8 * pas + 0.6);
                b.Note(t0, duree, Tenue(Hz(a[0]), duree, 0.3f, 0.6f, 0.2f), 0.09f, 0f, 0.2f);
                // Kalimba en croches.
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, 1.6f, Kalimba(Hz(a[1 + lames[s]]), 0.7f), s % 4 == 0 ? 0.11f : 0.08f, s % 2 == 0 ? -0.3f : 0.3f, 0.35f);
                foreach (var n in flute[m])
                {
                    float d = (float)(n[1] * pas);
                    b.Note(t0 + n[0] * pas, d + 0.3f, Flute(Hz(n[2]), d + 0.25f, m * 5 + n[0]), 0.09f, 0.15f, 0.4f);
                }
                // Carillon a vent, de temps en temps (toujours le meme : la graine est fixe).
                if (m % 2 == 1)
                {
                    double depart = t0 + hasard.Next(0, 6) * pas;
                    int nombre = hasard.Next(3, 6);
                    for (int i = 0; i < nombre; i++)
                    {
                        depart += 0.09 + hasard.NextDouble() * 0.12;
                        b.Note(depart, 2.5f, Verre(Hz(carillon[hasard.Next(carillon.Length)]), 1.2f), 0.022f, (float)(hasard.NextDouble() * 1.4 - 0.7), 0.7f);
                    }
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Lagon : steel-drum, ukulele, percussions legeres (sol majeur)

        static Bande Lagon()
        {
            double pas = 60.0 / 92.0 / 2.0;
            int[] SolU = { 62, 67, 71, 74 }, MimU = { 64, 67, 71, 76 }, DoU = { 60, 64, 67, 72 }, ReU = { 62, 66, 69, 74 }, SimU = { 62, 66, 71, 74 };
            int[][] accords = { SolU, MimU, DoU, ReU, SolU, MimU, DoU, ReU, DoU, ReU, SimU, MimU, DoU, ReU, SolU, SolU };
            int[] basses = { 43, 40, 48, 50, 43, 40, 48, 50, 48, 50, 47, 40, 48, 50, 43, 43 };
            int[][] melodie =
            {
                new[] { 0, 0, 74, 0, 79, 0, 83, 0 }, new[] { 81, 0, 79, 0, 76, 0, 0, 0 }, new[] { 0, 0, 76, 0, 79, 0, 84, 0 }, new[] { 83, 0, 81, 0, 78, 0, 74, 0 },
                new[] { 0, 0, 74, 0, 79, 0, 83, 86 }, new[] { 88, 0, 86, 0, 83, 0, 0, 0 }, new[] { 0, 0, 84, 0, 83, 0, 79, 0 }, new[] { 81, 0, 0, 78, 0, 0, 74, 0 },
                new[] { 76, 0, 0, 79, 0, 0, 84, 0 }, new[] { 81, 0, 0, 78, 0, 0, 74, 0 }, new[] { 78, 0, 0, 74, 0, 0, 71, 0 }, new[] { 76, 0, 79, 0, 83, 0, 0, 0 },
                new[] { 84, 0, 0, 83, 0, 0, 79, 0 }, new[] { 81, 0, 0, 78, 0, 0, 74, 76 }, new[] { 79, 0, 0, 0, 0, 0, 0, 0 }, new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
            };
            // Grattage du ukulele : bas, bas-haut, haut-bas-haut.
            int[] coups = { 0, 2, 3, 5, 6, 7 };
            bool[] versLeBas = { true, true, false, false, true, false };
            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                // Percussions : grosse caisse douce, congas, shaker en croches.
                b.Note(t0, 0.4f, GrosseCaisse(0.11f), 0.15f);
                b.Note(t0 + 4 * pas, 0.4f, GrosseCaisse(0.11f), 0.12f);
                b.Note(t0 + 2 * pas, 0.4f, Tambour(330f, 0.08f, m * 4), 0.07f, 0.35f, 0.2f);
                b.Note(t0 + 3 * pas, 0.4f, Tambour(220f, 0.12f, m * 4 + 1), 0.08f, 0.35f, 0.2f);
                b.Note(t0 + 6 * pas, 0.4f, Tambour(330f, 0.08f, m * 4 + 2), 0.07f, 0.35f, 0.2f);
                b.Note(t0 + 7 * pas, 0.4f, Tambour(220f, 0.12f, m * 4 + 3), 0.08f, 0.35f, 0.2f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, 0.12f, Bruit(m * 16 + s, 0.95f, 0.5f, 0.026f, 0.007f), s % 2 == 1 ? 0.045f : 0.028f, -0.35f);
                // Basse : fondamentale, quinte, fondamentale.
                float grave = Hz(basses[m]);
                b.Note(t0, (float)(2.6 * pas), Basse(grave, 0.35f), 0.17f);
                b.Note(t0 + 3 * pas, (float)(0.9 * pas), Basse(grave * 1.5f, 0.15f), 0.11f);
                b.Note(t0 + 4 * pas, (float)(2.6 * pas), Basse(grave, 0.35f), 0.14f);
                // Ukulele : les cordes sont effleurees l'une apres l'autre, vers le bas ou vers le haut.
                int[] a = accords[m];
                for (int k = 0; k < coups.Length; k++)
                {
                    double debut = t0 + coups[k] * pas;
                    for (int i = 0; i < a.Length; i++)
                    {
                        int corde = versLeBas[k] ? i : a.Length - 1 - i;
                        b.Note(debut + i * 0.011, (float)(1.8 * pas), Corde(Hz(a[corde]), 0.35f, 0.22f, 1.2f, 6), versLeBas[k] ? 0.035f : 0.022f, -0.2f, 0.2f);
                    }
                }
                // Steel-drum, et son echo de l'autre cote.
                for (int s = 0; s < 8; s++)
                {
                    int n = melodie[m][s];
                    if (n == 0) continue;
                    b.Note(t0 + s * pas, 1.4f, SteelPan(Hz(n), 0.45f), 0.13f, 0.25f, 0.35f);
                    b.Note(t0 + (s + 3) * pas, 1.1f, SteelPan(Hz(n), 0.3f), 0.035f, -0.45f, 0.35f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Veillee : harpe et cordes, valse lente (re majeur)

        static Bande Veillee()
        {
            double pas = 60.0 / 84.0 / 2.0;   // une croche ; six croches par mesure (valse a trois temps)
            // Harpe : la basse sur le premier temps, puis l'accord qui monte et redescend.
            int[][] harpe =
            {
                new[] { 50, 57, 62, 66, 69, 66 }, new[] { 49, 57, 61, 64, 69, 64 }, new[] { 47, 54, 59, 62, 66, 62 }, new[] { 45, 54, 57, 61, 66, 61 },
                new[] { 43, 50, 55, 59, 62, 59 }, new[] { 42, 50, 54, 57, 62, 57 }, new[] { 40, 47, 52, 55, 59, 55 }, new[] { 45, 52, 57, 61, 64, 61 },
                new[] { 43, 50, 55, 59, 62, 59 }, new[] { 45, 52, 57, 61, 64, 61 }, new[] { 42, 49, 54, 57, 61, 57 }, new[] { 47, 54, 59, 62, 66, 62 },
                new[] { 40, 47, 52, 55, 59, 55 }, new[] { 45, 52, 57, 61, 64, 61 }, new[] { 50, 57, 62, 66, 69, 66 }, new[] { 38, 50, 57, 62, 66, 62 },
            };
            // Melodie : (depart en croches, longueur en croches, note). Violoncelle la premiere fois, harpe dans l'aigu la seconde.
            int[][][] melodie =
            {
                new[] { new[] { 0, 4, 69 }, new[] { 4, 2, 66 } }, new[] { new[] { 0, 4, 64 }, new[] { 4, 2, 69 } },
                new[] { new[] { 0, 4, 74 }, new[] { 4, 2, 73 } }, new[] { new[] { 0, 6, 69 } },
                new[] { new[] { 0, 4, 71 }, new[] { 4, 2, 74 } }, new[] { new[] { 0, 4, 69 }, new[] { 4, 2, 66 } },
                new[] { new[] { 0, 4, 67 }, new[] { 4, 2, 71 } }, new[] { new[] { 0, 4, 64 }, new[] { 4, 2, 61 } },
                new[] { new[] { 0, 2, 83 }, new[] { 2, 2, 81 }, new[] { 4, 2, 79 } }, new[] { new[] { 0, 4, 76 }, new[] { 4, 2, 73 } },
                new[] { new[] { 0, 2, 81 }, new[] { 2, 2, 78 }, new[] { 4, 2, 73 } }, new[] { new[] { 0, 4, 74 }, new[] { 4, 2, 78 } },
                new[] { new[] { 0, 2, 79 }, new[] { 2, 2, 78 }, new[] { 4, 2, 76 } }, new[] { new[] { 0, 4, 73 }, new[] { 4, 2, 76 } },
                new[] { new[] { 0, 6, 74 } }, new int[0][],
            };
            var b = new Bande(harpe.Length * 6 * pas);
            for (int m = 0; m < harpe.Length; m++)
            {
                double t0 = m * 6 * pas;
                int[] a = harpe[m];
                for (int s = 0; s < 6; s++)
                    b.Note(t0 + s * pas, s == 0 ? 3f : 2f, Corde(Hz(a[s]), s == 0 ? 1.8f : 1.2f, 0.27f, 1.6f), s == 0 ? 0.12f : 0.07f, -0.25f + 0.08f * s, 0.45f);
                // Cordes : l'accord tenu tout doucement, comme un orchestre au loin.
                float duree = (float)(6 * pas + 0.7);
                for (int i = 1; i <= 3; i++)
                    b.Note(t0, duree, Cordes(Hz(a[i]), duree, 0.45f), 0.03f, i == 2 ? 0.4f : -0.1f, 0.6f);
                foreach (var n in melodie[m])
                {
                    float d = (float)(n[1] * pas);
                    if (m < 8) b.Note(t0 + n[0] * pas, d + 0.35f, Violoncelle(Hz(n[2]), d + 0.3f), 0.11f, 0.15f, 0.45f);
                    else b.Note(t0 + n[0] * pas, 2.5f, Corde(Hz(n[2]), 1.3f, 0.2f, 1.4f), 0.11f, 0.2f, 0.5f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Studio Synth : synth analogique chaud, arpeges doux, basse profonde (fa mineur / la bemol majeur)

        static Func<float, float> PluckSynth(float h, float extinction)
        {
            float w = Tau * h;
            return t =>
            {
                float filtre = Mathf.Exp(-t / (extinction * 0.48f));
                return (Mathf.Sin(w * t) * 0.62f + Mathf.Sin(w * 1.0035f * t) * 0.36f
                      + Mathf.Sin(w * 2f * t) * 0.34f * filtre + Mathf.Sin(w * 3f * t) * 0.14f * filtre)
                     * Attaque(t, 0.005f) * Mathf.Exp(-t / extinction);
            };
        }

        static Func<float, float> PadSynth(float h, float duree)
        {
            var a = Tenue(h * 0.9965f, duree, 0.65f, 0.85f, 0.55f, h * 0.0022f / 5.4f);
            var b = Tenue(h * 1.0035f, duree, 0.75f, 0.85f, 0.55f, h * 0.0026f / 5.4f);
            return t => (a(t) + b(t)) * 0.5f;
        }

        static Bande StudioSynth()
        {
            double pas = 60.0 / 108.0 / 2.0;   // croche a 108 BPM (~35.5 s pour 16 mesures)
            int[] Fam9 = { 53, 56, 60, 63, 67 };
            int[] RebM7 = { 49, 53, 56, 60, 65 };
            int[] LabM9 = { 56, 60, 63, 67, 70 };
            int[] Mib6 = { 51, 55, 58, 60, 63 };
            int[][] accords = { Fam9, RebM7, LabM9, Mib6, Fam9, RebM7, LabM9, Mib6, RebM7, Mib6, Fam9, LabM9, RebM7, Mib6, Fam9, Mib6 };
            int[] basses = { 41, 37, 44, 39, 41, 37, 44, 39, 37, 39, 41, 44, 37, 39, 41, 39 };
            int[] ordreArp = { 0, 1, 2, 3, 4, 3, 2, 1 };
            int[][] lead =
            {
                new[] { 0, 0, 72, 0, 75, 0, 77, 0 }, new[] { 75, 0, 0, 72, 0, 0, 68, 0 },
                new[] { 0, 0, 72, 0, 75, 0, 79, 0 }, new[] { 77, 0, 0, 75, 0, 0, 72, 0 },
                new[] { 0, 0, 77, 0, 79, 0, 80, 0 }, new[] { 79, 0, 75, 0, 72, 0, 70, 0 },
                new[] { 72, 0, 75, 0, 79, 0, 75, 0 }, new[] { 72, 0, 0, 0, 0, 0, 0, 0 },
            };
            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                // Pulsation studio douce : grosse caisse ronde, caisse claire feutree, charleston fin.
                b.Note(t0, 0.45f, GrosseCaisse(0.14f), 0.25f);
                b.Note(t0 + 4 * pas, 0.45f, GrosseCaisse(0.13f), 0.23f);
                b.Note(t0 + 2 * pas, 0.35f, CaisseDouce(m * 11 + 1, 0.06f), 0.13f, 0.08f, 0.28f);
                b.Note(t0 + 6 * pas, 0.35f, CaisseDouce(m * 11 + 2, 0.06f), 0.13f, -0.08f, 0.28f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + s * pas, 0.09f, Bruit(m * 19 + s, 0.85f, 0.55f, 0.018f, 0.002f), s % 2 == 1 ? 0.032f : 0.018f, s % 2 == 1 ? 0.35f : -0.35f);

                // Basse analogique chaude sur les temps
                float grave = Hz(basses[m]);
                for (int s = 0; s < 8; s += 2)
                    b.Note(t0 + s * pas, (float)(1.7 * pas), Basse(s == 6 ? grave * 2f : grave, 0.32f), s == 0 ? 0.19f : 0.13f);

                // Nappe analogique chaude tenue sur toute la mesure
                int[] a = accords[m];
                float dureePad = (float)(8.5 * pas);
                for (int i = 0; i < 4; i++)
                    b.Note(t0, dureePad, PadSynth(Hz(a[i]), dureePad), 0.028f, i % 2 == 0 ? -0.35f : 0.35f, 0.5f);

                // Arpege chaud en croches avec leger panoramique stereo
                for (int s = 0; s < 8; s++)
                {
                    int note = a[ordreArp[s]] + 12;
                    float pan = -0.45f + (s / 7f) * 0.9f;
                    b.Note(t0 + s * pas, 0.9f, PluckSynth(Hz(note), 0.26f), 0.085f, pan, 0.42f);
                }

                // Melodie chaude a partir de la seconde moitie
                if (m >= 8)
                {
                    int[] phrase = lead[m - 8];
                    for (int s = 0; s < 8; s++)
                    {
                        int n = phrase[s];
                        if (n == 0) continue;
                        b.Note(t0 + s * pas, 1.4f, PluckSynth(Hz(n), 0.45f), 0.12f, 0.16f, 0.55f);
                        b.Note(t0 + (s + 3) * pas, 1.1f, PluckSynth(Hz(n), 0.32f), 0.03f, -0.42f, 0.6f);
                    }
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Pluie Nocturne : pluie fine sans couture, Rhodes feutre et accords jazz doux (mi bemol majeur)

        static Bande PluieNocturne()
        {
            double pas = 60.0 / 76.0 / 2.0;   // croche lente a 76 BPM (~37.9 s pour 12 mesures)
            int[] Fm9 = { 53, 56, 60, 63, 67 };
            int[] Sib13 = { 56, 62, 67, 70 };
            int[] MibM9 = { 55, 58, 62, 65 };
            int[] Dom9 = { 55, 58, 62, 67 };
            int[] LabM9 = { 55, 60, 63, 67 };
            int[] Sol7 = { 53, 59, 62, 67 };
            int[][] accords = { Fm9, Sib13, MibM9, Dom9, Fm9, Sib13, MibM9, MibM9, LabM9, Sol7, Dom9, Sib13 };
            int[] basses = { 41, 46, 39, 48, 41, 46, 39, 39, 44, 43, 48, 46 };
            int[][] melodie =
            {
                new[] { 0, 0, 75, 0, 79, 0, 77, 0 }, new[] { 74, 0, 0, 70, 0, 0, 0, 0 },
                new[] { 0, 0, 74, 0, 77, 0, 75, 0 }, new[] { 72, 0, 0, 0, 70, 0, 0, 0 },
                new[] { 0, 0, 75, 0, 79, 0, 82, 0 }, new[] { 79, 0, 77, 0, 74, 0, 70, 0 },
            };
            int mesures = accords.Length;
            var b = new Bande(mesures * 8 * pas);

            // Texture de pluie fine en stereo : bruit filtre tres doux avec fondu boucle sans couture.
            var alea = new System.Random(42);
            float gLisse = 0f, gGrave = 0f, dLisse = 0f, dGrave = 0f;
            int nPluie = b.images;
            int fondu = Frequence / 4;
            var pluieG = new float[nPluie + fondu];
            var pluieD = new float[nPluie + fondu];
            for (int i = 0; i < pluieG.Length; i++)
            {
                float wg = (float)alea.NextDouble() * 2f - 1f;
                float wd = (float)alea.NextDouble() * 2f - 1f;
                gLisse += (wg - gLisse) * 0.14f;
                gGrave += (gLisse - gGrave) * 0.012f;
                dLisse += (wd - dLisse) * 0.14f;
                dGrave += (dLisse - dGrave) * 0.012f;
                // Legere ondulation naturelle de l'averse
                float souffle = 0.85f + 0.15f * Mathf.Sin(Tau * i / (float)nPluie * 2f);
                pluieG[i] = (gLisse - gGrave) * 0.068f * souffle;
                pluieD[i] = (dLisse - dGrave) * 0.068f * souffle;
            }
            for (int i = 0; i < nPluie; i++)
            {
                float vg = pluieG[i], vd = pluieD[i];
                if (i < fondu)
                {
                    float k = i / (float)fondu;
                    vg = Mathf.Lerp(pluieG[nPluie + i], vg, k);
                    vd = Mathf.Lerp(pluieD[nPluie + i], vd, k);
                }
                b.donnees[i * 2] += vg;
                b.donnees[i * 2 + 1] += vd;
            }

            // Quelques gouttes cristallines discretes a travers la pluie
            var gouttes = new System.Random(99);
            for (int g = 0; g < 26; g++)
            {
                double tG = gouttes.NextDouble() * (mesures * 8 * pas);
                float fG = 1400f + (float)gouttes.NextDouble() * 1600f;
                float panG = (float)gouttes.NextDouble() * 1.4f - 0.7f;
                b.Note(tG, 0.14f, t => Mathf.Sin(Tau * (fG * t + 3800f * t * t)) * Attaque(t, 0.001f) * Mathf.Exp(-t / 0.024f), 0.016f, panG, 0.35f);
            }

            for (int m = 0; m < mesures; m++)
            {
                double t0 = m * 8 * pas;
                // Basse douce et ronde
                float grave = Hz(basses[m]);
                b.Note(t0, (float)(4.5 * pas), Basse(grave, 0.85f), 0.14f, -0.05f, 0.15f);
                b.Note(t0 + 5 * pas, (float)(2.4 * pas), Basse(grave * 1.5f, 0.5f), 0.08f, -0.05f, 0.15f);

                // Accords de Rhodes feutre egrene doucement
                int[] a = accords[m];
                for (int i = 0; i < a.Length; i++)
                {
                    float h = Hz(a[i]);
                    double egrene = i * 0.028;
                    b.Note(t0 + egrene, (float)(6.4 * pas), PianoElectrique(h, 1.55f), 0.068f, -0.24f + i * 0.14f, 0.42f);
                    if (m % 2 == 1)
                        b.Note(t0 + 5.2 * pas + egrene, (float)(2.8 * pas), PianoElectrique(h, 0.9f), 0.032f, 0.22f - i * 0.1f, 0.38f);
                }

                // Melodie de Rhodes cristalline sur la seconde moitie
                if (m >= 6)
                {
                    int[] phrase = melodie[m - 6];
                    for (int s = 0; s < 8; s++)
                    {
                        int n = phrase[s];
                        if (n == 0) continue;
                        b.Note(t0 + s * pas, 2.3f, PianoElectrique(Hz(n), 1.05f), 0.115f, 0.2f, 0.48f);
                        b.Note(t0 + (s + 3) * pas, 1.8f, Verre(Hz(n + 12), 0.7f), 0.022f, -0.45f, 0.65f);
                    }
                }
            }
            return b;
        }
    }
}
