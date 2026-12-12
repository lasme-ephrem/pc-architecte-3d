using UnityEngine;

namespace PCArchitecte
{
    // Source unique des couleurs du projet : materiaux, lumieres, interface.
    public static class Palette
    {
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
        public static readonly Color Accent = Hex("#63F5D0");
        public static readonly Color Valide = Hex("#78E5AC");
        public static readonly Color Attention = Hex("#FFBF61");
        public static readonly Color Erreur = Hex("#FF786E");
        public static readonly Color Texte = Hex("#F3F7FA");
        public static readonly Color TexteDoux = Hex("#AEC1CE");

        // Lumieres
        public static readonly Color LumiereCle = Hex("#FFE8C8");
        public static readonly Color CielAmbiant = Hex("#8FA9C6");
        public static readonly Color HorizonAmbiant = Hex("#667182");
        public static readonly Color SolAmbiant = Hex("#3A322C");

        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }
    }
}
