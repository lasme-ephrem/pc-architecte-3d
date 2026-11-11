// Installateur de PC Architecte : un seul .exe qui contient le jeu (ressource « jeu.zip »).
// Il installe pour l'utilisateur courant, sans droits d'administrateur :
//   - le jeu dans %LOCALAPPDATA%\Programs\PC Architecte,
//   - un raccourci sur le bureau et dans le menu Demarrer,
//   - une entree dans Parametres > Applications pour le desinstaller (desinstaller.ps1).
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
        string cible = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Nom);
        bool essai = false;
        for (int i = 0; i < arguments.Length; i++)
        {
            if (arguments[i] == "/essai" || arguments[i] == "-essai") essai = true;                       // fichiers seulement, sans fenetre
            if ((arguments[i] == "/cible" || arguments[i] == "-cible") && i + 1 < arguments.Length) cible = arguments[++i];
        }
        string version = Lire("version.txt").Trim();
        Application.EnableVisualStyles();

        if (!essai && MessageBox.Show("Installer " + Nom + " " + version + " ?\n\nLe jeu sera installé pour ton compte Windows, dans :\n" + cible,
                Nom, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return 0;
        if (Process.GetProcessesByName(Nom).Length > 0)
        {
            Dire(essai, Nom + " est ouvert. Ferme-le, puis relance l'installation.", MessageBoxIcon.Warning);
            return 1;
        }

        Form attente = null;
        try
        {
            if (!essai)
            {
                attente = new Form { Text = Nom, Width = 420, Height = 120, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterScreen,
                    ControlBox = false, Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location) };
                attente.Controls.Add(new Label { Text = "Installation en cours...", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
                attente.Show();
                Application.DoEvents();
            }

            if (Directory.Exists(cible)) Directory.Delete(cible, true);
            Directory.CreateDirectory(cible);
            string archive = Path.Combine(Path.GetTempPath(), "pcarchitecte-" + Guid.NewGuid().ToString("N") + ".zip");
            using (var flux = Ressource("jeu.zip"))
            using (var fichier = File.Create(archive)) flux.CopyTo(fichier);
            ZipFile.ExtractToDirectory(archive, cible);
            File.Delete(archive);
            File.WriteAllText(Path.Combine(cible, "desinstaller.ps1"), Lire("desinstaller.ps1"), new System.Text.UTF8Encoding(true));
            string exe = Path.Combine(cible, Nom + ".exe");
            if (!File.Exists(exe)) throw new Exception("le jeu n'a pas été trouvé après la copie.");

            if (!essai)
            {
                foreach (var dossier in new[] { Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) })
                    Raccourci(Path.Combine(dossier, Nom + ".lnk"), exe, cible);
                Inscrire(cible, exe, version);
            }
            if (attente != null) attente.Close();
            if (essai) { Console.WriteLine("Installé dans " + cible); return 0; }

            if (MessageBox.Show(Nom + " " + version + " est installé.\n\nUn raccourci est sur le bureau et dans le menu Démarrer.\n\nLancer le jeu maintenant ?",
                    Nom, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = cible });
            return 0;
        }
        catch (Exception e)
        {
            if (attente != null) attente.Close();
            Dire(essai, "L'installation n'a pas abouti : " + e.Message, MessageBoxIcon.Error);
            return 1;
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
