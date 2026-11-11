using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Fabrique de materiaux (teintes de la palette) et de formes simples.
    public static class Formes
    {
        static Material baseMate;
        static Material baseLumineuse;
        static Material baseSilhouette;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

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
        }

        public static Material Mat(Color c, float lisse = 0.35f, float metal = 0f)
        {
            string cle = $"m{ColorUtility.ToHtmlStringRGB(c)}-{lisse:0.00}-{metal:0.00}";
            if (cache.TryGetValue(cle, out var m)) return m;
            m = new Material(baseMate) { name = cle };
            m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, lisse);
            m.SetFloat(Metallic, metal);
            cache[cle] = m;
            return m;
        }

        public static Material Lumineux(Color c, float intensite = 2.5f)
        {
            string cle = $"l{ColorUtility.ToHtmlStringRGB(c)}-{intensite:0.0}";
            if (cache.TryGetValue(cle, out var m)) return m;
            m = new Material(baseLumineuse) { name = cle };
            m.SetColor(BaseColor, c);
            m.SetColor(EmissionColor, c * intensite);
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
    }
}
