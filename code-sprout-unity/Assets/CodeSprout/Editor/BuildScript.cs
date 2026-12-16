using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CodeSprout.Editor
{
    /// <summary>
    /// Command-line Android build. The game builds its whole UI from code, so the only scene is an
    /// empty one that this script creates on first run.
    ///
    /// Usage (CI or a terminal):
    ///   Unity -batchmode -quit -projectPath code-sprout-unity \
    ///     -executeMethod CodeSprout.Editor.BuildScript.BuildAndroid \
    ///     -customBuildPath Build/CodeSprout.apk [-androidExportType androidAppBundle] \
    ///     [-androidKeystoreName path.jks -androidKeystorePass … -androidKeyaliasName … -androidKeyaliasPass …] \
    ///     [-versionName 1.0.0 -versionCode 1]
    /// </summary>
    public static class BuildScript
    {
        public const string ScenePath = "Assets/CodeSprout/Scenes/Main.unity";

        [MenuItem("CodeSprout/Build Android APK")]
        public static void BuildFromMenu() => Build("Build/CodeSprout.apk", false);

        public static void BuildAndroid()
        {
            var args = Environment.GetCommandLineArgs();
            bool bundle = Arg(args, "-androidExportType") == "androidAppBundle";
            string path = Arg(args, "-customBuildPath") ?? (bundle ? "Build/CodeSprout.aab" : "Build/CodeSprout.apk");
            // game-ci passes a folder-like path without an extension; give it one.
            if (!path.EndsWith(".apk") && !path.EndsWith(".aab")) path += bundle ? ".aab" : ".apk";

            string keystore = Arg(args, "-androidKeystoreName");
            // CI always names a keystore; only sign with it when the file was actually provided.
            if (!string.IsNullOrEmpty(keystore) && File.Exists(keystore))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = Arg(args, "-androidKeystorePass");
                PlayerSettings.Android.keyaliasName = Arg(args, "-androidKeyaliasName");
                PlayerSettings.Android.keyaliasPass = Arg(args, "-androidKeyaliasPass");
            }
            string versionName = Arg(args, "-versionName");
            if (!string.IsNullOrEmpty(versionName)) PlayerSettings.bundleVersion = versionName;
            if (int.TryParse(Arg(args, "-versionCode"), out int code)) PlayerSettings.Android.bundleVersionCode = code;

            int exit = Build(path, bundle);
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        /// <summary>
        /// Builds a Linux desktop player in a phone-shaped window. CI runs it under a virtual display
        /// with <c>-codesprout-screenshots</c> to capture the screenshots in docs/screenshots.
        /// </summary>
        public static void BuildLinuxForScreenshots()
        {
            var args = Environment.GetCommandLineArgs();
            string path = Arg(args, "-customBuildPath") ?? "Build/Linux/CodeSprout.x86_64";
            if (!path.EndsWith(".x86_64")) path += ".x86_64";
            EnsureScene();
            ApplyPlayerSettings();
            var standalone = NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 2340;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });
            Debug.Log($"CodeSprout Linux build {report.summary.result} → {path}");
            int exit = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1;
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        private static int Build(string path, bool bundle)
        {
            EnsureScene();
            ApplyPlayerSettings();
            EditorUserBuildSettings.buildAppBundle = bundle;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"CodeSprout build {summary.result}: {summary.totalSize} bytes, {summary.totalErrors} errors → {path}");
            return summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1;
        }

        /// <summary>Creates the empty main scene if it is missing and registers it.</summary>
        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        public static void ApplyPlayerSettings()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "avgogames";
            PlayerSettings.productName = "CodeSprout";
            PlayerSettings.SetApplicationIdentifier(android, "com.avgogames.codesprout");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0xFF, 0xF7, 0xEA, 0xFF);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = "1.0.0";
        }

        private static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
