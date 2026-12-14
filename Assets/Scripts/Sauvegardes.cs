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
        // Overclock / Undervolt V5 (valeurs par defaut quand absents d'une sauvegarde V4)
        public int cpuOffsetMhz;
        public int cpuUndervoltMv;
        public int gpuPowerLimitPct = 100;
        public int gpuCoreOffsetMhz;
        public int gpuVramOffsetMhz;
        public List<int> courbeVentilo = new List<int>();   // vide : courbe d'usine
        public bool courbeVentiloAgressive;
        public string modeRgbPreset = "";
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
        // Progression V5
        public int xpCarriere;              // experience accumulee en Mode Carriere
        public int commandesReussies;       // nombre de commandes clients validees
        public int meilleurExamen;          // meilleur score a l'Examen d'Architecte (sur 15)
        public int overclocksReussis;       // tests de stabilite OC/UV reussis
        public int presetsCharges;          // modeles 2026 charges depuis la galerie
        public int sessionsThermiques;      // ouvertures de la vision thermique
        public int sessionsRgb;             // personnalisations dans le studio RGB
        // Meta / suivi d'atelier (5.1)
        public int tempsJeuSecondes;        // temps cumule passe dans l'atelier
        public int sessionsJouees;          // nombre d'ouvertures du jeu sur ce profil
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
        // Experience 5.1 : compte configure a la premiere ouverture, specialite et date d'arrivee.
        public bool compteConfigure;
        public List<string> specialites = new List<string>();
        public List<string> datesCreation = new List<string>();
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
        // Preferences V5
        public int themeUi;                 // 0 AtelierSombre, 1 StudioClair, 2 CarboneNeon, 3 Blueprint
        public string fondEcranOs = "obsidian";
        public string accentOs = "accent";
        public string presetRgb = "Cyber Menthe";
        public int etatVitre;               // 0 Claire, 1 Fumee, 2 Retiree
        // Experience & mises a jour automatiques (5.1) — defauts « false » compatibles avec toutes les sauvegardes V1-V5.0
        public bool sansIntro;              // faux par defaut : l'introduction cinematique se joue au lancement
        public bool sansVerifMajAuto;       // faux par defaut : recherche de mise a jour GitHub au lancement
        public string versionIgnoree = "";  // tag de version ignore par le joueur (ex. "5.2.0")
        public string derniereVersionVue = ""; // derniere version dont l'ecran Nouveautes a ete vu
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
            // Progression V5 (listes optionnelles pour compatibilite V4)
            public List<NoteSauvee> notesCommandes = new List<NoteSauvee>();    // etoiles (0-3) par commande client
            public List<NoteSauvee> scoresCommandes = new List<NoteSauvee>();   // meilleure note (0-100) par commande client
            public List<string> appsOsVues = new List<string>();
            public List<string> presetsVus = new List<string>();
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
            profils = FichierJeu.Lire<ListeProfils>(CheminProfils, p =>
                p.noms != null && p.noms.Count > 0 && p.fichiers != null && p.fichiers.Count == p.noms.Count &&
                new HashSet<string>(p.fichiers, StringComparer.OrdinalIgnoreCase).Count == p.fichiers.Count &&
                p.fichiers.TrueForAll(n => n == "configurations.json" ||
                    (n != null && System.Text.RegularExpressions.Regex.IsMatch(n, @"\Aprofil-[0-9]+\.json\z"))));
            if (profils == null || profils.noms == null || profils.noms.Count == 0 || profils.fichiers == null || profils.fichiers.Count != profils.noms.Count)
                profils = new ListeProfils { courant = "Joueur", noms = new List<string> { "Joueur" }, fichiers = new List<string> { "configurations.json" } };
            if (!profils.noms.Contains(profils.courant)) profils.courant = profils.noms[0];
            // Les fichiers d'avant la version 3 n'ont pas d'apparence : chacun recoit un embleme et une couleur.
            if (profils.emblemes == null) profils.emblemes = new List<string>();
            if (profils.couleurs == null) profils.couleurs = new List<int>();
            if (profils.specialites == null) profils.specialites = new List<string>();
            if (profils.datesCreation == null) profils.datesCreation = new List<string>();
            while (profils.emblemes.Count < profils.noms.Count) profils.emblemes.Add(Pictos.Emblemes[profils.emblemes.Count % Pictos.Emblemes.Length]);
            while (profils.couleurs.Count < profils.noms.Count) profils.couleurs.Add(profils.couleurs.Count % CouleursProfil.Length);
            while (profils.specialites.Count < profils.noms.Count) profils.specialites.Add(Specialites[0]);
            while (profils.datesCreation.Count < profils.noms.Count) profils.datesCreation.Add(DateTime.Now.ToString("dd/MM/yyyy"));
        }

        public static readonly Color[] CouleursProfil = { Palette.Accent, Palette.Valide, Palette.Or, Palette.Erreur, new Color(0.65f, 0.52f, 1f), new Color(1f, 0.55f, 0.82f) };

        public static readonly string[] Specialites =
        {
            "Gaming 4K & Esport",
            "IA Locale & Calcul",
            "Création 3D & Montage",
            "Silence & Minimalisme",
        };

        public static string Specialite(string profil)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(profil);
            return i >= 0 && i < profils.specialites.Count && !string.IsNullOrEmpty(profils.specialites[i])
                ? profils.specialites[i] : Specialites[0];
        }

        public static string DateCreation(string profil)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(profil);
            return i >= 0 && i < profils.datesCreation.Count && !string.IsNullOrEmpty(profils.datesCreation[i])
                ? profils.datesCreation[i] : DateTime.Now.ToString("dd/MM/yyyy");
        }

        public static void DefinirSpecialite(string profil, string specialite)
        {
            ChargerProfils();
            int i = profils.noms.IndexOf(profil);
            if (i < 0 || string.IsNullOrWhiteSpace(specialite)) return;
            profils.specialites[i] = specialite.Trim();
            EcrireProfils();
        }

        // Vrai a la toute premiere ouverture du jeu (aucun compte cree ni aucune progression existante).
        public static bool CompteACreer
        {
            get
            {
                ChargerProfils();
                if (profils.compteConfigure) return false;
                // Un joueur historique V1-V5.0 avec deja un profil personnalise ou de la progression ne doit pas etre bloque.
                if (profils.noms.Count > 1 || profils.courant != "Joueur") return false;
                if (MontageEnCours || donnees.configurations.Count > 0 || TotalEtoiles > 0
                    || donnees.succes.Count > 0 || donnees.stats.xpCarriere > 0 || donnees.reglages.tutorielVu)
                    return false;
                return true;
            }
        }

        public static bool EstNouveautesAAfficher(string versionActuelle)
        {
            if (string.IsNullOrWhiteSpace(versionActuelle) || CompteACreer) return false;
            return !string.Equals(donnees.reglages.derniereVersionVue, versionActuelle.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public static void MarquerNouveautesVues(string versionActuelle)
        {
            if (string.IsNullOrWhiteSpace(versionActuelle)) return;
            if (string.Equals(donnees.reglages.derniereVersionVue, versionActuelle.Trim(), StringComparison.OrdinalIgnoreCase)) return;
            donnees.reglages.derniereVersionVue = versionActuelle.Trim();
            Ecrire();
        }

        // Configure le compte principal a la premiere ouverture (remplace le slot anonyme « Joueur » sans doublon).
        public static string ConfigurerCompteInitial(string nom, string embleme, int couleur, string specialite, string langue, ThemeUi theme, int paletteSons)
        {
            ChargerProfils();
            nom = (nom ?? "").Trim();
            if (nom.Length == 0) return Tr.T("Choisis un pseudo pour ton profil d'Architecte.");
            if (nom.Length > 24) nom = nom.Substring(0, 24).Trim();
            int idx = Mathf.Max(0, profils.noms.IndexOf(profils.courant));
            for (int j = 0; j < profils.noms.Count; j++)
                if (j != idx && string.Equals(profils.noms[j], nom, StringComparison.OrdinalIgnoreCase))
                    return Tr.T("Ce profil existe déjà.");

            profils.noms[idx] = nom;
            profils.courant = nom;
            if (Pictos.Existe(embleme)) profils.emblemes[idx] = embleme;
            profils.couleurs[idx] = Mathf.Clamp(couleur, 0, CouleursProfil.Length - 1);
            profils.specialites[idx] = string.IsNullOrWhiteSpace(specialite) ? Specialites[0] : specialite.Trim();
            profils.datesCreation[idx] = DateTime.Now.ToString("dd/MM/yyyy");
            profils.compteConfigure = true;
            EcrireProfils();

            if (!string.IsNullOrEmpty(langue)) donnees.reglages.langue = langue == "en" ? "en" : "fr";
            donnees.reglages.themeUi = Mathf.Clamp((int)theme, 0, 3);
            if (paletteSons >= 0 && paletteSons < Sons.Codes.Length)
                donnees.reglages.ambianceSons = Sons.Codes[paletteSons];
            donnees.reglages.derniereVersionVue = Application.version;
            donnees.stats.sessionsJouees = Mathf.Max(1, donnees.stats.sessionsJouees);
            Ecrire();
            return null;
        }

        public static void IgnorerCreationCompte()
        {
            ChargerProfils();
            profils.compteConfigure = true;
            EcrireProfils();
            donnees.reglages.derniereVersionVue = Application.version;
            donnees.stats.sessionsJouees = Mathf.Max(1, donnees.stats.sessionsJouees);
            Ecrire();
        }

        public static string RenommerProfil(string ancienNom, string nouveauNom)
        {
            ChargerProfils();
            nouveauNom = (nouveauNom ?? "").Trim();
            if (nouveauNom.Length == 0) return Tr.T("Donne un nom au profil.");
            if (nouveauNom.Length > 24) nouveauNom = nouveauNom.Substring(0, 24).Trim();
            int idx = profils.noms.IndexOf(ancienNom);
            if (idx < 0) return Tr.T("Profil introuvable.");
            for (int j = 0; j < profils.noms.Count; j++)
                if (j != idx && string.Equals(profils.noms[j], nouveauNom, StringComparison.OrdinalIgnoreCase))
                    return Tr.T("Ce profil existe déjà.");
            profils.noms[idx] = nouveauNom;
            if (profils.courant == ancienNom) profils.courant = nouveauNom;
            profils.compteConfigure = true;
            EcrireProfils();
            return null;
        }

        public static void EnregistrerSession(int secondesAjoutees = 0, bool nouvelleSession = false)
        {
            bool change = false;
            if (nouvelleSession) { donnees.stats.sessionsJouees++; change = true; }
            if (secondesAjoutees > 0) { donnees.stats.tempsJeuSecondes += secondesAjoutees; change = true; }
            if (change) Ecrire();
        }

        public static string TempsJeuFormate(int secondesSupplementaires = 0)
        {
            int total = Mathf.Max(0, donnees.stats.tempsJeuSecondes + secondesSupplementaires);
            int mins = total / 60;
            if (mins < 1) return Tr.T("< 1 min");
            int heures = mins / 60;
            int resteMin = mins % 60;
            if (heures == 0) return Tr.T("{0} min", resteMin);
            return Tr.T("{0} h {1:00} min", heures, resteMin);
        }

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
            if (EcritureSuspendue) return;
            try { FichierJeu.Ecrire(CheminProfils, profils); }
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
            do fichier = "profil-" + n++ + ".json"; while (profils.fichiers.Contains(fichier) || File.Exists(Path.Combine(Dossier, fichier)) || File.Exists(Path.Combine(Dossier, fichier + ".bak")));
            string langue = donnees.reglages.langue;
            Ecrire();
            profils.noms.Add(nom);
            profils.fichiers.Add(fichier);
            profils.emblemes.Add(Pictos.Existe(embleme) ? embleme : Pictos.Emblemes[(profils.noms.Count - 1) % Pictos.Emblemes.Length]);
            profils.couleurs.Add(couleur >= 0 ? Mathf.Clamp(couleur, 0, CouleursProfil.Length - 1) : (profils.noms.Count - 1) % CouleursProfil.Length);
            profils.specialites.Add(Specialites[0]);
            profils.datesCreation.Add(DateTime.Now.ToString("dd/MM/yyyy"));
            profils.compteConfigure = true;
            profils.courant = nom;
            EcrireProfils();
            donnees = new Fichier();
            donnees.reglages.langue = langue;
            donnees.reglages.derniereVersionVue = Application.version;
            donnees.stats.sessionsJouees = 1;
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
            try { if (!EcritureSuspendue) FichierJeu.Supprimer(Path.Combine(Dossier, profils.fichiers[i])); }
            catch (Exception e) { Debug.LogWarning("[PC Architecte] Fichier du profil non supprimé : " + e.Message); }
            profils.noms.RemoveAt(i);
            profils.fichiers.RemoveAt(i);
            profils.emblemes.RemoveAt(i);
            profils.couleurs.RemoveAt(i);
            if (i < profils.specialites.Count) profils.specialites.RemoveAt(i);
            if (i < profils.datesCreation.Count) profils.datesCreation.RemoveAt(i);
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
            donnees = FichierJeu.Lire<Fichier>(Chemin, f =>
                f.configurations != null || f.reglages != null || f.enCours != null) ?? new Fichier();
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
            if (donnees.notesCommandes == null) donnees.notesCommandes = new List<NoteSauvee>();
            if (donnees.scoresCommandes == null) donnees.scoresCommandes = new List<NoteSauvee>();
            if (donnees.appsOsVues == null) donnees.appsOsVues = new List<string>();
            if (donnees.presetsVus == null) donnees.presetsVus = new List<string>();
            if (string.IsNullOrEmpty(donnees.reglages.fondEcranOs)) donnees.reglages.fondEcranOs = "obsidian";
            if (string.IsNullOrEmpty(donnees.reglages.accentOs)) donnees.reglages.accentOs = "accent";
            if (string.IsNullOrEmpty(donnees.reglages.presetRgb)) donnees.reglages.presetRgb = "Cyber Menthe";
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
            var bios = new ReglagesBios
            {
                profilMemoire = !s.sansProfilMemoire, courbe = Mathf.Clamp(s.courbe, 0, 3), disqueDemarrage = Mathf.Clamp(s.disqueDemarrage, 0, 1), eco = s.eco,
                cpuOffsetMhz = s.cpuOffsetMhz, cpuUndervoltMv = s.cpuUndervoltMv,
                // Une sauvegarde V4 n'a pas ce champ : JsonUtility laisse 0, qui veut dire « usine » (100 %).
                gpuPowerLimitPct = s.gpuPowerLimitPct <= 0 ? 100 : s.gpuPowerLimitPct,
                gpuCoreOffsetMhz = s.gpuCoreOffsetMhz, gpuVramOffsetMhz = s.gpuVramOffsetMhz,
                courbeVentiloAgressive = s.courbeVentiloAgressive, modeRgbPreset = s.modeRgbPreset ?? ""
            };
            if (s.courbeVentilo != null && s.courbeVentilo.Count == 4) bios.courbeVentilo = s.courbeVentilo.ToArray();
            bios.Borner();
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
                sansProfilMemoire = !c.Bios.profilMemoire, courbe = c.Bios.courbe, disqueDemarrage = c.Bios.disqueDemarrage, eco = c.Bios.eco,
                cpuOffsetMhz = c.Bios.cpuOffsetMhz, cpuUndervoltMv = c.Bios.cpuUndervoltMv, gpuPowerLimitPct = c.Bios.gpuPowerLimitPct,
                gpuCoreOffsetMhz = c.Bios.gpuCoreOffsetMhz, gpuVramOffsetMhz = c.Bios.gpuVramOffsetMhz,
                courbeVentiloAgressive = c.Bios.courbeVentiloAgressive, modeRgbPreset = c.Bios.modeRgbPreset ?? "" };
            if (c.Bios.courbeVentilo != null && c.Bios.courbeVentilo.Length == 4) s.courbeVentilo = new List<int>(c.Bios.courbeVentilo);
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

        // ---- Progression V5 : Carriere, Examen d'Architecte, Bureau OS, Galerie Presets

        public static int XpCarriere => donnees.stats.xpCarriere;

        public static void AjouterXp(int xp)
        {
            if (xp <= 0) return;
            donnees.stats.xpCarriere += xp;
            Ecrire();
        }

        public static int EtoilesCommande(string id) => Note(donnees.notesCommandes, id);

        public static int ScoreCommande(string id) => Note(donnees.scoresCommandes, id);

        public static int CommandesReussies => donnees.notesCommandes.FindAll(n => n.valeur > 0).Count;

        public static IReadOnlyList<NoteSauvee> NotesCommandes => donnees.notesCommandes;

        public static void NoterCommande(string id, int etoiles, int scorePct, int xpGagne)
        {
            if (string.IsNullOrEmpty(id)) return;
            int avant = EtoilesCommande(id);
            bool change = false;
            if (etoiles > avant)
            {
                var n = donnees.notesCommandes.Find(x => x.id == id);
                if (n == null) donnees.notesCommandes.Add(new NoteSauvee { id = id, valeur = etoiles });
                else n.valeur = etoiles;
                change = true;
            }
            if (scorePct > ScoreCommande(id))
            {
                var sc = donnees.scoresCommandes.Find(x => x.id == id);
                if (sc == null) donnees.scoresCommandes.Add(new NoteSauvee { id = id, valeur = scorePct });
                else sc.valeur = scorePct;
                change = true;
            }
            if (etoiles > 0 && avant == 0)
            {
                donnees.stats.commandesReussies = CommandesReussies;
                change = true;
            }
            if (xpGagne > 0)
            {
                donnees.stats.xpCarriere += xpGagne;
                change = true;
            }
            if (change) Ecrire();
        }

        public static int MeilleurExamen => donnees.stats.meilleurExamen;

        public static void NoterExamen(int bonnes)
        {
            if (bonnes <= donnees.stats.meilleurExamen) return;
            donnees.stats.meilleurExamen = bonnes;
            Ecrire();
        }

        public static int MarquerAppOsVue(string id) => Marquer(donnees.appsOsVues, id);

        public static int NombreAppsOsVues => donnees.appsOsVues.Count;

        public static int MarquerPresetVu(string id) => Marquer(donnees.presetsVus, id);

        public static int NombrePresetsVus => donnees.presetsVus.Count;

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
                FichierJeu.Ecrire(Chemin, donnees);
            }
            catch (Exception e)
            {
                Debug.LogError("[PC Architecte] Impossible d'écrire les sauvegardes : " + e.Message);
            }
        }
    }
}
