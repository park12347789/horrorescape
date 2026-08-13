using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public sealed class RChapterStartButtonEditModeTests
{
    [Test]
    public void Configure_AssignsChapterAndSession()
    {
        GameObject buttonObject = new("ChapterButton", typeof(RectTransform), typeof(Button));
        GameObject sessionObject = new("RunSession");
        ScriptableObject chapter = ScriptableObject.CreateInstance(
            MainEscapeReflectionTestHelper.RequireType("ChapterDefinition"));

        try
        {
            Component button = buttonObject.AddComponent(
                MainEscapeReflectionTestHelper.RequireType("RChapterStartButton"));
            Component session = sessionObject.AddComponent(
                MainEscapeReflectionTestHelper.RequireType("RRunSessionController"));
            button.GetType().GetMethod("Configure").Invoke(button, new UnityEngine.Object[] { chapter, session });

            Assert.That(ReadProperty(button, "Chapter"), Is.SameAs(chapter));
            Assert.That(ReadProperty(button, "RunSessionController"), Is.SameAs(session));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(chapter);
            UnityEngine.Object.DestroyImmediate(buttonObject);
            UnityEngine.Object.DestroyImmediate(sessionObject);
        }
    }

    private static object ReadProperty(Component component, string propertyName)
    {
        return component.GetType().GetProperty(propertyName)?.GetValue(component)
            ?? throw new InvalidOperationException($"{component.GetType().Name}.{propertyName} is missing.");
    }
}
