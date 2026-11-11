using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Petites images des pieces, rendues depuis leur modele 3D (catalogue, recapitulatif).
    // Un studio miniature loin sous l'atelier : la piece y est posee une image, photographiee par une camera
    // a part, puis retiree. Les pieces de meme forme et de meme teinte partagent leur image.
    public class Vignettes : MonoBehaviour
    {
        const int Largeur = 288, Hauteur = 216;
        static readonly Vector3 Studio = new Vector3(0f, -400f, 0f);
        static Vignettes instance;

        readonly Dictionary<string, RenderTexture> pretes = new Dictionary<string, RenderTexture>();
        readonly Queue<Piece> attente = new Queue<Piece>();
        readonly HashSet<string> demandees = new HashSet<string>();
        Camera appareil;
        Transform plateau;

        static string Cle(Piece p) => p.CleModele(null) + "#" + ColorUtility.ToHtmlStringRGB(p.teinte);

        void Awake()
        {
            instance = this;
            plateau = Formes.Groupe(transform, "Studio des vignettes", Studio).transform;

            var go = new GameObject("Appareil des vignettes");
            go.transform.SetParent(plateau, false);
            appareil = go.AddComponent<Camera>();
            appareil.enabled = false;
            appareil.clearFlags = CameraClearFlags.SolidColor;
            appareil.backgroundColor = Ui.FondCarte;
            appareil.fieldOfView = 24f;
            appareil.allowHDR = false;
            var donnees = go.AddComponent<UniversalAdditionalCameraData>();
            donnees.renderPostProcessing = false;
            donnees.renderShadows = false;

            // Deux lumieres propres au studio : une cle chaude, un contre-jour froid.
            Lampe("Cle", new Vector3(35f, 35f, 0f), Palette.LumiereCle, 1.5f);
            Lampe("Contre-jour", new Vector3(20f, 200f, 0f), Palette.CielAmbiant, 0.7f);
            StartCoroutine(Tirer());
        }

        void Lampe(string nom, Vector3 angles, Color couleur, float intensite)
        {
            var l = new GameObject("Studio " + nom).AddComponent<Light>();
            l.transform.SetParent(plateau, false);
            l.transform.localPosition = new Vector3(0f, 4f, -6f);
            l.transform.localEulerAngles = angles;
            l.type = LightType.Spot;
            l.spotAngle = 120f;
            l.range = 40f;
            l.color = couleur;
            l.intensity = intensite * 60f;
            l.shadows = LightShadows.None;
            // Le projecteur vise le centre du plateau, d'ou qu'il soit.
            l.transform.localPosition = Quaternion.Euler(angles) * Vector3.back * 12f + new Vector3(0f, 2f, 0f);
        }

        // L'image de la piece si elle est prete, sinon null (elle est alors commandee).
        public static Texture Obtenir(Piece p)
        {
            if (instance == null || p == null) return null;
            string cle = Cle(p);
            if (instance.pretes.TryGetValue(cle, out var t) && t != null && t.IsCreated()) return t;
            if (instance.demandees.Add(cle)) instance.attente.Enqueue(p);
            return null;
        }

        // Cadre d'image pour une fiche : montre le pictogramme de la famille en attendant la vignette.
        public static VisualElement Cadre(Piece p, int largeur, int hauteur)
        {
            var cadre = new VisualElement();
            cadre.pickingMode = PickingMode.Ignore;
            cadre.style.width = largeur;
            cadre.style.height = hauteur;
            cadre.style.flexShrink = 0;
            cadre.style.backgroundColor = Ui.FondCarte;
            cadre.style.alignItems = Align.Center;
            cadre.style.justifyContent = Justify.Center;
            cadre.style.overflow = Overflow.Hidden;
            Ui.Arrondir(cadre, 10);
            Ui.Border(cadre, 1, Ui.Trait);
            var picto = Pictos.Creer(Pictos.De(p.emplacement), Mathf.RoundToInt(hauteur * 0.5f), Palette.Alpha(Palette.TexteDoux, 0.5f));
            cadre.Add(picto);
            void Poser(Texture t)
            {
                picto.style.display = DisplayStyle.None;
                cadre.style.backgroundImage = Background.FromRenderTexture((RenderTexture)t);
                cadre.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            }
            var image = Obtenir(p);
            if (image != null) Poser(image);
            else
            {
                // On repasse quelques fois par seconde jusqu'a ce que la photo soit tiree.
                IVisualElementScheduledItem veille = null;
                veille = cadre.schedule.Execute(() =>
                {
                    var t = Obtenir(p);
                    if (t == null) return;
                    Poser(t);
                    veille.Pause();
                }).Every(120);
            }
            return cadre;
        }

        IEnumerator Tirer()
        {
            var fin = new WaitForEndOfFrame();
            while (true)
            {
                if (attente.Count == 0) { yield return null; continue; }
                var p = attente.Dequeue();
                string cle = Cle(p);
                var modele = ModelesPieces.Construire(p, null, plateau, true);
                foreach (var c in modele.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var r in modele.GetComponentsInChildren<Rotor>()) Destroy(r);

                var bornes = new Bounds();
                bool premier = true;
                foreach (var r in modele.GetComponentsInChildren<Renderer>())
                {
                    if (premier) bornes = r.bounds; else bornes.Encapsulate(r.bounds);
                    premier = false;
                }
                if (premier) { Destroy(modele); continue; }

                // Vue de trois quarts, du cote de l'ouverture du boitier (les -Z), un peu en plongee.
                Vector3 direction = new Vector3(0.55f, -0.38f, 1f).normalized;
                float rayon = Mathf.Max(0.05f, bornes.extents.magnitude);
                float distance = rayon / Mathf.Sin(appareil.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.92f;
                appareil.transform.position = bornes.center - direction * distance;
                appareil.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
                appareil.nearClipPlane = Mathf.Max(0.02f, distance - rayon * 1.5f);
                appareil.farClipPlane = distance + rayon * 1.5f;

                var image = new RenderTexture(Largeur, Hauteur, 24, RenderTextureFormat.ARGB32) { name = "Vignette " + cle, antiAliasing = 4 };
                image.Create();
                appareil.targetTexture = image;
                appareil.enabled = true;
                yield return fin;
                appareil.enabled = false;
                appareil.targetTexture = null;
                pretes[cle] = image;
                Destroy(modele);
            }
        }

        void OnDestroy()
        {
            foreach (var t in pretes.Values) if (t != null) t.Release();
            if (instance == this) instance = null;
        }
    }
}
