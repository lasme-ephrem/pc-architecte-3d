using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Le pointeur de la souris, dessine par le code (aucune image a importer) aux couleurs du jeu.
    // Sa forme dit ce qu'on peut faire : fleche partout, doigt sur ce qui se clique, main ouverte sur ce qui s'attrape,
    // main fermee tant qu'on le tient, deux fleches en rond quand on tourne la vue, barre dans un champ de texte.
    // L'interface (UI Toolkit) pose elle-meme la forme de l'element survole : on la lui donne juste avant, a chaque survol.
    public class Pointeur : MonoBehaviour
    {
        public enum Forme { Fleche, Doigt, MainOuverte, MainFermee, Tourner, Texte }

        public const string Cliquable = "cliquable";

        // Forme montree en ce moment (pour les essais).
        public static Forme Courante { get; private set; }

        Atelier atelier;
        Camera cam;
        UIDocument document;
        VisualElement racine;
        Texture2D[] textures;
        Vector2[] pointes;
        UnityEngine.UIElements.Cursor[] curseurs;
        int taille;
        bool saisie, rotation;
        Forme forme3D;

        void Start()
        {
            atelier = GetComponent<Atelier>();
            cam = Camera.main;
            document = FindAnyObjectByType<UIDocument>();
            if (document == null) { enabled = false; return; }
            Fabriquer();
            Attacher();
            Poser(Forme.Fleche);
        }

        // L'interface peut refaire sa racine (changement de reglages d'affichage) : on s'y raccroche.
        void Attacher()
        {
            racine = document.rootVisualElement;
            if (racine != null) racine.RegisterCallback<MouseOverEvent>(evt => { if (evt.target is VisualElement e) Habiller(e); }, TrickleDown.TrickleDown);
        }

        void OnDestroy()
        {
            UnityEngine.Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            if (textures != null) foreach (var t in textures) if (t != null) Destroy(t);
        }

        // Taille du pointeur en pixels : 32 sur un ecran ordinaire, plus grand quand Windows agrandit l'affichage ou en tres haute definition.
        static int TailleVoulue()
        {
            float dpi = Screen.dpi > 1f ? Screen.dpi : 96f;
            float echelle = Mathf.Clamp(Mathf.Max(dpi / 96f, Screen.height / 1440f), 1f, 2f);
            return Mathf.RoundToInt(32f * echelle / 8f) * 8;
        }

        void Fabriquer()
        {
            taille = TailleVoulue();
            if (textures != null) foreach (var t in textures) if (t != null) Destroy(t);
            int n = Enum.GetValues(typeof(Forme)).Length;
            textures = new Texture2D[n];
            pointes = new Vector2[n];
            curseurs = new UnityEngine.UIElements.Cursor[n];
            for (int i = 0; i < n; i++)
            {
                textures[i] = Dessiner((Forme)i, taille, out Vector2 pointe);
                pointes[i] = pointe * (taille / 32f);
                curseurs[i] = new UnityEngine.UIElements.Cursor { texture = textures[i], hotspot = pointes[i] };
            }
        }

        // ------------------------------------------------------------ quelle forme, ou

        Forme Pour(VisualElement e)
        {
            if (saisie) return Forme.MainFermee;
            if (rotation) return Forme.Tourner;
            if (e == null || e == racine) return forme3D;
            for (var x = e; x != null && x != racine; x = x.parent)
            {
                if (x is Button) return x.enabledInHierarchy ? Forme.Doigt : Forme.Fleche;
                if (x is TextField) return Forme.Texte;
                if (x is Slider || x is Toggle) return Forme.Doigt;
                if (x.ClassListContains(Cliquable)) return Forme.Doigt;
                if (x.ClassListContains(Ui.Saisissable)) return Forme.MainOuverte;
            }
            return Forme.Fleche;
        }

        void Habiller(VisualElement e)
        {
            var f = Pour(e);
            e.style.cursor = curseurs[(int)f];
            Courante = f;
        }

        void Poser(Forme f)
        {
            Courante = f;
            UnityEngine.Cursor.SetCursor(textures[(int)f], pointes[(int)f], CursorMode.Auto);
        }

        void LateUpdate()
        {
            if (document.rootVisualElement != racine) Attacher();
            if (racine == null) return;
            if (taille != TailleVoulue()) { Fabriquer(); Poser(Courante); }
            var souris = Mouse.current;
            if (souris != null) Actualiser(souris.position.ReadValue());
        }

        // Choisit la forme d'apres ce que fait le joueur et ce qui se trouve sous ce point de l'ecran.
        // A part de LateUpdate pour pouvoir etre essayee sans souris.
        public void Actualiser(Vector2 pos)
        {
            bool tient = atelier.PieceGlissee != null || (atelier.Etat == EtatJeu.Setup && atelier.Salle.Prise);
            bool tourne = !tient && atelier.Orbite != null && atelier.Orbite.EnRotation;
            // Dans la vue 3D : doigt sur ce qui se clique, main ouverte sur ce qui s'attrape.
            var vue = Forme.Fleche;
            if (!tient && !tourne && cam != null && !InterfaceAtelier.PointeurSurInterface(pos))
            {
                if (atelier.Etat == EtatJeu.Setup) vue = atelier.Salle.Survol != null ? Forme.MainOuverte : Forme.Fleche;
                else if (atelier.Etat == EtatJeu.Atelier)
                {
                    var touches = Physics.RaycastAll(cam.ScreenPointToRay(pos), 100f);
                    for (int i = 0; i < touches.Length; i++)
                    {
                        if (touches[i].collider.GetComponentInParent<CibleFinition>() != null
                            || touches[i].collider.GetComponentInParent<CibleEmplacement>() != null)
                        {
                            vue = Forme.Doigt;
                            break;
                        }
                    }
                }
            }
            if (tient == saisie && tourne == rotation && vue == forme3D) return;
            saisie = tient;
            rotation = tourne;
            forme3D = vue;
            Rafraichir(pos);
        }

        // L'etat vient de changer : l'element sous le pointeur prend sa nouvelle forme tout de suite.
        void Rafraichir(Vector2 pos)
        {
            VisualElement dessous = null;
            if (racine.panel != null)
                dessous = racine.panel.Pick(RuntimePanelUtils.ScreenToPanel(racine.panel, new Vector2(pos.x, Screen.height - pos.y)));
            if (dessous != null) Habiller(dessous);
            Poser(Pour(dessous));
        }

        // ------------------------------------------------------------ dessin des formes
        // Chaque forme est decrite par sa distance signee (negative a l'interieur), dans une grille de 32 x 32, y vers le bas.

        static float Capsule(Vector2 p, float ax, float ay, float bx, float by, float r)
        {
            Vector2 pa = new Vector2(p.x - ax, p.y - ay), ba = new Vector2(bx - ax, by - ay);
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }

        static float Boite(Vector2 p, float cx, float cy, float dx, float dy, float r)
        {
            float qx = Mathf.Abs(p.x - cx) - dx + r, qy = Mathf.Abs(p.y - cy) - dy + r;
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Polygone(Vector2 p, Vector2[] v)
        {
            float d = (p - v[0]).sqrMagnitude, signe = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, b.sqrMagnitude);
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) signe = -signe;
            }
            return signe * Mathf.Sqrt(d);
        }

        // Reunion douce de deux formes : la jointure s'arrondit (le pouce se fond dans la paume).
        static float Fondre(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        // Arc de cercle epais, de l'angle a0 a l'angle a1 (degres, 0 a droite, 90 en bas), avec sa pointe de fleche au bout.
        static float ArcFleche(Vector2 p, float rayon, float a0, float a1, float demi)
        {
            Vector2 c = new Vector2(16f, 16f), q = p - c;
            float milieu = (a0 + a1) * 0.5f, ouverture = (a1 - a0) * 0.5f;
            float angle = Mathf.DeltaAngle(milieu, Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg);
            float d;
            if (Mathf.Abs(angle) <= ouverture) d = Mathf.Abs(q.magnitude - rayon);
            else
            {
                float a = (angle < 0f ? a0 : a1) * Mathf.Deg2Rad;
                d = (q - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rayon).magnitude;
            }
            d -= demi;
            float fin = a1 * Mathf.Deg2Rad;
            Vector2 radial = new Vector2(Mathf.Cos(fin), Mathf.Sin(fin)), tangente = new Vector2(-radial.y, radial.x);
            Vector2 bout = c + radial * rayon;
            float tete = Polygone(p, new[] { bout + radial * 3.3f - tangente * 0.6f, bout + tangente * 4.6f, bout - radial * 3.3f - tangente * 0.6f }) - 0.5f;
            return Mathf.Min(d, tete);
        }

        static readonly Vector2[] PointsFleche =
        {
            new Vector2(4.8f, 3.8f), new Vector2(4.8f, 23.4f), new Vector2(10.5f, 18.4f), new Vector2(19.4f, 18.4f),
        };

        // Distance a la silhouette, et (par « traits ») aux lignes fines dessinees dessus : les plis entre les doigts.
        static float Silhouette(Forme f, Vector2 p, out float traits)
        {
            traits = 99f;
            switch (f)
            {
                case Forme.Doigt:
                {
                    float d = Capsule(p, 12.2f, 6.4f, 12.2f, 18f, 2.5f);
                    d = Mathf.Min(d, Capsule(p, 16.9f, 13.2f, 16.9f, 19f, 2.45f));
                    d = Mathf.Min(d, Capsule(p, 21.5f, 14.2f, 21.5f, 19f, 2.4f));
                    d = Mathf.Min(d, Capsule(p, 25.9f, 15.6f, 25.9f, 19.5f, 2.2f));
                    d = Mathf.Min(d, Boite(p, 19f, 22.2f, 9.2f, 5.6f, 4f));
                    d = Fondre(d, Capsule(p, 7.2f, 18.2f, 11.5f, 23.2f, 2.5f), 1.6f);
                    traits = Mathf.Min(Capsule(p, 14.55f, 15.6f, 14.55f, 19.6f, 0.42f), Mathf.Min(Capsule(p, 19.2f, 16.2f, 19.2f, 19.6f, 0.42f), Capsule(p, 23.7f, 17.2f, 23.7f, 19.9f, 0.42f)));
                    return d;
                }
                case Forme.MainOuverte:
                {
                    float d = Capsule(p, 11.4f, 8.2f, 11.4f, 18f, 2.45f);
                    d = Mathf.Min(d, Capsule(p, 16.2f, 6.2f, 16.2f, 18f, 2.5f));
                    d = Mathf.Min(d, Capsule(p, 21f, 7.4f, 21f, 18f, 2.45f));
                    d = Mathf.Min(d, Capsule(p, 25.6f, 10.4f, 25.6f, 19f, 2.25f));
                    d = Mathf.Min(d, Boite(p, 18.3f, 22f, 9.4f, 5.8f, 4.2f));
                    d = Fondre(d, Capsule(p, 5.2f, 16.2f, 10.6f, 22.4f, 2.5f), 1.6f);
                    traits = Mathf.Min(Capsule(p, 13.8f, 12f, 13.8f, 19f, 0.42f), Mathf.Min(Capsule(p, 18.6f, 11f, 18.6f, 19f, 0.42f), Capsule(p, 23.3f, 13.6f, 23.3f, 19.3f, 0.42f)));
                    return d;
                }
                case Forme.MainFermee:
                {
                    float d = Capsule(p, 11.4f, 14f, 11.4f, 18f, 2.5f);
                    d = Mathf.Min(d, Capsule(p, 16.2f, 13f, 16.2f, 18f, 2.55f));
                    d = Mathf.Min(d, Capsule(p, 21f, 13.4f, 21f, 18f, 2.5f));
                    d = Mathf.Min(d, Capsule(p, 25.6f, 14.8f, 25.6f, 19f, 2.3f));
                    d = Mathf.Min(d, Boite(p, 18.3f, 21.6f, 9.4f, 5.4f, 4.2f));
                    d = Fondre(d, Capsule(p, 8f, 18.4f, 11.6f, 21.6f, 2.4f), 1.6f);
                    traits = Mathf.Min(Capsule(p, 13.8f, 14.6f, 13.8f, 18.6f, 0.42f), Mathf.Min(Capsule(p, 18.6f, 14.1f, 18.6f, 18.6f, 0.42f), Capsule(p, 23.3f, 15.1f, 23.3f, 18.9f, 0.42f)));
                    return d;
                }
                case Forme.Tourner:
                    return Mathf.Min(ArcFleche(p, 8.4f, -160f, -52f, 1.9f), ArcFleche(p, 8.4f, 20f, 128f, 1.9f));
                case Forme.Texte:
                    return Mathf.Min(Capsule(p, 16f, 7f, 16f, 25f, 1.5f), Mathf.Min(Capsule(p, 13f, 6.4f, 19f, 6.4f, 1.5f), Capsule(p, 13f, 25.6f, 19f, 25.6f, 1.5f)));
                default:
                    return Polygone(p, PointsFleche) - 1.1f;
            }
        }

        // Le point actif de chaque forme (dans la grille de 32) : le bout de la fleche, le bout du doigt, le creux de la main.
        static Vector2 Pointe(Forme f)
        {
            switch (f)
            {
                case Forme.Doigt: return new Vector2(12.2f, 4.4f);
                case Forme.MainOuverte:
                case Forme.MainFermee: return new Vector2(17f, 17f);
                case Forme.Tourner:
                case Forme.Texte: return new Vector2(16f, 16f);
                default: return new Vector2(4.1f, 3.1f);
            }
        }

        public static Texture2D Dessiner(Forme f, int taille, out Vector2 pointe)
        {
            pointe = Pointe(f);
            float echelle = taille / 32f, demiPixel = 0.5f / echelle;
            float contour = f == Forme.Fleche ? 1.45f : f == Forme.Texte ? 0.95f : 1.05f;
            Color encre = new Color(0.035f, 0.06f, 0.12f);
            Color haut = Color.white, bas = new Color(0.8f, 0.91f, 1f);
            // La main fermee est teintee : on voit qu'on tient quelque chose.
            if (f == Forme.MainFermee) { haut = new Color(0.86f, 0.96f, 1f); bas = new Color(0.5f, 0.8f, 1f); }
            var pixels = new Color32[taille * taille];
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                {
                    var p = new Vector2((x + 0.5f) / echelle, (y + 0.5f) / echelle);
                    float d = Silhouette(f, p, out float traits);
                    float dans = Mathf.Clamp01(0.5f - d / (2f * demiPixel));
                    float coeur = Mathf.Clamp01(0.5f - (d + contour) / (2f * demiPixel));
                    coeur *= 1f - Mathf.Clamp01(0.5f - traits / (2f * demiPixel));
                    // Ombre portee : la meme silhouette, decalee et adoucie.
                    float ombre = Mathf.Clamp01(0.5f - Silhouette(f, p - new Vector2(0.8f, 1.5f), out _) / 3f) * 0.34f;
                    Color fond = Color.Lerp(haut, bas, Mathf.Clamp01((p.y - 4f) / 22f));
                    Color c = Color.Lerp(encre, fond, coeur);
                    float alpha = dans + (1f - dans) * ombre;
                    if (alpha > 0.001f) c = (c * dans + Color.black * ((1f - dans) * ombre)) / alpha;
                    c.a = alpha;
                    pixels[(taille - 1 - y) * taille + x] = c;
                }
            var texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false) { name = "Pointeur " + f, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

#if UNITY_EDITOR
        // Controle du dessin : ecrit chaque forme en image, a la taille demandee.
        public static void EcrireImages(string dossier, int taille)
        {
            System.IO.Directory.CreateDirectory(dossier);
            foreach (Forme f in Enum.GetValues(typeof(Forme)))
            {
                var t = Dessiner(f, taille, out _);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dossier, "pointeur-" + f + "-" + taille + ".png"), t.EncodeToPNG());
                DestroyImmediate(t);
            }
        }
#endif
    }
}
