// Installateur & module de mise a jour automatique de PC Architecte :
// un seul .exe qui contient le jeu (ressource « jeu.zip »).
// Il installe pour l'utilisateur courant, sans droits d'administrateur :
//   - le jeu dans %LOCALAPPDATA%\Programs\PC Architecte (ou le dossier courant en mode /maj),
//   - un raccourci sur le bureau et dans le menu Demarrer,
//   - une entree dans Parametres > Applications pour le desinstaller (desinstaller.ps1).
// Modes CLI :
//   /essai                   : deploie uniquement les fichiers sans fenetre ni raccourcis
//   /cible "<dossier>"       : dossier de destination
//   /maj                     : mise a jour automatique sans confirmation (affiche une petite fenetre de progression)
//   /pid <numero>            : attend proprement la fermeture du processus PC Architecte avant de remplacer les fichiers
//   /relancer                : relance PC Architecte.exe automatiquement a la fin de l'installation
// Compile par creer_installateur.ps1 avec le compilateur C# fourni par Windows (.NET Framework 4) :
// il ne connait que le C# 5, donc pas de « => » pour les fonctions ni de chaines $"...".
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Installateur
{
    const string Nom = "PC Architecte";
    const string Cle = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PCArchitecte";

    [STAThread]
    static int Main(string[] arguments)
    {
        string defaut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Nom);
        string cible = defaut;
        bool essai = false;
        bool modeMaj = false;
        bool relancer = false;
        int pidAttente = 0;

        for (int i = 0; i < arguments.Length; i++)
        {
            string a = arguments[i];
            if (a == "/essai" || a == "-essai") essai = true;
            else if (a == "/maj" || a == "-maj") modeMaj = true;
            else if (a == "/relancer" || a == "-relancer") relancer = true;
            else if ((a == "/cible" || a == "-cible") && i + 1 < arguments.Length) cible = arguments[++i];
            else if ((a == "/pid" || a == "-pid") && i + 1 < arguments.Length) int.TryParse(arguments[++i], out pidAttente);
        }

        string version = Lire("version.txt").Trim();
        Application.EnableVisualStyles();

        if (!essai && !modeMaj && MessageBox.Show("Installer " + Nom + " " + version + " ?\n\nLe jeu sera installé pour ton compte Windows, dans :\n" + cible,
                Nom, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return 0;

        Form attente = null;
        Label etiquette = null;
        try
        {
            if (!essai)
            {
                attente = new Form
                {
                    Text = modeMaj ? Nom + " — Mise à jour " + version : Nom,
                    Width = 440,
                    Height = 132,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    StartPosition = FormStartPosition.CenterScreen,
                    ControlBox = false,
                    Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location)
                };
                etiquette = new Label
                {
                    Text = modeMaj ? "Fermeture de la version précédente..." : "Installation de " + Nom + " " + version + " en cours...",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                attente.Controls.Add(etiquette);
                attente.Show();
                Application.DoEvents();
            }

            if (modeMaj || pidAttente > 0)
            {
                AttendreFermetureJeu(pidAttente, 20000);
            }

            if (Process.GetProcessesByName(Nom).Length > 0)
            {
                if (attente != null) attente.Close();
                Dire(essai, Nom + " est encore ouvert. Ferme-le, puis relance l'installation.", MessageBoxIcon.Warning);
                return 1;
            }

            if (etiquette != null)
            {
                etiquette.Text = modeMaj ? "Mise à jour vers " + Nom + " " + version + " en cours..." : "Installation de " + Nom + " " + version + " en cours...";
                Application.DoEvents();
            }

            cible = Path.GetFullPath(cible);
            bool estInstallationStandard = string.Equals(cible.TrimEnd('\\'), Path.GetFullPath(defaut).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                || File.Exists(Path.Combine(cible, "desinstaller.ps1"));

            InstallerFichiers(cible, modeMaj);
            string exe = Path.Combine(cible, Nom + ".exe");

            if (!essai && (!modeMaj || estInstallationStandard))
            {
                foreach (var dossier in new[] { Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) })
                    Raccourci(Path.Combine(dossier, Nom + ".lnk"), exe, cible);
                Inscrire(cible, exe, version);
            }

            if (attente != null) attente.Close();
            if (essai) { Console.WriteLine("Installé dans " + cible); return 0; }

            if (modeMaj || relancer)
            {
                LancerJeu(exe, cible);
                return 0;
            }

            if (MessageBox.Show(Nom + " " + version + " est installé.\n\nUn raccourci est sur le bureau et dans le menu Démarrer.\n\nLancer le jeu maintenant ?",
                    Nom, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                LancerJeu(exe, cible);
            return 0;
        }
        catch (Exception e)
        {
            if (attente != null) attente.Close();
            Dire(essai, "L'installation n'a pas abouti : " + e.Message, MessageBoxIcon.Error);
            return 1;
        }
    }

    static void LancerJeu(string exe, string dossier)
    {
        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = dossier, UseShellExecute = true });
    }

    static void AttendreFermetureJeu(int pid, int maxMs)
    {
        var chrono = Stopwatch.StartNew();
        if (pid > 0)
        {
            try
            {
                var p = Process.GetProcessById(pid);
                while (!p.HasExited && chrono.ElapsedMilliseconds < maxMs)
                {
                    Application.DoEvents();
                    Thread.Sleep(150);
                }
            }
            catch { }
        }
        while (Process.GetProcessesByName(Nom).Length > 0 && chrono.ElapsedMilliseconds < maxMs)
        {
            Application.DoEvents();
            Thread.Sleep(150);
        }
        // Courte marge pour que Windows libere les verrous DLL/EXE.
        Thread.Sleep(300);
    }

    // Une mise à jour ne touche qu'aux fichiers livrés. Les documents et sauvegardes du joueur restent en place.
    static void InstallerFichiers(string cible, bool autoriserPortable)
    {
        string exe = Path.Combine(cible, Nom + ".exe");
        bool existeDeja = Directory.Exists(cible) && Directory.GetFileSystemEntries(cible).Length != 0;
        bool dossierJeuValide = File.Exists(exe) && File.Exists(Path.Combine(cible, "UnityPlayer.dll"))
            && (autoriserPortable || File.Exists(Path.Combine(cible, "desinstaller.ps1")));

        if (Directory.GetParent(cible) == null || (Directory.Exists(cible) &&
            ((File.GetAttributes(cible) & FileAttributes.ReparsePoint) != 0 || (existeDeja && !dossierJeuValide))))
            throw new IOException("Choisis un dossier vide ou celui de PC Architecte.");

        string temporaire = Path.Combine(Path.GetTempPath(), "pcarchitecte-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaire);
        string source = Path.Combine(temporaire, "jeu");
        string archive = Path.Combine(temporaire, "jeu.zip");
        var copies = new System.Collections.Generic.List<string>();
        var originaux = new System.Collections.Generic.Dictionary<string, string>();
        bool conserver = false;
        try
        {
            using (var flux = Ressource("jeu.zip"))
            using (var fichier = File.Open(archive, FileMode.CreateNew, FileAccess.Write)) flux.CopyTo(fichier);
            ZipFile.ExtractToDirectory(archive, source);
            if (!File.Exists(Path.Combine(source, Nom + ".exe")) || !File.Exists(Path.Combine(source, "UnityPlayer.dll")))
                throw new IOException("Archive du jeu incomplète.");
            File.WriteAllText(Path.Combine(source, "desinstaller.ps1"), Lire("desinstaller.ps1"), new System.Text.UTF8Encoding(true));
            var fichiers = new System.Collections.Generic.List<string>();
            foreach (string f in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                fichiers.Add(f.Substring(source.Length + 1));
            fichiers.Add("fichiers-pc-architecte.txt");
            File.WriteAllLines(Path.Combine(source, "fichiers-pc-architecte.txt"), fichiers, System.Text.Encoding.UTF8);
            Directory.CreateDirectory(cible);
            foreach (string relatif in fichiers)
            {
                string dest = Path.Combine(cible, relatif);
                string dossier = Path.GetDirectoryName(dest);
                for (var d = new DirectoryInfo(dossier); d != null && d.FullName != cible; d = d.Parent)
                    if (d.Exists && (d.Attributes & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Un lien se trouve dans le dossier du jeu.");
                Directory.CreateDirectory(dossier);
                if (File.Exists(dest))
                {
                    if ((File.GetAttributes(dest) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Le fichier est un lien.");
                    string avant = Path.Combine(temporaire, Guid.NewGuid().ToString("N"));
                    File.Copy(dest, avant);
                    originaux.Add(dest, avant);
                }
                copies.Add(dest);
                File.Copy(Path.Combine(source, relatif), dest, true);
            }
        }
        catch
        {
            try
            {
                foreach (string f in copies)
                {
                    string avant;
                    if (originaux.TryGetValue(f, out avant)) File.Copy(avant, f, true);
                    else if (File.Exists(f)) File.Delete(f);
                }
            }
            catch (Exception e)
            {
                conserver = true;
                throw new IOException("Fichiers de récupération dans " + temporaire, e);
            }
            throw;
        }
        finally
        {
            if (!conserver && Directory.Exists(temporaire)) Directory.Delete(temporaire, true);
        }
    }

    static void Dire(bool essai, string texte, MessageBoxIcon icone)
    {
        if (essai) Console.WriteLine(texte);
        else MessageBox.Show(texte, Nom, MessageBoxButtons.OK, icone);
    }

    static Stream Ressource(string nom)
    {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(nom);
    }

    static string Lire(string nom)
    {
        using (var lecteur = new StreamReader(Ressource(nom), System.Text.Encoding.UTF8)) return lecteur.ReadToEnd();
    }

    // Raccourci Windows (.lnk) par l'objet WScript.Shell.
    static void Raccourci(string chemin, string exe, string dossier)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(type);
        object lien = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { chemin });
        var t = lien.GetType();
        t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lien, new object[] { exe });
        t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lien, new object[] { dossier });
        t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lien, new object[] { exe + ",0" });
        t.InvokeMember("Description", BindingFlags.SetProperty, null, lien, new object[] { "Comprendre et monter un ordinateur de 2026" });
        t.InvokeMember("Save", BindingFlags.InvokeMethod, null, lien, null);
    }

    // Entree « Applications installees », pour l'utilisateur courant seulement.
    static void Inscrire(string cible, string exe, string version)
    {
        string desinstaller = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(cible, "desinstaller.ps1") + "\"";
        long octets = 0;
        foreach (var f in Directory.GetFiles(cible, "*", SearchOption.AllDirectories)) octets += new FileInfo(f).Length;
        using (var cle = Registry.CurrentUser.CreateSubKey(Cle))
        {
            cle.SetValue("DisplayName", Nom);
            cle.SetValue("DisplayVersion", version);
            cle.SetValue("Publisher", Nom);
            cle.SetValue("DisplayIcon", exe + ",0");
            cle.SetValue("InstallLocation", cible);
            cle.SetValue("UninstallString", desinstaller);
            cle.SetValue("QuietUninstallString", desinstaller + " -Silencieux");
            cle.SetValue("EstimatedSize", (int)(octets / 1024), RegistryValueKind.DWord);
            cle.SetValue("NoModify", 1, RegistryValueKind.DWord);
            cle.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }
}
