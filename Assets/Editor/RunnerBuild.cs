using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class RunnerBuild
{
    public static void Windows() { Build(BuildOptions.None); }
    public static void Verification() { Build(BuildOptions.Development); }
    static void Build(BuildOptions options)
    {
        PlayerSettings.productName = "Boykisser Run";
        PlayerSettings.bundleVersion = RunnerProfile.Version;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = UnityEngine.FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = "Builds/Release-v1.0.0/BoykisserRun.exe",
            target = BuildTarget.StandaloneWindows64,
            options = options
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Build failed: " + report.summary.result);
    }
}
