using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PCArchitecte.EditorOutils
{
    // Fabrique l'executable Windows dans Build/PC Architecte (dossier ignore par git).
    public static class Construction
    {
        public const string Dossier = "Build/PC Architecte";

        [MenuItem("PC Architecte/Construire pour Windows")]
        public static void Windows()
        {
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
