using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class RChapterStartButton : MonoBehaviour
{
    [SerializeField] private ChapterDefinition chapter;
    [SerializeField] private RRunSessionController runSessionController;

    private Button button;

    public ChapterDefinition Chapter => chapter;
    public RRunSessionController RunSessionController => runSessionController;

    private void OnEnable()
    {
        button ??= GetComponent<Button>();
        button.onClick.RemoveListener(StartChapter);
        button.onClick.AddListener(StartChapter);
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(StartChapter);
        }
    }

    public void Configure(ChapterDefinition configuredChapter, RRunSessionController configuredSessionController)
    {
        chapter = configuredChapter;
        runSessionController = configuredSessionController;
    }

    public void StartChapter()
    {
        if (chapter == null || !chapter.IsValid || runSessionController == null)
        {
            Debug.LogError($"{nameof(RChapterStartButton)} requires a valid chapter and run session controller.", this);
            return;
        }

        runSessionController.StartChapterAndLoadGameplay(chapter);
    }
}
