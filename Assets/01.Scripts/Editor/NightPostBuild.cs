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
            locationPathName = "Builds/NightPost/NightPost.exe"
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"별빛 우편국 빌드 실패 ({report.summary.result})");
        Debug.Log($"별빛 우편국 빌드 성공 {report.summary.outputPath}");
    }
}
