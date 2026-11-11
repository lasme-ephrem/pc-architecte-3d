using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PCArchitecte.Outils
{
    // Dessine l'icone du jeu (un boitier vu de cote, vitre ouverte sur la carte mere et ses trois ventilateurs)
    // et l'installe comme icone de l'executable. Le dessin est fait de formes simples, lisibles en petit.
    public static class GenerateurIcone
    {
        const string Chemin = "Assets/Resources/Icone.png";
        const int Taille = 512;

        [MenuItem("PC Architecte/Fabriquer l'icone")]
        public static void Fabriquer()
        {
            var t = new Texture2D(Taille, Taille, TextureFormat.RGBA32, false);
            for (int y = 0; y < Taille; y++)
                for (int x = 0; x < Taille; x++)
                {
                    // Trois echantillons par cote : bords nets sans escalier.
                    Color somme = Color.clear;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            Color c = Pixel((x + (sx + 0.5f) / 3f) / Taille, (y + (sy + 0.5f) / 3f) / Taille);
                            somme += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                        }
                    float a = somme.a / 9f;
                    t.SetPixel(x, y, a > 0.0001f ? new Color(somme.r / 9f / a, somme.g / 9f / a, somme.b / 9f / a, a) : Color.clear);
                }
            t.Apply();
            File.WriteAllBytes(Chemin, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(Chemin);
            var import = (TextureImporter)AssetImporter.GetAtPath(Chemin);
            import.textureType = TextureImporterType.Default;
            import.alphaIsTransparency = true;
            import.mipmapEnabled = true;
            import.npotScale = TextureImporterNPOTScale.None;
            import.textureCompression = TextureImporterCompression.Uncompressed;
            import.wrapMode = TextureWrapMode.Clamp;
            import.SaveAndReimport();
            var icone = AssetDatabase.LoadAssetAtPath<Texture2D>(Chemin);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icone }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[PC Architecte] Icone fabriquee : " + Chemin);
        }

        // ------------------------------------------------------------ dessin (coordonnees de 0 a 1, y vers le haut)

        static Color couleur;

        static Color Pixel(float x, float y)
        {
            couleur = Color.clear;
            // Fond : carre arrondi, bleu nuit, plus clair en haut
            Poser(Rect(x, y, 0.5f, 0.5f, 0.5f, 0.5f, 0.115f), Color.Lerp(Hex("#0A1018"), Hex("#1B3B55"), y));
            Poser(Rect(x, y, 0.5f, 0.5f, 0.5f, 0.5f, 0.115f) * (1f - Rect(x, y, 0.5f, 0.5f, 0.488f, 0.488f, 0.105f)), new Color(1f, 1f, 1f, 0.16f));
            // Halo derriere le boitier
            float halo = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.52f)) / 0.46f);
            Poser(Rect(x, y, 0.5f, 0.5f, 0.488f, 0.488f, 0.105f) * halo * halo * 0.35f, Palette.Accent);

            // Boitier en aluminium
            Poser(Rect(x, y, 0.5f, 0.5f, 0.29f, 0.335f, 0.035f), Color.Lerp(Hex("#8D98A5"), Hex("#E3E9EF"), y));
            // Interieur vu a travers la vitre
            float vitre = Rect(x, y, 0.5f, 0.5f, 0.25f, 0.295f, 0.02f);
            Poser(vitre, Color.Lerp(Hex("#0C131B"), Hex("#16283A"), y));
            // Carte mere, processeur, barrettes
            Poser(Rect(x, y, 0.385f, 0.585f, 0.115f, 0.165f, 0.012f), Palette.CarteMere);
            Poser(Rect(x, y, 0.36f, 0.64f, 0.05f, 0.05f, 0.008f), Palette.Or);
            Poser(Rect(x, y, 0.36f, 0.64f, 0.026f, 0.026f, 0.004f), Hex("#F4D98A"));
            foreach (float bx in new[] { 0.445f, 0.47f })
                Poser(Rect(x, y, bx, 0.62f, 0.007f, 0.085f, 0.004f), Palette.Accent);
            // Carte graphique et son bandeau lumineux
            Poser(Rect(x, y, 0.43f, 0.415f, 0.165f, 0.04f, 0.012f), Hex("#39424E"));
            Poser(Rect(x, y, 0.41f, 0.4f, 0.1f, 0.008f, 0.004f), Palette.Valide);
            // Alimentation
            Poser(Rect(x, y, 0.36f, 0.275f, 0.09f, 0.05f, 0.01f), Hex("#232B35"));
            Poser(Rect(x, y, 0.36f, 0.31f, 0.07f, 0.006f, 0.003f), Palette.Or);
            // Trois ventilateurs lumineux
            foreach (float vy in new[] { 0.68f, 0.5f, 0.32f })
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.665f, vy));
                Poser(Net(0.075f - d), Hex("#1A2632"));
                Poser(Net(0.068f - d) * Net(d - 0.052f), Palette.Accent);
                // Pales : six secteurs clairs
                float angle = Mathf.Atan2(y - vy, x - 0.665f) + d * 9f;
                float pale = Mathf.Clamp01(Mathf.Sin(angle * 6f) * 3f);
                Poser(Net(0.05f - d) * Net(d - 0.02f) * pale * 0.55f, Hex("#5A6B7C"));
                Poser(Net(0.02f - d), Palette.Accent);
            }
            // Reflet en biais sur la vitre
            float bande = Mathf.Clamp01(1f - Mathf.Abs((x - y) + 0.08f) / 0.07f);
            Poser(vitre * bande * 0.13f, Color.white);
            return couleur;
        }

        static void Poser(float part, Color c)
        {
            float a = Mathf.Clamp01(part) * c.a;
            if (a <= 0f) return;
            float total = a + couleur.a * (1f - a);
            couleur = new Color((c.r * a + couleur.r * couleur.a * (1f - a)) / total,
                                (c.g * a + couleur.g * couleur.a * (1f - a)) / total,
                                (c.b * a + couleur.b * couleur.a * (1f - a)) / total, total);
        }

        // 1 a l'interieur d'un rectangle arrondi (centre, demi-tailles, rayon), 0 dehors, bord net.
        static float Rect(float x, float y, float cx, float cy, float demiL, float demiH, float rayon)
        {
            float dx = Mathf.Max(Mathf.Abs(x - cx) - (demiL - rayon), 0f), dy = Mathf.Max(Mathf.Abs(y - cy) - (demiH - rayon), 0f);
            return Net(rayon - Mathf.Sqrt(dx * dx + dy * dy));
        }

        static float Net(float distance) => Mathf.Clamp01(distance * Taille * 0.75f + 0.5f);

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }
    }
}
