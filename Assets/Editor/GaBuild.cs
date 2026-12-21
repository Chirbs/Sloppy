using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor entrypoints for Golden Acres: rebuilds the demo scene (a single
/// "Golden Acres" object carrying GaGame; the world, player, camera and HUD
/// are all created at runtime) and builds the Windows player.
/// </summary>
public static class GaBuild
{
    private const string ScenePath = "Assets/Scenes/GoldenAcres.unity";

    [MenuItem("Golden Acres/Build Demo Scene")]
    public static void BuildDemoScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var host = new GameObject("Golden Acres");
        host.AddComponent<OrchardShift.GaGame>();

        var eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Golden Acres demo scene built at " + ScenePath);
    }

    public static void BuildWindows()
    {
        string output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Build", "GoldenAcres.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.InvalidOperationException("Windows build failed: " + report.summary.result);
        Debug.Log("Built " + output);
    }
}
