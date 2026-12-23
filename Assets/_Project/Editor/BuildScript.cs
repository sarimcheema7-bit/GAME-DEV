using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    [MenuItem("Ruins/Сборка/Windows")]
    public static void BuildWindows() =>
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Ruins.exe");

    [MenuItem("Ruins/Сборка/macOS")]
    public static void BuildMac() =>
        Build(BuildTarget.StandaloneOSX, "Builds/macOS/Ruins.app");

    [MenuItem("Ruins/Сборка/Web")]
    public static void BuildWeb()
    {
        // GitHub Pages и многие хостинги не отдают заголовок
        // Content-Encoding — распаковку возьмёт на себя загрузчик
        PlayerSettings.WebGL.decompressionFallback = true;
        Build(BuildTarget.WebGL, "Builds/Web");
    }

    // ChronoBlade release: Build/Windows/ChronoBlade.exe (main menu, story, Chrono Rift)
    [MenuItem("ChronoBlade/Build/Windows")]
    public static void BuildChronoBladeWindows()
    {
        PlayerSettings.productName = "ChronoBlade";
        PlayerSettings.bundleVersion = "1.0.0";
        Build(BuildTarget.StandaloneWindows64, "Build/Windows/ChronoBlade.exe");
    }

    [MenuItem("ChronoBlade/Build/Web")]
    public static void BuildChronoBladeWeb()
    {
        PlayerSettings.productName = "ChronoBlade";
        PlayerSettings.WebGL.decompressionFallback = true;
        Build(BuildTarget.WebGL, "Build/Web");
    }

    // Sideloadable APK for phones; the touch controls (Phase 6) switch on by themselves.
    // Needs the Android Build Support module (+ SDK/NDK and OpenJDK) from Unity Hub.
    [MenuItem("ChronoBlade/Build/Android APK")]
    public static void BuildChronoBladeAndroid()
    {
        PlayerSettings.productName = "ChronoBlade";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.saarim.chronoblade");
        PlayerSettings.Android.bundleVersionCode = 1;
        // Landscape only: the touch layout is built for it
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        // Newer phones run 64-bit apps only, and ARM64 needs IL2CPP
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;
        Build(BuildTarget.Android, "Build/Android/ChronoBlade.apk");
    }

    private static void Build(BuildTarget target, string path)
    {
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = path,
            target = target,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log($"{target}: {summary.result}, " +
                  $"{summary.totalSize / (1024 * 1024)} MB, " +
                  $"{summary.totalTime.TotalSeconds:F0} s");

        // На сервере сборки ошибка должна вернуть ненулевой код
        if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
