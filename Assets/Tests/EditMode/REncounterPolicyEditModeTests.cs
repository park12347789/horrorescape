using System.Reflection;

using NUnit.Framework;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class REncounterPolicyEditModeTests
{
    private const string HospitalFiveFloorScenePath = "Assets/Scenes/RMainScene_5F.unity";

    [Test]
    public void EnemyQuotaZero_DisablesPatrolAndDelayedStalker()
    {
        GameObject floorObject = new("FloorAuthoring");

        try
        {
            Component floorAuthoring = MainEscapeReflectionTestHelper.AddComponent(floorObject, "MainEscapeFloorAuthoring");
            SerializedObject serializedAuthoring = new(floorAuthoring);
            serializedAuthoring.FindProperty("enemyPlacementQuota.patrolCount").intValue = 0;
            serializedAuthoring.FindProperty("enemyPlacementQuota.chaserCount").intValue = 0;
            serializedAuthoring.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(ReadProperty<bool>(floorAuthoring, "ShouldSpawnPatrolGuards"), Is.False);
            Assert.That(ReadProperty<bool>(floorAuthoring, "ShouldSpawnDelayedStalker"), Is.False);
        }
        finally
        {
            Object.DestroyImmediate(floorObject);
        }
    }

    [Test]
    public void HospitalFiveFloor_UsesVentOnlyPolicy_AndKeepsAuthoredQuota()
    {
        Scene scene = EditorSceneManager.OpenScene(HospitalFiveFloorScenePath, OpenSceneMode.Additive);

        try
        {
            Component floorAuthoring = FindFloorAuthoring(scene);
            object enemyQuota = ReadProperty(floorAuthoring, "EnemyPlacementQuota");

            Assert.That(floorAuthoring, Is.Not.Null);
            Assert.That(ReadProperty<bool>(floorAuthoring, "UsesVentOnlyAmbientEncounter"), Is.True);
            Assert.That(ReadProperty<int>(enemyQuota, "PatrolCount"), Is.Zero);
            Assert.That(ReadProperty<int>(enemyQuota, "SentryCount"), Is.EqualTo(1));
            Assert.That(ReadProperty<int>(enemyQuota, "ChaserCount"), Is.Zero);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void DisabledPatrolAndInvalidVentRoute_CreateNoRuntimeEnemyRoot()
    {
        GameObject spawnerObject = new("EncounterSpawner");
        GameObject enemyRootObject = new("Enemies");

        try
        {
            Component spawner = MainEscapeReflectionTestHelper.AddComponent(spawnerObject, "REncounterSpawner");
            SetField(spawner, "enemyRoot", enemyRootObject.transform);
            SetField(spawner, "shouldSpawnPatrolGuards", false);

            Invoke(spawner, "SpawnPatrolGuards");
            Invoke(spawner, "SpawnVentEnemy");

            Assert.That(enemyRootObject.transform.childCount, Is.Zero);
        }
        finally
        {
            Object.DestroyImmediate(enemyRootObject);
            Object.DestroyImmediate(spawnerObject);
        }
    }

    [Test]
    public void ConfigureFloor_AcceptsDisabledDelayedStalkerPolicy()
    {
        GameObject spawnerObject = new("EncounterSpawner");

        try
        {
            Component spawner = MainEscapeReflectionTestHelper.AddComponent(spawnerObject, "REncounterSpawner");
            LogAssert.Expect(LogType.Error, "REncounterSpawner cannot configure floor without a player controller.");

            InvokeConfigureFloor(spawner, configuredShouldSpawnDelayedStalker: false);

            Assert.That(GetField<bool>(spawner, "shouldSpawnDelayedStalker"), Is.False);
        }
        finally
        {
            Object.DestroyImmediate(spawnerObject);
        }
    }

    private static Component FindFloorAuthoring(Scene scene)
    {
        System.Type floorAuthoringType = MainEscapeReflectionTestHelper.RequireType("MainEscapeFloorAuthoring");
        GameObject[] roots = scene.GetRootGameObjects();

        for (int index = 0; index < roots.Length; index++)
        {
            Component floorAuthoring = roots[index].GetComponentInChildren(floorAuthoringType, true);

            if (floorAuthoring != null)
            {
                return floorAuthoring;
            }
        }

        return null;
    }

    private static void InvokeConfigureFloor(Component spawner, bool configuredShouldSpawnDelayedStalker)
    {
        MethodInfo method = spawner.GetType().GetMethod("ConfigureFloor", BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, "REncounterSpawner.ConfigureFloor is missing.");

        ParameterInfo[] parameters = method.GetParameters();
        object[] arguments = new object[parameters.Length];

        for (int index = 0; index < parameters.Length; index++)
        {
            arguments[index] = parameters[index].ParameterType.IsValueType
                ? System.Activator.CreateInstance(parameters[index].ParameterType)
                : null;

            if (parameters[index].Name == "configuredShouldSpawnDelayedStalker")
            {
                arguments[index] = configuredShouldSpawnDelayedStalker;
            }
        }

        method.Invoke(spawner, arguments);
    }

    private static object ReadProperty(object owner, string propertyName)
    {
        PropertyInfo property = owner?.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{owner?.GetType().Name}.{propertyName} is missing.");
        return property.GetValue(owner);
    }

    private static T ReadProperty<T>(object owner, string propertyName)
    {
        return (T)ReadProperty(owner, propertyName);
    }

    private static void SetField(object owner, string fieldName, object value)
    {
        FieldInfo field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{owner.GetType().Name}.{fieldName} is missing.");
        field.SetValue(owner, value);
    }

    private static T GetField<T>(object owner, string fieldName)
    {
        FieldInfo field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{owner.GetType().Name}.{fieldName} is missing.");
        return (T)field.GetValue(owner);
    }

    private static void Invoke(object owner, string methodName)
    {
        MethodInfo method = owner.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"{owner.GetType().Name}.{methodName} is missing.");
        method.Invoke(owner, null);
    }
}
