using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pops a callout in with an overshoot, then fades it; real time.
// Also flashes the screen briefly (perfect dodge juice).
public class ChronoPopupView : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image flash;
    [Tooltip("Visible time, s")]
    [SerializeField] private float duration = 0.9f;
    [Tooltip("Peak screen-flash alpha")]
    [SerializeField] private float flashAlpha = 0.35f;

    private float age = -1f;

    void OnEnable() => ChronoPopup.Shown += Show;
    void OnDisable() => ChronoPopup.Shown -= Show;

    void Awake()
    {
        label.alpha = 0f;
        SetFlash(0f);
    }

    private void Show(string text, Color color)
    {
        label.text = text;
        label.color = color;
        if (flash != null)
        {
            Color c = color;
            c.a = flash.color.a;
            flash.color = c;
        }
        age = 0f;
    }

    void Update()
    {
        if (age < 0f) return;
        age += Time.unscaledDeltaTime;
        float t = age / duration;
        if (t >= 1f)
        {
            age = -1f;
            label.alpha = 0f;
            SetFlash(0f);
            return;
        }
        float pop = t < 0.12f ? Mathf.Lerp(1.8f, 1f, t / 0.12f) : 1f + 0.05f * t;
        label.rectTransform.localScale = Vector3.one * pop;
        label.alpha = t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f;
        SetFlash(flashAlpha * Mathf.Max(0f, 1f - t * 5f));
    }

    private void SetFlash(float a)
    {
        if (flash == null) return;
        Color c = flash.color;
        c.a = a;
        flash.color = c;
    }
}
