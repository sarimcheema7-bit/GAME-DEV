using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

// Chapter results (UI Toolkit): the chapter's numbers, its score, the rank
// letter and the story total. The game waits until Continue.
public class ChapterResultsView : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private UIDocument document;
    [SerializeField] private PlayerInputReader playerInput;

    private VisualElement root;

    void Start()
    {
        root = document.rootVisualElement.Q("results-root");
        root.Q<Button>("results-continue").clicked += Close;
        root.AddToClassList("hidden");
    }

    void OnDestroy()
    {
        if (IsOpen) GamePause.Set(this, false);
        IsOpen = false;
    }

    public void Show(ChapterDefinition def, ScoreKeeper.Stats s, int total, string rank)
    {
        root.Q<Label>("results-title").text = def.chapter == StoryChapter.Finale ? "STORY COMPLETE" : def.title + " COMPLETE";
        root.Q<Label>("results-subtitle").text = def.subtitle;
        root.Q<Label>("results-stats").text =
            $"Kills  {s.kills}\nCombo hits  {s.comboHits}\nWeak hits  {s.weakHits}\n" +
            $"Perfect dodges  {s.perfectDodges}\nData-logs  {s.logs}";
        root.Q<Label>("results-score").text = $"CHAPTER SCORE  {s.score:N0}   ·   PAR  {def.parScore:N0}";
        root.Q<Label>("results-total").text = $"STORY TOTAL  {total:N0}";
        var letter = root.Q<Label>("results-rank");
        letter.text = rank;
        foreach (var r in new[] { "S", "A", "B", "C" }) letter.EnableInClassList("rank-" + r.ToLowerInvariant(), r == rank);

        IsOpen = true;
        GamePause.Set(this, true);
        GamePause.ModalOpen = true;
        if (playerInput != null) playerInput.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        root.RemoveFromClassList("hidden");
        root.Q<Button>("results-continue").Focus();
    }

    private void Close()
    {
        root.AddToClassList("hidden");
        IsOpen = false;
        GamePause.Set(this, false);
        GamePause.ModalOpen = false;
        if (playerInput != null) playerInput.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
