using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Types de donnees des composants graphiques V5.
    public struct SegmentJauge
    {
        public string libelle;
        public float valeur;
        public Color couleur;
        public string texte;
    }

    public struct EntreeBarre
    {
        public string libelle;
        public float valeur;
        public float valeurSecondaire; // optionnel : ex. 1% Low FPS sur la meme barre
        public string texteValeur;
        public string sousDetail;
        public Color couleur;
    }

    public struct OptionVisuelle
    {
        public string titre;
        public string sousTitre;
        public string badge;
        public string picto;
        public Texture2D apercu;
        public Color couleurFond;
        public Color couleurAccent;
    }

    // Graphique vectoriel temps reel (Painter2D) : courbes simples, multi-series, sparklines, seuils thermiques/OC.
    public class CourbeTelemetry : VisualElement
    {
        public struct SerieCourbe
        {
            public string nom;
            public Color couleur;
            public float[] valeurs;
        }

        readonly List<SerieCourbe> series = new List<SerieCourbe>();
        readonly List<float> tamponFlux = new List<float>();
        Color couleurFlux = Palette.Accent;
        float? minForce, maxForce;
        float? valeurSeuil;
        Color couleurSeuil = Palette.ThermiqueCritique;

        public bool AfficherGrille { get; set; } = true;
        public bool AfficherAire { get; set; } = true;
        public bool AfficherPointFinal { get; set; } = true;
        public float EpaisseurLigne { get; set; } = 2.1f;

        public CourbeTelemetry()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Dessiner;
        }

        public void DefinirDonnees(float[] valeurs, Color couleur, float? min = null, float? max = null)
        {
            series.Clear();
            if (valeurs != null && valeurs.Length > 0)
                series.Add(new SerieCourbe { nom = "", couleur = couleur, valeurs = valeurs });
            minForce = min;
            maxForce = max;
            MarkDirtyRepaint();
        }

        public void DefinirSeries(IList<SerieCourbe> nouvellesSeries, float? min = null, float? max = null)
        {
            series.Clear();
            if (nouvellesSeries != null)
            {
                for (int i = 0; i < nouvellesSeries.Count; i++)
                    if (nouvellesSeries[i].valeurs != null && nouvellesSeries[i].valeurs.Length > 0)
                        series.Add(nouvellesSeries[i]);
            }
            minForce = min;
            maxForce = max;
            MarkDirtyRepaint();
        }

        public void DefinirSeuil(float? seuil, Color? couleur = null)
        {
            valeurSeuil = seuil;
            if (couleur.HasValue) couleurSeuil = couleur.Value;
            MarkDirtyRepaint();
        }

        // Mode streaming temps reel (Moniteur Systeme OS, Stress Test Overclock 20s).
        public void AjouterPoint(float valeur, Color? couleur = null, int maxPoints = 60, float? min = null, float? max = null)
        {
            if (couleur.HasValue) couleurFlux = couleur.Value;
            if (min.HasValue) minForce = min;
            if (max.HasValue) maxForce = max;
            tamponFlux.Add(valeur);
            while (tamponFlux.Count > Mathf.Max(2, maxPoints)) tamponFlux.RemoveAt(0);
            series.Clear();
            series.Add(new SerieCourbe { nom = "", couleur = couleurFlux, valeurs = tamponFlux.ToArray() });
            MarkDirtyRepaint();
        }

        public void ReinitialiserFlux()
        {
            tamponFlux.Clear();
            series.Clear();
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w < 4f || h < 4f || float.IsNaN(w) || float.IsNaN(h)) return;

            var p = ctx.painter2D;
            float padX = AfficherGrille ? 6f : 3f;
            float padY = AfficherGrille ? 7f : 4f;
            float gw = Mathf.Max(2f, w - padX * 2f);
            float gh = Mathf.Max(2f, h - padY * 2f);

            // Grille horizontale discrete facon oscilloscope / Linear telemetry.
            if (AfficherGrille)
            {
                p.lineWidth = 1f;
                p.strokeColor = Palette.Alpha(Palette.TexteDoux, Palette.EstClair ? 0.16f : 0.11f);
                const int lignes = 3;
                for (int i = 0; i <= lignes; i++)
                {
                    float y = padY + gh * (i / (float)lignes);
                    p.BeginPath();
                    p.MoveTo(new Vector2(padX, y));
                    p.LineTo(new Vector2(padX + gw, y));
                    p.Stroke();
                }
            }

            if (series.Count == 0) return;

            // Bornes Y communes a toutes les series (incluant le seuil s'il existe).
            float minV = float.MaxValue, maxV = float.MinValue;
            for (int s = 0; s < series.Count; s++)
            {
                var vals = series[s].valeurs;
                for (int i = 0; i < vals.Length; i++)
                {
                    float v = vals[i];
                    if (float.IsNaN(v) || float.IsInfinity(v)) continue;
                    if (v < minV) minV = v;
                    if (v > maxV) maxV = v;
                }
            }
            if (minV == float.MaxValue) return;
            if (valeurSeuil.HasValue)
            {
                minV = Mathf.Min(minV, valeurSeuil.Value);
                maxV = Mathf.Max(maxV, valeurSeuil.Value);
            }
            float lo = minForce ?? (minV - Mathf.Max(1f, (maxV - minV) * 0.12f));
            float hi = maxForce ?? (maxV + Mathf.Max(1f, (maxV - minV) * 0.12f));
            if (hi - lo < 0.001f) { lo -= 1f; hi += 1f; }

            float Y(float v) => padY + gh * (1f - Mathf.Clamp01((v - lo) / (hi - lo)));

            // Ligne de seuil en pointilles (ex. limite thermique 85°C ou cible FPS).
            if (valeurSeuil.HasValue)
            {
                float sy = Y(valeurSeuil.Value);
                p.lineWidth = 1.25f;
                p.strokeColor = Palette.Alpha(couleurSeuil, 0.72f);
                const float tiret = 5f, espace = 4f;
                for (float x = padX; x < padX + gw; x += tiret + espace)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(x, sy));
                    p.LineTo(new Vector2(Mathf.Min(x + tiret, padX + gw), sy));
                    p.Stroke();
                }
            }

            // Dessin de chaque serie : aire translucide, halo doux, trace principal net et point final lumineux.
            for (int s = 0; s < series.Count; s++)
            {
                var serie = series[s];
                var vals = serie.valeurs;
                if (vals == null || vals.Length == 0) continue;

                int n = vals.Length;
                float bas = padY + gh;

                if (n == 1)
                {
                    float cy = Y(vals[0]);
                    p.fillColor = serie.couleur;
                    p.BeginPath();
                    p.MoveTo(new Vector2(padX + gw + 3f, cy));
                    p.Arc(new Vector2(padX + gw, cy), 3f, 0f, 360f);
                    p.ClosePath();
                    p.Fill();
                    continue;
                }

                // Aire remplie sous la courbe (double couche pour un effet de fondu vertical propre).
                if (AfficherAire && (s == 0 || series.Count == 1))
                {
                    p.fillColor = Palette.Alpha(serie.couleur, Palette.EstClair ? 0.14f : 0.16f);
                    p.BeginPath();
                    p.MoveTo(new Vector2(padX, bas));
                    for (int i = 0; i < n; i++)
                        p.LineTo(new Vector2(padX + gw * (i / (float)(n - 1)), Y(vals[i])));
                    p.LineTo(new Vector2(padX + gw, bas));
                    p.ClosePath();
                    p.Fill();
                }

                // Halo lumineux subtil sous le trait.
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.lineWidth = EpaisseurLigne * 2.5f;
                p.strokeColor = Palette.Alpha(serie.couleur, Palette.EstClair ? 0.14f : 0.22f);
                p.BeginPath();
                for (int i = 0; i < n; i++)
                {
                    var pt = new Vector2(padX + gw * (i / (float)(n - 1)), Y(vals[i]));
                    if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
                }
                p.Stroke();

                // Courbe principale nette.
                p.lineWidth = EpaisseurLigne;
                p.strokeColor = serie.couleur;
                p.BeginPath();
                for (int i = 0; i < n; i++)
                {
                    var pt = new Vector2(padX + gw * (i / (float)(n - 1)), Y(vals[i]));
                    if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
                }
                p.Stroke();

                // Point final avec anneau lumineux.
                if (AfficherPointFinal)
                {
                    var fin = new Vector2(padX + gw, Y(vals[n - 1]));
                    p.fillColor = Palette.Alpha(serie.couleur, 0.28f);
                    p.BeginPath();
                    p.MoveTo(fin + new Vector2(5.5f, 0f));
                    p.Arc(fin, 5.5f, 0f, 360f);
                    p.ClosePath();
                    p.Fill();

                    p.fillColor = serie.couleur;
                    p.BeginPath();
                    p.MoveTo(fin + new Vector2(3f, 0f));
                    p.Arc(fin, 3f, 0f, 360f);
                    p.ClosePath();
                    p.Fill();
                }
            }
        }
    }

    // Systeme de design unifie V5 "Edition Ultime" :
    //   - 4 themes temps reel (AtelierSombre, StudioClair, CarboneNeon, Blueprint) synchronises avec Palette ;
    //   - surfaces verre depoli a bordure fine (1px) et reflet superieur lumineux ;
    //   - widgets riches reutilisables : CarteVitree, PanneauV5, TuileStat, Pilule, Badge, BarreJauge,
    //     JaugeDegradee, JaugeThermique, BarreEmpilee, GraphiqueCourbe, Sparkline, BarresHorizontales,
    //     OngletsPills, BandeauToast, SelecteurVisuel, et aides anti-troncature.
    public static class Ui
    {
        // ---- Couleurs d'interface (synchronisees automatiquement avec Palette.AppliquerTheme)
        public static Color Encre { get; private set; }
        public static Color Fond { get; private set; }
        public static Color FondPlein { get; private set; }
        public static Color FondCarte { get; private set; }
        public static Color FondSurvol { get; private set; }
        public static Color FondDiscret { get; private set; }
        public static Color Trait { get; private set; }
        public static Color TraitFort { get; private set; }
        public static Color AccentB { get; private set; }

        // ---- Nouveaux tokens de surface V5
        public static Color TexteSurAccent { get; private set; }
        public static Color LueurHaut { get; private set; }
        public static Color FondRail { get; private set; }
        public static Color FondBadge { get; private set; }

        public const int Rayon = 11, RayonCarte = 9, RayonBouton = 7;

        static Ui()
        {
            SynchroniserTheme(Palette.ThemeActuel);
        }

        public static void SynchroniserTheme(ThemeUi theme)
        {
            Fond = Palette.GlassBg;
            FondCarte = Palette.SurfaceElevee;
            Trait = Palette.GlassBorder;
            LueurHaut = Palette.GlassHighlight;

            switch (theme)
            {
                case ThemeUi.StudioClair:
                    Encre = Hex("#DCE5EF");
                    FondPlein = Hex("#F4F7FB");
                    FondSurvol = Hex("#D6E4F0");
                    FondDiscret = Hex("#E5EEF6");
                    FondRail = Hex("#D5E1EC");
                    FondBadge = Hex("#E8F1F8");
                    TraitFort = new Color(0.06f, 0.14f, 0.24f, 0.28f);
                    AccentB = Hex("#0E7EA8");
                    TexteSurAccent = Hex("#FFFFFF");
                    break;

                case ThemeUi.CarboneNeon:
                    Encre = Hex("#05060A");
                    FondPlein = Hex("#090B12");
                    FondSurvol = Hex("#1D2235");
                    FondDiscret = Hex("#151928");
                    FondRail = Hex("#0D101B");
                    FondBadge = Hex("#191F32");
                    TraitFort = new Color(0.0f, 0.90f, 1.0f, 0.36f);
                    AccentB = Hex("#7C3AED");
                    TexteSurAccent = Hex("#05070C");
                    break;

                case ThemeUi.Blueprint:
                    Encre = Hex("#050E1D");
                    FondPlein = Hex("#081527");
                    FondSurvol = Hex("#193760");
                    FondDiscret = Hex("#122847");
                    FondRail = Hex("#091930");
                    FondBadge = Hex("#163156");
                    TraitFort = new Color(0.35f, 0.80f, 1.0f, 0.36f);
                    AccentB = Hex("#6366F1");
                    TexteSurAccent = Hex("#050E1D");
                    break;

                default: // ThemeUi.AtelierSombre
                    Encre = Hex("#060B11");
                    FondPlein = Hex("#0B141E");
                    FondSurvol = Hex("#1F394B");
                    FondDiscret = Hex("#182A39");
                    FondRail = Hex("#0F1B26");
                    FondBadge = Hex("#1B3040");
                    TraitFort = new Color(0.86f, 0.96f, 1.0f, 0.26f);
                    AccentB = Hex("#38C9E0");
                    TexteSurAccent = Hex("#060B11");
                    break;
            }
        }

        static Color Hex(string h) => Palette.Hex(h);

        // ------------------------------------------------------------ polices
        // Polices de Windows, lues sur la machine du joueur (rien n'est embarque dans le jeu) :
        // Un atlas unique 2048x2048 (isMultiAtlasTexturesEnabled = false) garantit que tous les glyphes
        // tiennent sur la page 0 : sous Direct3D 12 en fenetre, un second atlas dynamique fait disparaitre la page 0.
        public const string CaracteresPrecharges =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
            "ÀÂÄÇÉÈÊËÎÏÔÖÙÛÜŸŒØàâäçéèêëîïôöùûüÿœ" +
            " €£$°²³₂Δ±≤≥≠≈·•…’‘“”«»–—→←↑↓×−+/%.,:;?!()[]{}#'\"&<>_=-|~";

        static bool policesCherchees;
        static FontAsset policeTexte;

        // Acces en lecture seule a la police principale (diagnostic runtime et tests EditMode).
        public static FontAsset PoliceTexte
        {
            get
            {
                ChercherPolices();
                return policeTexte;
            }
        }

        static string TrouverFichierPolice(params string[] nomsFichiers)
        {
            try
            {
                var chemins = Font.GetPathsToOSFonts();
                if (chemins != null)
                {
                    for (int n = 0; n < nomsFichiers.Length; n++)
                    {
                        string cible = nomsFichiers[n];
                        for (int i = 0; i < chemins.Length; i++)
                        {
                            string chemin = chemins[i];
                            if (!string.IsNullOrEmpty(chemin) &&
                                string.Equals(Path.GetFileName(chemin), cible, StringComparison.OrdinalIgnoreCase) &&
                                File.Exists(chemin))
                                return chemin;
                        }
                    }
                }
            }
            catch (Exception) { }

            try
            {
                string dossierWindows = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                if (!string.IsNullOrEmpty(dossierWindows))
                {
                    for (int n = 0; n < nomsFichiers.Length; n++)
                    {
                        string chemin = Path.Combine(dossierWindows, nomsFichiers[n]);
                        if (File.Exists(chemin)) return chemin;
                    }
                }
            }
            catch (Exception) { }

            return null;
        }

        // Fabrique une police a atlas unique 2048x2048 en mode DynamicOS (utilisee pour Segoe UI et Consolas UEFI).
        public static FontAsset CreerPolice(string famille, string style, params string[] fichiersTtf)
        {
            try
            {
                FontEngine.InitializeFontEngine();
                FontAsset police = null;

                // Voie principale : charge directement le TTF systeme dans un atlas unique 2048x2048 (64 px SDFAA),
                // puis bascule en DynamicOS (requis par UI Toolkit 6000.7 quand sourceFontFile == null).
                // Tient >700 glyphes sur la seule page 0 (>80 % de marge libre, zero debordement multi-atlas).
                bool chargeOk = false;
                string chemin = fichiersTtf != null && fichiersTtf.Length > 0 ? TrouverFichierPolice(fichiersTtf) : null;
                if (!string.IsNullOrEmpty(chemin))
                {
                    police = FontAsset.CreateFontAsset(chemin, 0, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048);
                    if (police != null)
                    {
                        police.atlasPopulationMode = AtlasPopulationMode.DynamicOS;
                        police.isMultiAtlasTexturesEnabled = false;
                        chargeOk = police.TryAddCharacters(CaracteresPrecharges, out string manquants, false)
                            && string.IsNullOrEmpty(manquants)
                            && police.atlasTextureCount == 1;
                    }
                }

                // Repli garanti DynamicOS si aucun TTF direct ou si le chargement OS echoue : 52 px tient dans <40 % d'un atlas 1024x1024.
                if (police == null || !chargeOk)
                {
                    police = FontAsset.CreateFontAsset(famille, style, 52);
                    if (police != null)
                    {
                        police.isMultiAtlasTexturesEnabled = false;
                        police.TryAddCharacters(CaracteresPrecharges, out _, false);
                    }
                }
                return police;
            }
            catch (Exception) { return null; }
        }

        static void ChercherPolices()
        {
            if (policesCherchees) return;
            policesCherchees = true;
            // Police SDF native Unity 6.7 ATG embarquee (Inter SIL OFL 1.1, Dynamic + sourceFontFile, atlas unique 2048x2048) :
            // peuplee nativement par ATG sur la seule page 0 sans police systeme ni race condition.
            policeTexte = Resources.Load<FontAsset>("Polices/Inter-SDF");
            if (policeTexte == null)
                policeTexte = CreerPolice("Segoe UI", "Regular", "segoeui.ttf", "arial.ttf", "calibri.ttf", "tahoma.ttf", "DejaVuSans.ttf", "LiberationSans-Regular.ttf");
        }

        // A appeler sur la racine de l'interface : tous les textes en heritent.
        public static void AppliquerPolice(VisualElement racine)
        {
            ChercherPolices();
            if (policeTexte != null && racine != null)
                racine.style.unityFontDefinition = new FontDefinition { fontAsset = policeTexte };
        }

        // ------------------------------------------------------------ visuels (Nano Banana / Resources)

        static readonly Dictionary<string, Texture2D> cacheVisuels = new Dictionary<string, Texture2D>();

        // Charge en securite une texture depuis Assets/Resources/Visuels/<nom>.png (sans extension).
        public static Texture2D ChargerVisuel(string nomSansExtension)
        {
            if (string.IsNullOrEmpty(nomSansExtension)) return null;
            if (cacheVisuels.TryGetValue(nomSansExtension, out var existant) && existant != null) return existant;
            var tex = Resources.Load<Texture2D>("Visuels/" + nomSansExtension);
            if (tex != null) cacheVisuels[nomSansExtension] = tex;
            return tex;
        }

        // Applique proprement une texture d'arriere-plan (fond d'ecran OS, miniature, badge).
        public static void AppliquerImageFond(VisualElement e, Texture2D tex, bool contenir = false)
        {
            if (e == null) return;
            if (tex == null)
            {
                e.style.backgroundImage = StyleKeyword.None;
                return;
            }
            e.style.backgroundImage = new StyleBackground(tex);
            e.style.backgroundSize = new BackgroundSize(contenir ? BackgroundSizeType.Contain : BackgroundSizeType.Cover);
            e.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            e.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
            e.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
        }

        // ------------------------------------------------------------ mouvements

        static readonly List<StylePropertyName> ProprietesDouces = new List<StylePropertyName>
        {
            new StylePropertyName("background-color"), new StylePropertyName("border-color"), new StylePropertyName("scale"),
            new StylePropertyName("translate"), new StylePropertyName("opacity"), new StylePropertyName("-unity-background-image-tint-color")
        };

        static readonly List<StylePropertyName> ProprietesJauge = new List<StylePropertyName>
        {
            new StylePropertyName("width"), new StylePropertyName("background-color")
        };

        public static void Douceur(VisualElement e, float duree = 0.14f)
        {
            e.style.transitionProperty = ProprietesDouces;
            e.style.transitionDuration = new List<TimeValue> { new TimeValue(duree, TimeUnit.Second) };
            e.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOut) };
        }

        // Micro-interaction tactile : leger elan au survol et subtil enfoncement au clic.
        public static void Elan(VisualElement e, float echelle = 1.03f)
        {
            Douceur(e);
            e.RegisterCallback<MouseEnterEvent>(_ => e.style.scale = new Scale(new Vector3(echelle, echelle, 1f)));
            e.RegisterCallback<MouseLeaveEvent>(_ => e.style.scale = new Scale(Vector3.one));
            e.RegisterCallback<MouseDownEvent>(_ => e.style.scale = new Scale(new Vector3(0.985f, 0.985f, 1f)));
            e.RegisterCallback<MouseUpEvent>(_ => e.style.scale = new Scale(new Vector3(echelle, echelle, 1f)));
        }

        // Entree en scene : l'element monte de quelques pixels en devenant opaque.
        public static void Apparaitre(VisualElement e, float retard = 0f, float decalage = 14f)
        {
            e.style.opacity = 0f;
            e.style.translate = new Translate(0, decalage);
            e.style.transitionProperty = ProprietesDouces;
            e.style.transitionDuration = new List<TimeValue> { new TimeValue(0.32f, TimeUnit.Second) };
            e.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutCubic) };
            e.schedule.Execute(() =>
            {
                e.style.opacity = 1f;
                e.style.translate = new Translate(0, 0);
            }).StartingIn((long)(retard * 1000f) + 20);
        }

        // ------------------------------------------------------------ degrades

        static readonly Dictionary<string, Texture2D> degrades = new Dictionary<string, Texture2D>();

        // Petite texture en degrade (de a vers b : de gauche a droite, ou de haut en bas).
        public static Texture2D Degrade(Color a, Color b, bool vertical = false)
        {
            string cle = ColorUtility.ToHtmlStringRGBA(a) + ColorUtility.ToHtmlStringRGBA(b) + vertical;
            if (degrades.TryGetValue(cle, out var t) && t != null) return t;
            const int n = 64;
            t = new Texture2D(vertical ? 1 : n, vertical ? n : 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < n; i++)
            {
                float part = i / (float)(n - 1);
                var c = Color.Lerp(a, b, vertical ? 1f - part : part);
                if (vertical) t.SetPixel(0, i, c); else t.SetPixel(i, 0, c);
            }
            t.Apply(false, true);
            degrades[cle] = t;
            return t;
        }

        // Degrade multi-etapes (ex. spectre thermique ou arc-en-ciel RGB).
        public static Texture2D DegradeMulti(Color[] couleurs, bool vertical = false)
        {
            if (couleurs == null || couleurs.Length == 0) return Degrade(Palette.Accent, AccentB, vertical);
            if (couleurs.Length == 1) return Degrade(couleurs[0], couleurs[0], vertical);
            var cle = "m" + (vertical ? "v" : "h");
            for (int i = 0; i < couleurs.Length; i++) cle += ColorUtility.ToHtmlStringRGBA(couleurs[i]);
            if (degrades.TryGetValue(cle, out var t) && t != null) return t;
            const int n = 96;
            t = new Texture2D(vertical ? 1 : n, vertical ? n : 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            int segs = couleurs.Length - 1;
            for (int i = 0; i < n; i++)
            {
                float part = i / (float)(n - 1);
                float pos = (vertical ? 1f - part : part) * segs;
                int idx = Mathf.Clamp(Mathf.FloorToInt(pos), 0, segs - 1);
                var c = Color.Lerp(couleurs[idx], couleurs[idx + 1], pos - idx);
                if (vertical) t.SetPixel(0, i, c); else t.SetPixel(i, 0, c);
            }
            t.Apply(false, true);
            degrades[cle] = t;
            return t;
        }

        // Voile qui reste plein sur une part de la largeur (plateau), puis s'efface en douceur vers la droite.
        public static void Voile(VisualElement e, Color couleur, float plateau)
        {
            string cle = "voile" + ColorUtility.ToHtmlStringRGBA(couleur) + plateau.ToString("0.00");
            if (!degrades.TryGetValue(cle, out var t) || t == null)
            {
                const int n = 128;
                t = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < n; i++)
                {
                    float part = i / (float)(n - 1);
                    float fondu = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(plateau, 1f, part));
                    t.SetPixel(i, 0, new Color(couleur.r, couleur.g, couleur.b, couleur.a * fondu));
                }
                t.Apply(false, true);
                degrades[cle] = t;
            }
            e.style.backgroundImage = new StyleBackground(t);
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            e.style.backgroundColor = Color.clear;
        }

        public static void FondDegrade(VisualElement e, Color a, Color b, bool vertical = false)
        {
            e.style.backgroundImage = new StyleBackground(Degrade(a, b, vertical));
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            e.style.backgroundColor = Color.clear;
        }

        public static void FondDegradeMulti(VisualElement e, Color[] couleurs, bool vertical = false)
        {
            e.style.backgroundImage = new StyleBackground(DegradeMulti(couleurs, vertical));
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            e.style.backgroundColor = Color.clear;
        }

        // ------------------------------------------------------------ surfaces & aides anti-troncature

        public static void Border(VisualElement e, float epaisseur, Color couleur)
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = epaisseur;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = couleur;
        }

        public static void Remplissage(VisualElement e, float horizontal, float vertical)
        {
            e.style.paddingLeft = e.style.paddingRight = horizontal;
            e.style.paddingTop = e.style.paddingBottom = vertical;
        }

        // Garantit qu'un texte passe proprement a la ligne sans jamais etre coupe ni debite.
        public static Label SansTroncature(Label l)
        {
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.flexShrink = 1;
            l.style.overflow = Overflow.Visible;
            return l;
        }

        // Troncature propre avec points de suspension uniquement pour les champs volontairement mono-ligne.
        public static Label EllipsisPropre(Label l)
        {
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.overflow = Overflow.Hidden;
            l.style.textOverflow = TextOverflow.Ellipsis;
            l.style.flexShrink = 1;
            l.style.minWidth = 0;
            return l;
        }

        // Conteneur souple multi-lignes (s'adapte proprement de 1280x960 @125% jusqu'a 4K).
        public static VisualElement GrilleSouple(float espacement = 8f)
        {
            var g = new VisualElement();
            g.style.flexDirection = FlexDirection.Row;
            g.style.flexWrap = Wrap.Wrap;
            g.style.alignItems = Align.Stretch;
            g.style.marginRight = -espacement;
            g.style.marginBottom = -espacement;
            return g;
        }

        // Panneau verre depoli avec bordure 1px et reflet superieur lumineux.
        public static VisualElement Panneau()
        {
            var p = new VisualElement();
            p.style.backgroundColor = Fond;
            Remplissage(p, 18, 16);
            Arrondir(p, Rayon);
            Border(p, 1, Trait);
            p.style.borderTopColor = LueurHaut;
            return p;
        }

        // Panneau V5 complet : surface vitree, bordure d'accent optionnelle et en-tete integre.
        public static VisualElement PanneauV5(string titre = null, string picto = null, Action fermer = null, string sousTitre = null, Color? accent = null)
        {
            var p = Panneau();
            if (accent.HasValue) p.style.borderTopColor = Palette.Alpha(accent.Value, 0.55f);
            if (!string.IsNullOrEmpty(titre) || picto != null || fermer != null)
            {
                var entete = EnTete(picto, titre ?? "", fermer, sousTitre);
                if (accent.HasValue && entete.childCount > 0 && picto != null)
                {
                    var pastille = entete[0];
                    pastille.style.backgroundColor = Palette.Alpha(accent.Value, 0.16f);
                    Border(pastille, 1, Palette.Alpha(accent.Value, 0.35f));
                    if (pastille.childCount > 0) Pictos.Teinter(pastille[0], accent.Value);
                }
                p.Add(entete);
                p.Add(Separateur(6f));
            }
            return p;
        }

        // Carte elevee en verre depoli avec reflet haut lumineux et survol interactif optionnel.
        public static VisualElement CarteVitree(Color? accentHaut = null, bool interactif = false)
        {
            var c = new VisualElement();
            c.style.backgroundColor = FondCarte;
            Remplissage(c, 14, 12);
            c.style.marginBottom = 8;
            Arrondir(c, RayonCarte);
            Border(c, 1, Trait);
            Color haut = accentHaut.HasValue ? Palette.Alpha(accentHaut.Value, 0.65f) : LueurHaut;
            c.style.borderTopColor = haut;
            if (interactif)
            {
                Douceur(c);
                Color bordSurvol = accentHaut.HasValue ? Palette.Alpha(accentHaut.Value, 0.72f) : TraitFort;
                c.RegisterCallback<MouseEnterEvent>(_ =>
                {
                    c.style.backgroundColor = FondSurvol;
                    Border(c, 1, bordSurvol);
                });
                c.RegisterCallback<MouseLeaveEvent>(_ =>
                {
                    c.style.backgroundColor = FondCarte;
                    Border(c, 1, Trait);
                    c.style.borderTopColor = haut;
                });
            }
            return c;
        }

        // Barre flottante vitree en pilule (cameras rapides, vision thermique, studio RGB sur le viewport 3D).
        public static VisualElement BarreFlottante()
        {
            var b = Ligne();
            b.style.backgroundColor = Palette.Alpha(FondPlein, Palette.EstClair ? 0.94f : 0.90f);
            Remplissage(b, 8, 5);
            Arrondir(b, 22);
            Border(b, 1, Trait);
            b.style.borderTopColor = LueurHaut;
            b.style.alignSelf = Align.Center;
            return b;
        }

        public static VisualElement Carte(Color lisere)
        {
            var carte = new VisualElement();
            carte.style.backgroundColor = FondCarte;
            Remplissage(carte, 12, 10);
            carte.style.marginBottom = 8;
            Arrondir(carte, RayonCarte);
            Border(carte, 1, Trait);
            carte.style.borderTopColor = LueurHaut;
            if (lisere != Color.clear)
            {
                carte.style.borderLeftWidth = 3;
                carte.style.borderLeftColor = lisere;
            }
            return carte;
        }

        public static VisualElement Ligne()
        {
            var l = new VisualElement();
            l.style.flexDirection = FlexDirection.Row;
            l.style.alignItems = Align.Center;
            return l;
        }

        public static VisualElement Colonne()
        {
            var c = new VisualElement();
            c.style.flexShrink = 1;
            return c;
        }

        public static VisualElement Ressort()
        {
            var r = new VisualElement();
            r.pickingMode = PickingMode.Ignore;
            r.style.flexGrow = 1;
            return r;
        }

        // Trait horizontal fin entre deux blocs.
        public static VisualElement Separateur(float marge = 10f)
        {
            var s = new VisualElement();
            s.style.height = 1;
            s.style.backgroundColor = Trait;
            s.style.marginTop = s.style.marginBottom = marge;
            s.style.flexShrink = 0;
            return s;
        }

        // Trait vertical fin dans les barres d'outils ou bandeaux superieurs.
        public static VisualElement SeparateurVertical(float hauteur = 20f, float marge = 8f)
        {
            var s = new VisualElement();
            s.style.width = 1;
            s.style.height = hauteur;
            s.style.backgroundColor = Trait;
            s.style.marginLeft = s.style.marginRight = marge;
            s.style.flexShrink = 0;
            return s;
        }

        // ------------------------------------------------------------ jauges & widgets de telemetrie V5

        // Ajoute un rail a la ligne et renvoie sa partie remplie.
        public static VisualElement Jauge(VisualElement ligne, int hauteur = 10)
        {
            var rail = new VisualElement();
            rail.style.flexGrow = 1;
            rail.style.height = hauteur;
            rail.style.backgroundColor = FondRail;
            Border(rail, 1, Palette.Alpha(Trait, 0.7f));
            Arrondir(rail, hauteur * 0.5f);
            rail.style.overflow = Overflow.Hidden;
            ligne.Add(rail);
            var remplissage = new VisualElement();
            remplissage.style.height = Length.Percent(100);
            Arrondir(remplissage, hauteur * 0.5f);
            rail.Add(remplissage);
            return remplissage;
        }

        // Ligne « nom  [jauge]  valeur ».
        public static VisualElement LigneJauge(string nom, float part, Color couleur, string valeur, Color? couleurValeur = null, int largeurNom = 190, int largeurValeur = 150)
        {
            var ligne = Ligne();
            ligne.style.marginTop = 6;
            var etiquette = EllipsisPropre(Texte(nom, 15, Palette.TexteDoux));
            etiquette.style.width = largeurNom;
            etiquette.style.flexShrink = 0;
            ligne.Add(etiquette);
            var remplissage = Jauge(ligne);
            remplissage.style.width = Length.Percent(Mathf.Clamp01(part) * 100f);
            FondDegrade(remplissage, couleur, Color.Lerp(couleur, Color.white, 0.16f));
            var v = Texte(valeur, 15, couleurValeur ?? Palette.Texte, true);
            v.style.width = largeurValeur;
            v.style.flexShrink = 0;
            v.style.unityTextAlign = TextAnchor.MiddleRight;
            ligne.Add(v);
            return ligne;
        }

        // Barre de jauge autonome avec degrade lisse et transition fluide.
        public static VisualElement BarreJauge(float part01, Color couleurDebut, Color? couleurFin = null, int hauteur = 8, bool animee = true)
        {
            var rail = new VisualElement();
            rail.style.flexGrow = 1;
            rail.style.height = hauteur;
            rail.style.backgroundColor = FondRail;
            Border(rail, 1, Palette.Alpha(Trait, 0.75f));
            Arrondir(rail, hauteur * 0.5f);
            rail.style.overflow = Overflow.Hidden;

            var remplissage = new VisualElement { name = "jauge-remplissage" };
            remplissage.style.height = Length.Percent(100);
            remplissage.style.width = Length.Percent(Mathf.Clamp01(part01) * 100f);
            Arrondir(remplissage, hauteur * 0.5f);
            Color fin = couleurFin ?? Color.Lerp(couleurDebut, Color.white, 0.18f);
            FondDegrade(remplissage, couleurDebut, fin);
            if (animee)
            {
                remplissage.style.transitionProperty = ProprietesJauge;
                remplissage.style.transitionDuration = new List<TimeValue> { new TimeValue(0.24f, TimeUnit.Second) };
                remplissage.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutCubic) };
            }
            rail.Add(remplissage);
            return rail;
        }

        public static void MettreAJourBarreJauge(VisualElement barre, float part01, Color? couleurDebut = null, Color? couleurFin = null)
        {
            var r = barre?.Q("jauge-remplissage");
            if (r == null) return;
            r.style.width = Length.Percent(Mathf.Clamp01(part01) * 100f);
            if (couleurDebut.HasValue)
                FondDegrade(r, couleurDebut.Value, couleurFin ?? Color.Lerp(couleurDebut.Value, Color.white, 0.18f));
        }

        // Jauge complete avec en-tete « etiquette ... valeur » au-dessus d'une barre degradee (zero troncature).
        public static VisualElement JaugeDegradee(string etiquette, float valeur01, string texteValeur, Color? couleurDebut = null, Color? couleurFin = null, int hauteur = 9)
        {
            var bloc = Colonne();
            bloc.style.marginTop = 6;
            bloc.style.marginBottom = 2;

            var entete = Ligne();
            entete.style.marginBottom = 4;
            var nom = SansTroncature(Texte(etiquette, 13, Palette.TexteDoux));
            nom.style.flexGrow = 1;
            entete.Add(nom);

            Color c1 = couleurDebut ?? Palette.Accent;
            Color c2 = couleurFin ?? (couleurDebut.HasValue ? Color.Lerp(c1, Color.white, 0.16f) : AccentB);
            var val = Texte(texteValeur, 13, Palette.Texte, true);
            val.name = "jauge-valeur";
            val.style.flexShrink = 0;
            val.style.marginLeft = 8;
            entete.Add(val);
            bloc.Add(entete);

            bloc.Add(BarreJauge(valeur01, c1, c2, hauteur, true));
            return bloc;
        }

        // Jauge thermique calibree sur la rampe FLIR scientifique (25°C -> 95°C).
        public static VisualElement JaugeThermique(string etiquette, float celsius, float minC = 25f, float maxC = 95f)
        {
            float part = Mathf.Clamp01(Mathf.InverseLerp(minC, maxC, celsius));
            Color c = Palette.CouleurThermique(celsius);
            var jauge = JaugeDegradee(etiquette, part, Mathf.RoundToInt(celsius) + " °C", Palette.ThermiqueFroid, c, 9);
            var val = jauge.Q<Label>("jauge-valeur");
            if (val != null) val.style.color = c;
            return jauge;
        }

        // Barre segmentee empilee (ex. repartition VRAM Poids + KV-Cache + Overhead, ou TCO 5 ans).
        public static VisualElement BarreEmpilee(IList<SegmentJauge> segments, int hauteur = 12, bool afficherLegende = true)
        {
            var bloc = Colonne();
            bloc.style.marginTop = 4;
            bloc.style.marginBottom = 4;

            var rail = Ligne();
            rail.style.height = hauteur;
            rail.style.backgroundColor = FondRail;
            Border(rail, 1, Palette.Alpha(Trait, 0.8f));
            Arrondir(rail, hauteur * 0.5f);
            rail.style.overflow = Overflow.Hidden;

            float total = 0f;
            if (segments != null)
                for (int i = 0; i < segments.Count; i++)
                    if (segments[i].valeur > 0f) total += segments[i].valeur;

            if (segments != null && total > 0.0001f)
            {
                for (int i = 0; i < segments.Count; i++)
                {
                    var seg = segments[i];
                    if (seg.valeur <= 0f) continue;
                    var tranche = new VisualElement();
                    tranche.style.height = Length.Percent(100);
                    tranche.style.width = Length.Percent((seg.valeur / total) * 100f);
                    tranche.style.backgroundColor = seg.couleur;
                    if (i > 0)
                    {
                        tranche.style.borderLeftWidth = 1;
                        tranche.style.borderLeftColor = FondPlein;
                    }
                    rail.Add(tranche);
                }
            }
            bloc.Add(rail);

            if (afficherLegende && segments != null && segments.Count > 0)
            {
                var legende = Ligne();
                legende.style.flexWrap = Wrap.Wrap;
                legende.style.marginTop = 6;
                for (int i = 0; i < segments.Count; i++)
                {
                    var seg = segments[i];
                    if (seg.valeur <= 0f && string.IsNullOrEmpty(seg.texte)) continue;
                    var item = Ligne();
                    item.style.marginRight = 12;
                    item.style.marginBottom = 3;
                    var puce = new VisualElement();
                    puce.style.width = puce.style.height = 8;
                    puce.style.marginRight = 5;
                    puce.style.flexShrink = 0;
                    Arrondir(puce, 4);
                    puce.style.backgroundColor = seg.couleur;
                    item.Add(puce);
                    string txt = string.IsNullOrEmpty(seg.texte) ? seg.libelle : (seg.libelle + " · " + seg.texte);
                    item.Add(Texte(txt, 12, Palette.TexteDoux));
                    legende.Add(item);
                }
                bloc.Add(legende);
            }
            return bloc;
        }

        // Tuile KPI metrique V5 (icone + etiquette + grande valeur + unite + sous-detail + barre d'accent optionnelle).
        public static VisualElement TuileStat(string etiquette, string valeur, string unite = null, string sousDetail = null, string picto = null, Color? accent = null, float? progression01 = null)
        {
            Color cAccent = accent ?? Palette.Accent;
            var tuile = CarteVitree(accent, false);
            Remplissage(tuile, 13, 10);
            tuile.style.flexGrow = 1;
            tuile.style.flexBasis = 0;
            tuile.style.minWidth = 124;

            var haut = Ligne();
            haut.style.marginBottom = 5;
            var lbl = EllipsisPropre(TitreSection(etiquette, Palette.TexteDoux));
            lbl.style.fontSize = 11;
            lbl.style.flexGrow = 1;
            haut.Add(lbl);
            if (!string.IsNullOrEmpty(picto) && Pictos.Existe(picto))
            {
                var icone = Pastille(picto, 22, Palette.Alpha(cAccent, 0.14f), cAccent);
                icone.style.marginLeft = 6;
                haut.Add(icone);
            }
            tuile.Add(haut);

            var ligneVal = Ligne();
            ligneVal.style.alignItems = Align.FlexEnd;
            var v = Texte(valeur ?? "—", 23, accent ?? Palette.Texte, true);
            v.name = "stat-valeur";
            ligneVal.Add(v);
            if (!string.IsNullOrEmpty(unite))
            {
                var u = Texte(unite, 13, Palette.TexteDoux, true);
                u.style.marginLeft = 5;
                u.style.marginBottom = 3;
                ligneVal.Add(u);
            }
            tuile.Add(ligneVal);

            if (!string.IsNullOrEmpty(sousDetail))
            {
                var detail = SansTroncature(Texte(sousDetail, 12, Palette.TexteDoux));
                detail.name = "stat-detail";
                detail.style.marginTop = 3;
                tuile.Add(detail);
            }

            if (progression01.HasValue)
            {
                var j = BarreJauge(progression01.Value, cAccent, Color.Lerp(cAccent, Color.white, 0.2f), 4, true);
                j.name = "stat-barre";
                j.style.marginTop = 7;
                tuile.Add(j);
            }
            return tuile;
        }

        // Met a jour une TuileStat en place sans reconstruire le DOM (ideal pour les boucles temps reel).
        public static void MettreAJourTuileStat(VisualElement tuile, string valeur, string sousDetail = null, Color? accent = null, float? progression01 = null)
        {
            if (tuile == null) return;
            var v = tuile.Q<Label>("stat-valeur");
            if (v != null)
            {
                v.text = valeur ?? "—";
                if (accent.HasValue) v.style.color = accent.Value;
            }
            if (sousDetail != null)
            {
                var d = tuile.Q<Label>("stat-detail");
                if (d != null) d.text = sousDetail;
            }
            if (progression01.HasValue)
            {
                var b = tuile.Q("stat-barre");
                if (b != null) MettreAJourBarreJauge(b, progression01.Value, accent);
            }
        }

        // Graphique courbe complet (Painter2D) avec cadre encastre.
        public static CourbeTelemetry GraphiqueCourbe(float[] valeurs, Color couleur, int hauteur = 110, float? min = null, float? max = null, float? seuil = null, Color? couleurSeuil = null)
        {
            var g = new CourbeTelemetry();
            g.style.height = hauteur;
            g.style.flexGrow = 1;
            g.style.backgroundColor = FondRail;
            Arrondir(g, RayonCarte);
            Border(g, 1, Trait);
            g.DefinirDonnees(valeurs, couleur, min, max);
            if (seuil.HasValue) g.DefinirSeuil(seuil, couleurSeuil);
            return g;
        }

        public static CourbeTelemetry GraphiqueCourbeMulti(IList<CourbeTelemetry.SerieCourbe> series, int hauteur = 130, float? min = null, float? max = null, float? seuil = null, Color? couleurSeuil = null)
        {
            var g = new CourbeTelemetry();
            g.style.height = hauteur;
            g.style.flexGrow = 1;
            g.style.backgroundColor = FondRail;
            Arrondir(g, RayonCarte);
            Border(g, 1, Trait);
            g.DefinirSeries(series, min, max);
            if (seuil.HasValue) g.DefinirSeuil(seuil, couleurSeuil);
            return g;
        }

        // Mini-courbe de tendance inline (sans grille, ideale dans une TuileStat ou le Moniteur OS).
        public static CourbeTelemetry Sparkline(float[] valeurs, Color couleur, int largeur = 110, int hauteur = 32)
        {
            var s = new CourbeTelemetry
            {
                AfficherGrille = false,
                AfficherAire = true,
                AfficherPointFinal = true,
                EpaisseurLigne = 1.8f
            };
            s.style.width = largeur;
            s.style.height = hauteur;
            s.style.flexShrink = 0;
            s.DefinirDonnees(valeurs, couleur);
            return s;
        }

        // Graphique a barres horizontales comparatives (12 jeux FPS + 1% Low, scores creatifs, VRAM, TCO).
        public static VisualElement BarresHorizontales(IList<EntreeBarre> entrees, float? maxForce = null, int largeurNom = 165, int largeurValeur = 96, int hauteurBarre = 9)
        {
            var conteneur = Colonne();
            if (entrees == null || entrees.Count == 0) return conteneur;

            float maxV = maxForce ?? 0f;
            if (!maxForce.HasValue)
            {
                for (int i = 0; i < entrees.Count; i++)
                    if (entrees[i].valeur > maxV) maxV = entrees[i].valeur;
            }
            if (maxV <= 0.001f) maxV = 1f;

            for (int i = 0; i < entrees.Count; i++)
            {
                var item = entrees[i];
                var rangee = Colonne();
                Remplissage(rangee, 6, 4);
                Arrondir(rangee, 6);
                rangee.style.marginBottom = 2;
                Douceur(rangee, 0.10f);
                rangee.RegisterCallback<MouseEnterEvent>(_ => rangee.style.backgroundColor = Palette.Alpha(FondSurvol, 0.45f));
                rangee.RegisterCallback<MouseLeaveEvent>(_ => rangee.style.backgroundColor = Color.clear);

                var ligne = Ligne();
                var nom = EllipsisPropre(Texte(item.libelle ?? "", 13, Palette.Texte, true));
                nom.style.width = largeurNom;
                nom.style.flexShrink = 0;
                nom.style.marginRight = 8;
                ligne.Add(nom);

                var rail = new VisualElement();
                rail.style.flexGrow = 1;
                rail.style.height = hauteurBarre;
                rail.style.backgroundColor = FondRail;
                Border(rail, 1, Palette.Alpha(Trait, 0.65f));
                Arrondir(rail, hauteurBarre * 0.5f);
                rail.style.overflow = Overflow.Hidden;
                rail.style.position = Position.Relative;

                Color c = item.couleur.a > 0.01f ? item.couleur : Palette.Accent;
                float part = Mathf.Clamp01(item.valeur / maxV);
                var barre = new VisualElement();
                barre.style.height = Length.Percent(100);
                barre.style.width = Length.Percent(part * 100f);
                Arrondir(barre, hauteurBarre * 0.5f);
                FondDegrade(barre, Palette.Alpha(c, item.valeurSecondaire > 0f ? 0.55f : 0.95f), c);
                rail.Add(barre);

                // Segment secondaire optionnel (ex. 1% Low FPS surimpose plus lumineux).
                if (item.valeurSecondaire > 0f)
                {
                    float partSec = Mathf.Clamp01(item.valeurSecondaire / maxV);
                    var barreSec = new VisualElement();
                    barreSec.style.position = Position.Absolute;
                    barreSec.style.left = 0;
                    barreSec.style.top = 0;
                    barreSec.style.bottom = 0;
                    barreSec.style.width = Length.Percent(partSec * 100f);
                    barreSec.style.backgroundColor = Color.Lerp(c, Color.white, 0.25f);
                    Arrondir(barreSec, hauteurBarre * 0.5f);
                    rail.Add(barreSec);
                }

                ligne.Add(rail);

                var val = Texte(string.IsNullOrEmpty(item.texteValeur) ? Mathf.RoundToInt(item.valeur).ToString() : item.texteValeur, 13, Palette.Texte, true);
                val.style.width = largeurValeur;
                val.style.flexShrink = 0;
                val.style.marginLeft = 8;
                val.style.unityTextAlign = TextAnchor.MiddleRight;
                ligne.Add(val);

                rangee.Add(ligne);

                if (!string.IsNullOrEmpty(item.sousDetail))
                {
                    var sous = SansTroncature(Texte(item.sousDetail, 11, Palette.TexteDiscret));
                    sous.style.marginTop = 2;
                    rangee.Add(sous);
                }

                conteneur.Add(rangee);
            }
            return conteneur;
        }

        // Bandeau de notification toast eleve (icone, liseret lateral, animation entree + auto-fermeture optionnelle).
        public static VisualElement BandeauToast(string titre, string detail = null, string picto = "valide", Color? accent = null, float dureeSecondes = 0f)
        {
            Color c = accent ?? Palette.Accent;
            var toast = Ligne();
            toast.style.backgroundColor = Palette.Alpha(FondPlein, 0.97f);
            Remplissage(toast, 14, 10);
            Arrondir(toast, Rayon);
            Border(toast, 1, Palette.Alpha(c, 0.42f));
            toast.style.borderLeftWidth = 4;
            toast.style.borderLeftColor = c;
            toast.style.borderTopColor = LueurHaut;
            toast.style.maxWidth = 480;

            if (!string.IsNullOrEmpty(picto) && Pictos.Existe(picto))
            {
                var p = Pastille(picto, 30, Palette.Alpha(c, 0.16f), c);
                p.style.marginRight = 10;
                toast.Add(p);
            }

            var col = Colonne();
            col.style.flexGrow = 1;
            col.Add(SansTroncature(Texte(titre ?? "", 14, Palette.Texte, true)));
            if (!string.IsNullOrEmpty(detail))
            {
                var d = SansTroncature(Texte(detail, 12, Palette.TexteDoux));
                d.style.marginTop = 2;
                col.Add(d);
            }
            toast.Add(col);

            Apparaitre(toast, 0f, -10f);
            if (dureeSecondes > 0f)
            {
                toast.schedule.Execute(() =>
                {
                    toast.style.opacity = 0f;
                    toast.style.translate = new Translate(0, -10);
                    toast.schedule.Execute(() => toast.RemoveFromHierarchy()).StartingIn(340);
                }).StartingIn((long)(dureeSecondes * 1000f));
            }
            return toast;
        }

        // Selecteur en grille visuelle (themes UI, fonds d'ecran OS Nano Banana, presets RGB, galerie PC).
        public static VisualElement SelecteurVisuel(IList<OptionVisuelle> options, int actif, Action<int> choisir, int largeurMinCarte = 152)
        {
            var grille = GrilleSouple(8f);
            if (options == null) return grille;

            for (int i = 0; i < options.Count; i++)
            {
                int idx = i;
                var opt = options[i];
                bool estActif = i == actif;
                Color accent = opt.couleurAccent.a > 0.01f ? opt.couleurAccent : Palette.Accent;

                var carte = new Button(() => choisir?.Invoke(idx));
                Nettoyer(carte);
                carte.AddToClassList(SonOnglet);
                carte.style.flexDirection = FlexDirection.Column;
                carte.style.alignItems = Align.Stretch;
                carte.style.justifyContent = Justify.FlexStart;
                carte.style.flexGrow = 1;
                carte.style.flexBasis = largeurMinCarte;
                carte.style.minWidth = largeurMinCarte;
                carte.style.marginRight = 8;
                carte.style.marginBottom = 8;
                Remplissage(carte, 9, 9);
                Arrondir(carte, RayonCarte);
                carte.style.backgroundColor = estActif ? Palette.Alpha(accent, Palette.EstClair ? 0.14f : 0.16f) : FondCarte;
                Border(carte, estActif ? 2 : 1, estActif ? accent : Trait);
                Douceur(carte);

                Color fondRepos = estActif ? Palette.Alpha(accent, Palette.EstClair ? 0.14f : 0.16f) : FondCarte;
                Color bordRepos = estActif ? accent : Trait;
                carte.RegisterCallback<MouseEnterEvent>(_ =>
                {
                    carte.style.backgroundColor = estActif ? fondRepos : FondSurvol;
                    Border(carte, estActif ? 2 : 1, estActif ? accent : Palette.Alpha(accent, 0.65f));
                });
                carte.RegisterCallback<MouseLeaveEvent>(_ =>
                {
                    carte.style.backgroundColor = fondRepos;
                    Border(carte, estActif ? 2 : 1, bordRepos);
                });

                // Vignette d'apercu (image Nano Banana ou apercu chromatique).
                var preview = new VisualElement();
                preview.pickingMode = PickingMode.Ignore;
                preview.style.height = 66;
                preview.style.marginBottom = 8;
                preview.style.overflow = Overflow.Hidden;
                preview.style.alignItems = Align.Center;
                preview.style.justifyContent = Justify.Center;
                Arrondir(preview, 6);
                Border(preview, 1, Palette.Alpha(TraitFort, 0.6f));
                if (opt.apercu != null)
                {
                    AppliquerImageFond(preview, opt.apercu, false);
                }
                else
                {
                    Color fondPreview = opt.couleurFond.a > 0.01f ? opt.couleurFond : FondRail;
                    FondDegrade(preview, fondPreview, Color.Lerp(fondPreview, accent, 0.24f), true);
                    if (!string.IsNullOrEmpty(opt.picto) && Pictos.Existe(opt.picto))
                        preview.Add(Pictos.Creer(opt.picto, 26, accent));
                    else
                    {
                        var bande = new VisualElement();
                        bande.pickingMode = PickingMode.Ignore;
                        bande.style.width = Length.Percent(62);
                        bande.style.height = 6;
                        Arrondir(bande, 3);
                        bande.style.backgroundColor = accent;
                        preview.Add(bande);
                    }
                }
                if (estActif)
                {
                    var coche = Pastille("valide", 20, accent, TexteSurAccent);
                    coche.style.position = Position.Absolute;
                    coche.style.right = 6;
                    coche.style.top = 6;
                    preview.Add(coche);
                }
                else if (!string.IsNullOrEmpty(opt.badge))
                {
                    var tag = Badge(opt.badge, accent);
                    tag.style.position = Position.Absolute;
                    tag.style.right = 5;
                    tag.style.top = 5;
                    preview.Add(tag);
                }
                carte.Add(preview);

                var titre = SansTroncature(Texte(opt.titre ?? "", 13, Palette.Texte, true));
                titre.pickingMode = PickingMode.Ignore;
                carte.Add(titre);
                if (!string.IsNullOrEmpty(opt.sousTitre))
                {
                    var sous = SansTroncature(Texte(opt.sousTitre, 11, Palette.TexteDoux));
                    sous.pickingMode = PickingMode.Ignore;
                    sous.style.marginTop = 2;
                    carte.Add(sous);
                }
                grille.Add(carte);
            }
            return grille;
        }

        public static VisualElement LignePoint(string contenu, Color couleurPoint, Color couleurTexte)
        {
            var ligne = new VisualElement();
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.FlexStart;
            ligne.style.marginTop = 4;
            var point = new VisualElement();
            point.style.width = point.style.height = 8;
            point.style.marginTop = 6;
            point.style.marginRight = 9;
            point.style.flexShrink = 0;
            Arrondir(point, 4);
            point.style.backgroundColor = couleurPoint;
            ligne.Add(point);
            var texte = Texte(contenu, 15, couleurTexte);
            texte.style.whiteSpace = WhiteSpace.Normal;
            // Largeur fixee avant la mesure : un texte sur plusieurs lignes agrandit bien sa ligne.
            texte.style.flexGrow = 1;
            texte.style.flexBasis = 0;
            ligne.Add(texte);
            return ligne;
        }

        public static Label Avertissement(string contenu, Color couleur)
        {
            var l = Texte(contenu, 14, couleur, true);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginBottom = 8;
            l.style.backgroundColor = Palette.Alpha(couleur, Palette.EstClair ? 0.10f : 0.13f);
            Border(l, 1, Palette.Alpha(couleur, 0.30f));
            l.style.borderLeftWidth = 3;
            l.style.borderLeftColor = couleur;
            Remplissage(l, 11, 7);
            Arrondir(l, RayonCarte);
            return l;
        }

        // ------------------------------------------------------------ textes, pilules & badges

        public static Label Texte(string contenu, int taille, Color couleur, bool gras = false)
        {
            var l = new Label(contenu);
            l.style.fontSize = taille;
            l.style.color = couleur;
            l.style.unityTextAlign = TextAnchor.UpperLeft;
            l.style.unityFontStyleAndWeight = gras ? FontStyle.Bold : FontStyle.Normal;
            ChercherPolices();
            if (gras && taille >= 20)
            {
                l.style.letterSpacing = 0.25f;
                l.style.unityTextOutlineColor = couleur;
                l.style.unityTextOutlineWidth = taille >= 50 ? 1.0f : 0.28f;
            }
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            return l;
        }

        public static Label Paragraphe(string contenu, int taille, Color couleur, bool gras = false)
        {
            var l = Texte(contenu, taille, couleur, gras);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.flexShrink = 1;
            return l;
        }

        // Petit titre de rubrique, en capitales espacees.
        public static Label TitreSection(string contenu, Color? couleur = null)
        {
            var l = Texte((contenu ?? "").ToUpperInvariant(), 12, couleur ?? Palette.TexteDoux, true);
            l.style.letterSpacing = 1.5f;
            return l;
        }

        // Etiquette en forme de pilule : une caracteristique, un etat.
        public static Label Puce(string contenu, Color couleur, bool pleine = false)
        {
            var l = Texte(contenu, 12, pleine ? TexteSurAccent : couleur, true);
            l.style.backgroundColor = pleine ? couleur : Palette.Alpha(couleur, Palette.EstClair ? 0.11f : 0.15f);
            Border(l, 1, pleine ? couleur : Palette.Alpha(couleur, 0.30f));
            Remplissage(l, 8, 2);
            l.style.marginRight = 5;
            l.style.marginBottom = 4;
            Arrondir(l, 20);
            l.style.flexShrink = 0;
            return l;
        }

        // Pilule semantique V5 avec pictogramme optionnel et bordure fine.
        public static VisualElement Pilule(string contenu, Color couleur, string picto = null, bool pleine = false)
        {
            var p = Ligne();
            p.pickingMode = PickingMode.Ignore;
            p.style.backgroundColor = pleine ? couleur : Palette.Alpha(couleur, Palette.EstClair ? 0.11f : 0.15f);
            Border(p, 1, pleine ? couleur : Palette.Alpha(couleur, 0.34f));
            Remplissage(p, 9, 3);
            p.style.marginRight = 5;
            p.style.marginBottom = 4;
            Arrondir(p, 20);
            p.style.flexShrink = 0;
            Color encre = pleine ? TexteSurAccent : couleur;
            if (!string.IsNullOrEmpty(picto) && Pictos.Existe(picto))
            {
                var ic = Pictos.Creer(picto, 13, encre);
                ic.style.marginRight = 5;
                p.Add(ic);
            }
            var lbl = Texte(contenu ?? "", 12, encre, true);
            lbl.pickingMode = PickingMode.Ignore;
            lbl.style.whiteSpace = WhiteSpace.NoWrap;
            p.Add(lbl);
            return p;
        }

        // Micro-badge technique compact (PCIe 5.0, ATX 3.1, 32 Go, Platine, etc.).
        public static VisualElement Badge(string contenu, Color couleur, string picto = null)
        {
            var b = Pilule((contenu ?? "").ToUpperInvariant(), couleur, picto, false);
            Remplissage(b, 7, 2);
            Arrondir(b, 6);
            var lbl = b.Q<Label>();
            if (lbl != null)
            {
                lbl.style.fontSize = 10;
                lbl.style.letterSpacing = 0.8f;
            }
            return b;
        }

        // ------------------------------------------------------------ boutons

        class EtatBouton { public bool plein; public Color repos; public Color bordRepos; public Color? accentCustom; public VisualElement picto; }

        public static Button Bouton(string libelle, Action action, bool plein = false)
        {
            var b = new Button(action) { text = libelle };
            Nettoyer(b);
            b.style.fontSize = 15;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            Remplissage(b, 18, 9);
            Arrondir(b, RayonBouton);
            Douceur(b);
            Activer(b, plein);
            SuivreFocus(b);
            return b;
        }

        public static Button PetitBouton(string libelle, Action action, bool plein = false)
        {
            var b = Bouton(libelle, action, plein);
            b.style.fontSize = 13;
            Remplissage(b, 11, 5);
            Arrondir(b, 8);
            return b;
        }

        // Bouton « pictogramme + mot ».
        public static Button BoutonPicto(string picto, string libelle, Action action, bool plein = false, int taille = 18)
        {
            var b = new Button(action);
            Nettoyer(b);
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            Remplissage(b, string.IsNullOrEmpty(libelle) ? 9 : 14, 8);
            Arrondir(b, RayonBouton);
            Douceur(b);
            var dessin = Pictos.Creer(picto, taille, Palette.Texte);
            b.Add(dessin);
            if (!string.IsNullOrEmpty(libelle))
            {
                var texte = Texte(libelle, 14, Palette.Texte, true);
                texte.name = "libelle";
                texte.pickingMode = PickingMode.Ignore;
                texte.style.marginLeft = 7;
                b.Add(texte);
            }
            b.userData = new EtatBouton { picto = dessin };
            Activer(b, plein);
            SuivreFocus(b);
            return b;
        }

        // Bouton "plein" (actif) ou "discret".
        public static void Activer(Button b, bool actif)
        {
            var etat = b.userData as EtatBouton ?? new EtatBouton();
            bool premiereFois = !(b.userData is EtatBouton) || !b.ClassListContains("ui-bouton");
            etat.plein = actif;
            etat.repos = actif ? (etat.accentCustom ?? Palette.Accent) : FondDiscret;
            etat.bordRepos = actif ? Color.clear : Trait;
            b.userData = etat;
            Color encre = actif ? TexteSurAccent : Palette.Texte;
            b.style.color = encre;
            var libelle = b.Q<Label>("libelle");
            if (libelle != null) libelle.style.color = encre;
            Pictos.Teinter(etat.picto, encre);
            Peindre(b, etat, false);
            if (premiereFois)
            {
                b.AddToClassList("ui-bouton");
                b.RegisterCallback<MouseEnterEvent>(_ => Peindre(b, b.userData as EtatBouton, true));
                b.RegisterCallback<MouseLeaveEvent>(_ => Peindre(b, b.userData as EtatBouton, false));
                b.RegisterCallback<MouseDownEvent>(_ => b.style.scale = new Scale(new Vector3(0.98f, 0.98f, 1f)));
                b.RegisterCallback<MouseUpEvent>(_ => b.style.scale = new Scale(Vector3.one));
            }
        }

        static void Peindre(Button b, EtatBouton etat, bool survol)
        {
            if (etat == null) return;
            if (etat.plein)
            {
                Color a = etat.accentCustom ?? Palette.Accent;
                Color c2 = etat.accentCustom.HasValue ? Color.Lerp(a, Palette.EstClair ? Color.black : Color.white, 0.14f) : AccentB;
                FondDegrade(b, a, c2);
                b.style.unityBackgroundImageTintColor = survol ? Color.white : new Color(0.93f, 0.93f, 0.93f, 1f);
                Contour(b, survol ? Palette.Alpha(Color.white, 0.35f) : etat.bordRepos);
            }
            else
            {
                b.style.backgroundImage = StyleKeyword.None;
                b.style.backgroundColor = survol ? FondSurvol : etat.repos;
                Contour(b, survol ? TraitFort : etat.bordRepos);
            }
        }

        // Contour visible quand l'element a le focus du clavier (preserve la bordure fine au repos).
        public static void SuivreFocus(VisualElement e)
        {
            e.focusable = true;
            var etat = e.userData as EtatBouton;
            float epaisseur = etat != null ? 1.5f : 2f;
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = epaisseur;
            Contour(e, etat != null ? etat.bordRepos : Color.clear);
            e.RegisterCallback<FocusInEvent>(_ => Contour(e, Palette.Accent));
            e.RegisterCallback<FocusOutEvent>(_ =>
            {
                var cur = e.userData as EtatBouton;
                Contour(e, cur != null ? cur.bordRepos : Color.clear);
            });
        }

        static void Contour(VisualElement e, Color c)
        {
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c;
        }

        public static void Nettoyer(Button b)
        {
            b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = b.style.borderBottomWidth = 0;
            b.style.marginLeft = b.style.marginRight = b.style.marginTop = b.style.marginBottom = 0;
            b.style.backgroundColor = Color.clear;
        }

        public static void Arrondir(VisualElement e, float rayon)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = rayon;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = rayon;
        }

        public static void Marges(VisualElement e, float haut, float droite, float bas, float gauche)
        {
            e.style.marginTop = haut;
            e.style.marginRight = droite;
            e.style.marginBottom = bas;
            e.style.marginLeft = gauche;
        }

        // Pastille arrondie qui porte un pictogramme (famille de piece, embleme de profil).
        public static VisualElement Pastille(string picto, int taille, Color fond, Color couleurPicto)
        {
            var p = new VisualElement();
            p.pickingMode = PickingMode.Ignore;
            p.style.width = p.style.height = taille;
            p.style.flexShrink = 0;
            p.style.alignItems = Align.Center;
            p.style.justifyContent = Justify.Center;
            p.style.backgroundColor = fond;
            Border(p, 1, Palette.Alpha(couleurPicto, 0.24f));
            Arrondir(p, taille * 0.32f);
            p.Add(Pictos.Creer(picto, Mathf.RoundToInt(taille * 0.58f), couleurPicto));
            return p;
        }

        // Ligne cliquable « (pastille numero) titre / detail », utilisee pour les scenarios.
        public static Button LigneNumerotee(string numero, string titre, string detail, bool choisi, Color couleurPastille, Color couleurDetail, Action clic)
        {
            var ligne = new Button(clic);
            Nettoyer(ligne);
            ligne.style.flexDirection = FlexDirection.Row;
            ligne.style.alignItems = Align.Center;
            ligne.style.justifyContent = Justify.FlexStart;
            ligne.style.paddingRight = 10;
            ligne.style.paddingTop = ligne.style.paddingBottom = 7;
            ligne.style.marginBottom = 3;
            Arrondir(ligne, 10);
            Douceur(ligne);
            Color repos = choisi ? FondCarte : Color.clear;
            ligne.style.backgroundColor = repos;
            ligne.style.borderLeftWidth = choisi ? 3 : 0;
            ligne.style.paddingLeft = choisi ? 7 : 10;
            ligne.style.borderLeftColor = Palette.Accent;
            ligne.RegisterCallback<MouseEnterEvent>(_ => ligne.style.backgroundColor = FondSurvol);
            ligne.RegisterCallback<MouseLeaveEvent>(_ => ligne.style.backgroundColor = repos);
            ligne.RegisterCallback<FocusInEvent>(_ => ligne.style.backgroundColor = FondSurvol);
            ligne.RegisterCallback<FocusOutEvent>(_ => ligne.style.backgroundColor = repos);

            var pastille = new VisualElement();
            pastille.pickingMode = PickingMode.Ignore;
            pastille.style.width = pastille.style.height = 26;
            pastille.style.flexShrink = 0;
            Arrondir(pastille, 13);
            pastille.style.backgroundColor = couleurPastille;
            pastille.style.alignItems = Align.Center;
            pastille.style.justifyContent = Justify.Center;
            pastille.style.marginRight = 10;
            bool sombre = couleurPastille == Palette.Etabli;
            var chiffre = Texte(numero, 14, sombre ? Palette.TexteDoux : TexteSurAccent, true);
            chiffre.style.unityTextAlign = TextAnchor.MiddleCenter;
            chiffre.pickingMode = PickingMode.Ignore;
            pastille.Add(chiffre);
            ligne.Add(pastille);

            var textes = new VisualElement();
            textes.pickingMode = PickingMode.Ignore;
            textes.style.flexShrink = 1;
            textes.style.alignItems = Align.FlexStart;
            var nom = Texte(titre, 16, Palette.Texte, true);
            nom.pickingMode = PickingMode.Ignore;
            textes.Add(nom);
            if (!string.IsNullOrEmpty(detail))
            {
                var sous = Paragraphe(detail, 13, couleurDetail);
                sous.pickingMode = PickingMode.Ignore;
                textes.Add(sous);
            }
            ligne.Add(textes);
            return ligne;
        }

        // Etoile a cinq branches, pleine (obtenue) ou creuse (a gagner). Dessinee, pour ne dependre d'aucune police.
        public static VisualElement Etoile(bool pleine, int taille)
        {
            var e = new VisualElement();
            e.style.width = e.style.height = taille;
            e.style.flexShrink = 0;
            e.generateVisualContent += ctx =>
            {
                var trait = ctx.painter2D;
                float centre = taille * 0.5f, grand = taille * 0.48f, petit = grand * 0.42f;
                trait.BeginPath();
                for (int i = 0; i < 10; i++)
                {
                    float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                    float rayon = i % 2 == 0 ? grand : petit;
                    var point = new Vector2(centre + Mathf.Cos(angle) * rayon, centre + Mathf.Sin(angle) * rayon);
                    if (i == 0) trait.MoveTo(point); else trait.LineTo(point);
                }
                trait.ClosePath();
                trait.fillColor = pleine ? Palette.OrAccent : FondDiscret;
                trait.Fill();
                trait.strokeColor = pleine ? Palette.OrAccent : Palette.Alpha(Palette.TexteDoux, 0.55f);
                trait.lineWidth = Mathf.Max(1f, taille / 16f);
                trait.Stroke();
            };
            return e;
        }

        // Zone qui defile verticalement, sans barre horizontale.
        public static ScrollView Defilement()
        {
            var d = new ScrollView(ScrollViewMode.Vertical);
            d.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            d.style.flexShrink = 1;
            var barre = d.verticalScroller;
            barre.style.width = 7;
            barre.style.marginLeft = 6;
            barre.style.borderLeftWidth = barre.style.borderRightWidth = barre.style.borderTopWidth = barre.style.borderBottomWidth = 0;
            barre.style.backgroundColor = Color.clear;
            barre.lowButton.style.display = DisplayStyle.None;
            barre.highButton.style.display = DisplayStyle.None;
            barre.slider.style.marginTop = barre.slider.style.marginBottom = 0;
            var rail = barre.slider.Q(className: "unity-base-slider__tracker");
            if (rail != null)
            {
                rail.style.backgroundColor = Palette.Alpha(Palette.Texte, 0.05f);
                rail.style.borderLeftWidth = rail.style.borderRightWidth = rail.style.borderTopWidth = rail.style.borderBottomWidth = 0;
                Arrondir(rail, 4);
            }
            var poignee = barre.slider.Q(className: "unity-base-slider__dragger");
            if (poignee != null)
            {
                poignee.style.backgroundColor = Palette.Alpha(Palette.Texte, 0.24f);
                poignee.style.borderLeftWidth = poignee.style.borderRightWidth = poignee.style.borderTopWidth = poignee.style.borderBottomWidth = 0;
                poignee.style.width = 7;
                poignee.style.left = 0;
                Arrondir(poignee, 4);
            }
            return d;
        }

        // Classes qui disent quel son fait un bouton (voir InterfaceMenus) et comment le pointeur le montre (voir Pointeur).
        public const string SonMuet = "son-muet", SonOnglet = "son-onglet", SonFermer = "son-fermer", SonAjout = "son-ajout";
        public const string Saisissable = "saisissable";

        // Poignee de saisie : six points et un mot. Elle dit « attrape-moi » ; c'est l'element qui la porte qui reagit.
        public static VisualElement Poignee(string libelle)
        {
            var p = Ligne();
            p.AddToClassList(Saisissable);
            p.style.alignItems = Align.Center;
            p.style.flexShrink = 0;
            Remplissage(p, 9, 5);
            Arrondir(p, 9);
            Border(p, 1, Trait);
            p.style.backgroundColor = FondDiscret;
            Douceur(p);
            var picto = Pictos.Creer("poignee", 15, Palette.TexteDoux);
            picto.pickingMode = PickingMode.Ignore;
            p.Add(picto);
            Label texte = null;
            if (!string.IsNullOrEmpty(libelle))
            {
                picto.style.marginRight = 5;
                texte = Texte(libelle, 13, Palette.TexteDoux, true);
                texte.pickingMode = PickingMode.Ignore;
                p.Add(texte);
            }
            p.RegisterCallback<MouseEnterEvent>(_ => { Border(p, 1, Palette.Accent); Pictos.Teinter(picto, Palette.Accent); if (texte != null) texte.style.color = Palette.Texte; });
            p.RegisterCallback<MouseLeaveEvent>(_ => { Border(p, 1, Trait); Pictos.Teinter(picto, Palette.TexteDoux); if (texte != null) texte.style.color = Palette.TexteDoux; });
            return p;
        }

        // Rangee d'onglets reunis dans un meme rail : l'onglet actif est plein.
        public static VisualElement Onglets(string[] noms, int actif, Action<int> choisir)
            => OngletsPills(noms, actif, choisir, null, null);

        // Bandeau d'onglets segmentes V5 avec pictogrammes optionnels et couleur d'accent personnalisable (ex. AccentIA).
        public static VisualElement OngletsPills(string[] noms, int actif, Action<int> choisir, string[] pictos = null, Color? couleurActive = null)
        {
            var ligne = Ligne();
            ligne.style.flexWrap = Wrap.Wrap;
            ligne.style.alignSelf = Align.FlexStart;
            ligne.style.backgroundColor = FondRail;
            Border(ligne, 1, Trait);
            Remplissage(ligne, 3, 3);
            Arrondir(ligne, 12);
            if (noms == null) return ligne;

            for (int i = 0; i < noms.Length; i++)
            {
                int index = i;
                bool estActif = i == actif;
                string p = (pictos != null && i < pictos.Length) ? pictos[i] : null;
                Button b;
                if (!string.IsNullOrEmpty(p) && Pictos.Existe(p))
                {
                    b = BoutonPicto(p, noms[i], () => choisir?.Invoke(index), estActif, 14);
                    var lbl = b.Q<Label>("libelle");
                    if (lbl != null) lbl.style.fontSize = 13;
                    Remplissage(b, 12, 5);
                    Arrondir(b, 9);
                }
                else
                {
                    b = PetitBouton(noms[i], () => choisir?.Invoke(index), estActif);
                    Remplissage(b, 12, 5);
                    Arrondir(b, 9);
                }
                b.AddToClassList(SonOnglet);
                var etat = b.userData as EtatBouton;
                if (etat != null)
                {
                    if (estActif && couleurActive.HasValue)
                    {
                        etat.accentCustom = couleurActive.Value;
                        Activer(b, true);
                    }
                    else if (!estActif)
                    {
                        etat.repos = Color.clear;
                        etat.bordRepos = Color.clear;
                        b.style.backgroundColor = Color.clear;
                        Contour(b, Color.clear);
                        b.style.color = Palette.TexteDoux;
                        var lbl = b.Q<Label>("libelle");
                        if (lbl != null) lbl.style.color = Palette.TexteDoux;
                        Pictos.Teinter(etat.picto, Palette.TexteDoux);
                    }
                }
                ligne.Add(b);
            }
            return ligne;
        }

        // Bouton rond de fermeture, en haut a droite d'un panneau.
        public static Button Fermer(Action action)
        {
            var b = BoutonPicto("fermer", null, action, false, 16);
            b.AddToClassList(SonFermer);
            Remplissage(b, 7, 7);
            Arrondir(b, 20);
            return b;
        }

        // En-tete d'un panneau : pictogramme, titre, et bouton de fermeture a droite si une action est donnee.
        public static VisualElement EnTete(string picto, string titre, Action fermer = null, string sousTitre = null)
        {
            var ligne = Ligne();
            ligne.style.marginBottom = 10;
            if (picto != null)
            {
                var pastille = Pastille(picto, 38, Palette.Alpha(Palette.Accent, 0.14f), Palette.Accent);
                pastille.style.marginRight = 12;
                ligne.Add(pastille);
            }
            var textes = Colonne();
            textes.style.flexGrow = 1;
            textes.Add(SansTroncature(Texte(titre, 22, Palette.Texte, true)));
            if (!string.IsNullOrEmpty(sousTitre)) textes.Add(Paragraphe(sousTitre, 14, Palette.TexteDoux));
            ligne.Add(textes);
            if (fermer != null) ligne.Add(Fermer(fermer));
            return ligne;
        }
    }
}
