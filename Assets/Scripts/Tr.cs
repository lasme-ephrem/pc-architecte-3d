using System.Collections.Generic;

namespace PCArchitecte
{
    // Textes de l'interface. Le francais est ecrit dans le code et sert de cle ;
    // les autres langues le remplacent par leur table (voir TextesAnglais).
    public static class Tr
    {
        public static string Langue { get; private set; } = "fr";

        static Dictionary<string, string> table;

        public static void Choisir(string langue)
        {
            Langue = langue == "en" ? "en" : "fr";
            table = Langue == "en" ? TextesAnglais.Table : null;
            // Les nombres a virgule suivent la langue du jeu, quelle que soit celle de Windows : « 2,5 » en francais, « 2.5 » en anglais.
            var culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
            culture.NumberFormat.NumberDecimalSeparator = Langue == "en" ? "." : ",";
            System.Globalization.CultureInfo.CurrentCulture = culture;
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        }

        public static string T(string francais, params object[] valeurs)
        {
            if (string.IsNullOrEmpty(francais)) return francais;
            string texte = francais;
            if (table != null && table.TryGetValue(francais, out var traduit)) texte = traduit;
            return valeurs.Length == 0 ? texte : string.Format(texte, valeurs);
        }

        // Nom d'une piece : traduction exacte si elle existe, sinon mot a mot (« 32 Go DDR5 6000 » devient « 32 GB DDR5 6000 »).
        public static string NomPiece(string francais)
        {
            if (table == null || string.IsNullOrEmpty(francais)) return francais;
            if (table.TryGetValue(francais, out var traduit)) return traduit;
            string nom = francais;
            // Mot entier seulement : « Go » ne doit pas toucher « Gold ».
            foreach (var paire in TextesAnglais.Mots)
                nom = System.Text.RegularExpressions.Regex.Replace(nom, System.Text.RegularExpressions.Regex.Escape(paire.Key) + @"(?![A-Za-zÀ-ÿ])", paire.Value);
            return nom;
        }

        // Nombre avec separateur de milliers selon la langue (espace en francais, virgule en anglais).
        public static string Nombre(int n)
        {
            string s = System.Math.Abs(n).ToString();
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (s.Length - i) % 3 == 0) sb.Append(Langue == "en" ? ',' : ' ');
                sb.Append(s[i]);
            }
            return (n < 0 ? "-" : "") + sb;
        }

        public static string Prix(int euros) => Nombre(euros) + " €";
    }
}
