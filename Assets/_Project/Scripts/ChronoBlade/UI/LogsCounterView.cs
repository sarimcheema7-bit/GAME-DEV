using TMPro;
using UnityEngine;

// "DATA-LOGS 2 / 5" in the pause menu
public class LogsCounterView : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    void OnEnable()
    {
        var story = StoryDirector.Instance;
        label.text = story == null ? ""
            : $"DATA-LOGS  {story.LogsFound} / {story.TotalLogs}";
    }
}
