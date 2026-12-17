using TMPro;
using UnityEngine;

// Objective tracker under the health bar; flashes when the objective changes
public class StoryObjectiveView : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color flashColor = new(1f, 0.17f, 0.84f);
    [Tooltip("Flash fade time, s")]
    [SerializeField] private float flashTime = 1.2f;

    private Color normal;
    private float flash;

    void Awake() => normal = label.color;

    void OnEnable()
    {
        StoryDirector.ObjectiveChanged += Show;
        // StoryDirector may not exist yet: start empty, it sets the objective later
        Show(StoryDirector.Instance != null ? StoryDirector.Instance.Objective : "");
    }

    void OnDisable() => StoryDirector.ObjectiveChanged -= Show;

    private void Show(string text)
    {
        label.text = text;
        group.alpha = string.IsNullOrEmpty(text) ? 0f : 1f;
        flash = 1f;
    }

    void Update()
    {
        if (flash <= 0f) return;
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime / flashTime);
        label.color = Color.Lerp(normal, flashColor, flash);
    }
}
