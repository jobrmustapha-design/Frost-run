// Père Noël Dash — BuildTools (Editor uniquement).
// Menus + méthodes statiques sans paramètre utilisables en CI :
//   Unity -batchmode -quit -projectPath . -executeMethod PereNoelDash.Editor.BuildTools.BuildAndroidApk
// Le chemin de sortie peut être forcé par la variable d'environnement BUILD_PATH
// (GameCI). Avant tout build, EnsureProject régénère les scènes manquantes :
// un clone frais (sans .unity commitées) produit donc un build complet.
// Si GameBootstrap est absent, le build ÉCHOUE volontairement (pas d'APK vide).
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
        private static void PreflightPackaging(BuildTarget target, string outputPath)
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
            if (bundleId != ProjectSetup.BundleId)
                throw new InvalidOperationException(
                    "Build annulé : bundle id '" + bundleId + "' != '" +
                    ProjectSetup.BundleId + "' (même package obligatoire " +
                    "pour les mises à jour et la signature).");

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
        private static void GuardStoreDefines(BuildTarget target, BuildOptions options)
        {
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

        private static void Build(BuildTarget target, string outputPath, BuildOptions options)
        {
            GuardStoreDefines(target, options);
            if (!ProjectSetup.EnsureProject(overwriteScenes: false, out string report))
                throw new InvalidOperationException(
                    "Build annulé : PereNoelDash.GameBootstrap introuvable.\n" + report);
            // Après EnsureProject (qui pose le bundle id) : vérifier
            // l'état réellement buildé, version incluse.
            PreflightPackaging(target, outputPath);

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
