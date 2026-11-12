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
        // BIOS (valeurs par defaut quand le champ manque dans un ancien fichier)
        public bool sansProfilMemoire;
        public int courbe = 1;
        public int disqueDemarrage;
        public bool eco;
        public string carteGraphique2;      // seconde carte graphique (vide s'il n'y en a pas)
        public string systeme;              // systeme installe sur le PC (vide : aucun)
        public bool pilotes;                // pilotes installes
    }

    [Serializable]
    public class Statistiques
    {
        public int pannesTrouvees;
        public int photos;
        public int anneesReussies;          // meilleur parcours de mise a niveau
        public int meilleureReconnaissance; // sur 10
        public int propositions;            // montages proposes par le conseiller
        public int systemesInstalles;       // installations de systeme menees au bout (vue ecran)
        public int listesExportees;         // listes d'achats copiees ou enregistrees
    }

    [Serializable]
    class ListeProfils
    {
        public string courant;
        public List<string> noms = new List<string>();
        public List<string> fichiers = new List<string>();
        // Apparence de chaque profil : un embleme (nom de pictogramme) et une couleur (indice dans Sauvegardes.CouleursProfil).
        public List<string> emblemes = new List<string>();
        public List<int> couleurs = new List<int>();
    }

    [Serializable]
    public class NoteSauvee
    {
        public string id;
        public int valeur;
    }

    [Serializable]
    public class ReglagesSauves
    {
        public float volumeSons = 1f;
        public float volumeMusique = 0.6f;
        public string langue = "fr";
        public float tailleTexte = 1f;
        public int qualite = 2;             // 0 leger, 1 equilibre, 2 beau
        public bool pleinEcran = true;
        public bool formesRenforcees;
        public int couleurEclairage;
        public bool tutorielVu;
        public int paletteSons;             // ancien reglage (jusqu'a 3.1) : numero de palette, relu tant qu'aucune ambiance n'est choisie
        public string ambianceSons = "";    // code de la palette de sons (Sons.Codes), vide : pas encore choisie depuis la 3.2
    }

    // Garde sur le disque les configurations enregistrees, le montage en cours, la progression et les reglages.
    // Un seul fichier JSON dans le dossier de donnees du jeu.
    public static class Sauvegardes
    {
        [Serializable]
        class Fichier
        {
            public ReglagesSauves reglages = new ReglagesSauves();
            public ConfigurationSauvee enCours = new ConfigurationSauvee();
            public List<ConfigurationSauvee> configurations = new List<ConfigurationSauvee>();
            public List<NoteSauvee> defis = new List<NoteSauvee>();      // etoiles par defi
            public List<NoteSauvee> quiz = new List<NoteSauvee>();       // bonnes reponses par scenario
            public List<string> succes = new List<string>();
            public List<string> scenariosVus = new List<string>();
            public List<string> interieursVus = new List<string>();
            public Statistiques stats = new Statistiques();
            public SetupSauve setup = new SetupSauve();
        }

        static Fichier donnees = new Fichier();

        // ---- Profils : un fichier par joueur. Le premier garde le nom historique « configurations.json ».
        static ListeProfils profils;
        // Dossier des sauvegardes. Dans l'editeur Unity, un sous-dossier « Editeur » : les essais du developpement
        // ne touchent jamais a la partie du joueur. Il est rempli une fois avec une copie de cette partie.
        static string dossier;
        public static string Dossier
        {
            get
            {
                if (dossier != null) return dossier;
                dossier = Application.persistentDataPath;
                if (Application.isEditor)
                {
                    string aPart = Path.Combine(dossier, "Editeur");
                    try
                    {
                        if (!Directory.Exists(aPart))
                        {
                            Directory.CreateDirectory(aPart);
                            foreach (var f in Directory.GetFiles(dossier, "*.json")) File.Copy(f, Path.Combine(aPart, Path.GetFileName(f)));
                        }
                        dossier = aPart;
                    }
                    catch (Exception e) { Debug.LogWarning("[PC Architecte] Dossier de sauvegarde de l'éditeur non créé : " + e.Message); }
                }
                return dossier;
            }
        }

        static string CheminProfils => Path.Combine(Dossier, "profils.json");

        static void ChargerProfils()
        {
            if (profils != null) return;
            try
            {
                if (File.Exists(CheminProfils)) profils = JsonUtility.FromJson<ListeProfils>(File.ReadAllText(CheminProfils));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PC Architecte] Liste des profils illisible : " + e.Message);
            }
            if (profils == null || profils.noms == null || profils.noms.Count == 0 || profils.fichiers == null || profils.fichiers.Count != profils.noms.Count)
                profils = new ListeProfils { courant = "Joueur", noms = new List<string> { "Joueur" }, fichiers = new List<string> { "configurations.json" } };
            if (!profils.noms.Contains(profils.courant)) profils.courant = profils.noms[0];
            // Les fichiers d'avant la version 3 n'ont pas d'apparence : chacun recoit un embleme et une couleur.
            if (profils.emblemes == null) profils.emblemes = new List<string>();
            if (profils.couleurs == null) profils.couleurs = new List<int>();
            while (profils.emblemes.Count < profils.noms.Count) profils.emblemes.Add(Pictos.Emblemes[profils.emblemes.Count % Pictos.Emblemes.Length]);
            while (profils.couleurs.Count < profils.noms.Count) profils.couleurs.Add(profils.couleurs.Count % CouleursProfil.Length);
        }

        public static readonly Color[] CouleursProfil = { Palette.Accent, Palette.Valide, Palette.Or, Palette.Erreur, new Color(0.65f, 0.52f, 1f), new Color(1f, 0.55f, 0.82f) };

        public static string Embleme(string profil)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(profil);
            return i >= 0 && Pictos.Existe(profils.emblemes[i]) ? profils.emblemes[i] : "manette";
        }

        public static Color CouleurProfil(string profil)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(profil);
            return CouleursProfil[i >= 0 ? Mathf.Clamp(profils.couleurs[i], 0, CouleursProfil.Length - 1) : 0];
        }

        public static int IndiceCouleurProfil(string profil)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(profil);
            return i >= 0 ? Mathf.Clamp(profils.couleurs[i], 0, CouleursProfil.Length - 1) : 0;
        }

        public static void DefinirApparence(string profil, string embleme, int couleur)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(profil);
            if (i < 0) return;
            if (Pictos.Existe(embleme)) profils.emblemes[i] = embleme;
            profils.couleurs[i] = Mathf.Clamp(couleur, 0, CouleursProfil.Length - 1);
            EcrireProfils();
        }

        static void EcrireProfils()
        {
            try { File.WriteAllText(CheminProfils, JsonUtility.ToJson(profils, true)); }
            catch (Exception e) { Debug.LogError("[PC Architecte] Impossible d'écrire la liste des profils : " + e.Message); }
        }

        public static string Profil { get { ChargerProfils(); return profils.courant; } }
        public static IReadOnlyList<string> Profils { get { ChargerProfils(); return profils.noms; } }

        public static string Chemin
        {
            get
            {
                ChargerProfils();
                return Path.Combine(Dossier, profils.fichiers[profils.noms.IndexOf(profils.courant)]);
            }
        }

        // Cree un profil vide (en gardant la langue du profil actuel) et le choisit. Renvoie null ou ce qui cloche.
        public static string CreerProfil(string nom, string embleme = null, int couleur = -1)
        {
            ChargerProfils();
            nom = (nom ?? "").Trim();
            if (nom.Length == 0) return Tr.T("Donne un nom au profil.");
            if (profils.noms.Contains(nom)) return Tr.T("Ce profil existe déjà.");
            int n = 2;
            string fichier;
            do fichier = "profil-" + n++ + ".json"; while (profils.fichiers.Contains(fichier) || File.Exists(Path.Combine(Dossier, fichier)));
            string langue = donnees.reglages.langue;
            Ecrire();
            profils.noms.Add(nom);
            profils.fichiers.Add(fichier);
            profils.emblemes.Add(Pictos.Existe(embleme) ? embleme : Pictos.Emblemes[(profils.noms.Count - 1) % Pictos.Emblemes.Length]);
            profils.couleurs.Add(couleur >= 0 ? Mathf.Clamp(couleur, 0, CouleursProfil.Length - 1) : (profils.noms.Count - 1) % CouleursProfil.Length);
            profils.courant = nom;
            EcrireProfils();
            donnees = new Fichier();
            donnees.reglages.langue = langue;
            Ecrire();
            return null;
        }

        public static void ChangerProfil(string nom)
        {
            ChargerProfils();
            if (!profils.noms.Contains(nom) || nom == profils.courant) return;
            Ecrire();
            profils.courant = nom;
            EcrireProfils();
            Charger();
        }

        // Supprime un autre profil que celui en cours, et son fichier.
        public static void SupprimerProfil(string nom)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(nom);
            if (i < 0 || nom == profils.courant) return;
            try { File.Delete(Path.Combine(Dossier, profils.fichiers[i])); }
            catch (Exception e) { Debug.LogWarning("[PC Architecte] Fichier du profil non supprimé : " + e.Message); }
            profils.noms.RemoveAt(i);
            profils.fichiers.RemoveAt(i);
            profils.emblemes.RemoveAt(i);
            profils.couleurs.RemoveAt(i);
            EcrireProfils();
        }

        public static SetupSauve Setup => donnees.setup;
        public static void EnregistrerSetup() => Ecrire();

        public static Statistiques Stats => donnees.stats;
        public static void EnregistrerStats() => Ecrire();
        public static int NombreConfigurations => donnees.configurations.Count;

        public static IReadOnlyList<ConfigurationSauvee> Liste => donnees.configurations;

        public static ConfigurationSauvee EnCours => donnees.enCours;

        public static ReglagesSauves Reglages => donnees.reglages;

        public static bool MontageEnCours => donnees.enCours != null && donnees.enCours.pieces != null && donnees.enCours.pieces.Count > 0;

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
            if (donnees.reglages == null) donnees.reglages = new ReglagesSauves();
            if (donnees.enCours == null) donnees.enCours = new ConfigurationSauvee();
            if (donnees.configurations == null) donnees.configurations = new List<ConfigurationSauvee>();
            if (donnees.defis == null) donnees.defis = new List<NoteSauvee>();
            if (donnees.quiz == null) donnees.quiz = new List<NoteSauvee>();
            if (donnees.succes == null) donnees.succes = new List<string>();
            if (donnees.scenariosVus == null) donnees.scenariosVus = new List<string>();
            if (donnees.interieursVus == null) donnees.interieursVus = new List<string>();
            if (donnees.stats == null) donnees.stats = new Statistiques();
            if (donnees.setup == null) donnees.setup = new SetupSauve();
            if (donnees.setup.articles == null) donnees.setup.articles = new List<PlacementSetup>();
        }

        // A appeler apres avoir modifie Reglages.
        public static void EnregistrerReglages() => Ecrire();

        // ------------------------------------------------------------ montages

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
            // Tout est lu dans la fiche AVANT de toucher au montage : chaque changement peut declencher
            // un enregistrement du montage en cours, qui remplacerait la fiche qu'on est en train de lire.
            var bios = new ReglagesBios { profilMemoire = !s.sansProfilMemoire, courbe = Mathf.Clamp(s.courbe, 0, 2), disqueDemarrage = Mathf.Clamp(s.disqueDemarrage, 0, 1), eco = s.eco };
            var objectif = s.objectif == Objectif.IA.ToString() ? Objectif.IA : Objectif.Gamer;
            var seconde = string.IsNullOrEmpty(s.carteGraphique2) ? null : Catalogue.Trouver(s.carteGraphique2);
            int budget = s.budget;
            string systeme = s.systeme;
            bool pilotes = s.pilotes;
            c.Remplacer(pieces, objectif, faites, budget, seconde);
            c.DefinirBios(bios);
            c.DefinirSysteme(systeme, pilotes);
        }

        // Premier nom libre du genre « PC gamer 2 ».
        public static string NomPropose(Configuration c)
        {
            string racine = c.Objectif == Objectif.Gamer ? Tr.T("PC gamer") : Tr.T("PC pour l'IA");
            for (int i = 1; ; i++)
            {
                string nom = racine + " " + i;
                if (!donnees.configurations.Exists(s => s.nom == nom)) return nom;
            }
        }

        public static ConfigurationSauvee Copier(string nom, Configuration c)
        {
            var s = new ConfigurationSauvee { nom = nom, date = DateTime.Now.ToString("dd/MM/yyyy"), objectif = c.Objectif.ToString(), budget = c.Budget,
                sansProfilMemoire = !c.Bios.profilMemoire, courbe = c.Bios.courbe, disqueDemarrage = c.Bios.disqueDemarrage, eco = c.Bios.eco };
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var p = c.Obtenir(e);
                if (p == null) continue;
                if (e == Emplacement.CarteGraphique2) s.carteGraphique2 = p.id; else s.pieces.Add(p.id);
            }
            foreach (var f in c.FinitionsFaites) s.finitions.Add(f.ToString());
            s.systeme = c.Systeme;
            s.pilotes = c.Pilotes;
            return s;
        }

        // ------------------------------------------------------------ progression

        static int Note(List<NoteSauvee> liste, string id)
        {
            var n = liste.Find(x => x.id == id);
            return n != null ? n.valeur : 0;
        }

        // Garde la meilleure note obtenue.
        static void Noter(List<NoteSauvee> liste, string id, int valeur)
        {
            var n = liste.Find(x => x.id == id);
            if (n == null) liste.Add(new NoteSauvee { id = id, valeur = valeur });
            else if (valeur > n.valeur) n.valeur = valeur;
            else return;
            Ecrire();
        }

        public static int Etoiles(string defi) => Note(donnees.defis, defi);

        public static void NoterDefi(string defi, int etoiles) => Noter(donnees.defis, defi, etoiles);

        public static int TotalEtoiles
        {
            get
            {
                int total = 0;
                foreach (var n in donnees.defis) total += n.valeur;
                return total;
            }
        }

        // -1 si le quiz n'a jamais ete fait.
        public static int NoteQuiz(int scenario) => donnees.quiz.Exists(x => x.id == scenario.ToString()) ? Note(donnees.quiz, scenario.ToString()) : -1;

        public static void NoterQuiz(int scenario, int bonnes)
        {
            if (!donnees.quiz.Exists(x => x.id == scenario.ToString()))
            {
                donnees.quiz.Add(new NoteSauvee { id = scenario.ToString(), valeur = bonnes });
                Ecrire();
            }
            else Noter(donnees.quiz, scenario.ToString(), bonnes);
        }

        public static bool SuccesObtenu(string id) => donnees.succes.Contains(id);

        // Vrai si le succes vient d'etre obtenu (faux s'il l'etait deja).
        public static bool AjouterSucces(string id)
        {
            if (donnees.succes.Contains(id)) return false;
            donnees.succes.Add(id);
            Ecrire();
            return true;
        }

        public static int NombreSucces => donnees.succes.Count;

        // Retient qu'un scenario a ete suivi jusqu'au bout ; renvoie combien l'ont ete.
        public static int MarquerScenarioVu(int index) => Marquer(donnees.scenariosVus, index.ToString());

        public static int MarquerInterieurVu(Emplacement e) => Marquer(donnees.interieursVus, e.ToString());

        static int Marquer(List<string> liste, string cle)
        {
            if (!liste.Contains(cle))
            {
                liste.Add(cle);
                Ecrire();
            }
            return liste.Count;
        }

        // Les tests automatiques coupent l'ecriture : ils ne doivent jamais toucher a la sauvegarde du joueur.
        public static bool EcritureSuspendue;

        static void Ecrire()
        {
            if (EcritureSuspendue) return;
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
