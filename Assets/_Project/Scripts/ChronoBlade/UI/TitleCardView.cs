using TMPro;
using UnityEngine;

// Fades a title card in, holds it, fades it out. Runs on unscaled time so
// it still works during slow motion and cutscenes.
public class TitleCardView : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle;
    [Tooltip("Fade in/out time, s")]
    [SerializeField] private float fade = 0.6f;
    [Tooltip("Fully visible time, s")]
    [SerializeField] private float hold = 2.2f;
    [Tooltip("Letter spacing animates from this value to 0")]
    [SerializeField] private float spacingFrom = 40f;

    private float timer = -1f;

    void OnEnable() => TitleCard.Shown += Show;
    void OnDisable() => TitleCard.Shown -= Show;

    void Awake() => group.alpha = 0f;

    private void Show(string t, string s)
    {
        title.text = t;
        subtitle.text = s;
        timer = 0f;
    }

    void Update()
    {
        if (timer < 0f) return;
        timer += Time.unscaledDeltaTime;
        float total = fade * 2f + hold;
        if (timer >= total) { timer = -1f; group.alpha = 0f; return; }

        float a = timer < fade ? timer / fade
                : timer > fade + hold ? (total - timer) / fade : 1f;
        group.alpha = a;
        title.characterSpacing = Mathf.Lerp(spacingFrom, 0f,
            Mathf.SmoothStep(0f, 1f, timer / (fade + hold)));
    }
}
