using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace PCArchitecte
{
    public enum EtatMaj
    {
        Inactif,
        Verification,
        AJour,
        Disponible,
        Telechargement,
        VerificationIntegrite,
        PretAInstaller,
        Erreur
    }

    public class InfoMiseAJour
    {
        public string tag;
        public string version;
        public string titre;
        public string notes;
        public string urlPage;
        public string urlInstallateur;
        public string nomFichierInstallateur;
        public long tailleOctets;
        public string urlSha256;
        public string sha256Attendu;
        public string datePublication;
    }

    // Gestionnaire de mises a jour automatiques via GitHub Releases (lasme-ephrem/pc-architecte-3d).
    // - Verifie en arriere-plan (non bloquant, hors-ligne silencieux) si une version plus recente existe.
    // - Telecharge l'installateur Windows avec progression live et controle SHA-256 optionnel.
    // - Lance l'installateur en mode mise a jour (/maj /pid /cible /relancer) puis ferme proprement le jeu
    //   pour qu'il redemarre automatiquement sur la nouvelle version sans toucher aux sauvegardes.
    public class MiseAJour : MonoBehaviour
    {
        public const string DepotGithub = "lasme-ephrem/pc-architecte-3d";
        public const string UrlApiDerniere = "https://api.github.com/repos/" + DepotGithub + "/releases/latest";
        public const string UrlReleases = "https://github.com/" + DepotGithub + "/releases";

        public EtatMaj Etat { get; private set; } = EtatMaj.Inactif;
        public InfoMiseAJour Info { get; private set; }
        public string MessageErreur { get; private set; }
        public float Progression { get; private set; }
        public long OctetsTelecharges { get; private set; }
        public DateTime? DerniereVerification { get; private set; }
        public string CheminTelecharge { get; private set; }

        public bool MajDisponible => Etat == EtatMaj.Disponible && Info != null && ComparerVersions(Info.version, Application.version) > 0;
        public bool MajDisponibleNonIgnoree => MajDisponible && !string.Equals(Sauvegardes.Reglages.versionIgnoree, Info.version, StringComparison.OrdinalIgnoreCase);
        public bool EnCours => Etat == EtatMaj.Verification || Etat == EtatMaj.Telechargement || Etat == EtatMaj.VerificationIntegrite;

        public event Action Change;
        public event Action<InfoMiseAJour> NouvelleVersionDetectee;

        Coroutine tache;
        string derniereVersionNotifiee;

        // ------------------------------------------------------------ API publique

        public void Verifier(bool silencieuse = false)
        {
            if (EnCours) return;
            if (tache != null) StopCoroutine(tache);
            tache = StartCoroutine(VerifierCoroutine(silencieuse));
        }

        public void TelechargerEtInstaller()
        {
            if (Info == null || string.IsNullOrEmpty(Info.urlInstallateur))
            {
                OuvrirPageRelease();
                return;
            }
            if (!UrlTelechargementAutorisee(Info.urlInstallateur))
            {
                Etat = EtatMaj.Erreur;
                MessageErreur = Tr.T("Adresse de téléchargement non autorisée.");
                Change?.Invoke();
                return;
            }
            if (EnCours) return;
            if (tache != null) StopCoroutine(tache);
            tache = StartCoroutine(TelechargerCoroutine());
        }

        public void IgnorerVersionActuelle()
        {
            if (Info == null || string.IsNullOrEmpty(Info.version)) return;
            Sauvegardes.Reglages.versionIgnoree = Info.version;
            Sauvegardes.EnregistrerReglages();
            Change?.Invoke();
        }

        public void OuvrirPageRelease()
        {
            string url = Info != null && !string.IsNullOrEmpty(Info.urlPage) ? Info.urlPage : UrlReleases;
            Application.OpenURL(url);
        }

        public string LancerInstallation()
        {
            if (string.IsNullOrEmpty(CheminTelecharge) || !File.Exists(CheminTelecharge))
                return Tr.T("Fichier de mise à jour introuvable.");

            if (Application.isEditor)
            {
                // Dans l'editeur Unity, on ne ferme pas l'editeur : on ouvre simplement le dossier de l'installateur telecharge.
                Application.OpenURL("file:///" + Path.GetDirectoryName(CheminTelecharge).Replace('\\', '/'));
                return Tr.T("Installateur téléchargé (mode Éditeur : lancement manuel depuis le dossier ouvert).");
            }

            try
            {
                int pid = Process.GetCurrentProcess().Id;
                string dossier = DossierInstallationCourant();
                var args = new StringBuilder();
                args.Append("/maj /pid ").Append(pid).Append(" /relancer");
                if (!string.IsNullOrEmpty(dossier))
                    args.Append(" /cible \"").Append(dossier.TrimEnd('\\')).Append('"');

                Process.Start(new ProcessStartInfo
                {
                    FileName = CheminTelecharge,
                    Arguments = args.ToString(),
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(CheminTelecharge)
                });
                Application.Quit();
                return null;
            }
            catch (Exception e)
            {
                Etat = EtatMaj.Erreur;
                MessageErreur = Tr.T("Impossible de lancer l'installateur : {0}", e.Message);
                Change?.Invoke();
                return MessageErreur;
            }
        }

        // ------------------------------------------------------------ Coroutines reseau

        IEnumerator VerifierCoroutine(bool silencieuse)
        {
            Etat = EtatMaj.Verification;
            MessageErreur = null;
            Change?.Invoke();

            using (var req = UnityWebRequest.Get(UrlApiDerniere))
            {
                req.timeout = 10;
                req.SetRequestHeader("User-Agent", "PC-Architecte/" + Application.version);
                req.SetRequestHeader("Accept", "application/vnd.github+json");
                yield return req.SendWebRequest();

                DerniereVerification = DateTime.Now;
                if (req.responseCode == 404)
                {
                    Info = null;
                    Etat = EtatMaj.AJour;
                    tache = null;
                    Change?.Invoke();
                    yield break;
                }

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Etat = silencieuse ? EtatMaj.Inactif : EtatMaj.Erreur;
                    MessageErreur = silencieuse ? null : Tr.T("Serveur GitHub inaccessible ({0}). Vérifie ta connexion.", req.error);
                    tache = null;
                    Change?.Invoke();
                    yield break;
                }

                var analyse = AnalyserReponseRelease(req.downloadHandler.text);
                if (analyse == null || string.IsNullOrEmpty(analyse.version))
                {
                    Etat = silencieuse ? EtatMaj.Inactif : EtatMaj.Erreur;
                    MessageErreur = silencieuse ? null : Tr.T("Réponse de mise à jour illisible.");
                    tache = null;
                    Change?.Invoke();
                    yield break;
                }

                Info = analyse;
                if (ComparerVersions(Info.version, Application.version) > 0)
                {
                    Etat = EtatMaj.Disponible;
                    Change?.Invoke();
                    if (MajDisponibleNonIgnoree && !string.Equals(derniereVersionNotifiee, Info.version, StringComparison.OrdinalIgnoreCase))
                    {
                        derniereVersionNotifiee = Info.version;
                        NouvelleVersionDetectee?.Invoke(Info);
                    }
                }
                else
                {
                    Etat = EtatMaj.AJour;
                    Change?.Invoke();
                }
            }
            tache = null;
        }

        IEnumerator TelechargerCoroutine()
        {
            Etat = EtatMaj.Telechargement;
            MessageErreur = null;
            Progression = 0f;
            OctetsTelecharges = 0;
            Change?.Invoke();

            string dossierTemp = Path.Combine(Path.GetTempPath(), "PCArchitecte-Update");
            try { Directory.CreateDirectory(dossierTemp); }
            catch (Exception e)
            {
                Etat = EtatMaj.Erreur;
                MessageErreur = Tr.T("Dossier temporaire inaccessible : {0}", e.Message);
                tache = null;
                Change?.Invoke();
                yield break;
            }

            string nomPropre = "Installer-PC-Architecte-" + Regex.Replace(Info.version, @"[^0-9A-Za-z.\-_]", "") + ".exe";
            string destination = Path.Combine(dossierTemp, nomPropre);
            try { if (File.Exists(destination)) File.Delete(destination); } catch { }

            using (var req = new UnityWebRequest(Info.urlInstallateur, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(destination) { removeFileOnAbort = true };
                req.timeout = 300;
                req.SetRequestHeader("User-Agent", "PC-Architecte/" + Application.version);
                var op = req.SendWebRequest();
                float dernierSignal = -1f;
                while (!op.isDone)
                {
                    Progression = Mathf.Clamp01(req.downloadProgress);
                    OctetsTelecharges = (long)req.downloadedBytes;
                    if (Time.unscaledTime - dernierSignal > 0.12f)
                    {
                        dernierSignal = Time.unscaledTime;
                        Change?.Invoke();
                    }
                    yield return null;
                }

                if (req.result != UnityWebRequest.Result.Success || !File.Exists(destination))
                {
                    Etat = EtatMaj.Erreur;
                    MessageErreur = Tr.T("Échec du téléchargement : {0}", req.error);
                    tache = null;
                    Change?.Invoke();
                    yield break;
                }
                Progression = 1f;
                OctetsTelecharges = new FileInfo(destination).Length;
            }

            // Verification d'integrite SHA-256 si un fichier .sha256 ou une empreinte dans les notes est disponible
            string attendu = Info.sha256Attendu;
            if (string.IsNullOrEmpty(attendu) && !string.IsNullOrEmpty(Info.urlSha256) && UrlTelechargementAutorisee(Info.urlSha256))
            {
                Etat = EtatMaj.VerificationIntegrite;
                Change?.Invoke();
                using (var reqHash = UnityWebRequest.Get(Info.urlSha256))
                {
                    reqHash.timeout = 10;
                    reqHash.SetRequestHeader("User-Agent", "PC-Architecte/" + Application.version);
                    yield return reqHash.SendWebRequest();
                    if (reqHash.result == UnityWebRequest.Result.Success)
                        attendu = ExtraireSha256Texte(reqHash.downloadHandler.text);
                }
            }

            if (!string.IsNullOrEmpty(attendu))
            {
                Etat = EtatMaj.VerificationIntegrite;
                Change?.Invoke();
                string calcule = CalculerSha256Fichier(destination);
                if (!string.Equals(calcule, attendu, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(destination); } catch { }
                    Etat = EtatMaj.Erreur;
                    MessageErreur = Tr.T("Contrôle d'intégrité SHA-256 invalide : téléchargement annulé par sécurité.");
                    tache = null;
                    Change?.Invoke();
                    yield break;
                }
            }

            CheminTelecharge = destination;
            Etat = EtatMaj.PretAInstaller;
            tache = null;
            Change?.Invoke();

            // Lancement immediat sur Windows installe / portable
            if (!Application.isEditor)
                LancerInstallation();
        }

        // ------------------------------------------------------------ Methodes pures & testables

        [Serializable]
        class GithubAssetDto
        {
            public string name;
            public string browser_download_url;
            public long size;
        }

        [Serializable]
        class GithubReleaseDto
        {
            public string tag_name;
            public string name;
            public string body;
            public string html_url;
            public string published_at;
            public GithubAssetDto[] assets;
        }

        public static string NormaliserVersion(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return "";
            string s = v.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int tiret = s.IndexOf('-');
            if (tiret >= 0) s = s.Substring(0, tiret);
            return s.Trim();
        }

        // Compare deux versions SemVer (ex. "v5.1.0" vs "5.0.0") : >0 si a > b, <0 si a < b, 0 si egales.
        public static int ComparerVersions(string a, string b)
        {
            int[] pa = DecouperVersion(NormaliserVersion(a));
            int[] pb = DecouperVersion(NormaliserVersion(b));
            for (int i = 0; i < 3; i++)
            {
                if (pa[i] != pb[i]) return pa[i] > pb[i] ? 1 : -1;
            }
            return 0;
        }

        static int[] DecouperVersion(string v)
        {
            var r = new int[3];
            if (string.IsNullOrEmpty(v)) return r;
            var parts = v.Split('.');
            for (int i = 0; i < Math.Min(3, parts.Length); i++)
            {
                var m = Regex.Match(parts[i], @"\d+");
                if (m.Success) int.TryParse(m.Value, out r[i]);
            }
            return r;
        }

        public static bool UrlTelechargementAutorisee(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
            if (!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
            string host = uri.Host.ToLowerInvariant();
            if (host == "github.com")
                return uri.AbsolutePath.StartsWith("/" + DepotGithub + "/", StringComparison.OrdinalIgnoreCase);
            return host == "objects.githubusercontent.com"
                || host == "release-assets.githubusercontent.com"
                || host.EndsWith(".githubusercontent.com", StringComparison.Ordinal);
        }

        public static string ExtraireSha256Texte(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return null;
            var m = Regex.Match(texte, @"\b[0-9a-fA-F]{64}\b");
            return m.Success ? m.Value.ToLowerInvariant() : null;
        }

        public static InfoMiseAJour AnalyserReponseRelease(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var dto = JsonUtility.FromJson<GithubReleaseDto>(json);
                if (dto == null || string.IsNullOrWhiteSpace(dto.tag_name)) return null;
                var info = new InfoMiseAJour
                {
                    tag = dto.tag_name.Trim(),
                    version = NormaliserVersion(dto.tag_name),
                    titre = string.IsNullOrWhiteSpace(dto.name) ? dto.tag_name.Trim() : dto.name.Trim(),
                    notes = (dto.body ?? "").Trim(),
                    urlPage = string.IsNullOrWhiteSpace(dto.html_url) ? UrlReleases : dto.html_url.Trim(),
                    datePublication = FormaterDateIso(dto.published_at),
                    sha256Attendu = ExtraireSha256Texte(dto.body)
                };
                if (dto.assets != null)
                {
                    foreach (var a in dto.assets)
                    {
                        if (a == null || string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.browser_download_url)) continue;
                        string n = a.name.ToLowerInvariant();
                        if (n.EndsWith(".exe") && (info.urlInstallateur == null || n.Contains("installer")))
                        {
                            info.urlInstallateur = a.browser_download_url.Trim();
                            info.nomFichierInstallateur = a.name.Trim();
                            info.tailleOctets = a.size;
                        }
                        else if (n.EndsWith(".sha256") || n.EndsWith(".sha256.txt"))
                        {
                            info.urlSha256 = a.browser_download_url.Trim();
                        }
                    }
                }
                return info;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MiseAJour] JSON invalide : " + e.Message);
                return null;
            }
        }

        public static string CalculerSha256Fichier(string chemin)
        {
            using (var sha = SHA256.Create())
            using (var flux = File.OpenRead(chemin))
            {
                var hash = sha.ComputeHash(flux);
                var sb = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static string FormaterTaille(long octets)
        {
            if (octets <= 0) return "";
            if (octets >= 1024L * 1024L) return string.Format("{0:0.0} Mo", octets / (1024f * 1024f));
            return string.Format("{0} Ko", Mathf.Max(1, (int)(octets / 1024L)));
        }

        static string FormaterDateIso(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return "";
            if (DateTime.TryParse(iso, out var dt)) return dt.ToString("dd/MM/yyyy");
            return iso.Length >= 10 ? iso.Substring(0, 10) : iso;
        }

        public static string DossierInstallationCourant()
        {
            if (Application.isEditor) return null;
            try
            {
                // Application.dataPath = ".../PC Architecte/PC Architecte_Data"
                var parent = Directory.GetParent(Application.dataPath);
                if (parent != null && File.Exists(Path.Combine(parent.FullName, "PC Architecte.exe")))
                    return parent.FullName;
            }
            catch { }
            return null;
        }
    }
}
