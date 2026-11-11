using UnityEditor;

namespace PCArchitecte.Outils
{
    // Regle l'import des modeles de pieces : maillage lisible (necessaire a la collision
    // au clic dans une version compilee), sans camera, lumiere ni animation.
    public class ImportModeles : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Resources/Modeles/")) return;
            var import = (ModelImporter)assetImporter;
            import.isReadable = true;
            import.importCameras = false;
            import.importLights = false;
            import.importAnimation = false;
            import.animationType = ModelImporterAnimationType.None;
        }
    }
}
