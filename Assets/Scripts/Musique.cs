using System;
using UnityEngine;

namespace PCArchitecte
{
    // Les musiques du jeu, une par palette de sons, fabriquees par le code : aucun fichier audio.
    // Direction artistique douce, chaleureuse et apaisante, pensee pour concevoir et monter un PC en toute serenite.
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
                case "aurore": b = AuroreBoreale(); break;
                case "brise": b = BriseEte(); break;
                case "cosmos": b = NebuleuseDouce(); break;
                case "bibliotheque": b = BibliothequeBois(); break;
                default: b = Atelier(); break;
            }
            // Reverberation adaptee a l'espace de chaque ambiance (toutes bouclees sans couture sur deux passes).
            if (code == "nuage") b.Reverberer(0.88f, 0.25f);
            else if (code == "cosmos") b.Reverberer(0.90f, 0.26f, 0.68f);
            else if (code == "aurore") b.Reverberer(0.89f, 0.28f, 0.64f);
            else if (code == "synth") b.Reverberer(0.86f, 0.28f, 0.64f);
            else if (code == "atelier") b.Reverberer(0.84f, 0.36f, 0.56f);
            else if (code == "brise") b.Reverberer(0.82f, 0.35f, 0.48f);
            else if (code == "bibliotheque") b.Reverberer(0.81f, 0.40f, 0.46f);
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

        // Rhodes feutre chaleureux avec tremolo lent tres doux (zero brillance agressive).
        static Func<float, float> RhodesDoux(float h, float extinction, float tremoloHz = 2.4f)
        {
            float w = Tau * h;
            return t =>
            {
                float env = Attaque(t, 0.008f) * Mathf.Exp(-t / extinction);
                float trem = 0.88f + 0.12f * Mathf.Sin(Tau * tremoloHz * t);
                float mod = 0.42f * Mathf.Exp(-t / 0.22f);
                return (Mathf.Sin(w * t + mod * Mathf.Sin(w * t)) * 0.84f
                      + Mathf.Sin(w * 2f * t) * 0.14f * Mathf.Exp(-t / (extinction * 0.45f))
                      + Mathf.Sin(w * 3f * t) * 0.03f * Mathf.Exp(-t / 0.06f)) * env * trem;
            };
        }

        // Vibraphone doux : presque une sinusoide pure avec un battement chaleureux lent.
        static Func<float, float> Vibraphone(float h, float extinction)
        {
            float w = Tau * h;
            return t =>
            {
                float trem = 0.84f + 0.16f * Mathf.Sin(Tau * 4.2f * t);
                return (Mathf.Sin(w * t) * Mathf.Exp(-t / extinction)
                      + Mathf.Sin(w * 4f * t) * 0.09f * Mathf.Exp(-t / 0.045f)) * Attaque(t, 0.005f) * trem;
            };
        }

        // Nappe velours ultra-douce : trois sinus legerement desaccordes sans harmoniques dures.
        static Func<float, float> NappeVelours(float h, float duree, float montee = 1.2f, float descente = 1.4f)
        {
            var a = Tenue(h * 0.9975f, duree, montee, descente, 0.22f, h * 0.0018f / 5.4f);
            var b = Tenue(h, duree, montee * 1.1f, descente, 0.18f);
            var c = Tenue(h * 1.0025f, duree, montee * 0.95f, descente, 0.22f, h * 0.0020f / 5.4f);
            return t => (a(t) + b(t) + c(t)) / 3f;
        }

        // Basse velours : fondamentale ronde et enveloppante, sans attaque metallique.
        static Func<float, float> BasseVelours(float h, float extinction)
        {
            float w = Tau * h;
            return t => (Mathf.Sin(w * t) * 0.86f + Mathf.Sin(w * 2f * t) * 0.14f * Mathf.Exp(-t / 0.18f))
                       * Attaque(t, 0.018f) * Mathf.Exp(-t / extinction);
        }

        // ------------------------------------------------------------ Atelier (defaut) : DA douce, lumineuse et sereine (fa majeur, 68 BPM)
        // Piano feutre chaleureux, arpeges de guitare nylon douce, nappes velours et cloches cristallines en echo.

        static Bande Atelier()
        {
            double pas = 60.0 / 68.0 / 2.0;   // une croche lente a 68 BPM (~56.5 s pour 16 mesures)
            int[] FaM9 = { 53, 57, 60, 64, 67 };
            int[] Rem9 = { 50, 53, 57, 60, 64 };
            int[] SibM9 = { 50, 53, 57, 60, 62 };
            int[] Do69 = { 52, 55, 57, 62, 64 };
            int[] Lam7 = { 52, 55, 60, 64, 67 };
            int[] Solm9 = { 50, 53, 58, 62, 65 };
            int[] Do9sus = { 53, 55, 58, 62, 65 };

            int[][] accords =
            {
                FaM9, Rem9, SibM9, Do69, FaM9, Lam7, Solm9, Do9sus,
                SibM9, Lam7, Solm9, FaM9, SibM9, Do9sus, Rem9, Do69,
            };
            int[] basses = { 41, 38, 46, 48, 41, 45, 43, 48, 46, 45, 43, 41, 46, 48, 38, 48 };
            int[] arpege = { 0, 2, 3, 4, 2, 3, 4, 2 };

            // Melodie calme, aerienne et chantante : (depart en croches, note MIDI), laisse toujours de l'espace pour respirer.
            int[][][] melodie =
            {
                new[] { new[] { 2, 76 }, new[] { 5, 79 }, new[] { 7, 77 } },
                new[] { new[] { 0, 76 }, new[] { 4, 72 } },
                new[] { new[] { 2, 74 }, new[] { 5, 77 }, new[] { 7, 76 } },
                new[] { new[] { 0, 74 }, new[] { 4, 72 } },
                new[] { new[] { 2, 76 }, new[] { 5, 81 }, new[] { 7, 79 } },
                new[] { new[] { 0, 76 }, new[] { 4, 74 } },
                new[] { new[] { 2, 74 }, new[] { 5, 77 }, new[] { 7, 74 } },
                new[] { new[] { 0, 72 } },

                new[] { new[] { 0, 77 }, new[] { 3, 81 }, new[] { 6, 79 } },
                new[] { new[] { 0, 76 }, new[] { 4, 72 } },
                new[] { new[] { 0, 74 }, new[] { 3, 77 }, new[] { 6, 76 } },
                new[] { new[] { 0, 72 }, new[] { 4, 69 } },
                new[] { new[] { 0, 74 }, new[] { 3, 77 }, new[] { 6, 81 } },
                new[] { new[] { 0, 79 }, new[] { 4, 77 } },
                new[] { new[] { 0, 76 }, new[] { 4, 74 } },
                new[] { new[] { 0, 72 } },
            };

            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                int[] a = accords[m];
                float dureeMesure = (float)(8 * pas + 1.15);

                // Basse velours douce sur le 1er temps et reponse discrete sur le 3e temps
                float grave = Hz(basses[m]);
                b.Note(t0, (float)(4.6 * pas), BasseVelours(grave, 1.45f), 0.155f, 0f, 0.12f);
                b.Note(t0 + 4 * pas, (float)(3.8 * pas), BasseVelours(grave * 1.5f, 1.1f), 0.085f, 0f, 0.14f);

                // Nappe velours chaude en fond pour envelopper tout l'atelier
                for (int i = 0; i < 4; i++)
                    b.Note(t0, dureeMesure, NappeVelours(Hz(a[i]), dureeMesure, 1.1f, 1.3f), 0.025f, i % 2 == 0 ? -0.48f : 0.48f, 0.55f);

                // Accords de piano feutre egrene tres doucement sur le temps 1 (et reprise feutree sur la seconde moitie)
                for (int i = 0; i < a.Length; i++)
                {
                    double egrene = i * 0.026;
                    float pan = -0.26f + i * 0.12f;
                    b.Note(t0 + egrene, (float)(6.2 * pas), PianoFeutre(Hz(a[i]), 2.1f), 0.058f, pan, 0.42f);
                    if (m % 2 == 1)
                        b.Note(t0 + 5 * pas + egrene, (float)(2.8 * pas), RhodesDoux(Hz(a[i]), 1.25f), 0.028f, -pan, 0.42f);
                }

                // Arpege delicat a la guitare nylon douce en croches panoramisees
                for (int s = 0; s < 8; s++)
                {
                    int note = a[arpege[s]];
                    float pan = -0.38f + (s % 4) * 0.25f;
                    b.Note(t0 + s * pas, 1.85f, Corde(Hz(note), 1.05f, 0.28f, 1.75f, 6), s % 2 == 0 ? 0.044f : 0.032f, pan, 0.36f);
                }

                // Pulsation organique ultra-discrete seulement sur la seconde moitie (souffle leger, jamais intrusif)
                if (m >= 8)
                {
                    b.Note(t0, 0.45f, GrosseCaisse(0.18f), 0.085f, 0f, 0.12f);
                    b.Note(t0 + 4 * pas, 0.45f, GrosseCaisse(0.16f), 0.065f, 0f, 0.12f);
                    for (int s = 0; s < 8; s++)
                        b.Note(t0 + s * pas, 0.11f, Bruit(m * 17 + s, 0.55f, 0.5f, 0.022f, 0.008f), s % 2 == 1 ? 0.018f : 0.011f, s % 2 == 1 ? 0.32f : -0.32f, 0.2f);
                }

                // Melodie lumineuse : Rhodes doux dans la premiere phrase, double d'une cloche de verre cristalline dans la seconde
                foreach (var n in melodie[m])
                {
                    double instant = t0 + n[0] * pas;
                    float freq = Hz(n[1]);
                    b.Note(instant, 2.7f, RhodesDoux(freq, 1.45f), 0.115f, 0.16f, 0.48f);
                    if (m >= 8)
                        b.Note(instant + 0.02, 2.4f, Verre(freq, 1.25f), 0.038f, -0.32f, 0.65f);
                    else
                        b.Note(instant + 3 * pas, 1.8f, RhodesDoux(freq, 0.9f), 0.024f, -0.45f, 0.55f);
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

        // ------------------------------------------------------------ Aurore Boreale : piano nordique feutre, violoncelle doux et eclats de verre (mi bemol majeur, 64 BPM)

        static Bande AuroreBoreale()
        {
            double pas = 60.0 / 64.0 / 2.0;   // croche tres calme a 64 BPM (~60 s pour 16 mesures)
            int[] MibM9 = { 51, 55, 58, 62, 65 };
            int[] Dom9 = { 48, 51, 55, 58, 62 };
            int[] LabM9 = { 48, 51, 56, 60, 63 };
            int[] Sib69 = { 50, 53, 55, 58, 62 };
            int[] Fam9 = { 48, 53, 56, 60, 63 };
            int[] Solm7 = { 50, 55, 58, 62, 65 };

            int[][] accords =
            {
                MibM9, Dom9, LabM9, Sib69, MibM9, Solm7, LabM9, Sib69,
                LabM9, Sib69, Dom9, Solm7, Fam9, Sib69, MibM9, Sib69,
            };
            int[] basses = { 39, 36, 44, 46, 39, 43, 44, 46, 44, 46, 36, 43, 41, 46, 39, 46 };
            // Chant lent du violoncelle (mesures 8 a 15) : (depart en croches, longueur, note MIDI)
            int[][][] violoncelle =
            {
                new[] { new[] { 0, 5, 63 }, new[] { 5, 3, 67 } },
                new[] { new[] { 0, 6, 65 }, new[] { 6, 2, 62 } },
                new[] { new[] { 0, 5, 63 }, new[] { 5, 3, 60 } },
                new[] { new[] { 0, 8, 62 } },
                new[] { new[] { 0, 4, 60 }, new[] { 4, 4, 63 } },
                new[] { new[] { 0, 6, 65 }, new[] { 6, 2, 62 } },
                new[] { new[] { 0, 8, 63 } },
                new[] { new[] { 0, 6, 62 } },
            };
            // Notes aigues de piano nordique minimaliste
            int[][][] motifPiano =
            {
                new[] { new[] { 0, 75 }, new[] { 4, 79 }, new[] { 6, 77 } },
                new[] { new[] { 2, 74 }, new[] { 6, 70 } },
                new[] { new[] { 0, 72 }, new[] { 3, 75 }, new[] { 6, 79 } },
                new[] { new[] { 0, 77 }, new[] { 4, 74 } },
                new[] { new[] { 0, 75 }, new[] { 3, 79 }, new[] { 6, 82 } },
                new[] { new[] { 0, 79 }, new[] { 4, 77 } },
                new[] { new[] { 0, 75 }, new[] { 4, 72 } },
                new[] { new[] { 0, 74 } },
            };

            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                int[] a = accords[m];
                float duree = (float)(8 * pas + 1.45);

                // Respiration grave + nappe polaire aerienne
                b.Note(t0, duree, NappeVelours(Hz(basses[m]), duree, 1.35f, 1.5f), 0.075f, 0f, 0.35f);
                for (int i = 1; i < a.Length; i++)
                    b.Note(t0, duree, NappeVelours(Hz(a[i]), duree, 1.45f, 1.6f), 0.024f, i % 2 == 0 ? -0.55f : 0.55f, 0.65f);

                // Piano feutre nordique : accords poses lentement, main gauche puis main droite
                for (int i = 0; i < a.Length; i++)
                {
                    b.Note(t0 + i * 0.045, (float)(7.5 * pas), PianoFeutre(Hz(a[i]), 2.6f), 0.068f, -0.22f + i * 0.11f, 0.55f);
                }

                // Motif cristallin du piano dans l'aigu
                foreach (var n in motifPiano[m % 8])
                {
                    double debut = t0 + n[0] * pas;
                    b.Note(debut, 3.2f, PianoFeutre(Hz(n[1]), 1.85f), 0.105f, 0.24f, 0.58f);
                    if (m >= 8)
                        b.Note(debut + 2 * pas, 2.8f, Verre(Hz(n[1] + 12), 1.3f), 0.022f, -0.52f, 0.78f);
                }

                // Violoncelle chaud et expressif sur la seconde moitie
                if (m >= 8)
                {
                    foreach (var n in violoncelle[m - 8])
                    {
                        float d = (float)(n[1] * pas);
                        b.Note(t0 + n[0] * pas, d + 0.55f, Violoncelle(Hz(n[2]), d + 0.5f), 0.088f, -0.18f, 0.52f);
                    }
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Brise d'Ete : guitare acoustique arpegee, Rhodes doux et flute boisee (sol majeur, 74 BPM)

        static Bande BriseEte()
        {
            double pas = 60.0 / 74.0 / 2.0;   // croche douce a 74 BPM (~51.9 s pour 16 mesures)
            int[] SolM9 = { 55, 59, 62, 66, 69 };
            int[] Mim9 = { 52, 55, 59, 62, 66 };
            int[] DoM9 = { 48, 55, 59, 62, 64 };
            int[] Re6 = { 50, 54, 57, 59, 62 };
            int[] Sim7 = { 50, 54, 57, 59, 66 };
            int[] Lam9 = { 48, 52, 55, 59, 64 };

            int[][] accords =
            {
                SolM9, DoM9, Mim9, Re6, SolM9, DoM9, Lam9, Re6,
                DoM9, Re6, Sim7, Mim9, DoM9, Re6, SolM9, SolM9,
            };
            int[] basses = { 43, 48, 40, 50, 43, 48, 45, 50, 48, 50, 47, 40, 48, 50, 43, 43 };
            int[] motifGuitare = { 0, 2, 1, 3, 2, 4, 3, 2 };

            // Melodie lumineuse a la flute douce
            int[][][] flute =
            {
                new[] { new[] { 2, 4, 74 }, new[] { 6, 2, 76 } },
                new[] { new[] { 0, 6, 79 }, new[] { 6, 2, 76 } },
                new[] { new[] { 0, 4, 74 }, new[] { 4, 4, 71 } },
                new[] { new[] { 0, 6, 74 } },
                new[] { new[] { 2, 4, 76 }, new[] { 6, 2, 79 } },
                new[] { new[] { 0, 4, 83 }, new[] { 4, 4, 81 } },
                new[] { new[] { 0, 4, 79 }, new[] { 4, 4, 76 } },
                new[] { new[] { 0, 6, 74 } },

                new[] { new[] { 0, 4, 76 }, new[] { 4, 4, 79 } },
                new[] { new[] { 0, 6, 78 }, new[] { 6, 2, 74 } },
                new[] { new[] { 0, 4, 74 }, new[] { 4, 4, 71 } },
                new[] { new[] { 0, 6, 76 } },
                new[] { new[] { 0, 4, 79 }, new[] { 4, 4, 76 } },
                new[] { new[] { 0, 4, 78 }, new[] { 4, 4, 74 } },
                new[] { new[] { 0, 8, 71 } },
                new int[0][],
            };

            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                int[] a = accords[m];

                // Basse acoustique ronde et douce
                float grave = Hz(basses[m]);
                b.Note(t0, (float)(4.2 * pas), BasseVelours(grave, 1.15f), 0.145f, -0.05f, 0.15f);
                b.Note(t0 + 4 * pas, (float)(3.6 * pas), BasseVelours(grave * 1.5f, 0.9f), 0.095f, -0.05f, 0.15f);

                // Tambour cadre feutre tres leger
                b.Note(t0, 0.5f, Tambour(88f, 0.22f, m * 5 + 1), 0.11f, -0.1f, 0.18f);
                b.Note(t0 + 5 * pas, 0.38f, Tambour(176f, 0.10f, m * 5 + 2), 0.045f, 0.22f, 0.2f);

                // Guitare acoustique en fingerpicking chaleureux (alternance gauche/droite)
                for (int s = 0; s < 8; s++)
                {
                    int note = a[motifGuitare[s]];
                    float pan = -0.32f + (s % 2) * 0.28f;
                    b.Note(t0 + s * pas, 1.9f, Corde(Hz(note), 1.1f, 0.22f, 1.55f, 7), s % 4 == 0 ? 0.072f : 0.052f, pan, 0.34f);
                }

                // Tierces tenues au Rhodes doux pour la chaleur d'ete
                for (int i = 1; i <= 3; i++)
                    b.Note(t0 + i * 0.02, (float)(7.5 * pas), RhodesDoux(Hz(a[i]), 2.1f, 2.0f), 0.042f, 0.25f - i * 0.1f, 0.42f);

                // Melodie boisee a la flute douce
                foreach (var n in flute[m])
                {
                    float d = (float)(n[1] * pas);
                    b.Note(t0 + n[0] * pas, d + 0.35f, Flute(Hz(n[2]), d + 0.3f, m * 7 + n[0]), 0.085f, 0.18f, 0.45f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Nebuleuse Douce : nappes spatiales velours et harpe celeste sans batterie (la majeur, 56 BPM)

        static Bande NebuleuseDouce()
        {
            double pas = 60.0 / 56.0 / 2.0;   // croche tres lente a 56 BPM (~68.6 s pour 16 mesures)
            int[] LaM9 = { 45, 52, 56, 59, 61, 64 };
            int[] Fadm9 = { 42, 49, 52, 56, 57, 61 };
            int[] ReM9 = { 38, 45, 52, 54, 57, 61 };
            int[] Mi69 = { 40, 47, 52, 54, 56, 61 };
            int[] Sim9 = { 47, 54, 57, 59, 61, 66 };
            int[] Dodm7 = { 49, 56, 59, 61, 64, 68 };

            int[][] accords =
            {
                LaM9, Fadm9, ReM9, Mi69, LaM9, Dodm7, ReM9, Mi69,
                ReM9, Mi69, Fadm9, Dodm7, Sim9, Mi69, LaM9, Mi69,
            };
            int[] ordreHarpe = { 1, 2, 3, 4, 5, 4, 3, 2 };

            var b = new Bande(accords.Length * 8 * pas);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                int[] a = accords[m];
                float duree = (float)(8 * pas + 1.85);

                // Sous-basse profonde et respirante
                b.Note(t0, duree, NappeVelours(Hz(a[0]), duree, 1.5f, 1.8f), 0.082f, 0f, 0.25f);

                // Grande nappe cosmique tres douce en stereo large
                for (int i = 1; i < a.Length; i++)
                {
                    float h = Hz(a[i]);
                    float pan = (i % 2 == 0 ? -0.62f : 0.62f);
                    b.Note(t0, duree, NappeVelours(h, duree, 1.6f, 1.8f), 0.022f, pan, 0.72f);
                }

                // Gouttes de harpe & verre en orbite lente gauche <-> droite
                for (int s = 0; s < 8; s++)
                {
                    int note = a[ordreHarpe[s]] + 12;
                    float pan = Mathf.Sin((m * 8 + s) * 0.45f) * 0.68f;
                    b.Note(t0 + s * pas, 3.4f, Corde(Hz(note), 1.9f, 0.30f, 1.85f, 6), s % 2 == 0 ? 0.056f : 0.036f, pan, 0.62f);
                    if (s % 4 == 0)
                        b.Note(t0 + s * pas + 0.04, 3.8f, Verre(Hz(note + (m >= 8 ? 12 : 0)), 1.8f), 0.042f, -pan, 0.78f);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ Bibliotheque & Bois : jazz de salon feutre, piano chaud, contrebasse et vibraphone (si bemol majeur, 72 BPM)

        static Bande BibliothequeBois()
        {
            double pas = 60.0 / 72.0 / 2.0;   // croche swing tres douce a 72 BPM (~53.3 s pour 16 mesures)
            double balance = 0.20 * pas;
            int[] SibM9 = { 50, 53, 57, 60 };
            int[] Solm9 = { 50, 53, 57, 58 };
            int[] Dom9 = { 50, 51, 55, 58 };
            int[] Fa13 = { 51, 57, 62, 65 };
            int[] MibM9 = { 51, 55, 58, 62 };
            int[] Rem7 = { 50, 53, 57, 60 };

            int[][] accords =
            {
                SibM9, Solm9, Dom9, Fa13, SibM9, Solm9, Dom9, Fa13,
                MibM9, Fa13, Rem7, Solm9, Dom9, Fa13, SibM9, Fa13,
            };
            int[] basses = { 46, 43, 48, 41, 46, 43, 48, 41, 39, 41, 38, 43, 48, 41, 46, 41 };
            // Melodie soyeuse au vibraphone
            int[][] melodie =
            {
                new[] { 0, 0, 74, 0, 77, 0, 74, 0 }, new[] { 72, 0, 0, 70, 0, 0, 0, 0 },
                new[] { 0, 0, 72, 0, 75, 0, 74, 0 }, new[] { 70, 0, 0, 69, 0, 0, 0, 0 },
                new[] { 0, 0, 74, 0, 77, 0, 81, 0 }, new[] { 79, 0, 0, 77, 0, 0, 74, 0 },
                new[] { 0, 0, 75, 0, 74, 0, 72, 0 }, new[] { 70, 0, 0, 0, 0, 0, 0, 0 },
            };

            var b = new Bande(accords.Length * 8 * pas);
            Func<int, double> instant = s => s * pas + (s % 2 == 1 ? balance : 0.0);
            for (int m = 0; m < accords.Length; m++)
            {
                double t0 = m * 8 * pas;
                int[] a = accords[m];

                // Balais jazz ultra-doux : frottement leger et petite pulsation ronde
                b.Note(t0, 0.4f, GrosseCaisse(0.14f), 0.11f, 0f, 0.1f);
                b.Note(t0 + 2 * pas, 0.35f, CaisseDouce(m * 7 + 1, 0.065f), 0.065f, 0.18f, 0.22f);
                b.Note(t0 + 6 * pas, 0.35f, CaisseDouce(m * 7 + 2, 0.065f), 0.065f, -0.18f, 0.22f);
                for (int s = 0; s < 8; s++)
                    b.Note(t0 + instant(s), 0.11f, Bruit(m * 23 + s, 0.65f, 0.52f, 0.025f, 0.008f), s % 2 == 1 ? 0.024f : 0.015f, 0.28f);

                // Contrebasse chaleureuse qui marche doucement sur les temps
                float grave = Hz(basses[m]);
                float suivant = Hz(basses[(m + 1) % basses.Length]);
                b.Note(t0, (float)(2.4 * pas), BasseVelours(grave, 0.72f), 0.165f, -0.08f, 0.14f);
                b.Note(t0 + 4 * pas, (float)(2.2 * pas), BasseVelours(grave * 1.5f, 0.62f), 0.125f, -0.08f, 0.14f);
                b.Note(t0 + 6 * pas, (float)(1.8 * pas), BasseVelours((grave + suivant) * 0.5f, 0.52f), 0.105f, -0.08f, 0.14f);

                // Accords de piano feutre boises
                for (int i = 0; i < a.Length; i++)
                {
                    double egrene = i * 0.02;
                    b.Note(t0 + egrene, (float)(4.8 * pas), PianoFeutre(Hz(a[i]), 1.75f), 0.068f, -0.22f + i * 0.1f, 0.36f);
                    b.Note(t0 + instant(5) + egrene, (float)(2.6 * pas), PianoFeutre(Hz(a[i]), 1.0f), 0.036f, -0.18f + i * 0.1f, 0.36f);
                }

                // Melodie au vibraphone chaud (une octave plus calme sur la premiere moitie, reponse en echo sur la seconde)
                int[] phrase = melodie[m % 8];
                for (int s = 0; s < 8; s++)
                {
                    int n = phrase[s];
                    if (n == 0) continue;
                    b.Note(t0 + instant(s), 2.5f, Vibraphone(Hz(n), 1.4f), 0.115f, 0.22f, 0.45f);
                    if (m >= 8)
                        b.Note(t0 + instant(s) + 3 * pas, 1.8f, Vibraphone(Hz(n), 0.95f), 0.03f, -0.42f, 0.52f);
                }
            }
            return b;
        }
    }
}
