using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RLobbyChapterButtonSetup
{
    private const string LobbyScenePath = "Assets/Scenes/RMainEscape_Lobby.unity";
    private const string PoolChapterPath = "Assets/Data/MainEscape/Contracts/PoolChapter.asset";
    private const string OfficeChapterPath = "Assets/Data/MainEscape/Contracts/OfficeChapter.asset";
    private const string PoolButtonName = "IRPoolChapterButton";
    private const string OfficeButtonName = "IROfficeChapterButton";
    private const string ValidationSentinel = "R_LOBBY_CHAPTER_BUTTONS_PASS";

    public static void CreateForCli()
    {
        Scene scene = EditorSceneManager.OpenScene(LobbyScenePath, OpenSceneMode.Single);
        IRLobbyController lobby = RSceneReferenceLookup.FindFirstComponentInScene<IRLobbyController>(scene);

        if (lobby == null || lobby.StartRunButton == null || lobby.RunSessionController == null)
        {
            throw new InvalidOperationException("Lobby requires IRLobbyController, its start button, and RRunSessionController.");
        }

        ChapterDefinition poolChapter = RequireChapter(PoolChapterPath);
        ChapterDefinition officeChapter = RequireChapter(OfficeChapterPath);
        Transform menuRoot = lobby.StartRunButton.transform.parent;

        CreateOrUpdateButton(menuRoot, lobby.StartRunButton, PoolButtonName, "POOL", poolChapter, lobby.RunSessionController, 1);
        CreateOrUpdateButton(menuRoot, lobby.StartRunButton, OfficeButtonName, "OFFICE", officeChapter, lobby.RunSessionController, 2);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, LobbyScenePath);
        Debug.Log("R_LOBBY_CHAPTER_BUTTONS_CREATED");
    }

    public static void ValidateForCli()
    {
        Scene scene = EditorSceneManager.OpenScene(LobbyScenePath, OpenSceneMode.Single);
        IRLobbyController lobby = RSceneReferenceLookup.FindFirstComponentInScene<IRLobbyController>(scene);
        List<string> errors = new();

        if (lobby == null)
        {
            errors.Add("IRLobbyController is missing.");
        }
        else
        {
            ValidateButton(scene, lobby, PoolButtonName, "POOL", PoolChapterPath, errors);
            ValidateButton(scene, lobby, OfficeButtonName, "OFFICE", OfficeChapterPath, errors);
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }

        Debug.Log(ValidationSentinel);
    }

    private static void CreateOrUpdateButton(
        Transform menuRoot,
        Button source,
        string objectName,
        string label,
        ChapterDefinition chapter,
        RRunSessionController session,
        int offsetFromStart)
    {
        Transform existing = menuRoot.Find(objectName);
        GameObject buttonObject = existing != null
            ? existing.gameObject
            : UnityEngine.Object.Instantiate(source.gameObject, menuRoot);
        buttonObject.name = objectName;
        buttonObject.transform.SetSiblingIndex(Mathf.Min(source.transform.GetSiblingIndex() + offsetFromStart, menuRoot.childCount - 1));

        Button button = buttonObject.GetComponent<Button>();
        RemovePersistentListeners(button);

        TextMeshProUGUI buttonLabel = buttonObject.GetComponentInChildren<TextMeshProUGUI>(true);

        if (buttonLabel == null)
        {
            throw new InvalidOperationException($"{objectName} requires a TextMeshProUGUI label.");
        }

        buttonLabel.text = label;
        RChapterStartButton chapterButton = buttonObject.GetComponent<RChapterStartButton>()
            ?? buttonObject.AddComponent<RChapterStartButton>();
        chapterButton.Configure(chapter, session);
        EditorUtility.SetDirty(button);
        EditorUtility.SetDirty(buttonLabel);
        EditorUtility.SetDirty(chapterButton);
    }

    private static void ValidateButton(
        Scene scene,
        IRLobbyController lobby,
        string objectName,
        string expectedLabel,
        string chapterPath,
        List<string> errors)
    {
        ChapterDefinition expectedChapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(chapterPath);
        RChapterStartButton[] chapterButtons = RSceneReferenceLookup.FindComponentsInScene<RChapterStartButton>(scene);
        RChapterStartButton chapterButton = Array.Find(chapterButtons, candidate => candidate != null && candidate.name == objectName);

        if (chapterButton == null)
        {
            errors.Add($"{objectName} is missing.");
            return;
        }

        Button button = chapterButton.GetComponent<Button>();
        TextMeshProUGUI label = chapterButton.GetComponentInChildren<TextMeshProUGUI>(true);

        if (button == null || label == null || label.text != expectedLabel)
        {
            errors.Add($"{objectName} does not match its authored button/label contract.");
        }

        if (expectedChapter == null || !expectedChapter.IsValid || chapterButton.Chapter != expectedChapter)
        {
            errors.Add($"{objectName} is not assigned to {chapterPath}.");
        }

        if (chapterButton.RunSessionController == null || chapterButton.RunSessionController != lobby.RunSessionController)
        {
            errors.Add($"{objectName} is not assigned to the lobby run session controller.");
        }

        if (button != null && button.onClick.GetPersistentEventCount() != 0)
        {
            errors.Add($"{objectName} still contains copied persistent click listeners.");
        }

        if (!chapterButton.transform.IsChildOf(lobby.transform))
        {
            errors.Add($"{objectName} is outside IRLobbyPanel.");
        }
    }

    private static ChapterDefinition RequireChapter(string path)
    {
        ChapterDefinition chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(path);

        if (chapter == null || !chapter.IsValid)
        {
            throw new InvalidOperationException($"A valid chapter asset is required at {path}.");
        }

        return chapter;
    }

    private static void RemovePersistentListeners(Button button)
    {
        for (int index = button.onClick.GetPersistentEventCount() - 1; index >= 0; index--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, index);
        }
    }
}
