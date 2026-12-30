using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the browser version into Builds/Web, where Tools/serve_web.py looks for it.
// From the command line: -batchmode -quit -buildTarget WebGL -executeMethod WebBuild.Build
public static class WebBuild
{
    private const string Output = "Builds/Web";

    [MenuItem("Tools/Build Web")]
    public static void Build()
    {
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = Output,
            target = BuildTarget.WebGL
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Web build failed");
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
