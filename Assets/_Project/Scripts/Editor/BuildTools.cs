// Père Noël Dash — BuildTools (Editor uniquement).
// Menus + méthodes statiques sans paramètre utilisables en CI :
//   Unity -batchmode -quit -projectPath . -executeMethod PereNoelDash.Editor.BuildTools.BuildAndroidApk
// Le chemin de sortie peut être forcé par la variable d'environnement BUILD_PATH
// (GameCI). Avant tout build, EnsureProject régénère les scènes manquantes :
// un clone frais (sans .unity commitées) produit donc un build complet.
// Si GameBootstrap est absent, le build ÉCHOUE volontairement (pas d'APK vide).
// Variante DEV séparée : ExportAndroidDevProject (package .dev, label
// « ELARUSH TEST », FROST_DEV, Release non-debug, build/AndroidExportDev),
// voir docs/BUILD_DEV_TEST.md. Les builds PROD restent le défaut sûr.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PereNoelDash.Editor
{
    public static class BuildTools
    {
        private static readonly string[] Scenes =
        {
            ProjectSetup.BootstrapScene, ProjectSetup.MainMenuScene, ProjectSetup.GameplayScene,
        };

        [MenuItem("ELARUSH/Build Android APK")]
        public static void BuildAndroidApkMenu() { BuildAndroidApk(); }

        [MenuItem("ELARUSH/Build Android AAB (Play Store)")]
        public static void BuildAndroidAabMenu() { BuildAndroidAab(); }

        [MenuItem("ELARUSH/Export Android DEV (ELARUSH TEST, package .dev)")]
        public static void ExportAndroidDevProjectMenu() { ExportAndroidDevProject(); }

        [MenuItem("ELARUSH/Build iOS (projet Xcode)")]
        public static void BuildIosMenu() { BuildIos(); }

        // Le module Android installé par Unity CLI peut imbriquer le NDK
        // (NDK/android-ndk-rXXc) : Unity le déclare alors "not found".
        // On pointe explicitement les racines SDK/NDK/JDK embarquées si présentes.
        private static void FixAndroidToolPaths()
        {
            string androidPlayer = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines", "AndroidPlayer");
            string sdk = Environment.GetEnvironmentVariable("FROST_ANDROID_SDK");
            if (string.IsNullOrEmpty(sdk) || !Directory.Exists(sdk))
                sdk = Path.Combine(androidPlayer, "SDK");
            string jdk = Path.Combine(androidPlayer, "OpenJDK");
            string ndk = Path.Combine(androidPlayer, "NDK");
            if (!File.Exists(Path.Combine(ndk, "ndk-build")) && Directory.Exists(ndk))
            {
                foreach (string sub in Directory.GetDirectories(ndk, "android-ndk-*"))
                {
                    if (File.Exists(Path.Combine(sub, "ndk-build"))) { ndk = sub; break; }
                }
            }
            if (Directory.Exists(sdk)) EditorPrefs.SetString("AndroidSdkRoot", sdk);
            if (Directory.Exists(jdk)) EditorPrefs.SetString("JdkPath", jdk);
            if (Directory.Exists(ndk)) EditorPrefs.SetString("AndroidNdkRoot", ndk);
            Debug.Log("[Build] Android SDK=" + sdk + " NDK=" + ndk + " JDK=" + jdk);
        }

        public static void BuildAndroidApk()
        {
            FixAndroidToolPaths();
            string output = OutputPath("build/Android/Elarush.apk");
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            Build(BuildTarget.Android, output, BuildOptions.None);
        }

        /// <summary>Exporte le projet Gradle Android (packaging manuel si
        /// le daemon Gradle est bloqué par le proxy de cet environnement).</summary>
        public static void ExportAndroidProject()
        {
            FixAndroidToolPaths();
            string output = OutputPath("build/AndroidExport");
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
            Build(BuildTarget.Android, output, BuildOptions.None);
        }

        // ==============================================================
        // EXPORT DEV SÉPARÉ (correctif post-5.0.1, agent 6).
        //
        // But : un APK de test qui COEXISTE avec la PROD 5.0.1 sur le
        // Redmi de Mustapha, sans jamais l'écraser ni partager ses
        // données/droits :
        //   - package  com.aimadepractical.perenoeldash.dev (.dev)
        //   - label    « ELARUSH TEST » (productName)
        //   - symbole  FROST_DEV (EnvironmentConfig => DEV : OWNER,
        //     grants TEST, unités AdMob de test)
        //   - version  5.0.2-test / versionCode 16 par défaut
        //     (FROST_DEV_VERSION_NAME / FROST_DEV_VERSION_CODE)
        //   - Release NON-debug (BuildOptions.None : pas de
        //     Development, perf représentative, Debug.isDebugBuild
        //     false) mais environnement DEV via le symbole.
        //   - export dans build/AndroidExportDev, JAMAIS
        //     build/AndroidExport (export PROD de référence du gate
        //     il2cpp/metadata de package.py).
        //
        // EnsureProject force l'identité PROD avant chaque build
        // (défaut sûr) : l'identité DEV est donc posée APRÈS, vérifiée
        // par GuardDevCoherence, puis les PlayerSettings d'origine
        // sont restaurés dans un finally (succès OU échec) pour que
        // ProjectSettings.asset revienne à l'état PROD commité.
        // Toute incohérence package/label/symbole/version REFUSE
        // l'export : un binaire DEV sous package PROD (ou l'inverse)
        // ne doit jamais pouvoir être produit par cet outil.
        // ==============================================================
        public static void ExportAndroidDevProject()
        {
            FixAndroidToolPaths();
            string output = OutputPath("build/AndroidExportDev");
            string normalized = output.Replace('\\', '/').TrimEnd('/');
            if (normalized.EndsWith("build/AndroidExport",
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    "Export DEV annulé : sortie '" + output + "' = export " +
                    "PROD de référence. Utiliser build/AndroidExportDev " +
                    "(BUILD_PATH) pour ne pas écraser l'export PROD.");

            string versionName = Environment.GetEnvironmentVariable(
                "FROST_DEV_VERSION_NAME");
            if (string.IsNullOrEmpty(versionName))
                versionName = ProjectSetup.DevVersionName;
            int versionCode = ProjectSetup.DevVersionCode;
            string versionCodeEnv = Environment.GetEnvironmentVariable(
                "FROST_DEV_VERSION_CODE");
            if (!string.IsNullOrEmpty(versionCodeEnv)
                && !int.TryParse(versionCodeEnv, out versionCode))
                throw new InvalidOperationException(
                    "Export DEV annulé : FROST_DEV_VERSION_CODE='" +
                    versionCodeEnv + "' n'est pas un entier.");

            var snapshot = PlayerSettingsSnapshot.Capture();
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
                Build(BuildTarget.Android, output, BuildOptions.None,
                    devVariant: true,
                    devVersionName: versionName,
                    devVersionCode: versionCode);
            }
            finally
            {
                snapshot.Restore();
                Debug.Log("[Build DEV] PlayerSettings restaurés (PROD) : " +
                    "productName=" + PlayerSettings.productName +
                    " bundleId=" + PlayerSettings.GetApplicationIdentifier(
                        BuildTargetGroup.Android) +
                    " version=" + PlayerSettings.bundleVersion +
                    " versionCode=" +
                    PlayerSettings.Android.bundleVersionCode +
                    " defines='" + PlayerSettings
                        .GetScriptingDefineSymbolsForGroup(
                            BuildTargetGroup.Android) + "'");
            }
        }

        // Pose l'identité DEV. Appelé par Build() APRÈS EnsureProject
        // (qui vient de forcer l'identité PROD) et AVANT le pré-vol.
        private static void ApplyDevIdentity(string versionName, int versionCode)
        {
            PlayerSettings.productName = ProjectSetup.DevProductName;
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android, ProjectSetup.DevBundleId);
            PlayerSettings.bundleVersion = versionName;
            PlayerSettings.Android.bundleVersionCode = versionCode;

            // FROST_DEV seul : retirer tout symbole d'environnement
            // concurrent (PRODUCTION/STAGING gagneraient sur DEV dans
            // EnvironmentConfig.Resolve et fermeraient OWNER/TEST).
            string defines = PlayerSettings
                .GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
            var kept = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(defines))
            {
                foreach (string symbol in defines.Split(';'))
                {
                    string trimmed = symbol.Trim();
                    if (trimmed.Length == 0
                        || trimmed == "FROST_DEV"
                        || trimmed == "FROST_STAGING"
                        || trimmed == "FROST_ENV_STAGING"
                        || trimmed == "FROST_PRODUCTION")
                        continue;
                    kept.Add(trimmed);
                }
            }
            kept.Add("FROST_DEV");
            PlayerSettings.SetScriptingDefineSymbolsForGroup(
                BuildTargetGroup.Android, string.Join(";", kept));
        }

        // Garde de cohérence DEV : les quatre marqueurs doivent être
        // présents ENSEMBLE, sinon refus. C'est elle qui autorise
        // l'exception à GuardStoreDefines (Release + FROST_DEV) :
        // l'exception n'existe que sous package .dev + label TEST.
        private static void GuardDevCoherence()
        {
            string bundleId = PlayerSettings.GetApplicationIdentifier(
                BuildTargetGroup.Android);
            if (bundleId != ProjectSetup.DevBundleId)
                throw new InvalidOperationException(
                    "Export DEV annulé : package '" + bundleId + "' != '" +
                    ProjectSetup.DevBundleId + "'. Un build FROST_DEV " +
                    "sous le package PROD écraserait la 5.0.1 sur le " +
                    "Redmi : refusé.");
            if (PlayerSettings.productName != ProjectSetup.DevProductName)
                throw new InvalidOperationException(
                    "Export DEV annulé : label '" +
                    PlayerSettings.productName + "' != '" +
                    ProjectSetup.DevProductName + "' (confusion PROD/TEST " +
                    "sur l'écran d'accueil).");
            string defines = PlayerSettings
                .GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
            bool hasDev = false;
            if (!string.IsNullOrEmpty(defines))
            {
                foreach (string symbol in defines.Split(';'))
                {
                    string trimmed = symbol.Trim();
                    if (trimmed == "FROST_DEV") hasDev = true;
                    if (trimmed == "FROST_STAGING"
                        || trimmed == "FROST_ENV_STAGING"
                        || trimmed == "FROST_PRODUCTION")
                        throw new InvalidOperationException(
                            "Export DEV annulé : symbole concurrent '" +
                            trimmed + "' présent ('" + defines + "') : " +
                            "il fermerait l'environnement DEV.");
                }
            }
            if (!hasDev)
                throw new InvalidOperationException(
                    "Export DEV annulé : FROST_DEV absent des Scripting " +
                    "Define Symbols Android ('" + defines + "'). Sans " +
                    "lui, ce Release serait PRODUCTION sous package .dev.");
            string version = PlayerSettings.bundleVersion;
            if (string.IsNullOrEmpty(version)
                || (!version.EndsWith("-test", StringComparison.Ordinal)
                    && !version.EndsWith("-dev", StringComparison.Ordinal)))
                throw new InvalidOperationException(
                    "Export DEV annulé : version '" + version + "' sans " +
                    "suffixe -test/-dev (ex. " +
                    ProjectSetup.DevVersionName + ").");
            if (PlayerSettings.Android.bundleVersionCode <= 15)
                throw new InvalidOperationException(
                    "Export DEV annulé : versionCode " +
                    PlayerSettings.Android.bundleVersionCode +
                    " <= 15 (PROD 5.0.1). Poser FROST_DEV_VERSION_CODE " +
                    "> 15, croissant à chaque export DEV livré.");
            if (PlayerSettings.Android.targetSdkVersion
                    != AndroidSdkVersions.AndroidApiLevel36)
                throw new InvalidOperationException(
                    "Export DEV annulé : targetSdk " +
                    PlayerSettings.Android.targetSdkVersion +
                    " != 36 (alignement PROD/Play).");
            if (PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android)
                    != ScriptingImplementation.IL2CPP)
                throw new InvalidOperationException(
                    "Export DEV annulé : backend != IL2CPP.");
            Debug.Log("[Build DEV] Cohérence OK : package=" + bundleId +
                " label=" + PlayerSettings.productName +
                " version=" + version +
                " versionCode=" + PlayerSettings.Android.bundleVersionCode +
                " defines='" + defines + "' targetSdk=36 IL2CPP " +
                "Release non-debug.");
        }

        // Instantané/restauration des PlayerSettings touchés par
        // l'export DEV (et par EnsureProject) : l'arbre doit revenir
        // exactement à l'état PROD commité après l'export.
        private struct PlayerSettingsSnapshot
        {
            private string productName;
            private string bundleVersion;
            private int androidVersionCode;
            private string androidBundleId;
            private string iosBundleId;
            private string androidDefines;

            public static PlayerSettingsSnapshot Capture()
            {
                return new PlayerSettingsSnapshot
                {
                    productName = PlayerSettings.productName,
                    bundleVersion = PlayerSettings.bundleVersion,
                    androidVersionCode =
                        PlayerSettings.Android.bundleVersionCode,
                    androidBundleId = PlayerSettings
                        .GetApplicationIdentifier(BuildTargetGroup.Android),
                    iosBundleId = PlayerSettings
                        .GetApplicationIdentifier(BuildTargetGroup.iOS),
                    androidDefines = PlayerSettings
                        .GetScriptingDefineSymbolsForGroup(
                            BuildTargetGroup.Android),
                };
            }

            public void Restore()
            {
                PlayerSettings.productName = productName;
                PlayerSettings.bundleVersion = bundleVersion;
                PlayerSettings.Android.bundleVersionCode = androidVersionCode;
                PlayerSettings.SetApplicationIdentifier(
                    BuildTargetGroup.Android, androidBundleId);
                PlayerSettings.SetApplicationIdentifier(
                    BuildTargetGroup.iOS, iosBundleId);
                PlayerSettings.SetScriptingDefineSymbolsForGroup(
                    BuildTargetGroup.Android, androidDefines ?? "");
                AssetDatabase.SaveAssets();
            }
        }

        public static void BuildAndroidAab()
        {
            FixAndroidToolPaths();
            string output = OutputPath("build/Android/Elarush.aab");
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            Build(BuildTarget.Android, output, BuildOptions.None);
        }

        public static void BuildIos()
        {
            // Produit un projet Xcode (build/iOS) ; la compilation finale exige
            // macOS + Xcode + un compte Apple Developer (signature).
            // HONNÊTETÉ V4 : exporter le projet Xcode n'est PAS compiler
            // ni signer une Release iOS. Voir docs/V4_AGENT6_QA_IOS.md.
            Debug.LogWarning("[Build] iOS : export du projet Xcode uniquement. " +
                "Compilation/signature/TestFlight exigent un Mac + Xcode + " +
                "un compte Apple Developer. Aucune Release iOS n'est produite ici.");
            string output = OutputPath("build/iOS");
            Build(BuildTarget.iOS, output, BuildOptions.None);
        }

        /// <summary>Build Linux standalone pour le playtest automatisé headless
        /// (captures/vidéo sous Xvfb, argument -playtest). Pas une cible store.</summary>
        public static void BuildLinuxPlaytest()
        {
            string output = OutputPath("build/LinuxPlaytest/Elarush");
            // Development : environnement DEV (grants TEST + QA -qa31).
            // Les builds Android/iOS restent release => PRODUCTION.
            Build(BuildTarget.StandaloneLinux64, output,
                BuildOptions.Development);
        }

        private static string OutputPath(string fallback)
        {
            string env = Environment.GetEnvironmentVariable("BUILD_PATH");
            return string.IsNullOrEmpty(env) ? fallback : env;
        }

        // Pré-vol packaging (V4, agent 6) : attraper AVANT le build les
        // erreurs qui ont déjà coûté une livraison (régression 3.1.0 :
        // APK non installable). Le contrôle resources.arsc STORED se
        // fait après packaging par tools/validation/check_apk_packaging.py
        // (gate obligatoire de l'intégrateur, voir rapport agent 6).
        private static void PreflightPackaging(BuildTarget target, string outputPath,
            bool devVariant = false)
        {
            string ext = Path.GetExtension(outputPath).ToLowerInvariant();
            if (target == BuildTarget.Android &&
                EditorUserBuildSettings.buildAppBundle &&
                !EditorUserBuildSettings.exportAsGoogleAndroidProject &&
                ext != ".aab")
                throw new InvalidOperationException(
                    "Build annulé : buildAppBundle actif mais sortie '" +
                    outputPath + "' sans extension .aab.");
            if (target == BuildTarget.Android &&
                !EditorUserBuildSettings.buildAppBundle &&
                !EditorUserBuildSettings.exportAsGoogleAndroidProject &&
                ext != ".apk")
                throw new InvalidOperationException(
                    "Build annulé : APK attendu mais sortie '" + outputPath +
                    "' sans extension .apk (un APK renommé casse " +
                    "l'installation et les outils de vérification).");

            string bundleId = PlayerSettings.GetApplicationIdentifier(
                target == BuildTarget.iOS
                    ? BuildTargetGroup.iOS
                    : BuildTargetGroup.Android);
            if (devVariant)
            {
                // Variante DEV : package .dev + label TEST + FROST_DEV
                // + version -test/-dev, tous ensemble ou refus.
                if (target != BuildTarget.Android)
                    throw new InvalidOperationException(
                        "Build annulé : variante DEV réservée à Android.");
                GuardDevCoherence();
            }
            else
            {
                if (bundleId != ProjectSetup.BundleId)
                    throw new InvalidOperationException(
                        "Build annulé : bundle id '" + bundleId + "' != '" +
                        ProjectSetup.BundleId + "' (même package obligatoire " +
                        "pour les mises à jour et la signature ; le package " +
                        ".dev est réservé à ExportAndroidDevProject).");
                // Symétrique : un label TEST ne doit jamais partir en PROD.
                if (target == BuildTarget.Android
                    && PlayerSettings.productName
                        != ProjectSetup.ProdProductName)
                    throw new InvalidOperationException(
                        "Build annulé : label '" +
                        PlayerSettings.productName + "' != '" +
                        ProjectSetup.ProdProductName + "' pour un build " +
                        "PROD (le label TEST est réservé à la variante DEV).");
            }

            Debug.Log("[Build] Pré-vol OK : cible=" + target +
                      " sortie=" + outputPath +
                      " bundleId=" + bundleId +
                      " version=" + PlayerSettings.bundleVersion +
                      " androidVersionCode=" +
                      PlayerSettings.Android.bundleVersionCode +
                      " iosBuildNumber=" + PlayerSettings.iOS.buildNumber);
        }

        // Garde store (5.0.1) : un build Android/iOS non-Development
        // est une cible store (PRODUCTION). Un symbole DEV/STAGING
        // oublié dans les Scripting Define Symbols rouvrirait les
        // outils OWNER / grants TEST / IDs AdMob de test dans le
        // binaire livré : on refuse le build au lieu de le produire.
        // Le build Linux playtest (Development) n'est pas concerné.
        private static void GuardStoreDefines(BuildTarget target, BuildOptions options,
            bool devVariant = false)
        {
            // Exception DEV unique et étroite : ExportAndroidDevProject
            // (package .dev + label TEST + FROST_DEV vérifiés ensemble
            // par GuardDevCoherence au pré-vol, avant BuildPlayer).
            // Tout autre build Android/iOS Release avec FROST_DEV reste
            // refusé ci-dessous.
            if (devVariant) return;
            bool storeTarget = target == BuildTarget.Android
                || target == BuildTarget.iOS;
            if (!storeTarget
                || (options & BuildOptions.Development) != 0) return;
            BuildTargetGroup group = target == BuildTarget.iOS
                ? BuildTargetGroup.iOS : BuildTargetGroup.Android;
            string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
            if (string.IsNullOrEmpty(defines)) return;
            string[] forbidden =
            {
                "FROST_DEV", "FROST_STAGING", "FROST_ENV_STAGING",
            };
            foreach (string symbol in defines.Split(';'))
            {
                string trimmed = symbol.Trim();
                foreach (string bad in forbidden)
                {
                    if (trimmed == bad)
                        throw new InvalidOperationException(
                            "Build store annulé : symbole '" + bad +
                            "' présent dans les Scripting Define Symbols " +
                            group + " ('" + defines + "'). Retirer les " +
                            "symboles DEV/STAGING avant un build store " +
                            "(ils rouvrent OWNER/TEST/AdMob test).");
                }
            }
        }

        private static void Build(BuildTarget target, string outputPath, BuildOptions options,
            bool devVariant = false, string devVersionName = null, int devVersionCode = 0)
        {
            GuardStoreDefines(target, options, devVariant);
            if (!ProjectSetup.EnsureProject(overwriteScenes: false, out string report))
                throw new InvalidOperationException(
                    "Build annulé : PereNoelDash.GameBootstrap introuvable.\n" + report);
            // EnsureProject vient de forcer l'identité PROD : la
            // variante DEV pose la sienne par-dessus, ici seulement.
            if (devVariant)
                ApplyDevIdentity(devVersionName, devVersionCode);
            // Après EnsureProject (qui pose le bundle id) : vérifier
            // l'état réellement buildé, version incluse.
            PreflightPackaging(target, outputPath, devVariant);

            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var buildOptions = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = outputPath,
                target = target,
                options = options,
            };

            Debug.Log("[Build] " + target + " → " + outputPath);
            BuildReport result = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = result.summary;
            Debug.Log("[Build] Résultat : " + summary.result +
                      " | erreurs : " + summary.totalErrors +
                      " | taille : " + summary.totalSize + " octets" +
                      " | durée : " + summary.totalTime);

            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(
                    "Build " + target + " échoué : " + summary.result +
                    " (" + summary.totalErrors + " erreurs). Voir le log Unity.");
        }
    }
}
