#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWindows
{
    [MenuItem("Golden Field/Build Windows x64")]
    public static void Build()
    {
        UnityProjectSetup.PrepareProjectForBuild();
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string output = Path.GetFullPath(Path.Combine(projectRoot, "Build", "GoldenField.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/OrchardShift.unity" },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"Windows build result: {report.summary.result}, output: {output}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
#endif
