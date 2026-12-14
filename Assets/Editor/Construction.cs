using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace PCArchitecte.EditorOutils
{
    // Fabrique l'executable Windows dans Build/PC Architecte (dossier ignore par git).
    public static class Construction
    {
        public const string Dossier = "Build/PC Architecte";

        [MenuItem("PC Architecte/Construire pour Windows")]
        public static void Windows()
        {
            // Direct3D 11 evite un bug moteur Unity 6000.7 D3D12 qui corrompt l'atlas SDF UI Toolkit
            // lors du redimensionnement / maximisation de la fenetre Windows.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            AssetDatabase.SaveAssets();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Atelier.unity" },
                locationPathName = Dossier + "/PC Architecte.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildSummary bilan = BuildPipeline.BuildPlayer(options).summary;
            if (bilan.result == BuildResult.Succeeded)
                Debug.Log("Construction reussie : " + bilan.outputPath + " (" + (bilan.totalSize / (1024 * 1024)) + " Mo)");
            else
                Debug.LogError("Construction echouee : " + bilan.result + ", " + bilan.totalErrors + " erreur(s)");
        }
    }
}
