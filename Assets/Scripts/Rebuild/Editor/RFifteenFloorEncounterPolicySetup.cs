#if UNITY_EDITOR
using System;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RFifteenFloorEncounterPolicySetup
{
    private const string ApplyPassSentinel = "MAIN_ESCAPE_15F_ENCOUNTER_POLICY_APPLY_PASS";
    private const string ApplyFailSentinel = "MAIN_ESCAPE_15F_ENCOUNTER_POLICY_APPLY_FAIL";
    private const string ValidatePassSentinel = "MAIN_ESCAPE_15F_ENCOUNTER_POLICY_VALIDATE_PASS";
    private const string ValidateFailSentinel = "MAIN_ESCAPE_15F_ENCOUNTER_POLICY_VALIDATE_FAIL";

    private static readonly EncounterSpec[] Specs =
    {
        new("Assets/Scenes/RMainScene_5F.unity", 0, 1, 0, true),
        new("Assets/Scenes/RMainScene_4F.unity", 1, 0, 0, false),
        new("Assets/Scenes/RMainScene_3F.unity", 0, 1, 0, false),
        new("Assets/Scenes/RMainScene_2F.unity", 1, 0, 0, false),
        new("Assets/Scenes/RMainScene_1F.unity", 0, 0, 1, false),
        new("Assets/Scenes/Pool_5F.unity", 1, 0, 0, false),
        new("Assets/Scenes/Pool_4F.unity", 0, 1, 0, false),
        new("Assets/Scenes/Pool_3F.unity", 1, 0, 0, false),
        new("Assets/Scenes/Pool_2F.unity", 0, 1, 0, false),
        new("Assets/Scenes/Pool_1F.unity", 0, 0, 1, false),
        new("Assets/Scenes/Office_5F.unity", 1, 0, 0, false),
        new("Assets/Scenes/Office_4F.unity", 0, 1, 0, false),
        new("Assets/Scenes/Office_3F.unity", 1, 0, 0, false),
        new("Assets/Scenes/Office_2F.unity", 0, 2, 0, false),
        new("Assets/Scenes/Office_1F.unity", 0, 0, 1, false)
    };

    [MenuItem("Tools/Main Escape Rebuild/Apply 15F Encounter Policy")]
    public static void ApplyForCli()
    {
        SceneSetup[] originalSetup = Array.Empty<SceneSetup>();

        try
        {
            EnsureSafeEditorState();
            originalSetup = EditorSceneManager.GetSceneManagerSetup();
            int changedSceneCount = 0;

            for (int index = 0; index < Specs.Length; index++)
            {
                EncounterSpec spec = Specs[index];
                Scene scene = OpenRequiredScene(spec.ScenePath);
                MainEscapeFloorAuthoring authoring = FindRequiredAuthoring(scene, spec.ScenePath);

                if (Apply(authoring, spec))
                {
                    EditorUtility.SetDirty(authoring);
                    EditorSceneManager.MarkSceneDirty(scene);

                    if (!EditorSceneManager.SaveScene(scene))
                    {
                        throw new InvalidOperationException($"Could not save scene '{spec.ScenePath}'.");
                    }

                    changedSceneCount++;
                }

                Validate(authoring, spec);
            }

            Debug.Log($"{ApplyPassSentinel} scenes={Specs.Length} changed={changedSceneCount}");
        }
        catch (Exception exception)
        {
            Debug.LogError($"{ApplyFailSentinel} {exception.Message}");
            throw;
        }
        finally
        {
            RestoreSceneSetup(originalSetup);
        }
    }

    [MenuItem("Tools/Main Escape Rebuild/Validate 15F Encounter Policy")]
    public static void ValidateForCli()
    {
        SceneSetup[] originalSetup = Array.Empty<SceneSetup>();

        try
        {
            EnsureSafeEditorState();
            originalSetup = EditorSceneManager.GetSceneManagerSetup();

            for (int index = 0; index < Specs.Length; index++)
            {
                EncounterSpec spec = Specs[index];
                Scene scene = OpenRequiredScene(spec.ScenePath);
                Validate(FindRequiredAuthoring(scene, spec.ScenePath), spec);
            }

            Debug.Log($"{ValidatePassSentinel} scenes={Specs.Length}");
        }
        catch (Exception exception)
        {
            Debug.LogError($"{ValidateFailSentinel} {exception.Message}");
            throw;
        }
        finally
        {
            RestoreSceneSetup(originalSetup);
        }
    }

    private static bool Apply(MainEscapeFloorAuthoring authoring, EncounterSpec spec)
    {
        SerializedObject serializedAuthoring = new(authoring);
        SerializedProperty quota = RequireProperty(serializedAuthoring, "enemyPlacementQuota");
        SerializedProperty patrol = RequireRelativeProperty(quota, "patrolCount");
        SerializedProperty sentry = RequireRelativeProperty(quota, "sentryCount");
        SerializedProperty chaser = RequireRelativeProperty(quota, "chaserCount");
        SerializedProperty ventOnly = RequireProperty(serializedAuthoring, "usesVentOnlyAmbientEncounter");
        bool changed = patrol.intValue != spec.PatrolCount
            || sentry.intValue != spec.SentryCount
            || chaser.intValue != spec.ChaserCount
            || ventOnly.boolValue != spec.VentOnly;

        if (!changed)
        {
            return false;
        }

        patrol.intValue = spec.PatrolCount;
        sentry.intValue = spec.SentryCount;
        chaser.intValue = spec.ChaserCount;
        ventOnly.boolValue = spec.VentOnly;
        serializedAuthoring.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static void Validate(MainEscapeFloorAuthoring authoring, EncounterSpec spec)
    {
        MainEscapeEnemyPlacementQuota quota = authoring.EnemyPlacementQuota;

        if (quota.PatrolCount != spec.PatrolCount
            || quota.SentryCount != spec.SentryCount
            || quota.ChaserCount != spec.ChaserCount
            || authoring.UsesVentOnlyAmbientEncounter != spec.VentOnly)
        {
            throw new InvalidOperationException(
                $"Scene '{spec.ScenePath}' expected patrol/sentry/chaser/ventOnly "
                + $"{spec.PatrolCount}/{spec.SentryCount}/{spec.ChaserCount}/{spec.VentOnly}, got "
                + $"{quota.PatrolCount}/{quota.SentryCount}/{quota.ChaserCount}/{authoring.UsesVentOnlyAmbientEncounter}.");
        }
    }

    private static Scene OpenRequiredScene(string scenePath)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
        {
            throw new InvalidOperationException($"Missing scene '{scenePath}'.");
        }

        return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
    }

    private static MainEscapeFloorAuthoring FindRequiredAuthoring(Scene scene, string scenePath)
    {
        MainEscapeFloorAuthoring result = null;
        GameObject[] roots = scene.GetRootGameObjects();

        for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            MainEscapeFloorAuthoring[] candidates =
                roots[rootIndex].GetComponentsInChildren<MainEscapeFloorAuthoring>(true);

            for (int candidateIndex = 0; candidateIndex < candidates.Length; candidateIndex++)
            {
                if (result != null)
                {
                    throw new InvalidOperationException(
                        $"Scene '{scenePath}' has multiple {nameof(MainEscapeFloorAuthoring)} components.");
                }

                result = candidates[candidateIndex];
            }
        }

        if (result == null)
        {
            throw new InvalidOperationException(
                $"Scene '{scenePath}' is missing {nameof(MainEscapeFloorAuthoring)}.");
        }

        return result;
    }

    private static SerializedProperty RequireProperty(SerializedObject owner, string propertyName)
    {
        SerializedProperty property = owner.FindProperty(propertyName);

        if (property == null)
        {
            throw new InvalidOperationException(
                $"{owner.targetObject.GetType().Name} is missing serialized property '{propertyName}'.");
        }

        return property;
    }

    private static SerializedProperty RequireRelativeProperty(SerializedProperty owner, string propertyName)
    {
        SerializedProperty property = owner.FindPropertyRelative(propertyName);

        if (property == null)
        {
            throw new InvalidOperationException(
                $"Serialized property '{owner.propertyPath}' is missing child '{propertyName}'.");
        }

        return property;
    }

    private static void EnsureSafeEditorState()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            throw new InvalidOperationException("Stop Play Mode before applying or validating encounter policy.");
        }

        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            Scene scene = SceneManager.GetSceneAt(index);

            if (scene.isDirty)
            {
                throw new InvalidOperationException(
                    $"Save or discard dirty open scene '{scene.path}' before applying or validating encounter policy.");
            }
        }
    }

    private static void RestoreSceneSetup(SceneSetup[] originalSetup)
    {
        if (originalSetup.Length > 0)
        {
            EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
        }
    }

    private readonly struct EncounterSpec
    {
        public EncounterSpec(
            string scenePath,
            int patrolCount,
            int sentryCount,
            int chaserCount,
            bool ventOnly)
        {
            ScenePath = scenePath;
            PatrolCount = patrolCount;
            SentryCount = sentryCount;
            ChaserCount = chaserCount;
            VentOnly = ventOnly;
        }

        public string ScenePath { get; }
        public int PatrolCount { get; }
        public int SentryCount { get; }
        public int ChaserCount { get; }
        public bool VentOnly { get; }
    }
}
#endif
