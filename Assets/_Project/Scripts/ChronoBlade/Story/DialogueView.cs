using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bottom-screen neon dialogue box: speaker plate, portrait swatch,
// typewriter text and an "E ▸" prompt when it waits for the player
public class DialogueView : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text speakerName;
    [SerializeField] private Image portrait;
    [SerializeField] private Image accent;
    [SerializeField] private TMP_Text body;
    [SerializeField] private TMP_Text continueHint;
    [Tooltip("Fade speed, alpha per second")]
    [SerializeField] private float fade = 8f;

    private bool visible, waitsForInput;

    void Awake()
    {
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    public void Show(string speaker, Color color, string text, bool autoBark)
    {
        speakerName.text = speaker.ToUpperInvariant();
        speakerName.color = color;
        portrait.color = color;
        accent.color = color;
        body.text = text;
        body.maxVisibleCharacters = 0;
        waitsForInput = !autoBark;
        continueHint.alpha = 0f;
        visible = true;
    }

    public void SetVisible(int characters)
    {
        body.maxVisibleCharacters = characters;
        if (characters >= body.text.Length && waitsForInput) continueHint.alpha = 1f;
    }

    public void Hide() => visible = false;

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f,
                                        fade * Time.unscaledDeltaTime);
        if (continueHint.alpha > 0f)
            continueHint.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
        // portrait "talks": a soft pulse
        float k = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 14f);
        portrait.rectTransform.localScale = new Vector3(1f, k, 1f);
    }
}
