using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PCArchitecte.Outils
{
    // Fabrique les textures de matiere (grain, metal brosse, circuit, bois, tresse, crepi)
    // dans Assets/Resources/Textures. Toutes se repetent sans raccord visible.
    // Les fichiers « _n » sont des reliefs (normal maps), les fichiers « _a » des couleurs.
    public static class GenerateurTextures
    {
        const string Dossier = "Assets/Resources/Textures";

        [MenuItem("PC Architecte/Fabriquer les textures")]
        public static void Fabriquer()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Resources", "Textures");

            // Grain fin : plastique, peinture, caoutchouc
            Relief("grain_n", 256, 2.2f, (u, v) => Fractal(u, v, 48, 3, 11));
            // Metal brosse : stries longues dans un sens
            Relief("metal_brosse_n", 512, 1.6f, (u, v) => 0.75f * Etire(u, v, 3, 220, 21) + 0.25f * Etire(u, v, 6, 90, 22));
            // Crepi du mur
            Relief("mur_n", 256, 3f, (u, v) => Fractal(u, v, 10, 4, 31));
            // Gaine tressee des cables : deux nappes de fils croisees
            Relief("tresse_n", 256, 4f, (u, v) =>
                Mathf.Max(Mathf.Abs(Mathf.Sin((u + v) * Mathf.PI * 12)), Mathf.Abs(Mathf.Sin((u - v) * Mathf.PI * 12))));

            // Circuit imprime : pistes, pastilles, vernis
            var pistes = Pistes(512);
            Relief("circuit_n", 512, 2.5f, (u, v) => Lire(pistes, 512, u, v) * 0.6f + 0.05f * Fractal(u, v, 64, 2, 41));
            Couleur("circuit_a", 512, (u, v) =>
            {
                float p = Lire(pistes, 512, u, v);
                float vernis = 0.62f + 0.08f * Fractal(u, v, 6, 3, 42);
                float c = Mathf.Lerp(vernis, 1f, p);
                return new Color(c, c, c);
            });

            // Bois : veines etirees, lames, noeuds legers
            Func<float, float, float> veine = (u, v) =>
            {
                float lame = Mathf.Floor(v * 4f);
                float ondule = Fractal(u + lame * 0.37f, v, 3, 3, 51) * 0.35f;
                return 0.5f + 0.5f * Mathf.Sin((v * 4f + ondule + Etire(u + lame * 0.19f, v, 2, 40, 52) * 0.6f) * Mathf.PI * 14f);
            };
            Relief("bois_n", 512, 1.4f, (u, v) => veine(u, v) * 0.5f - Joint(v, 4) * 2f);
            Couleur("bois_a", 512, (u, v) =>
            {
                float lame = Mathf.Floor(v * 4f);
                float teinte = 0.82f + 0.12f * Hasard((int)lame, 7, 53);
                float c = teinte * (0.78f + 0.22f * veine(u, v)) * (1f - 0.5f * Joint(v, 4));
                return new Color(c, c * 0.97f, c * 0.92f);
            });

            // Ecran allume : un bureau avec son fond, sa barre des taches et une fenetre de mesures
            Couleur("ecran_a", 512, (u, v) =>
            {
                var fond = Color.Lerp(new Color(0.03f, 0.08f, 0.16f), new Color(0.05f, 0.42f, 0.52f), Mathf.Clamp01(v * 0.8f + 0.25f * Mathf.Sin(u * 5f + v * 3f)));
                float vague = Mathf.Clamp01(1f - Mathf.Abs(v - 0.45f - 0.18f * Mathf.Sin(u * 4.2f)) * 9f);
                Color c = Color.Lerp(fond, new Color(0.35f, 0.85f, 1f), vague * 0.35f);
                // Barre des taches et ses icones
                if (v < 0.07f)
                {
                    c = new Color(0.04f, 0.06f, 0.09f);
                    float pas = u * 24f;
                    if (pas > 9f && pas < 15f && Mathf.Abs(pas - Mathf.Floor(pas) - 0.5f) < 0.3f && v > 0.018f && v < 0.052f)
                        c = Color.Lerp(new Color(0.24f, 0.78f, 1f), new Color(0.88f, 0.69f, 0.29f), Hasard((int)pas, 3, 61));
                }
                // Fenetre : barre de titre, courbe de mesure, barres
                if (u > 0.08f && u < 0.56f && v > 0.2f && v < 0.86f)
                {
                    c = new Color(0.07f, 0.09f, 0.12f);
                    if (v > 0.8f) c = new Color(0.12f, 0.15f, 0.19f);
                    float courbe = 0.55f + 0.1f * Mathf.Sin(u * 30f) + 0.05f * Mathf.Sin(u * 71f);
                    if (v < 0.76f && v > 0.44f && Mathf.Abs(v - courbe) < 0.012f) c = new Color(0.36f, 0.88f, 0.54f);
                    float barre = (u - 0.1f) * 22f;
                    if (v < 0.4f && v > 0.24f && barre > 0f && barre - Mathf.Floor(barre) < 0.6f && v - 0.24f < 0.03f + 0.12f * Hasard((int)barre, 5, 62))
                        c = new Color(0.24f, 0.78f, 1f);
                }
                // Seconde fenetre : lignes de texte
                if (u > 0.62f && u < 0.93f && v > 0.34f && v < 0.8f)
                {
                    c = new Color(0.09f, 0.11f, 0.15f);
                    float ligne = (0.78f - v) * 26f;
                    if (ligne > 0f && ligne - Mathf.Floor(ligne) < 0.45f && u < 0.66f + 0.24f * Hasard((int)ligne, 9, 63) && u > 0.645f)
                        c = new Color(0.75f, 0.8f, 0.86f);
                }
                return c;
            });

            AssetDatabase.Refresh();
            foreach (var chemin in Directory.GetFiles(Dossier, "*.png"))
            {
                var import = (TextureImporter)AssetImporter.GetAtPath(chemin.Replace('\\', '/'));
                bool relief = Path.GetFileNameWithoutExtension(chemin).EndsWith("_n");
                import.textureType = relief ? TextureImporterType.NormalMap : TextureImporterType.Default;
                import.sRGBTexture = !relief;
                import.wrapMode = TextureWrapMode.Repeat;
                import.anisoLevel = 6;
                import.mipmapEnabled = true;
                import.SaveAndReimport();
            }
            Debug.Log("[PC Architecte] Textures fabriquees dans " + Dossier);
        }

        // ------------------------------------------------------------ ecriture

        static void Couleur(string nom, int taille, Func<float, float, Color> f)
        {
            var t = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                    t.SetPixel(x, y, f((x + 0.5f) / taille, (y + 0.5f) / taille));
            Ecrire(nom, t);
        }

        // Transforme une hauteur (0 a 1) en relief : la pente devient la direction de la surface.
        static void Relief(string nom, int taille, float force, Func<float, float, float> hauteur)
        {
            var h = new float[taille * taille];
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                    h[y * taille + x] = hauteur((x + 0.5f) / taille, (y + 0.5f) / taille);
            var t = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                {
                    float gauche = h[y * taille + (x + taille - 1) % taille], droite = h[y * taille + (x + 1) % taille];
                    float bas = h[((y + taille - 1) % taille) * taille + x], haut = h[((y + 1) % taille) * taille + x];
                    var n = new Vector3((gauche - droite) * force, (bas - haut) * force, 1f).normalized;
                    t.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            Ecrire(nom, t);
        }

        static void Ecrire(string nom, Texture2D t)
        {
            t.Apply();
            File.WriteAllBytes(Dossier + "/" + nom + ".png", t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        // ------------------------------------------------------------ motifs qui se repetent

        static float Hasard(int x, int y, int graine)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263 + graine * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        // Bruit doux, periodique : fx et fy cellules sur la largeur et la hauteur.
        static float Bruit(float u, float v, int fx, int fy, int graine)
        {
            float x = u * fx, y = v * fy;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = x - x0, ty = y - y0;
            tx = tx * tx * (3 - 2 * tx);
            ty = ty * ty * (3 - 2 * ty);
            int xa = ((x0 % fx) + fx) % fx, xb = (xa + 1) % fx, ya = ((y0 % fy) + fy) % fy, yb = (ya + 1) % fy;
            return Mathf.Lerp(Mathf.Lerp(Hasard(xa, ya, graine), Hasard(xb, ya, graine), tx),
                              Mathf.Lerp(Hasard(xa, yb, graine), Hasard(xb, yb, graine), tx), ty);
        }

        static float Fractal(float u, float v, int frequence, int octaves, int graine)
        {
            float somme = 0, poids = 0, amplitude = 1;
            for (int o = 0; o < octaves; o++)
            {
                somme += amplitude * Bruit(u - Mathf.Floor(u), v - Mathf.Floor(v), frequence << o, frequence << o, graine + o);
                poids += amplitude;
                amplitude *= 0.5f;
            }
            return somme / poids;
        }

        static float Etire(float u, float v, int fx, int fy, int graine) => Bruit(u - Mathf.Floor(u), v - Mathf.Floor(v), fx, fy, graine);

        // Rainure entre deux lames : 1 au creux, 0 ailleurs.
        static float Joint(float v, int lames)
        {
            float d = Mathf.Abs(v * lames - Mathf.Round(v * lames));
            return Mathf.Clamp01(1f - d * 60f);
        }

        static float Lire(float[] image, int taille, float u, float v)
        {
            int x = Mathf.Clamp((int)(u * taille), 0, taille - 1), y = Mathf.Clamp((int)(v * taille), 0, taille - 1);
            return image[y * taille + x];
        }

        // Pistes d'un circuit : traits droits et a 45 degres, termines par une pastille.
        static float[] Pistes(int taille)
        {
            var image = new float[taille * taille];
            var alea = new System.Random(7);
            Action<int, int, int> point = (x, y, rayon) =>
            {
                for (int dy = -rayon; dy <= rayon; dy++)
                    for (int dx = -rayon; dx <= rayon; dx++)
                        if (dx * dx + dy * dy <= rayon * rayon)
                            image[(((y + dy) % taille) + taille) % taille * taille + (((x + dx) % taille) + taille) % taille] = 1f;
            };
            int[] dxs = { 1, 1, 0, -1, -1, -1, 0, 1 }, dys = { 0, 1, 1, 1, 0, -1, -1, -1 };
            for (int piste = 0; piste < 120; piste++)
            {
                // Les pistes partent d'une grille : elles restent paralleles, comme sur une vraie carte.
                int x = alea.Next(taille / 8) * 8, y = alea.Next(taille / 8) * 8, direction = alea.Next(4) * 2;
                point(x, y, 3);
                for (int troncon = 0; troncon < 2 + alea.Next(4); troncon++)
                {
                    int longueur = 16 + alea.Next(12) * 8;
                    for (int i = 0; i < longueur; i++)
                    {
                        x += dxs[direction];
                        y += dys[direction];
                        point(x, y, 1);
                    }
                    direction = (direction + (alea.Next(2) == 0 ? 1 : 7)) % 8;
                }
                point(x, y, 3);
            }
            return image;
        }
    }
}
