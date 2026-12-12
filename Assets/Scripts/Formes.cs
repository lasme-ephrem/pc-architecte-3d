using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Zones d'eclairage RGB pilotees en temps reel par StudioEsthetique.
    public enum ZoneRgb { Boitier, Refroidissement, Memoire, Gpu, CarteMere, Bureau }

    // Fabrique de materiaux (teintes de la palette) et de formes simples.
    public static class Formes
    {
        static Material baseMate;
        static Material baseLumineuse;
        static Material baseSilhouette;
        static Material baseRelief;
        static Material baseVerre;
        static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
        static readonly int BumpScale = Shader.PropertyToID("_BumpScale");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<ZoneRgb, Material> materiauxRgb = new Dictionary<ZoneRgb, Material>();
        static readonly Dictionary<int, Material> materiauxThermiques = new Dictionary<int, Material>();
        static Texture2D posterSecours;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        // Couleur des lumieres des pieces (liseres, moyeux, ruban interieur).
        public static Color CouleurEclairage = Palette.Accent;

        public static void Initialiser(Material mate, Material lumineuse)
        {
            baseMate = mate;
            baseLumineuse = lumineuse;
            cache.Clear();
            materiauxRgb.Clear();
            materiauxThermiques.Clear();
        }

        // relief : nom d'une texture de Resources/Textures qui donne son grain a la surface ;
        // image : texture de couleur, teintee par c ; echelle : nombre de motifs par unite (10 cm).
        public static Material Mat(Color c, float lisse = 0.35f, float metal = 0f, string relief = null, float echelle = 1f, float force = 1f, string image = null)
        {
            string cle = $"m{ColorUtility.ToHtmlStringRGB(c)}-{lisse:0.00}-{metal:0.00}-{relief}-{echelle:0.0}-{force:0.00}-{image}";
            if (cache.TryGetValue(cle, out var m)) return m;
            if (relief != null && baseRelief == null) baseRelief = Resources.Load<Material>("BaseRelief");
            m = new Material(relief != null && baseRelief != null ? baseRelief : baseMate) { name = cle };
            m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, lisse);
            m.SetFloat(Metallic, metal);
            if (relief != null && baseRelief != null)
            {
                m.SetTexture(BumpMap, Resources.Load<Texture2D>("Textures/" + relief));
                m.SetFloat(BumpScale, force);
            }
            if (image != null) m.SetTexture(BaseMap, Resources.Load<Texture2D>("Textures/" + image));
            m.SetTextureScale(BaseMap, Vector2.one * echelle);
            cache[cle] = m;
            return m;
        }

        // Image lumineuse tendue sur un rectangle vertical face a la camera (la dalle d'un ecran allume).
        // Les modeles sont textures a l'echelle du monde : on cale donc l'image sur le centre et la taille du rectangle.
        public static Material Image(string image, Vector3 centre, Vector2 taille, float intensite)
        {
            string cle = $"i{image}-{centre.x:0.00}-{centre.y:0.00}-{taille.x:0.00}";
            if (cache.TryGetValue(cle, out var m)) return m;
            var texture = Resources.Load<Texture2D>("Textures/" + image);
            m = new Material(baseLumineuse) { name = cle };
            m.SetColor(BaseColor, Color.black);
            m.SetTexture(BaseMap, texture);
            m.SetTexture("_EmissionMap", texture);
            m.SetColor(EmissionColor, Color.white * intensite);
            m.EnableKeyword("_EMISSION");
            m.SetFloat(Smoothness, 0.85f);
            // Vu de la camera, la coordonnee horizontale du modele court de droite a gauche : on la retourne.
            var echelle = new Vector2(-1f / taille.x, 1f / taille.y);
            var decalage = new Vector2(-(centre.x - taille.x * 0.5f) / taille.x, -(centre.y - taille.y * 0.5f) / taille.y);
            m.SetTextureScale(BaseMap, echelle);
            m.SetTextureOffset(BaseMap, decalage);
            cache[cle] = m;
            return m;
        }

        // Verre trempe de la vitre laterale : presque transparent, tres brillant. Reglable via ConfigurerVerre().
        public static Material Verre()
        {
            if (cache.TryGetValue("verre", out var m)) return m;
            if (baseVerre == null) baseVerre = Resources.Load<Material>("Verre");
            m = new Material(baseVerre) { name = "verre" };
            cache["verre"] = m;
            return m;
        }

        // Regle la teinte et l'opacite du verre trempe partage (Claire vs Fumee).
        public static void ConfigurerVerre(Color teinte, float opacite, float lisse = 0.96f)
        {
            var m = Verre();
            if (m == null) return;
            m.SetColor(BaseColor, new Color(teinte.r, teinte.g, teinte.b, Mathf.Clamp(opacite, 0.02f, 0.85f)));
            m.SetFloat(Smoothness, Mathf.Clamp01(lisse));
        }

        // Materiau lumineux vivant par zone RGB : mis a jour sans allocation par StudioEsthetique.
        public static Material MateriauRgb(ZoneRgb zone, Color? defaut = null, float intensite = 3.2f)
        {
            if (materiauxRgb.TryGetValue(zone, out var m) && m != null) return m;
            var c = defaut ?? CouleurEclairage;
            m = new Material(baseLumineuse) { name = "rgb-" + zone };
            m.SetColor(BaseColor, c);
            m.SetColor(EmissionColor, c * (intensite * 0.5f));
            m.EnableKeyword("_EMISSION");
            materiauxRgb[zone] = m;
            return m;
        }

        public static void MettreAJourRgb(ZoneRgb zone, Color couleur, float intensite)
        {
            if (!materiauxRgb.TryGetValue(zone, out var m) || m == null) return;
            bool eteint = intensite <= 0.01f;
            m.SetColor(BaseColor, eteint ? Palette.Graphite : couleur);
            m.SetColor(EmissionColor, eteint ? Color.black : couleur * (intensite * 0.5f));
        }

        // Materiau thermique IR en cache par palier de 2 degres (zero allocation en cours d'execution).
        public static Material Thermique(Color couleur, float intensiteEmission = 1.35f, int clePalier = 0)
        {
            if (materiauxThermiques.TryGetValue(clePalier, out var m) && m != null)
            {
                m.SetColor(BaseColor, Color.Lerp(couleur, Color.black, 0.2f));
                m.SetColor(EmissionColor, couleur * intensiteEmission);
                return m;
            }
            m = new Material(baseLumineuse) { name = "ir-" + clePalier };
            m.SetColor(BaseColor, Color.Lerp(couleur, Color.black, 0.2f));
            m.SetColor(EmissionColor, couleur * intensiteEmission);
            m.EnableKeyword("_EMISSION");
            m.SetFloat(Smoothness, 0.25f);
            m.SetFloat(Metallic, 0f);
            materiauxThermiques[clePalier] = m;
            return m;
        }

        // Affiche encadree sur un rectangle vertical (plan du monde, comme Image()) avec repli procedural propre.
        public static Material Poster(string cheminRessource, Vector3 centre, Vector2 taille, float lisse = 0.22f)
        {
            var texture = Resources.Load<Texture2D>(cheminRessource);
            bool secours = texture == null;
            if (secours) texture = CreerPosterSecours();
            string cle = $"p{cheminRessource}-{(secours ? "fb" : "ok")}-{centre.x:0.00}-{centre.y:0.00}-{taille.x:0.00}-{taille.y:0.00}";
            if (cache.TryGetValue(cle, out var m) && m != null) return m;
            m = new Material(baseMate) { name = cle };
            m.SetColor(BaseColor, Color.white);
            m.SetTexture(BaseMap, texture);
            m.SetFloat(Smoothness, lisse);
            m.SetFloat(Metallic, 0.02f);
            // Legere emission douce pour que l'affiche reste lisible meme dans l'ambiance sombre de l'atelier.
            m.SetTexture("_EmissionMap", texture);
            m.SetColor(EmissionColor, new Color(0.14f, 0.14f, 0.14f, 1f));
            m.EnableKeyword("_EMISSION");
            var echelle = new Vector2(-1f / taille.x, 1f / taille.y);
            var decalage = new Vector2(-(centre.x - taille.x * 0.5f) / taille.x, -(centre.y - taille.y * 0.5f) / taille.y);
            m.SetTextureScale(BaseMap, echelle);
            m.SetTextureOffset(BaseMap, decalage);
            m.SetTextureScale("_EmissionMap", echelle);
            m.SetTextureOffset("_EmissionMap", decalage);
            cache[cle] = m;
            return m;
        }

        // Affiche technique procedurale minimaliste si Visuels/poster_atelier n'est pas encore importe.
        static Texture2D CreerPosterSecours()
        {
            if (posterSecours != null) return posterSecours;
            const int n = 256;
            posterSecours = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "PosterSecours", wrapMode = TextureWrapMode.Clamp };
            Color fond = new Color(0.08f, 0.12f, 0.17f, 1f);
            Color grille = new Color(0.14f, 0.22f, 0.29f, 1f);
            Color trait = new Color(0.86f, 0.90f, 0.93f, 1f);
            Color menthe = Palette.Accent;
            Color ambre = Palette.Or;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    Color c = fond;
                    if (x % 16 == 0 || y % 16 == 0) c = grille;
                    if (x < 10 || x >= n - 10 || y < 10 || y >= n - 10) c = trait;
                    else if (x < 14 || x >= n - 14 || y < 14 || y >= n - 14) c = fond;
                    float dx = (x - n * 0.5f) / (n * 0.5f), dy = (y - n * 0.54f) / (n * 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(r - 0.52f) < 0.018f || Mathf.Abs(r - 0.24f) < 0.014f) c = menthe;
                    else if (r > 0.24f && r < 0.51f)
                    {
                        float a = Mathf.Atan2(dy, dx) + r * 2.1f;
                        if (Mathf.Abs(Mathf.Sin(a * 4.5f)) < 0.12f) c = Color.Lerp(fond, trait, 0.72f);
                    }
                    if (y > 28 && y < 44 && x > 32 && x < n - 32 && ((x - 32) % 24 < 16)) c = ambre;
                    posterSecours.SetPixel(x, y, c);
                }
            }
            posterSecours.Apply();
            return posterSecours;
        }

        public static Material Lumineux(Color c, float intensite = 2.5f)
        {
            string cle = $"l{ColorUtility.ToHtmlStringRGB(c)}-{intensite:0.0}";
            if (cache.TryGetValue(cle, out var m)) return m;
            m = new Material(baseLumineuse) { name = cle };
            m.SetColor(BaseColor, c);
            // Lumiere reelle, dosee pour que la couleur reste lisible sans virer au blanc.
            m.SetColor(EmissionColor, c * (intensite * 0.5f));
            cache[cle] = m;
            return m;
        }

        // Matiere transparente et lumineuse des silhouettes (piece attendue a un emplacement libre).
        public static Material Silhouette(Color c, float opacite = 0.3f)
        {
            string cle = $"s{ColorUtility.ToHtmlStringRGB(c)}-{opacite:0.00}";
            if (cache.TryGetValue(cle, out var m)) return m;
            if (baseSilhouette == null) baseSilhouette = Resources.Load<Material>("Silhouette");
            m = new Material(baseSilhouette) { name = cle };
            m.SetColor(BaseColor, new Color(c.r, c.g, c.b, opacite));
            m.SetColor(EmissionColor, c * 0.22f);
            cache[cle] = m;
            return m;
        }

        public static GameObject Groupe(Transform parent, string nom, Vector3 position)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go;
        }

        public static GameObject Bloc(Transform parent, string nom, Vector3 position, Vector3 taille, Material m, Vector3? rotation = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nom;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = taille;
            if (rotation.HasValue) go.transform.localEulerAngles = rotation.Value;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        // axe : 0 = X, 1 = Y, 2 = Z
        public static GameObject Cylindre(Transform parent, string nom, Vector3 position, float diametre, float longueur, int axe, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = nom;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(diametre, longueur * 0.5f, diametre);
            if (axe == 0) go.transform.localEulerAngles = new Vector3(0, 0, 90);
            else if (axe == 2) go.transform.localEulerAngles = new Vector3(90, 0, 0);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        public static GameObject Sphere(Transform parent, string nom, Vector3 position, float diametre, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nom;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * diametre;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        // Cylindre fin reliant deux points (tuyau, bras de lampe).
        public static GameObject Tube(Transform parent, string nom, Vector3 a, Vector3 b, float diametre, Material m)
        {
            var go = Cylindre(parent, nom, (a + b) * 0.5f, diametre, Vector3.Distance(a, b), 1, m);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            return go;
        }

        // Cable souple qui passe par les points donnes, en courbes douces. Sa matiere porte la tresse de la gaine.
        public static GameObject Cable(Transform parent, string nom, Vector3[] points, float diametre, Material m)
        {
            const int cotes = 10, parTroncon = 10;
            var centres = new List<Vector3>();
            int n = points.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p1 = points[i], p2 = points[i + 1];
                // Tangentes raccourcies : la courbe arrondit les coudes sans deborder.
                Vector3 t1 = (p2 - points[Mathf.Max(i - 1, 0)]) * 0.35f, t2 = (points[Mathf.Min(i + 2, n - 1)] - p1) * 0.35f;
                for (int k = 0; k < parTroncon; k++)
                {
                    float t = k / (float)parTroncon, t2c = t * t, t3 = t2c * t;
                    centres.Add((2 * t3 - 3 * t2c + 1) * p1 + (t3 - 2 * t2c + t) * t1 + (-2 * t3 + 3 * t2c) * p2 + (t3 - t2c) * t2);
                }
            }
            centres.Add(points[n - 1]);

            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            float rayon = diametre * 0.5f, longueur = 0f;
            Vector3 normale = Vector3.up;
            for (int i = 0; i < centres.Count; i++)
            {
                Vector3 tangente = (centres[Mathf.Min(i + 1, centres.Count - 1)] - centres[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0 && Mathf.Abs(Vector3.Dot(normale, tangente)) > 0.9f) normale = Vector3.right;
                normale = (normale - tangente * Vector3.Dot(normale, tangente)).normalized;
                Vector3 binormale = Vector3.Cross(tangente, normale);
                if (i > 0) longueur += Vector3.Distance(centres[i], centres[i - 1]);
                for (int j = 0; j <= cotes; j++)
                {
                    float a = 2 * Mathf.PI * j / cotes;
                    Vector3 direction = Mathf.Cos(a) * normale + Mathf.Sin(a) * binormale;
                    sommets.Add(centres[i] + direction * rayon);
                    normales.Add(direction);
                    uv.Add(new Vector2(j / (float)cotes * 2f, longueur / (diametre * 2.5f)));
                }
                if (i == 0) continue;
                int b = (i - 1) * (cotes + 1), h = i * (cotes + 1);
                for (int j = 0; j < cotes; j++)
                {
                    triangles.Add(b + j); triangles.Add(h + j); triangles.Add(b + j + 1);
                    triangles.Add(b + j + 1); triangles.Add(h + j); triangles.Add(h + j + 1);
                }
            }

            var maillage = new Mesh { name = nom };
            maillage.SetVertices(sommets);
            maillage.SetNormals(normales);
            maillage.SetUVs(0, uv);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateTangents();
            maillage.RecalculateBounds();
            var go = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = maillage;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.AddComponent<Cable>().Preparer(maillage, triangles.ToArray(), cotes * 6);
            return go;
        }
    }
}
