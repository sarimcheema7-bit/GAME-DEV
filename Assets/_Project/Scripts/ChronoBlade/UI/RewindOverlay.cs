using UnityEngine;
using UnityEngine.UI;

// "VHS rewind" overlay: scrolling scanlines and a << label while Kael
// rewinds (the rewind Volume adds the chromatic-aberration spike)
public class RewindOverlay : MonoBehaviour
{
    [SerializeField] private PlayerRewind rewind;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RawImage scanlines;
    [Tooltip("Scanline scroll speed, UV per second")]
    [SerializeField] private float scroll = 3f;
    [Tooltip("Fade speed, alpha per second")]
    [SerializeField] private float fade = 8f;

    void Awake() => group.alpha = 0f;

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, rewind.Rewinding ? 1f : 0f,
                                        fade * Time.unscaledDeltaTime);
        if (group.alpha <= 0f) return;
        Rect r = scanlines.uvRect;
        r.y = Mathf.Repeat(r.y + scroll * Time.unscaledDeltaTime, 1f);
        // occasional horizontal tear
        r.x = Random.value < 0.15f ? Random.Range(-0.02f, 0.02f) : 0f;
        scanlines.uvRect = r;
    }
}
