using System;
using UnityEngine;

namespace PCArchitecte
{
    // Quatre themes visuels de l'interface (V5 Edition Ultime).
    public enum ThemeUi
    {
        AtelierSombre = 0,
        StudioClair = 1,
        CarboneNeon = 2,
        Blueprint = 3
    }

    // Source unique des couleurs du projet : materiaux 3D, lumieres, themes d'interface et semantique V5.
    public static class Palette
    {
        // ---- Materiaux 3D et atelier (invariants quel que soit le theme d'interface)
        public static readonly Color Etabli = Hex("#2B3440");
        public static readonly Color Murs = Hex("#111B27");
        public static readonly Color Panneau = Hex("#253441");
        public static readonly Color Tapis = Hex("#153A41");
        public static readonly Color CarteMere = Hex("#194345");
        public static readonly Color Aluminium = Hex("#A7B5C5");
        public static readonly Color Graphite = Hex("#20262E");
        public static readonly Color Or = Hex("#E0B14A");
        public static readonly Color Ombre = Hex("#121821");
        public static readonly Color Bois = Hex("#6E5238");
        public static readonly Color BoisSombre = Hex("#3E3026");
        public static readonly Color Carton = Hex("#9A7B55");
        public static readonly Color Papier = Hex("#D9DEE4");
        public static readonly Color BlancMateriau = Hex("#F3F7FA");

        // ---- Lumieres 3D
        public static readonly Color LumiereCle = Hex("#FFE8C8");
        public static readonly Color CielAmbiant = Hex("#8FA9C6");
        public static readonly Color HorizonAmbiant = Hex("#667182");
        public static readonly Color SolAmbiant = Hex("#3A322C");

        // ---- Couleurs d'interface et d'etat (synchronisees avec le theme actif)
        public static Color Accent { get; private set; }
        public static Color Valide { get; private set; }
        public static Color Attention { get; private set; }
        public static Color Erreur { get; private set; }
        public static Color Texte { get; private set; }
        public static Color TexteDoux { get; private set; }
        public static Color TexteDiscret { get; private set; }

        // ---- Tokens semantiques V5 (IA, thermique, verre, surfaces elevees)
        public static Color AccentIA { get; private set; }
        public static Color AccentIAB { get; private set; }
        public static Color OrAccent { get; private set; }
        public static Color ThermiqueFroid { get; private set; }
        public static Color ThermiqueTiede { get; private set; }
        public static Color ThermiqueChaud { get; private set; }
        public static Color ThermiqueCritique { get; private set; }
        public static Color GlassBg { get; private set; }
        public static Color GlassBorder { get; private set; }
        public static Color GlassHighlight { get; private set; }
        public static Color SurfaceElevee { get; private set; }

        public static ThemeUi ThemeActuel { get; private set; } = ThemeUi.AtelierSombre;
        public static bool EstClair => ThemeActuel == ThemeUi.StudioClair;
        public static event Action<ThemeUi> ThemeChange;

        static Palette()
        {
            AppliquerCouleurs(ThemeUi.AtelierSombre);
        }

        public static void AppliquerTheme(ThemeUi theme)
        {
            if (!Enum.IsDefined(typeof(ThemeUi), theme)) theme = ThemeUi.AtelierSombre;
            ThemeActuel = theme;
            AppliquerCouleurs(theme);
            Ui.SynchroniserTheme(theme);
            ThemeChange?.Invoke(theme);
        }

        static void AppliquerCouleurs(ThemeUi theme)
        {
            switch (theme)
            {
                case ThemeUi.StudioClair:
                    Accent = Hex("#0A967E");
                    AccentIA = Hex("#6D4AFF");
                    AccentIAB = Hex("#4F46E5");
                    Valide = Hex("#158A52");
                    Attention = Hex("#C97A12");
                    Erreur = Hex("#D63B3B");
                    OrAccent = Hex("#B87D14");
                    Texte = Hex("#101A26");
                    TexteDoux = Hex("#485B70");
                    TexteDiscret = Hex("#6D8094");
                    ThermiqueFroid = Hex("#0284C7");
                    ThermiqueTiede = Hex("#0D9488");
                    ThermiqueChaud = Hex("#D97706");
                    ThermiqueCritique = Hex("#DC2626");
                    GlassBg = Alpha(Hex("#F4F7FB"), 0.96f);
                    GlassBorder = new Color(0.06f, 0.12f, 0.20f, 0.15f);
                    GlassHighlight = new Color(1f, 1f, 1f, 0.85f);
                    SurfaceElevee = Hex("#FFFFFF");
                    break;

                case ThemeUi.CarboneNeon:
                    Accent = Hex("#00E5FF");
                    AccentIA = Hex("#C084FC");
                    AccentIAB = Hex("#8B5CF6");
                    Valide = Hex("#34D399");
                    Attention = Hex("#FBBF24");
                    Erreur = Hex("#FF556E");
                    OrAccent = Hex("#FACC15");
                    Texte = Hex("#F5F7FC");
                    TexteDoux = Hex("#9CA5BD");
                    TexteDiscret = Hex("#6A738C");
                    ThermiqueFroid = Hex("#00D8FF");
                    ThermiqueTiede = Hex("#2EE6A6");
                    ThermiqueChaud = Hex("#FFA726");
                    ThermiqueCritique = Hex("#FF3B5C");
                    GlassBg = Alpha(Hex("#090B12"), 0.95f);
                    GlassBorder = new Color(0.0f, 0.90f, 1.0f, 0.20f);
                    GlassHighlight = new Color(0.60f, 0.94f, 1.0f, 0.26f);
                    SurfaceElevee = Hex("#121521");
                    break;

                case ThemeUi.Blueprint:
                    Accent = Hex("#38BDF8");
                    AccentIA = Hex("#A78BFA");
                    AccentIAB = Hex("#6366F1");
                    Valide = Hex("#4ADE80");
                    Attention = Hex("#FBBF24");
                    Erreur = Hex("#FB7185");
                    OrAccent = Hex("#F5B84C");
                    Texte = Hex("#EFF6FF");
                    TexteDoux = Hex("#94B6D8");
                    TexteDiscret = Hex("#6486AB");
                    ThermiqueFroid = Hex("#38BDF8");
                    ThermiqueTiede = Hex("#2DD4BF");
                    ThermiqueChaud = Hex("#F59E0B");
                    ThermiqueCritique = Hex("#F43F5E");
                    GlassBg = Alpha(Hex("#081527"), 0.95f);
                    GlassBorder = new Color(0.22f, 0.74f, 0.97f, 0.24f);
                    GlassHighlight = new Color(0.56f, 0.86f, 1.0f, 0.28f);
                    SurfaceElevee = Hex("#0E223D");
                    break;

                default: // ThemeUi.AtelierSombre
                    Accent = Hex("#63F5D0");
                    AccentIA = Hex("#9E7BFF");
                    AccentIAB = Hex("#6E56CF");
                    Valide = Hex("#72E8AD");
                    Attention = Hex("#FFBF5E");
                    Erreur = Hex("#FF726B");
                    OrAccent = Hex("#F2BE54");
                    Texte = Hex("#F4F8FB");
                    TexteDoux = Hex("#9FB6C8");
                    TexteDiscret = Hex("#6D869B");
                    ThermiqueFroid = Hex("#38BDF8");
                    ThermiqueTiede = Hex("#5EEAD4");
                    ThermiqueChaud = Hex("#FFB347");
                    ThermiqueCritique = Hex("#FF5A5F");
                    GlassBg = Alpha(Hex("#0B141E"), 0.95f);
                    GlassBorder = new Color(0.47f, 0.74f, 0.84f, 0.19f);
                    GlassHighlight = new Color(0.84f, 0.96f, 1.0f, 0.22f);
                    SurfaceElevee = Hex("#13222F");
                    break;
            }
        }

        public static string NomTheme(ThemeUi theme)
        {
            switch (theme)
            {
                case ThemeUi.StudioClair: return Tr.T("Studio Clair");
                case ThemeUi.CarboneNeon: return Tr.T("Carbone Néon");
                case ThemeUi.Blueprint: return Tr.T("Blueprint Ingénieur");
                default: return Tr.T("Atelier Sombre");
            }
        }

        public static string DescriptionTheme(ThemeUi theme)
        {
            switch (theme)
            {
                case ThemeUi.StudioClair: return Tr.T("Verre dépoli clair et contraste précis de jour");
                case ThemeUi.CarboneNeon: return Tr.T("Noir carbone profond et lueurs cyan électrique");
                case ThemeUi.Blueprint: return Tr.T("Bleu technique d'ingénierie et lignes cyan");
                default: return Tr.T("Verre sombre signature et menthe studio");
            }
        }

        public static Color ApercuThemeFond(ThemeUi theme)
        {
            switch (theme)
            {
                case ThemeUi.StudioClair: return Hex("#EFF4F9");
                case ThemeUi.CarboneNeon: return Hex("#090B12");
                case ThemeUi.Blueprint: return Hex("#081527");
                default: return Hex("#0B141E");
            }
        }

        public static Color ApercuThemeSurface(ThemeUi theme)
        {
            switch (theme)
            {
                case ThemeUi.StudioClair: return Hex("#FFFFFF");
                case ThemeUi.CarboneNeon: return Hex("#151928");
                case ThemeUi.Blueprint: return Hex("#112847");
                default: return Hex("#142533");
            }
        }

        public static Color ApercuThemeAccent(ThemeUi theme)
        {
            switch (theme)
            {
                case ThemeUi.StudioClair: return Hex("#0A967E");
                case ThemeUi.CarboneNeon: return Hex("#00E5FF");
                case ThemeUi.Blueprint: return Hex("#38BDF8");
                default: return Hex("#63F5D0");
            }
        }

        // Rampe thermique scientifique continue (25°C -> 95°C+) partagee par l'UI 2D et la Vision Thermique 3D.
        public static Color CouleurThermique(float celsius)
        {
            if (celsius <= 42f)
                return Color.Lerp(Hex("#2563EB"), ThermiqueFroid, Mathf.InverseLerp(22f, 42f, celsius));
            if (celsius <= 58f)
                return Color.Lerp(ThermiqueFroid, ThermiqueTiede, Mathf.InverseLerp(42f, 58f, celsius));
            if (celsius <= 74f)
                return Color.Lerp(ThermiqueTiede, ThermiqueChaud, Mathf.InverseLerp(58f, 74f, celsius));
            if (celsius <= 88f)
                return Color.Lerp(ThermiqueChaud, ThermiqueCritique, Mathf.InverseLerp(74f, 88f, celsius));
            return Color.Lerp(ThermiqueCritique, Hex("#FFF1D0"), Mathf.InverseLerp(88f, 102f, celsius));
        }

        // Couleur semantique d'un score ou indice d'equilibre (0 a 100).
        public static Color CouleurScore(float score)
        {
            if (score >= 80f) return Valide;
            if (score >= 58f) return Accent;
            if (score >= 38f) return Attention;
            return Erreur;
        }

        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }
    }
}
