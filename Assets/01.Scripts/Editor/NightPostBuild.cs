using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class NightPostBuild
{
    [MenuItem("Magic Post/Build Windows x64")]
    public static void Build()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/ReturnToMagicalGirls/ReturnToMagicalGirls.exe"
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Return to Magical Girls 빌드 실패 ({report.summary.result})");
        Debug.Log($"Return to Magical Girls 빌드 성공 {report.summary.outputPath}");
    }
}
