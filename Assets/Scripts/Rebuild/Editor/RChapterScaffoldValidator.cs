#if UNITY_EDITOR
using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RChapterScaffoldValidator
{
    private const string ContractsFolder = "Assets/Data/MainEscape/Contracts";
    private const string ScenesFolder = "Assets/Scenes";
    private const string PassSentinel = "MAIN_ESCAPE_CHAPTER_SCAFFOLD_VALIDATION_PASS";
    private const string FailSentinel = "MAIN_ESCAPE_CHAPTER_SCAFFOLD_VALIDATION_FAIL";

    private static readonly ChapterSpec[] ChapterSpecs =
    {
        new("pool", "Pool"),
        new("office", "Office")
    };

    [MenuItem("Tools/Main Escape Rebuild/Validate Pool And Office Chapter Scaffolds")]
    public static void ValidateForCli()
    {
        try
        {
            Validate();
            Debug.Log($"{PassSentinel} chapters=2 routes=2 scenes=10");
        }
        catch (Exception exception)
        {
            Debug.LogError($"{FailSentinel} {exception.Message}");
            throw;
        }
    }

    private static void Validate()
    {
        MainEscapeRuntimeSettings settings = MainEscapeRuntimeSettings.Load();
        HashSet<string> enabledScenes = GetEnabledBuildScenes();

        for (int chapterIndex = 0; chapterIndex < ChapterSpecs.Length; chapterIndex++)
        {
            ValidateChapter(ChapterSpecs[chapterIndex], settings, enabledScenes);
        }
    }

    private static void ValidateChapter(
        ChapterSpec spec,
        MainEscapeRuntimeSettings settings,
        HashSet<string> enabledScenes)
    {
        ChapterDefinition chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(spec.ChapterAssetPath);
        RouteGraphDefinition graph = AssetDatabase.LoadAssetAtPath<RouteGraphDefinition>(spec.RouteGraphAssetPath);

        Require(chapter != null, $"Missing chapter asset '{spec.ChapterAssetPath}'.");
        Require(graph != null, $"Missing route graph asset '{spec.RouteGraphAssetPath}'.");
        Require(chapter.ChapterId == spec.ChapterId, $"Chapter id must be '{spec.ChapterId}'.");
        Require(chapter.StartRouteGraph == graph, $"Chapter '{spec.ChapterId}' does not reference its route graph.");

        if (!RouteGraphDefinitionValidator.TryValidate(graph, out string[] graphErrors))
        {
            throw new InvalidOperationException(
                $"Route graph '{spec.RouteGraphAssetPath}' is invalid: {string.Join(" | ", graphErrors)}");
        }

        Require(graph.StartNodeId == spec.GetNodeId(5), $"Route '{spec.ChapterId}' must start at 5F.");
        Require(graph.SceneNodes.Length == 5, $"Route '{spec.ChapterId}' must have five scene nodes.");
        Require(graph.Edges.Length == 4, $"Route '{spec.ChapterId}' must have four descent edges.");

        for (int floorNumber = 5; floorNumber >= 1; floorNumber--)
        {
            string scenePath = spec.GetScenePath(floorNumber);
            string nodeId = spec.GetNodeId(floorNumber);

            Require(graph.TryGetSceneNode(nodeId, out SceneNodeDefinition node), $"Missing route node '{nodeId}'.");
            Require(node.scenePath == scenePath, $"Route node '{nodeId}' must reference '{scenePath}'.");
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null, $"Missing scene asset '{scenePath}'.");
            Require(enabledScenes.Contains(scenePath), $"Scene '{scenePath}' is missing or disabled in Build Settings.");
            ValidateScene(scenePath, settings);

            if (floorNumber > 1)
            {
                Require(HasDescentEdge(graph, nodeId, spec.GetNodeId(floorNumber - 1)),
                    $"Missing descent edge '{nodeId}' -> '{spec.GetNodeId(floorNumber - 1)}'.");
            }
        }
    }

    private static void ValidateScene(string scenePath, MainEscapeRuntimeSettings settings)
    {
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool openedForValidation = !scene.IsValid() || !scene.isLoaded;

        if (openedForValidation)
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        }

        try
        {
            Transform sceneRoot = FindRoot(scene, "RSceneRoot");
            Transform editableFloor = sceneRoot != null
                ? sceneRoot.Find($"RAuthoring/{settings.EditableFloorRootName}")
                : null;

            Require(editableFloor != null, $"Scene '{scenePath}' is missing RSceneRoot/RAuthoring/{settings.EditableFloorRootName}.");
            Require(editableFloor.GetComponent<Grid>() != null, $"Scene '{scenePath}' editable floor is missing Grid.");
            Require(editableFloor.GetComponent<MainEscapeFloorAuthoring>() != null,
                $"Scene '{scenePath}' editable floor is missing {nameof(MainEscapeFloorAuthoring)}.");
            Require(HasChild(editableFloor, settings.GroundTilemapName), $"Scene '{scenePath}' is missing Ground.");
            Require(HasChild(editableFloor, settings.WallTilemapName), $"Scene '{scenePath}' is missing Walls.");
            Require(HasChild(editableFloor, settings.DoorTilemapName), $"Scene '{scenePath}' is missing Doors.");
            Require(HasChild(editableFloor, $"{settings.GameplayOverlayRootName}/{settings.BlockAllOverlayRootName}"),
                $"Scene '{scenePath}' is missing GameplayOverlay/BlockAll.");
            Require(HasChild(editableFloor, $"{settings.GameplayOverlayRootName}/{settings.MoveOnlyOverlayRootName}"),
                $"Scene '{scenePath}' is missing GameplayOverlay/MoveOnly.");
            Require(HasChild(editableFloor, settings.AuthoringMarkersRootName),
                $"Scene '{scenePath}' is missing AuthoringMarkers.");
        }
        finally
        {
            if (openedForValidation)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    private static HashSet<string> GetEnabledBuildScenes()
    {
        HashSet<string> result = new(StringComparer.Ordinal);
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;

        for (int index = 0; index < scenes.Length; index++)
        {
            if (scenes[index].enabled)
            {
                result.Add(scenes[index].path);
            }
        }

        return result;
    }

    private static bool HasDescentEdge(RouteGraphDefinition graph, string fromNodeId, string toNodeId)
    {
        RouteEdgeDefinition[] edges = graph.Edges;

        for (int index = 0; index < edges.Length; index++)
        {
            RouteEdgeDefinition edge = edges[index];

            if (edge.fromNodeId == fromNodeId
                && edge.exitId == "descent"
                && edge.toNodeId == toNodeId
                && edge.policy == RouteEdgePolicy.Fixed)
            {
                return true;
            }
        }

        return false;
    }

    private static Transform FindRoot(Scene scene, string objectName)
    {
        GameObject[] roots = scene.GetRootGameObjects();

        for (int index = 0; index < roots.Length; index++)
        {
            if (roots[index].name == objectName)
            {
                return roots[index].transform;
            }
        }

        return null;
    }

    private static bool HasChild(Transform root, string path)
    {
        return root.Find(path) != null;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private readonly struct ChapterSpec
    {
        public ChapterSpec(string chapterId, string assetNamePrefix)
        {
            ChapterId = chapterId;
            AssetNamePrefix = assetNamePrefix;
        }

        public string ChapterId { get; }
        private string AssetNamePrefix { get; }
        public string ChapterAssetPath => $"{ContractsFolder}/{AssetNamePrefix}Chapter.asset";
        public string RouteGraphAssetPath => $"{ContractsFolder}/{AssetNamePrefix}RouteGraph.asset";
        public string GetNodeId(int floorNumber) => $"{ChapterId}_{floorNumber}f";
        public string GetScenePath(int floorNumber) => $"{ScenesFolder}/{AssetNamePrefix}_{floorNumber}F.unity";
    }
}
#endif
