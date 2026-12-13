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

        [MenuItem("Frost Run/Build Android APK")]
        public static void BuildAndroidApkMenu() { BuildAndroidApk(); }

        [MenuItem("Frost Run/Build Android AAB (Play Store)")]
        public static void BuildAndroidAabMenu() { BuildAndroidAab(); }

        [MenuItem("Frost Run/Build iOS (projet Xcode)")]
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
            string output = OutputPath("build/Android/FrostRun.apk");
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
            string output = OutputPath("build/Android/FrostRun.aab");
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            Build(BuildTarget.Android, output, BuildOptions.None);
        }

        public static void BuildIos()
        {
            // Produit un projet Xcode (build/iOS) ; la compilation finale exige
            // macOS + Xcode + un compte Apple Developer (signature).
            string output = OutputPath("build/iOS");
            Build(BuildTarget.iOS, output, BuildOptions.None);
        }

        /// <summary>Build Linux standalone pour le playtest automatisé headless
        /// (captures/vidéo sous Xvfb, argument -playtest). Pas une cible store.</summary>
        public static void BuildLinuxPlaytest()
        {
            string output = OutputPath("build/LinuxPlaytest/FrostRun");
            Build(BuildTarget.StandaloneLinux64, output, BuildOptions.None);
        }

        private static string OutputPath(string fallback)
        {
            string env = Environment.GetEnvironmentVariable("BUILD_PATH");
            return string.IsNullOrEmpty(env) ? fallback : env;
        }

        private static void Build(BuildTarget target, string outputPath, BuildOptions options)
        {
            if (!ProjectSetup.EnsureProject(overwriteScenes: false, out string report))
                throw new InvalidOperationException(
                    "Build annulé : PereNoelDash.GameBootstrap introuvable.\n" + report);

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
