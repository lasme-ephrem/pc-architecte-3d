using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Contrôle sans fenêtre. Les sauvegardes et les achats du joueur ne sont jamais modifiés.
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
            Debug.Log($"Contrôle {GraphicsSettings.currentRenderPipeline} {rt.width}×{rt.height}");
            IEnumerator Photo(string suffixe, float attente = 1.4f)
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
                var fichier = suffixe.Length == 0 ? chemin : Path.Combine(Path.GetDirectoryName(chemin), Path.GetFileNameWithoutExtension(chemin) + "-" + suffixe + ".png");
                File.WriteAllBytes(fichier, image.EncodeToPNG());
                UnityEngine.Object.Destroy(image);
                Debug.Log($"Capture {a.Etat} image {Time.frameCount} : {fichier}");
            }
            if (Visite)
            {
                yield return Photo("titre", 2f);
                a.ChangerVitrine();
                InterfaceMenus.Redessiner();
                yield return Photo("ia");
            }
            a.AllerA(EtatJeu.Atelier);
            a.Config.Vider();
            foreach (var id in "boitier-moyen alim-850 cm-x870e cpu-9800x3d ram-32 ssd-2 gpu-5080".Split(' '))
                a.Config.Installer(Catalogue.Trouver(id));
            a.Config.FaireToutes();
            a.Config.Installer(Catalogue.Trouver("refroid-aio"));
            a.Config.FaireToutes();
            a.Selectionner(Emplacement.CarteGraphique);
            yield return Photo("", 2f);
            if (Visite)
            {
                a.Ouvrir(Outil.Laboratoire);
                yield return Photo("labo");
                a.Ouvrir(Outil.Recap);
                yield return Photo("liste");
                a.Ouvrir(Outil.Aucun);
                a.AllerA(EtatJeu.Pause);
                yield return Photo("pause");
                a.AllerA(EtatJeu.Atelier);
                a.Comprendre.Activer(true);
                a.Comprendre.ChoisirScenario(3);
                a.Comprendre.ChoisirEtape(1);
                yield return Photo("flux");
                a.Comprendre.Activer(false);
                a.Config.Defaire(Finition.CableProcesseur);
                a.Banc.Allumer();
                yield return Photo("panne", 2f);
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
                yield return Photo("test");
                a.OuvrirEcran();
                yield return Photo("systeme");
                a.AllerA(EtatJeu.Atelier);
                a.Banc.Eteindre();
                a.AllerA(EtatJeu.Titre);
                a.AllerA(EtatJeu.Setup);
                yield return Photo("piece");
                Setup.Equiper();
                yield return Photo("setup");
                a.AllerA(EtatJeu.Titre);
                a.AllerA(EtatJeu.Defis);
                yield return Photo("defis");
                a.CommencerDefi(Defis.Trouver("panne"));
                a.Config.FaireToutes();
                a.ValiderDefi();
                yield return Photo("fin");
                a.AllerA(EtatJeu.Titre);
                a.CommencerTutoriel();
                yield return Photo("guide");
            }
            doc.panelSettings.targetTexture = null;
            camera.targetTexture = null;
            rt.Release();
            Application.Quit();
        }
    }
}
