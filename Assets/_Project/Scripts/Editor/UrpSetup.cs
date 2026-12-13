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

        [MenuItem("Père Noël Dash/Setup URP")]
        public static void SetupUrpMenu()
        {
            VolumeProfile profile = EnsureUrpAssets();
            EditorUtility.DisplayDialog("Père Noël Dash — URP",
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

            // --- Volume global (post-traitement) ---
            VolumeProfile profile = EnsureVolumeProfile();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[URP] Pipeline assigné : " + PipelinePath +
                      " | Renderer : " + RendererPath +
                      " | Volume : " + VolumeProfilePath);
            return profile;
        }

        private static void ConfigurePipeline(UniversalRenderPipelineAsset pipeline)
        {
            pipeline.supportsHDR = false;                    // LDR : perf mobile, bloom LDR
            pipeline.msaaSampleCount = MsaaQuality._2x;
            pipeline.renderScale = 1f;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.supportsDynamicBatching = false;        // SRP Batcher à la place
            pipeline.useSRPBatcher = true;
            pipeline.mainLightRenderingMode = LightRenderingMode.PerPixel;
            pipeline.mainLightShadowsSupported = true;
            pipeline.mainLightShadowmapResolution = UnityEngine.Rendering.Universal.ShadowResolution._2048;
            pipeline.additionalLightsRenderingMode = LightRenderingMode.PerPixel;
            pipeline.additionalLightsPerObjectLimit = 4;
            pipeline.additionalLightShadowsSupported = false;
            pipeline.additionalLightsShadowmapResolution = UnityEngine.Rendering.Universal.ShadowResolution._512;
            pipeline.shadowDistance = 60f;
            pipeline.shadowCascadeCount = 2;
            pipeline.shadowCascade2Split = 0.25f;
            pipeline.shadowDepthBias = 1f;
            pipeline.shadowNormalBias = 1f;
            pipeline.shadowCascadeBorder = 0.2f;
            pipeline.colorGradingMode = ColorGradingMode.LowDynamicRange;
            pipeline.supportsSoftShadows = true;
            pipeline.supportsLightLayers = false;
            pipeline.supportsLightCookies = false;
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
