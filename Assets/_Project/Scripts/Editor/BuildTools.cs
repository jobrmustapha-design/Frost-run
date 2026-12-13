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

        public static void BuildAndroidApk()
        {
            string output = OutputPath("build/Android/PereNoelDash.apk");
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            Build(BuildTarget.Android, output, BuildOptions.None);
        }

        public static void BuildAndroidAab()
        {
            string output = OutputPath("build/Android/PereNoelDash.aab");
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
