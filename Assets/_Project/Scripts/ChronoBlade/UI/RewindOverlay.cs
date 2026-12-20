using UnityEngine;
using UnityEngine.UI;

// "VHS rewind" while Kael rewinds: drives the full-screen VHS pass (the
// SG_VhsRewind Shader Graph, through the global _VhsIntensity) and shows the
// << label; the rewind Volume adds the chromatic-aberration spike
public class RewindOverlay : MonoBehaviour
{
    [SerializeField] private PlayerRewind rewind;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RawImage scanlines;
    [Tooltip("Scanline scroll speed, UV per second")]
    [SerializeField] private float scroll = 3f;
    [Tooltip("Fade speed, alpha per second")]
    [SerializeField] private float fade = 8f;

    private static readonly int VhsIntensityId = Shader.PropertyToID("_VhsIntensity");

    void Awake()
    {
        group.alpha = 0f;
        Shader.SetGlobalFloat(VhsIntensityId, 0f);
    }

    void OnDisable() => Shader.SetGlobalFloat(VhsIntensityId, 0f);

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, rewind.Rewinding ? 1f : 0f,
                                        fade * Time.unscaledDeltaTime);
        Shader.SetGlobalFloat(VhsIntensityId, group.alpha);
        if (group.alpha <= 0f || scanlines == null || !scanlines.enabled) return;
        Rect r = scanlines.uvRect;
        r.y = Mathf.Repeat(r.y + scroll * Time.unscaledDeltaTime, 1f);
        // occasional horizontal tear
        r.x = Random.value < 0.15f ? Random.Range(-0.02f, 0.02f) : 0f;
        scanlines.uvRect = r;
    }
}
