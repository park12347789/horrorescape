#if UNITY_EDITOR
using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RChapterScaffoldSetup
{
    private const string ContractsFolder = "Assets/Data/MainEscape/Contracts";
    private const string ScenesFolder = "Assets/Scenes";
    private const string SuccessSentinel = "MAIN_ESCAPE_CHAPTER_SCAFFOLD_OK";

    private static readonly ChapterSpec[] ChapterSpecs =
    {
        new("pool", "Pool", "Pool"),
        new("office", "Office", "Office")
    };

    [MenuItem("Tools/Main Escape Rebuild/Create Pool And Office Chapter Scaffolds")]
    public static void CreatePoolAndOfficeChapterScaffolds()
    {
        EnsureSafeEditorState();

        SceneSetup[] originalSceneSetup = EditorSceneManager.GetSceneManagerSetup();
        int createdSceneCount = 0;

        try
        {
            EnsureFolderPath(ContractsFolder);
            EnsureFolderPath(ScenesFolder);

            MainEscapeRuntimeSettings runtimeSettings = MainEscapeRuntimeSettings.Load();

            for (int chapterIndex = 0; chapterIndex < ChapterSpecs.Length; chapterIndex++)
            {
                ChapterSpec spec = ChapterSpecs[chapterIndex];

                for (int floorNumber = 5; floorNumber >= 1; floorNumber--)
                {
                    if (EnsureSceneShell(spec, floorNumber, runtimeSettings))
                    {
                        createdSceneCount++;
                    }
                }

                RouteGraphDefinition routeGraph = EnsureRouteGraph(spec);
                EnsureChapter(spec, routeGraph);
            }

            EnsureBuildSettingsEntries();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateScaffold();
        }
        finally
        {
            if (originalSceneSetup.Length > 0)
            {
                EditorSceneManager.RestoreSceneManagerSetup(originalSceneSetup);
            }
        }

        Debug.Log($"{SuccessSentinel} createdScenes={createdSceneCount} totalScenes=10 chapters=2 routes=2");
    }

    private static bool EnsureSceneShell(
        ChapterSpec spec,
        int floorNumber,
        MainEscapeRuntimeSettings runtimeSettings)
    {
        string targetPath = spec.GetScenePath(floorNumber);
        bool created = AssetDatabase.LoadAssetAtPath<SceneAsset>(targetPath) == null;

        if (created)
        {
            string templatePath = GetHospitalTemplatePath(floorNumber);

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(templatePath) == null
                || !AssetDatabase.CopyAsset(templatePath, targetPath))
            {
                throw new InvalidOperationException($"Could not copy scene template '{templatePath}' to '{targetPath}'.");
            }

            AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        Scene scene = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Single);

        if (created)
        {
            Transform sceneRoot = FindTransformInScene(scene, "RSceneRoot");
            Transform authoringRoot = sceneRoot != null ? sceneRoot.Find("RAuthoring") : null;

            if (authoringRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(authoringRoot.gameObject);
            }
        }

        bool needsPreparation = created || !HasRequiredAuthoringHierarchy(scene, runtimeSettings);

        if (needsPreparation)
        {
            RFloorTileAuthoringSetup.PrepareSceneForTileAuthoring(
                scene,
                runtimeSettings,
                includeLegacyAuthoring: false);

            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException($"Could not save scaffold scene '{targetPath}'.");
            }

            // Reload once so references to objects removed with the copied hospital authoring root
            // deserialize as null before scene components cache the replacement authoring hierarchy.
            scene = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Single);
        }

        RSceneCompositionRoot compositionRoot = FindComponentInScene<RSceneCompositionRoot>(scene);
        if (compositionRoot == null)
        {
            throw new InvalidOperationException($"Scene '{targetPath}' has no {nameof(RSceneCompositionRoot)}.");
        }

        MainEscapeFloorAuthoring floorAuthoring = FindComponentInScene<MainEscapeFloorAuthoring>(scene);
        if (floorAuthoring == null)
        {
            throw new InvalidOperationException($"Scene '{targetPath}' has no {nameof(MainEscapeFloorAuthoring)}.");
        }

        floorAuthoring.CacheReferencesFromHierarchy();
        RebindMarkerPlacementManagers(scene, floorAuthoring, clearExplicitMarkers: created);
        compositionRoot.CacheSceneReferences();
        EditorUtility.SetDirty(compositionRoot);
        EditorUtility.SetDirty(floorAuthoring);
        EditorSceneManager.MarkSceneDirty(scene);

        if (!EditorSceneManager.SaveScene(scene))
        {
            throw new InvalidOperationException($"Could not save scaffold scene '{targetPath}'.");
        }

        if (!HasRequiredAuthoringHierarchy(scene, runtimeSettings))
        {
            throw new InvalidOperationException($"Scene '{targetPath}' is missing required authoring hierarchy roots.");
        }

        ValidateNoMissingReferences(scene, targetPath);

        return created;
    }

    private static void RebindMarkerPlacementManagers(
        Scene scene,
        MainEscapeFloorAuthoring floorAuthoring,
        bool clearExplicitMarkers)
    {
        RSceneMarkerPlacementManager[] managers = FindComponentsInScene<RSceneMarkerPlacementManager>(scene);

        for (int managerIndex = 0; managerIndex < managers.Length; managerIndex++)
        {
            RSceneMarkerPlacementManager manager = managers[managerIndex];
            SerializedObject serializedManager = new(manager);
            SerializedProperty rules = serializedManager.FindProperty("placementRules");

            for (int ruleIndex = 0; ruleIndex < rules.arraySize; ruleIndex++)
            {
                SerializedProperty rule = rules.GetArrayElementAtIndex(ruleIndex);
                RSceneMarkerPlacementKind placementKind =
                    (RSceneMarkerPlacementKind)rule.FindPropertyRelative("placementKind").intValue;
                string ruleId = rule.FindPropertyRelative("ruleId").stringValue;
                Transform markerRoot = ResolveMarkerRoot(floorAuthoring, placementKind, ruleId);
                SerializedProperty markerRootProperty = rule.FindPropertyRelative("markerRoot");

                if (markerRootProperty.objectReferenceValue == null)
                {
                    markerRootProperty.objectReferenceValue = markerRoot;
                }

                if (clearExplicitMarkers)
                {
                    rule.FindPropertyRelative("markers").arraySize = 0;
                }
            }

            serializedManager.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);
        }
    }

    private static Transform ResolveMarkerRoot(
        MainEscapeFloorAuthoring floorAuthoring,
        RSceneMarkerPlacementKind placementKind,
        string ruleId)
    {
        return placementKind switch
        {
            RSceneMarkerPlacementKind.SupportPickup => floorAuthoring.ItemPlacementMarkersRoot,
            RSceneMarkerPlacementKind.Enemy when !string.IsNullOrWhiteSpace(ruleId)
                && ruleId.IndexOf("chaser", StringComparison.OrdinalIgnoreCase) >= 0
                    => floorAuthoring.ChaserPlacementMarkersRoot,
            RSceneMarkerPlacementKind.Enemy => floorAuthoring.EnemyPlacementMarkersRoot,
            RSceneMarkerPlacementKind.Hazard => FindChild(floorAuthoring.AuthoringMarkersRoot, "ScareMarkers"),
            _ => null
        };
    }

    private static Transform FindChild(Transform root, string childName)
    {
        return root != null ? root.Find(childName) : null;
    }

    private static void ValidateNoMissingReferences(Scene scene, string scenePath)
    {
        GameObject[] roots = scene.GetRootGameObjects();

        for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            Component[] components = roots[rootIndex].GetComponentsInChildren<Component>(true);

            for (int componentIndex = 0; componentIndex < components.Length; componentIndex++)
            {
                Component component = components[componentIndex];

                if (component == null)
                {
                    throw new InvalidOperationException(
                        $"Scene '{scenePath}' contains a missing script under '{roots[rootIndex].name}'.");
                }

                if (component is not RSceneCompositionRoot
                    && component is not RSceneMarkerPlacementManager
                    && component is not MainEscapeFloorAuthoring)
                {
                    continue;
                }

                SerializedObject serializedComponent = new(component);
                SerializedProperty property = serializedComponent.GetIterator();

                while (property.NextVisible(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference
                        && property.objectReferenceValue == null
                        && property.objectReferenceInstanceIDValue != 0)
                    {
                        throw new InvalidOperationException(
                            $"Scene '{scenePath}' contains a missing reference at "
                            + $"'{component.name}/{component.GetType().Name}.{property.propertyPath}'.");
                    }
                }
            }
        }
    }

    private static RouteGraphDefinition EnsureRouteGraph(ChapterSpec spec)
    {
        string assetPath = spec.RouteGraphAssetPath;
        RouteGraphDefinition routeGraph = AssetDatabase.LoadAssetAtPath<RouteGraphDefinition>(assetPath);

        if (routeGraph == null)
        {
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
            {
                throw new InvalidOperationException($"Asset '{assetPath}' is not a {nameof(RouteGraphDefinition)}.");
            }

            routeGraph = ScriptableObject.CreateInstance<RouteGraphDefinition>();
            AssetDatabase.CreateAsset(routeGraph, assetPath);
        }

        SerializedObject serializedGraph = new(routeGraph);
        serializedGraph.FindProperty("routeGraphId").stringValue = $"{spec.ChapterId}_default";
        serializedGraph.FindProperty("startNodeId").stringValue = $"{spec.ChapterId}_5f";

        SerializedProperty nodes = serializedGraph.FindProperty("sceneNodes");
        nodes.arraySize = 5;

        for (int index = 0; index < nodes.arraySize; index++)
        {
            int floorNumber = 5 - index;
            SerializedProperty node = nodes.GetArrayElementAtIndex(index);
            node.FindPropertyRelative("nodeId").stringValue = $"{spec.ChapterId}_{floorNumber}f";
            node.FindPropertyRelative("scenePath").stringValue = spec.GetScenePath(floorNumber);
            node.FindPropertyRelative("kind").enumValueIndex = (int)SceneNodeKind.Level;
            node.FindPropertyRelative("chapterLocalLevelId").stringValue = $"{floorNumber}f";
            node.FindPropertyRelative("testDefaults").objectReferenceValue = null;

            SerializedProperty tags = node.FindPropertyRelative("tags");
            tags.arraySize = 2;
            tags.GetArrayElementAtIndex(0).stringValue = spec.ChapterId;
            tags.GetArrayElementAtIndex(1).stringValue = $"{floorNumber}f";
        }

        SerializedProperty edges = serializedGraph.FindProperty("edges");
        edges.arraySize = 4;

        for (int index = 0; index < edges.arraySize; index++)
        {
            int fromFloor = 5 - index;
            int toFloor = fromFloor - 1;
            SerializedProperty edge = edges.GetArrayElementAtIndex(index);
            edge.FindPropertyRelative("fromNodeId").stringValue = $"{spec.ChapterId}_{fromFloor}f";
            edge.FindPropertyRelative("exitId").stringValue = "descent";
            edge.FindPropertyRelative("toNodeId").stringValue = $"{spec.ChapterId}_{toFloor}f";
            edge.FindPropertyRelative("policy").enumValueIndex = (int)RouteEdgePolicy.Fixed;
            edge.FindPropertyRelative("weight").floatValue = 1f;
            edge.FindPropertyRelative("requiredProfileEventId").stringValue = string.Empty;
            edge.FindPropertyRelative("requiredRunFlag").stringValue = string.Empty;
        }

        serializedGraph.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(routeGraph);
        return routeGraph;
    }

    private static void EnsureChapter(ChapterSpec spec, RouteGraphDefinition routeGraph)
    {
        string assetPath = spec.ChapterAssetPath;
        ChapterDefinition chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(assetPath);

        if (chapter == null)
        {
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
            {
                throw new InvalidOperationException($"Asset '{assetPath}' is not a {nameof(ChapterDefinition)}.");
            }

            chapter = ScriptableObject.CreateInstance<ChapterDefinition>();
            AssetDatabase.CreateAsset(chapter, assetPath);
        }

        SerializedObject serializedChapter = new(chapter);
        serializedChapter.FindProperty("chapterId").stringValue = spec.ChapterId;
        serializedChapter.FindProperty("displayName").stringValue = spec.DisplayName;
        serializedChapter.FindProperty("startRouteGraph").objectReferenceValue = routeGraph;
        serializedChapter.FindProperty("unlockedByDefault").boolValue = true;
        serializedChapter.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(chapter);
    }

    private static void EnsureBuildSettingsEntries()
    {
        List<EditorBuildSettingsScene> buildScenes = new(EditorBuildSettings.scenes);

        for (int chapterIndex = 0; chapterIndex < ChapterSpecs.Length; chapterIndex++)
        {
            ChapterSpec spec = ChapterSpecs[chapterIndex];

            for (int floorNumber = 5; floorNumber >= 1; floorNumber--)
            {
                string scenePath = spec.GetScenePath(floorNumber);
                int existingIndex = buildScenes.FindIndex(scene =>
                    string.Equals(scene.path, scenePath, StringComparison.Ordinal));

                if (existingIndex >= 0)
                {
                    if (!buildScenes[existingIndex].enabled)
                    {
                        buildScenes[existingIndex] = new EditorBuildSettingsScene(scenePath, true);
                    }

                    continue;
                }

                buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }
        }

        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    private static void ValidateScaffold()
    {
        HashSet<string> enabledBuildScenes = new(StringComparer.Ordinal);
        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;

        for (int index = 0; index < buildScenes.Length; index++)
        {
            if (buildScenes[index].enabled)
            {
                enabledBuildScenes.Add(buildScenes[index].path);
            }
        }

        for (int chapterIndex = 0; chapterIndex < ChapterSpecs.Length; chapterIndex++)
        {
            ChapterSpec spec = ChapterSpecs[chapterIndex];
            ChapterDefinition chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(spec.ChapterAssetPath);
            RouteGraphDefinition routeGraph = AssetDatabase.LoadAssetAtPath<RouteGraphDefinition>(spec.RouteGraphAssetPath);

            if (chapter == null || !chapter.IsValid || chapter.StartRouteGraph != routeGraph)
            {
                throw new InvalidOperationException($"Chapter contract '{spec.ChapterAssetPath}' is invalid.");
            }

            if (!RouteGraphDefinitionValidator.TryValidate(routeGraph, out string[] errors))
            {
                throw new InvalidOperationException(
                    $"Route graph '{spec.RouteGraphAssetPath}' is invalid: {string.Join(" | ", errors)}");
            }

            for (int floorNumber = 5; floorNumber >= 1; floorNumber--)
            {
                string scenePath = spec.GetScenePath(floorNumber);

                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null
                    || !enabledBuildScenes.Contains(scenePath))
                {
                    throw new InvalidOperationException($"Scene '{scenePath}' is missing or disabled in Build Settings.");
                }
            }
        }
    }

    private static bool HasRequiredAuthoringHierarchy(Scene scene, MainEscapeRuntimeSettings settings)
    {
        Transform sceneRoot = FindTransformInScene(scene, "RSceneRoot");
        Transform editableFloor = sceneRoot != null
            ? sceneRoot.Find($"RAuthoring/{settings.EditableFloorRootName}")
            : null;

        return editableFloor != null
            && HasChild(editableFloor, settings.GroundTilemapName)
            && HasChild(editableFloor, settings.WallTilemapName)
            && HasChild(editableFloor, settings.DoorTilemapName)
            && HasChild(editableFloor, settings.InteractivePropsRootName)
            && HasChild(editableFloor, $"{settings.VisualRootName}/{settings.VisualTilesRootName}")
            && HasChild(editableFloor, $"{settings.VisualRootName}/{settings.VisualPropsRootName}")
            && HasChild(editableFloor, $"{settings.VisualRootName}/Lights")
            && HasChild(editableFloor, $"{settings.GameplayOverlayRootName}/{settings.BlockAllOverlayRootName}")
            && HasChild(editableFloor, $"{settings.GameplayOverlayRootName}/{settings.MoveOnlyOverlayRootName}")
            && HasChild(editableFloor, $"{settings.AuthoringMarkersRootName}/PlayerStart")
            && HasChild(editableFloor, $"{settings.AuthoringMarkersRootName}/{settings.ItemPlacementMarkersRootName}")
            && HasChild(editableFloor, $"{settings.AuthoringMarkersRootName}/{settings.KeyPlacementMarkersRootName}")
            && HasChild(editableFloor, $"{settings.AuthoringMarkersRootName}/{settings.EnemyPlacementMarkersRootName}")
            && HasChild(editableFloor, $"{settings.AuthoringMarkersRootName}/{settings.ChaserPlacementMarkersRootName}")
            && HasChild(editableFloor, $"{settings.AuthoringMarkersRootName}/ScareMarkers");
    }

    private static bool HasChild(Transform root, string path)
    {
        return root != null && root.Find(path) != null;
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        GameObject[] roots = scene.GetRootGameObjects();

        for (int index = 0; index < roots.Length; index++)
        {
            T component = roots[index].GetComponentInChildren<T>(true);
            if (component != null)
            {
                return component;
            }
        }

        return null;
    }

    private static T[] FindComponentsInScene<T>(Scene scene) where T : Component
    {
        List<T> components = new();
        GameObject[] roots = scene.GetRootGameObjects();

        for (int index = 0; index < roots.Length; index++)
        {
            components.AddRange(roots[index].GetComponentsInChildren<T>(true));
        }

        return components.ToArray();
    }

    private static Transform FindTransformInScene(Scene scene, string objectName)
    {
        GameObject[] roots = scene.GetRootGameObjects();

        for (int index = 0; index < roots.Length; index++)
        {
            Transform[] transforms = roots[index].GetComponentsInChildren<Transform>(true);

            for (int transformIndex = 0; transformIndex < transforms.Length; transformIndex++)
            {
                if (transforms[transformIndex].name == objectName)
                {
                    return transforms[transformIndex];
                }
            }
        }

        return null;
    }

    private static void EnsureSafeEditorState()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            throw new InvalidOperationException("Stop Play Mode before creating chapter scaffolds.");
        }

        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            Scene scene = SceneManager.GetSceneAt(index);

            if (scene.isDirty)
            {
                throw new InvalidOperationException(
                    $"Save or discard dirty open scene '{scene.path}' before creating chapter scaffolds.");
            }
        }
    }

    private static void EnsureFolderPath(string folderPath)
    {
        string[] segments = folderPath.Split('/');
        string currentPath = segments[0];

        for (int index = 1; index < segments.Length; index++)
        {
            string nextPath = $"{currentPath}/{segments[index]}";

            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                AssetDatabase.CreateFolder(currentPath, segments[index]);
            }

            currentPath = nextPath;
        }
    }

    private static string GetHospitalTemplatePath(int floorNumber)
    {
        return $"{ScenesFolder}/RMainScene_{floorNumber}F.unity";
    }

    private readonly struct ChapterSpec
    {
        public ChapterSpec(string chapterId, string displayName, string assetNamePrefix)
        {
            ChapterId = chapterId;
            DisplayName = displayName;
            AssetNamePrefix = assetNamePrefix;
        }

        public string ChapterId { get; }
        public string DisplayName { get; }
        private string AssetNamePrefix { get; }
        public string ChapterAssetPath => $"{ContractsFolder}/{AssetNamePrefix}Chapter.asset";
        public string RouteGraphAssetPath => $"{ContractsFolder}/{AssetNamePrefix}RouteGraph.asset";

        public string GetScenePath(int floorNumber)
        {
            return $"{ScenesFolder}/{AssetNamePrefix}_{floorNumber}F.unity";
        }
    }
}
#endif
