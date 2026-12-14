// Frost Run — Configuration URP (obligatoire, décision de Mustapha).
// Crée/configure par code, à la première ouverture (menu Setup ou CI) :
//   Assets/_Project/Settings/URP/PereNoelDash_Renderer.asset   (UniversalRendererData)
//   Assets/_Project/Settings/URP/PereNoelDash_URP.asset        (UniversalRenderPipelineAsset)
//   Assets/_Project/Settings/URP/GlobalVolumeProfile.asset     (Bloom/Vignette/Couleurs/ACES)
// puis assigne le pipeline dans GraphicsSettings + chaque niveau de QualitySettings.
// Réglages « premium mobile » : Forward, MSAA x4, HDR activé (repli LDR
// automatique si l'appareil ne supporte pas le format), grading HDR pour
// le Tonemapping ACES, ombres principales 2048 douces, distance d'ombre
// 55 (au-delà le brouillard masque tout), 4 cascades resserrées sur le
// héros, lumières additionnelles par pixel (max 3/objet, sans ombres :
// rim + fill du bootstrap, clé + rim en sélection), pas de
// depth/opaque texture, SRP Batcher activé.
// Le profil de volume d'asset miroite celui créé au runtime par
// GameBootstrap (qui prime, priorité 10) : même image en scène d'édition.
// Idempotent : relancer le setup met aussi à jour les valeurs existantes.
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
            EnsurePostProcessData(rendererData);
            EnsureSsao(rendererData);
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
            EnsureShaderVariantReferences();

            // --- Volume global (post-traitement) ---
            VolumeProfile profile = EnsureVolumeProfile();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[URP] Pipeline assigné : " + PipelinePath +
                      " | Renderer : " + RendererPath +
                      " | Volume : " + VolumeProfilePath);
            return profile;
        }

        /// <summary>Un UniversalRendererData créé par code peut ne pas avoir
        /// de PostProcessData : sans elle, Bloom/Vignette/ACES ne rendent
        /// rien. On assigne l'asset par défaut du package URP si absent.</summary>
        private static void EnsurePostProcessData(UniversalRendererData rendererData)
        {
            var so = new SerializedObject(rendererData);
            var prop = so.FindProperty("m_PostProcessData");
            if (prop == null || prop.objectReferenceValue != null) return;
            string[] guids = AssetDatabase.FindAssets("t:PostProcessData");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<Object>(path);
                if (data == null) continue;
                prop.objectReferenceValue = data;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[URP] PostProcessData assignée : " + path);
                return;
            }
            Debug.LogWarning("[URP] Aucune PostProcessData trouvée : " +
                             "le post-traitement risque de ne pas rendre.");
        }

        /// <summary>SSAO léger (contact/creux du décor volumétrique) :
        /// downsample + 4 échantillons + blur Kawase, intensité modérée.
        /// AdaptiveQuality le coupe aux paliers 2-3 pour protéger le FPS.</summary>
        private static void EnsureSsao(UniversalRendererData rendererData)
        {
            ScreenSpaceAmbientOcclusion ssao = null;
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                ssao = rendererData.rendererFeatures[i] as ScreenSpaceAmbientOcclusion;
                if (ssao != null) break;
            }
            if (ssao == null)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "FrostRun_SSAO_Leger";
                AssetDatabase.AddObjectToAsset(ssao, rendererData);
                rendererData.rendererFeatures.Add(ssao);
            }
            ssao.SetActive(true);
            var so = new SerializedObject(ssao);
            SetInt(so, "m_Settings.AOMethod", 0);          // BlueNoise
            SetBool(so, "m_Settings.Downsample", true);
            SetBool(so, "m_Settings.AfterOpaque", false);
            SetInt(so, "m_Settings.Source", 1);            // DepthNormals
            SetInt(so, "m_Settings.NormalSamples", 0);     // Low
            // 3.1 : contact plus franc (intensité/rayon relevés) —
            // c'est l'AO qui « pose » héros et décor au sol. Toujours
            // coupé aux paliers adaptatifs 2-3.
            SetFloat(so, "m_Settings.Intensity", 1.45f);
            SetFloat(so, "m_Settings.DirectLightingStrength", 0.25f);
            SetFloat(so, "m_Settings.Radius", 0.06f);
            SetInt(so, "m_Settings.Samples", 2);           // Low = 4 samples
            SetInt(so, "m_Settings.BlurQuality", 2);       // Kawase
            SetFloat(so, "m_Settings.Falloff", 65f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ssao);
            rendererData.SetDirty();
        }

        /// <summary>Les matériaux sont créés par code (Shader.Find) : sans
        /// Always Included Shaders, le shader URP Lit est strippé du build
        /// et Shader.Find retourne null (crash runtime constaté).
        /// Sprites/Default porte le ciel procédural (sans brouillard).</summary>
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
                // 3.1 : clear coat des surfaces laquées du héros.
                "Universal Render Pipeline/Complex Lit",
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

        /// <summary>
        /// CRITIQUE 3.1 — variantes shader des matériaux runtime.
        /// Tous les matériaux du jeu sont créés par code et activent des
        /// keywords shader_feature (_NORMALMAP, _EMISSION,
        /// _DETAIL_MULX2, _PARALLAXMAP, _CLEARCOAT, _METALLICGLOSSMAP,
        /// _SURFACE_TYPE_TRANSPARENT...). Or Unity ne compile une
        /// variante shader_feature que si un matériau INCLUS DANS LE
        /// BUILD l'utilise : sans référence, ces couches de surface
        /// sont silencieusement absentes sur appareil (rendu plat
        /// « ancien ») alors qu'elles marchent en éditeur.
        /// On crée donc des matériaux de référence dans Resources
        /// (inclus dans le build, jamais chargés au runtime) couvrant
        /// les combinaisons de keywords utilisées par MaterialLibrary,
        /// TrackEnvironmentFactory et les factories. Idempotent.
        /// </summary>
        private static void EnsureShaderVariantReferences()
        {
            const string folder = "Assets/_Project/Resources/ShaderVariants";
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_Project/Resources",
                    "ShaderVariants");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader complex = Shader.Find(
                "Universal Render Pipeline/Complex Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader particles = Shader.Find(
                "Universal Render Pipeline/Particles/Unlit");
            if (lit == null) return;

            // Combinaisons Lit réellement activées par le code runtime.
            string[][] litCombos =
            {
                new string[0],
                new[] { "_NORMALMAP" },
                new[] { "_EMISSION" },
                new[] { "_NORMALMAP", "_EMISSION" },
                new[] { "_DETAIL_MULX2" },
                new[] { "_NORMALMAP", "_DETAIL_MULX2" },
                new[] { "_NORMALMAP", "_DETAIL_MULX2", "_EMISSION" },
                new[] { "_NORMALMAP", "_DETAIL_MULX2", "_PARALLAXMAP" },
                new[] { "_NORMALMAP", "_DETAIL_MULX2", "_PARALLAXMAP", "_EMISSION" },
                new[] { "_NORMALMAP", "_METALLICGLOSSMAP" },
                new[] { "_NORMALMAP", "_METALLICGLOSSMAP", "_DETAIL_MULX2" },
                new[] { "_SURFACE_TYPE_TRANSPARENT" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_NORMALMAP" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_NORMALMAP", "_EMISSION" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_EMISSION" },
                // Piste glace + glace transparente (revue visuelle P0-3) :
                new[] { "_NORMALMAP", "_DETAIL_MULX2", "_PARALLAXMAP", "_METALLICGLOSSMAP" },
                new[] { "_NORMALMAP", "_DETAIL_MULX2", "_PARALLAXMAP", "_METALLICGLOSSMAP", "_EMISSION" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_NORMALMAP", "_DETAIL_MULX2", "_PARALLAXMAP", "_EMISSION" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_NORMALMAP", "_DETAIL_MULX2", "_PARALLAXMAP" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_NORMALMAP", "_DETAIL_MULX2", "_EMISSION" },
                new[] { "_NORMALMAP", "_DETAIL_MULX2", "_METALLICGLOSSMAP", "_EMISSION" },
                // Paliers fragment adaptatifs (MaterialLibrary) :
                // detail coupé (palier >= 2), parallaxe conservée en
                // théorie jamais seule — mais le clone palette peut
                // combiner dans cet ordre selon le palier de création.
                new[] { "_NORMALMAP", "_PARALLAXMAP" },
                new[] { "_NORMALMAP", "_PARALLAXMAP", "_EMISSION" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_NORMALMAP", "_PARALLAXMAP" },
                new[] { "_SURFACE_TYPE_TRANSPARENT", "_NORMALMAP", "_PARALLAXMAP", "_EMISSION" },
                // Piste glace detail coupé (palier >= 2).
                new[] { "_NORMALMAP", "_METALLICGLOSSMAP", "_PARALLAXMAP" },
                new[] { "_METALLICGLOSSMAP", "_DETAIL_MULX2" },
            };
            for (int i = 0; i < litCombos.Length; i++)
                EnsureVariantMaterial(folder, "Lit_" + i, lit, litCombos[i]);

            if (complex != null)
            {
                string[][] complexCombos =
                {
                    new[] { "_CLEARCOAT" },
                    new[] { "_CLEARCOAT", "_EMISSION" },
                    new[] { "_CLEARCOAT", "_NORMALMAP", "_DETAIL_MULX2" },
                    new[] { "_CLEARCOAT", "_NORMALMAP", "_DETAIL_MULX2", "_EMISSION" },
                    // Cuir verni (micro-grain + detail) et son repli
                    // palier >= 2 (detail coupé).
                    new[] { "_CLEARCOAT", "_NORMALMAP" },
                    new[] { "_CLEARCOAT", "_NORMALMAP", "_EMISSION" },
                };
                for (int i = 0; i < complexCombos.Length; i++)
                    EnsureVariantMaterial(folder, "ComplexLit_" + i,
                        complex, complexCombos[i]);
            }
            if (unlit != null)
            {
                EnsureVariantMaterial(folder, "Unlit_Transparent", unlit,
                    new[] { "_SURFACE_TYPE_TRANSPARENT" });
                EnsureVariantMaterial(folder, "Unlit_Opaque", unlit,
                    new string[0]);
            }
            if (particles != null)
            {
                EnsureVariantMaterial(folder, "Particles_Transparent",
                    particles, new[] { "_SURFACE_TYPE_TRANSPARENT" });
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[URP] Matériaux de référence variantes shader : "
                      + folder);
        }

        private static void EnsureVariantMaterial(string folder, string name,
            Shader shader, string[] keywords)
        {
            string path = folder + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            // Réinitialiser puis activer exactement la combinaison :
            // c'est l'état sérialisé du matériau qui force la variante.
            string[] current = mat.shaderKeywords;
            for (int i = 0; i < current.Length; i++)
                mat.DisableKeyword(current[i]);
            for (int i = 0; i < keywords.Length; i++)
                mat.EnableKeyword(keywords[i]);
            if (mat.HasProperty("_Surface"))
            {
                bool transparent = false;
                for (int i = 0; i < keywords.Length; i++)
                    if (keywords[i] == "_SURFACE_TYPE_TRANSPARENT")
                        transparent = true;
                mat.SetFloat("_Surface", transparent ? 1f : 0f);
                mat.renderQueue = transparent ? 3000 : -1;
            }
            EditorUtility.SetDirty(mat);
        }

        private static void ConfigurePipeline(UniversalRenderPipelineAsset pipeline)
        {
            // Unity 6 / URP 17 : la plupart des réglages sont des champs
            // sérialisés sans setter public -> SerializedObject, null-safe.
            var so = new SerializedObject(pipeline);
            // HDR : indispensable pour ACES + Bloom sélectif sur les
            // émissifs > 1. URP retombe en LDR tout seul si le format
            // n'est pas supporté par l'appareil.
            SetBool(so, "m_SupportsHDR", true);
            SetInt(so, "m_ColorGradingMode", (int)ColorGradingMode.HighDynamicRange);
            SetInt(so, "m_ColorGradingLutSize", 32);
            // MSAA x4 : sur GPU tuile mobile le coût est surtout la
            // résolution ; levier de repli documenté = x2 si 60 FPS
            // n'est pas tenu sur appareil bas de gamme.
            SetInt(so, "m_MSAA", (int)MsaaQuality._4x);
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
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 3); // rim + fill + marge
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetInt(so, "m_AdditionalLightsShadowmapResolution",
                (int)UnityEngine.Rendering.Universal.ShadowResolution._512);
            // Ombres : 42 m en V4 (48 avant : le brouillard commence à
            // 30-42 m selon circuit, les ombres au-delà sont invisibles
            // dans la brume — la même shadow map 2048 couvre donc une
            // zone plus courte, ombres de contact héros/décor plus
            // nettes sans coût supplémentaire), 2 cascades resserrées sur le
            // héros (1.3.0 : 4 cascades coûtaient 4 passes d'ombre pour
            // un gain invisible au-delà de 20 m). AdaptiveQuality peut
            // resserrer encore la distance aux paliers bas.
            SetFloat(so, "m_ShadowDistance", 42f);
            SetInt(so, "m_ShadowCascadeCount", 2);
            // 3.1 : première cascade resserrée sur le héros/premier
            // plan (0,22 -> 0,16) : ombres de contact plus nettes là
            // où l'œil regarde, sans résolution supplémentaire.
            SetFloat(so, "m_Cascade2Split", 0.16f);
            SetVector2(so, "m_Cascade3Split", new Vector2(0.10f, 0.30f));
            SetVector3(so, "m_Cascade4Split", new Vector3(0.07f, 0.18f, 0.42f));
            SetFloat(so, "m_ShadowDepthBias", 1f);
            SetFloat(so, "m_ShadowNormalBias", 1f);
            SetFloat(so, "m_CascadeBorder", 0.18f);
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

        private static void SetVector2(SerializedObject so, string name, Vector2 value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.vector2Value = value;
            else Debug.LogWarning("[URP] Propriété absente (ignorée) : " + name);
        }

        private static void SetVector3(SerializedObject so, string name, Vector3 value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.vector3Value = value;
            else Debug.LogWarning("[URP] Propriété absente (ignorée) : " + name);
        }

        /// <summary>Profil d'asset miroir du profil runtime de
        /// GameBootstrap. Toujours ré-écrit (pas seulement à la création)
        /// pour qu'un ancien réglage ne survive pas à un re-setup.</summary>
        private static VolumeProfile EnsureVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            Bloom bloom;
            if (!profile.TryGet(out bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.88f);
            bloom.intensity.Override(0.62f);
            bloom.scatter.Override(0.70f);
            bloom.tint.Override(new Color(1f, 0.95f, 0.88f, 1f));
            bloom.highQualityFiltering.Override(false);
            EditorUtility.SetDirty(bloom);

            Vignette vignette;
            if (!profile.TryGet(out vignette)) vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.color.Override(new Color(0.02f, 0.035f, 0.10f, 1f));
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.45f);
            vignette.rounded.Override(true);
            EditorUtility.SetDirty(vignette);

            ColorAdjustments colors;
            if (!profile.TryGet(out colors)) colors = profile.Add<ColorAdjustments>(true);
            colors.active = true;
            colors.postExposure.Override(0.12f);
            colors.contrast.Override(23f);
            colors.saturation.Override(21f);
            EditorUtility.SetDirty(colors);

            Tonemapping tonemapping;
            if (!profile.TryGet(out tonemapping)) tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);
            EditorUtility.SetDirty(tonemapping);

            LiftGammaGain liftGammaGain;
            if (!profile.TryGet(out liftGammaGain))
                liftGammaGain = profile.Add<LiftGammaGain>(true);
            liftGammaGain.active = true;
            liftGammaGain.lift.Override(new Vector4(0.88f, 0.96f, 1.12f, -0.018f));
            liftGammaGain.gamma.Override(new Vector4(1.02f, 1.0f, 0.98f, 0.015f));
            liftGammaGain.gain.Override(new Vector4(1.05f, 1.0f, 0.93f, 0.02f));
            EditorUtility.SetDirty(liftGammaGain);

            WhiteBalance whiteBalance;
            if (!profile.TryGet(out whiteBalance)) whiteBalance = profile.Add<WhiteBalance>(true);
            whiteBalance.active = true;
            whiteBalance.temperature.Override(-6f);
            whiteBalance.tint.Override(1f);
            EditorUtility.SetDirty(whiteBalance);

            ChromaticAberration chroma;
            if (!profile.TryGet(out chroma)) chroma = profile.Add<ChromaticAberration>(true);
            chroma.active = true;
            chroma.intensity.Override(0.02f); // le runtime monte avec la vitesse
            EditorUtility.SetDirty(chroma);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>Ajoute le Volume global + post-traitement caméra à une
        /// scène générée (sans dupliquer un volume déjà présent).</summary>
        public static void AddGlobalVolumeToScene(VolumeProfile profile, Camera camera)
        {
            if (camera != null)
            {
                var camData = camera.gameObject.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null) camData = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.None; // MSAA du pipeline
                camData.renderShadows = true;
                camData.dithering = true;
                camData.volumeLayerMask = ~0;
            }
            if (profile == null) return;
            Volume volume = Object.FindAnyObjectByType<Volume>();
            if (volume == null)
            {
                var volumeGo = new GameObject("Global Volume");
                volume = volumeGo.AddComponent<Volume>();
            }
            volume.isGlobal = true;
            volume.priority = 0f; // le profil runtime (priorité 10) prime en jeu
            volume.weight = 1f;
            volume.profile = profile;
        }
    }
}
