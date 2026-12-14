using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace PCArchitecte.EditorOutils
{
    // Fabrique les deux polices SDF natives Unity 6.7 (Advanced Text Generator) dans Assets/Resources/Polices/ :
    //   - Inter-SDF.asset      (UI principale, Inter-Regular.ttf, licence SIL OFL 1.1)
    //   - RobotoMono-SDF.asset (BIOS/UEFI & terminaux, RobotoMono-Regular.ttf, licence Apache 2.0)
    // Unity 6.7 ATG exige AtlasPopulationMode.Dynamic avec un sourceFontFile (.ttf) reel embarque.
    // L'atlas 2048x2048 (64 px SDFAA) est peuple nativement a la demande sur une seule page (0 debordement, 0 warning).
    public static class GenerateurPolices
    {
        const string Dossier = "Assets/Resources/Polices";

        [MenuItem("PC Architecte/Fabriquer les polices SDF")]
        public static void Fabriquer()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Cuire("Inter-Regular.ttf", "Inter-SDF.asset", 64, 6, 2048, 2048);
            Cuire("RobotoMono-Regular.ttf", "RobotoMono-SDF.asset", 56, 6, 2048, 2048);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[GenerateurPolices] Polices SDF natives Unity 6.7 (Dynamic + sourceFontFile 2048x2048) generees.");
        }

        static void Cuire(string fichierTtf, string fichierAsset, int taillePx, int marge, int largeur, int hauteur)
        {
            string cheminTtf = Dossier + "/" + fichierTtf;
            string cheminAsset = Dossier + "/" + fichierAsset;

            var source = AssetDatabase.LoadAssetAtPath<Font>(cheminTtf);
            if (source == null)
                throw new InvalidOperationException("Police source introuvable : " + cheminTtf);

            if (AssetDatabase.LoadAssetAtPath<FontAsset>(cheminAsset) != null)
                AssetDatabase.DeleteAsset(cheminAsset);

            var fontAsset = FontAsset.CreateFontAsset(source, taillePx, marge, GlyphRenderMode.SDFAA, largeur, hauteur, AtlasPopulationMode.Dynamic, false);
            if (fontAsset == null)
                throw new InvalidOperationException("Echec CreateFontAsset sur " + cheminTtf);

            fontAsset.isMultiAtlasTexturesEnabled = false;
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.ReadFontAssetDefinition();

            AssetDatabase.CreateAsset(fontAsset, cheminAsset);

            if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
            {
                var tex = fontAsset.atlasTextures[0];
                tex.name = Path.GetFileNameWithoutExtension(fichierAsset) + " Atlas";
                AssetDatabase.AddObjectToAsset(tex, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = Path.GetFileNameWithoutExtension(fichierAsset) + " Material";
                if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0)
                    fontAsset.material.mainTexture = fontAsset.atlasTextures[0];
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            Debug.Log($"[GenerateurPolices] {cheminAsset} : source={fontAsset.sourceFontFile?.name}, {fontAsset.atlasWidth}x{fontAsset.atlasHeight}, pages={fontAsset.atlasTextureCount}, mode={fontAsset.atlasPopulationMode}");
        }
    }
}
