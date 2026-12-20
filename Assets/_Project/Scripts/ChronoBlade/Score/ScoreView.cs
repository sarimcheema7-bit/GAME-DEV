using TMPro;
using UnityEngine;

// HUD score (top right): counts up to the new total, the latest points
// flash underneath
public class ScoreView : MonoBehaviour
{
    [SerializeField] private TMP_Text total;
    [SerializeField] private TMP_Text delta;
    [Tooltip("Count-up speed, points per second")]
    [SerializeField] private float countSpeed = 2500f;

    private float shown, target, deltaTimer;
    private int recent;

    void OnEnable() => ScoreKeeper.ScoreChanged += OnChanged;
    void OnDisable() => ScoreKeeper.ScoreChanged -= OnChanged;

    private void OnChanged(int value, int added)
    {
        target = value;
        if (added == 0) { shown = value; recent = 0; deltaTimer = 0f; return; }
        recent = deltaTimer > 0f ? recent + added : added;
        deltaTimer = 1.4f;
    }

    void Update()
    {
        shown = Mathf.MoveTowards(shown, target, Mathf.Max(countSpeed, (target - shown) * 4f) * Time.unscaledDeltaTime);
        total.text = $"SCORE  {Mathf.RoundToInt(shown):N0}";
        deltaTimer -= Time.unscaledDeltaTime;
        delta.text = deltaTimer > 0f ? $"+{recent:N0}" : "";
        delta.alpha = Mathf.Clamp01(deltaTimer * 2f);
    }
}
