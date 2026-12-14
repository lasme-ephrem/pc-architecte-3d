using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contrôle sans fenêtre V5. Les sauvegardes et les achats du joueur ne sont jamais modifiés.
    public static class ControleVisuel
    {
        static readonly string[] args = Environment.GetCommandLineArgs();
        static readonly int index = Array.IndexOf(args, "-capture");
        public static bool Demande => index >= 0 && index + 1 < args.Length;
        static bool Visite => Array.IndexOf(args, "-visite") >= 0;

        public static void Parametrer()
        {
            Sauvegardes.EcritureSuspendue = true;
            if (Array.IndexOf(args, "-anglais") >= 0) Sauvegardes.Reglages.langue = "en";
            if (Array.IndexOf(args, "-grandtexte") >= 0) Sauvegardes.Reglages.tailleTexte = 1.25f;
        }

        public static IEnumerator Executer(Atelier a, Camera camera)
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            yield return null;
            yield return null;
            var chemin = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            var doc = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
            var rt = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            camera.targetTexture = rt;
            doc.panelSettings.targetTexture = rt;
            Debug.Log($"Contrôle V5 {GraphicsSettings.currentRenderPipeline} {rt.width}×{rt.height}");
            var police = Ui.PoliceTexte;
            if (police == null)
                Debug.LogError("PoliceTexte est null au lancement.");
            else
            {
                Debug.Log($"Police atlas debut : {police.atlasWidth}×{police.atlasHeight}, pages={police.atlasTextureCount}, multiAtlas={police.isMultiAtlasTexturesEnabled}, glyphes={police.glyphTable?.Count ?? 0}");
                if (police.atlasTextureCount != 1)
                    Debug.LogError($"Atlas police multi-pages au demarrage ({police.atlasTextureCount}) !");
                if (police.isMultiAtlasTexturesEnabled)
                    Debug.LogError("isMultiAtlasTexturesEnabled actif sur PoliceTexte !");
            }

            IEnumerator Photo(string suffixe, float attente = 1.0f)
            {
                yield return new WaitForSecondsRealtime(attente);
                for (int i = 0; i < 4; ++i)
                {
                    camera.Render();
                    yield return null;
                }
                var ancien = RenderTexture.active;
                RenderTexture.active = rt;
                var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                image.Apply();
                RenderTexture.active = ancien;
                var fichier = suffixe.Length == 0
                    ? chemin
                    : Path.Combine(Path.GetDirectoryName(chemin), Path.GetFileNameWithoutExtension(chemin) + "-" + suffixe + ".png");
                File.WriteAllBytes(fichier, image.EncodeToPNG());
                UnityEngine.Object.Destroy(image);
                Debug.Log($"Capture {a.Etat} [{suffixe}] image {Time.frameCount} : {fichier}");
            }

            if (Visite)
            {
                // 1. Accueil V5 (Vitrine Gaming 4K Panoramique)
                a.ChoisirVitrine(0);
                InterfaceMenus.Redessiner();
                yield return Photo("titre", 1.8f);

                // 2. Accueil Vitrine Station IA Dual-GPU
                a.ChoisirVitrine(1);
                InterfaceMenus.Redessiner();
                yield return Photo("ia", 1.1f);

                // 3. Accueil Vitrine Glacier Blanche
                a.ChoisirVitrine(2);
                InterfaceMenus.Redessiner();
                yield return Photo("vitrine-blanche", 1.1f);
            }

            // 4. Atelier V5 : Gaming 4K Panoramique complet
            a.AllerA(EtatJeu.Atelier);
            a.Config.Vider();
            foreach (var id in "boitier-pano-noir alim-1000-atx31 cm-x870e cpu-9800x3d ram-32-7200 ssd-2-wd gpu-5080-flagship".Split(' '))
                a.Config.Installer(Catalogue.Trouver(id));
            a.Config.FaireToutes();
            a.Config.Installer(Catalogue.Trouver("refroid-aio"));
            a.Config.FaireToutes();
            a.Config.DefinirSysteme("windows", true);
            a.Selectionner(Emplacement.CarteGraphique);
            if (a.Orbite != null) a.Orbite.AllerPreset(AngleCamera.TroisQuarts, instantane: true);
            yield return Photo("", 1.6f);

            if (Visite)
            {
                // 4b. Vue arriere Cables (F5) : verifie que le mur arriere est masque et le plateau eclaire (jamais noir)
                if (a.Orbite != null) a.Orbite.AllerPreset(AngleCamera.ArriereCables, instantane: true);
                yield return Photo("cables-arriere", 0.9f);
                if (a.Orbite != null) a.Orbite.AllerPreset(AngleCamera.TroisQuarts, instantane: true);

                // 5. Vision Thermique Infrarouge 3D
                if (a.Thermique != null) a.Thermique.Activer(true);
                yield return Photo("thermique", 1.1f);
                if (a.Thermique != null) a.Thermique.Activer(false);

                // 6. Studio Esthetique RGB & Vitre
                if (a.StudioRgb != null) a.StudioRgb.AppliquerPreset("Néon Neural");
                a.Ouvrir(Outil.StudioRgb);
                yield return Photo("rgb", 1.0f);
                if (a.StudioRgb != null) a.StudioRgb.AppliquerPreset("Cyber Menthe");

                // 7. Mode Carriere (Atelier Clients)
                a.Ouvrir(Outil.Carriere);
                yield return Photo("carriere", 1.0f);

                // 8. Laboratoire Overclocking & Undervolting
                a.Ouvrir(Outil.Overclock);
                yield return Photo("overclock", 1.0f);

                // 9. Galerie 2026 (10 Presets)
                a.Ouvrir(Outil.Presets);
                yield return Photo("presets", 1.0f);

                // 10. Academie Materiel & Examen
                a.Ouvrir(Outil.Academie);
                yield return Photo("academie", 1.0f);

                // 11. Laboratoire d'ingenierie (12 jeux, creatif, TCO)
                a.Ouvrir(Outil.Laboratoire);
                yield return Photo("labo", 1.0f);

                // 12. Studio IA Locale (17 modeles, KV-Cache, ROI)
                a.Ouvrir(Outil.VueIA);
                yield return Photo("vue-ia", 1.0f);

                // 13. Ma configuration (liste d'achats)
                a.Ouvrir(Outil.Recap);
                yield return Photo("liste", 0.9f);
                a.Ouvrir(Outil.Aucun);

                // 14. Menu Pause & Reglages (4 themes, 10 ambiances sonores)
                a.AllerA(EtatJeu.Pause);
                yield return Photo("pause", 0.9f);
                a.AllerA(EtatJeu.Atelier);

                // 15. Mode Comprendre (Flux 3D)
                a.Comprendre.Activer(true);
                a.Comprendre.ChoisirScenario(11);
                a.Comprendre.ChoisirEtape(1);
                yield return Photo("flux", 1.0f);
                a.Comprendre.Activer(false);

                // 16. Panne cable, reparation, demarrage & test banc
                a.Config.Defaire(Finition.CableProcesseur);
                a.Banc.Allumer();
                yield return Photo("panne", 1.5f);
                a.Banc.Eteindre();
                a.Faire(Finition.CableProcesseur);
                a.Banc.Allumer();
                Time.timeScale = 4;
                yield return new WaitForSecondsRealtime(2f);
                if (a.Banc.Etat != EtatBanc.Bureau) Debug.LogError("Échec du démarrage après réparation.");
                a.Banc.LancerTest();
                yield return new WaitForSecondsRealtime(4f);
                Time.timeScale = 1;
                if (a.Banc.Etat != EtatBanc.Resultats) Debug.LogError("Test du banc incomplet.");
                yield return Photo("test", 0.9f);

                // 17. Bureau Virtuel OS 2.0 (fond d'ecran Nano Banana + Moniteur live)
                a.OuvrirEcran();
                var vueEcran = UnityEngine.Object.FindAnyObjectByType<VueEcran>();
                if (vueEcran != null) vueEcran.OuvrirBureauDirect(null);
                yield return Photo("systeme", 1.1f);
                if (vueEcran != null) vueEcran.OuvrirBureauDirect("moniteur");
                yield return Photo("systeme-moniteur", 1.0f);

                a.AllerA(EtatJeu.Atelier);
                a.Banc.Eteindre();

                // 18. Mon Setup 3D (102 articles, 5 ambiances)
                a.AllerA(EtatJeu.Titre);
                a.AllerA(EtatJeu.Setup);
                Setup.Equiper();
                yield return Photo("setup", 1.1f);

                // 19. Defis V5 (30 defis filtres par categorie)
                a.AllerA(EtatJeu.Titre);
                a.AllerA(EtatJeu.Defis);
                yield return Photo("defis", 1.0f);

                // 20. Guide Masterclass V5 (20 etapes, piece reelle 2026 mise en avant)
                a.AllerA(EtatJeu.Titre);
                a.CommencerTutoriel();
                yield return Photo("guide", 1.2f);
                a.Tutoriel.Arreter();

                // 20b. Gestes verts en montage partiel (pate thermique, levier, clips, vis, cables verts cliquables)
                a.AllerA(EtatJeu.Atelier);
                a.Config.Vider();
                foreach (var id in "boitier-pano-noir alim-1000-atx31 cm-x870e cpu-9800x3d ram-32-7200 ssd-2-wd gpu-5070ti".Split(' '))
                    a.Config.Installer(Catalogue.Trouver(id));
                a.Selectionner(Emplacement.Refroidissement);
                if (a.Orbite != null) a.Orbite.AllerPreset(AngleCamera.FaceVitre, instantane: true);
                yield return Photo("gestes", 1.0f);

                // 21. Introduction cinematique 5.1 (instant heroique t = 3.8 s)
                a.AllerA(EtatJeu.Intro);
                var vueIntro = UnityEngine.Object.FindAnyObjectByType<VueIntro>();
                if (vueIntro != null) vueIntro.ForcerInstant(3.8f);
                yield return Photo("intro", 0.9f);

                // 22. Assistant creation de compte & Passeport d'Architecte (etape 2)
                a.OuvrirAssistantCompte(nouveauProfil: false);
                var vueCompte = UnityEngine.Object.FindAnyObjectByType<VueAccueilCompte>();
                if (vueCompte != null) vueCompte.ChoisirEtapePourCapture(1);
                yield return Photo("compte", 0.9f);

                // 23. Fenetre Nouveautes 5.1 sur l'accueil
                a.AllerA(EtatJeu.Titre);
                var menus = UnityEngine.Object.FindAnyObjectByType<InterfaceMenus>();
                if (menus != null) menus.OuvrirModaleNouveautes();
                yield return Photo("nouveautes", 0.9f);
                if (menus != null) menus.FermerModalesMenu();
            }

            if (police != null)
            {
                Debug.Log($"Police atlas fin : {police.atlasWidth}×{police.atlasHeight}, pages={police.atlasTextureCount}, multiAtlas={police.isMultiAtlasTexturesEnabled}, glyphes={police.glyphTable?.Count ?? 0}");
                if (police.atlasTextureCount != 1)
                    Debug.LogError($"Atlas police a deborde pendant la visite ({police.atlasTextureCount} pages) !");
            }

            doc.panelSettings.targetTexture = null;
            camera.targetTexture = null;
            rt.Release();
            Application.Quit();
        }
    }
}
