using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PCArchitecte
{
    [Serializable]
    public class ConfigurationSauvee
    {
        public string nom;
        public string date;
        public string objectif;
        public int budget;
        public List<string> pieces = new List<string>();
        public List<string> finitions = new List<string>();
    }

    // Garde sur le disque les configurations enregistrees, le montage en cours et le volume.
    // Un seul fichier JSON dans le dossier de donnees du jeu.
    public static class Sauvegardes
    {
        [Serializable]
        class Fichier
        {
            public float volume = 1f;
            public ConfigurationSauvee enCours = new ConfigurationSauvee();
            public List<ConfigurationSauvee> configurations = new List<ConfigurationSauvee>();
        }

        static Fichier donnees = new Fichier();

        public static string Chemin => Path.Combine(Application.persistentDataPath, "configurations.json");

        public static IReadOnlyList<ConfigurationSauvee> Liste => donnees.configurations;

        public static ConfigurationSauvee EnCours => donnees.enCours;

        public static bool MontageEnCours => donnees.enCours != null && donnees.enCours.pieces != null && donnees.enCours.pieces.Count > 0;

        public static float Volume
        {
            get => donnees.volume;
            set
            {
                donnees.volume = Mathf.Clamp01(value);
                Ecrire();
            }
        }

        public static void Charger()
        {
            donnees = new Fichier();
            try
            {
                if (File.Exists(Chemin))
                    donnees = JsonUtility.FromJson<Fichier>(File.ReadAllText(Chemin)) ?? new Fichier();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PC Architecte] Sauvegardes illisibles, on repart de zéro : " + e.Message);
                donnees = new Fichier();
            }
            if (donnees.enCours == null) donnees.enCours = new ConfigurationSauvee();
            if (donnees.configurations == null) donnees.configurations = new List<ConfigurationSauvee>();
        }

        // Appele a chaque changement : on retrouve son montage en revenant dans le jeu.
        public static void EnregistrerEnCours(Configuration c)
        {
            donnees.enCours = Copier("Montage en cours", c);
            Ecrire();
        }

        // Enregistre sous un nom ; un nom deja pris est remplace.
        public static void Enregistrer(string nom, Configuration c)
        {
            nom = string.IsNullOrWhiteSpace(nom) ? NomPropose(c) : nom.Trim();
            var copie = Copier(nom, c);
            int index = donnees.configurations.FindIndex(s => s.nom == nom);
            if (index >= 0) donnees.configurations[index] = copie;
            else donnees.configurations.Insert(0, copie);
            Ecrire();
        }

        public static void Supprimer(ConfigurationSauvee s)
        {
            if (donnees.configurations.Remove(s)) Ecrire();
        }

        public static void Appliquer(ConfigurationSauvee s, Configuration c)
        {
            var pieces = new List<Piece>();
            if (s.pieces != null)
                foreach (var id in s.pieces)
                {
                    var p = Catalogue.Trouver(id);
                    if (p != null) pieces.Add(p);
                }
            var faites = new List<Finition>();
            if (s.finitions != null)
                foreach (var nom in s.finitions)
                    if (Enum.TryParse(nom, out Finition f)) faites.Add(f);
            c.Remplacer(pieces, s.objectif == Objectif.IA.ToString() ? Objectif.IA : Objectif.Gamer, faites, s.budget);
        }

        // Premier nom libre du genre « PC gamer 2 ».
        public static string NomPropose(Configuration c)
        {
            string racine = c.Objectif == Objectif.Gamer ? "PC gamer" : "PC pour l'IA";
            for (int i = 1; ; i++)
            {
                string nom = racine + " " + i;
                if (!donnees.configurations.Exists(s => s.nom == nom)) return nom;
            }
        }

        static ConfigurationSauvee Copier(string nom, Configuration c)
        {
            var s = new ConfigurationSauvee { nom = nom, date = DateTime.Now.ToString("dd/MM/yyyy"), objectif = c.Objectif.ToString() };
            s.budget = c.Budget;
            foreach (var p in c.Pieces) s.pieces.Add(p.id);
            foreach (var f in c.FinitionsFaites) s.finitions.Add(f.ToString());
            return s;
        }

        static void Ecrire()
        {
            try
            {
                File.WriteAllText(Chemin, JsonUtility.ToJson(donnees, true));
            }
            catch (Exception e)
            {
                Debug.LogError("[PC Architecte] Impossible d'écrire les sauvegardes : " + e.Message);
            }
        }
    }
}
