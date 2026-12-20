using UnityEngine;
using UnityEngine.UI;

// Full-screen colour flash (perfect dodge, boss phase change).
// Unscaled time, so it still fades during bullet-time.
public class ScreenFlash : MonoBehaviour
{
    private static ScreenFlash instance;

    [SerializeField] private Image image;
    [Tooltip("Fade-out time, s")]
    [SerializeField] private float fade = 0.35f;

    private float alpha;

    void Awake()
    {
        instance = this;
        Set(0f);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Flash(Color color, float strength = 0.45f)
    {
        if (instance == null) return;
        instance.image.color = color;
        instance.alpha = strength;
        instance.Set(strength);
    }

    void Update()
    {
        if (alpha <= 0f) return;
        alpha = Mathf.MoveTowards(alpha, 0f, Time.unscaledDeltaTime / fade * 0.45f);
        Set(alpha);
    }

    private void Set(float a)
    {
        var c = image.color;
        c.a = a;
        image.color = c;
        image.enabled = a > 0f;
    }
}
