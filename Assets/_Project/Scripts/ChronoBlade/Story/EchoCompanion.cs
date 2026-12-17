using UnityEngine;

// ECHO: a holographic fragment of the Chrono Core. Floats at Kael's
// shoulder, leans toward the current objective with a pulsing guide line,
// brightens while it talks, and can appear and fade out for cutscenes.
public class EchoCompanion : MonoBehaviour
{
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private Transform player;
    [SerializeField] private Transform visual;
    [SerializeField] private Renderer core;
    [SerializeField] private Transform[] rings;
    [SerializeField] private Light glow;
    [SerializeField] private LineRenderer guide;
    [SerializeField] private Color color = new(0.5f, 0.96f, 1f);
    [Tooltip("Offset from Kael: right, up, back (m)")]
    [SerializeField] private Vector3 shoulderOffset = new(0.9f, 1.9f, -0.5f);
    [Tooltip("Follow smoothing time, s")]
    [SerializeField] private float smoothTime = 0.35f;
    [Tooltip("How far ECHO drifts toward the objective, m")]
    [SerializeField] private float leanDistance = 1.2f;
    [Tooltip("Guide line pulse period, s")]
    [SerializeField] private float guidePeriod = 4f;
    [Tooltip("Guide line length, m")]
    [SerializeField] private float guideLength = 4f;
    [SerializeField] private float baseIntensity = 3f;

    private Vector3 velocity;
    private Transform objective;
    private float talk, scale = 1f, targetScale = 1f;
    private MaterialPropertyBlock block;

    public Transform Objective { get => objective; set => objective = value; }

    void Awake() => block = new MaterialPropertyBlock();

    void Start()
    {
        if (DialogueRunner.Instance != null) DialogueRunner.Instance.LineStarted += OnLine;
        transform.position = Target();
    }

    void OnDestroy()
    {
        if (DialogueRunner.Instance != null) DialogueRunner.Instance.LineStarted -= OnLine;
    }

    private void OnLine(Speaker s)
    {
        if (s == Speaker.Echo) talk = 1f;
    }

    // Cutscenes: materialise from nothing / dissolve away
    public void Appear()
    {
        scale = 0f;
        targetScale = 1f;
        gameObject.SetActive(true);
    }

    public void FadeOut() => targetScale = 0f;
    public void SetHidden(bool hidden)
    {
        scale = targetScale = hidden ? 0f : 1f;
        visual.localScale = Vector3.one * scale;
    }

    private Vector3 Target()
    {
        Vector3 p = player.position + player.right * shoulderOffset.x
                  + Vector3.up * shoulderOffset.y - player.forward * shoulderOffset.z;
        if (objective != null)
        {
            Vector3 to = objective.position - player.position;
            to.y = 0f;
            if (to.sqrMagnitude > 9f) p += to.normalized * leanDistance;
        }
        return p;
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        transform.position = Vector3.SmoothDamp(transform.position, Target(), ref velocity,
                                                smoothTime, Mathf.Infinity, dt);
        visual.localPosition = Vector3.up * (Mathf.Sin(Time.unscaledTime * 2.2f) * 0.12f);

        scale = Mathf.MoveTowards(scale, targetScale, dt * 1.2f);
        visual.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, scale);

        for (int i = 0; i < rings.Length; i++)
            rings[i].Rotate((i % 2 == 0 ? Vector3.up : Vector3.right), (60f + 40f * i) * dt, Space.Self);

        talk = Mathf.MoveTowards(talk, 0f, dt * 1.5f);
        float flicker = 0.9f + 0.1f * Mathf.PerlinNoise(Time.unscaledTime * 8f, 0.3f);
        float intensity = baseIntensity * (1f + 1.5f * talk) * flicker * scale;
        core.GetPropertyBlock(block);
        block.SetColor(EmissionId, color * intensity);
        core.SetPropertyBlock(block);
        if (glow != null) glow.intensity = 0.6f * intensity;

        UpdateGuide();
    }

    // A short neon line pointing at the objective, pulsing every few seconds
    private void UpdateGuide()
    {
        if (guide == null) return;
        bool show = objective != null && scale > 0.5f
                    && (objective.position - player.position).sqrMagnitude > 25f;
        guide.enabled = show;
        if (!show) return;
        float phase = Mathf.Repeat(Time.unscaledTime / guidePeriod, 1f);
        float a = phase < 0.35f ? Mathf.Sin(phase / 0.35f * Mathf.PI) : 0f;
        Vector3 dir = (objective.position - transform.position).normalized;
        guide.SetPosition(0, transform.position);
        guide.SetPosition(1, transform.position + dir * guideLength * (0.3f + 0.7f * a));
        Color c = color;
        c.a = a;
        Color end = c;
        end.a = 0f;
        guide.startColor = c;
        guide.endColor = end;
    }
}
