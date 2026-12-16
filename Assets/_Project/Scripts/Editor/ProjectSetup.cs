// Père Noël Dash — ProjectSetup (Editor uniquement, dossier Editor/).
// Menu « Père Noël Dash/Setup Project » : crée les dossiers, génère les 3 scènes
// (Bootstrap / MainMenu / Gameplay) avec caméra + lumière + GameBootstrap du
// coordinateur (résolu par réflexion : PereNoelDash.GameBootstrap), enregistre
// les scènes dans EditorBuildSettings et règle PlayerSettings (portrait,
// Android minSdk 25 / target 36, iOS 15+, icône si présente).
// Idempotent : ne recrée pas une scène existante (voir menu Recreate pour forcer).
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PereNoelDash.Editor
{
    public static class ProjectSetup
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public const string BootstrapScene = ScenesFolder + "/Bootstrap.unity";
        public const string MainMenuScene = ScenesFolder + "/MainMenu.unity";
        public const string GameplayScene = ScenesFolder + "/Gameplay.unity";
        public const string BundleId = "com.aimadepractical.perenoeldash";
        public const string ProdProductName = "ELARUSH";
        // Variante DEV/STAGING corrective (agent 6) : package DISTINCT
        // suffixé .dev => coexiste avec la PROD sur le Redmi (données,
        // PlayerPrefs et droits isolés, aucun écrasement de la 5.0.1),
        // label « ELARUSH TEST » impossible à confondre sur l'écran
        // d'accueil. Posés UNIQUEMENT par BuildTools.ExportAndroidDevProject
        // le temps de l'export, puis restaurés : EnsureProject/ApplyPlayerSettings
        // ci-dessous restent 100 % PROD (défaut sûr).
        public const string DevBundleId = BundleId + ".dev";
        public const string DevProductName = "ELARUSH TEST";
        // Version DEV par défaut : corrective post-5.0.1, suffixe -test
        // obligatoire (garde BuildTools), versionCode > 15 (PROD 5.0.1).
        // Le namespace versionCode du package .dev est séparé de la PROD :
        // aucun impact sur la monotonie Play du package de production.
        // Surchargeables par FROST_DEV_VERSION_NAME / FROST_DEV_VERSION_CODE.
        public const string DevVersionName = "5.0.2-test";
        public const int DevVersionCode = 16;
        public const string IconPath = "Assets/_Project/Art/AppIcon.png";

        private static readonly string[] ScenePaths = { BootstrapScene, MainMenuScene, GameplayScene };

        private static readonly string[] Folders =
        {
            "Assets/_Project", "Assets/_Project/Art", "Assets/_Project/Audio",
            "Assets/_Project/Data", "Assets/_Project/Prefabs", "Assets/_Project/Resources",
            "Assets/_Project/Resources/Audio", "Assets/_Project/Resources/Fonts",
            "Assets/_Project/Scenes", "Assets/_Project/Scripts", "Assets/_Project/Settings",
        };

        [MenuItem("ELARUSH/Setup Project")]
        public static void SetupProjectMenu()
        {
            bool ok = EnsureProject(overwriteScenes: false, out string report);
            EditorUtility.DisplayDialog("ELARUSH — Setup",
                report + (ok ? "\n\nPrêt : ouvrez Bootstrap.unity puis Play." :
                               "\n\n⚠ GameBootstrap introuvable : vérifiez le code du coordinateur."),
                "OK");
        }

        /// <summary>Point d'entrée batchmode/CI (sans dialogue) :
        /// Unity -batchmode -quit -projectPath . -executeMethod PereNoelDash.Editor.ProjectSetup.SetupProjectBatch
        /// Code de sortie non nul si le setup échoue.</summary>
        public static void SetupProjectBatch()
        {
            bool ok = EnsureProject(overwriteScenes: false, out string report);
            Debug.Log("[SetupBatch] " + report);
            if (!ok)
                throw new InvalidOperationException(
                    "Setup batch échoué : GameBootstrap introuvable.\n" + report);
        }

        [MenuItem("ELARUSH/Recreate Scenes (overwrite)")]
        public static void RecreateScenesMenu()
        {
            if (!EditorUtility.DisplayDialog("Recréer les scènes ?",
                    "Les 3 scènes Bootstrap/MainMenu/Gameplay seront écrasées (le contenu est généré par code au runtime).",
                    "Recréer", "Annuler")) return;
            bool ok = EnsureProject(overwriteScenes: true, out string report);
            EditorUtility.DisplayDialog("ELARUSH — Setup", report, "OK");
            if (!ok) Debug.LogWarning("[Setup] GameBootstrap introuvable après recréation.");
        }

        /// <summary>Point d'entrée réutilisé par BuildTools/CI. Retourne false si
        /// le type PereNoelDash.GameBootstrap est absent (build à bloquer).</summary>
        public static bool EnsureProject(bool overwriteScenes, out string report)
        {
            var lines = new System.Text.StringBuilder();
            CreateFolders();
            lines.AppendLine("• Dossiers vérifiés.");

            VolumeProfile volumeProfile = UrpSetup.EnsureUrpAssets();
            lines.AppendLine(volumeProfile != null
                ? "• URP configuré et assigné (Graphics + Quality), volume global prêt."
                : "• ⚠ ÉCHEC configuration URP (voir Console).");

            Type bootstrapType = FindGameBootstrapType();
            if (bootstrapType == null)
                lines.AppendLine("• ⚠ Type PereNoelDash.GameBootstrap introuvable (placeholder créé).");

            foreach (string path in ScenePaths)
            {
                if (File.Exists(path) && !overwriteScenes)
                {
                    lines.AppendLine("• Scène conservée : " + path);
                    continue;
                }
                CreateScene(path, bootstrapType, volumeProfile);
                lines.AppendLine("• Scène générée : " + path);
            }

            AssetDatabase.Refresh();
            RegisterBuildScenes();
            lines.AppendLine("• EditorBuildSettings : Bootstrap, MainMenu, Gameplay (dans cet ordre).");

            ApplyPlayerSettings();
            lines.AppendLine("• PlayerSettings : portrait, " + BundleId + ", Android 24→35 ARM64 IL2CPP, iOS 15+.");

            AssetDatabase.SaveAssets();
            report = lines.ToString();
            Debug.Log("[Setup] " + report);
            return bootstrapType != null;
        }

        private static void CreateFolders()
        {
            foreach (string folder in Folders)
            {
                if (AssetDatabase.IsValidFolder(folder)) continue;
                string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                string leaf = Path.GetFileName(folder);
                if (!AssetDatabase.IsValidFolder(parent)) Directory.CreateDirectory(parent);
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }

        private static Type FindGameBootstrapType()
        {
            Type t = Type.GetType("PereNoelDash.GameBootstrap, Assembly-CSharp");
            if (t != null) return t;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try { t = asm.GetType("PereNoelDash.GameBootstrap"); }
                catch { t = null; }
                if (t != null) return t;
            }
            return null;
        }

        private static void CreateScene(string path, Type bootstrapType, VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0x10 / 255f, 0x1A / 255f, 0x38 / 255f, 1f); // MidnightNavy
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            camGo.transform.position = new Vector3(0f, 6f, -10f);
            camGo.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
            camGo.AddComponent<AudioListener>();

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.88f, 1f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Ambiance par défaut (les circuits règlent ensuite ciel/brouillard).
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.fogColor = new Color(0x27 / 255f, 0x4B / 255f, 0x7A / 255f, 1f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.6f, 0.9f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.3f, 0.45f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.12f, 0.2f, 1f);
            RenderSettings.sun = light;

            UrpSetup.AddGlobalVolumeToScene(volumeProfile, cam);

            var bootGo = new GameObject("GameBootstrap");
            if (bootstrapType != null && typeof(MonoBehaviour).IsAssignableFrom(bootstrapType))
                bootGo.AddComponent(bootstrapType);
            else
                Debug.LogWarning("[Setup] GameBootstrap absent : GameObject vide créé dans " + path);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("Échec de sauvegarde de la scène " + path);
        }

        private static void RegisterBuildScenes()
        {
            var scenes = new EditorBuildSettingsScene[ScenePaths.Length];
            for (int i = 0; i < ScenePaths.Length; i++)
                scenes[i] = new EditorBuildSettingsScene(ScenePaths[i], true);
            EditorBuildSettings.scenes = scenes;
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "AI Made Practical";
            PlayerSettings.productName = ProdProductName; // 4.0.2, nom validé par Mustapha
            // VERSION : ne JAMAIS la forcer ici (V4, agent 6). EnsureProject
            // est appelé avant chaque build ; l'ancien code réécrivait
            // 3.1.0/code 6 et aurait silencieusement rétrogradé la
            // 3.1.1/code 7 (et toute version future) au prochain build.
            // La version finale est posée par l'intégrateur dans
            // ProjectSettings, pas par le setup.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // Le code utilise l'ancien Input (swipe/clavier) + uGUI :
            // activeInputHandler = 2 (Both), sinon exception runtime Unity 6.
            var playerSettings = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var inputProp = playerSettings.FindProperty("activeInputHandler");
            if (inputProp != null) { inputProp.intValue = 2; playerSettings.ApplyModifiedPropertiesWithoutUndo(); }
            PlayerSettings.runInBackground = true; // playtest/captures sans focus (mobile : cycle de vie géré par l'OS)

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleId);
            // Android.bundleVersionCode : laissé tel quel (voir ci-dessus,
            // monotonie des codes = responsabilité de l'intégrateur).
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            // API 36 (Android 16) : exigence Play depuis le 31/08/2026 pour
            // toute nouvelle app / mise à jour (extension expirée le
            // 01/11/2026). Unity 6000.3.30f1 + SDK android-36 installés :
            // compatible. Voir docs/store/KEYSTORE_PLAY_PROCEDURE_FR.md.
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard);

            PlayerSettings.iOS.targetOSVersionString = "15.0";
            // iOS.buildNumber : laissé tel quel (même raison que ci-dessus ;
            // App Store Connect exige un numéro croissant par version).
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.iOS, ApiCompatibilityLevel.NET_Standard);

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                // ELARUSH 4.0.2 : icônes Android par type — legacy pleine
                // page, round 92 % (têtes dans le cercle), adaptative
                // foreground logo 62 % (zone sûre) + fond glacé. Générées
                // par tools/identity/generate_elarush.py.
                var round = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/_Project/Art/Identity/round_icon_1024.png");
                var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/_Project/Art/Identity/adaptive_foreground_432.png");
                var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/_Project/Art/Identity/adaptive_background_432.png");
                // API Unity 6 : un appel par type d'icône Android.
                var kinds = new[]
                {
                    UnityEditor.Android.AndroidPlatformIconKind.Legacy,
                    UnityEditor.Android.AndroidPlatformIconKind.Round,
                    UnityEditor.Android.AndroidPlatformIconKind.Adaptive,
                };
                foreach (var kind in kinds)
                {
                    PlatformIcon[] platformIcons = PlayerSettings
                        .GetPlatformIcons(UnityEditor.Build.NamedBuildTarget.Android, kind);
                    foreach (PlatformIcon platformIcon in platformIcons)
                    {
                        if (kind == UnityEditor.Android.AndroidPlatformIconKind.Adaptive
                            && fg != null && bg != null)
                            // Ordre Unity : (background, foreground).
                            // Inversé = fond glacé opaque PAR-DESSUS le
                            // logo => icône blanche (bug 4.1.1 Redmi).
                            platformIcon.SetTextures(bg, fg);
                        else if (kind == UnityEditor.Android.AndroidPlatformIconKind.Round
                                 && round != null)
                            platformIcon.SetTextures(round);
                        else
                            platformIcon.SetTextures(icon);
                    }
                    PlayerSettings.SetPlatformIcons(
                        UnityEditor.Build.NamedBuildTarget.Android, kind, platformIcons);
                }
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.iOS, new[] { icon }, IconKind.Any);
            }
            else
            {
                Debug.LogWarning("[Setup] Icône absente : " + IconPath);
            }

            // Splash Android ELARUSH (1080x1920 navy + carte logo).
            var splash = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Art/Identity/splash_elarush.png");
            if (splash != null)
            {
                var splashProp = playerSettings.FindProperty("androidSplashScreen");
                if (splashProp != null)
                {
                    splashProp.objectReferenceValue = splash;
                    playerSettings.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }
}
