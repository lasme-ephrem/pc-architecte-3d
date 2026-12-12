using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PCArchitecte
{
    // Le fichier précédent reste disponible si l'application se ferme pendant une écriture.
    public static class FichierJeu
    {
        static readonly HashSet<string> secours = new HashSet<string>();

        public static T Lire<T>(string chemin, Func<T, bool> coherent) where T : class
        {
            foreach (var fichier in new[] { chemin, chemin + ".bak" })
            {
                if (!File.Exists(fichier)) continue;
                try
                {
                    var texte = File.ReadAllText(fichier).Trim();
                    if (!texte.StartsWith("{") || !texte.EndsWith("}")) throw new InvalidDataException();
                    var valeur = JsonUtility.FromJson<T>(texte);
                    if (valeur == null || !coherent(valeur)) throw new InvalidDataException();
                    if (fichier == chemin) secours.Remove(chemin);
                    else secours.Add(chemin);
                    return valeur;
                }
                catch (Exception e)
                {
                    secours.Add(chemin);
                    Debug.LogWarning("[PC Architecte] Lecture impossible de " + Path.GetFileName(fichier) + " : " + e.Message);
                }
            }
            return null;
        }

        public static void Ecrire(string chemin, object valeur)
        {
            string nouveau = chemin + ".tmp";
            byte[] contenu = Encoding.UTF8.GetBytes(JsonUtility.ToJson(valeur, true));
            using (var sortie = new FileStream(nouveau, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                sortie.Write(contenu, 0, contenu.Length);
                sortie.Flush(true);
            }
            if (File.Exists(chemin))
            {
                // Une première sauvegarde après récupération ne doit pas écraser la copie saine.
                string ancien = secours.Contains(chemin) ? chemin + ".illisible" : chemin + ".bak";
                File.Replace(nouveau, chemin, ancien);
            }
            else File.Move(nouveau, chemin);
            secours.Remove(chemin);
        }

        public static void Supprimer(string chemin)
        {
            foreach (string fin in new[] { ".bak", ".tmp", ".illisible", "" }) File.Delete(chemin + fin);
            secours.Remove(chemin);
        }
    }
}
