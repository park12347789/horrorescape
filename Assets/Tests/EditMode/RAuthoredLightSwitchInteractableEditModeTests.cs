using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class RAuthoredLightSwitchInteractableEditModeTests
{
    [Test]
    public void Reset_AppliesStartsOnOnlyToLinkedObjects()
    {
        GameObject switchObject = new("LightSwitch");
        GameObject linkedLightA = new("LinkedLightA");
        GameObject linkedLightB = new("LinkedLightB");
        GameObject unrelatedOn = new("UnrelatedOn");
        GameObject unrelatedOff = new("UnrelatedOff");

        try
        {
            switchObject.SetActive(false);
            unrelatedOff.SetActive(false);
            Component lightSwitch = switchObject.AddComponent(
                MainEscapeReflectionTestHelper.RequireType("RAuthoredLightSwitchInteractable"));
            Configure(lightSwitch, false, linkedLightA, linkedLightB);
            Invoke<object>(lightSwitch, "ResetToInitialState");

            switchObject.SetActive(true);

            Assert.That(ReadIsOn(lightSwitch), Is.False);
            Assert.That(linkedLightA.activeSelf, Is.False);
            Assert.That(linkedLightB.activeSelf, Is.False);
            Assert.That(unrelatedOn.activeSelf, Is.True);
            Assert.That(unrelatedOff.activeSelf, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(switchObject);
            Object.DestroyImmediate(linkedLightA);
            Object.DestroyImmediate(linkedLightB);
            Object.DestroyImmediate(unrelatedOn);
            Object.DestroyImmediate(unrelatedOff);
        }
    }

    [Test]
    public void Interact_UpdatesPromptAndResetRestoresInitialState()
    {
        GameObject switchObject = new("LightSwitch");
        GameObject linkedLight = new("LinkedLight");

        try
        {
            switchObject.SetActive(false);
            linkedLight.SetActive(false);
            Component lightSwitch = switchObject.AddComponent(
                MainEscapeReflectionTestHelper.RequireType("RAuthoredLightSwitchInteractable"));
            Configure(lightSwitch, true, linkedLight);
            Invoke<object>(lightSwitch, "ResetToInitialState");

            switchObject.SetActive(true);
            Assert.That(Invoke<string>(lightSwitch, "GetInteractionPrompt", (object)null), Is.EqualTo("E Turn Lights Off"));

            Invoke<object>(lightSwitch, "Interact", (object)null);

            Assert.That(ReadIsOn(lightSwitch), Is.False);
            Assert.That(linkedLight.activeSelf, Is.False);
            Assert.That(Invoke<string>(lightSwitch, "GetInteractionPrompt", (object)null), Is.EqualTo("E Turn Lights On"));

            Invoke<object>(lightSwitch, "ResetToInitialState");

            Assert.That(ReadIsOn(lightSwitch), Is.True);
            Assert.That(linkedLight.activeSelf, Is.True);
            Assert.That(Invoke<string>(lightSwitch, "GetInteractionPrompt", (object)null), Is.EqualTo("E Turn Lights Off"));
        }
        finally
        {
            Object.DestroyImmediate(switchObject);
            Object.DestroyImmediate(linkedLight);
        }
    }

    private static void Configure(
        Component lightSwitch,
        bool startsOn,
        params GameObject[] linkedLightObjects)
    {
        SerializedObject serializedSwitch = new(lightSwitch);
        serializedSwitch.FindProperty("startsOn").boolValue = startsOn;
        SerializedProperty linkedObjectsProperty = serializedSwitch.FindProperty("linkedLightObjects");
        linkedObjectsProperty.arraySize = linkedLightObjects.Length;

        for (int index = 0; index < linkedLightObjects.Length; index++)
        {
            linkedObjectsProperty.GetArrayElementAtIndex(index).objectReferenceValue = linkedLightObjects[index];
        }

        serializedSwitch.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool ReadIsOn(Component lightSwitch)
    {
        return (bool)lightSwitch.GetType().GetProperty("IsOn").GetValue(lightSwitch);
    }

    private static T Invoke<T>(Component lightSwitch, string methodName, params object[] arguments)
    {
        return (T)lightSwitch.GetType().GetMethod(methodName).Invoke(lightSwitch, arguments);
    }
}
