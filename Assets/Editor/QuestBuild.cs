using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

public static class QuestBuild
{
    private const string ScenePath = "Assets/Practica.unity";
    private const string SettingsPath = "Assets/XRGeneralSettings.asset";

    [InitializeOnLoadMethod]
    private static void PrepareOnFirstOpen()
    {
        if (!Application.isBatchMode && !File.Exists(SettingsPath))
            EditorApplication.delayCall += Configure;
    }

    [MenuItem("Soldadura/Abrir y probar práctica")]
    private static void OpenAndPlay()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Soldadura/Preparar proyecto Quest")]
    public static void Configure()
    {
        const BuildTargetGroup group = BuildTargetGroup.Android;
        var settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }

        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
        if (!settings.HasSettingsForBuildTarget(group))
            settings.CreateDefaultSettingsForBuildTarget(group);
        if (!settings.HasManagerSettingsForBuildTarget(group))
            settings.CreateDefaultManagerSettingsForBuildTarget(group);
        var general = settings.SettingsForBuildTarget(group);
        general.InitManagerOnStart = true;
        var manager = settings.ManagerSettingsForBuildTarget(group);
        if (!XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, group))
            throw new InvalidOperationException("No se pudo asignar OpenXR a Android.");

        FeatureHelpers.RefreshFeatures(group);
        EnableFeature(group, "com.unity.openxr.feature.metaquest");
        EnableFeature(group, "com.meta.openxr.feature.metaxr");
        EnableFeature(group, "com.unity.openxr.feature.input.oculustouch");
        EnableFeature(group, "com.unity.openxr.feature.meta-display-utilities");
        foreach (string capability in new[] { "session", "camera", "plane", "bounding-boxes", "anchor", "mesh" })
            EnableFeature(group, "com.unity.openxr.feature.arfoundation-meta-" + capability);
        var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        openXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        EditorUtility.SetDirty(openXR);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(settings);

        var metaConfig = OVRProjectConfig.CachedProjectConfig;
        metaConfig.insightPassthroughSupport = OVRProjectConfig.FeatureSupport.Required;
        metaConfig.sceneSupport = OVRProjectConfig.FeatureSupport.Supported;
        OVRProjectConfig.CommitProjectConfig(metaConfig);

        PlayerSettings.productName = "Soldadura XR E4";
        PlayerSettings.bundleVersion = "0.4.1";
        PlayerSettings.Android.bundleVersionCode = 401;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "cl.taller.soldadurae4");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        QualitySettings.antiAliasing = 2;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Práctica de soldadura").AddComponent<WeldingPractice>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    private static void EnableFeature(BuildTargetGroup group, string featureId)
    {
        var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, featureId);
        if (feature == null)
            throw new InvalidOperationException("Falta la función OpenXR " + featureId);
        feature.enabled = true;
        EditorUtility.SetDirty(feature);
    }

    private static void ConfigureAndroidTools()
    {
        // The exact Editor can reuse an installed Android toolchain without changing project assets.
        string sdk = Environment.GetEnvironmentVariable("SOLDADURA_ANDROID_SDK");
        string ndk = Environment.GetEnvironmentVariable("SOLDADURA_ANDROID_NDK");
        string java = Environment.GetEnvironmentVariable("SOLDADURA_ANDROID_JDK");
        if (!string.IsNullOrEmpty(sdk)) UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdk;
        if (!string.IsNullOrEmpty(ndk)) UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndk;
        if (!string.IsNullOrEmpty(java)) UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = java;
    }

    [MenuItem("Soldadura/Compilar APK")]
    public static void Build()
    {
        Configure();
        ConfigureAndroidTools();
        var revision = Environment.GetEnvironmentVariable("SOLDADURA_REVISION");
        if (string.IsNullOrEmpty(revision))
        {
            var info = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short=12 HEAD")
            {
                WorkingDirectory = Directory.GetCurrentDirectory(),
                UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
            };
            using var git = System.Diagnostics.Process.Start(info);
            revision = git.StandardOutput.ReadToEnd().Trim();
            git.WaitForExit();
            if (git.ExitCode != 0) throw new BuildFailedException("No se pudo identificar la revisión de Git.");
        }
        File.WriteAllText("Assets/Resources/BuildRevision.txt", revision);
        AssetDatabase.ImportAsset("Assets/Resources/BuildRevision.txt");
        var path = Environment.GetEnvironmentVariable("SOLDADURA_APK");
        if (string.IsNullOrEmpty(path))
            path = "Builds/SoldaduraQuest.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        var result = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.Android, BuildOptions.None);
        if (result.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException(result.summary.result.ToString());
        Debug.Log("APK generado en " + Path.GetFullPath(path));
    }
}
