// Père Noël Dash — Configuration URP (obligatoire, décision de Mustapha).
// Crée/configure par code, à la première ouverture (menu Setup ou CI) :
//   Assets/_Project/Settings/URP/PereNoelDash_Renderer.asset   (UniversalRendererData)
//   Assets/_Project/Settings/URP/PereNoelDash_URP.asset        (UniversalRenderPipelineAsset)
//   Assets/_Project/Settings/URP/GlobalVolumeProfile.asset     (Bloom/Vignette/Couleurs/Tonemapping)
// puis assigne le pipeline dans GraphicsSettings + chaque niveau de QualitySettings.
// Réglages mobile raisonnables : Forward, MSAA x2, HDR off (LDR), ombres lumière
// principale 2048, distance d'ombre 60, lumières additionnelles par pixel (max 4,
// sans ombres), pas de depth/opaque texture, SRP Batcher activé.
// ⚠ Non validé dans un éditeur réel sur cette machine (Unity absent) : voir
// docs/RENDER_PIPELINE.md pour les risques exacts à vérifier à la 1re ouverture.
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PereNoelDash.Editor
{
    public static class UrpSetup
    {
        public const string UrpFolder = "Assets/_Project/Settings/URP";
        public const string RendererPath = UrpFolder + "/PereNoelDash_Renderer.asset";
        public const string PipelinePath = UrpFolder + "/PereNoelDash_URP.asset";
        public const string VolumeProfilePath = UrpFolder + "/GlobalVolumeProfile.asset";

        [MenuItem("Frost Run/Setup URP")]
        public static void SetupUrpMenu()
        {
            VolumeProfile profile = EnsureUrpAssets();
            EditorUtility.DisplayDialog("Frost Run — URP",
                "Pipeline URP configuré et assigné (Graphics + Quality).\n" +
                "Profil de volume global : " + (profile != null ? VolumeProfilePath : "ÉCHEC"),
                "OK");
        }

        /// <summary>Idempotent. Retourne le profil de volume global (ou null si échec).</summary>
        public static VolumeProfile EnsureUrpAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Settings"))
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");
            if (!AssetDatabase.IsValidFolder(UrpFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Settings", "URP");

            // --- Renderer ---
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }
            rendererData.renderingMode = RenderingMode.Forward;
            rendererData.depthPrimingMode = DepthPrimingMode.Disabled;
            rendererData.copyDepthMode = CopyDepthMode.AfterOpaques;
            EditorUtility.SetDirty(rendererData);

            // --- Pipeline asset ---
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            ConfigurePipeline(pipeline);
            EditorUtility.SetDirty(pipeline);

            // --- Assignation Graphics + Quality (tous les niveaux) ---
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int previousLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(previousLevel, false);

            EnsureAlwaysIncludedShaders();

            // --- Volume global (post-traitement) ---
            VolumeProfile profile = EnsureVolumeProfile();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[URP] Pipeline assigné : " + PipelinePath +
                      " | Renderer : " + RendererPath +
                      " | Volume : " + VolumeProfilePath);
            return profile;
        }

        /// <summary>Les matériaux sont créés par code (Shader.Find) : sans
        /// Always Included Shaders, le shader URP Lit est strippé du build
        /// et Shader.Find retourne null (crash runtime constaté).</summary>
        private static void EnsureAlwaysIncludedShaders()
        {
            var graphics = AssetDatabase.LoadAllAssetsAtPath(
                "ProjectSettings/GraphicsSettings.asset")[0];
            var so = new SerializedObject(graphics);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;
            string[] names =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Sprites/Default",
                "UI/Default",
                "Unlit/Color",
                "Standard",
            };
            foreach (string name in names)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                        present = true;
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePipeline(UniversalRenderPipelineAsset pipeline)
        {
            // Unity 6 / URP 17 : la plupart des réglages sont des champs
            // sérialisés sans setter public -> SerializedObject, null-safe.
            var so = new SerializedObject(pipeline);
            SetBool(so, "m_SupportsHDR", false);                 // LDR : perf mobile
            SetInt(so, "m_MSAA", (int)MsaaQuality._2x);
            SetFloat(so, "m_RenderScale", 1f);
            SetBool(so, "m_SupportsCameraDepthTexture", false);
            SetBool(so, "m_SupportsCameraOpaqueTexture", false);
            SetBool(so, "m_SupportsDynamicBatching", false);     // SRP Batcher
            SetBool(so, "m_UseSRPBatcher", true);
            SetInt(so, "m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel);
            SetBool(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_MainLightShadowmapResolution",
                (int)UnityEngine.Rendering.Universal.ShadowResolution._2048);
            SetInt(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetInt(so, "m_AdditionalLightsShadowmapResolution",
                (int)UnityEngine.Rendering.Universal.ShadowResolution._512);
            SetFloat(so, "m_ShadowDistance", 60f);
            SetInt(so, "m_ShadowCascadeCount", 2);
            SetFloat(so, "m_Cascade2Split", 0.25f);
            SetFloat(so, "m_ShadowDepthBias", 1f);
            SetFloat(so, "m_ShadowNormalBias", 1f);
            SetFloat(so, "m_CascadeBorder", 0.2f);
            SetInt(so, "m_ColorGradingMode", (int)ColorGradingMode.LowDynamicRange);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetBool(so, "m_UseRenderingLayers", false);
            SetBool(so, "m_SupportsLightCookies", false);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.boolValue = value;
            else Debug.LogWarning("[URP] Propriété absente (ignorée) : " + name);
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.intValue = value;
            else Debug.LogWarning("[URP] Propriété absente (ignorée) : " + name);
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.floatValue = value;
            else Debug.LogWarning("[URP] Propriété absente (ignorée) : " + name);
        }

        private static VolumeProfile EnsureVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.Has<Bloom>())
            {
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.85f);
                bloom.intensity.Override(0.35f);
                bloom.scatter.Override(0.65f);
                bloom.tint.Override(new Color(1f, 0.95f, 0.9f, 1f));
                EditorUtility.SetDirty(bloom);
            }
            if (!profile.Has<Vignette>())
            {
                var vignette = profile.Add<Vignette>(true);
                vignette.color.Override(new Color(0x10 / 255f, 0x1A / 255f, 0x38 / 255f, 1f)); // MidnightNavy
                vignette.intensity.Override(0.28f);
                vignette.smoothness.Override(0.45f);
                vignette.rounded.Override(true);
                EditorUtility.SetDirty(vignette);
            }
            if (!profile.Has<ColorAdjustments>())
            {
                var colors = profile.Add<ColorAdjustments>(true);
                colors.postExposure.Override(0.1f);
                colors.contrast.Override(8f);
                colors.saturation.Override(12f);
                EditorUtility.SetDirty(colors);
            }
            if (!profile.Has<Tonemapping>())
            {
                var tonemapping = profile.Add<Tonemapping>(true);
                tonemapping.mode.Override(TonemappingMode.Neutral);
                EditorUtility.SetDirty(tonemapping);
            }

            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>Ajoute le Volume global + post-traitement caméra à une scène générée.</summary>
        public static void AddGlobalVolumeToScene(VolumeProfile profile, Camera camera)
        {
            if (camera != null)
            {
                var camData = camera.gameObject.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null) camData = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.None; // MSAA x2 du pipeline suffit
                camData.renderShadows = true;
                camData.volumeLayerMask = ~0;
            }
            if (profile == null) return;
            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 1f;
            volume.profile = profile;
        }
    }
}
