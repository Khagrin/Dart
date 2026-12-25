using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DartsProCareer.Editor
{
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Darts Pro Career/Configure Project")]
        public static void ConfigureProject()
        {
            PlayerSettings.companyName = "Gospodarze Darta";
            PlayerSettings.productName = "Darts Pro Career";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "pl.gospodarzedarta.dartsprocareer");
            PlayerSettings.bundleVersion = "2.2.1";
            PlayerSettings.Android.bundleVersionCode = 10;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            // Single universal APK (not per-architecture splits / AAB), signed
            // with the debug keystore so it installs directly on a phone.
            // A Play Store release would need a private release keystore.
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
            PlayerSettings.Android.useCustomKeystore = false;
            // Legacy Input for uGUI StandaloneInputModule on Android.
            var playerSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (playerSettings != null && playerSettings.Length > 0)
            {
                var serialized = new SerializedObject(playerSettings[0]);
                var activeInput = serialized.FindProperty("activeInputHandler");
                if (activeInput != null) activeInput.intValue = 0; // Legacy Input (uGUI); Both is unsupported on Android
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            // Only point Unity at bundled Android tools when they actually
            // exist (GameCI image layout can differ); otherwise keep the
            // editor's own configured SDK/NDK/JDK paths.
            string androidPlayer = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            string sdk = Path.Combine(androidPlayer, "SDK");
            string ndk = Path.Combine(androidPlayer, "NDK");
            string jdk = Path.Combine(androidPlayer, "OpenJDK");
            if (Directory.Exists(sdk)) EditorPrefs.SetString("AndroidSdkRoot", sdk);
            if (Directory.Exists(ndk)) EditorPrefs.SetString("AndroidNdkRoot", ndk);
            if (Directory.Exists(jdk)) EditorPrefs.SetString("JdkPath", jdk);
            Debug.Log("Android tools: SDK=" + EditorPrefs.GetString("AndroidSdkRoot") +
                      " NDK=" + EditorPrefs.GetString("AndroidNdkRoot") +
                      " JDK=" + EditorPrefs.GetString("JdkPath"));
            EnsureScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Darts Pro Career project configured.");
        }

        public static void EnsureScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var bootstrap = new GameObject("DartsProCareerBootstrap");
                bootstrap.AddComponent<GameController>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Darts Pro Career/Build Android APK")]
        public static void BuildAndroidCi()
        {
            // GameCI treats a custom build method as successful when Unity
            // exits with code 0, so fail explicitly and loudly in CI.
            try { BuildAndroid(); }
            catch (Exception e)
            {
                Debug.LogError("CI Android build failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        public static void BuildAndroid()
        {
            ConfigureProject();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "DartsProCareer.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Android build result: " + report.summary.result +
                      " size=" + report.summary.totalSize +
                      " errors=" + report.summary.totalErrors +
                      " warnings=" + report.summary.totalWarnings +
                      " output=" + output);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Android build failed: " + report.summary.result);
            var apk = new FileInfo(output);
            if (!apk.Exists || apk.Length < 1024 * 1024)
                throw new Exception("Android build reported success but APK is missing/tiny: " + output);
            Debug.Log("APK ready: " + output + " (" + apk.Length + " bytes)");
        }

        // Lekka wersja tylko do testu na emulatorze x86_64 (Mono, bez IL2CPP).
        // Nie zmienia wersji telefonowej: ConfigureProject() przywraca ARM64/IL2CPP przy kazdym buildzie telefonu.
        public static void BuildAndroidEmulatorTest()
        {
            ConfigureProject();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.Mono2x);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.X86_64;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.Disabled);
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "DartsProCareer-test-x86.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Emulator test build result: " + report.summary.result +
                      " size=" + report.summary.totalSize +
                      " errors=" + report.summary.totalErrors +
                      " output=" + output);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Emulator test build failed: " + report.summary.result);
        }
    }
}
