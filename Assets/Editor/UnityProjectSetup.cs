#if UNITY_EDITOR
using System;
using OrchardShift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class UnityProjectSetup
{
    private const string ScenePath = "Assets/Scenes/OrchardShift.unity";
    private const string PipelinePath = "Assets/Settings/OrchardUniversalPipeline.asset";
    private const string RendererPath = "Assets/Settings/OrchardUniversalRenderer.asset";

    static UnityProjectSetup() => EditorApplication.delayCall += EnsureProjectReady;

    [MenuItem("Golden Field/Regenerate startup scene")]
    private static void RegenerateScene() => EnsureScene(true);

    private static void EnsureProjectReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureProjectReady;
            return;
        }
        try
        {
            EnsureUniversalPipeline();
            EnsureScene(false);
            PlayerSettings.productName = "Golden Field";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }
        catch (Exception error)
        {
            Debug.LogError("Golden Field editor setup failed: " + error);
        }
    }

    public static void PrepareProjectForBuild()
    {
        EnsureUniversalPipeline();
        EnsureScene(false);
        AssetDatabase.SaveAssets();
    }

    private static void EnsureUniversalPipeline()
    {
        if (GraphicsSettings.defaultRenderPipeline != null) return;
        if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.name = "Orchard Universal Renderer";
            AssetDatabase.CreateAsset(renderer, RendererPath);
        }
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.name = "Orchard Universal Pipeline";
            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = true;
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        AssetDatabase.SaveAssets();
    }

    private static void EnsureScene(bool force)
    {
        if (!force && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            SetBuildScene();
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Golden Field — first-person wheat farm");
        root.AddComponent<OrchardBootstrap>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        SetBuildScene();
        AssetDatabase.Refresh();
    }

    private static void SetBuildScene() => EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
}
#endif
