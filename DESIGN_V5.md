# PC Architecte 5.0 « Édition Ultime » — Design System & Art Direction (`DESIGN_V5.md`)

> Single source of truth for visual direction, themes, reusable UI Toolkit widgets, vector pictograms, and bespoke studio visual assets across Unity 6000.7.0f1 (URP 17.7 + UI Toolkit).

---

## 1. Art Bible (3-Line Direction)

1. **Style Statement:** Precision dark-studio hardware engineering interface — layered frosted glass panels, machined 1px hairline borders with overhead top-edge specular highlights, calibrated tabular telemetry readouts, and tactile hardware switches inspired by Linear, NZXT CAM, Apple Studio, and Teenage Engineering.
2. **Signature Palette (`ThemeUi.AtelierSombre`, default):**
   - Deep Ink Canvas `#060B11` · Frosted Studio Glass `#0B141E` @ 95% (`Palette.GlassBg`) · Elevated Card `#13222F` (`Palette.SurfaceElevee`) · Interactive Hover `#1F394B` · Recessed Control Rail `#0F1B26`
   - Primary Accent (Electric Mint): `#63F5D0` → `#38C9E0` (`Palette.Accent` / `Ui.AccentB`)
   - Neural AI Accent (Electric Violet): `#9E7BFF` → `#6E56CF` (`Palette.AccentIA` / `Palette.AccentIAB`)
   - Gold Accent (Budget / Rank / Stars): `#F2BE54` (`Palette.OrAccent`)
   - Scientific FLIR Thermal Ramp: `#38BDF8` (`ThermiqueFroid`) → `#5EEAD4` (`ThermiqueTiede`) → `#FFB347` (`ThermiqueChaud`) → `#FF5A5F` (`ThermiqueCritique`)
   - Typography: `#F4F8FB` primary (`Palette.Texte`, >15:1) · `#9FB6C8` secondary (`Palette.TexteDoux`, >7.5:1) · `#6D869B` muted (`Palette.TexteDiscret`)
3. **Mood:** Warm workbench desk lamp key light against deep architectural slate shadows; UI panels float like calibrated optical glass over the 3D PC centerpiece with clear spatial separation and zero visual clutter.

---

## 2. Four Live V5 UI Themes (`ThemeUi`)

| Enum | Nom affiché | Base Glass | Card | Accent | Accent IA | Text on Accent |
|---|---|---|---|---|---|---|
| `ThemeUi.AtelierSombre` | Atelier Sombre | `#0B141E` (95%) | `#13222F` | `#63F5D0` → `#38C9E0` | `#9E7BFF` | `#060B11` |
| `ThemeUi.StudioClair` | Studio Clair | `#F4F7FB` (96%) | `#FFFFFF` | `#0A967E` → `#0E7EA8` | `#6D4AFF` | `#FFFFFF` |
| `ThemeUi.CarboneNeon` | Carbone Néon | `#090B12` (95%) | `#121521` | `#00E5FF` → `#7C3AED` | `#C084FC` | `#05070C` |
| `ThemeUi.Blueprint` | Blueprint Ingénieur | `#081527` (95%) | `#0E223D` | `#38BDF8` → `#6366F1` | `#A78BFA` | `#050E1D` |

> **3D Material Safety Note (`@visuals-3d` & `@hardware-data`):** All physical 3D workshop colors (`Etabli`, `Murs`, `Panneau`, `Tapis`, `CarteMere`, `Aluminium`, `Graphite`, `Or`, `Ombre`, `Bois`, `BoisSombre`, `Carton`, `Papier`, `LumiereCle`, `CielAmbiant`, `HorizonAmbiant`, `SolAmbiant`) plus **`Palette.BlancMateriau` (`#F3F7FA`)** remain immutable when switching UI themes. Use `Palette.BlancMateriau` (not `Palette.Texte`) for white 3D PC cases or bright 3D workshop props so `ThemeUi.StudioClair` never darkens 3D white paint.

---

## 3. Bespoke Visual Assets (`Assets/Resources/Visuels/`)

Load via `Ui.ChargerVisuel("nom")` or `Resources.Load<Texture2D>("Visuels/nom")` (all PNGs are zero-text, NPOT-safe, clamp-wrapped, high-craft studio visuals):

| Resource Path | Resolution | Mipmaps | Intended Usage |
|---|---|---|---|
| `Visuels/wallpaper_obsidian` | 1024×576 (16:9) | Off (UI) | Virtual PC OS 2.0 default dark hardware wallpaper |
| `Visuels/wallpaper_neural` | 1024×576 (16:9) | Off (UI) | Virtual PC OS 2.0 AI/Neural teal-violet light-wave wallpaper |
| `Visuels/wallpaper_blueprint` | 1024×576 (16:9) | Off (UI) | Virtual PC OS 2.0 Engineer Prussian-navy schematic wallpaper |
| `Visuels/wallpaper_zen` | 1024×576 (16:9) | Off (UI) | Virtual PC OS 2.0 warm walnut wood & golden light wallpaper |
| `Visuels/poster_atelier` | 1024×1024 (1:1) | On (3D, Aniso 6) | 3D workshop wall art frame (`Decor.cs`) — exploded fan/heatsink/die technical print |
| `Visuels/badge_architecte` | 512×512 (1:1) | Off (UI) | Welcome screen hero crest, Career Architect Rank & Academy Exam diploma emblem |

Helper: `Ui.AppliquerImageFond(VisualElement e, Texture2D tex, bool contenir = false)` applies Cover or Contain sizing with centered non-repeating alignment cleanly.

---

## 4. Layout, Typography & Zero-Truncation Rules (1920×1080 & 1280×960 @ 125%)

- **Typography Scale:**
  - Hero Title: `42–54px` Bold (Welcome) · Modal / Panel Title: `20–22px` Bold (`EnTete`)
  - KPI Hero Metric: `23px` Bold (`TuileStat`) + `13px` Unit
  - Body / Controls: `14–15px` Regular/Bold · Micro-section header: `11–12px` Bold uppercase (`letterSpacing: 1.5f`, `TitreSection`) · Technical badge: `10–11px` Bold uppercase (`Badge`).
- **Spacing & Radii:** `Ui.Rayon = 11` (panels), `Ui.RayonCarte = 9` (cards), `Ui.RayonBouton = 7` (buttons), `20` (pills).
- **Zero-Truncation Discipline:**
  - Use `Ui.SansTroncature(label)` on every description, sub-label, client story, and tip so 125% text scale wraps cleanly instead of clipping.
  - Use `Ui.EllipsisPropre(label)` ONLY on deliberately single-line headers/rows (`minWidth: 0`, `flexShrink: 1`, `TextOverflow.Ellipsis`).
  - Use `Ui.GrilleSouple(8f)` (`FlexDirection.Row` + `Wrap.Wrap`) for KPI tile strips, theme/wallpaper selectors, and filter chip rows so narrow 1280×960 viewports reflow without horizontal overflow.
  - Wrap every user-facing French label in `Tr.T(...)`.

---

## 5. Exact Public API Reference

### A. `Palette.cs` (`namespace PCArchitecte`)

- **Theme Control:**
  - `public enum ThemeUi { AtelierSombre = 0, StudioClair = 1, CarboneNeon = 2, Blueprint = 3 }`
  - `public static ThemeUi ThemeActuel { get; }`
  - `public static bool EstClair { get; }`
  - `public static event Action<ThemeUi> ThemeChange;`
  - `public static void AppliquerTheme(ThemeUi theme)` *(automatically syncs `Ui` tokens and raises `ThemeChange`)*
  - `public static string NomTheme(ThemeUi theme)` / `public static string DescriptionTheme(ThemeUi theme)`
  - `public static Color ApercuThemeFond(ThemeUi theme)` / `ApercuThemeSurface(ThemeUi)` / `ApercuThemeAccent(ThemeUi)`
- **Semantic & Surface Tokens (all V4 members kept backward-compatible):**
  - Theme-reactive: `Accent`, `Valide`, `Attention`, `Erreur`, `Texte`, `TexteDoux`, `TexteDiscret`, `AccentIA`, `AccentIAB`, `OrAccent`, `ThermiqueFroid`, `ThermiqueTiede`, `ThermiqueChaud`, `ThermiqueCritique`, `GlassBg`, `GlassBorder`, `GlassHighlight`, `SurfaceElevee`
  - 3D immutable: `Etabli`, `Murs`, `Panneau`, `Tapis`, `CarteMere`, `Aluminium`, `Graphite`, `Or`, `Ombre`, `Bois`, `BoisSombre`, `Carton`, `Papier`, `BlancMateriau`, `LumiereCle`, `CielAmbiant`, `HorizonAmbiant`, `SolAmbiant`
- **Helpers:**
  - `public static Color CouleurThermique(float celsius)` *(continuous FLIR ramp 25°C → 95°C+ shared by 2D gauges & 3D `VisionThermique`)*
  - `public static Color CouleurScore(float score)`
  - `public static Color Alpha(Color c, float a)` · `public static Color Hex(string h)`

### B. `Ui.cs` (`namespace PCArchitecte`)

All V4 tokens & signatures (`Encre`, `Fond`, `FondPlein`, `FondCarte`, `FondSurvol`, `FondDiscret`, `Trait`, `TraitFort`, `AccentB`, `Panneau()`, `Carte(Color)`, `Bouton(...)`, `PetitBouton(...)`, `BoutonPicto(...)`, `Activer(...)`, `EnTete(...)`, `Onglets(...)`, `LigneJauge(...)`, `Puce(...)`, `Defilement()`, etc.) are preserved and automatically theme-synced via `Ui.SynchroniserTheme(ThemeUi)`.

**New V5 Surface Tokens:** `Ui.TexteSurAccent`, `Ui.LueurHaut`, `Ui.FondRail`, `Ui.FondBadge`.

**New V5 Widgets & Helpers:**

```csharp
// Elevated glass containers & HUD bars
VisualElement Ui.PanneauV5(string titre = null, string picto = null, Action fermer = null, string sousTitre = null, Color? accent = null);
VisualElement Ui.CarteVitree(Color? accentHaut = null, bool interactif = false);
VisualElement Ui.BarreFlottante(); // frosted pill HUD bar (cameras / thermal / RGB / exploded)

// KPI metric tile + zero-DOM-rebuild live updater
VisualElement Ui.TuileStat(string etiquette, string valeur, string unite = null, string sousDetail = null, string picto = null, Color? accent = null, float? progression01 = null);
void Ui.MettreAJourTuileStat(VisualElement tuile, string valeur, string sousDetail = null, Color? accent = null, float? progression01 = null);

// Semantic pills & compact tech badges
VisualElement Ui.Pilule(string contenu, Color couleur, string picto = null, bool pleine = false);
VisualElement Ui.Badge(string contenu, Color couleur, string picto = null);

// Smooth animated gradient, thermal, and stacked breakdown gauges
VisualElement Ui.BarreJauge(float part01, Color couleurDebut, Color? couleurFin = null, int hauteur = 8, bool animee = true);
void Ui.MettreAJourBarreJauge(VisualElement barre, float part01, Color? couleurDebut = null, Color? couleurFin = null);
VisualElement Ui.JaugeDegradee(string etiquette, float valeur01, string texteValeur, Color? couleurDebut = null, Color? couleurFin = null, int hauteur = 9);
VisualElement Ui.JaugeThermique(string etiquette, float celsius, float minC = 25f, float maxC = 95f);
VisualElement Ui.BarreEmpilee(IList<SegmentJauge> segments, int hauteur = 12, bool afficherLegende = true);
// struct SegmentJauge { string libelle; float valeur; Color couleur; string texte; }

// Real-time Painter2D charts & sparklines (CPU/GPU/Temp/OC Stress Test/Fan Curves)
CourbeTelemetry Ui.GraphiqueCourbe(float[] valeurs, Color couleur, int hauteur = 110, float? min = null, float? max = null, float? seuil = null, Color? couleurSeuil = null);
CourbeTelemetry Ui.GraphiqueCourbeMulti(IList<CourbeTelemetry.SerieCourbe> series, int hauteur = 130, float? min = null, float? max = null, float? seuil = null, Color? couleurSeuil = null);
CourbeTelemetry Ui.Sparkline(float[] valeurs, Color couleur, int largeur = 110, int hauteur = 32);
// CourbeTelemetry methods: DefinirDonnees(...), DefinirSeries(...), DefinirSeuil(...), AjouterPoint(float valeur, Color? couleur = null, int maxPoints = 60, float? min = null, float? max = null), ReinitialiserFlux()

// Horizontal comparison bars (12-game FPS + 1% Low inner bar, creative scores, TCO)
VisualElement Ui.BarresHorizontales(IList<EntreeBarre> entrees, float? maxForce = null, int largeurNom = 165, int largeurValeur = 96, int hauteurBarre = 9);
// struct EntreeBarre { string libelle; float valeur; float valeurSecondaire; string texteValeur; string sousDetail; Color couleur; }

// Segmented pill tabs, elevated toast banners, and visual card-grid selectors
VisualElement Ui.OngletsPills(string[] noms, int actif, Action<int> choisir, string[] pictos = null, Color? couleurActive = null);
VisualElement Ui.BandeauToast(string titre, string detail = null, string picto = "valide", Color? accent = null, float dureeSecondes = 0f);
VisualElement Ui.SelecteurVisuel(IList<OptionVisuelle> options, int actif, Action<int> choisir, int largeurMinCarte = 152);
// struct OptionVisuelle { string titre; string sousTitre; string badge; string picto; Texture2D apercu; Color couleurFond; Color couleurAccent; }

// Multi-stop gradients, visual assets & layout helpers
Texture2D Ui.DegradeMulti(Color[] couleurs, bool vertical = false);
void Ui.FondDegradeMulti(VisualElement e, Color[] couleurs, bool vertical = false);
Texture2D Ui.ChargerVisuel(string nomSansExtension);
void Ui.AppliquerImageFond(VisualElement e, Texture2D tex, bool contenir = false);
Label Ui.SansTroncature(Label l);
Label Ui.EllipsisPropre(Label l);
VisualElement Ui.GrilleSouple(float espacement = 8f);
VisualElement Ui.SeparateurVertical(float hauteur = 20f, float marge = 8f);
```

### C. `Pictos.cs` (`namespace PCArchitecte`)

All 89 V4 pictograms preserved intact, plus **28 new V5 vector pictograms** (117 total, all validated on 24×24 Painter2D grid):

- **Core V5 Feature Icons:** `"thermique"`, `"overclock"`, `"carriere"`, `"client"`, `"rgb"`, `"academie"`, `"galerie"`, `"goulot"`, `"reseau_vitesse"`, `"studio_crea"`, `"carbone"`, `"etoile_vide"`, `"etoile_pleine"`, `"couronne"`, `"camera_angle"`, `"eclair_oc"`, `"theme"`, `"wallpaper"`, `"trophee"`, `"cpu_badge"`, `"gpu_badge"`
- **Additional Studio & Lab Icons:** `"vitre"`, `"ventilo_courbe"`, `"diplome"`, `"stress"`, `"roi"`, `"filtres"`, `"inspecter"`, `"optimiser"`, `"silicium"`
- **`Pictos.Emblemes`** expanded to 16 player profile emblems.
