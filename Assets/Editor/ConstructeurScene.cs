using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace PCArchitecte.Outils
{
    // Fabrique la scene de l'atelier (camera, lumieres, post-traitement, interface).
    // Menu : PC Architecte > Reconstruire la scene.
    public static class ConstructeurScene
    {
        const string CheminScene = "Assets/Scenes/Atelier.unity";

        // Matiere transparente des silhouettes, rangee dans Resources pour etre chargee par le jeu
        // (et pour que sa variante de shader soit gardee dans l'executable).
        public static void MatiereSilhouette()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            var m = Actif("Assets/Resources/Silhouette.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Smoothness", 0.2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.white);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("PC Architecte/Reconstruire la scene")]
        public static void Construire()
        {
            foreach (var dossier in new[] { "Materials", "UI", "Scenes" })
                if (!AssetDatabase.IsValidFolder("Assets/" + dossier)) AssetDatabase.CreateFolder("Assets", dossier);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- Materiaux de base
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var mate = Actif("Assets/Materials/Base.mat", () => new Material(lit));
            var lumineuse = Actif("Assets/Materials/Lumineuse.mat", () => new Material(lit));
            lumineuse.EnableKeyword("_EMISSION");
            lumineuse.SetColor("_EmissionColor", Color.white);
            lumineuse.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(lumineuse);
            MatiereSilhouette();

            // ---- Camera
            var camGo = new GameObject("Camera", typeof(Camera), typeof(AudioListener), typeof(CameraOrbite));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Ombre;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 80f;
            cam.allowHDR = true;
            var donnees = cam.GetUniversalAdditionalCameraData();
            donnees.renderPostProcessing = true;
            donnees.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // ---- Lumiere principale : chaude, en biais
            var soleil = new GameObject("Lumiere principale").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.color = Palette.LumiereCle;
            soleil.intensity = 1.3f;
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(38f, 18f, 0f);

            // ---- Ambiance : degrade froid en haut, chaud sombre en bas
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.CielAmbiant;
            RenderSettings.ambientEquatorColor = Palette.HorizonAmbiant;
            RenderSettings.ambientGroundColor = Palette.SolAmbiant;
            RenderSettings.fog = false;

            // ---- Post-traitement
            var profil = Actif("Assets/Settings/AtelierProfil.asset", () => ScriptableObject.CreateInstance<VolumeProfile>());
            Reglage<Tonemapping>(profil).mode.Override(TonemappingMode.ACES);
            var bloom = Reglage<Bloom>(profil);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.1f);
            Reglage<Vignette>(profil).intensity.Override(0.25f);
            var couleurs = Reglage<ColorAdjustments>(profil);
            couleurs.saturation.Override(8f);
            couleurs.contrast.Override(5f);
            EditorUtility.SetDirty(profil);
            var volume = new GameObject("Post-traitement").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profil;

            // ---- Interface
            var reglagesPanneau = Actif("Assets/UI/Panneau.asset", () => ScriptableObject.CreateInstance<PanelSettings>());
            reglagesPanneau.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Theme.tss");
            reglagesPanneau.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            reglagesPanneau.referenceResolution = new Vector2Int(1920, 1080);
            reglagesPanneau.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            reglagesPanneau.match = 1f;
            EditorUtility.SetDirty(reglagesPanneau);
            var ui = new GameObject("Interface", typeof(UIDocument), typeof(InterfaceAtelier));
            ui.GetComponent<UIDocument>().panelSettings = reglagesPanneau;

            // ---- Atelier
            var atelier = new GameObject("Atelier", typeof(Sons), typeof(Atelier));
            var so = new SerializedObject(atelier.GetComponent<Atelier>());
            so.FindProperty("matiereBase").objectReferenceValue = mate;
            so.FindProperty("matiereLumineuse").objectReferenceValue = lumineuse;
            so.ApplyModifiedPropertiesWithoutUndo();

            // ---- Qualite : niveau le plus eleve (cible PC de bureau)
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);

            EditorSceneManager.SaveScene(scene, CheminScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(CheminScene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[PC Architecte] Scene reconstruite : " + CheminScene);
        }

        static T Actif<T>(string chemin, System.Func<T> creer) where T : Object
        {
            var existant = AssetDatabase.LoadAssetAtPath<T>(chemin);
            if (existant != null) return existant;
            var nouveau = creer();
            AssetDatabase.CreateAsset(nouveau, chemin);
            return nouveau;
        }

        static T Reglage<T>(VolumeProfile profil) where T : VolumeComponent
        {
            if (profil.TryGet<T>(out var existant)) return existant;
            var r = profil.Add<T>(true);
            r.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(r, profil);
            return r;
        }
    }
}
